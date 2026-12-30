using UnityEngine;

// Detached chase camera. It sits behind the ship along the road and always
// faces the road direction, so steering never swings the view.
public class RaceCamera : MonoBehaviour
{
    public static RaceCamera Instance { get; private set; }

    const float Pitch = 3.6f;
    const float MaxRoll = 5f;

    Transform target;
    GalacticaCoreController ship;
    Camera cam;
    Vector3 dampVelocity;
    float shake;
    bool snapped;

    public static void Shake(float amount)
    {
        if (Instance == null || !GameSettings.ScreenShake) return;
        Instance.shake = Mathf.Max(Instance.shake, amount);
    }

    public void Follow(GalacticaCoreController driver)
    {
        Instance = this;
        ship = driver;
        target = driver.transform;
        cam = GetComponent<Camera>();
        if (cam == null) cam = gameObject.AddComponent<Camera>();

        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.backgroundColor = DemoMaterials.Sky;
        cam.nearClipPlane = 0.15f;
        cam.farClipPlane = 800f;
        SpaceSky.Attach(cam, driver);
        Snap();
    }

    void LateUpdate()
    {
        if (target == null || RaceTrack.Instance == null) return;

        float z = ship.Distance;
        float follow = 7.1f;
        float height = 2.75f;
        float heading = RaceTrack.Instance.HeadingDegrees(z);
        Vector3 roadForward = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
        Vector3 lag = -RaceTrack.Instance.Right(z) * (ship.LateralVelocity * 0.035f);
        Vector3 desired = target.position - roadForward * follow + Vector3.up * height + lag;

        if (!snapped)
        {
            transform.position = desired;
            snapped = true;
        }
        else
        {
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref dampVelocity, 0.09f);
        }

        float roll = ship.BankAngle * 0.5f;
        if (shake > 0f)
        {
            shake = Mathf.Max(0f, shake - Time.deltaTime * 1.4f);
            transform.position += Random.insideUnitSphere * (shake * 0.45f);
            roll += Random.Range(-shake, shake) * 4f;
        }

        transform.rotation = Quaternion.Euler(Pitch, heading, Mathf.Clamp(roll, -MaxRoll, MaxRoll));

        if (cam == null) return;
        float fov = Mathf.Lerp(63f, 76f, ship.Speed01);
        if (ship.IsDrafting) fov += 4f;
        if (ship.IsBoosting) fov += 6f;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-5f * Time.deltaTime));
    }

    void Snap()
    {
        if (target == null) return;
        transform.SetPositionAndRotation(
            target.position - target.forward * 7.1f + Vector3.up * 2.75f,
            Quaternion.LookRotation(target.forward, Vector3.up));
        snapped = true;
        if (cam != null) cam.fieldOfView = 64f;
    }
}
