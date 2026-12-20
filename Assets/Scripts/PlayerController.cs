using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public Transform playerCamera;
    public float moveSpeed = 5f;
    public float turnSpeed = 120f;
    public float lookSpeed = 60f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;
    public float cameraDistance = 5f;

    private CharacterController controller;
    private InputAction moveAction, lookAction, jumpAction, viewAction;
    private float verticalVelocity;
    private float pitch = 15f;
    private bool isFirstPerson;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        // Keyboard for testing, gamepad paths for the on-screen controls
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        moveAction.AddBinding("<Gamepad>/leftStick");

        lookAction = new InputAction("Look", InputActionType.Value);
        lookAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        lookAction.AddBinding("<Gamepad>/rightStick");

        jumpAction = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");

        viewAction = new InputAction("ChangeView", InputActionType.Button, "<Keyboard>/v");
        viewAction.AddBinding("<Gamepad>/buttonNorth");
    }

    private void OnEnable()
    {
        moveAction.Enable();
        lookAction.Enable();
        jumpAction.Enable();
        viewAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
        lookAction.Disable();
        jumpAction.Disable();
        viewAction.Disable();
    }

    private void Update()
    {
        Look();
        Move();

        if (viewAction.WasPressedThisFrame())
            isFirstPerson = !isFirstPerson;
    }

    private void LateUpdate()
    {
        UpdateCamera();
    }

    private void Look()
    {
        Vector2 look = lookAction.ReadValue<Vector2>();
        transform.Rotate(0f, look.x * turnSpeed * Time.deltaTime, 0f);
        pitch = Mathf.Clamp(pitch - look.y * lookSpeed * Time.deltaTime, -30f, 45f);
    }

    private void Move()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();
        Vector3 direction = transform.right * input.x + transform.forward * input.y;
        direction = Vector3.ClampMagnitude(direction, 1f);

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        if (controller.isGrounded && jumpAction.WasPressedThisFrame())
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = direction * moveSpeed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }

    private void UpdateCamera()
    {
        Vector3 eyePosition = transform.position + Vector3.up * 0.6f;
        Quaternion rotation = Quaternion.Euler(pitch, transform.eulerAngles.y, 0f);

        Vector3 position = isFirstPerson
            ? eyePosition + transform.forward * 0.6f
            : eyePosition - rotation * Vector3.forward * cameraDistance;

        // If a wall is between the player and the camera, move the camera in front of the wall
        Vector3 back = position - eyePosition;
        if (!isFirstPerson && Physics.Raycast(eyePosition, back, out RaycastHit hit, back.magnitude, ~0, QueryTriggerInteraction.Ignore))
            position = hit.point - back.normalized * 0.2f;

        playerCamera.SetPositionAndRotation(position, rotation);
    }
}