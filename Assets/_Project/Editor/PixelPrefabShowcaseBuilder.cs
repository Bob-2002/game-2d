#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using PixelAdventure2D.Boss;
using PixelAdventure2D.Core;
using PixelAdventure2D.Mechanics;
using PixelAdventure2D.Player;

namespace PixelAdventure2D.Editor
{
    /// <summary>
    /// Tự động tạo thư mục Assets/_Project/Prefabs/ chứa các Prefab mẫu trực quan
    /// (4 Nhân vật, Vật phẩm, Bẫy và Boss) có sẵn hình ảnh Sprite và đầy đủ Component
    /// để hiển thị trực tiếp trong cửa sổ Project của Unity Editor.
    /// </summary>
    [InitializeOnLoad]
    public static class PixelPrefabShowcaseBuilder
    {
        private const string PrefabsRoot = "Assets/_Project/Prefabs";
        private const string PlayersFolder = PrefabsRoot + "/Players";
        private const string ItemsFolder = PrefabsRoot + "/Items";
        private const string TrapsFolder = PrefabsRoot + "/Traps_And_Boss";
        private const string AudioFolder = PrefabsRoot + "/Audio";

        static PixelPrefabShowcaseBuilder()
        {
            EditorApplication.delayCall += EnsureShowcasePrefabsExist;
        }

        private static void EnsureShowcasePrefabsExist()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            var frogPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayersFolder + "/Player_NinjaFrog.prefab");
            bool hasAnimatorOnPlayers = frogPrefab != null && frogPrefab.GetComponent<Animator>() != null;

            if (Directory.Exists(PrefabsRoot)
                && Directory.GetFiles(PrefabsRoot, "*.prefab", SearchOption.AllDirectories).Length > 0
                && File.Exists(AudioFolder + "/RetroAudioManager.prefab")
                && hasAnimatorOnPlayers)
                return;

