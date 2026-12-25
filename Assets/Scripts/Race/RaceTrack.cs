using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Infinite neon freeway. The ship moves in +Z and this rebuilds a curved ribbon
// around it, so the placeholder plane in the scene never has to be long enough.
[DefaultExecutionOrder(-20)]
public class RaceTrack : MonoBehaviour
{
    public struct RacerStanding
    {
        public string Name;
        public float Distance;
        public bool IsPlayer;

        public RacerStanding(string name, float distance, bool isPlayer)
        {
            Name = name;
            Distance = distance;
            IsPlayer = isPlayer;
        }
    }

    public static RaceTrack Instance { get; private set; }

    const float RoadHalf = 10f;
    const float LapLength = 600f;
    const int TotalLaps = 3;
    const float Behind = 28f;
    const float Ahead = 220f;
    const float Step = 2f;

    Transform player;
    GalacticaCoreController driver;
    Mesh roadMesh;
    Mesh shoulderMesh;
    Mesh vergeMesh;
    Mesh leftEdgeMesh;
    Mesh rightEdgeMesh;

    Vector3[] roadVerts;
    Vector3[] shoulderVerts;
    Vector3[] vergeVerts;
    Vector3[] edgeVerts;
    Vector2[] roadUv;
    Vector2[] shoulderUv;
    int[] roadTris;
    int steps;
    float raceStartDistance;

    Transform[] pylons;
    Transform[] blocks;
    Renderer[] blockRenderers;
    int[] blockIds;
    Material[] blockMaterials;

    readonly List<GameObject> hazards = new List<GameObject>();
    public float HalfWidth => RoadHalf;
    public float FinishDistance => raceStartDistance + LapLength * TotalLaps;
    public int TotalLapCount => TotalLaps;
    public int LaneCount => 3;
    public float LaneWidth => RoadHalf * 2f / LaneCount;
    public int RacerCount => CountLiveRivals() + 1;

    public float LaneCenter(int lane)
    {
        int boundedLane = Mathf.Clamp(lane, 0, LaneCount - 1);
        return -RoadHalf + (boundedLane + 0.5f) * LaneWidth;
    }

    public int LaneFor(float lateral)
    {
        float normalized = Mathf.InverseLerp(-RoadHalf, RoadHalf, lateral);
        return Mathf.Clamp(Mathf.FloorToInt(normalized * LaneCount), 0, LaneCount - 1);
    }

    public int PlayerRank(float playerDistance)
    {
        RacerStanding playerStanding = new RacerStanding("PLAYER", playerDistance, true);
        int rank = 1;
        for (int i = 0; i < RivalCar.Active.Count; i++)
        {
            RivalCar rival = RivalCar.Active[i];
            if (rival != null && rival.IsAlive
                && CompareStandings(new RacerStanding(rival.RacerName, rival.Distance, false), playerStanding) < 0)
                rank++;
        }
        return rank;
    }

    public List<RacerStanding> GetRaceStandings()
    {
        List<RacerStanding> standings = new List<RacerStanding>();
        if (driver != null)
            standings.Add(new RacerStanding("PLAYER", driver.Distance, true));

        for (int i = 0; i < RivalCar.Active.Count; i++)
        {
            RivalCar rival = RivalCar.Active[i];
            if (rival != null && rival.IsAlive)
                standings.Add(new RacerStanding(rival.RacerName, rival.Distance, false));
        }

        standings.Sort(CompareStandings);
        return standings;
    }

    static int CompareStandings(RacerStanding left, RacerStanding right)
    {
        int distanceOrder = right.Distance.CompareTo(left.Distance);
        if (distanceOrder != 0) return distanceOrder;
        if (left.IsPlayer != right.IsPlayer) return left.IsPlayer ? 1 : -1;
        return string.CompareOrdinal(left.Name, right.Name);
    }

    void Awake()
    {
        Instance = this;
        steps = Mathf.CeilToInt((Behind + Ahead) / Step);
        Allocate();
        BuildRenderers();
        BuildScenery();
        StyleWorld();

        GameObject plane = GameObject.Find("Plane");
        if (plane != null) plane.SetActive(false);
    }

