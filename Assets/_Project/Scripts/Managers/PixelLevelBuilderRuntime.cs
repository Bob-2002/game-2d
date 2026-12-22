using UnityEngine;
using PixelAdventure2D.Boss;
using PixelAdventure2D.Core;
using PixelAdventure2D.Mechanics;
using PixelAdventure2D.Player;

namespace PixelAdventure2D.Managers
{
    /// <summary>
    /// Bộ dựng 4 Màn Chơi (Level Builder) bằng code sử dụng 100% tài nguyên thật từ Pixel_Adventure_1.zip:
    /// - Màn 1: Khu Rừng Khởi Đầu (Green Background, Thùng gỗ, Trái cây, Lò xo, Gai nhọn, Checkpoint, Cúp)
    /// - Màn 2: Nhà Máy Cơ Khí (Brown Background, Lưỡi cưa xích, Bệ di chuyển, Bệ tự rơi, Quạt gió, Bẫy lửa)
    /// - Màn 3: Hầm Ngục Đá Tảng (Purple Background, Sàn Băng trơn & Bùn lún, Cầu gai con lắc, Đầu đá & Đầu gai AI)
    /// - Màn 4: Đấu Trường Trùm Đầu Gai (Yellow Background, Đấu trường khép kín, Lò xo hai cánh & Trùm SpikeHeadBossAI2D)
    /// </summary>
    public static class PixelLevelBuilderRuntime
    {
        public static GameObject BuildStage(int stageIndex, PlayerController2D player, PlayerHealth2D health)
        {
            GameObject stageRoot = new GameObject($"--- STAGE {stageIndex} ROOT ---");
            Vector3 startPos = new Vector3(-8f, -1.2f, 0f);

            switch (stageIndex)
            {
                case 1:
                    BuildTiledBackground(stageRoot.transform, "Background/Green", new Vector2(70f, 34f));
                    BuildStage1_GreenForest(stageRoot.transform, out startPos);
                    break;
                case 2:
                    BuildTiledBackground(stageRoot.transform, "Background/Brown", new Vector2(78f, 34f));
                    BuildStage2_MechanicalFactory(stageRoot.transform, out startPos);
                    break;
                case 3:
                    BuildTiledBackground(stageRoot.transform, "Background/Purple", new Vector2(82f, 34f));
                    BuildStage3_StoneDungeon(stageRoot.transform, out startPos);
                    break;
                case 4:
                default:
                    BuildTiledBackground(stageRoot.transform, "Background/Yellow", new Vector2(54f, 32f));
                    BuildStage4_BossArena(stageRoot.transform, out startPos);
                    break;
            }

            if (player != null && health != null)
            {
                bool grantShield = player.ActiveProfile != null && player.ActiveProfile.HasStartShield;
                health.ResetForNewStage(startPos, grantShield);
            }

            return stageRoot;
        }

