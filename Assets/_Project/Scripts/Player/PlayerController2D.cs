using UnityEngine;
using PixelAdventure2D.Core;

namespace PixelAdventure2D.Player
{
    /// <summary>
    /// Điều khiển Nhân vật 2D Platformer với Máy Trạng Thái (FSM) 7 hoạt ảnh:
    /// Idle, Run, Jump, Double Jump, Fall, Wall Jump/Slide, Hit.
    /// Tích hợp Coyote Time, Jump Buffer, Air Dash, tương tác mặt băng/bùn và đổi nhân vật thời gian thực.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SpriteSheetAnimator2D))]
    public class PlayerController2D : MonoBehaviour
    {
        private Rigidbody2D rb;
        private BoxCollider2D boxCol;
        private SpriteRenderer spriteRenderer;
        private SpriteSheetAnimator2D animator;
        private PlayerHealth2D health;

        private CharacterProfile activeProfile;
        public CharacterProfile ActiveProfile => activeProfile;

        // Các dải frame hoạt ảnh của nhân vật hiện tại
        private Sprite[] idleFrames;
        private Sprite[] runFrames;
        private Sprite[] jumpFrames;
        private Sprite[] doubleJumpFrames;
        private Sprite[] fallFrames;
        private Sprite[] wallJumpFrames;
        private Sprite[] hitFrames;

        // Trạng thái di chuyển & vật lý
        private float horizontalInput;
        private bool isGrounded;
        private bool isTouchingWall;
        private bool isWallSliding;
        private int wallDirection; // -1 trái, +1 phải
        private bool canDoubleJump;
        private bool isDoubleJumping;

        private float coyoteTimer;
        private float jumpBufferTimer;
        private float wallJumpLockTimer;

        // Air Dash (dành cho Virtual Guy)
        private float dashTimer;
        private float dashCooldownTimer;
        private int dashDirection = 1;

        // Hiệu ứng bề mặt (Băng trơn / Bùn lún)
        private float surfaceFriction = 1f;
        private float surfaceSpeedMultiplier = 1f;
        private float surfaceResetTimer;

        // Khóa điều khiển khi bị choáng hoặc đang phát hiệu ứng hồi sinh
        private float hitStunTimer;
        private bool isControlLocked;

        public bool IsGrounded => isGrounded;
        public float DashCooldownRemaining => Mathf.Max(0f, dashCooldownTimer);

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            boxCol = GetComponent<BoxCollider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<SpriteSheetAnimator2D>();
            health = GetComponent<PlayerHealth2D>();

            rb.gravityScale = 3.2f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            // Vật liệu không ma sát để nhân vật không bị dính vào cạnh tường khi nhảy
            PhysicsMaterial2D noFriction = new PhysicsMaterial2D("PlayerZeroFriction")
            {
                friction = 0f,
                bounciness = 0f
            };
            boxCol.sharedMaterial = noFriction;
            boxCol.size = new Vector2(0.58f, 0.78f);
            boxCol.offset = new Vector2(0f, -0.08f);

            gameObject.tag = "Player";
            ApplyCharacter(CharacterType.NinjaFrog);
        }

        private void Start()
        {
            if (health == null)
                health = GetComponent<PlayerHealth2D>();
        }

        public void BindHealth(PlayerHealth2D playerHealth)
        {
            health = playerHealth;
            if (health != null && activeProfile != null && activeProfile.HasStartShield)
            {
                health.GrantShield();
            }
        }

        public void ApplyCharacter(CharacterType type)
        {
            activeProfile = CharacterProfile.Get(type);
            string basePath = $"Main Characters/{activeProfile.FolderName}/";

            idleFrames = PixelSpriteLibrary.GetStrip(basePath + "Idle (32x32)", 32, 32);
            runFrames = PixelSpriteLibrary.GetStrip(basePath + "Run (32x32)", 32, 32);
            jumpFrames = PixelSpriteLibrary.GetStrip(basePath + "Jump (32x32)", 32, 32);
            doubleJumpFrames = PixelSpriteLibrary.GetStrip(basePath + "Double Jump (32x32)", 32, 32);
            fallFrames = PixelSpriteLibrary.GetStrip(basePath + "Fall (32x32)", 32, 32);
            wallJumpFrames = PixelSpriteLibrary.GetStrip(basePath + "Wall Jump (32x32)", 32, 32);
            hitFrames = PixelSpriteLibrary.GetStrip(basePath + "Hit (32x32)", 32, 32);

            animator.Play(idleFrames, 18f, true);

            if (health != null)
            {
                health.SetShield(activeProfile.HasStartShield);
            }
        }