    void Start()
    {
        driver = FindAnyObjectByType<GalacticaCoreController>();
        if (driver != null)
        {
            player = driver.transform;
            raceStartDistance = player.position.z;
        }

        SnapLooseProps();
        while (CountLiveRivals() < 4)
        {
            float z = raceStartDistance + 40f + CountLiveRivals() * 16f;
            SpawnRival(z);
        }

        for (int lap = 1; lap <= TotalLaps; lap++)
            CreateLapMarker(raceStartDistance + lap * LapLength, lap == TotalLaps);

        for (int i = 0; i < 5; i++)
            hazards.Add(SpawnHazard(raceStartDistance + 55f + i * 28f));
    }

    void LateUpdate()
    {
        if (player == null)
        {
            driver = FindAnyObjectByType<GalacticaCoreController>();
            if (driver == null) return;
            player = driver.transform;
            raceStartDistance = player.position.z;
        }

        float z = driver.Distance;
        Rebuild(z);
        PlaceScenery(z);
        MaintainHazards(z);
    }

    public float CenterX(float z)
    {
        float raceDistance = Mathf.Max(0f, z - raceStartDistance);
        int lap = Mathf.FloorToInt(raceDistance / LapLength);
        float lapBlend = Mathf.SmoothStep(0f, 1f, Mathf.Repeat(raceDistance, LapLength) / 40f);
        float wave = Mathf.Lerp(CenterWave(z, lap), CenterWave(z, lap + 1), lapBlend);
        float intro = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(raceStartDistance + 36f, raceStartDistance + 90f, z));
        return wave * intro;
    }

    static float CenterWave(float z, int lap)
    {
        float phase = lap * 1.37f;
        float broadScale = Mathf.Lerp(0.82f, 1.18f, Hash01(lap + 31));
        float detailScale = Mathf.Lerp(0.7f, 1.3f, Hash01(lap + 79));
        return Mathf.Sin(z * 0.0175f + phase) * 24f * broadScale
            + Mathf.Sin(z * 0.046f + 1.2f - phase * 0.6f) * 8f * detailScale;
    }

    public float HeadingDegrees(float z)
    {
        float dx = CenterX(z + 0.75f) - CenterX(z - 0.75f);
        return Mathf.Atan2(dx, 1.5f) * Mathf.Rad2Deg;
    }

    // Change in heading (radians) per metre. Positive means the road bends right.
    public float Curvature(float z)
    {
        float h0 = HeadingDegrees(z - 1f) * Mathf.Deg2Rad;
        float h1 = HeadingDegrees(z + 1f) * Mathf.Deg2Rad;
        return (h1 - h0) * 0.5f;
    }

    public Vector3 Right(float z)
    {
        float h = HeadingDegrees(z) * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(h), 0f, -Mathf.Sin(h));
    }

    public Vector3 PositionOnRoad(float z, float lateral, float height)
    {
        return new Vector3(CenterX(z), height, z) + Right(z) * lateral;
    }

    public float LateralOf(Vector3 world)
    {
        Vector3 center = new Vector3(CenterX(world.z), world.y, world.z);
        return Vector3.Dot(world - center, Right(world.z));
    }

    public int LapNumber(float distance)
    {
        float raceDistance = Mathf.Max(0f, distance - raceStartDistance);
        return Mathf.Min(Mathf.FloorToInt(raceDistance / LapLength) + 1, TotalLaps);
    }

    void Allocate()
    {
        int verts = (steps + 1) * 2;
        roadVerts = new Vector3[verts];
        shoulderVerts = new Vector3[verts];
        vergeVerts = new Vector3[verts];
        edgeVerts = new Vector3[verts];
        roadUv = new Vector2[verts];
        shoulderUv = new Vector2[verts];
        roadTris = new int[steps * 6];

        int t = 0;
        for (int i = 0; i < steps; i++)
        {
            int a = i * 2;
            int b = a + 1;
            int c = a + 2;
            int d = a + 3;
            roadTris[t++] = a;
            roadTris[t++] = c;
            roadTris[t++] = b;
            roadTris[t++] = b;
            roadTris[t++] = c;
            roadTris[t++] = d;
        }
    }

    void BuildRenderers()
    {
        roadMesh = MakeMesh("Road");
        shoulderMesh = MakeMesh("Shoulder");
        vergeMesh = MakeMesh("Verge");
        leftEdgeMesh = MakeMesh("EdgeLeft");
        rightEdgeMesh = MakeMesh("EdgeRight");

        CreateStrip("NeonVerge", vergeMesh, DemoMaterials.Unlit(new Color(0.035f, 0.012f, 0.05f)), 1990);
        CreateStrip("NeonShoulder", shoulderMesh, DemoMaterials.UnlitTextured(ShoulderTexture()), 2000);
        CreateStrip("NeonRoad", roadMesh, DemoMaterials.UnlitTextured(RoadTexture()), 2010);
        CreateStrip("NeonEdgeLeft", leftEdgeMesh, DemoMaterials.Unlit(DemoMaterials.Magenta), 2020);
        CreateStrip("NeonEdgeRight", rightEdgeMesh, DemoMaterials.Unlit(DemoMaterials.Cyan), 2020);
    }

    static Mesh MakeMesh(string meshName)
    {
        Mesh mesh = new Mesh();
        mesh.name = meshName;
        mesh.MarkDynamic();
        return mesh;
    }

    void CreateStrip(string objectName, Mesh mesh, Material material, int queue)
    {
        material.renderQueue = queue;
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        MeshFilter filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void Rebuild(float playerZ)
    {
        float z0 = playerZ - Behind;
        FillStrip(roadVerts, roadUv, z0, -RoadHalf, RoadHalf, 0.02f, 0.08f);
        FillStrip(shoulderVerts, shoulderUv, z0, -15.5f, 15.5f, 0.0f, 0.1f);
        // Shoulder mesh is one ribbon; punch a hole by covering the road with the road mesh.
        // The shoulder still shows outside the asphalt because the road draws on top.
        FillStrip(vergeVerts, null, z0, -70f, 70f, -0.04f, 0.01f);
        FillStrip(edgeVerts, null, z0, -RoadHalf - 0.22f, -RoadHalf + 0.06f, 0.045f, 0.02f);
        Upload(leftEdgeMesh, edgeVerts, null);
        FillStrip(edgeVerts, null, z0, RoadHalf - 0.06f, RoadHalf + 0.22f, 0.045f, 0.02f);
        Upload(rightEdgeMesh, edgeVerts, null);
        Upload(roadMesh, roadVerts, roadUv);
        Upload(shoulderMesh, shoulderVerts, shoulderUv);
        Upload(vergeMesh, vergeVerts, null);
    }

    void FillStrip(Vector3[] verts, Vector2[] uvs, float z0, float lat0, float lat1, float height, float uvScale)
    {
        for (int i = 0; i <= steps; i++)
        {
            float z = z0 + i * Step;
            Vector3 center = new Vector3(CenterX(z), height, z);
            Vector3 right = Right(z);
            int v = i * 2;
            verts[v] = center + right * lat0;
            verts[v + 1] = center + right * lat1;
            if (uvs == null) continue;
            uvs[v] = new Vector2(0f, z * uvScale);
            uvs[v + 1] = new Vector2(1f, z * uvScale);
        }
    }

    void Upload(Mesh mesh, Vector3[] verts, Vector2[] uvs)
    {
        mesh.Clear();
        mesh.vertices = verts;
        if (uvs != null) mesh.uv = uvs;
        mesh.triangles = roadTris;
        mesh.RecalculateBounds();
    }

    void BuildScenery()
    {
        pylons = new Transform[36];
        for (int i = 0; i < pylons.Length; i++)
        {
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Pylon";
            Destroy(post.GetComponent<Collider>());
            Color color = (i % 4 == 0) ? DemoMaterials.Magenta : DemoMaterials.Cyan;
            DemoMaterials.Paint(post.GetComponent<Renderer>(), color);
            post.transform.SetParent(transform, false);
            pylons[i] = post.transform;
        }

        blockMaterials = new[]
        {
            DemoMaterials.Unlit(new Color(0.08f, 0.025f, 0.12f)),
            DemoMaterials.Unlit(new Color(0.05f, 0.02f, 0.1f)),
            DemoMaterials.Unlit(new Color(0.12f, 0.04f, 0.16f)),
            DemoMaterials.Unlit(DemoMaterials.Magenta),
            DemoMaterials.Unlit(DemoMaterials.Cyan)
        };

        blocks = new Transform[22];
        blockRenderers = new Renderer[22];
        blockIds = new int[22];
        for (int i = 0; i < blocks.Length; i++)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = "Skyline";
            Destroy(block.GetComponent<Collider>());
            Renderer renderer = block.GetComponent<Renderer>();
            renderer.sharedMaterial = blockMaterials[0];
            block.transform.SetParent(transform, false);
            blocks[i] = block.transform;
            blockRenderers[i] = renderer;
            blockIds[i] = int.MinValue;
        }
    }

    void PlaceScenery(float playerZ)
    {
        const float pylonSpacing = 14f;
        float pylonStart = Mathf.Floor((playerZ - 20f) / pylonSpacing) * pylonSpacing;
        for (int i = 0; i < pylons.Length; i++)
        {
            float z = pylonStart + (i / 2) * pylonSpacing;
            float lateral = (i % 2 == 0) ? -(RoadHalf + 1.7f) : RoadHalf + 1.7f;
            pylons[i].position = PositionOnRoad(z, lateral, 1.7f);
            pylons[i].rotation = Quaternion.Euler(0f, HeadingDegrees(z), 0f);
            pylons[i].localScale = new Vector3(0.22f, 3.4f, 0.22f);
        }

        const float blockSpacing = 20f;
        float blockStart = Mathf.Floor((playerZ - 40f) / blockSpacing) * blockSpacing;
        for (int i = 0; i < blocks.Length; i++)
        {
            float z = blockStart + i * blockSpacing;
            int id = Mathf.FloorToInt(z / blockSpacing);
            float side = (id % 2 == 0) ? -1f : 1f;
            float height = Mathf.Lerp(3f, 16f, Hash01(id));
            float lateral = side * Mathf.Lerp(18f, 30f, Hash01(id + 4));
            float width = Mathf.Lerp(2.4f, 6f, Hash01(id + 11));
            float depth = Mathf.Lerp(2.4f, 7f, Hash01(id + 19));
            blocks[i].position = PositionOnRoad(z, lateral, height * 0.5f);
            blocks[i].rotation = Quaternion.Euler(0f, HeadingDegrees(z), 0f);
            blocks[i].localScale = new Vector3(width, height, depth);

            if (blockIds[i] == id) continue;
            blockIds[i] = id;
            float pick = Hash01(id + 2);
            int mat = pick > 0.9f ? 4 : pick > 0.8f ? 3 : pick > 0.45f ? 2 : pick > 0.2f ? 1 : 0;
            blockRenderers[i].sharedMaterial = blockMaterials[mat];
        }
    }

    void StyleWorld()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = DemoMaterials.FogColor;
        RenderSettings.fogStartDistance = 55f;
        RenderSettings.fogEndDistance = 185f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.28f, 0.12f, 0.32f);

        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            Material sky = new Material(skyShader);
            if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", new Color(0.55f, 0.18f, 0.62f));
            if (sky.HasProperty("_GroundColor")) sky.SetColor("_GroundColor", new Color(0.05f, 0.0f, 0.08f));
            if (sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness", 1.15f);
            if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 1.05f);
            if (sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", 0.06f);
            RenderSettings.skybox = sky;
        }

        Light sun = FindAnyObjectByType<Light>();
        if (sun != null)
        {
            sun.color = new Color(1f, 0.72f, 0.82f);
            sun.intensity = 1.15f;
            RenderSettings.sun = sun;
        }
    }

    void SnapLooseProps()
    {
        TargetDamageable[] targets = FindObjectsByType<TargetDamageable>();
        foreach (TargetDamageable target in targets)
        {
            float z = target.transform.position.z;
            float lateral = Mathf.Clamp(LateralOf(target.transform.position), -RoadHalf + 1.5f, RoadHalf - 1.5f);
            target.transform.position = PositionOnRoad(z, lateral, 0.7f);
            target.transform.rotation = Quaternion.Euler(0f, HeadingDegrees(z), 0f);
            DemoMaterials.Paint(target.GetComponent<Renderer>(), DemoMaterials.Amber);
        }
    }

    void MaintainHazards(float playerZ)
    {
        for (int i = hazards.Count - 1; i >= 0; i--)
        {
            GameObject hazard = hazards[i];
            if (hazard == null || hazard.transform.position.z < playerZ - 18f)
            {
                if (hazard != null) Destroy(hazard);
                hazards.RemoveAt(i);
            }
        }

        while (hazards.Count < 5)
            hazards.Add(SpawnHazard(playerZ + Random.Range(50f, 140f)));
    }

    int CountLiveRivals()
    {
        int alive = 0;
        for (int i = 0; i < RivalCar.Active.Count; i++)
        {
            RivalCar rival = RivalCar.Active[i];
            if (rival != null && rival.IsAlive) alive++;
        }
        return alive;
    }

    void SpawnRival(float z)
    {
        int lane = Random.Range(0, LaneCount);
        float laneJitter = LaneWidth * 0.05f;
        float lateral = LaneCenter(lane) + Random.Range(-laneJitter, laneJitter);
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Rival";
        go.transform.localScale = new Vector3(1.5f, 0.8f, 2.5f);
        go.transform.position = PositionOnRoad(z, lateral, 0.5f);
        go.AddComponent<RivalCar>().InitializeAt(z, lateral);
    }

    void CreateLapMarker(float z, bool finish)
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.name = finish ? "FinishLine" : "LapLine";
        Destroy(marker.GetComponent<Collider>());
        marker.transform.position = PositionOnRoad(z, 0f, 0.05f);
        marker.transform.rotation = Quaternion.Euler(0f, HeadingDegrees(z), 0f);
        marker.transform.localScale = new Vector3(RoadHalf * 2f, 0.06f, 0.7f);
        DemoMaterials.Paint(marker.GetComponent<Renderer>(), finish ? DemoMaterials.Magenta : DemoMaterials.Cyan);
    }

    GameObject SpawnHazard(float z)
    {
        float lateral = Random.Range(-5.2f, 5.2f);

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Barrier";

        go.transform.localScale = new Vector3(1.7f, 1.05f, 1.15f);
        go.transform.position = PositionOnRoad(z, lateral, 0.55f);
        go.transform.rotation = Quaternion.Euler(0f, HeadingDegrees(z), 0f);

        BoxCollider collider = go.GetComponent<BoxCollider>();
        collider.isTrigger = true;

        Rigidbody body = go.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        DemoMaterials.Paint(
            go.GetComponent<Renderer>(),
            new Color(1f, 0.45f, 0.12f)
        );

        // Create the asteroid visual
        Sprite[] sprites = Resources.LoadAll<Sprite>("Asteroids/Big");

        if (sprites.Length > 0)
        {
            go.GetComponent<MeshRenderer>().enabled = false;

            GameObject asteroidVisual = new GameObject("AsteroidSprite");
            asteroidVisual.transform.SetParent(go.transform, false);

            asteroidVisual.transform.localPosition = Vector3.zero;
            asteroidVisual.transform.localRotation = Quaternion.identity;
            asteroidVisual.transform.localScale = new Vector3(3f, 3f, 3f);

            SpriteRenderer spriteRenderer =
                asteroidVisual.AddComponent<SpriteRenderer>();

            spriteRenderer.sprite =
                sprites[Random.Range(0, sprites.Length)];
        }

        // Existing obstacle behavior
        ObstacleHazard hazard = go.AddComponent<ObstacleHazard>();

        // Existing audio implementation
        if (GalacticaCoreController.Instance != null)
        {
            hazard.obstacleCollisionSound =
                GalacticaCoreController.Instance.obstacleCollisionSound;

            hazard.obstacleDestroySound =
                GalacticaCoreController.Instance.obstacleDestroySound;
        }

        return go;
    }

    static Texture2D RoadTexture()
    {
        const int w = 64;
        const int h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Point;
        Color dark = new Color(0.07f, 0.065f, 0.1f);
        Color light = new Color(0.13f, 0.12f, 0.18f);
        Color lane = new Color(0.55f, 0.78f, 0.9f);

        for (int y = 0; y < h; y++)
        {
            bool dashOn = (y % 18) < 9;
            for (int x = 0; x < w; x++)
            {
                Color c = Color.Lerp(dark, light, Hash01(x * 13 + y * 47));
                bool laneLine = x == 21 || x == 22 || x == 42 || x == 43;
                if (laneLine && dashOn) c = lane;
                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        return tex;
    }

    static Texture2D ShoulderTexture()
    {
        const int w = 16;
        const int h = 32;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Point;
        Color ground = new Color(0.045f, 0.03f, 0.07f);
        Color tick = new Color(0.22f, 0.08f, 0.16f);

        for (int y = 0; y < h; y++)
        {
            bool mark = (y % 16) < 2;
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, mark ? tick : ground);
        }

        tex.Apply();
        return tex;
    }

    public static float Hash01(int n)
    {
        float s = Mathf.Sin(n * 127.1f) * 43758.55f;
        return s - Mathf.Floor(s);
    }
}
