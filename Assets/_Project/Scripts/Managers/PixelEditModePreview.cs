using UnityEngine;
using PixelAdventure2D.Core;

namespace PixelAdventure2D.Managers
{
    /// <summary>
    /// Hiển thị sẵn Nhân vật cùng TẤT CẢ 4 Màn chơi (Màn 1, Màn 2, Màn 3, Màn 4 Boss)
    /// ngay trên khung Scene & Hierarchy ở chế độ Edit Mode (khi chưa bấm Play),
    /// sắp xếp theo lưới 2x2 không chồng lấn để giáo viên mở Unity lên là xem được toàn bộ 4 map.
    /// Khi bấm Play, PixelAdventureBootstrapper sẽ dọn bản xem trước này và khởi chạy game thật.
    /// </summary>
    [ExecuteAlways]
    public class PixelEditModePreview : MonoBehaviour
    {
        private static readonly Vector3[] StageOffsets = new Vector3[]
        {
            new Vector3(0f, 0f, 0f),      // Màn 1: Khu Rừng Khởi Đầu (Trên - Trái)
            new Vector3(85f, 0f, 0f),     // Màn 2: Nhà Máy Cơ Khí (Trên - Phải)
            new Vector3(0f, -40f, 0f),    // Màn 3: Hầm Ngục Đá Tảng (Dưới - Trái)
            new Vector3(85f, -40f, 0f),   // Màn 4: Đấu Trường Trùm Đầu Gai (Dưới - Phải)
        };

        private static readonly string[] StageNames = new string[]
        {
            "--- MAP 1: KHU RUNG KHOI DAU ---",
            "--- MAP 2: NHA MAY CO KHI ---",
            "--- MAP 3: HAM NGUC DA TANG ---",
            "--- MAP 4: DAU TRUONG TRUM DAU GAI ---"
        };

        private void OnEnable()
        {
            if (Application.isPlaying)
                return;

            RebuildPreview();
        }

        private void OnDisable()
        {
            if (!Application.isPlaying)
            {
                ClearChildren();
            }
        }

        public void RebuildPreview()
        {
            if (Application.isPlaying)
                return;

            ClearChildren();

            // 1. Nhân vật mẫu (Ninja Frog) đứng tại điểm xuất phát Màn 1
            GameObject previewPlayer = new GameObject("PixelAdventure_Player (Preview)");
            previewPlayer.transform.SetParent(transform);
            previewPlayer.transform.position = new Vector3(-8.5f, -1.2f, 0f);
            var sr = previewPlayer.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
            Sprite[] idle = PixelSpriteLibrary.GetStrip("Main Characters/Ninja Frog/Idle (32x32)", 32, 32);
            if (idle != null && idle.Length > 0)
            {
                sr.sprite = idle[0];
            }
#if UNITY_EDITOR
            var animCtrl = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/_Project/Animations/NinjaFrog/NinjaFrog_Animator.controller");
            if (animCtrl != null)
            {
                var editorAnim = previewPlayer.AddComponent<Animator>();
                editorAnim.runtimeAnimatorController = animCtrl;
            }
#endif
            MarkTreeDontSave(previewPlayer);

            // 2. Dựng đầy đủ cả 4 Màn chơi xếp thành lưới 2x2 trong Scene View
            for (int stageIdx = 1; stageIdx <= 4; stageIdx++)
            {
                GameObject stageRoot = PixelLevelBuilderRuntime.BuildStage(stageIdx, null, null);
                stageRoot.name = StageNames[stageIdx - 1];
                stageRoot.transform.SetParent(transform);
                stageRoot.transform.position = StageOffsets[stageIdx - 1];
                MarkTreeDontSave(stageRoot);
            }
        }

        private void ClearChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }
        }

        private static void MarkTreeDontSave(GameObject root)
        {
            if (root == null) return;
            root.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            foreach (Transform t in root.transform)
            {
                MarkTreeDontSave(t.gameObject);
            }
        }
    }
}