            BuildAllShowcasePrefabs(pingInProject: false);
        }

        [MenuItem("Pixel Adventure 2D/🧩 5. TẠO THƯ MỤC PREFABS MẪU (TRỰC QUAN)", false, 5)]
        public static void BuildAllShowcasePrefabsFromMenu()
        {
            BuildAllShowcasePrefabs(pingInProject: true);
        }

        public static void BuildAllShowcasePrefabs(bool pingInProject)
        {
            EnsureFolder(PrefabsRoot);
            EnsureFolder(PlayersFolder);
            EnsureFolder(ItemsFolder);
            EnsureFolder(TrapsFolder);
            EnsureFolder(AudioFolder);

            int created = 0;

            // 1. Nhóm 4 Nhân vật (Players)
            created += SavePlayerPrefab("Player_NinjaFrog", "Assets/Resources/PixelAdventure/Main Characters/Ninja Frog/Jump (32x32).png", "Assets/_Project/Animations/NinjaFrog/NinjaFrog_Animator.controller");
            created += SavePlayerPrefab("Player_MaskDude", "Assets/Resources/PixelAdventure/Main Characters/Mask Dude/Jump (32x32).png", "Assets/_Project/Animations/MaskDude/MaskDude_Animator.controller");
            created += SavePlayerPrefab("Player_VirtualGuy", "Assets/Resources/PixelAdventure/Main Characters/Virtual Guy/Jump (32x32).png", "Assets/_Project/Animations/VirtualGuy/VirtualGuy_Animator.controller");
            created += SavePlayerPrefab("Player_PinkMan", "Assets/Resources/PixelAdventure/Main Characters/Pink Man/Jump (32x32).png", "Assets/_Project/Animations/PinkMan/PinkMan_Animator.controller");

            // 2. Nhóm Vật phẩm & Mục tiêu (Items)
            created += SavePrefab<BreakableBox2D>(ItemsFolder, "BreakableBox", "Assets/Resources/PixelAdventure/Items/Boxes/Box1/Idle.png", go =>
            {
                go.tag = "SolidTerrain";
                var col = go.GetComponent<BoxCollider2D>();
                col.size = new Vector2(0.85f, 0.75f);
            });

            created += SavePrefab<StageCheckpoint2D>(ItemsFolder, "Checkpoint", "Assets/Resources/PixelAdventure/Items/Checkpoints/Checkpoint/Checkpoint (No Flag).png", go =>
            {
                var col = go.GetComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.95f, 1.6f);
            });

            created += SavePrefab<StageGoalTrophy2D>(ItemsFolder, "GoalTrophy", "Assets/Resources/PixelAdventure/Items/Checkpoints/End/End (Idle).png", go =>
            {
                var col = go.GetComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.1f, 1.4f);
            });

            created += SavePrefab<FruitCollectible>(ItemsFolder, "Fruit_Apple", "Assets/Resources/PixelAdventure/Items/Fruits/Apple.png", go =>
            {
                var col = go.GetComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.36f;
            });

            // 3. Nhóm Bẫy & Boss (Traps_And_Boss)
            created += SavePrefab<SpikeHeadBossAI2D>(TrapsFolder, "Boss_SpikeHead", "Assets/Resources/PixelAdventure/Traps/Spike Head/Idle.png", go =>
            {
                go.transform.localScale = new Vector3(2.2f, 2.2f, 1f);
                go.GetComponent<SpriteRenderer>().sortingOrder = 6;
                var col = go.GetComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.25f, 1.25f);
            });

            created += SavePrefab<MovingSaw2D>(TrapsFolder, "Trap_Saw", "Assets/Resources/PixelAdventure/Traps/Saw/Off.png", go =>
            {
                go.GetComponent<SpriteRenderer>().sortingOrder = 4;
                var col = go.GetComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.48f;
            });

            created += SavePrefab<PeriodicFireTrap2D>(TrapsFolder, "Trap_Fire", "Assets/Resources/PixelAdventure/Traps/Fire/Off.png", go =>
            {
                go.transform.localScale = new Vector3(1.35f, 1.35f, 1f);
                var col = go.GetComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.45f, 0.9f);
            });

            created += SavePrefab<StaticSpikeHazard2D>(TrapsFolder, "Trap_Spikes", "Assets/Resources/PixelAdventure/Traps/Spikes/Idle.png", go =>
            {
                var col = go.GetComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.42f, 0.28f);
                col.offset = new Vector2(0f, -0.1f);
            });

            created += SavePrefab<Trampoline2D>(TrapsFolder, "Trap_Trampoline", "Assets/Resources/PixelAdventure/Traps/Trampoline/Idle.png", go =>
            {
                var col = go.GetComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.82f, 0.55f);
            });

            created += SavePrefab<FanWindZone2D>(TrapsFolder, "Trap_Fan", "Assets/Resources/PixelAdventure/Traps/Fan/Off.png", go =>
            {
                var col = go.GetComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.85f, 4.2f);
                col.offset = new Vector2(0f, 2.1f);
            });

            created += SavePrefab<FallingPlatform2D>(TrapsFolder, "Trap_FallingPlatform", "Assets/Resources/PixelAdventure/Traps/Falling Platforms/Off.png", go =>
            {
                go.tag = "SolidTerrain";
                go.transform.localScale = new Vector3(1.5f, 1.4f, 1f);
                go.GetComponent<BoxCollider2D>().size = new Vector2(1.0f, 0.3f);
            });

            created += SavePrefab<CrusherHeadAI2D>(TrapsFolder, "Trap_CrusherRockHead", "Assets/Resources/PixelAdventure/Traps/Rock Head/Idle.png", go =>
            {
                go.tag = "SolidTerrain";
                go.GetComponent<BoxCollider2D>().size = new Vector2(1.1f, 1.1f);
            });

            created += SavePrefab<SpikedBallPendulum2D>(TrapsFolder, "Trap_SpikedBall", "Assets/Resources/PixelAdventure/Traps/Spiked Ball/Spiked Ball.png", go =>
            {
                go.GetComponent<SpriteRenderer>().sortingOrder = 4;
                var col = go.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.42f;
            });

            // 4. Nhóm Âm thanh (Audio)
            created += SavePrefab<RetroAudioManager>(AudioFolder, "RetroAudioManager", null, go =>
            {
                var src = go.GetComponent<AudioSource>();
                if (src != null)
                {
                    src.playOnAwake = false;
                    src.volume = 0.45f;
                }
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (pingInProject)
            {
                UnityEngine.Object folderObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(PrefabsRoot);
                if (folderObj != null)
                {
                    EditorGUIUtility.PingObject(folderObj);
                    Selection.activeObject = folderObj;
                }
            }

            Debug.Log($"[PixelPrefabShowcaseBuilder] Đã tạo {created} Prefab mẫu trực quan trong {PrefabsRoot}!");
        }

        private static int SavePlayerPrefab(string prefabName, string spriteAssetPath, string animatorControllerPath)
        {
            return SavePrefab<PlayerController2D>(PlayersFolder, prefabName, spriteAssetPath, go =>
            {
                go.tag = "Player";
                go.AddComponent<PlayerHealth2D>();

                var animCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(animatorControllerPath);
                if (animCtrl != null)
                {
                    var animator = go.AddComponent<Animator>();
                    animator.runtimeAnimatorController = animCtrl;
                }

                var sr = go.GetComponent<SpriteRenderer>();
                sr.sortingOrder = 10;

                var rb = go.GetComponent<Rigidbody2D>();
                rb.gravityScale = 3.2f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;

                var col = go.GetComponent<BoxCollider2D>();
                col.size = new Vector2(0.58f, 0.78f);
                col.offset = new Vector2(0f, -0.08f);
            });
        }

        private static int SavePrefab<TPrimary>(string folder, string prefabName, string spriteAssetPath, Action<GameObject> configure = null)
            where TPrimary : Component
        {
            GameObject temp = new GameObject(prefabName);
            try
            {
                if (!string.IsNullOrEmpty(spriteAssetPath) && temp.GetComponent<SpriteRenderer>() == null)
                    temp.AddComponent<SpriteRenderer>();

                temp.AddComponent<TPrimary>();

                if (!string.IsNullOrEmpty(spriteAssetPath))
                {
                    Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spriteAssetPath);
                    if (sp != null)
                        temp.GetComponent<SpriteRenderer>().sprite = sp;
                    else
                        Debug.LogWarning($"[PixelPrefabShowcaseBuilder] Không tìm thấy Sprite tại: {spriteAssetPath}");
                }

                configure?.Invoke(temp);

                string assetPath = $"{folder}/{prefabName}.prefab";
                PrefabUtility.SaveAsPrefabAsset(temp, assetPath);
                return 1;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath))
                return;

            string parent = Path.GetDirectoryName(assetFolderPath)?.Replace("\\", "/");
            string name = Path.GetFileName(assetFolderPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
