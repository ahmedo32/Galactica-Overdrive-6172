using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Flat 2D space backdrop behind the 3D road: a tiled nebula per lap and a planet,
/// both sliding sideways as the road turns.
/// </summary>
[DefaultExecutionOrder(10)]
public class SpaceSky : MonoBehaviour
{
    const float DegreesPerTile = 90f;
    const float PlanetPixelsPerDegree = 14f;
    // Extra size so the corners stay covered while the camera rolls.
    const float Overscan = 1.25f;

    readonly Texture2D[] nebulae = new Texture2D[3];
    readonly Texture2D[] planets = new Texture2D[3];
    readonly bool[] isDyson = new bool[3];
    GalacticaCoreController ship;
    RectTransform canvasRect;
    RawImage nebula;
    RawImage planet;

    public static void Attach(Camera cam, GalacticaCoreController driver)
    {
        GameObject go = new GameObject("SpaceSky", typeof(Canvas), typeof(CanvasScaler));
        go.AddComponent<SpaceSky>().Build(cam, driver);
    }

    void Build(Camera cam, GalacticaCoreController driver)
    {
        ship = driver;
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        // Near the far plane, so all of the track draws in front of it.
        canvas.planeDistance = cam.farClipPlane * 0.95f;
        canvas.sortingOrder = -100;

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        canvasRect = (RectTransform)transform;

        for (int i = 0; i < nebulae.Length; i++)
        {
            nebulae[i] = Resources.Load<Texture2D>("Sprites/space" + (i + 1));
            if (nebulae[i] != null) nebulae[i].wrapMode = TextureWrapMode.Repeat;
            else nebulae[i] = Resources.Load<Texture2D>("Backgrounds/Lap" + (i + 1));

            planets[i] = Resources.Load<Texture2D>("Sprites/dyson" + (i + 1));
            isDyson[i] = planets[i] != null;
            if (!isDyson[i]) planets[i] = Resources.Load<Texture2D>("Backgrounds/Planet" + (i + 1));
        }

        nebula = MakeLayer("Nebula", new Color(0.8f, 0.8f, 0.8f));
        planet = MakeLayer("Planet", Color.white);
        planet.rectTransform.sizeDelta = Vector2.one * 320f;
    }

    RawImage MakeLayer(string layerName, Color color)
    {
        RawImage image = new GameObject(layerName).AddComponent<RawImage>();
        image.transform.SetParent(transform, false);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    void LateUpdate()
    {
        if (ship == null || RaceTrack.Instance == null) return;

        int lap = Mathf.Clamp(RaceTrack.Instance.LapNumber(ship.Distance) - 1, 0, nebulae.Length - 1);
        float heading = RaceTrack.Instance.HeadingDegrees(ship.Distance);
        float roll = Mathf.DeltaAngle(0f, nebula.canvas.worldCamera.transform.eulerAngles.z);
        Quaternion level = Quaternion.Euler(0f, 0f, -roll);

        Vector2 size = canvasRect.rect.size * Overscan;
        float tile = canvasRect.rect.height;
        nebula.texture = nebulae[lap];
        nebula.enabled = nebulae[lap] != null;
        nebula.rectTransform.sizeDelta = size;
        nebula.rectTransform.localRotation = level;
        // Wide textures cover more of the sky before they repeat.
        float aspect = nebulae[lap] != null ? (float)nebulae[lap].width / nebulae[lap].height : 1f;
        nebula.uvRect = new Rect(heading / (DegreesPerTile * aspect), 0f, size.x / (tile * aspect), size.y / tile);

        planet.texture = planets[lap];
        planet.enabled = planets[lap] != null;
        // The Dyson sphere is large and sits low, so the road runs toward it.
        planet.rectTransform.sizeDelta = Vector2.one * (isDyson[lap] ? 768f : 320f);
        Vector3 offset = isDyson[lap]
            ? new Vector3(240f - heading * PlanetPixelsPerDegree, 180f, 0f)
            : new Vector3(420f - heading * PlanetPixelsPerDegree, 250f, 0f);
        planet.rectTransform.localPosition = level * offset;
    }
}