        private static void BuildStage1_GreenForest(Transform root, out Vector3 playerStart)
        {
            int theme = 1; // Rừng cỏ xanh
            playerStart = new Vector3(-8.5f, -1.2f, 0f);

            // 1. Khu xuất phát
            CreateTerrainBlock(root, theme, new Vector2(-6.5f, -3.2f), new Vector2(8.0f, 1.5f));
            CreateStartFlag(root, new Vector3(-8.5f, -1.45f, 0f));
            CreateFruitArc(root, new Vector3(-5.5f, -1.4f, 0f), 3, 1.1f, 0);

            // 2. Bậc nhảy + Thùng gỗ đập vỡ rơi quà
            CreateTerrainBlock(root, theme, new Vector2(0.5f, -2.2f), new Vector2(4.5f, 1.5f));
            CreateSpikesRow(root, new Vector3(-0.6f, -1.3f, 0f), 2);
            CreateBreakableBox(root, new Vector3(1.2f, -1.05f, 0f), 1, 2);
            CreateBreakableBox(root, new Vector3(2.1f, -1.05f, 0f), 2, 2);

            // 3. Bệ lò xo bật nhảy lên tầng cao
            CreateTerrainBlock(root, theme, new Vector2(6.5f, -2.5f), new Vector2(5.0f, 1.5f));
            CreateTrampoline(root, new Vector3(5.2f, -1.45f, 0f), 17.5f);
            CreateFruitArc(root, new Vector3(5.2f, 1.2f, 0f), 3, 0.9f, 2);

            // 4. Bệ tầng cao + Cờ Lưu Điểm (Checkpoint)
            CreateTerrainBlock(root, theme, new Vector2(11.5f, 0.8f), new Vector2(6.5f, 1.5f));
            CreateCheckpointFlag(root, new Vector3(10.0f, 2.55f, 0f));
            CreateBreakableBox(root, new Vector3(12.6f, 1.95f, 0f), 3, 2);
            CreateFruitArc(root, new Vector3(11.2f, 2.3f, 0f), 3, 1.0f, 4);

            // 5. Cầu nhảy vượt gai & tường bật (Wall Jump) tới Cúp Về Đích
            CreateTerrainBlock(root, theme, new Vector2(18.5f, -1.2f), new Vector2(6.0f, 1.5f));
            CreateSpikesRow(root, new Vector3(17.5f, -0.3f, 0f), 3);
            CreateTrampoline(root, new Vector3(20.2f, -0.15f, 0f), 18.0f);

            CreateTerrainBlock(root, theme, new Vector2(26.0f, 1.4f), new Vector2(6.5f, 1.5f));
            CreateFruitArc(root, new Vector3(24.5f, 2.9f, 0f), 3, 1.0f, 6);
            CreateGoalTrophy(root, new Vector3(27.8f, 3.15f, 0f));
        }

        private static void BuildStage2_MechanicalFactory(Transform root, out Vector3 playerStart)
        {
            int theme = 2; // Gạch nhà máy cam/nâu
            playerStart = new Vector3(-9.5f, -1.2f, 0f);

            // 1. Sàn xuất phát + Bẫy lửa chu kỳ
            CreateTerrainBlock(root, theme, new Vector2(-7.5f, -3.2f), new Vector2(7.0f, 1.5f));
            CreateStartFlag(root, new Vector3(-9.5f, -1.45f, 0f));
            CreateFireTrap(root, new Vector3(-5.8f, -1.95f, 0f), 1.5f, 1.8f, 0f);
            CreateFruitArc(root, new Vector3(-7.0f, -1.2f, 0f), 3, 1.0f, 1);

            // 2. Chuỗi 3 Bệ dẫm tự rơi (Falling Platforms) + Lưỡi cưa chạy dọc xích
            CreateFallingPlatform(root, new Vector3(-2.2f, -2.0f, 0f));
            CreateFallingPlatform(root, new Vector3(0.4f, -1.5f, 0f));
            CreateFallingPlatform(root, new Vector3(3.0f, -1.0f, 0f));
            CreateMovingSaw(root, new Vector3(-1.5f, 0.2f, 0f), new Vector3(2.5f, 0.2f, 0f), 3.2f);
            CreateFruitArc(root, new Vector3(-1.0f, 0.8f, 0f), 3, 1.3f, 3);

            // 3. Khu Quạt Gió (Fan Wind Zone) đẩy bay lên tầng trên + Checkpoint
            CreateTerrainBlock(root, theme, new Vector2(7.5f, -2.5f), new Vector2(5.5f, 1.5f));
            CreateFanWind(root, new Vector3(8.5f, -1.6f, 0f), 11.5f, 5.2f);

            CreateTerrainBlock(root, theme, new Vector2(13.5f, 1.2f), new Vector2(6.5f, 1.5f));
            CreateCheckpointFlag(root, new Vector3(11.8f, 2.95f, 0f));
            CreateBreakableBox(root, new Vector3(14.5f, 2.35f, 0f), 2, 2);

            // 4. Bệ di chuyển theo dây xích (Moving Platform) vượt qua 2 Lưỡi cưa
            CreateMovingPlatform(root, new Vector3(18.0f, 1.2f, 0f), new Vector3(24.0f, 1.2f, 0f), 2.8f);
            CreateMovingSaw(root, new Vector3(21.0f, -0.5f, 0f), new Vector3(21.0f, 3.0f, 0f), 3.0f);
            CreateFruitArc(root, new Vector3(19.5f, 2.7f, 0f), 3, 1.3f, 5);

            // 5. Đích đến Nhà máy
            CreateTerrainBlock(root, theme, new Vector2(28.5f, 1.2f), new Vector2(6.5f, 1.5f));
            CreateFireTrap(root, new Vector3(26.8f, 2.45f, 0f), 1.4f, 1.8f, 0.7f);
            CreateGoalTrophy(root, new Vector3(30.2f, 2.95f, 0f));
        }

