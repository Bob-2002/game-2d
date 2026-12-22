using UnityEngine;
using PixelAdventure2D.Core;
using PixelAdventure2D.Player;

namespace PixelAdventure2D.Mechanics
{
    /// <summary>
    /// Thùng gỗ đập vỡ (Box1, Box2, Box3 trong Items/Boxes/).
    /// Khi người chơi nhảy dẫm lên đỉnh thùng hoặc húc từ dưới lên, thùng bật người chơi nảy lên,
    /// phát hoạt ảnh Hit (28x24), và khi vỡ văng ra 2 quả Trái cây thưởng.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SpriteSheetAnimator2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class BreakableBox2D : MonoBehaviour
    {
        private SpriteSheetAnimator2D animator;
        private BoxCollider2D boxCol;
        private Sprite[] idleFrames;
        private Sprite[] hitFrames;
        private Sprite[] breakFrames;

        private int remainingHits = 2;
        private bool isBroken;

        public void Initialize(int boxVariant = 1, int hitPoints = 2)
        {
            animator = GetComponent<SpriteSheetAnimator2D>();
            boxCol = GetComponent<BoxCollider2D>();
            boxCol.size = new Vector2(0.85f, 0.75f);
            gameObject.tag = "SolidTerrain";

            int variant = Mathf.Clamp(boxVariant, 1, 3);
            remainingHits = Mathf.Max(1, hitPoints);

            string folder = $"Items/Boxes/Box{variant}/";
            idleFrames = PixelSpriteLibrary.GetStrip(folder + "Idle", 28, 24);
            hitFrames = PixelSpriteLibrary.GetStrip(folder + "Hit (28x24)", 28, 24);
            breakFrames = PixelSpriteLibrary.GetStrip(folder + "Break", 28, 24);

            animator.Play(idleFrames, 12f, true);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (isBroken) return;
            if (!collision.gameObject.CompareTag("Player")) return;

            PlayerController2D player = collision.gameObject.GetComponent<PlayerController2D>();
            if (player == null) return;

            bool hitFromTop = player.transform.position.y > transform.position.y + 0.25f;
            bool hitFromBottom = player.transform.position.y < transform.position.y - 0.25f;

            if (hitFromTop || hitFromBottom)
            {
                if (hitFromTop)
                {
                    player.Bounce(12.8f);
                }

                remainingHits--;
                RetroAudioManager.Instance?.PlayBoxBreak();
                CameraFollow2D.Instance?.Shake(0.1f, 0.12f);

                if (remainingHits <= 0)
                {
                    BreakOpen();
                }
                else
                {
                    animator.Play(hitFrames, 20f, false, () =>
                    {
                        if (!isBroken) animator.Play(idleFrames, 12f, true);
                    });
                }
            }
        }

        private void BreakOpen()
        {
            isBroken = true;
            boxCol.enabled = false;

            // Văng ra 2 quả trái cây thưởng
            for (int i = 0; i < 2; i++)
            {
                GameObject fruitObj = new GameObject($"BonusFruit_{i}");
                fruitObj.transform.SetParent(transform.parent);
                float offsetX = (i == 0) ? -0.45f : 0.45f;
                fruitObj.transform.position = transform.position + new Vector3(offsetX, 0.45f, 0f);
                var fruit = fruitObj.AddComponent<FruitCollectible>();
                fruit.Initialize(FruitCollectible.GetFruitNameByIndex(Random.Range(0, 8)), 150, false);
            }

            animator.Play(breakFrames, 20f, false, () =>
            {
                if (gameObject != null) Destroy(gameObject);
            });
        }
    }
}
