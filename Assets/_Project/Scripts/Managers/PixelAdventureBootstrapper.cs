using UnityEngine;
using PixelAdventure2D.Core;
using PixelAdventure2D.Player;

namespace PixelAdventure2D.Managers
{
    /// <summary>
    /// Tự động khởi tạo toàn bộ hệ thống Pixel Adventure 2D ngay khi người dùng bấm nút Play trong Unity Editor
    /// (kể cả khi đang mở SampleScene trống). Không cần kéo thả bất kỳ Prefab nào bằng tay.
    /// </summary>
    public static class PixelAdventureBootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootOnPlay()
        {
            // Xóa bản xem trước ở Edit Mode trước khi dựng nhân vật & màn chơi thật
            foreach (var preview in Object.FindObjectsByType<PixelEditModePreview>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(preview.gameObject);
            }

            if (Object.FindFirstObjectByType<PixelAdventureGameManager>() != null)
            {
                return;
            }

            BuildRuntimeGameRoot();
        }

        public static GameObject BuildRuntimeGameRoot()
        {
            foreach (var preview in Object.FindObjectsByType<PixelEditModePreview>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(preview.gameObject);
            }

            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            Screen.fullScreen = true;

            GameObject existing = GameObject.Find("--- PIXEL ADVENTURE 2D SYSTEM ---");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject root = new GameObject("--- PIXEL ADVENTURE 2D SYSTEM ---");

            // 1. Thiết lập Main Camera 2D Orthographic
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.backgroundColor = new Color(0.13f, 0.12f, 0.19f);
            cam.clearFlags = CameraClearFlags.SolidColor;

            CameraFollow2D camFollow = cam.GetComponent<CameraFollow2D>();
            if (camFollow == null) camFollow = cam.gameObject.AddComponent<CameraFollow2D>();

            // 2. Thiết lập Bộ tổng hợp âm thanh 8-Bit (RetroAudioManager)
            GameObject audioObj = new GameObject("RetroAudioManager");
            audioObj.transform.SetParent(root.transform);
            audioObj.AddComponent<AudioSource>();
            audioObj.AddComponent<RetroAudioManager>();

            // 3. Tạo Nhân vật Người Chơi (PlayerController2D + PlayerHealth2D)
            GameObject playerObj = new GameObject("PixelAdventure_Player");
            playerObj.transform.SetParent(root.transform);
            playerObj.tag = "Player";
            var sr = playerObj.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
            playerObj.AddComponent<SpriteSheetAnimator2D>();
            playerObj.AddComponent<Rigidbody2D>();
            playerObj.AddComponent<BoxCollider2D>();
            var playerController = playerObj.AddComponent<PlayerController2D>();
            var playerHealth = playerObj.AddComponent<PlayerHealth2D>();
            playerController.BindHealth(playerHealth);

            camFollow.SetTarget(playerObj.transform);

            // 4. Tạo Game Manager và khởi chạy Màn 1
            GameObject gmObj = new GameObject("PixelAdventureGameManager");
            gmObj.transform.SetParent(root.transform);
            var gm = gmObj.AddComponent<PixelAdventureGameManager>();
            gm.InitializeGame(playerController, playerHealth);

            return root;
        }
    }
}