        private void Update()
        {
            if (health == null)
                health = GetComponent<PlayerHealth2D>();

            if (isControlLocked)
            {
                if (rb != null) rb.linearVelocity = Vector2.zero;
                return;
            }

            // Tự động hồi sinh ngay nếu rơi xuống vực sâu (kiểm tra trước hitStunTimer để không bị bỏ sót)
            if (transform.position.y < -7.5f && health != null)
            {
                health.OnFellIntoAbyss();
                return;
            }

            // Đổi nhân vật bằng phím F1..F4
            int charKey = PixelInput.GetCharacterHotkeyDown();
            if (charKey >= 0)
            {
                ApplyCharacter((CharacterType)charKey);
            }

            if (hitStunTimer > 0f)
            {
                hitStunTimer -= Time.deltaTime;
                animator.Play(hitFrames, 18f, false);
                return;
            }

            if (surfaceResetTimer > 0f)
            {
                surfaceResetTimer -= Time.deltaTime;
                if (surfaceResetTimer <= 0f)
                {
                    surfaceFriction = 1f;
                    surfaceSpeedMultiplier = 1f;
                }
            }

            if (dashCooldownTimer > 0f) dashCooldownTimer -= Time.deltaTime;
            if (wallJumpLockTimer > 0f) wallJumpLockTimer -= Time.deltaTime;

            horizontalInput = PixelInput.GetHorizontal();
            if (Mathf.Abs(horizontalInput) > 0.05f && wallJumpLockTimer <= 0f)
            {
                spriteRenderer.flipX = horizontalInput < 0f;
            }

            CheckGroundAndWalls();

            if (isGrounded)
            {
                coyoteTimer = 0.12f;
                canDoubleJump = true;
                isDoubleJumping = false;
            }
            else
            {
                coyoteTimer -= Time.deltaTime;
            }

            if (PixelInput.GetJumpDown())
            {
                jumpBufferTimer = 0.12f;
            }
            else
            {
                jumpBufferTimer -= Time.deltaTime;
            }

            HandleJumpAndDash();
            UpdateAnimationState();
        }

        private void FixedUpdate()
        {
            if (isControlLocked)
            {
                if (rb != null) rb.linearVelocity = Vector2.zero;
                return;
            }

            if (transform.position.y < -7.5f && health != null)
            {
                health.OnFellIntoAbyss();
                return;
            }

            if (hitStunTimer > 0f) return;

            if (dashTimer > 0f)
            {
                dashTimer -= Time.fixedDeltaTime;
                rb.linearVelocity = new Vector2(dashDirection * 17.5f, 0f);
                return;
            }

            if (wallJumpLockTimer <= 0f)
            {
                float targetSpeed = horizontalInput * activeProfile.MoveSpeed * surfaceSpeedMultiplier;
                float newX;
                if (surfaceFriction < 0.5f)
                {
                    // Mặt băng trơn trượt có quán tính
                    newX = Mathf.Lerp(rb.linearVelocity.x, targetSpeed, Time.fixedDeltaTime * 3.5f);
                }
                else
                {
                    newX = targetSpeed;
                }
                rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);
            }

