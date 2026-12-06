using UnityEngine;

/// <summary>
/// Keeps the same horizontal width of the world visible on every screen
/// shape, so the game doesn't look zoomed out on wider (shorter) phones.
///
/// Setup: put this on the Camera. Design the camera the way you like it on
/// your reference device (the default is the iOS Notch Device, 1170x2532),
/// leave the camera's Field Of View (or Size, if orthographic) as it is
/// there, and set Reference Width / Height to that device's resolution.
/// On any other screen shape the camera is adjusted to show the same width.
/// Taller screens show a little more above and below; shorter ones a little
/// less.
///
/// Works for both perspective and orthographic cameras. Remember to design
/// with the Game/Simulator view set to the reference device.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraAspectFit : MonoBehaviour
{
    [Header("Reference screen the camera was designed on")]
    [SerializeField] private float referenceWidth = 1170f;
    [SerializeField] private float referenceHeight = 2532f;

    private Camera cam;
    private float designedFov;
    private float designedOrthoSize;
    private float lastAspect = -1f;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        designedFov = cam.fieldOfView;
        designedOrthoSize = cam.orthographicSize;
    }

    private void Start()
    {
        Apply();
    }

    private void Update()
    {
        // Cheap check. Only does work when the screen shape changes (device
        // rotation, or switching devices in the editor's Simulator).
        if (!Mathf.Approximately(cam.aspect, lastAspect))
        {
            Apply();
        }
    }

    private void Apply()
    {
        float aspect = cam.aspect;
        lastAspect = aspect;

        float referenceAspect = referenceWidth / referenceHeight;

        if (cam.orthographic)
        {
            // Visible width = size * 2 * aspect, so hold that constant.
            cam.orthographicSize = designedOrthoSize * referenceAspect / aspect;
        }
        else
        {
            // Horizontal FOV at the reference aspect, then the vertical FOV
            // that gives that same horizontal FOV at this aspect.
            float halfHorizontal = Mathf.Atan(Mathf.Tan(designedFov * 0.5f * Mathf.Deg2Rad) * referenceAspect);
            cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(halfHorizontal) / aspect) * Mathf.Rad2Deg;
        }
    }
}
