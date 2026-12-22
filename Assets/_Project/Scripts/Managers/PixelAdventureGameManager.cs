using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using PixelAdventure2D.Boss;
using PixelAdventure2D.Core;
using PixelAdventure2D.Mechanics;
using PixelAdventure2D.Player;

namespace PixelAdventure2D.Managers
{
    [Serializable]
    public class LeaderboardEntry
    {
        public int score;
        public string characterName;
        public string stageReached;
        public int totalStars;
        public string timestamp;
    }

    [Serializable]
    public class LeaderboardData
    {
        public List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
    }

    /// <summary>
    /// Quản lý Vòng Lặp Trò Chơi, Menu Chọn Nhân Vật & Kỹ Năng,
    /// Bảng Xếp Hạng lưu điểm mỗi lượt chơi, Màn hình Thua Cuộc khi hết tim và HUD tối giản.
    /// </summary>
    public class PixelAdventureGameManager : MonoBehaviour
    {
        public static PixelAdventureGameManager Instance { get; private set; }

        private const string LeaderboardPrefKey = "PixelAdv_Leaderboard_V1";
        private const int MaxLeaderboardEntries = 8;
        private static string LeaderboardFilePath => Path.Combine(Application.persistentDataPath, "leaderboard.json");

        private PlayerController2D playerController;
        private PlayerHealth2D playerHealth;
        private GameObject activeStageRoot;

        private int currentStage = 1;
        private int fruitsCollected;
        private int totalFruitsInStage;
        private int totalScore;
        private int scoreAtStageStart;
        private float stageTimer;
        private bool isStageCleared;
        private bool isGameOver;
        private int lastEarnedStars;
        private bool currentRunRecorded;

        private bool isMenuOpen = true;
        private bool showLeaderboardInMenu;
        private bool hasStartedRun;
        private CharacterType selectedCharacter = CharacterType.NinjaFrog;

        private LeaderboardData cachedLeaderboard;

        private Texture2D darkOverlayTex;
        private Texture2D panelBgTex;
        private Texture2D cardNormalTex;
        private Texture2D cardSelectedTex;
        private Texture2D rowEvenTex;
        private Texture2D rowOddTex;
        private Texture2D hudPillTex;
        private Sprite[][] characterIdlePreviews;

        private static readonly string[] CharacterSkillDetails = new string[]
        {
            "• Nhảy đúp cao hơn +18%\n• Bám & trượt tường êm hơn\n• Tốc độ: 7.6  |  Lực nhảy: 12.6",
            "• Khởi đầu với 1 Khiên Hộ Mệnh\n• Chặn 1 lần chạm bẫy không mất máu\n• Tự hồi khiên mỗi khi qua màn",
            "• Tốc độ chạy nhanh nhất (8.4)\n• Kỹ năng Lướt trên không (Shift / K)\n• Hồi chiêu lướt nhanh: 0.95 giây",
            "• Từ trường tự hút Trái cây (3.8m)\n• Bật Lò xo cao hơn +20%\n• Tốc độ: 7.6  |  Lực nhảy: 12.4"
        };

        public int CurrentStage => currentStage;
        public int FruitsCollected => fruitsCollected;
        public int TotalFruitsInStage => totalFruitsInStage;
        public int Score => totalScore;
        public bool IsMenuOpen => isMenuOpen;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            FruitCollectible.OnAnyFruitSpawned += HandleFruitSpawned;
            FruitCollectible.OnAnyFruitCollected += HandleFruitCollected;
            StageGoalTrophy2D.OnAnyStageGoalReached += HandleStageGoalReached;
            PlayerHealth2D.OnPlayerGameOver += HandlePlayerGameOver;
        }

        private void OnDisable()
        {
            FruitCollectible.OnAnyFruitSpawned -= HandleFruitSpawned;
            FruitCollectible.OnAnyFruitCollected -= HandleFruitCollected;
            StageGoalTrophy2D.OnAnyStageGoalReached -= HandleStageGoalReached;
            PlayerHealth2D.OnPlayerGameOver -= HandlePlayerGameOver;
        }

        public void InitializeGame(PlayerController2D player, PlayerHealth2D health)
        {
            playerController = player;
            playerHealth = health;
            LoadLeaderboard();
            ResetAllProgress();
            hasStartedRun = false;
            LoadStage(1);
            OpenMenu();
        }

