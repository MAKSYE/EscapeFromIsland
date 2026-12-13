using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Посилання")]
    public Transform cameraTransform;
    public Animator characterAnimator;

    [Header("Рух")]
    public float walkSpeed = 4f;
    public float runSpeed = 7f;
    public float crouchSpeed = 2f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Присідання")]
    public float crouchHeight = 1.4f;
    public float crouchTransitionSpeed = 10f;
    public LayerMask obstacleMask = ~0;

    [Header("Камера")]
    public float mouseSensitivity = 0.1f;
    public float maxLookAngle = 85f;

    [Header("Фізика")]
    public float pushSpeed = 2f;

    private CharacterController controller;
    private float verticalVelocity;
    private float cameraPitch;

    private float standHeight;
    private Vector3 standCenter;
    private float standEyeY;
    private float standEyeZ;
    private bool isCrouching;
    private Vector3 enemyPush;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        standHeight = controller.height;
        standCenter = controller.center;
        standEyeY = cameraTransform.localPosition.y;
        standEyeZ = cameraTransform.localPosition.z;
        LockCursor(true);
    }

    void Update()
    {
        if (Keyboard.current == null || Mouse.current == null) return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame) LockCursor(false);
            if (Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked
            && !InventoryUI.IsOpen
            && (GameManager.Instance == null || GameManager.Instance.State == GameState.Playing))
            LockCursor(true);

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            // Меню чи інвентар відкриті: вводу немає, але гравітація й анімація тривають
            ApplyGravityOnly();
            return;
        }

        HandleCrouch();
        Look();
        Move();
    }

        void ApplyGravityOnly()
    {
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity += gravity * Time.deltaTime;
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);

        if (characterAnimator != null)
        {
            characterAnimator.SetFloat("Speed", 0f, 0.05f, Time.deltaTime);
            characterAnimator.SetBool("IsGrounded", controller.isGrounded);
        }
    }

    void HandleCrouch()
    {
        var kb = Keyboard.current;
        bool wantsCrouch = kb.leftCtrlKey.isPressed || kb.cKey.isPressed;

        if (wantsCrouch)
            isCrouching = true;
        else if (isCrouching && CanStandUp())
            isCrouching = false;

        float targetHeight = isCrouching ? crouchHeight : standHeight;
        float h = Mathf.Lerp(controller.height, targetHeight, crouchTransitionSpeed * Time.deltaTime);
        if (Mathf.Abs(h - targetHeight) < 0.001f) h = targetHeight;

        float diff = standHeight - h;
        controller.height = h;
        controller.center = new Vector3(standCenter.x, standCenter.y - diff / 2f, standCenter.z);

        Vector3 camPos = cameraTransform.localPosition;
        camPos.y = standEyeY - diff;
        cameraTransform.localPosition = camPos;
    }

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

        transform.Rotate(Vector3.up * delta.x);

        cameraPitch -= delta.y;
        cameraPitch = Mathf.Clamp(cameraPitch, -maxLookAngle, maxLookAngle);
        cameraTransform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);

        float lookDownFactor = Mathf.Clamp01(cameraPitch / maxLookAngle);
        Vector3 camPos = cameraTransform.localPosition;
        camPos.z = Mathf.Lerp(standEyeZ, standEyeZ + 0.18f, lookDownFactor);
        cameraTransform.localPosition = camPos;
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

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        if (controller.isGrounded && !isCrouching && kb.spaceKey.wasPressedThisFrame)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            if (characterAnimator != null)
                characterAnimator.SetTrigger("Jump");
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = horizontal + enemyPush + Vector3.up * verticalVelocity;
        enemyPush = Vector3.zero;
        controller.Move(velocity * Time.deltaTime);

        if (characterAnimator != null)
        {
            float targetSpeed = input.magnitude * speed;
            characterAnimator.SetFloat("Speed", targetSpeed, 0.05f, Time.deltaTime);
            characterAnimator.SetBool("IsGrounded", controller.isGrounded);
            characterAnimator.SetBool("IsCrouching", isCrouching);
        }
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.collider.GetComponentInParent<EnemyAI>() != null)
        {
            float playerFeetY = transform.position.y + controller.center.y - (controller.height / 2f);
            if (playerFeetY > hit.collider.transform.position.y + 0.25f)
            {
                Vector3 slideDir = transform.position - hit.collider.transform.position;
                slideDir.y = 0f;
                if (slideDir.sqrMagnitude < 0.001f)
                    slideDir = -transform.forward;

                enemyPush = slideDir.normalized * 8f;
            }
            return;
        }

        Rigidbody body = hit.collider.attachedRigidbody;
        if (body == null || body.isKinematic) return;

        if (hit.moveDirection.y < -0.3f) return;

        Vector3 push = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z) * pushSpeed;
        Vector3 v = body.linearVelocity;
        body.linearVelocity = new Vector3(push.x, v.y, push.z);
    }

    void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}