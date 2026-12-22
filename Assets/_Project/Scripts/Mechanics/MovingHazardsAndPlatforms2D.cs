using System.Collections;
using UnityEngine;
using PixelAdventure2D.Core;
using PixelAdventure2D.Player;

namespace PixelAdventure2D.Mechanics
{
    /// <summary>
    /// Lưỡi cưa xoay chạy dọc dây xích (Traps/Saw/On (38x38) & Chain.png).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SpriteSheetAnimator2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class MovingSaw2D : MonoBehaviour
    {
        private Vector3 pointA;
        private Vector3 pointB;
        private float speed = 3.2f;
        private float phaseOffset;

        public void Initialize(Vector3 a, Vector3 b, float moveSpeed = 3.2f)
        {
            pointA = a;
            pointB = b;
            speed = moveSpeed;
            phaseOffset = Random.Range(0f, 3f);

            SpriteSheetAnimator2D anim = GetComponent<SpriteSheetAnimator2D>();
            anim.Play(PixelSpriteLibrary.GetStrip("Traps/Saw/On (38x38)", 38, 38), 28f, true);
            GetComponent<SpriteRenderer>().sortingOrder = 4;

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.48f;

            SpawnChainTrack(pointA, pointB, transform.parent);
        }

        private void Update()
        {
            float dist = Vector3.Distance(pointA, pointB);
            if (dist < 0.05f) return;

            float t = Mathf.PingPong((Time.time + phaseOffset) * (speed / dist), 1f);
            transform.position = Vector3.Lerp(pointA, pointB, t);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            PlayerHealth2D health = other.GetComponent<PlayerHealth2D>();
            if (health != null)
            {
                float dirX = other.transform.position.x >= transform.position.x ? 1f : -1f;
                health.TakeDamage(1, new Vector2(dirX * 6f, 10f));
            }
        }

        public static void SpawnChainTrack(Vector3 a, Vector3 b, Transform parent)
        {
            float dist = Vector3.Distance(a, b);
            int steps = Mathf.Max(2, Mathf.RoundToInt(dist / 0.35f));
            Sprite chainSp = PixelSpriteLibrary.GetSingle("Traps/Saw/Chain");

            for (int i = 0; i <= steps; i++)
            {
                GameObject c = new GameObject("ChainLink");
                if (parent != null) c.transform.SetParent(parent);
                c.transform.position = Vector3.Lerp(a, b, (float)i / steps);
                var sr = c.AddComponent<SpriteRenderer>();
                sr.sprite = chainSp;
                sr.sortingOrder = 1;
            }
        }
    }

    /// <summary>
    /// Bệ di chuyển theo dây xích (Traps/Platforms/Brown On (32x8)).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SpriteSheetAnimator2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class MovingPlatform2D : MonoBehaviour
    {
        private Vector3 pointA;
        private Vector3 pointB;
        private float speed = 2.4f;
        private Vector3 lastPosition;

        public void Initialize(Vector3 a, Vector3 b, float moveSpeed = 2.4f)
        {
            pointA = a;
            pointB = b;
            speed = moveSpeed;
            lastPosition = transform.position;
            gameObject.tag = "SolidTerrain";

            SpriteSheetAnimator2D anim = GetComponent<SpriteSheetAnimator2D>();
            anim.Play(PixelSpriteLibrary.GetStrip("Traps/Platforms/Brown On (32x8)", 32, 8), 20f, true);
            transform.localScale = new Vector3(1.8f, 1.5f, 1f);

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.size = new Vector2(1.0f, 0.25f);

            MovingSaw2D.SpawnChainTrack(pointA, pointB, transform.parent);
        }

        private void FixedUpdate()
        {
            float dist = Vector3.Distance(pointA, pointB);
            if (dist < 0.05f) return;

            float t = Mathf.PingPong(Time.time * (speed / dist), 1f);
            Vector3 nextPos = Vector3.Lerp(pointA, pointB, t);
            lastPosition = transform.position;
            transform.position = nextPos;
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Player"))
            {
                if (collision.transform.position.y > transform.position.y + 0.1f)
                {
                    Vector3 delta = transform.position - lastPosition;
                    collision.transform.position += new Vector3(delta.x, 0f, 0f);
                }
            }
        }
    }

