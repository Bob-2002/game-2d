using System;
using UnityEngine;
using PixelAdventure2D.Core;
using PixelAdventure2D.Mechanics;
using PixelAdventure2D.Player;

namespace PixelAdventure2D.Boss
{
    /// <summary>
    /// Trùm Cuối ở Màn 4: Đầu Gai Khổng Lồ (Spike Head Boss).
    /// Cài đặt theo Finite State Machine (FSM) 2 Pha:
    /// - HoverTracking: Bay lơ lửng trên trần bám theo tọa độ X của người chơi.
    /// - TelegraphBlink: Nháy mắt cảnh báo trước khi lao xuống.
    /// - SlamDown: Đập thẳng xuống sàn gây rung chấn màn hình.
    /// - StunnedVulnerable: Bị choáng dưới mặt đất 2.2 giây -> Người chơi nhảy dẫm lên đỉnh đầu Boss để trừ máu!
    /// - Khi máu <= 2 (Pha 2 Cuồng Nộ): Đổi sang màu đỏ rực, tăng tốc độ bám và giảm thời gian choáng.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SpriteSheetAnimator2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class SpikeHeadBossAI2D : MonoBehaviour
    {
        public static SpikeHeadBossAI2D ActiveBoss { get; private set; }
        public static event Action OnBossDefeatedEvent;

        private enum BossState
        {
            HoverTracking,
            TelegraphBlink,
            SlamDown,
            StunnedVulnerable,
            RisingUp,
            Defeated
        }

        private BossState state = BossState.HoverTracking;
        private SpriteRenderer sr;
        private SpriteSheetAnimator2D anim;
        private BoxCollider2D col;

        private Sprite[] idleFrames;
        private Sprite[] blinkFrames;
        private Sprite[] bottomHitFrames;
        private Sprite[] topHitFrames;

        private int maxHP = 5;
        private int currentHP = 5;
        private float leftBoundX;
        private float rightBoundX;
        private float ceilingY;
        private float floorY;
        private float stateTimer;
        private Transform playerTransform;

        public int CurrentHP => currentHP;
        public int MaxHP => maxHP;
        public bool IsVulnerable => state == BossState.StunnedVulnerable;
        public bool IsEnraged => currentHP <= 2;

        public void Initialize(Vector3 arenaCenter, float leftX, float rightX, float topY, float groundY)
        {
            ActiveBoss = this;
            sr = GetComponent<SpriteRenderer>();
            anim = GetComponent<SpriteSheetAnimator2D>();
            col = GetComponent<BoxCollider2D>();

            transform.localScale = new Vector3(2.2f, 2.2f, 1f);
            sr.sortingOrder = 6;
            col.isTrigger = true;
            col.size = new Vector2(1.25f, 1.25f);

            leftBoundX = leftX;
            rightBoundX = rightX;
            ceilingY = topY;
            floorY = groundY;
            maxHP = 5;
            currentHP = maxHP;

            idleFrames = PixelSpriteLibrary.GetStrip("Traps/Spike Head/Idle", 54, 52);
            blinkFrames = PixelSpriteLibrary.GetStrip("Traps/Spike Head/Blink (54x52)", 54, 52);
            bottomHitFrames = PixelSpriteLibrary.GetStrip("Traps/Spike Head/Bottom Hit (54x52)", 54, 52);
            topHitFrames = PixelSpriteLibrary.GetStrip("Traps/Spike Head/Top Hit (54x52)", 54, 52);

            transform.position = new Vector3(arenaCenter.x, ceilingY, 0f);
            EnterState(BossState.HoverTracking);
        }

        private void OnDestroy()
        {
            if (ActiveBoss == this) ActiveBoss = null;
        }

        private void EnterState(BossState next)
        {
            state = next;
            switch (state)
            {
                case BossState.HoverTracking:
                    stateTimer = IsEnraged ? 1.15f : 1.85f;
                    anim.Play(idleFrames, 14f, true);
                    sr.color = IsEnraged ? new Color(1f, 0.48f, 0.42f) : Color.white;
                    break;

                case BossState.TelegraphBlink:
                    stateTimer = IsEnraged ? 0.32f : 0.48f;
                    anim.Play(blinkFrames, 20f, false);
                    sr.color = new Color(1f, 0.85f, 0.3f);
                    break;

                case BossState.SlamDown:
                    sr.color = IsEnraged ? new Color(1f, 0.35f, 0.35f) : Color.white;
                    break;

                case BossState.StunnedVulnerable:
                    stateTimer = IsEnraged ? 1.85f : 2.35f;
                    anim.Play(bottomHitFrames, 18f, false);
                    // Đổi sang màu xanh lơ nhấp nháy báo hiệu thời điểm nhảy dẫm lên đầu Boss
                    sr.color = new Color(0.55f, 1f, 0.75f);
                    break;

                case BossState.RisingUp:
                    anim.Play(idleFrames, 14f, true);
                    sr.color = IsEnraged ? new Color(1f, 0.48f, 0.42f) : Color.white;
                    break;
            }
        }

        private void Update()
        {
            if (state == BossState.Defeated) return;

            if (playerTransform == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }

            switch (state)
            {
                case BossState.HoverTracking:
                    stateTimer -= Time.deltaTime;
                    if (playerTransform != null)
                    {
                        float targetX = Mathf.Clamp(playerTransform.position.x, leftBoundX, rightBoundX);
                        float followSpeed = IsEnraged ? 9.2f : 6.2f;
                        float newX = Mathf.MoveTowards(transform.position.x, targetX, Time.deltaTime * followSpeed);
                        transform.position = new Vector3(newX, ceilingY, 0f);
                    }
                    if (stateTimer <= 0f)
                    {
                        EnterState(BossState.TelegraphBlink);
                    }
                    break;

                case BossState.TelegraphBlink:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        EnterState(BossState.SlamDown);
                    }
                    break;

                case BossState.SlamDown:
                    float slamSpeed = IsEnraged ? 21f : 16.5f;
                    transform.position = Vector3.MoveTowards(transform.position, new Vector3(transform.position.x, floorY, 0f), Time.deltaTime * slamSpeed);
                    if (Mathf.Abs(transform.position.y - floorY) < 0.04f)
                    {
                        CameraFollow2D.Instance?.Shake(0.32f, 0.38f);
                        RetroAudioManager.Instance?.PlayBossSlam();
                        EnterState(BossState.StunnedVulnerable);
                    }
                    break;

                case BossState.StunnedVulnerable:
                    stateTimer -= Time.deltaTime;
                    float pulse = 0.75f + Mathf.Sin(Time.time * 16f) * 0.25f;
                    sr.color = new Color(0.45f, 1f, 0.65f, pulse);
                    if (stateTimer <= 0f)
                    {
                        EnterState(BossState.RisingUp);
                    }
                    break;

                case BossState.RisingUp:
                    float riseSpeed = IsEnraged ? 9.5f : 7.0f;
                    transform.position = Vector3.MoveTowards(transform.position, new Vector3(transform.position.x, ceilingY, 0f), Time.deltaTime * riseSpeed);
                    if (Mathf.Abs(transform.position.y - ceilingY) < 0.04f)
                    {
                        EnterState(BossState.HoverTracking);
                    }
                    break;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (state == BossState.Defeated) return;
            if (!other.CompareTag("Player")) return;

            PlayerController2D player = other.GetComponent<PlayerController2D>();
            PlayerHealth2D health = other.GetComponent<PlayerHealth2D>();
            if (player == null || health == null) return;

            // Kiểm tra xem người chơi có đang nhảy dẫm từ trên xuống đỉnh đầu Boss không
            bool stompingTop = other.transform.position.y > transform.position.y + 0.75f;

            if ( stompingTop && (state == BossState.StunnedVulnerable || state == BossState.RisingUp || state == BossState.HoverTracking))
            {
                player.Bounce(15.2f);
                TakeBossDamage();
            }
            else
            {
                float dirX = other.transform.position.x >= transform.position.x ? 1f : -1f;
                health.TakeDamage(1, new Vector2(dirX * 8f, 10.5f));
            }
        }

        private void TakeBossDamage()
        {
            currentHP = Mathf.Max(0, currentHP - 1);
            RetroAudioManager.Instance?.PlayBoxBreak();
            CameraFollow2D.Instance?.Shake(0.25f, 0.32f);
            anim.Play(topHitFrames, 22f, false);

            // Rơi ra 2 trái cây thưởng mỗi lần đánh trúng Boss
            for (int i = 0; i < 2; i++)
            {
                GameObject fruitObj = new GameObject($"BossDropFruit_{currentHP}_{i}");
                fruitObj.transform.SetParent(transform.parent);
                float ox = (i == 0) ? -1.4f : 1.4f;
                fruitObj.transform.position = transform.position + new Vector3(ox, 1.2f, 0f);
                var fruit = fruitObj.AddComponent<FruitCollectible>();
                fruit.Initialize(FruitCollectible.GetFruitNameByIndex(currentHP + i), 200, false);
            }

            if (currentHP <= 0)
            {
                DefeatBoss();
            }
            else
            {
                EnterState(BossState.RisingUp);
            }
        }

        private void DefeatBoss()
        {
            state = BossState.Defeated;
            col.enabled = false;
            RetroAudioManager.Instance?.PlayVictory();
            CameraFollow2D.Instance?.Shake(0.5f, 0.45f);

            // Triệu hồi Cúp Chiến Thắng ngay giữa đấu trường
            GameObject trophyObj = new GameObject("BossVictoryTrophy");
            if (transform.parent != null) trophyObj.transform.SetParent(transform.parent);
            trophyObj.transform.position = new Vector3(0f, floorY + 0.35f, 0f);
            var trophy = trophyObj.AddComponent<StageGoalTrophy2D>();
            trophy.Initialize();

            OnBossDefeatedEvent?.Invoke();
            Destroy(gameObject);
        }
    }
}
