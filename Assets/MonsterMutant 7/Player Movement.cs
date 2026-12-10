using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    private PlayerControls playerControls;

    public Transform target;

    public float walkSpeed = 2f;
    public float sprintSpeed = 7f;
    public float rotationSpeed = 10f;

    [Header("Gravity")]
    public float gravity = -20f;
    public float groundedStickVelocity = -2f;
    private float verticalVelocity;

    private CharacterController controller;

    private Vector2 moveInput;

    private Animator animator;

    public bool isSprinting;

    // these are the values of each animation (walk/run) in blend tree
    float walkBlend = 0.5f;
    float runBlend = 1f;

    // jumping values
    public bool isJumping;

    [Tooltip("How long the jump pose lasts (match your jump clip's length). The jump ends after this time even if the key is still held.")]
    public float jumpDuration = 0.8f;

    [Tooltip("Multiplier on move speed while in the air. 1 = same as ground speed.")]
    [Range(0.1f, 3f)]
    public float jumpMoveSpeedMultiplier = 1.3f;

    [Header("Jump Wind-Up")]
    [Tooltip("Seconds at the start of the jump where the character plants/crouches before launching forward.")]
    public float jumpWindUpDuration = 0.15f;
    [Range(0f, 1f)]
    [Tooltip("Speed multiplier during the wind-up phase. 0 = completely planted, 0.2 = slight forward lean.")]
    public float jumpWindUpSpeedMultiplier = 0f;

    private float jumpTimer;

    // attack values
    public bool isAttacking;
    public ComboController combo;

    // Camera
    private Transform cameraTransform;

    void Start()
    {
        animator = GetComponentInChildren<Animator>();
        cameraTransform = Camera.main.transform;
        controller = GetComponent<CharacterController>();
    }

    private void Awake()
    {
        playerControls = new PlayerControls();

        playerControls.Player.SprintStart.performed += x => SprintPressed();
        playerControls.Player.SprintFinish.performed += x => SprintReleased();

        playerControls.Player.Jump.performed += x => JumpPressed();
        playerControls.Player.Attack.performed += x => AttackPressed();
    }

    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    private void OnEnable()
    {
        playerControls.Enable();
    }

    private void OnDisable()
    {
        playerControls.Disable();
    }

    void Update()
    {
        // End the jump when its time is up, even if the key is still held
        if (isJumping)
        {
            jumpTimer += Time.deltaTime;
            if (jumpTimer >= jumpDuration) isJumping = false;
        }

        // MoveX = 1 selects the jump pose in the blend tree; 0 is normal locomotion.
        float blendTime = 0.1f;
        float moveX = isJumping ? 1f : 0f;
        animator.SetFloat("MoveX", moveX, blendTime, Time.deltaTime);

        // Locomotion animation is held at 0 during jumps/attacks (the jump/attack pose plays instead)
        float blend = isSprinting ? runBlend : walkBlend;
        float moveY = (isJumping || isAttacking) ? 0f : moveInput.magnitude * blend;
        animator.SetFloat("MoveY", moveY, blendTime, Time.deltaTime);

        // Camera's forward and right, flattened onto the ground
        Vector3 camForward = cameraTransform.forward;
        Vector3 camRight = cameraTransform.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 direction = camForward * moveInput.y + camRight * moveInput.x;
        direction = Vector3.ClampMagnitude(direction, 1f);

        // Update vertical velocity using CharacterController.isGrounded
        if (controller != null)
        {
            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = groundedStickVelocity;
            }
            else
            {
                verticalVelocity += gravity * Time.deltaTime;
            }
        }

        // Movement lock: only attacks plant the character.
        Vector3 horizontalMove = Vector3.zero;
        if (!isAttacking)
        {
            float speed = isSprinting ? sprintSpeed : walkSpeed;
            if (isJumping)
            {
                if (jumpTimer < jumpWindUpDuration)
                    speed *= jumpWindUpSpeedMultiplier;
                else
                    speed *= jumpMoveSpeedMultiplier;
            }

            horizontalMove = direction * speed;

            if (direction != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);

                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime
                );
            }
        }

        // Combine horizontal movement and downward gravity into a single Move call
        Vector3 totalVelocity = horizontalMove + Vector3.up * verticalVelocity;
        if (controller != null) controller.Move(totalVelocity * Time.deltaTime);
        else transform.position += totalVelocity * Time.deltaTime;
    }

    private void SprintPressed()
    {
        isSprinting = true;
    }

    private void SprintReleased()
    {
        isSprinting = false;
    }

    private void JumpPressed()
    {
        if (isJumping || isAttacking) return;

        isJumping = true;
        jumpTimer = 0f;

        animator.SetFloat("MoveX", 1f);
        animator.SetFloat("MoveY", 0f);
        animator.Play("Blend Tree", 0, 0f);
    }

    private void AttackPressed()
    {
        if (isJumping) return;

        if (combo != null) combo.RequestAttack();
    }
}