        private static void BuildStage3_StoneDungeon(Transform root, out Vector3 playerStart)
        {
            int theme = 3; // Đá hầm ngục tím
            playerStart = new Vector3(-9.5f, -1.2f, 0f);

            // 1. Hành lang Băng Trơn (Ice Surface) + Cầu gai con lắc (Spiked Ball Pendulum)
            CreateTerrainBlock(root, theme, new Vector2(-5.5f, -3.2f), new Vector2(11.0f, 1.5f));
            CreateStartFlag(root, new Vector3(-9.5f, -1.45f, 0f));
            CreateSurfaceZone(root, SurfaceZone2D.SurfaceType.Ice, new Vector3(-4.5f, -2.42f, 0f), new Vector2(7.5f, 0.18f));
            CreatePendulum(root, new Vector3(-4.5f, 0.8f, 0f), 2.6f, 52f, 2.4f);
            CreateFruitArc(root, new Vector3(-6.5f, -1.4f, 0f), 4, 1.2f, 0);

            // 2. Hành lang Đầu Đá đập (Rock Head AI)
            CreateTerrainBlock(root, theme, new Vector2(4.5f, -2.5f), new Vector2(7.5f, 1.5f));
            CreateCrusherHead(root, false, new Vector3(3.2f, 1.4f, 0f), 2.6f);
            CreateCrusherHead(root, true, new Vector3(6.2f, 1.4f, 0f), 2.6f);
            CreateFruitArc(root, new Vector3(3.2f, -1.0f, 0f), 3, 1.4f, 4);

            // 3. Điểm Checkpoint giữa hầm ngục + Thùng gỗ & Lò xo
            CreateTerrainBlock(root, theme, new Vector2(12.0f, -1.5f), new Vector2(5.5f, 1.5f));
            CreateCheckpointFlag(root, new Vector3(10.8f, 0.25f, 0f));
            CreateBreakableBox(root, new Vector3(12.8f, -0.35f, 0f), 1, 2);
            CreateTrampoline(root, new Vector3(13.8f, -0.45f, 0f), 18.5f);

            // 4. Đầm Bùn Làm Chậm (Mud Surface) + Cầu gai đung đưa + Đầu Gai canh cổng
            CreateTerrainBlock(root, theme, new Vector2(20.5f, 1.0f), new Vector2(10.5f, 1.5f));
            CreateSurfaceZone(root, SurfaceZone2D.SurfaceType.Mud, new Vector3(19.0f, 1.78f, 0f), new Vector2(5.5f, 0.18f));
            CreatePendulum(root, new Vector3(18.5f, 4.5f, 0f), 2.5f, 55f, 2.6f);
            CreateCrusherHead(root, true, new Vector3(22.2f, 4.8f, 0f), 2.5f);
            CreateFruitArc(root, new Vector3(17.5f, 2.6f, 0f), 3, 1.4f, 6);

            // 5. Cúp Qua Màn 3
            CreateGoalTrophy(root, new Vector3(24.5f, 2.75f, 0f));
        }

