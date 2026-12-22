using UnityEngine;

namespace PixelAdventure2D.Core
{
    /// <summary>
    /// Điều khiển Camera 2D bám mượt theo nhân vật (SmoothDamp) và hỗ trợ hiệu ứng Rung Chấn (Screen Shake)
    /// khi nhân vật trúng bẫy hoặc khi Boss Đầu Gai đập xuống đất.
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        public static CameraFollow2D Instance { get; private set; }

        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(1.2f, 0.8f, -10f);
        [SerializeField] private float smoothTime = 0.14f;
        [SerializeField] private float minY = -2.5f;

        private Vector3 currentVelocity;
        private float shakeTimer;
        private float shakeMagnitude;

        private void Awake()
        {
            Instance = this;
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                Vector3 pos = target.position + offset;
                pos.y = Mathf.Max(minY, pos.y);
                transform.position = pos;
            }
        }

        public void Shake(float duration = 0.2f, float magnitude = 0.25f)
        {
            shakeTimer = Mathf.Max(shakeTimer, duration);
            shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desired = target.position + offset;
            desired.y = Mathf.Max(minY, desired.y);
            desired.z = -10f;

            Vector3 smoothed = Vector3.SmoothDamp(transform.position, desired, ref currentVelocity, smoothTime);

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.unscaledDeltaTime;
                Vector2 rand = Random.insideUnitCircle * shakeMagnitude;
                smoothed.x += rand.x;
                smoothed.y += rand.y;
                if (shakeTimer <= 0f) shakeMagnitude = 0f;
            }

            transform.position = smoothed;
        }
    }
}
