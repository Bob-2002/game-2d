using System;
using UnityEngine;
using PixelAdventure2D.Core;
using PixelAdventure2D.Player;

namespace PixelAdventure2D.Mechanics
{
    /// <summary>
    /// Cờ Lưu Điểm Hồi Sinh (Checkpoint 64x64) và Bục Xuất Phát (Start 64x64).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SpriteSheetAnimator2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class StageCheckpoint2D : MonoBehaviour
    {
        private SpriteSheetAnimator2D anim;
        private Sprite[] noFlagFrames;
        private Sprite[] flagOutFrames;
        private Sprite[] flagIdleFrames;
        private bool isActivated;
        private bool isStartPlatform;

        public void Initialize(bool isStartPoint = false)
        {
            anim = GetComponent<SpriteSheetAnimator2D>();
            isStartPlatform = isStartPoint;

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.95f, 1.6f);

            if (isStartPlatform)
            {
                Sprite[] startMoving = PixelSpriteLibrary.GetStrip("Items/Checkpoints/Start/Start (Moving) (64x64)", 64, 64);
                anim.Play(startMoving, 20f, true);
                isActivated = true;
            }
            else
            {
                noFlagFrames = PixelSpriteLibrary.GetStrip("Items/Checkpoints/Checkpoint/Checkpoint (No Flag)", 64, 64);
                flagOutFrames = PixelSpriteLibrary.GetStrip("Items/Checkpoints/Checkpoint/Checkpoint (Flag Out) (64x64)", 64, 64);
                flagIdleFrames = PixelSpriteLibrary.GetStrip("Items/Checkpoints/Checkpoint/Checkpoint (Flag Idle)(64x64)", 64, 64);
                anim.Play(noFlagFrames, 12f, true);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isActivated || isStartPlatform) return;
            if (!other.CompareTag("Player")) return;

            PlayerHealth2D health = other.GetComponent<PlayerHealth2D>();
            if (health != null)
            {
                isActivated = true;
                health.SetCheckpoint(transform.position + new Vector3(0f, 0.5f, 0f));
                RetroAudioManager.Instance?.PlayCheckpoint();

                anim.Play(flagOutFrames, 28f, false, () =>
                {
                    anim.Play(flagIdleFrames, 18f, true);
                });
            }
        }
    }

    /// <summary>
    /// Cúp Về Đích Qua Màn (Items/Checkpoints/End/End (Idle) & End (Pressed) (64x64)).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SpriteSheetAnimator2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class StageGoalTrophy2D : MonoBehaviour
    {
        public static event Action OnAnyStageGoalReached;

        private SpriteSheetAnimator2D anim;
        private Sprite[] idleFrames;
        private Sprite[] pressedFrames;
        private bool isReached;

        public void Initialize()
        {
            anim = GetComponent<SpriteSheetAnimator2D>();
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.1f, 1.4f);

            idleFrames = PixelSpriteLibrary.GetStrip("Items/Checkpoints/End/End (Idle)", 64, 64);
            pressedFrames = PixelSpriteLibrary.GetStrip("Items/Checkpoints/End/End (Pressed) (64x64)", 64, 64);
            anim.Play(idleFrames, 14f, true);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isReached) return;
            if (!other.CompareTag("Player")) return;

            isReached = true;
            RetroAudioManager.Instance?.PlayVictory();
            anim.Play(pressedFrames, 22f, false);
            OnAnyStageGoalReached?.Invoke();
        }
    }
}