            if (isWallSliding && rb.linearVelocity.y < -2.2f)
            {
                float slideCap = activeProfile.Type == CharacterType.NinjaFrog ? -1.8f : -2.6f;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, slideCap);
            }
        }

        private void CheckGroundAndWalls()
        {
            Bounds b = boxCol.bounds;
            Vector2 groundCheckCenter = new Vector2(b.center.x, b.min.y - 0.06f);
            Vector2 groundCheckSize = new Vector2(b.size.x * 0.82f, 0.1f);

            isGrounded = false;
            Collider2D[] groundHits = Physics2D.OverlapBoxAll(groundCheckCenter, groundCheckSize, 0f);
            for (int i = 0; i < groundHits.Length; i++)
            {
                var hit = groundHits[i];
                if (hit != boxCol && !hit.isTrigger && rb.linearVelocity.y <= 0.15f)
                {
                    isGrounded = true;
                    break;
                }
            }

            isTouchingWall = false;
            wallDirection = spriteRenderer.flipX ? -1 : 1;
            Vector2 wallCheckCenter = new Vector2(b.center.x + wallDirection * (b.extents.x + 0.06f), b.center.y);
            Vector2 wallCheckSize = new Vector2(0.08f, b.size.y * 0.7f);

            Collider2D[] wallHits = Physics2D.OverlapBoxAll(wallCheckCenter, wallCheckSize, 0f);
            for (int i = 0; i < wallHits.Length; i++)
            {
                var hit = wallHits[i];
                if (hit != boxCol && !hit.isTrigger && hit.CompareTag("SolidTerrain"))
                {
                    isTouchingWall = true;
                    break;
                }
            }

            isWallSliding = !isGrounded && isTouchingWall && Mathf.Abs(horizontalInput) > 0.1f && rb.linearVelocity.y < 0.1f;
        }

        private void HandleJumpAndDash()
        {
            // Kỹ năng Lướt trên không (Air Dash) của Virtual Guy
            if (activeProfile.CanAirDash && PixelInput.GetDashDown() && dashCooldownTimer <= 0f)
            {
                dashDirection = spriteRenderer.flipX ? -1 : 1;
                dashTimer = 0.14f;
                dashCooldownTimer = 0.95f;
                RetroAudioManager.Instance?.PlayDash();
                return;
            }

            if (jumpBufferTimer > 0f)
            {
                // 1. Nhảy thường từ mặt đất (hoặc trong thời gian Coyote Time)
                if (coyoteTimer > 0f)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, activeProfile.JumpForce);
                    coyoteTimer = 0f;
                    jumpBufferTimer = 0f;
                    isDoubleJumping = false;
                    RetroAudioManager.Instance?.PlayJump();
                }
                // 2. Nhảy bật tường (Wall Jump)
                else if (isWallSliding || isTouchingWall)
                {
                    int pushDir = -wallDirection;
                    rb.linearVelocity = new Vector2(pushDir * activeProfile.MoveSpeed * 1.05f, activeProfile.JumpForce * 0.98f);
                    spriteRenderer.flipX = pushDir < 0;
                    wallJumpLockTimer = 0.16f;
                    jumpBufferTimer = 0f;
                    canDoubleJump = true;
                    isDoubleJumping = false;
                    RetroAudioManager.Instance?.PlayJump();
                }
                // 3. Nhảy đúp trên không (Double Jump)
                else if (canDoubleJump)
                {
                    float djForce = activeProfile.JumpForce * activeProfile.DoubleJumpMultiplier;
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, djForce);
                    canDoubleJump = false;
                    isDoubleJumping = true;
                    jumpBufferTimer = 0f;
                    animator.Play(doubleJumpFrames, 22f, false);
                    RetroAudioManager.Instance?.PlayDoubleJump();
                }
            }
        }

        private void UpdateAnimationState()
        {
            if (isWallSliding)
            {
                animator.Play(wallJumpFrames, 16f, true);
                return;
            }

            if (!isGrounded)
            {
                if (isDoubleJumping && animator.CurrentFrames == doubleJumpFrames)
                {
                    return;
                }
                if (rb.linearVelocity.y > 0.15f)
                    animator.Play(jumpFrames, 14f, true);
                else
                    animator.Play(fallFrames, 14f, true);
                return;
            }

            if (Mathf.Abs(horizontalInput) > 0.08f)
                animator.Play(runFrames, 20f, true);
            else
                animator.Play(idleFrames, 18f, true);
        }

        public void Bounce(float velocityY)
        {
            if (rb == null) return;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, velocityY);
            canDoubleJump = true;
            isDoubleJumping = false;
            RetroAudioManager.Instance?.PlayJump();
        }

        public void AddExternalVelocity(Vector2 velocity)
        {
            if (rb == null) return;
            rb.linearVelocity = velocity;
        }

        public void SetSurfaceModifiers(float frictionFactor, float speedMultiplier)
        {
            surfaceFriction = frictionFactor;
            surfaceSpeedMultiplier = speedMultiplier;
            surfaceResetTimer = 0.15f;
        }

        public void TriggerHitRecoil(Vector2 knockback)
        {
            hitStunTimer = 0.25f;
            dashTimer = 0f;
            rb.linearVelocity = knockback;
            animator.Play(hitFrames, 18f, false);
        }

        public void SetControlLocked(bool locked)
        {
            isControlLocked = locked;
            if (rb != null)
            {
                rb.gravityScale = locked ? 0f : 3.2f;
                if (locked)
                {
                    rb.linearVelocity = Vector2.zero;
                }
            }
        }

        public void TeleportTo(Vector3 position)
        {
            transform.position = position;
            if (rb != null)
            {
                rb.position = position;
                rb.linearVelocity = Vector2.zero;
            }
            hitStunTimer = 0f;
            dashTimer = 0f;
            canDoubleJump = true;
            isDoubleJumping = false;
        }
    }
}
