#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using PixelAdventure2D.Core;
using PixelAdventure2D.Managers;
using PixelAdventure2D.Player;

namespace PixelAdventure2D.Editor
{
    /// <summary>
    /// Tự động chuẩn hóa mọi ảnh trong Assets/Resources/PixelAdventure/ ngay khi Unity import:
    /// FilterMode.Point (không nhòe pixel), Uncompressed, FullRect (hỗ trợ Tiled/9-Slice) và PPU = 32.
    /// </summary>
    public class PixelAdventureAssetPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace("\\", "/").Contains("Assets/Resources/PixelAdventure/"))
                return;

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            if (importer.spriteImportMode != SpriteImportMode.Multiple)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
            }
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = 32f;
            importer.mipmapEnabled = false;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }

    /// <summary>
    /// Công cụ 1-Click trên thanh Menu của Unity Editor:
    /// - Tự động cấu hình toàn bộ ảnh trong Assets/Resources/PixelAdventure/ sang chuẩn Pixel-Perfect (FilterMode.Point, Uncompressed).
    /// - Tự động phóng to toàn màn hình (Maximize Game View) khi bấm Play.
    /// </summary>
    [InitializeOnLoad]
    public static class PixelAdventureSceneBuilder
    {
        private const string AutoFullscreenPrefKey = "PixelAdv_AutoFullscreenOnPlay";

        static PixelAdventureSceneBuilder()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static bool IsAutoFullscreenEnabled => EditorPrefs.GetBool(AutoFullscreenPrefKey, true);

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !IsAutoFullscreenEnabled)
                return;

            try
            {
                System.Type gameViewType = System.Type.GetType("UnityEditor.GameView,UnityEditor");
                if (gameViewType != null)
                {
                    Object[] windows = Resources.FindObjectsOfTypeAll(gameViewType);
                    if (windows != null && windows.Length > 0 && windows[0] is EditorWindow gv)
                    {
                        gv.maximized = true;
                        gv.Focus();
                        return;
                    }
                }
            }
            catch { }

            if (EditorWindow.focusedWindow != null)
            {
                EditorWindow.focusedWindow.maximized = true;
            }
        }

        [MenuItem("Pixel Adventure 2D/🖥️ 3. BẬT/TẮT FULL MÀN HÌNH KHI PLAY", false, 3)]
        public static void ToggleAutoFullscreen()
        {
            bool next = !IsAutoFullscreenEnabled;
            EditorPrefs.SetBool(AutoFullscreenPrefKey, next);
            Debug.Log($"[PixelAdventureSceneBuilder] Tự động Full Màn Hình khi Play: {(next ? "BẬT" : "TẮT")}");
        }
        [MenuItem("Pixel Adventure 2D/🚀 1. DỰNG TRỌN BỘ GAME PIXEL ADVENTURE 2D (1-CLICK)", false, 1)]
        public static void BuildFullPixelAdventureGame()
        {
            ConfigureAllSpritesPixelPerfect();

            if (Application.isPlaying)
            {
                PixelAdventureBootstrapper.BuildRuntimeGameRoot();
                return;
            }

            // Dựng sẵn bản xem trước Màn 1 & Nhân vật ngay trên Scene & Hierarchy ở Edit Mode
            EnsureEditModePreviewInActiveScene();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            if (EditorUtility.DisplayDialog(
                "Đã Cài Đặt Trọn Bộ Pixel Adventure 2D!",
                "Toàn bộ 175 Sprite từ Pixel_Adventure_1.zip đã được cấu hình Pixel-Perfect và kết nối với 4 Màn Chơi + Boss Đầu Gai!\n\n" +
                "Bạn có muốn BẤM PLAY CHẠY THỬ GAME NGAY BÂY GIỜ không?",
                "Chạy Game Ngay (Play)",
                "Để sau"))
            {
                EditorApplication.isPlaying = true;
            }
        }

        public static void EnsureEditModePreviewInActiveScene()
        {
            GameObject launcher = GameObject.Find("PixelAdventure_AutoLauncher");
            if (launcher != null) Object.DestroyImmediate(launcher);

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5.4f;
                cam.transform.position = new Vector3(1.5f, 0.2f, -10f);
            }

            GameObject previewObj = GameObject.Find("--- PIXEL ADVENTURE 2D (SCENE VIEW) ---");
            if (previewObj == null)
            {
                previewObj = new GameObject("--- PIXEL ADVENTURE 2D (SCENE VIEW) ---");
            }

            var preview = previewObj.GetComponent<PixelEditModePreview>();
            if (preview == null)
            {
                preview = previewObj.AddComponent<PixelEditModePreview>();
            }
            preview.RebuildPreview();
        }

        public static void BakeEditPreviewToSampleScene()
        {
            ConfigureAllSpritesPixelPerfect();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            EnsureEditModePreviewInActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[PixelAdventureSceneBuilder] Đã lưu bản xem trước Màn 1 & Nhân vật vào SampleScene.unity!");
        }

        [MenuItem("Pixel Adventure 2D/🎨 2. CẤU HÌNH LẠI PIXEL-PERFECT CHO TOÀN BỘ SPRITE", false, 2)]
        public static void ConfigureAllSpritesPixelPerfect()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/PixelAdventure" });
            int count = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.filterMode != FilterMode.Point)
                {
                    importer.filterMode = FilterMode.Point;
                    changed = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    changed = true;
                }
                if (Mathf.Abs(importer.spritePixelsPerUnit - 32f) > 0.01f)
                {
                    importer.spritePixelsPerUnit = 32f;
                    changed = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    count++;
                }
            }

            Debug.Log($"[PixelAdventureSceneBuilder] Đã tối ưu hóa Pixel-Perfect cho {count}/{guids.Length} texture trong Assets/Resources/PixelAdventure!");
        }

        [MenuItem("Pixel Adventure 2D/📦 4. ĐÓNG GÓI GAME WINDOWS (.EXE)", false, 4)]
        public static void BuildWindows64()
        {
            ConfigureAllSpritesPixelPerfect();

            PlayerSettings.productName = "Pixel Adventure 2D";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string outputDir = Path.Combine(projectRoot, "Builds", "Win64");
            if (!Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            string exePath = Path.Combine(outputDir, "PixelAdventure2D.exe");
            string[] scenes = new[] { "Assets/Scenes/SampleScene.unity" };

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[PixelAdventureSceneBuilder] BUILD THÀNH CÔNG! Output: {exePath} ({summary.totalSize / (1024f * 1024f):F1} MB)");
                if (!Application.isBatchMode)
                {
                    EditorUtility.RevealInFinder(exePath);
                }
            }
            else
            {
                Debug.LogError($"[PixelAdventureSceneBuilder] BUILD THẤT BẠI! Kết quả: {summary.result}, Số lỗi: {summary.totalErrors}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}
#endif
