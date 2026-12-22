using System;
using UnityEngine;
using PixelAdventure2D.Core;
using PixelAdventure2D.Player;

namespace PixelAdventure2D.Mechanics
{
    /// <summary>
    /// Trái cây ăn điểm (Apple, Bananas, Cherries, Kiwi, Melon, Orange, Pineapple, Strawberry).
    /// Tích hợp hiệu ứng bay lơ lửng hình sin, lực hút từ trường khi chơi Pink Man và hoạt ảnh Collected (32x32).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SpriteSheetAnimator2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class FruitCollectible : MonoBehaviour
    {
        public static event Action<int> OnAnyFruitCollected;
        public static event Action OnAnyFruitSpawned;

        private SpriteSheetAnimator2D animator;
        private CircleCollider2D col;
        private Vector3 basePosition;
        private float bobPhase;
        private int scoreValue = 50;
        private bool isCollected;
        private Transform playerTransform;
        private PlayerController2D playerController;

        private static readonly string[] AllFruits = new string[]
        {
            "Apple", "Bananas", "Cherries", "Kiwi", "Melon", "Orange", "Pineapple", "Strawberry"
        };

        public static string GetFruitNameByIndex(int index)
        {
            return AllFruits[Mathf.Abs(index) % AllFruits.Length];
        }

        public void Initialize(string fruitName, int points = 50, bool countTowardsStageTotal = true)
        {
            animator = GetComponent<SpriteSheetAnimator2D>();
            col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.36f;

            scoreValue = points;
            basePosition = transform.position;
            bobPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            string cleanFruit = string.IsNullOrEmpty(fruitName) ? "Apple" : fruitName;
            Sprite[] frames = PixelSpriteLibrary.GetStrip($"Items/Fruits/{cleanFruit}", 32, 32);
            animator.Play(frames, 20f, true);

            if (countTowardsStageTotal)
            {
                OnAnyFruitSpawned?.Invoke();
            }
        }

        private void Update()
        {
            if (isCollected) return;

            if (playerController == null)
            {
                GameObject pObj = GameObject.FindGameObjectWithTag("Player");
                if (pObj != null)
                {
                    playerTransform = pObj.transform;
                    playerController = pObj.GetComponent<PlayerController2D>();
                }
            }

            // Kỹ năng Từ trường hút Trái cây của Pink Man
            if (playerController != null && playerController.ActiveProfile != null)
            {
                float magnetRadius = playerController.ActiveProfile.FruitMagnetRadius;
                if (magnetRadius > 0.1f && playerTransform != null)
                {
                    float dist = Vector2.Distance(transform.position, playerTransform.position);
                    if (dist <= magnetRadius)
                    {
                        transform.position = Vector3.MoveTowards(transform.position, playerTransform.position, Time.deltaTime * 9.5f);
                        basePosition = transform.position;
                        return;
                    }
                }
            }

            float offsetY = Mathf.Sin(Time.time * 3.6f + bobPhase) * 0.12f;
            transform.position = basePosition + new Vector3(0f, offsetY, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isCollected) return;
            if (!other.CompareTag("Player")) return;

            isCollected = true;
            col.enabled = false;
            RetroAudioManager.Instance?.PlayFruit();
            OnAnyFruitCollected?.Invoke(scoreValue);

            Sprite[] collectedFrames = PixelSpriteLibrary.GetStrip("Items/Fruits/Collected", 32, 32);
            animator.Play(collectedFrames, 24f, false, () =>
            {
                if (gameObject != null) Destroy(gameObject);
            });
        }
    }
}
