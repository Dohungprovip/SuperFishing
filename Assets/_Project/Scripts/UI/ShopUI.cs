using System.Collections.Generic;
using System.Text;
using FishingGame.Core;
using FishingGame.Data;
using FishingGame.Inventory;
using FishingGame.World;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FishingGame.UI
{
    /// <summary>
    /// Cửa hàng của Pierre: tab Mua (dây, phao, mồi) và tab Bán (cá trong balo).
    /// Mở bằng phím E khi đứng trước quầy, Esc hoặc E để đóng.
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        [SerializeField] private Backpack backpack;
        [SerializeField] private Transform player;
        [SerializeField] private Sprite portrait;
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Sprite darkSprite;
        [SerializeField] private Sprite buttonSprite;
        [SerializeField] private Sprite whiteSprite;

        public static bool IsOpen { get; private set; }
        public static int ClosedFrame { get; private set; } = -1;
        /// <summary>True khi người chơi đang đứng đủ gần để nói chuyện với chủ tiệm.</summary>
        public static bool CanTalk { get; private set; }

        static readonly Color Ink = new(0.24f, 0.14f, 0.06f);
        static readonly Color Cream = new(1f, 0.94f, 0.76f);
        static readonly Color Red = new(0.62f, 0.04f, 0.02f);
        static readonly Color Green = new(0.05f, 0.34f, 0.05f);

        private GameObject _root, _sellAll;
        private RectTransform _list;
        private ScrollRect _scroll;
        private TMP_Text _money, _info, _speech, _buyLabel, _sellLabel;
        private bool _selling;

        private void Start()
        {
            Build();
            backpack.OnChanged += Refresh;
            _root.SetActive(false);
        }

        private void OnDestroy()
        {
            IsOpen = false;
            CanTalk = false;
            if (backpack != null) backpack.OnChanged -= Refresh;
        }

        private void Update()
        {
            var keeper = ShopKeeper.Current;
            CanTalk = keeper != null && player != null && keeper.InRange(player.position);
            if (GameMenuUI.IsOpen || Backpack.IsOpen) return;

            if (IsOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E)) Close();
            }
            else if (CanTalk && Input.GetKeyDown(KeyCode.E)) Open();
        }

        public void Open()
        {
            IsOpen = true;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            AudioManager.Click();
            SetTab(false);
            _speech.text = "Chào cháu! Cần gì cho chuyến câu hôm nay?";
        }

        public void Close()
        {
            IsOpen = false;
            ClosedFrame = Time.frameCount;
            _root.SetActive(false);
        }

        public void ShowSellTab() => SetTab(true);

        private void SetTab(bool selling)
        {
            _selling = selling;
            _speech.text = selling ? "Cá tươi thế này bác mua hết!" : "Toàn đồ câu xịn cả đấy.";
            _info.text = selling ? "Bấm vào một loài cá để bán hết loài đó." :
                "Bấm vào một món để mua. Mồi bán theo gói " + Backpack.BaitPackSize + " lần quăng.";
            _scroll.verticalNormalizedPosition = 1f;
            Refresh();
        }

        // ------------------------------------------------------------ dựng giao diện
        private static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        private static Image Picture(RectTransform rt, Sprite s, Color c, bool sliced = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s; img.color = c; img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            return img;
        }

        private static TMP_Text Label(Transform parent, Vector2 pos, Vector2 size, string text, float fontSize, Color c,
                                      TextAlignmentOptions align = TextAlignmentOptions.Left, bool bold = false)
        {
            var t = Rect("Text", parent, pos, size).gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = fontSize; t.color = c; t.alignment = align; t.raycastTarget = false;
            if (bold) t.fontStyle = FontStyles.Bold;
            return t;
        }

        private Button MakeButton(Transform parent, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var rt = Rect("Button", parent, pos, size);
            var img = Picture(rt, buttonSprite, Color.white, true);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = new ColorBlock
            {
                normalColor = Color.white, highlightedColor = new Color(1.18f, 1.12f, 0.95f), pressedColor = new Color(0.78f, 0.72f, 0.62f),
                selectedColor = Color.white, disabledColor = Color.gray, colorMultiplier = 1f, fadeDuration = 0.05f,
            };
            btn.onClick.AddListener(() => { AudioManager.Click(); action(); });
            return btn;
        }

        private TMP_Text TextButton(Transform parent, Vector2 pos, Vector2 size, string text, UnityEngine.Events.UnityAction action)
        {
            var b = MakeButton(parent, pos, size, action);
            return Label(b.transform, new Vector2(6, -3), size - new Vector2(12, 6), text, 20, Ink, TextAlignmentOptions.Center, true);
        }

        private void Build()
        {
            var canvas = GetComponentInParent<Canvas>().transform;
            var rt = Rect("Shop", canvas, Vector2.zero, new Vector2(1040, 620));
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            Picture(rt, panelSprite, Color.white, true);
            _root = rt.gameObject;

            Label(rt, new Vector2(40, -26), new Vector2(500, 40), "Tiệm Pierre's", 32, Ink, TextAlignmentOptions.Left, true);
            _money = Label(rt, new Vector2(600, -30), new Vector2(330, 32), "", 24, Ink, TextAlignmentOptions.Right, true);
            TextButton(rt, new Vector2(950, -24), new Vector2(54, 44), "X", Close);

            // cột trái: chân dung + lời nói
            var frame = Rect("Frame", rt, new Vector2(40, -84), new Vector2(232, 240));
            Picture(frame, darkSprite, Color.white, true);
            Picture(Rect("Portrait", frame, new Vector2(12, -12), new Vector2(208, 214)), portrait, Color.white).preserveAspect = true;
            Label(rt, new Vector2(40, -332), new Vector2(232, 28), "Pierre", 22, Ink, TextAlignmentOptions.Center, true);
            var bubble = Rect("Speech", rt, new Vector2(40, -366), new Vector2(232, 100));
            Picture(bubble, darkSprite, new Color(1, 1, 1, 0.94f), true);
            _speech = Label(bubble, new Vector2(14, -10), new Vector2(204, 80), "", 18, Cream);

            // cột phải: tab + danh sách
            _buyLabel = TextButton(rt, new Vector2(296, -82), new Vector2(170, 46), "Mua", () => SetTab(false));
            _sellLabel = TextButton(rt, new Vector2(474, -82), new Vector2(170, 46), "Bán cá", () => SetTab(true));
            _sellAll = TextButton(rt, new Vector2(744, -82), new Vector2(256, 46), "Bán hết", SellAll).transform.parent.gameObject;

            var view = Rect("Scroll", rt, new Vector2(296, -138), new Vector2(704, 328));
            Picture(view, whiteSprite, new Color(0.36f, 0.22f, 0.1f, 0.18f));
            view.gameObject.AddComponent<RectMask2D>();
            _scroll = view.gameObject.AddComponent<ScrollRect>();
            _list = Rect("Content", view, Vector2.zero, new Vector2(704, 0));
            var grid = _list.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(340, 70); grid.spacing = new Vector2(8, 8);
            grid.padding = new RectOffset(8, 8, 8, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2;
            _list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _scroll.content = _list; _scroll.viewport = view; _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped; _scroll.scrollSensitivity = 30;

            var box = Rect("InfoBox", rt, new Vector2(40, -472), new Vector2(960, 96));
            Picture(box, darkSprite, new Color(1, 1, 1, 0.94f), true);
            _info = Label(box, new Vector2(18, -10), new Vector2(924, 80), "", 19, Cream);
            Label(rt, new Vector2(40, -574), new Vector2(960, 22), "E / Esc: rời quầy", 15, new Color(Ink.r, Ink.g, Ink.b, 0.6f),
                  TextAlignmentOptions.Center);
        }

        // ------------------------------------------------------------ nội dung
        private void Row(Sprite icon, string title, string right, Color rightColor, UnityEngine.Events.UnityAction click, System.Action hover)
        {
            var b = MakeButton(_list, Vector2.zero, new Vector2(340, 70), click);
            var ic = Picture(Rect("Icon", b.transform, new Vector2(12, -11), new Vector2(48, 48)), icon, Color.white);
            ic.preserveAspect = true; ic.raycastTarget = false;
            Label(b.transform, new Vector2(70, -6), new Vector2(172, 58), title, 18, Ink, TextAlignmentOptions.Left, true);
            Label(b.transform, new Vector2(240, -6), new Vector2(88, 58), right, 19, rightColor, TextAlignmentOptions.Right, true);
            b.gameObject.AddComponent<Hover>().onEnter = hover;
        }

        private void Refresh()
        {
            if (!IsOpen || _root == null) return;
            for (int i = _list.childCount - 1; i >= 0; i--) Destroy(_list.GetChild(i).gameObject);

            _money.text = $"Tiền: {backpack.Money}g";
            _buyLabel.color = _selling ? new Color(Ink.r, Ink.g, Ink.b, 0.55f) : Ink;
            _sellLabel.color = _selling ? Ink : new Color(Ink.r, Ink.g, Ink.b, 0.55f);
            _sellAll.SetActive(_selling && backpack.TotalFish > 0);

            if (_selling)
            {
                _sellAll.GetComponentInChildren<TMP_Text>().text = $"Bán hết (+{backpack.TotalValue}g)";
                foreach (var fish in new List<FishData>(backpack.Species))
                {
                    var f = fish;
                    Row(f.icon, $"{f.displayName}  <size=15>x{backpack.CountOf(f)}</size>", $"+{backpack.ValueOf(f)}g", Ink,
                        () => { int gain = backpack.SellSpecies(f); _speech.text = $"Của cháu đây, {gain}g."; },
                        () => _info.text = $"<b>{f.displayName}</b>\n{f.description}\nBạn có {backpack.CountOf(f)} con, tổng {backpack.ValueOf(f)}g.");
                }
                if (backpack.TotalFish == 0) _info.text = "Balo chưa có cá để bán. Ra mép nước quăng câu đã nhé.";
                return;
            }

            foreach (var item in backpack.ShopCatalog)
            {
                var it = item;
                bool bait = it.slot == EquipmentSlot.Bait;
                bool owned = !bait && backpack.Owns(it);
                string sub = bait ? $"Gói {Backpack.BaitPackSize} · đang có {backpack.BaitCount(it)}" : BackpackUI.SlotName(it.slot);
                Row(it.icon, $"{it.displayName}\n<size=14><color=#3a220f>{sub}</color></size>", owned ? "đã có" : it.price + "g",
                    owned ? Green : backpack.Money < it.price ? Red : Ink, () => Buy(it), () => Describe(it, null));
            }
        }

        private void Describe(EquipmentData e, string note)
        {
            var sb = new StringBuilder($"<b>{e.displayName}</b>  <size=16><color=#d9c48a>({BackpackUI.SlotName(e.slot)})</color></size>\n");
            if (!string.IsNullOrEmpty(e.description)) sb.Append(e.description + "\n");
            var mods = new List<string>();
            foreach (var m in e.modifiers) mods.Add(BackpackUI.ModText(m));
            sb.Append(string.Join("   ·   ", mods));
            if (note != null) sb.Append($"   <color=#ffd84a>{note}</color>");
            _info.text = sb.ToString();
        }

        private void Buy(EquipmentData it)
        {
            bool owned = it.slot != EquipmentSlot.Bait && backpack.Owns(it);
            if (backpack.Buy(it))
            {
                _speech.text = it.slot == EquipmentSlot.Bait ? "Mồi mới nguyên, câu vui nhé!" : "Lựa chọn tốt đấy!";
                Describe(it, "Đã mua! Mở balo [B] để trang bị.");
            }
            else
            {
                _speech.text = owned ? "Cháu có món này rồi mà." : "Chưa đủ tiền đâu cháu.";
                Describe(it, owned ? "Đã có." : "Không đủ tiền.");
            }
        }

        private void SellAll()
        {
            int gain = backpack.SellAllFish();
            if (gain > 0) _speech.text = $"Cả mẻ được {gain}g. Cháu giỏi lắm!";
        }

        private class Hover : MonoBehaviour, IPointerEnterHandler
        {
            public System.Action onEnter;
            public void OnPointerEnter(PointerEventData e) => onEnter?.Invoke();
        }
    }
}