        public void ResetAllProgress()
        {
            totalScore = 0;
            scoreAtStageStart = 0;
            fruitsCollected = 0;
            lastEarnedStars = 0;
            isGameOver = false;
            currentRunRecorded = false;

            for (int s = 1; s <= 4; s++)
            {
                PlayerPrefs.DeleteKey($"PixelAdv_Stage_{s}_Stars");
            }
            PlayerPrefs.DeleteKey("PixelAdv_BestScore");
            PlayerPrefs.Save();
        }

        public void OpenMenu(bool openLeaderboard = false)
        {
            isMenuOpen = true;
            showLeaderboardInMenu = openLeaderboard;
            Time.timeScale = 0f;
            if (playerController != null)
            {
                selectedCharacter = playerController.ActiveProfile != null
                    ? playerController.ActiveProfile.Type
                    : selectedCharacter;
                playerController.SetControlLocked(true);
            }
        }

        public void StartNewGameFromMenu()
        {
            if (hasStartedRun && totalScore > 0 && !currentRunRecorded)
            {
                RecordCurrentRunToLeaderboard($"Dừng ở Màn {currentStage}");
            }

            ResetAllProgress();
            hasStartedRun = true;
            isMenuOpen = false;
            showLeaderboardInMenu = false;
            LoadStage(1);
        }

        public void ContinueFromMenu()
        {
            if (!hasStartedRun || isGameOver)
            {
                StartNewGameFromMenu();
                return;
            }

            if (playerController != null)
            {
                playerController.ApplyCharacter(selectedCharacter);
            }

            isMenuOpen = false;
            showLeaderboardInMenu = false;
            Time.timeScale = 1f;
            playerController?.SetControlLocked(false);
        }

        public void ReplayCurrentStage()
        {
            totalScore = scoreAtStageStart;
            isGameOver = false;
            currentRunRecorded = false;
            PlayerPrefs.DeleteKey($"PixelAdv_Stage_{currentStage}_Stars");
            PlayerPrefs.Save();
            LoadStage(currentStage);
        }

        public void AdvanceToNextStage()
        {
            scoreAtStageStart = totalScore;
            LoadStage(currentStage + 1);
        }

        public void LoadStage(int stageIndex)
        {
            currentStage = Mathf.Clamp(stageIndex, 1, 4);
            fruitsCollected = 0;
            totalFruitsInStage = 0;
            stageTimer = 0f;
            isStageCleared = false;
            isGameOver = false;
            lastEarnedStars = 0;

            if (playerController != null)
            {
                playerController.ApplyCharacter(selectedCharacter);
            }

            if (activeStageRoot != null)
            {
                Destroy(activeStageRoot);
            }

            activeStageRoot = PixelLevelBuilderRuntime.BuildStage(currentStage, playerController, playerHealth);

            if (isMenuOpen)
            {
                Time.timeScale = 0f;
                playerController?.SetControlLocked(true);
            }
            else
            {
                Time.timeScale = 1f;
                playerController?.SetControlLocked(false);
            }
        }

        private void Update()
        {
            if (PixelInput.GetMenuToggleDown())
            {
                if (isMenuOpen)
                {
                    if (showLeaderboardInMenu)
                    {
                        showLeaderboardInMenu = false;
                    }
                    else if (hasStartedRun && !isStageCleared && !isGameOver)
                    {
                        ContinueFromMenu();
                    }
                }
                else if (!isGameOver)
                {
                    OpenMenu();
                }
                return;
            }

            if (isMenuOpen || isGameOver) return;

            if (!isStageCleared)
            {
                stageTimer += Time.deltaTime;
            }

            if (PixelInput.GetRestartDown())
            {
                ReplayCurrentStage();
            }

            int charKey = PixelInput.GetCharacterHotkeyDown();
            if (charKey >= 0)
            {
                selectedCharacter = (CharacterType)charKey;
            }
        }

        private void HandleFruitSpawned()
        {
            totalFruitsInStage++;
        }

        private void HandleFruitCollected(int points)
        {
            fruitsCollected++;
            totalScore += points;
        }