    /// <summary>
    /// Bệ bay tự rơi khi người chơi dẫm lên và tự khôi phục sau 3 giây (Traps/Falling Platforms/On (32x10)).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SpriteSheetAnimator2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class FallingPlatform2D : MonoBehaviour
    {
        private SpriteRenderer sr;
        private SpriteSheetAnimator2D anim;
        private BoxCollider2D col;
        private Vector3 homePosition;
        private float fallDelay = 0.55f;
        private float respawnDelay = 3.0f;
        private bool isTriggered;

        public void Initialize(float delayBeforeFall = 0.55f, float delayBeforeRespawn = 3.0f)
        {
            sr = GetComponent<SpriteRenderer>();
            anim = GetComponent<SpriteSheetAnimator2D>();
            col = GetComponent<BoxCollider2D>();
            col.size = new Vector2(1.0f, 0.3f);
            transform.localScale = new Vector3(1.5f, 1.4f, 1f);
            homePosition = transform.position;
            fallDelay = delayBeforeFall;
            respawnDelay = delayBeforeRespawn;
            gameObject.tag = "SolidTerrain";

            anim.Play(PixelSpriteLibrary.GetStrip("Traps/Falling Platforms/On (32x10)", 32, 10), 20f, true);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (isTriggered) return;
            if (!collision.gameObject.CompareTag("Player")) return;

            if (collision.transform.position.y > transform.position.y + 0.15f)
            {
                StartCoroutine(FallAndRespawnRoutine());
            }
        }

        private IEnumerator FallAndRespawnRoutine()
        {
            isTriggered = true;
            float elapsed = 0f;
            while (elapsed < fallDelay)
            {
                elapsed += Time.deltaTime;
                float shakeX = Mathf.Sin(elapsed * 55f) * 0.06f;
                transform.position = homePosition + new Vector3(shakeX, 0f, 0f);
                yield return null;
            }

            col.enabled = false;
            float dropTimer = 0f;
            while (dropTimer < 0.45f)
            {
                dropTimer += Time.deltaTime;
                transform.position += Vector3.down * (Time.deltaTime * 7.5f);
                sr.color = new Color(1f, 1f, 1f, 1f - (dropTimer / 0.45f));
                yield return null;
            }

            sr.enabled = false;
            yield return new WaitForSeconds(respawnDelay);

            transform.position = homePosition;
            sr.color = Color.white;
            sr.enabled = true;
            col.enabled = true;
            isTriggered = false;
        }
    }

    /// <summary>
    /// Bẫy phun lửa theo chu kỳ (Traps/Fire/Off, Hit (16x32), On (16x32)).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SpriteSheetAnimator2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class PeriodicFireTrap2D : MonoBehaviour
    {
        private SpriteSheetAnimator2D anim;
        private Sprite[] offFrames;
        private Sprite[] hitFrames;
        private Sprite[] onFrames;

        private float activeDuration = 1.6f;
        private float inactiveDuration = 1.8f;
        private float timer;
        private bool isFiring;

        public void Initialize(float onTime = 1.6f, float offTime = 1.8f, float startOffset = 0f)
        {
            anim = GetComponent<SpriteSheetAnimator2D>();
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.45f, 0.9f);
            transform.localScale = new Vector3(1.35f, 1.35f, 1f);

            activeDuration = onTime;
            inactiveDuration = offTime;
            timer = startOffset;

            offFrames = PixelSpriteLibrary.GetStrip("Traps/Fire/Off", 16, 32);
            hitFrames = PixelSpriteLibrary.GetStrip("Traps/Fire/Hit (16x32)", 16, 32);
            onFrames = PixelSpriteLibrary.GetStrip("Traps/Fire/On (16x32)", 16, 32);
            anim.Play(offFrames, 12f, true);
        }

