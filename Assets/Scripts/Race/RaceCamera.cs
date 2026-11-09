using UnityEngine;

// Detached chase camera. It sits behind the ship and looks up the road
// so bends swing the horizon before the car has finished turning into them.
public class RaceCamera : MonoBehaviour
{
    public static RaceCamera Instance { get; private set; }

    Transform target;
    GalacticaCoreController ship;
    Camera cam;
    Vector3 dampVelocity;
    float shake;
    bool snapped;

    public static void Shake(float amount)
    {
        if (Instance == null) return;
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
        Snap();
    }

    void LateUpdate()
    {
        if (target == null || RaceTrack.Instance == null) return;

        float z = target.position.z;
        float follow = 7.1f;
        float height = 2.75f;
        Vector3 lag = -target.right * (ship.LateralVelocity * 0.035f);
        Vector3 desired = target.position - target.forward * follow + Vector3.up * height + lag;

        if (!snapped)
        {
            transform.position = desired;
            snapped = true;
        }
        else
        {
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref dampVelocity, 0.09f);
        }

        float lookLateral = Mathf.Lerp(ship.LateralOffset, 0f, 0.55f);
        Vector3 look = RaceTrack.Instance.PositionOnRoad(z + 26f, lookLateral, 1.15f);
        Quaternion aim = Quaternion.LookRotation(look - transform.position, Vector3.up);
        float roll = ship.BankAngle * 0.5f;
        if (shake > 0f)
        {
            shake = Mathf.Max(0f, shake - Time.deltaTime * 1.4f);
            transform.position += Random.insideUnitSphere * (shake * 0.45f);
            roll += Random.Range(-shake, shake) * 4f;
        }

        aim *= Quaternion.Euler(0f, 0f, roll);
        float turn = 1f - Mathf.Exp(-10f * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, aim, turn);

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
