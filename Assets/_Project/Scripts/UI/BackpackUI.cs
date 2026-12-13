using System.Collections.Generic;
using System.Text;
using FishingGame.Data;
using FishingGame.Equipment;
using FishingGame.Inventory;
using FishingGame.Stats;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FishingGame.UI
{
    /// <summary>
    /// Giao diện balo (phím B hoặc I, Esc để đóng). Tự dựng bằng code lúc chạy:
    /// trái = trang bị đang dùng + đổi món, phải = cá trong balo, dưới = thông tin món đang chọn.
    /// </summary>
    public class BackpackUI : MonoBehaviour
    {
        [SerializeField] private Backpack backpack;
        [SerializeField] private EquipmentLoadout loadout;
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Sprite darkSprite;
        [SerializeField] private Sprite buttonSprite;
        [SerializeField] private Sprite dividerSprite;
        [SerializeField] private Sprite whiteSprite;

        static readonly Color Ink = new(0.24f, 0.14f, 0.06f);
        static readonly Color Cream = new(1f, 0.94f, 0.76f);
        static readonly EquipmentSlot[] Slots =
            { EquipmentSlot.Rod, EquipmentSlot.Line, EquipmentSlot.Hook, EquipmentSlot.Bait, EquipmentSlot.Bobber };

        private GameObject _root;
        private RectTransform _slotList, _choiceList, _fishGrid;
        private TMP_Text _fishHeader, _info;
        private EquipmentSlot _selSlot = EquipmentSlot.Hook;
        private FishData _selFish;
        private bool _built;
        private bool _shopMode;
        private TMP_Text _sellLabel, _shopLabel;

        public static string SlotName(EquipmentSlot s) => s switch
        {
            EquipmentSlot.Rod => "Cần câu",
            EquipmentSlot.Line => "Dây câu",
            EquipmentSlot.Hook => "Lưỡi câu",
            EquipmentSlot.Bait => "Mồi",
            EquipmentSlot.Bobber => "Phao",
            _ => s.ToString(),
        };

        static string RarityName(Rarity r) => r switch
        {
            Rarity.Common => "Thường", Rarity.Uncommon => "Khá hiếm", Rarity.Rare => "Hiếm", _ => "Huyền thoại",
        };

        public static string MoveName(FishMovement m) => m switch
        {
            FishMovement.Smooth => "bơi đều", FishMovement.Dart => "lao vọt", FishMovement.Sinker => "hay lặn",
            FishMovement.Floater => "hay nổi", _ => "thất thường",
        };

        public static string ModText(StatModifier m)
        {
            string sign = m.value >= 0 ? "+" : "";
            string v = m.type == ModifierType.Percent ? $"{sign}{m.value * 100f:0.#}%" : $"{sign}{m.value:0.##}";
            return $"{StatsPanelUI.Label(m.stat)} {v}";
        }

        private void Start()
        {
            Build();
            backpack.OnChanged += Refresh;
            loadout.OnLoadoutChanged += Refresh;
            SetOpen(false);
        }

        private void OnDestroy()
        {
            if (backpack != null) backpack.OnChanged -= Refresh;
            if (loadout != null) loadout.OnLoadoutChanged -= Refresh;
        }

        /// <summary>Khung hình balo vừa đóng bằng Esc: menu tạm dừng bỏ qua phím Esc đó.</summary>
        public static int ClosedFrame { get; private set; } = -1;

        private void Update()
        {
            if (GameMenuUI.IsOpen) return;
            if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.I)) SetOpen(!Backpack.IsOpen);
            else if (Backpack.IsOpen && Input.GetKeyDown(KeyCode.Escape)) SetOpen(false);
        }

        /// <summary>Chọn sẵn một loài cá để xem thông tin (dùng cho test).</summary>
        public void SelectFish(FishData f) { _selFish = f; Refresh(); }

        /// <summary>Mở balo ở chế độ cửa hàng (dùng cho test).</summary>
        public void OpenShop() { _shopMode = true; _selFish = null; if (!Backpack.IsOpen) SetOpen(true); else Refresh(); }

        public void Toggle() => SetOpen(!Backpack.IsOpen);

        private void SetOpen(bool open)
        {
            if (!open && Backpack.IsOpen) ClosedFrame = Time.frameCount;
            Backpack.IsOpen = open;
            _root.SetActive(open);
            if (open) { _root.transform.SetAsLastSibling(); Refresh(); }
        }

        // ------------------------------------------------------------ dựng giao diện
        private RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        private RectTransform TopLeft(string name, Transform parent, Vector2 pos, Vector2 size) =>
            Rect(name, parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), pos, size);

        private Image Sliced(RectTransform rt, Sprite s, Color c)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s; img.type = s != null ? Image.Type.Sliced : Image.Type.Simple; img.color = c;
            return img;
        }

        private TMP_Text Label(RectTransform rt, string text, float size, TextAlignmentOptions align, Color c, bool bold = false)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.alignment = align; t.color = c;
            t.enableWordWrapping = true; t.raycastTarget = false;
            if (bold) t.fontStyle = FontStyles.Bold;
            return t;
        }

        private void Build()
        {
            if (_built) return;
            _built = true;

            var canvas = GetComponentInParent<Canvas>().transform;

            // nút nhỏ ở góc dưới phải để bấm bằng chuột
            var open = Rect("BackpackButton", canvas, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16, 16), new Vector2(150, 50));
            Sliced(open, darkSprite, Color.white);
            var openBtn = open.gameObject.AddComponent<Button>();
            openBtn.onClick.AddListener(Toggle);
            Label(Rect("L", open, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-12, -6)),
                "Balo  [B]", 21, TextAlignmentOptions.Center, Cream, true);

            _root = Rect("Backpack", canvas, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 640)).gameObject;
            var rt = (RectTransform)_root.transform;
            Sliced(rt, panelSprite, Color.white);

            Label(Rect("Title", rt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(-80, 44)),
                "BALO", 34, TextAlignmentOptions.Center, Ink, true);
            var div = Rect("Divider", rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(240, 25));
            var dimg = div.gameObject.AddComponent<Image>(); dimg.sprite = dividerSprite; dimg.raycastTarget = false;
            Label(Rect("Close", rt, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(-60, 24)),
                "B / I / Esc: đóng balo", 16, TextAlignmentOptions.Center, new Color(Ink.r, Ink.g, Ink.b, 0.6f));

            // ---- cột trái
            Label(TopLeft("EquipHeader", rt, new Vector2(48, -92), new Vector2(420, 30)), "Trang bị đang dùng", 23, TextAlignmentOptions.Left, Ink, true);
            _slotList = TopLeft("Slots", rt, new Vector2(48, -126), new Vector2(430, 5 * 54));
            Label(TopLeft("ChoiceHeader", rt, new Vector2(48, -400), new Vector2(420, 26)), "Đổi sang:", 19, TextAlignmentOptions.Left, Ink, true);
            _choiceList = TopLeft("Choices", rt, new Vector2(48, -428), new Vector2(430, 58));
            var hl = _choiceList.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 8; hl.childControlWidth = false; hl.childControlHeight = false; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;

            // ---- cột phải: cá
            _fishHeader = Label(TopLeft("FishHeader", rt, new Vector2(520, -92), new Vector2(440, 30)), "Cá trong balo", 23, TextAlignmentOptions.Left, Ink, true);
            // hàng nút: Bán hết cá / Cửa hàng
            var sell = TopLeft("SellAll", rt, new Vector2(520, -124), new Vector2(214, 34));
            var sellImg = Sliced(sell, buttonSprite, Color.white);
            var sellBtn = sell.gameObject.AddComponent<Button>();
            sellBtn.targetGraphic = sellImg;
            sellBtn.onClick.AddListener(() => { backpack.SellAllFish(); _selFish = null; });
            _sellLabel = Label(Rect("L", sell, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8, -4)),
                "Bán hết cá", 18, TextAlignmentOptions.Center, Ink, true);
            var shop = TopLeft("Shop", rt, new Vector2(738, -124), new Vector2(214, 34));
            var shopImg = Sliced(shop, buttonSprite, Color.white);
            var shopBtn = shop.gameObject.AddComponent<Button>();
            shopBtn.targetGraphic = shopImg;
            shopBtn.onClick.AddListener(() => { _shopMode = !_shopMode; _selFish = null; Refresh(); });
            _shopLabel = Label(Rect("L", shop, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8, -4)),
                "Cửa hàng", 18, TextAlignmentOptions.Center, Ink, true);

            var scrollRt = TopLeft("FishScroll", rt, new Vector2(520, -164), new Vector2(432, 346));
            var bg = scrollRt.gameObject.AddComponent<Image>();
            bg.sprite = whiteSprite; bg.color = new Color(0.36f, 0.22f, 0.1f, 0.18f);
            scrollRt.gameObject.AddComponent<RectMask2D>();
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            _fishGrid = Rect("Content", scrollRt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 0));
            var grid = _fishGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(64, 64); grid.spacing = new Vector2(6, 6);
            grid.padding = new RectOffset(8, 8, 8, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 6;
            var fit = _fishGrid.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = _fishGrid; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30; scroll.viewport = scrollRt;

            // ---- thông tin món đang chọn
            var infoBg = Rect("InfoBox", rt, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 44), new Vector2(-90, 96));
            Sliced(infoBg, darkSprite, new Color(1, 1, 1, 0.92f));
            _info = Label(Rect("Text", infoBg, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-34, -16)),
                "", 19, TextAlignmentOptions.Left, Cream);
        }

        // ------------------------------------------------------------ làm mới nội dung
        private static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }

        private Button MakeButton(RectTransform parent, Vector2 size, Sprite icon, string text, bool highlight, UnityEngine.Events.UnityAction onClick)
        {
            var rt = Rect("Btn", parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, size);
            var img = Sliced(rt, buttonSprite, highlight ? new Color(1.1f, 1.05f, 0.8f) : Color.white);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = new ColorBlock
            {
                normalColor = Color.white, highlightedColor = new Color(1.18f, 1.12f, 0.95f), pressedColor = new Color(0.78f, 0.72f, 0.62f),
                selectedColor = Color.white, disabledColor = Color.gray, colorMultiplier = 1f, fadeDuration = 0.05f,
            };
            btn.onClick.AddListener(() => { FishingGame.Core.AudioManager.Click(); onClick(); });
            float textLeft = 10;
            if (icon != null)
            {
                float s = Mathf.Min(size.y - 12, 44);
                var ic = Rect("Icon", rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(s, s));
                var ii = ic.gameObject.AddComponent<Image>(); ii.sprite = icon; ii.preserveAspect = true; ii.raycastTarget = false;
                textLeft = s + 16;
            }
            if (!string.IsNullOrEmpty(text))
            {
                var tr = Rect("Text", rt, Vector2.zero, Vector2.one, new Vector2(0, 0.5f), new Vector2(textLeft, 0), new Vector2(-textLeft - 8, -6));
                tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(textLeft, 3); tr.offsetMax = new Vector2(-8, -3);
                Label(tr, text, 19, TextAlignmentOptions.Left, Ink);
            }
            return btn;
        }

        private void Refresh()
        {
            if (!Backpack.IsOpen || _root == null) return;

            // slot đang dùng
            Clear(_slotList);
            for (int i = 0; i < Slots.Length; i++)
            {
                var slot = Slots[i];
                var cur = loadout.Get(slot);
                string extra = slot == EquipmentSlot.Bait && cur != null ? $"  <size=17>x{backpack.BaitCount(cur)}</size>" : "";
                string text = $"<size=15><color=#6b4a2a>{SlotName(slot)}</color></size>\n<b>{(cur != null ? cur.displayName : "(trống)")}</b>{extra}";
                var b = MakeButton(_slotList, new Vector2(430, 50), cur != null ? cur.icon : null, text, slot == _selSlot, () =>
                {
                    _selSlot = slot; _selFish = null; Refresh();
                });
                ((RectTransform)b.transform).anchoredPosition = new Vector2(0, -i * 54);
            }

            // các món có thể đổi cho slot đang chọn
            Clear(_choiceList);
            foreach (var item in backpack.OwnedOf(_selSlot))
            {
                var it = item;
                bool equipped = loadout.Get(_selSlot) == it;
                var b = MakeButton(_choiceList, new Vector2(58, 58), it.icon, null, equipped, () => { loadout.Equip(it); });
                // hover/chọn = xem thông tin
                var trig = b.gameObject.AddComponent<HoverTip>();
                trig.onEnter = () => ShowEquip(it);
            }

            _sellLabel.text = backpack.TotalFish > 0 ? $"Bán hết cá (+{backpack.TotalValue}g)" : "Bán hết cá";
            _shopLabel.text = _shopMode ? "Về balo" : "Cửa hàng";

            if (_shopMode) { RefreshShop(); return; }

            // cá
            Clear(_fishGrid);
            _fishHeader.text = backpack.TotalFish == 0
                ? "Cá trong balo"
                : $"Cá trong balo  <size=17>({backpack.TotalFish} con · {backpack.SpeciesCount} loài · {backpack.TotalValue}g)</size>";
            _fishHeader.text += $"  <size=15>Tiền {backpack.Money}g</size>";
            foreach (var fish in backpack.Species)
            {
                var f = fish;
                var cell = Rect("Fish", _fishGrid, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(64, 64));
                var img = Sliced(cell, buttonSprite, f == _selFish ? new Color(1.12f, 1.05f, 0.8f) : Color.white);
                var btn = cell.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
                btn.onClick.AddListener(() => { _selFish = f; Refresh(); });
                var ic = Rect("Icon", cell, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-14, -14));
                var ii = ic.gameObject.AddComponent<Image>(); ii.sprite = f.icon; ii.preserveAspect = true; ii.raycastTarget = false;
                int n = backpack.CountOf(f);
                if (n > 1)
                    Label(Rect("Count", cell, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-4, 1), new Vector2(40, 22)),
                        "x" + n, 17, TextAlignmentOptions.BottomRight, Ink, true);
            }
            if (backpack.Species.Count == 0)
            {
                var empty = Rect("Empty", _fishGrid, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(400, 80));
                empty.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var et = Label(empty, "Chưa câu được con cá nào.\nĐứng sát mép nước và nhấn Space để quăng câu.", 19, TextAlignmentOptions.TopLeft, Ink);
                et.rectTransform.anchoredPosition = new Vector2(12, -14);
            }

            if (_selFish != null) ShowFish(_selFish);
            else ShowEquip(loadout.Get(_selSlot));
        }

        // ------------------------------------------------------------ cửa hàng
        private void RefreshShop()
        {
            Clear(_fishGrid);
            _fishHeader.text = $"Cửa hàng  <size=17>(tiền: {backpack.Money}g)</size>";
            foreach (var item in backpack.ShopCatalog)
            {
                var it = item;
                bool bait = it.slot == EquipmentSlot.Bait;
                bool owned = !bait && backpack.Owns(it);
                var cell = Rect("Item", _fishGrid, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(64, 64));
                var img = Sliced(cell, buttonSprite, owned ? new Color(0.7f, 0.7f, 0.7f) : backpack.Money >= it.price ? Color.white : new Color(1f, 0.8f, 0.75f));
                var btn = cell.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
                btn.onClick.AddListener(() =>
                {
                    if (backpack.Buy(it)) ShowShopInfo(it, "Đã mua!");
                    else ShowShopInfo(it, owned ? "Bạn đã có món này." : "Không đủ tiền.");
                });
                var tip = cell.gameObject.AddComponent<HoverTip>();
                tip.onEnter = () => ShowShopInfo(it, null);
                var ic = Rect("Icon", cell, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(-18, -22));
                var ii = ic.gameObject.AddComponent<Image>(); ii.sprite = it.icon; ii.preserveAspect = true; ii.raycastTarget = false;
                Label(Rect("Price", cell, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 1), new Vector2(0, 20)),
                    owned ? "đã có" : it.price + "g", 15, TextAlignmentOptions.Center, Ink, true);
            }
            _info.text = "Chọn một món để xem. Bấm để mua. Mồi bán theo gói " + Backpack.BaitPackSize + " lần quăng.\nBán cá ở nút bên cạnh để có tiền.";
        }

        private void ShowShopInfo(EquipmentData e, string note)
        {
            var sb = new StringBuilder();
            string unit = e.slot == EquipmentSlot.Bait ? $"gói {Backpack.BaitPackSize} lần: {e.price}g" : $"{e.price}g";
            sb.Append($"<b>{e.displayName}</b>  <size=16><color=#d9c48a>({SlotName(e.slot)} · {unit})</color></size>\n");
            if (!string.IsNullOrEmpty(e.description)) sb.Append(e.description + "\n");
            var mods = new List<string>();
            foreach (var m in e.modifiers) mods.Add(ModText(m));
            sb.Append(mods.Count > 0 ? string.Join("   ·   ", mods) : "Không có chỉ số.");
            if (note != null) { sb.Append("\n<color=#ffd84a>" + note + "</color>"); }
            _info.text = sb.ToString();
            if (note != null) _fishHeader.text = $"Cửa hàng  <size=17>(tiền: {backpack.Money}g)</size>";
        }

        private void ShowEquip(EquipmentData e)
        {
            if (e == null) { _info.text = $"<b>{SlotName(_selSlot)}</b>: chưa trang bị gì."; return; }
            var sb = new StringBuilder();
            sb.Append($"<b>{e.displayName}</b>  <size=16><color=#d9c48a>({SlotName(e.slot)}{(loadout.Get(e.slot) == e ? ", đang dùng" : "")})</color></size>\n");
            if (!string.IsNullOrEmpty(e.description)) sb.Append(e.description + "\n");
            var mods = new List<string>();
            foreach (var m in e.modifiers) mods.Add(ModText(m));
            sb.Append(mods.Count > 0 ? string.Join("   ·   ", mods) : "Không có chỉ số.");
            if (e.slot == EquipmentSlot.Bait)
            {
                int n = backpack.BaitCount(e);
                sb.Append(n > 0 ? $"\nCòn {n} lần quăng (mỗi lần quăng tốn 1)." : "\n<color=#ff9a8a>Hết mồi: không còn tác dụng.</color>");
            }
            _info.text = sb.ToString();
        }

        private void ShowFish(FishData f)
        {
            int best = backpack.BestLength(f);
            string bestTxt = best > 0 ? $"   ·   To nhất {best} cm ({Backpack.QualityName(backpack.BestQuality(f))})" : "";
            _info.text = $"<b>{f.displayName}</b>  <size=16><color=#d9c48a>({RarityName(f.rarity)} · {MoveName(f.movement)})</color></size>   x{backpack.CountOf(f)}\n" +
                         (string.IsNullOrEmpty(f.description) ? "" : f.description + "\n") +
                         $"Độ khó {f.difficulty}   ·   Giá bán {f.sellPrice}g{bestTxt}";
        }

        /// <summary>Gọi một hành động khi trỏ chuột vào nút.</summary>
        private class HoverTip : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler
        {
            public System.Action onEnter;
            public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => onEnter?.Invoke();
        }
    }
}