        private void Update()
        {
            timer += Time.deltaTime;
            float cycle = activeDuration + inactiveDuration;
            float phase = timer % cycle;

            bool shouldFire = phase >= inactiveDuration;
            if (shouldFire != isFiring)
            {
                isFiring = shouldFire;
                anim.Play(isFiring ? onFrames : offFrames, 18f, true);
            }
            else if (!isFiring && phase >= inactiveDuration - 0.45f)
            {
                // Pha nhấp nháy cảnh báo trước khi phun lửa
                anim.Play(hitFrames, 18f, true);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!isFiring) return;
            if (!other.CompareTag("Player")) return;

            PlayerHealth2D health = other.GetComponent<PlayerHealth2D>();
            if (health != null)
            {
                float dirX = other.transform.position.x >= transform.position.x ? 1f : -1f;
                health.TakeDamage(1, new Vector2(dirX * 5f, 9.5f));
            }
        }
    }

    /// <summary>
    /// Quả cầu gai đung đưa như con lắc vật lý (Traps/Spiked Ball/Spiked Ball.png & Chain.png).
    /// </summary>
    public class SpikedBallPendulum2D : MonoBehaviour
    {
        private Vector3 pivotPosition;
        private float chainLength = 2.8f;
        private float maxAngle = 55f;
        private float swingSpeed = 2.3f;
        private float timeOffset;

        private Transform ballTransform;
        private Transform[] chainLinks;

        public void Initialize(float length = 2.8f, float angleDeg = 55f, float speed = 2.3f)
        {
            pivotPosition = transform.position;
            chainLength = length;
            maxAngle = angleDeg;
            swingSpeed = speed;
            timeOffset = Random.Range(0f, 3f);

            int linkCount = 7;
            chainLinks = new Transform[linkCount];
            Sprite chainSp = PixelSpriteLibrary.GetSingle("Traps/Spiked Ball/Chain");

            for (int i = 0; i < linkCount; i++)
            {
                GameObject link = new GameObject($"PendulumChain_{i}");
                link.transform.SetParent(transform);
                var sr = link.AddComponent<SpriteRenderer>();
                sr.sprite = chainSp;
                sr.sortingOrder = 2;
                chainLinks[i] = link.transform;
            }

            GameObject ball = new GameObject("SpikedBallHead");
            ball.transform.SetParent(transform);
            ball.transform.localScale = new Vector3(1.35f, 1.35f, 1f);
            var ballSr = ball.AddComponent<SpriteRenderer>();
            ballSr.sprite = PixelSpriteLibrary.GetSingle("Traps/Spiked Ball/Spiked Ball");
            ballSr.sortingOrder = 4;

            var col = ball.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.42f;
            ball.AddComponent<PendulumBallHitbox>();

            ballTransform = ball.transform;
            Vector3 initialBallLocal = new Vector3(0f, -chainLength, 0f);
            ballTransform.localPosition = initialBallLocal;
            for (int i = 0; i < linkCount; i++)
            {
                chainLinks[i].localPosition = Vector3.Lerp(Vector3.zero, initialBallLocal, (float)i / linkCount);
            }
        }

        private void Update()
        {
            if (ballTransform == null) return;

            float angleRad = Mathf.Sin((Time.time + timeOffset) * swingSpeed) * (maxAngle * Mathf.Deg2Rad);
            Vector3 offset = new Vector3(Mathf.Sin(angleRad) * chainLength, -Mathf.Cos(angleRad) * chainLength, 0f);
            Vector3 ballPos = pivotPosition + offset;
            ballTransform.position = ballPos;
            ballTransform.Rotate(0f, 0f, 140f * Time.deltaTime);

            for (int i = 0; i < chainLinks.Length; i++)
            {
                float t = (float)i / chainLinks.Length;
                chainLinks[i].position = Vector3.Lerp(pivotPosition, ballPos, t);
            }
        }
    }

    public class PendulumBallHitbox : MonoBehaviour
    {
        private void OnTriggerStay2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            PlayerHealth2D health = other.GetComponent<PlayerHealth2D>();
            if (health != null)
            {
                float dirX = other.transform.position.x >= transform.position.x ? 1f : -1f;
                health.TakeDamage(1, new Vector2(dirX * 6.5f, 9.5f));
            }
        }
    }
}