        private void HandleStageGoalReached()
        {
            if (isStageCleared || isGameOver) return;
            isStageCleared = true;

            lastEarnedStars = 1;
            if (totalFruitsInStage <= 0 || fruitsCollected >= Mathf.CeilToInt(totalFruitsInStage * 0.5f))
                lastEarnedStars = 2;
            if ((totalFruitsInStage > 0 && fruitsCollected >= totalFruitsInStage) || stageTimer < 45f)
                lastEarnedStars = 3;

            totalScore += lastEarnedStars * 30;
            SaveStageProgress(currentStage, lastEarnedStars, totalScore);

            if (currentStage == 4)
            {
                RecordCurrentRunToLeaderboard("Phá Đảo (Màn 4) 🏆");
            }
        }

        private void HandlePlayerGameOver()
        {
            if (isGameOver || isStageCleared) return;
            isGameOver = true;
            Time.timeScale = 0f;
            RecordCurrentRunToLeaderboard($"Thua ở Màn {currentStage}");
        }

        private int SumCurrentRunStars()
        {
            int sum = 0;
            for (int s = 1; s <= 4; s++)
            {
                sum += GetSavedStars(s);
            }
            return sum;
        }

        private void RecordCurrentRunToLeaderboard(string resultLabel)
        {
            if (currentRunRecorded) return;
            currentRunRecorded = true;

            LoadLeaderboard();
            string charName = playerController != null && playerController.ActiveProfile != null
                ? playerController.ActiveProfile.DisplayName
                : CharacterProfile.Get(selectedCharacter).DisplayName;

            cachedLeaderboard.entries.Add(new LeaderboardEntry
            {
                score = totalScore,
                characterName = charName,
                stageReached = resultLabel,
                totalStars = SumCurrentRunStars(),
                timestamp = DateTime.Now.ToString("HH:mm dd/MM")
            });

            cachedLeaderboard.entries.Sort((a, b) =>
            {
                int cmp = b.score.CompareTo(a.score);
                return cmp != 0 ? cmp : b.totalStars.CompareTo(a.totalStars);
            });

            if (cachedLeaderboard.entries.Count > MaxLeaderboardEntries)
            {
                cachedLeaderboard.entries.RemoveRange(MaxLeaderboardEntries, cachedLeaderboard.entries.Count - MaxLeaderboardEntries);
            }

            SaveLeaderboard();
        }

