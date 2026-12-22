using System;
using System.Collections;
using UnityEngine;
using PixelAdventure2D.Core;

namespace PixelAdventure2D.Player
{
    /// <summary>
    /// Quản lý Máu (3 Tim), Khiên Hộ Mệnh (Mask Dude), Bất tử tạm thời (Invincibility Frames),
    /// Hồi sinh tại Checkpoint khi còn tim và kích hoạt Thua Cuộc (Game Over) khi hết tim.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    public class PlayerHealth2D : MonoBehaviour
    {
        public static event Action OnPlayerGameOver;

        private PlayerController2D controller;
        private SpriteRenderer spriteRenderer;
        private SpriteSheetAnimator2D animator;

        [SerializeField] private int maxHealth = 3;
        private int currentHealth = 3;
        private bool hasShield;
        private float invincibilityTimer;
        private bool isRespawning;
        private bool isDeadGameOver;
        private Vector3 checkpointPosition;

        private Sprite[] appearingFrames;
        private Sprite[] disappearingFrames;

        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;
        public bool HasShield => hasShield;
        public bool IsGameOver => isDeadGameOver;
        public Vector3 CheckpointPosition => checkpointPosition;

        private void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<SpriteSheetAnimator2D>();

            appearingFrames = PixelSpriteLibrary.GetStrip("Main Characters/Appearing (96x96)", 96, 96);
            disappearingFrames = PixelSpriteLibrary.GetStrip("Main Characters/Desappearing (96x96)", 96, 96);
            currentHealth = maxHealth;
        }

        private void Update()
        {
            if (!isRespawning && !isDeadGameOver && transform.position.y < -7.5f)
            {
                OnFellIntoAbyss();
                return;
            }

            if (invincibilityTimer > 0f && !isDeadGameOver)
            {
                invincibilityTimer -= Time.deltaTime;
                float alpha = Mathf.PingPong(Time.time * 18f, 1f) > 0.45f ? 1f : 0.35f;
                Color baseCol = hasShield ? new Color(0.65f, 0.95f, 1f, alpha) : new Color(1f, 1f, 1f, alpha);
                spriteRenderer.color = baseCol;
                if (invincibilityTimer <= 0f)
                {
                    UpdateVisualTint();
                }
            }
        }

        public void GrantShield()
        {
            SetShield(true);
        }

        public void SetShield(bool enabled)
        {
            hasShield = enabled;
            UpdateVisualTint();
        }

        public void SetCheckpoint(Vector3 pos)
        {
            checkpointPosition = pos;
        }

        public void ResetForNewStage(Vector3 startPos, bool grantShield)
        {
            StopAllCoroutines();
            isRespawning = false;
            isDeadGameOver = false;
            if (spriteRenderer != null) spriteRenderer.enabled = true;
            checkpointPosition = startPos;
            currentHealth = maxHealth;
            hasShield = grantShield;
            invincibilityTimer = 0.5f;
            controller.SetControlLocked(false);
            controller.TeleportTo(startPos);
            CameraFollow2D.Instance?.SetTarget(transform);
            UpdateVisualTint();
        }

        public void TakeDamage(int amount, Vector2 knockbackDir)
        {
            if (isRespawning || isDeadGameOver || invincibilityTimer > 0f) return;

            RetroAudioManager.Instance?.PlayHit();
            CameraFollow2D.Instance?.Shake(0.22f, 0.25f);

            // Nếu đang có Khiên Hộ Mệnh (Mask Dude), khiên hấp thụ toàn bộ sát thương lần đầu
            if (hasShield)
            {
                hasShield = false;
                invincibilityTimer = 1.25f;
                controller.TriggerHitRecoil(knockbackDir);
                UpdateVisualTint();
                return;
            }

            currentHealth = Mathf.Max(0, currentHealth - amount);
            invincibilityTimer = 1.25f;

            if (currentHealth <= 0)
            {
                StartCoroutine(GameOverRoutine());
            }
            else
            {
                controller.TriggerHitRecoil(knockbackDir);
            }
        }

        public void OnFellIntoAbyss()
        {
            if (isRespawning || isDeadGameOver) return;

            RetroAudioManager.Instance?.PlayHit();
            CameraFollow2D.Instance?.Shake(0.25f, 0.3f);

            currentHealth = Mathf.Max(0, currentHealth - 1);
            if (currentHealth <= 0)
            {
                StartCoroutine(GameOverRoutine());
            }
            else
            {
                StartCoroutine(RespawnRoutine(true));
            }
        }

        private IEnumerator RespawnRoutine(bool immediateFromAbyss)
        {
            isRespawning = true;
            bool shieldBefore = hasShield;
            controller.SetControlLocked(true);
            spriteRenderer.color = Color.white;

            if (!immediateFromAbyss)
            {
                animator.Play(disappearingFrames, 22f, false);
                yield return new WaitForSeconds(0.32f);
            }
            else
            {
                yield return new WaitForSeconds(0.12f);
            }

            controller.TeleportTo(checkpointPosition);
            CameraFollow2D.Instance?.SetTarget(transform);

            animator.Play(appearingFrames, 22f, false);
            yield return new WaitForSeconds(0.32f);

            if (controller.ActiveProfile != null)
            {
                controller.ApplyCharacter(controller.ActiveProfile.Type);
            }
            SetShield(shieldBefore);
            controller.SetControlLocked(false);
            invincibilityTimer = 1.2f;
            isRespawning = false;
            UpdateVisualTint();
        }

        private IEnumerator GameOverRoutine()
        {
            isDeadGameOver = true;
            isRespawning = false;
            controller.SetControlLocked(true);
            spriteRenderer.color = Color.white;

            animator.Play(disappearingFrames, 22f, false);
            yield return new WaitForSeconds(0.32f);

            spriteRenderer.enabled = false;
            OnPlayerGameOver?.Invoke();
        }

        private void UpdateVisualTint()
        {
            if (spriteRenderer == null) return;
            spriteRenderer.color = hasShield ? new Color(0.8f, 0.98f, 1f, 1f) : Color.white;
        }
    }
}
