using UnityEngine;
using PixelAdventure2D.Core;
using PixelAdventure2D.Player;

namespace PixelAdventure2D.Mechanics
{
    /// <summary>
    /// Lò xo bật nhảy cao (Traps/Trampoline/Idle & Jump (28x28)).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SpriteSheetAnimator2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class Trampoline2D : MonoBehaviour
    {
        private SpriteSheetAnimator2D animator;
        private Sprite[] idleFrames;
        private Sprite[] jumpFrames;
        private float bounceVelocity = 18.2f;

        public void Initialize(float bounceVel = 18.2f)
        {
            animator = GetComponent<SpriteSheetAnimator2D>();
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.82f, 0.55f);

            bounceVelocity = bounceVel;
            idleFrames = PixelSpriteLibrary.GetStrip("Traps/Trampoline/Idle", 28, 28);
            jumpFrames = PixelSpriteLibrary.GetStrip("Traps/Trampoline/Jump (28x28)", 28, 28);
            animator.Play(idleFrames, 12f, true);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            PlayerController2D player = other.GetComponent<PlayerController2D>();
            if (player == null) return;

            float mult = player.ActiveProfile != null ? player.ActiveProfile.TrampolineMultiplier : 1f;
            player.Bounce(bounceVelocity * mult);

            animator.Play(jumpFrames, 24f, false, () =>
            {
                animator.Play(idleFrames, 12f, true);
            });
        }
    }

    /// <summary>
    /// Quạt thổi gió đẩy nhân vật bay lơ lửng lên cao (Traps/Fan/On (24x8)).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SpriteSheetAnimator2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class FanWindZone2D : MonoBehaviour
    {
        private float windSpeedY = 10.5f;

        public void Initialize(float upwardVelocity = 10.5f, float columnHeight = 4.2f)
        {
            SpriteSheetAnimator2D animator = GetComponent<SpriteSheetAnimator2D>();
            Sprite[] onFrames = PixelSpriteLibrary.GetStrip("Traps/Fan/On (24x8)", 24, 8);
            animator.Play(onFrames, 24f, true);

            windSpeedY = upwardVelocity;
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.85f, columnHeight);
            col.offset = new Vector2(0f, columnHeight * 0.5f);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            Rigidbody2D rb = other.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                float targetY = Mathf.Lerp(rb.linearVelocity.y, windSpeedY, Time.deltaTime * 8f);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, targetY);
            }
        }
    }

    /// <summary>
    /// Bề mặt Băng trơn trượt hoặc Bùn làm chậm (Traps/Sand Mud Ice/).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class SurfaceZone2D : MonoBehaviour
    {
        public enum SurfaceType { Ice, Mud }
        private SurfaceType surfaceType;

        public void Initialize(SurfaceType type, Vector2 size)
        {
            surfaceType = type;
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            sr.sprite = PixelSpriteLibrary.GetFallbackSprite();
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            sr.color = type == SurfaceType.Ice
                ? new Color(0.45f, 0.92f, 1f, 0.78f)
                : new Color(0.42f, 0.25f, 0.14f, 0.85f);
            sr.sortingOrder = 2;

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(size.x, size.y + 0.35f);
            col.offset = new Vector2(0f, 0.15f);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            PlayerController2D player = other.GetComponent<PlayerController2D>();
            if (player == null) return;

            if (surfaceType == SurfaceType.Ice)
                player.SetSurfaceModifiers(0.06f, 1.25f);
            else
                player.SetSurfaceModifiers(1.0f, 0.52f);
        }
    }

    /// <summary>
    /// Bẫy gai nhọn cố định (Traps/Spikes/Idle.png).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class StaticSpikeHazard2D : MonoBehaviour
    {
        public void Initialize()
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            sr.sprite = PixelSpriteLibrary.GetSingle("Traps/Spikes/Idle");

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.42f, 0.28f);
            col.offset = new Vector2(0f, -0.1f);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            PlayerHealth2D health = other.GetComponent<PlayerHealth2D>();
            if (health != null)
            {
                float dirX = other.transform.position.x >= transform.position.x ? 1f : -1f;
                health.TakeDamage(1, new Vector2(dirX * 5.5f, 9.5f));
            }
        }
    }
}
