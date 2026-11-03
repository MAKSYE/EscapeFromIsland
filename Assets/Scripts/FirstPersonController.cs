using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Посилання")]
    public Transform cameraTransform;

    [Header("Рух")]
    public float walkSpeed = 4f;
    public float runSpeed = 7f;
    public float crouchSpeed = 2f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Присідання")]
    public float crouchHeight = 1.4f;       // висота капсули в присіді
    public float crouchTransitionSpeed = 10f;
    public LayerMask obstacleMask = ~0;     // що вважається стелею

    [Header("Камера")]
    public float mouseSensitivity = 0.1f;
    public float maxLookAngle = 85f;

    private CharacterController controller;
    private float verticalVelocity;
    private float cameraPitch;

    private float standHeight;
    private Vector3 standCenter;
    private float standEyeY;
    private bool isCrouching;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        standHeight = controller.height;
        standCenter = controller.center;
        standEyeY = cameraTransform.localPosition.y;
        LockCursor(true);
    }

    void Update()
    {
        if (Keyboard.current == null || Mouse.current == null) return;

        // Esc звільняє курсор, клік мишею повертає його в гру
        if (Keyboard.current.escapeKey.wasPressedThisFrame) LockCursor(false);
        if (Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked
            && !InventoryUI.IsOpen)
            LockCursor(true);

        if (Cursor.lockState != CursorLockMode.Locked) return;

        HandleCrouch();
        Look();
        Move();
    }

    void HandleCrouch()
    {
        var kb = Keyboard.current;
        bool wantsCrouch = kb.leftCtrlKey.isPressed || kb.cKey.isPressed;

        if (wantsCrouch)
            isCrouching = true;
        else if (isCrouching && CanStandUp())
            isCrouching = false;

        // Плавна зміна висоти капсули; ноги лишаються на місці
        float targetHeight = isCrouching ? crouchHeight : standHeight;
        float h = Mathf.Lerp(controller.height, targetHeight, crouchTransitionSpeed * Time.deltaTime);
        if (Mathf.Abs(h - targetHeight) < 0.001f) h = targetHeight;

        float diff = standHeight - h;
        controller.height = h;
        controller.center = new Vector3(standCenter.x, standCenter.y - diff / 2f, standCenter.z);

        // Камера опускається разом з капсулою
        Vector3 camPos = cameraTransform.localPosition;
        camPos.y = standEyeY - diff;
        cameraTransform.localPosition = camPos;
    }

    // Перевірка, чи немає над головою перешкоди (щоб не встати в стелю)
    bool CanStandUp()
    {
        float radius = controller.radius * 0.9f;
        Vector3 origin = transform.position + controller.center + Vector3.up * (controller.height / 2f - controller.radius);
        float distance = (standHeight - controller.height) + 0.05f;
        return !Physics.SphereCast(origin, radius, Vector3.up, out _, distance, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    void Look()
    {
        Vector2 delta = Mouse.current.delta.ReadValue() * mouseSensitivity;

        // Поворот тіла вліво-вправо
        transform.Rotate(Vector3.up * delta.x);

        // Нахил камери вгору-вниз
        cameraPitch -= delta.y;
        cameraPitch = Mathf.Clamp(cameraPitch, -maxLookAngle, maxLookAngle);
        cameraTransform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    void Move()
    {
        var kb = Keyboard.current;

        float x = 0f, z = 0f;
        if (kb.wKey.isPressed) z += 1f;
        if (kb.sKey.isPressed) z -= 1f;
        if (kb.dKey.isPressed) x += 1f;
        if (kb.aKey.isPressed) x -= 1f;

        Vector3 input = new Vector3(x, 0f, z);
        input = Vector3.ClampMagnitude(input, 1f);

        float speed = walkSpeed;
        if (isCrouching) speed = crouchSpeed;
        else if (kb.leftShiftKey.isPressed) speed = runSpeed;

        Vector3 horizontal = transform.TransformDirection(input) * speed;

        // Гравітація та стрибок (у присіді стрибати не можна)
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        if (controller.isGrounded && !isCrouching && kb.spaceKey.wasPressedThisFrame)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = horizontal + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }

    void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
