using System;
using System.Text;
using FishingGame.Stats;
using TMPro;
using UnityEngine;

namespace FishingGame.UI
{
    /// <summary>Hiện toàn bộ chỉ số hiện tại (gốc + trang bị + sự kiện).</summary>
    public class StatsPanelUI : MonoBehaviour
    {
        [SerializeField] private PlayerStats playerStats;
        [SerializeField] private TMP_Text text;

        [SerializeField] private Sprite buttonSprite;
        private const string HiddenKey = "stats_hidden";
        private CanvasGroup _group;
        private RectTransform _toggle;
        private TMP_Text _toggleLabel;

        private void BuildToggle()
        {
            _group = gameObject.GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();

            var go = new GameObject("StatsToggle", typeof(RectTransform));
            _toggle = (RectTransform)go.transform;
            _toggle.SetParent(transform.parent, false);
            _toggle.anchorMin = _toggle.anchorMax = _toggle.pivot = Vector2.zero;
            _toggle.sizeDelta = new Vector2(190, 40);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = buttonSprite; img.type = UnityEngine.UI.Image.Type.Sliced;
            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => { FishingGame.Core.AudioManager.Click(); Toggle(); });

            var label = new GameObject("Text", typeof(RectTransform));
            var lrt = (RectTransform)label.transform;
            lrt.SetParent(_toggle, false);
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            _toggleLabel = label.AddComponent<TextMeshProUGUI>();
            _toggleLabel.fontSize = 18; _toggleLabel.alignment = TextAlignmentOptions.Center;
            _toggleLabel.color = new Color(0.24f, 0.14f, 0.06f); _toggleLabel.fontStyle = FontStyles.Bold;
            _toggleLabel.raycastTarget = false;
            // nằm ngay sau bảng để balo / cửa hàng / menu vẫn đè lên được
            _toggle.SetSiblingIndex(transform.GetSiblingIndex() + 1);
            Apply(PlayerPrefs.GetInt(HiddenKey, 0) == 1);
        }

        public void Toggle() => Apply(_group.alpha > 0.5f);

        private void Apply(bool hidden)
        {
            PlayerPrefs.SetInt(HiddenKey, hidden ? 1 : 0);
            _group.alpha = hidden ? 0f : 1f;
            _group.blocksRaycasts = !hidden;
            var panel = (RectTransform)transform;
            _toggle.anchoredPosition = hidden ? panel.anchoredPosition
                : panel.anchoredPosition + new Vector2(0, panel.sizeDelta.y + 4);
            _toggleLabel.text = hidden ? "Hiện chỉ số [H]" : "Ẩn chỉ số [H]";
        }

        private void Update()
        {
            if (!GameMenuUI.IsOpen && !ShopUI.IsOpen && Input.GetKeyDown(KeyCode.H)) Toggle();
        }

        private void Start()
        {
            BuildToggle();
            playerStats.Sheet.OnChanged += Refresh;
            Refresh();
        }

        private void OnDestroy() => playerStats.Sheet.OnChanged -= Refresh;

        public static string Label(StatType t) => t switch
        {
            StatType.BarSize => "Độ dài thanh",
            StatType.ReelPower => "Lực kéo",
            StatType.BarGravity => "Trọng lực thanh",
            StatType.CatchRate => "Tốc độ bắt",
            StatType.EscapeResist => "Chống tuột",
            StatType.FishSlow => "Làm chậm cá",
            StatType.Luck => "May mắn",
            StatType.EventChance => "Tỉ lệ sự kiện",
            StatType.MaxEnergy => "Năng lượng tối đa",
            StatType.EnergyDrain => "Tốn sức khi kéo",
            StatType.EnergyRegen => "Hồi sức / giây",
            StatType.LineStrength => "Độ bền dây",
            StatType.BiteSpeed => "Cá cắn nhanh",
            _ => t.ToString(),
        };

        private void Refresh()
        {
            var sb = new StringBuilder();
            foreach (StatType t in Enum.GetValues(typeof(StatType)))
                sb.AppendLine($"{Label(t)}<pos=72%><b>{playerStats.Get(t):0.##}</b>");
            text.text = sb.ToString();
        }
    }
}
