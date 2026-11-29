using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// A camera that orbits behind the burglar. Moving the mouse turns it around (horizontal
/// angle) and up and down (vertical angle, clamped). If a wall or the ceiling is between
/// the burglar and the camera, the camera moves closer (a sphere cast), so it never looks
/// through walls inside the store.
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;

    [Tooltip("Height above the burglar's feet that the camera looks at.")]
    public float targetHeight = 1.5f;

    public float distance = 5.5f;
    public float minDistance = 0.8f;

    [Tooltip("Degrees turned per pixel of mouse movement.")]
    public float mouseSensitivity = 0.15f;

    [Tooltip("Lowest and highest vertical angle, in degrees.")]
    public Vector2 pitchLimits = new Vector2(-15f, 65f);

    [Tooltip("Radius of the sphere that keeps the camera out of walls.")]
    public float collisionRadius = 0.25f;

    [Tooltip("Layers the camera bumps into (not the characters).")]
    public LayerMask collisionLayers = ~(1 << IgnoreRaycastLayer);
    const int IgnoreRaycastLayer = 2;

    /// <summary>When false (menus), the mouse doesn't turn the camera.</summary>
    public bool InputEnabled { get; set; } = true;

    public float Yaw { get; set; }
    const float StartPitch = 20f; // degrees, looking slightly down at the burglar
    float pitch = StartPitch;

    void LateUpdate()
    {
        if (target == null) return;

        if (InputEnabled && Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            Yaw += delta.x * mouseSensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, pitchLimits.x, pitchLimits.y);
        }

        Quaternion rotation = Quaternion.Euler(pitch, Yaw, 0f);
        Vector3 focus = target.position + Vector3.up * targetHeight;
        Vector3 back = rotation * Vector3.back;

        float d = distance;
        if (Physics.SphereCast(focus, collisionRadius, back, out RaycastHit hit, distance, collisionLayers, QueryTriggerInteraction.Ignore))
            d = Mathf.Max(minDistance, hit.distance);

        transform.SetPositionAndRotation(focus + back * d, rotation);
    }
}