        private static void BuildStage4_BossArena(Transform root, out Vector3 playerStart)
        {
            int theme = 4; // Đấu trường vàng kim
            playerStart = new Vector3(-6.2f, -2.0f, 0f);

            // 1. Sàn đấu trường và 2 tường chắn hai bên (hỗ trợ Wall Jump)
            CreateTerrainBlock(root, theme, new Vector2(0f, -4.0f), new Vector2(18.5f, 1.6f));
            CreateTerrainBlock(root, 5, new Vector2(-9.5f, 0.5f), new Vector2(1.4f, 10.5f));
            CreateTerrainBlock(root, 5, new Vector2(9.5f, 0.5f), new Vector2(1.4f, 10.5f));
            CreateTerrainBlock(root, 5, new Vector2(0f, 5.8f), new Vector2(20.4f, 1.2f));

            // 2. Hai Lò xo & hai Bệ cao ở hai cánh để người chơi bật nhảy cao dẫm lên đỉnh đầu Boss khi Boss đập đất
            CreateTrampoline(root, new Vector3(-6.8f, -2.9f, 0f), 19.2f);
            CreateTrampoline(root, new Vector3(6.8f, -2.9f, 0f), 19.2f);

            CreateTerrainBlock(root, theme, new Vector2(-5.2f, -0.5f), new Vector2(3.2f, 0.7f));
            CreateTerrainBlock(root, theme, new Vector2(5.2f, -0.5f), new Vector2(3.2f, 0.7f));

            // 3. Thùng gỗ tiếp tế trái cây ở hai bên
            CreateBreakableBox(root, new Vector3(-5.2f, 0.35f, 0f), 2, 2);
            CreateBreakableBox(root, new Vector3(5.2f, 0.35f, 0f), 2, 2);
            CreateFruitArc(root, new Vector3(-2.2f, -1.8f, 0f), 4, 1.4f, 2);

            // 4. Triệu hồi Trùm Đầu Gai Khổng Lồ (Spike Head Boss)
            GameObject bossObj = new GameObject("SpikeHeadBoss_Final");
            bossObj.transform.SetParent(root);
            var boss = bossObj.AddComponent<SpikeHeadBossAI2D>();
            boss.Initialize(Vector3.zero, -5.8f, 5.8f, 3.2f, -1.95f);
        }

        private static void BuildTiledBackground(Transform root, string bgPath, Vector2 size)
        {
            GameObject bgObj = new GameObject("TiledBackground");
            bgObj.transform.SetParent(root);
            bgObj.transform.position = new Vector3(8f, 0f, 5f);

            Texture2D tex = PixelSpriteLibrary.LoadCrispTexture(bgPath);
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Repeat;
                Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
                SpriteRenderer sr = bgObj.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = size;
                sr.sortingOrder = -20;
            }
        }

        private static GameObject CreateTerrainBlock(Transform root, int theme, Vector2 center, Vector2 size)
        {
            GameObject block = new GameObject($"TerrainBlock_{theme}");
            block.transform.SetParent(root);
            block.transform.position = new Vector3(center.x, center.y, 0f);
            block.tag = "SolidTerrain";

            SpriteRenderer sr = block.AddComponent<SpriteRenderer>();
            sr.sprite = PixelSpriteLibrary.GetTerrain9Slice(theme);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = size;
            sr.sortingOrder = 0;

            BoxCollider2D col = block.AddComponent<BoxCollider2D>();
            col.size = size;
            return block;
        }

