using UnityEngine;
using PixelAdventure2D.Core;
using PixelAdventure2D.Player;

namespace PixelAdventure2D.Mechanics
{
    /// <summary>
    /// Đầu Đá (Rock Head 42x42) & Đầu Gai (Spike Head 54x52) thông minh.
    /// Tự động quét khoảng cách với người chơi để lao đập xuống (Slam) kèm hoạt ảnh Blink / Bottom Hit
    /// rồi thu về vị trí canh gác.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SpriteSheetAnimator2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class CrusherHeadAI2D : MonoBehaviour
    {
        private enum State { IdleWatch, TelegraphBlink, SlammingDown, ImpactPause, ReturningUp }
        private State currentState = State.IdleWatch;

        private SpriteSheetAnimator2D anim;
        private Sprite[] idleFrames;
        private Sprite[] blinkFrames;
        private Sprite[] hitFrames;

        private Vector3 homePosition;
        private float slamTargetY;
        private float stateTimer;
        private Transform playerTransform;

        public void Initialize(bool isSpikeHead, Vector3 homePos, float dropDistance = 3.2f)
        {
            anim = GetComponent<SpriteSheetAnimator2D>();
            homePosition = homePos;
            transform.position = homePos;
            slamTargetY = homePos.y - Mathf.Abs(dropDistance);

            string folder = isSpikeHead ? "Traps/Spike Head/" : "Traps/Rock Head/";
            int w = isSpikeHead ? 54 : 42;
            int h = isSpikeHead ? 52 : 42;

            idleFrames = PixelSpriteLibrary.GetStrip(folder + "Idle", w, h);
            blinkFrames = PixelSpriteLibrary.GetStrip(folder + $"Blink ({w}x{h})", w, h);
            hitFrames = PixelSpriteLibrary.GetStrip(folder + $"Bottom Hit ({w}x{h})", w, h);

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.05f, 1.05f);

            anim.Play(idleFrames, 12f, true);
        }

        private void Update()
        {
            if (playerTransform == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }

            switch (currentState)
            {
                case State.IdleWatch:
                    if (playerTransform != null)
                    {
                        float dx = Mathf.Abs(playerTransform.position.x - transform.position.x);
                        float dy = transform.position.y - playerTransform.position.y;
                        if (dx < 2.2f && dy > -0.5f && dy < 6.0f)
                        {
                            currentState = State.TelegraphBlink;
                            stateTimer = 0.32f;
                            anim.Play(blinkFrames, 18f, false);
                        }
                    }
                    break;

                case State.TelegraphBlink:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        currentState = State.SlammingDown;
                    }
                    break;

                case State.SlammingDown:
                    transform.position = Vector3.MoveTowards(transform.position, new Vector3(homePosition.x, slamTargetY, 0f), Time.deltaTime * 15.5f);
                    if (Mathf.Abs(transform.position.y - slamTargetY) < 0.03f)
                    {
                        currentState = State.ImpactPause;
                        stateTimer = 0.55f;
                        anim.Play(hitFrames, 20f, false);
                        CameraFollow2D.Instance?.Shake(0.18f, 0.2f);
                        RetroAudioManager.Instance?.PlayBossSlam();
                    }
                    break;

                case State.ImpactPause:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        currentState = State.ReturningUp;
                        anim.Play(idleFrames, 12f, true);
                    }
                    break;

                case State.ReturningUp:
                    transform.position = Vector3.MoveTowards(transform.position, homePosition, Time.deltaTime * 4.2f);
                    if (Vector3.Distance(transform.position, homePosition) < 0.03f)
                    {
                        currentState = State.IdleWatch;
                    }
                    break;
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            PlayerHealth2D health = other.GetComponent<PlayerHealth2D>();
            if (health != null)
            {
                float dirX = other.transform.position.x >= transform.position.x ? 1f : -1f;
                health.TakeDamage(1, new Vector2(dirX * 6.5f, 9f));
            }
        }
    }
}
