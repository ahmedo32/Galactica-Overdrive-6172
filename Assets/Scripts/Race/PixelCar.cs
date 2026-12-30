using UnityEngine;

/// <summary>
/// Replaces a car's cube model with a flat pixel sprite that faces the camera.
/// Sprite sheets in Assets/Resources/Sprites named after the racer are used first:
/// 7 columns from full left to full right, rows for exhaust A, exhaust B and boost.
/// To use bought art, add a rear-view PNG to Assets/Resources/Cars named after the
/// racer: player, warden, gumiho, dokkaebi or halla.
/// </summary>
[DefaultExecutionOrder(200)]
public class PixelCar : MonoBehaviour
{
    const float WorldWidth = 2.3f;
    const float Lift = 0.25f;

    const int SheetColumns = 7;
    const int SheetRows = 3;
    const float SheetPixelsPerUnit = 96f / WorldWidth;
    const float DegreesPerFrame = 8f;
    const float RideHeight = 0.5f;
    const float ExhaustFps = 14f;

    // Left half of each rear view; the right half mirrors it.
    static readonly string[] PlayerArt =
    {
        "..........KKKKKK",
        ".........KGGGGGg",
        "........KGGgGGGG",
        "........KGgGGGGG",
        ".......KHHHHHHHH",
        "K.....KBBBBBBBBB",
        "KHK..KBBBBBBBBBB",
        "KBHKKBBBBBSSSSSS",
        "KBBBHHHHBSMMMMMM",
        "KBBBBBBBBRRRSMMM",
        "KSBBBBSSSSSSSSSS",
        "KSSKKMMMMMMMSKKK",
        ".KK.KMFFFFMK....",
        ".....KFEEFK.....",
        "......KFFK......"
    };

    static readonly string[] SleekArt =
    {
        "..K.............",
        ".KHK........KKKK",
        ".KBK......KKGGGg",
        ".KBBK....KGGgGGG",
        ".KBBK...KHHHHHHH",
        "..KBBKKKBBBBBBBB",
        "..KBBHHHBBBBBBBB",
        "KKKBBBBBBBSSSSSS",
        "KHHBBBBBSMMMMMMM",
        "KBBBSSSSSRRSMMMM",
        "KSSSKKSSSSSSSSSS",
        ".KKK..KMFFMKKKKK",
        ".......KEEK....."
    };

    static readonly string[] HeavyArt =
    {
        "........KKKKKKKK",
        ".......KSGGGGGGg",
        ".......KSGGgGGGG",
        ".KKK..KHHHHHHHHH",
        "KHHHKKBBBBBBBBBB",
        "KBBBKBBBBBBBBBBB",
        "KBSBKHHHHHHHHHHH",
        "KBSBKBSSSSSSSSSS",
        "KBSBKBMMMMMMMMMM",
        "KBBBKBRRRMKMKMKM",
        "KSSSKSSSSSSSSSSS",
        "KMFMKKMMMMKKKKKK",
        "KFEFK.KFFK......",
        ".KFK...KK......."
    };

    static Material material;

    SpriteRenderer sprite;
    Sprite normal;
    Sprite white;
    Renderer source;
    RivalCar rival;
    GalacticaCoreController driver;
    Sprite[] frames;
    Sprite[] hitFrames;

    /// <param name="body">The mesh whose visibility the sprite copies, so damage blinking still shows.</param>
    public static void Attach(GameObject car, Renderer body, string id, Color color)
    {
        if (car.GetComponent<PixelCar>() != null) return;
        car.AddComponent<PixelCar>().Build(body, id, color);
    }

    void Build(Renderer body, string id, Color color)
    {
        source = body;
        rival = GetComponent<RivalCar>();
        driver = GetComponent<GalacticaCoreController>();
        foreach (MeshRenderer mesh in GetComponentsInChildren<MeshRenderer>(true))
            mesh.forceRenderingOff = true;

        Texture2D sheet = Resources.Load<Texture2D>("Sprites/" + id);
        Texture2D custom = Resources.Load<Texture2D>("Cars/" + id);
        if (sheet != null)
        {
            frames = Slice(sheet, SheetColumns, SheetRows, SheetPixelsPerUnit, new Vector2(0.5f, 0f));
            Texture2D hit = Resources.Load<Texture2D>("Sprites/" + id + "_hit");
            if (hit != null) hitFrames = Slice(hit, SheetColumns, 1, SheetPixelsPerUnit, new Vector2(0.5f, 0f));
            normal = frames[SheetColumns / 2];
            white = normal;
        }
        else if (custom != null)
        {
            normal = ToSprite(custom);
            white = normal;
        }
        else
        {
            string[] art = id == "player" ? PlayerArt : id == "gumiho" || id == "dokkaebi" ? SleekArt : HeavyArt;
            Color glow = id == "player" ? DemoMaterials.Cyan : DemoMaterials.Amber;
            normal = ToSprite(Draw(art, color, glow, false));
            white = ToSprite(Draw(art, color, glow, true));
        }

        // Kept outside the car, whose uneven scale would skew a rotating child.
        sprite = new GameObject(id + " sprite").AddComponent<SpriteRenderer>();
        if (material == null) material = new Material(Shader.Find("Sprites/Default"));
        sprite.sharedMaterial = material;
        sprite.sprite = normal;
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null || sprite == null) return;