        private static void CreateFruitArc(Transform root, Vector3 startPos, int count, float spacingX, int startFruitIdx)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject fObj = new GameObject($"Fruit_{i}");
                fObj.transform.SetParent(root);
                float arcY = Mathf.Sin(((float)i / Mathf.Max(1, count - 1)) * Mathf.PI) * 0.55f;
                fObj.transform.position = startPos + new Vector3(i * spacingX, arcY, 0f);
                var fruit = fObj.AddComponent<FruitCollectible>();
                fruit.Initialize(FruitCollectible.GetFruitNameByIndex(startFruitIdx + i), 50, true);
            }
        }

        private static void CreateBreakableBox(Transform root, Vector3 pos, int variant, int hp)
        {
            GameObject obj = new GameObject($"BreakableBox_{variant}");
            obj.transform.SetParent(root);
            obj.transform.position = pos;
            obj.AddComponent<BreakableBox2D>().Initialize(variant, hp);
        }

        private static void CreateTrampoline(Transform root, Vector3 pos, float bounceVel)
        {
            GameObject obj = new GameObject("Trampoline");
            obj.transform.SetParent(root);
            obj.transform.position = pos;
            obj.AddComponent<Trampoline2D>().Initialize(bounceVel);
        }

        private static void CreateFanWind(Transform root, Vector3 pos, float windVel, float height)
        {
            GameObject obj = new GameObject("FanWindZone");
            obj.transform.SetParent(root);
            obj.transform.position = pos;
            obj.AddComponent<FanWindZone2D>().Initialize(windVel, height);
        }

        private static void CreateSpikesRow(Transform root, Vector3 startPos, int count)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject obj = new GameObject($"Spikes_{i}");
                obj.transform.SetParent(root);
                obj.transform.position = startPos + new Vector3(i * 0.52f, 0f, 0f);
                obj.AddComponent<StaticSpikeHazard2D>().Initialize();
            }
        }

        private static void CreateMovingSaw(Transform root, Vector3 a, Vector3 b, float speed)
        {
            GameObject obj = new GameObject("MovingSaw");
            obj.transform.SetParent(root);
            obj.transform.position = a;
            obj.AddComponent<MovingSaw2D>().Initialize(a, b, speed);
        }

        private static void CreateMovingPlatform(Transform root, Vector3 a, Vector3 b, float speed)
        {
            GameObject obj = new GameObject("MovingPlatform");
            obj.transform.SetParent(root);
            obj.transform.position = a;
            obj.AddComponent<MovingPlatform2D>().Initialize(a, b, speed);
        }

        private static void CreateFallingPlatform(Transform root, Vector3 pos)
        {
            GameObject obj = new GameObject("FallingPlatform");
            obj.transform.SetParent(root);
            obj.transform.position = pos;
            obj.AddComponent<FallingPlatform2D>().Initialize();
        }

        private static void CreateFireTrap(Transform root, Vector3 pos, float onTime, float offTime, float offset)
        {
            GameObject obj = new GameObject("PeriodicFireTrap");
            obj.transform.SetParent(root);
            obj.transform.position = pos;
            obj.AddComponent<PeriodicFireTrap2D>().Initialize(onTime, offTime, offset);
        }

        private static void CreatePendulum(Transform root, Vector3 pivot, float length, float angle, float speed)
        {
            GameObject obj = new GameObject("SpikedBallPendulum");
            obj.transform.SetParent(root);
            obj.transform.position = pivot;
            obj.AddComponent<SpikedBallPendulum2D>().Initialize(length, angle, speed);
        }

        private static void CreateSurfaceZone(Transform root, SurfaceZone2D.SurfaceType type, Vector3 pos, Vector2 size)
        {
            GameObject obj = new GameObject($"Surface_{type}");
            obj.transform.SetParent(root);
            obj.transform.position = pos;
            obj.AddComponent<SurfaceZone2D>().Initialize(type, size);
        }

        private static void CreateCrusherHead(Transform root, bool isSpikeHead, Vector3 homePos, float dropDist)
        {
            GameObject obj = new GameObject(isSpikeHead ? "SpikeHeadAI" : "RockHeadAI");
            obj.transform.SetParent(root);
            obj.transform.position = homePos;
            obj.AddComponent<CrusherHeadAI2D>().Initialize(isSpikeHead, homePos, dropDist);
        }

        private static void CreateStartFlag(Transform root, Vector3 pos)
        {
            GameObject obj = new GameObject("StageStartPoint");
            obj.transform.SetParent(root);
            obj.transform.position = pos;
            obj.AddComponent<StageCheckpoint2D>().Initialize(true);
        }

        private static void CreateCheckpointFlag(Transform root, Vector3 pos)
        {
            GameObject obj = new GameObject("StageCheckpointFlag");
            obj.transform.SetParent(root);
            obj.transform.position = pos;
            obj.AddComponent<StageCheckpoint2D>().Initialize(false);
        }

        private static void CreateGoalTrophy(Transform root, Vector3 pos)
        {
            GameObject obj = new GameObject("StageGoalTrophy");
            obj.transform.SetParent(root);
            obj.transform.position = pos;
            obj.AddComponent<StageGoalTrophy2D>().Initialize();
        }
    }
}
