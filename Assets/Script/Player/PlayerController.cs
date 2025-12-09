using UnityEngine;
using UnityEngine.Audio;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;

    [Header("Climb Setting")]
    public float climbSpeed = 3f;
    public LayerMask climbableLayer;
    public Transform climbCheckPoint;
    public float climbCheckRadius = 0.5f;
    private bool isTouchingClimbable;
    private bool isClimbing;

    [Header("Jump Setting")]
    public float jumpForce = 7f;
    public LayerMask groundLayer;
    public Transform groundCheckPoint;
    public float groundCheckRadius = 0.2f;
    private bool isGrounded;

    [Header("Double Jump Setting")]
    public int maxJumpCount = 2;
    private int jumpCount = 0;

    [Header("Wall Setting")]
    public float wallSlideSpeed = 2f;
    public LayerMask wallLayer;
    public Transform wallCheckPoint;
    public float wallCheckDistance = 0.6f;
    private bool isTouchingWall;
    private bool isWallSliding;

    [Header("Wall Jump Setting")]
    public float wallJumpDirection = 0f;
    public float wallJumpHorizontalForce = 8f;
    public float wallJumpVerticalForce = 10f;

    [Header("Dash Setting")]
    public float dashSpeed = 7f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 0.1f;
    private float dashTimeLeft = 0f;
    private float lastDashTime = -10f;
    private Vector2 dashDirection;
    private bool isDashing = false;

    [Header("Unlock Skill")]
    public bool wallSkill;
    public bool doubleJumpSkill;
    public bool dashSkill;

    [Header("Audio Settings")]
    public AudioClip jumpSound;
    public AudioClip doubleJumpSound;
    public AudioClip wallJumpSound;
    public AudioClip dashSound;

    // Jump buffer
    private float jumpBufferTime = 0.1f;
    private float jumpBufferCounter = 0f;

    // Input
    float moveInput;
    private float climbInput;
    bool jumpInput;
    bool dashInput;
    bool touchingLeftWall;
    bool touchingRightWall;

    // Components
    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private AudioSource audioSource;

    // Coyote time for better jump feel
    private float coyoteTimeCounter = 0f;
    private float coyoteTime = 0.1f;

    // Dash state tracking
    private bool wasGroundedWhenDashStarted = false;
    private bool canJumpDuringDash = false;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();

        if (groundCheckPoint == null)
            groundCheckPoint = transform;
        if (wallCheckPoint == null)
            wallCheckPoint = transform;
        if (climbCheckPoint == null)
            climbCheckPoint = transform;
    }

    void Update()
    {
        GetInput();
        JumpBuffer();
        Flip();
        UpdateAnimation();
    }

    private void FixedUpdate()
    {
        Check();

        if (isDashing)
        {
            Dash();

            dashTimeLeft -= Time.fixedDeltaTime;
            if (dashTimeLeft <= 0)
            {
                EndDash();
            }
        }
        else if (isClimbing)
        {
            Climb();
        }
        else
        {
            Move();
            Jump();
            WallSlide();
        }
    }

    private void GetInput()
    {
        MoveInput();
        JumpInput();
        DashInput();
        ClimbInput();
    }

    // Input
    private void MoveInput()
    {
        moveInput = Input.GetAxis("Horizontal");
    }

    private void JumpInput()
    {
        jumpInput = Input.GetButtonDown("Jump");
    }

    private void DashInput()
    {
        dashInput = Input.GetButtonDown("Dash");
        if (dashInput && Time.time >= lastDashTime + dashCooldown && !isDashing && !isClimbing && dashSkill)
        {
            StartDash();
        }
    }

    private void ClimbInput()
    {
        climbInput = Input.GetAxis("Vertical");
        if (isTouchingClimbable && Mathf.Abs(climbInput) > 0.1f && !isClimbing)
        {
            StartClimbing();
        }
        if (isClimbing && jumpInput)
        {
            StopClimbing();
        }
    }

    private void JumpBuffer()
    {
        if (jumpInput)
        {
            jumpBufferCounter = jumpBufferTime;
        }
        else
        {
            jumpBufferCounter -= Time.deltaTime;
        }
    }

    // Coyote time - cho phép nhảy trong thời gian ngắn sau khi rời khỏi mặt đất
    private void HandleCoyoteTime()
    {
        if (isGrounded)
        {
            coyoteTimeCounter = coyoteTime;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }
    }

    // Start & End
    private void StartClimbing()
    {
        isClimbing = true;
        rb.gravityScale = 0;
        rb.linearVelocity = Vector2.zero;
    }

    private void StopClimbing()
    {
        isClimbing = false;
        rb.gravityScale = 1;
    }

    private void StartDash()
    {
        if (moveInput != 0 && dashSkill)
        {
            dashDirection = new Vector2(moveInput, 0).normalized;
        }
        else
        {
            dashDirection = spriteRenderer.flipX ? Vector2.left : Vector2.right;
        }
        isDashing = true;
        dashTimeLeft = dashDuration;
        lastDashTime = Time.time;
        rb.linearVelocity = dashDirection * dashSpeed;
        rb.gravityScale = 0;

        // Lưu trạng thái khi bắt đầu dash
        wasGroundedWhenDashStarted = isGrounded;
        canJumpDuringDash = wasGroundedWhenDashStarted; // Chỉ có thể nhảy nếu dash từ mặt đất

        // Phát âm thanh dash
        PlayDashSound();
    }

    private void EndDash()
    {
        isDashing = false;
        rb.gravityScale = 1;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x * 0.5f, rb.linearVelocity.y);
        canJumpDuringDash = false; // Reset khi kết thúc dash
    }

    // Check Ground Wall Climb
    private void Check()
    {
        // Ground Check
        isGrounded = Physics2D.OverlapCircle(groundCheckPoint.position, groundCheckRadius, groundLayer);

        // Reset jump count khi chạm đất hoặc trượt tường
        if (isGrounded || isWallSliding)
        {
            jumpCount = 0;
        }

        // Wall Check
        touchingLeftWall = Physics2D.Raycast(wallCheckPoint.position, Vector2.left, wallCheckDistance, wallLayer);
        touchingRightWall = Physics2D.Raycast(wallCheckPoint.position, Vector2.right, wallCheckDistance, wallLayer);
        isTouchingWall = touchingLeftWall || touchingRightWall;

        // WallSlide Check
        isWallSliding = false;
        if (isTouchingWall && !isGrounded && rb.linearVelocity.y < 0 && wallSkill)
        {
            if ((touchingLeftWall && moveInput < -0.1f) || (touchingRightWall && moveInput > 0.1f) && wallSkill)
            {
                isWallSliding = true;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x,
                    Mathf.Max(rb.linearVelocity.y, -wallSlideSpeed));
            }
        }

        // Climb Check
        isTouchingClimbable = Physics2D.OverlapCircle(climbCheckPoint.position, climbCheckRadius, climbableLayer);
        if (isClimbing && !isTouchingClimbable)
        {
            StopClimbing();
        }

        // Coyote time handling
        HandleCoyoteTime();
    }

    // Physics
    private void Move()
    {
        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);
    }

    private void Climb()
    {
        float verticalVelocity = climbInput * climbSpeed;
        if (Mathf.Abs(climbInput) < 0.1f)
        {
            verticalVelocity = 0;
        }
        rb.linearVelocity = new Vector2(moveInput * moveSpeed * 0.5f, verticalVelocity);
        if (jumpInput)
        {
            rb.linearVelocity = new Vector2(moveInput * jumpForce * 0.5f, jumpForce);
            PlayJumpSound();
            StopClimbing();
        }
    }

    private void Dash()
    {
        if (isDashing && dashSkill)
        {
            rb.linearVelocity = dashDirection * dashSpeed;
        }
    }

    private void Jump()
    {
        if (jumpBufferCounter > 0)
        {
            // Wall jump - ưu tiên cao nhất
            if (isWallSliding && wallSkill)
            {
                if (touchingLeftWall)
                {
                    wallJumpDirection = 1f;
                }
                else if (touchingRightWall)
                {
                    wallJumpDirection = -1f;
                }

                rb.linearVelocity = new Vector2(wallJumpHorizontalForce * wallJumpDirection, wallJumpVerticalForce);
                isWallSliding = false;
                jumpBufferCounter = 0f;
                jumpCount = 1;

                PlayJumpSound();
                // Kết thúc dash nếu đang dash
                if (isDashing && dashSkill)
                {
                    EndDash();
                }
                return;
            }

            // Kiểm tra xem có thể nhảy không
            bool canJump = false;

            // Kiểm tra điều kiện nhảy
            if (isGrounded || coyoteTimeCounter > 0f)
            {
                // Nhảy bình thường từ mặt đất
                canJump = true;
                jumpCount = 1;
            }
            else if (jumpCount < maxJumpCount && doubleJumpSkill)
            {
                // Double jump
                canJump = true;
                jumpCount++;
            }

            // Kiểm tra nếu đang dash
            if (isDashing && dashSkill)
            {
                // Chỉ có thể nhảy trong dash nếu dash được bắt đầu từ mặt đất
                if (canJumpDuringDash && canJump && dashSkill)
                {
                    // Tính toán vận tốc nhảy
                    float jumpVelocity = jumpForce;

                    // Giữ hướng dash khi nhảy
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpVelocity);
                    PlayJumpSound();
                    EndDash(); // Kết thúc dash sau khi nhảy

                    jumpBufferCounter = 0f;
                    coyoteTimeCounter = 0f;
                }
                // Nếu đang dash trên không, không cho nhảy
                return;
            }

            // Thực hiện nhảy nếu có thể và không đang dash
            if (canJump)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                PlayJumpSound();
                jumpBufferCounter = 0f;
                coyoteTimeCounter = 0f;
            }
        }
    }

    private void WallSlide()
    {
        if (isTouchingWall && !isGrounded && moveInput != 0 && rb.linearVelocity.y < 0 && !isClimbing && wallSkill)
        {
            if (isWallSliding && wallSkill)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -wallSlideSpeed));
            }
        }
    }

    private void Flip()
    {
        if (spriteRenderer != null && !isDashing && !isClimbing)
        {
            if (moveInput > 0.01f)
            {
                spriteRenderer.flipX = false;
            }
            else if (moveInput < -0.1f)
            {
                spriteRenderer.flipX = true;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        isGrounded = true;
        animator.SetBool("isJumping", !isGrounded);

        if (collision.CompareTag("WallSkill"))
        {
            wallSkill = true;
            collision.gameObject.SetActive(false);
            WallSkillCount.AddScore(1);
        }
        if (collision.CompareTag("DoubleJumpSkill"))
        {
            doubleJumpSkill = true;
            collision.gameObject.SetActive(false);
            DoubleJumpSkillCount.AddScore(1);
        }
        if (collision.CompareTag("DashSkill"))
        {
            dashSkill = true;
            collision.gameObject.SetActive(false);
            DashSkillCount.AddScore(1);
        }
    }

    private void UpdateAnimation()
    {
        // Move & Jump Animation
        animator.SetFloat("xVelocity", Mathf.Abs(rb.linearVelocity.x));
        animator.SetFloat("yVelocity", rb.linearVelocity.y);
        animator.SetFloat("climbSpeed", rb.linearVelocity.y);
        animator.SetBool("isJumping", !isGrounded);
        // Dash Animation
        animator.SetBool("isDashing", isDashing);
        // Wall Slide Animation
        animator.SetBool("isWallSliding", isWallSliding);
        // Climb Animation
        animator.SetBool("isClimbing", !isGrounded);
    }

    private void PlayJumpSound()
    {
        if (audioSource == null) return;

        // Chọn âm thanh dựa trên loại nhảy
        if (isWallSliding && wallSkill)
        {
            if (wallJumpSound != null)
                audioSource.PlayOneShot(wallJumpSound);
        }
        else if (jumpCount > 1 && doubleJumpSkill)
        {
            if (doubleJumpSound != null)
                audioSource.PlayOneShot(doubleJumpSound);
        }
        else
        {
            if (jumpSound != null)
                audioSource.PlayOneShot(jumpSound);
        }
    }

    private void PlayDashSound()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                return;
        }

        if (dashSound != null)
        {
            audioSource.PlayOneShot(dashSound);
        }
    }
}