        if (frames != null)
        {
            UpdateSheet(cam);
            return;
        }

        float steer = Mathf.DeltaAngle(cam.transform.eulerAngles.y, transform.eulerAngles.y);
        float lean = Mathf.DeltaAngle(0f, transform.eulerAngles.z) - Mathf.Clamp(steer * 0.4f, -8f, 8f);
        sprite.transform.SetPositionAndRotation(
            transform.position + Vector3.up * Lift,
            cam.transform.rotation * Quaternion.Euler(0f, 0f, lean));
        sprite.enabled = source == null || source.enabled;
        sprite.sprite = rival != null && rival.IsFlashing ? white : normal;
    }

    void UpdateSheet(Camera cam)
    {
        // The frame depends on the angle the car is seen from, so cars in the
        // outer lanes and in curves also show their side.
        Vector3 toCar = transform.position - cam.transform.position;
        float viewYaw = Mathf.Atan2(toCar.x, toCar.z) * Mathf.Rad2Deg;
        float turn = Mathf.DeltaAngle(viewYaw, transform.eulerAngles.y);
        int middle = SheetColumns / 2;
        int column = Mathf.Clamp(middle + Mathf.RoundToInt(turn / DegreesPerFrame), 0, SheetColumns - 1);

        bool boosting = driver != null && driver.IsBoosting;
        int row = boosting ? 2 : (int)(Time.time * ExhaustFps) % 2;
        bool flashing = rival != null && rival.IsFlashing && hitFrames != null;

        float lean = Mathf.DeltaAngle(0f, transform.eulerAngles.z);
        sprite.transform.SetPositionAndRotation(
            transform.position + Vector3.down * (RideHeight - 0.05f),
            cam.transform.rotation * Quaternion.Euler(0f, 0f, lean));
        sprite.enabled = source == null || source.enabled;
        sprite.sprite = flashing ? hitFrames[column] : frames[row * SheetColumns + column];
    }

    /// <summary>Cuts a sheet into sprites, left to right and top to bottom.</summary>
    public static Sprite[] Slice(Texture2D sheet, int columns, int rows, float pixelsPerUnit, Vector2 pivot)
    {
        int width = sheet.width / columns;
        int height = sheet.height / rows;
        var result = new Sprite[columns * rows];
        for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
                result[row * columns + column] = Sprite.Create(sheet,
                    new Rect(column * width, sheet.height - (row + 1) * height, width, height),
                    pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
        return result;
    }

    void OnEnable()
    {
        if (sprite != null) sprite.gameObject.SetActive(true);
    }

    void OnDisable()
    {
        if (sprite != null) sprite.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (sprite != null) Destroy(sprite.gameObject);
    }

    static Sprite ToSprite(Texture2D texture)
    {
        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), texture.width / WorldWidth);
    }

    static Texture2D Draw(string[] art, Color body, Color glow, bool silhouette)
    {
        int half = art[0].Length;
        var texture = new Texture2D(half * 2, art.Length, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int row = 0; row < art.Length; row++)
        {
            for (int x = 0; x < half * 2; x++)
            {
                char code = art[row][x < half ? x : half * 2 - 1 - x];
                Color pixel = code == '.' ? Color.clear
                    : silhouette ? Color.white
                    : Shade(code, body, glow);
                texture.SetPixel(x, art.Length - 1 - row, pixel);
            }
        }

        texture.Apply();
        return texture;
    }

    static Color Shade(char code, Color body, Color glow)
    {
        switch (code)
        {
            case 'B': return body;
            case 'S': return new Color(body.r * 0.55f, body.g * 0.55f, body.b * 0.65f);
            case 'H': return Color.Lerp(body, Color.white, 0.5f);
            case 'G': return new Color(0.09f, 0.11f, 0.24f);
            case 'g': return new Color(0.55f, 0.85f, 1f);
            case 'M': return new Color(0.2f, 0.19f, 0.3f);
            case 'R': return new Color(1f, 0.2f, 0.3f);
            case 'F': return glow;
            case 'E': return Color.white;
            default: return new Color(0.03f, 0.02f, 0.07f);
        }
    }
}
