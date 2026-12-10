# Fishing Game (Unity)

Game câu cá 2D: kéo thanh trùm lên con cá (giống mini-game câu cá kiểu farm sim),
trong lúc kéo sẽ có **sự kiện ngẫu nhiên** dạng thẻ lựa chọn (kiểu Keep Driving) cho chỉ số tạm thời.
Chỉ số vĩnh viễn đến từ **cần câu, dây câu, mồi, phao câu**.

## Cách mở / chơi thử
- **Chơi ngay:** chạy `Builds/Windows/FishingGame.exe`.
  WASD / mũi tên để đi (đi chéo được); đứng sát mép nước, quay mặt ra nước rồi nhấn **Space / chuột trái** để quăng câu;
  khi hiện "CÁ CẮN CÂU" nhấn lại; giữ Space để kéo thanh xanh trùm lên con cá.
- **Mở trong Unity:** Unity Hub → Add → chọn thư mục `FishingGame` (Unity **2022.3 LTS**), mở `Assets/_Project/Scenes/Game.unity`, bấm Play.
- **Dựng lại sau khi sửa map:** chạy `python Tools/MapBuilder/build_maps.py`, rồi trong Unity chọn menu
  **FishingGame → 2. Build Everything** (cắt tileset, tạo Tile, prefab cây/map, scene) và **3. Build Windows (.exe)**.

## Cấu trúc thư mục
```
Assets/
├── _Project/                 # Mọi thứ của game (tách khỏi asset bên thứ 3)
│   ├── Art/
│   │   ├── Sprites/          # Fish, Food, Equipment, UI, Characters, Environment
│   │   ├── Animations/
│   │   ├── Materials/
│   │   └── Fonts/
│   ├── Audio/                # Music, SFX
│   ├── Data/                 # File ScriptableObject (.asset) tạo bằng chuột phải > Create > Fishing
│   │   ├── Fish/
│   │   ├── Equipment/        # Rods, Lines, Baits, Bobbers
│   │   ├── Events/
│   │   └── Stats/
│   ├── Prefabs/              # Fishing, UI
│   ├── Scenes/
│   └── Scripts/
│       ├── Core/             # FishingController: vòng lặp quăng câu → cắn câu → kéo → kết quả
│       ├── Stats/            # StatType, StatModifier, StatSheet, PlayerStats
│       ├── Data/             # FishData, EquipmentData, FishingEventData (ScriptableObject)
│       ├── Equipment/        # EquipmentLoadout: 4 ô trang bị → chỉ số vĩnh viễn
│       ├── Fishing/          # FishingMinigame (thanh + cá + tiến trình), FishSelector
│       ├── Events/           # RandomEventSystem: tung sự kiện, áp chỉ số, tạm dừng mini-game
│       └── UI/               # FishingMinigameUI, EventPopupUI, StatsPanelUI
├── Plugins/
└── ThirdParty/               # Asset tải về (giữ nguyên, không sửa)
```

## Hệ thống chỉ số
`Giá trị cuối = (Gốc + tổng Flat) × (1 + tổng Percent)`

| Nguồn | Tồn tại | Ở đâu |
|---|---|---|
| Chỉ số gốc | Luôn có | `PlayerStats` (Inspector) |
| Trang bị: cần, dây, mồi, phao | **Vĩnh viễn**, mọi lần câu | `EquipmentData.modifiers` → `EquipmentLoadout` |
| Sự kiện ngẫu nhiên | **Hết chuyến câu thì mất** | `EventChoice.runModifiers` → `RandomEventSystem` |

| StatType | Ý nghĩa | Gợi ý trang bị |
|---|---|---|
| BarSize | Độ dài thanh (0..1) | Cần câu, Phao |
| ReelPower | Lực kéo thanh lên | Cần câu |
| BarGravity | Lực rơi của thanh | Phao (giảm để dễ điều khiển) |
| CatchRate | Tốc độ đầy tiến trình | Cần câu |
| EscapeResist | Giảm tụt tiến trình khi cá thoát (0..1) | Dây câu |
| FishSlow | Làm cá chậm lại (0..1) | Phao |
| Luck | Cá hiếm + sự kiện tốt dễ ra | Mồi |
| EventChance | Tỉ lệ ra sự kiện mỗi 3 giây | Mồi |

> Lưu ý: Percent nhân trên tổng, nên stat có gốc 0 (EscapeResist, FishSlow, Luck) hãy dùng **Flat**.

## Luồng sự kiện ngẫu nhiên
1. Đang kéo cá, mỗi `checkInterval` giây tung xúc xắc theo `EventChance` (tối đa `maxEventsPerCatch` lần/con cá).
2. Chọn sự kiện theo `weight`; `Luck` tăng trọng số sự kiện tốt (`isPositive`), giảm sự kiện xấu.
3. Mini-game **tạm dừng**, `EventPopupUI` hiện thẻ với các lựa chọn.
4. Lựa chọn có thể yêu cầu chỉ số (ví dụ cần `ReelPower ≥ 3`), nếu không đủ thì nút bị khoá.
5. Chọn xong: cộng `runModifiers` vào chỉ số chuyến câu, cộng/trừ `progressDelta`, rồi chạy tiếp.