        private void LoadLeaderboard()
        {
            string json = PlayerPrefs.GetString(LeaderboardPrefKey, "");
            if (string.IsNullOrEmpty(json) && File.Exists(LeaderboardFilePath))
            {
                try { json = File.ReadAllText(LeaderboardFilePath); }
                catch { json = ""; }
            }

            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    cachedLeaderboard = JsonUtility.FromJson<LeaderboardData>(json);
                }
                catch
                {
                    cachedLeaderboard = null;
                }
            }

            if (cachedLeaderboard == null || cachedLeaderboard.entries == null)
            {
                cachedLeaderboard = new LeaderboardData();
            }
            else if (cachedLeaderboard.entries.Count > 0 && !File.Exists(LeaderboardFilePath))
            {
                WriteLeaderboardJsonFile();
            }
        }

        private void SaveLeaderboard()
        {
            if (cachedLeaderboard == null) return;
            string json = JsonUtility.ToJson(cachedLeaderboard);
            PlayerPrefs.SetString(LeaderboardPrefKey, json);
            PlayerPrefs.Save();
            WriteLeaderboardJsonFile();
        }

        private void WriteLeaderboardJsonFile()
        {
            try
            {
                string prettyJson = JsonUtility.ToJson(cachedLeaderboard, true);
                string dir = Path.GetDirectoryName(LeaderboardFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(LeaderboardFilePath, prettyJson);
            }
            catch { }
        }

        private void ClearLeaderboard()
        {
            cachedLeaderboard = new LeaderboardData();
            PlayerPrefs.DeleteKey(LeaderboardPrefKey);
            PlayerPrefs.Save();
            try
            {
                if (File.Exists(LeaderboardFilePath))
                    File.Delete(LeaderboardFilePath);
            }
            catch { }
        }

        private static void SaveStageProgress(int stage, int stars, int score)
        {
            string starKey = $"PixelAdv_Stage_{stage}_Stars";
            PlayerPrefs.SetInt(starKey, stars);

            int bestScore = PlayerPrefs.GetInt("PixelAdv_BestScore", 0);
            if (score > bestScore)
            {
                PlayerPrefs.SetInt("PixelAdv_BestScore", score);
            }
            PlayerPrefs.Save();
        }

        public static int GetSavedStars(int stage)
        {
            return PlayerPrefs.GetInt($"PixelAdv_Stage_{stage}_Stars", 0);
        }

        private void EnsureGuiAssets()
        {
            if (darkOverlayTex == null) darkOverlayTex = MakeSolidTex(new Color(0.06f, 0.07f, 0.12f, 0.88f));
            if (panelBgTex == null) panelBgTex = MakeSolidTex(new Color(0.11f, 0.13f, 0.20f, 0.98f));
            if (cardNormalTex == null) cardNormalTex = MakeSolidTex(new Color(0.16f, 0.19f, 0.28f, 0.96f));
            if (cardSelectedTex == null) cardSelectedTex = MakeSolidTex(new Color(0.14f, 0.34f, 0.26f, 0.98f));
            if (rowEvenTex == null) rowEvenTex = MakeSolidTex(new Color(0.15f, 0.18f, 0.26f, 0.95f));
            if (rowOddTex == null) rowOddTex = MakeSolidTex(new Color(0.19f, 0.22f, 0.31f, 0.95f));
            if (hudPillTex == null) hudPillTex = MakeSolidTex(new Color(0.07f, 0.09f, 0.14f, 0.72f));

            if (characterIdlePreviews == null)
            {
                characterIdlePreviews = new Sprite[CharacterProfile.Count][];
                for (int i = 0; i < CharacterProfile.Count; i++)
                {
                    var prof = CharacterProfile.Get((CharacterType)i);
                    characterIdlePreviews[i] = PixelSpriteLibrary.GetStrip($"Main Characters/{prof.FolderName}/Idle (32x32)", 32, 32);
                }
            }
        }

        private static Texture2D MakeSolidTex(Color c)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, c);
            tex.Apply();
            return tex;
        }

        private void OnGUI()
        {
            EnsureGuiAssets();

            if (isMenuOpen)
            {
                if (showLeaderboardInMenu)
                    DrawLeaderboardMenu();
                else
                    DrawCharacterMenu();
                return;
            }

            DrawMinimalInGameHud();
        }

        private void DrawCharacterMenu()
        {
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), darkOverlayTex);

            float panelW = Mathf.Min(1080f, Screen.width - 36f);
            float panelH = Mathf.Min(560f, Screen.height - 36f);
            float panelX = (Screen.width - panelW) * 0.5f;
            float panelY = (Screen.height - panelH) * 0.5f;

            GUI.DrawTexture(new Rect(panelX, panelY, panelW, panelH), panelBgTex);

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            GUIStyle subTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter
            };
            GUIStyle cardNameStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            GUIStyle skillHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            GUIStyle skillStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft
            };
            GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };

            GUI.color = new Color(1f, 0.9f, 0.35f);
            GUI.Label(new Rect(panelX + 20f, panelY + 16f, panelW - 40f, 36f),
                "🎮 PIXEL ADVENTURE 2D — CHỌN NHÂN VẬT & KỸ NĂNG", titleStyle);

            GUI.color = new Color(0.8f, 0.88f, 1f);
            GUI.Label(new Rect(panelX + 20f, panelY + 54f, panelW - 40f, 24f),
                "Chọn nhân vật với kỹ năng riêng bên dưới rồi bấm Bắt Đầu Chơi Mới (chinh phục từ Màn 1 đến Màn 4).", subTitleStyle);

            float innerPad = 24f;
            float cardSpacing = 14f;
            float cardW = (panelW - innerPad * 2f - cardSpacing * 3f) / 4f;
            float cardH = 320f;
            float cardsTopY = panelY + 92f;

            for (int i = 0; i < CharacterProfile.Count; i++)
            {
                CharacterType cType = (CharacterType)i;
                CharacterProfile prof = CharacterProfile.Get(cType);
                bool isSelected = (selectedCharacter == cType);

                float cx = panelX + innerPad + i * (cardW + cardSpacing);
                float cy = cardsTopY;
                Rect cardRect = new Rect(cx, cy, cardW, cardH);
                GUI.color = Color.white;
                GUI.DrawTexture(cardRect, isSelected ? cardSelectedTex : cardNormalTex);

                Sprite[] frames = characterIdlePreviews[i];
                if (frames != null && frames.Length > 0)
                {
                    int frameIdx = Mathf.FloorToInt(Time.realtimeSinceStartup * 14f) % frames.Length;
                    Sprite sp = frames[frameIdx];
                    if (sp != null && sp.texture != null)
                    {
                        float spriteSize = 72f;
                        Rect drawRect = new Rect(cx + (cardW - spriteSize) * 0.5f, cy + 16f, spriteSize, spriteSize);
                        Rect uv = new Rect(
                            sp.rect.x / sp.texture.width,
                            sp.rect.y / sp.texture.height,
                            sp.rect.width / sp.texture.width,
                            sp.rect.height / sp.texture.height
                        );
                        GUI.DrawTextureWithTexCoords(drawRect, sp.texture, uv);
                    }
                }

                GUI.color = prof.ThemeColor;
                GUI.Label(new Rect(cx + 8f, cy + 96f, cardW - 16f, 26f), prof.DisplayName, cardNameStyle);

                GUI.color = new Color(1f, 0.92f, 0.55f);
                GUI.Label(new Rect(cx + 12f, cy + 128f, cardW - 24f, 20f), "Kỹ năng & Tính năng:", skillHeaderStyle);

                GUI.color = Color.white;
                GUI.Label(new Rect(cx + 12f, cy + 150f, cardW - 24f, 105f), CharacterSkillDetails[i], skillStyle);

                GUI.backgroundColor = isSelected ? new Color(0.28f, 0.9f, 0.45f) : new Color(0.85f, 0.9f, 1f);
                string selectLabel = isSelected ? "✓ ĐANG CHỌN" : "CHỌN NHÂN VẬT";
                if (GUI.Button(new Rect(cx + 14f, cy + cardH - 48f, cardW - 28f, 34f), selectLabel, btnStyle))
                {
                    selectedCharacter = cType;
                    playerController?.ApplyCharacter(selectedCharacter);
                }
                GUI.backgroundColor = Color.white;
            }

            GUI.color = new Color(0.82f, 0.9f, 1f);
            GUI.Label(new Rect(panelX + 20f, cardsTopY + cardH + 18f, panelW - 40f, 24f),
                "⌨️ Điều khiển: A/D hoặc Mũi tên (Di chuyển)  •  Space / W (Nhảy, Nhảy đúp, Bật tường)  •  Shift / K (Lướt - Virtual Guy)  •  R (Chơi lại)  •  Esc (Menu)",
                new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter });
            GUI.color = Color.white;

            float btnY = panelY + panelH - 70f;
            GUIStyle mainBtnStyle = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold };

            if (hasStartedRun && !isStageCleared && !isGameOver)
            {
                float totalBtnsW = 760f;
                float startX = panelX + (panelW - totalBtnsW) * 0.5f;

                GUI.backgroundColor = new Color(0.25f, 0.95f, 0.45f);
                if (GUI.Button(new Rect(startX, btnY, 240f, 46f), "▶  CHƠI MỚI (MÀN 1)", mainBtnStyle))
                {
                    StartNewGameFromMenu();
                }

                GUI.backgroundColor = new Color(0.35f, 0.82f, 1f);
                if (GUI.Button(new Rect(startX + 260f, btnY, 240f, 46f), $"⏯  TIẾP TỤC (MÀN {currentStage})", mainBtnStyle))
                {
                    ContinueFromMenu();
                }

                GUI.backgroundColor = new Color(1f, 0.82f, 0.3f);
                if (GUI.Button(new Rect(startX + 520f, btnY, 240f, 46f), "🏆  BẢNG XẾP HẠNG", mainBtnStyle))
                {
                    LoadLeaderboard();
                    showLeaderboardInMenu = true;
                }
            }
            else
            {
                float totalBtnsW = 540f;
                float startX = panelX + (panelW - totalBtnsW) * 0.5f;

                GUI.backgroundColor = new Color(0.25f, 0.95f, 0.45f);
                if (GUI.Button(new Rect(startX, btnY, 260f, 46f), "▶  BẮT ĐẦU CHƠI MỚI", mainBtnStyle))
                {
                    StartNewGameFromMenu();
                }

                GUI.backgroundColor = new Color(1f, 0.82f, 0.3f);
                if (GUI.Button(new Rect(startX + 280f, btnY, 260f, 46f), "🏆  BẢNG XẾP HẠNG", mainBtnStyle))
                {
                    LoadLeaderboard();
                    showLeaderboardInMenu = true;
                }
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawLeaderboardMenu()
        {
            LoadLeaderboard();
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), darkOverlayTex);

            float panelW = Mathf.Min(920f, Screen.width - 36f);
            float panelH = Mathf.Min(540f, Screen.height - 36f);
            float panelX = (Screen.width - panelW) * 0.5f;
            float panelY = (Screen.height - panelH) * 0.5f;

            GUI.DrawTexture(new Rect(panelX, panelY, panelW, panelH), panelBgTex);

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 23,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            GUIStyle headerCellStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            GUIStyle rowCellStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft
            };
            GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };

            GUI.color = new Color(1f, 0.88f, 0.3f);
            GUI.Label(new Rect(panelX + 20f, panelY + 18f, panelW - 40f, 36f),
                "🏆 BẢNG XẾP HẠNG ĐIỂM CAO (TOP 8 LƯỢT CHƠI)", titleStyle);

            float tableX = panelX + 28f;
            float tableW = panelW - 56f;
            float headerY = panelY + 72f;

            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(tableX, headerY, tableW, 34f), cardSelectedTex);

            GUI.color = new Color(1f, 0.92f, 0.55f);
            GUI.Label(new Rect(tableX + 12f, headerY, 60f, 34f), "Hạng", headerCellStyle);
            GUI.Label(new Rect(tableX + 75f, headerY, 100f, 34f), "Điểm", headerCellStyle);
            GUI.Label(new Rect(tableX + 180f, headerY, 250f, 34f), "Nhân Vật", headerCellStyle);
            GUI.Label(new Rect(tableX + 435f, headerY, 210f, 34f), "Kết Quả", headerCellStyle);
            GUI.Label(new Rect(tableX + 650f, headerY, 80f, 34f), "Sao", headerCellStyle);
            GUI.Label(new Rect(tableX + 735f, headerY, 130f, 34f), "Thời Gian", headerCellStyle);

            var entries = cachedLeaderboard != null ? cachedLeaderboard.entries : null;
            if (entries == null || entries.Count == 0)
            {
                GUI.color = new Color(0.8f, 0.85f, 0.95f);
                GUI.Label(new Rect(tableX, headerY + 90f, tableW, 40f),
                    "Chưa có lượt chơi nào được lưu. Hãy hoàn thành hoặc kết thúc một lượt chơi để ghi danh lên bảng xếp hạng!",
                    new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter });
            }
            else
            {
                for (int i = 0; i < entries.Count && i < MaxLeaderboardEntries; i++)
                {
                    var e = entries[i];
                    float ry = headerY + 38f + i * 38f;
                    GUI.color = Color.white;
                    GUI.DrawTexture(new Rect(tableX, ry, tableW, 34f), (i % 2 == 0) ? rowEvenTex : rowOddTex);

                    GUI.color = i == 0 ? new Color(1f, 0.88f, 0.25f) : (i == 1 ? new Color(0.82f, 0.92f, 1f) : (i == 2 ? new Color(1f, 0.72f, 0.45f) : Color.white));
                    string rankLabel = i == 0 ? "🥇 #1" : (i == 1 ? "🥈 #2" : (i == 2 ? "🥉 #3" : $"#{i + 1}"));

                    GUI.Label(new Rect(tableX + 12f, ry, 60f, 34f), rankLabel, rowCellStyle);
                    GUI.Label(new Rect(tableX + 75f, ry, 100f, 34f), e.score.ToString(), rowCellStyle);
                    GUI.Label(new Rect(tableX + 180f, ry, 250f, 34f), e.characterName, rowCellStyle);
                    GUI.Label(new Rect(tableX + 435f, ry, 210f, 34f), e.stageReached, rowCellStyle);
                    GUI.Label(new Rect(tableX + 650f, ry, 80f, 34f), $"⭐ {e.totalStars}", rowCellStyle);
                    GUI.Label(new Rect(tableX + 735f, ry, 130f, 34f), e.timestamp, rowCellStyle);
                }
            }

            GUI.color = Color.white;
            float footerY = panelY + panelH - 64f;
            float btnsW = 480f;
            float btnStartX = panelX + (panelW - btnsW) * 0.5f;

            GUI.backgroundColor = new Color(0.35f, 0.82f, 1f);
            if (GUI.Button(new Rect(btnStartX, footerY, 240f, 42f), "⬅  QUAY LẠI MENU", btnStyle))
            {
                showLeaderboardInMenu = false;
            }

            GUI.backgroundColor = new Color(0.95f, 0.42f, 0.42f);
            if (GUI.Button(new Rect(btnStartX + 260f, footerY, 220f, 42f), "🗑️  XÓA LỊCH SỬ BXH", btnStyle))
            {
                ClearLeaderboard();
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawMinimalInGameHud()
        {
            GUIStyle hudTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold
            };

            // 1. Thanh trạng thái gọn góc trên bên trái
            Rect hudRect = new Rect(14, 12, 360, 34);
            GUI.DrawTexture(hudRect, hudPillTex);

            string hearts = "";
            if (playerHealth != null)
            {
                for (int i = 0; i < playerHealth.MaxHealth; i++)
                    hearts += (i < playerHealth.CurrentHealth) ? "❤️" : "🖤";
                if (playerHealth.HasShield) hearts += " 🛡️";
            }

            GUI.color = Color.white;
            GUI.Label(new Rect(hudRect.x + 12, hudRect.y, hudRect.width - 24, hudRect.height),
                $"Màn {currentStage}  |  {hearts}  |  🍎 {fruitsCollected}/{Mathf.Max(fruitsCollected, totalFruitsInStage)}  |  🏆 {totalScore}", hudTextStyle);

            // 2. Nút mở Menu góc trên bên phải
            if (GUI.Button(new Rect(Screen.width - 134, 12, 120, 32), "☰ MENU (Esc)", btnStyle))
            {
                OpenMenu();
            }

            // 3. Thanh máu Boss Đầu Gai ở Màn 4
            if (SpikeHeadBossAI2D.ActiveBoss != null && !isGameOver)
            {
                var boss = SpikeHeadBossAI2D.ActiveBoss;
                Rect bossRect = new Rect(Screen.width * 0.5f - 180, 12, 360, 44);
                GUI.DrawTexture(bossRect, hudPillTex);

                string hpBar = "";
                for (int i = 0; i < boss.MaxHP; i++)
                    hpBar += (i < boss.CurrentHP) ? "🟥" : "⬛";

                GUI.color = boss.IsVulnerable ? Color.green : (boss.IsEnraged ? new Color(1f, 0.4f, 0.4f) : new Color(1f, 0.9f, 0.35f));
                string bossStatus = boss.IsVulnerable ? "CHOÁNG! Dẫm lên đầu Boss!" : (boss.IsEnraged ? "TRÙM CUỒNG NỘ" : "TRÙM ĐẦU GAI");
                GUI.Label(new Rect(bossRect.x + 12, bossRect.y + 2, bossRect.width - 24, 40),
                    $"👑 {bossStatus}: {hpBar}", new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter });
                GUI.color = Color.white;
            }

            // 4. Bảng Thua Cuộc (Game Over) khi hết tim
            if (isGameOver)
            {
                DrawGameOverPopup(btnStyle);
                return;
            }

            // 5. Bảng Kết Quả Khi Chạm Cúp Về Đích
            if (isStageCleared)
            {
                DrawStageClearedPopup(btnStyle);
            }
        }

        private void DrawGameOverPopup(GUIStyle btnStyle)
        {
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), darkOverlayTex);

            float w = 520f;
            float h = 390f;
            Rect boxRect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            GUI.DrawTexture(boxRect, panelBgTex);

            GUILayout.BeginArea(new Rect(boxRect.x + 20, boxRect.y + 16, boxRect.width - 40, boxRect.height - 32));
            GUIStyle headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            GUIStyle infoStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            GUIStyle rankStyle = new GUIStyle(GUI.skin.label) { fontSize = 12 };

            GUI.color = new Color(1f, 0.35f, 0.35f);
            GUILayout.Label("💀 THUA CUỘC — BẠN ĐÃ HẾT MẠNG!", headerStyle);
            GUILayout.Space(4);

            GUI.color = Color.white;
            GUILayout.Label($"Dừng bước tại Màn {currentStage}   |   Điểm đạt được: {totalScore}   |   Tổng sao: ⭐ {SumCurrentRunStars()}", infoStyle);
            GUILayout.Space(10);

            GUI.color = new Color(1f, 0.88f, 0.35f);
            GUILayout.Label("🏆 TOP 5 BẢNG XẾP HẠNG ĐIỂM:", new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold });
            GUI.color = Color.white;

            LoadLeaderboard();
            var entries = cachedLeaderboard.entries;
            for (int i = 0; i < Mathf.Min(5, entries.Count); i++)
            {
                var e = entries[i];
                GUILayout.Label($"#{i + 1}  •  {e.score} điểm  •  {e.characterName}  ({e.stageReached})", rankStyle);
            }

            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();

            GUI.backgroundColor = new Color(0.3f, 0.92f, 0.45f);
            if (GUILayout.Button("🔄 Chơi Lại Màn Này", btnStyle, GUILayout.Height(38)))
            {
                ReplayCurrentStage();
            }

            GUI.backgroundColor = new Color(0.35f, 0.82f, 1f);
            if (GUILayout.Button("▶ Chơi Mới (Màn 1)", btnStyle, GUILayout.Height(38)))
            {
                StartNewGameFromMenu();
            }

            GUI.backgroundColor = new Color(1f, 0.82f, 0.3f);
            if (GUILayout.Button("🏆 Xem BXH", btnStyle, GUILayout.Height(38)))
            {
                OpenMenu(true);
            }

            GUI.backgroundColor = Color.white;
            if (GUILayout.Button("☰ Menu", btnStyle, GUILayout.Height(38)))
            {
                OpenMenu(false);
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawStageClearedPopup(GUIStyle btnStyle)
        {
            Rect winRect = new Rect(Screen.width * 0.5f - 230, Screen.height * 0.5f - 120, 460, 240);
            GUI.DrawTexture(winRect, panelBgTex);
            GUILayout.BeginArea(new Rect(winRect.x + 16, winRect.y + 14, winRect.width - 32, winRect.height - 28));

            GUIStyle winHeaderStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            GUIStyle winInfoStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold };

            GUI.color = new Color(1f, 0.9f, 0.25f);
            string header = (currentStage == 4)
                ? "🏆 CHIẾN THẮNG TRÙM CUỐI! 🏆"
                : $"🎉 HOÀN THÀNH MÀN {currentStage}! 🎉";
            GUILayout.Label(header, winHeaderStyle);
            GUILayout.Space(8);

            GUI.color = Color.white;
            GUILayout.Label($"Đánh giá: {new string('⭐', lastEarnedStars)} ({lastEarnedStars}/3 Sao)", winInfoStyle);
            GUILayout.Label($"Trái cây: {fruitsCollected}/{Mathf.Max(fruitsCollected, totalFruitsInStage)}", winInfoStyle);
            GUILayout.Label($"Thời gian: {stageTimer:F1} giây  |  Tổng điểm: {totalScore}", winInfoStyle);
            GUILayout.Space(14);

            GUILayout.BeginHorizontal();
            if (currentStage < 4)
            {
                GUI.backgroundColor = new Color(0.3f, 0.95f, 0.45f);
                if (GUILayout.Button($"▶️ Qua Màn {currentStage + 1}", btnStyle, GUILayout.Height(36)))
                {
                    AdvanceToNextStage();
                }
            }
            else
            {
                GUI.backgroundColor = new Color(0.3f, 0.95f, 0.45f);
                if (GUILayout.Button("🔄 Chơi Mới (Màn 1)", btnStyle, GUILayout.Height(36)))
                {
                    StartNewGameFromMenu();
                }

                GUI.backgroundColor = new Color(1f, 0.82f, 0.3f);
                if (GUILayout.Button("🏆 Xem BXH", btnStyle, GUILayout.Height(36)))
                {
                    OpenMenu(true);
                }
            }

            GUI.backgroundColor = Color.white;
            if (GUILayout.Button("🔁 Chơi Lại", btnStyle, GUILayout.Height(36)))
            {
                ReplayCurrentStage();
            }

            if (GUILayout.Button("☰ Menu", btnStyle, GUILayout.Height(36)))
            {
                OpenMenu(false);
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
