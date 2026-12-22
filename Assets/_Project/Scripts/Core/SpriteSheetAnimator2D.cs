using System;
using UnityEngine;

namespace PixelAdventure2D.Core
{
    /// <summary>
    /// Bộ phát hoạt ảnh Sprite Sheet 2D nhẹ, chạy mượt các dải frame của Pixel Adventure 1
    /// mà không cần tạo hàng chục AnimatorController thủ công.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteSheetAnimator2D : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;
        private Sprite[] currentFrames;
        private float frameInterval = 1f / 16f;
        private float timer;
        private int currentIndex;
        private bool isLooping = true;
        private bool isPlaying;
        private Action onCompleteCallback;

        public SpriteRenderer Renderer
        {
            get
            {
                if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
                return spriteRenderer;
            }
        }

        public Sprite[] CurrentFrames => currentFrames;

        public void Play(Sprite[] frames, float fps = 18f, bool loop = true, Action onComplete = null)
        {
            if (frames == null || frames.Length == 0) return;

            // Nếu đang phát đúng bộ frame này ở chế độ loop thì không reset lại frame 0
            if (isPlaying && currentFrames == frames && loop)
                return;

            currentFrames = frames;
            frameInterval = 1f / Mathf.Max(1f, fps);
            isLooping = loop;
            onCompleteCallback = onComplete;
            currentIndex = 0;
            timer = 0f;
            isPlaying = true;

            Renderer.sprite = currentFrames[0];
        }

        private void Update()
        {
            if (!isPlaying || currentFrames == null || currentFrames.Length <= 1)
                return;

            timer += Time.deltaTime;
            while (timer >= frameInterval)
            {
                timer -= frameInterval;
                currentIndex++;

                if (currentIndex >= currentFrames.Length)
                {
                    if (isLooping)
                    {
                        currentIndex = 0;
                    }
                    else
                    {
                        currentIndex = currentFrames.Length - 1;
                        isPlaying = false;
                        Renderer.sprite = currentFrames[currentIndex];
                        Action cb = onCompleteCallback;
                        onCompleteCallback = null;
                        cb?.Invoke();
                        return;
                    }
                }

                Renderer.sprite = currentFrames[currentIndex];
            }
        }
    }
}
