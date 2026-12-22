# Pixel Adventure 2D

Game platformer 2D phong cách pixel art xây dựng bằng **Unity 6000.5.7f1** (C#).

---

## Tính năng chính

- **4 nhân vật chơi được:** `Mask Dude`, `Ninja Frog`, `Pink Man`, `Virtual Guy` (đổi nhanh trong game bằng `F1`–`F4`).
- **Cơ chế di chuyển:** Chạy, nhảy, nhảy đôi (double jump), lướt (dash), quản lý máu & hồi sinh tại checkpoint.
- **Màn chơi & bẫy đa dạng:** Hộp có thể phá (`BreakableBox2D`), trái cây thu thập (`FruitCollectible`), bệ bật (`Trampoline`), quạt gió (`Fan`), chướng ngại vật/nền di chuyển (`MovingHazardsAndPlatforms2D`), đá nghiền (`CrusherHeadAI2D`), cưa, gai, lửa, bóng gai, nền rơi.
- **Đánh Boss:** `SpikeHeadBossAI2D`.
- **Âm thanh & hiệu ứng:** Hệ thống âm thanh retro (`RetroAudioManager`), hoạt ảnh sprite sheet (`SpriteSheetAnimator2D`), camera bám theo nhân vật (`CameraFollow2D`).

---

## Điều khiển

| Phím | Chức năng |
| :--- | :--- |
| `A` / `D` hoặc `←` / `→` | Di chuyển trái / phải |
| `Space` / `W` / `↑` / `J` | Nhảy / Nhảy đôi |
| `Shift` / `K` | Lướt (Dash) |
| `R` | Chơi lại màn |
| `Esc` / `Tab` | Tạm dừng / Menu |
| `F1` – `F4` | Đổi nhân vật |
| `1` – `4` | Chọn màn chơi |

---

## Yêu cầu & Cách chạy

### Yêu cầu môi trường
- **Unity Hub**
- **Unity `6000.5.7f1`** (xem tại `ProjectSettings/ProjectVersion.txt`)

### Mở dự án
1. Clone repository:
   ```powershell
   git clone https://github.com/Bob-2002/game-2d.git
   ```
2. Mở **Unity Hub** → **Add** → chọn thư mục `game-2d`.
3. Mở dự án bằng phiên bản Unity `6000.5.7f1`.
4. Mở scene `Assets/Scenes/SampleScene.unity` và nhấn **Play**.

---

## Cấu trúc thư mục

```text
game-2d/
├── Assets/
│   ├── _Project/
│   │   ├── Prefabs/        # Prefab bẫy & boss
│   │   └── Scripts/
│   │       ├── Boss/       # SpikeHeadBossAI2D
│   │       ├── Core/       # Input, Camera, Audio, Sprite Library & Animator
│   │       ├── Managers/   # Bootstrapper, GameManager, LevelBuilder, EditModePreview
│   │       ├── Mechanics/  # Box, Fruit, Checkpoint, Goal, Hazards, Trampoline, Fan
│   │       └── Player/     # CharacterProfile, PlayerController2D, PlayerHealth2D
│   ├── Resources/
│   │   └── PixelAdventure/ # Sprite, Background, Audio
│   └── Scenes/             # SampleScene.unity
├── Packages/               # Danh sách package Unity
└── ProjectSettings/        # Cấu hình dự án Unity
```
