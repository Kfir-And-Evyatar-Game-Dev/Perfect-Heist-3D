using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>How the burglar is moving right now (it decides how much noise they make).</summary>
public enum MoveMode { Still, Sneak, Walk, Run }

/// <summary>
/// Moves the burglar with the keyboard using a CharacterController, like the course's
/// CharacterKeyboardMover: W/S/A/D move relative to where the camera looks (the 2D keys
/// are turned into a 3D direction on the ground), Shift runs, C or Ctrl sneaks (slower,
/// quieter and lower). Gravity keeps the burglar on the ground and on the stairs.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerMover : MonoBehaviour
{
    [Tooltip("The camera whose direction defines 'forward'.")]
    public Transform cameraTransform;

    [Header("Speeds (meters per second)")]
    public float walkSpeed = 3.5f;
    public float runSpeed = 6.5f;
    public float sneakSpeed = 1.8f;

    [Tooltip("How fast the body turns toward the moving direction (degrees per second).")]
    public float turnSpeed = 720f;

    public float gravity = 20f;
    const float GroundStick = 1f; // a small push down keeps the controller grounded on slopes

    [Header("Sneaking")]
    [Tooltip("Height of the body while sneaking (a lower body is harder to see over cover).")]
    public float sneakHeight = 1.1f;

    [Tooltip("The visible body, squashed down while sneaking.")]
    public Transform body;

    public MoveMode Mode { get; private set; }

    /// <summary>When false (menus, caught, escaped), the burglar does not move.</summary>
    public bool InputEnabled { get; set; } = true;

    CharacterController controller;
    float standHeight;
    float verticalSpeed;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        standHeight = controller.height;
    }

    void Update()
    {
        Vector2 keys = InputEnabled ? ReadMoveKeys() : Vector2.zero;
        bool sneaking = InputEnabled && (IsPressed(Keyboard.current?.cKey) || IsPressed(Keyboard.current?.leftCtrlKey));
        bool running = InputEnabled && !sneaking && IsPressed(Keyboard.current?.leftShiftKey);

        SetBodyHeight(sneaking ? sneakHeight : standHeight);

        Vector3 direction = DirectionOnGround(keys);
        float speed = sneaking ? sneakSpeed : running ? runSpeed : walkSpeed;
        Mode = direction == Vector3.zero ? MoveMode.Still : sneaking ? MoveMode.Sneak : running ? MoveMode.Run : MoveMode.Walk;

        if (direction != Vector3.zero)
        {
            Quaternion facing = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, turnSpeed * Time.deltaTime);
        }

        verticalSpeed = controller.isGrounded ? -GroundStick : verticalSpeed - gravity * Time.deltaTime;
        Vector3 velocity = direction * speed + Vector3.up * verticalSpeed;
        controller.Move(velocity * Time.deltaTime);
    }

    static Vector2 ReadMoveKeys()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return Vector2.zero;
        float x = (IsPressed(k.dKey) || IsPressed(k.rightArrowKey) ? 1f : 0f) - (IsPressed(k.aKey) || IsPressed(k.leftArrowKey) ? 1f : 0f);
        float y = (IsPressed(k.wKey) || IsPressed(k.upArrowKey) ? 1f : 0f) - (IsPressed(k.sKey) || IsPressed(k.downArrowKey) ? 1f : 0f);
        return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
    }

    static bool IsPressed(UnityEngine.InputSystem.Controls.KeyControl key) => key != null && key.isPressed;

    /// <summary>Turns the 2D keys into a direction on the ground, relative to the camera's heading.</summary>
    Vector3 DirectionOnGround(Vector2 keys)
    {
        if (keys == Vector2.zero) return Vector3.zero;
        Transform view = cameraTransform != null ? cameraTransform : transform;
        Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(view.right, Vector3.up).normalized;
        return Vector3.ClampMagnitude(forward * keys.y + right * keys.x, 1f);
    }

    void SetBodyHeight(float height)
    {
        if (Mathf.Approximately(controller.height, height)) return;
        controller.height = height;
        controller.center = new Vector3(0f, height / 2f, 0f);
        if (body != null) body.localScale = new Vector3(1f, height / standHeight, 1f);
    }

    /// <summary>The middle of the body (what the guards look at).</summary>
    public Vector3 Chest => transform.position + Vector3.up * (controller.height * 0.6f);

    /// <summary>Puts the burglar at a point (the CharacterController must be off while teleporting).</summary>
    public void Teleport(Vector3 position, Quaternion rotation)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        controller.enabled = true;
    }
}