Ví dụ sự kiện:
- **Mòng biển sà xuống**: "Đuổi nó đi" (+10% tiến trình) / "Cho nó ăn mồi" (Luck +1 cả chuyến, −15% tiến trình)
- **Dây bị rối**: "Gỡ từ từ" (FishSlow +0.1) / "Giật mạnh" (cần ReelPower ≥ 3: +20% tiến trình)

## Dựng scene nhanh
1. Tạo GameObject `Game` gắn: `PlayerStats`, `EquipmentLoadout`, `FishingMinigame`, `RandomEventSystem`, `FishingController`, rồi kéo thả các tham chiếu.
2. Canvas:
   - `MinigamePanel`: Track (khung dọc) chứa Bar và FishIcon (anchor + pivot ở **dưới-giữa**), ProgressFill (Image Filled/Vertical) → gắn `FishingMinigameUI`.
   - `EventPanel`: Title, Description, Image, ChoiceContainer (Vertical Layout Group) + prefab Button có TMP_Text → gắn `EventPopupUI`.
3. Tạo vài `FishData` (Sprite lấy từ `Art/Sprites/Fish`), `EquipmentData`, `FishingEventData` rồi kéo vào các list.
4. Play: **Space / chuột trái** để quăng câu, nhấn lại khi cá cắn, giữ để kéo thanh lên.

## Bản đồ (World)
8 map được dựng từ 4 tileset trong `Art/Tilesets` (beach, outdoors, beach2, town), dữ liệu ở `Data/Maps/*.json`,
ảnh xem trước ở `MapPreviews/`.

```
Làng Chài (lang) ──Đ──> Đường Ven Rừng (duong_noi, có hồ câu nhỏ)
                          ├─ Nam-trái ─> Lối Rừng Thông (loi_di_a) ─> Bãi Biển Chính (bai_bien_1) ─Đ─> Vịnh Dừa (bai_bien_2)
                          └─ Nam-phải ─> Lối Đồi Cát (loi_di_b)   ─> Bến Thuyền (bai_bien_3)    ─Đ─> Mỏm Đá (bai_bien_4)
```

Prefab map (`Prefabs/World/Maps/Map_<id>.prefab`) sửa tay được hoàn toàn: double-click prefab để mở, rồi
- **Ground / Ground2 / Decor / Front**: vẽ tile bằng Tile Palette. Dùng menu **FishingGame > Sửa map > (tên map)** để mở prefab và cửa sổ Tile Palette, chọn palette `Palette_outdoors`, `Palette_town`, `Palette_beach`... (trong `Art/Palettes`, đủ mọi tile của từng sheet), chọn Tilemap con (Ground/Decor/...) ở ô *Active Tilemap* rồi vẽ. Palette `Palette_Collision_Water` để vẽ ô cấm đi / ô nước.
- **Objects**: kéo thả / xoá / nhân bản prefab cây, bụi (`Prefabs/World/Objects`).
- **Collision** (đỏ): ô có tile = không đi được. **Water** (xanh): ô có tile = nước, đứng cạnh để câu. Hai lớp này tự ẩn khi chơi.
- **Portals**: mỗi con là một cổng (`MapPortalZone`: target, spawn, size); vị trí = góc dưới-trái. **Spawns**: mỗi con là một điểm xuất hiện, tên trùng `spawn` của cổng.
- **Nhà / cây / đá / bàn ghế nguyên khối:** menu **FishingGame > 6. Chỗ lấy nhà / cây / đá...** mở thư mục `Prefabs/Props/<beach|beach2|outdoors|town|trees>` (khoảng 320 prefab, tên dạng `town_0_9_15x11` = ô gốc + kích thước theo ô; tên bắt đầu `_` là các vật đã chọn tay và làm sạch). Kéo prefab vào mục **Objects** của map, gốc (pivot) ở góc dưới-trái nên bật snap lưới 1 đơn vị là khớp ô. Tạo lại bằng `python Tools/MapBuilder/slice_props.py`.
- Menu **FishingGame > 2. Build Everything** giữ nguyên map đã có; chỉ **2b** mới dựng lại map từ JSON (ghi đè chỉnh sửa tay).

Sửa map: chỉnh `Tools/MapBuilder/maps.py` rồi chạy `python build_maps.py` (cần Pillow).
- `beaches.py`: bố cục 4 bãi biển (bờ cong, mép cỏ mềm, sông, cầu tàu, đảo).
- `terrain.py`: vẽ bờ biển/mép cỏ mượt ở mức pixel, bọt sóng, 3 tầng nước, cầu tàu, vách đá.
- `walls.py`: tường bao quanh làng (vách đá phía bắc + rừng dày, cổng phía đông).
- `composites.py`: toà nhà ghép tay (phòng khám + Pierre's có thêm đỉnh mái).
- `src/trees.png`: ảnh cây nguồn (dùng hàng cây đầu tiên + cây dừa); `forest.py` xếp cây/bụi thành object (xuất ảnh ra `Art/Sprites/World`), không che đường đi.

