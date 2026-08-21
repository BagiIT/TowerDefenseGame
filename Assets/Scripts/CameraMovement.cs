using UnityEngine;
using UnityEngine.InputSystem;

public class CameraMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 10f;
    [SerializeField] private float sprintMultiplier = 3f;
    [SerializeField] private float climbSpeed = 8f;

    [Header("Look")]
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private bool holdRightMouseToLook = true;
    [SerializeField] private float minPitch = -89f;
    [SerializeField] private float maxPitch = 89f;

    private float yaw;
    private float pitch;

    private InputSystem_Actions input;

    private void Awake()
    {
        input = new InputSystem_Actions();
    }

    private void OnEnable()
    {
        input.Enable();
    }

    private void OnDisable()
    {
        input.Disable();
    }

    private void Start()
    {
        Vector3 euler = transform.rotation.eulerAngles;
        yaw = euler.y;
        pitch = NormalizePitch(euler.x);
    }

    private void Update()
    {
        HandleLook();
        HandleMovement();
    }

    private void HandleLook()
    {
        bool isLooking = !holdRightMouseToLook ||
                         Mouse.current.rightButton.isPressed;

        if (!isLooking)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        Vector2 mouseDelta = input.Player.Look.ReadValue<Vector2>();

        yaw += mouseDelta.x * mouseSensitivity;
        pitch -= mouseDelta.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void HandleMovement()
    {
        float speed = moveSpeed;

        if (input.Player.Sprint.IsPressed())
            speed *= sprintMultiplier;

        Vector2 moveInput = input.Player.Move.ReadValue<Vector2>();

        Vector3 move =
            transform.forward * moveInput.y +
            transform.right * moveInput.x;

        float verticalInput = 0f;

        if (Keyboard.current.eKey.isPressed)
            verticalInput += 1f;

        if (Keyboard.current.qKey.isPressed)
            verticalInput -= 1f;

        Vector3 vertical = Vector3.up * (verticalInput * climbSpeed);

        if (move.sqrMagnitude > 1f)
            move.Normalize();

        transform.position +=
            (move * speed + vertical) * Time.deltaTime;
    }

    private float NormalizePitch(float angle)
    {
        while (angle > 180f)
            angle -= 360f;

        return angle;
    }
}

