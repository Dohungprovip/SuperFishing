using FishingGame.Core;
using FishingGame.Data;
using FishingGame.Equipment;
using FishingGame.Fishing;
using FishingGame.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FishingGame.UI
{
    /// <summary>
    /// Các thanh tài nguyên kiểu Keep Driving, tự dựng dưới Canvas (góc trên trái, dưới tên map):
    /// Năng lượng (tụt khi giữ nút kéo cá, hồi khi nghỉ), Độ căng dây (chỉ hiện khi đang kéo),
    /// cùng số mồi còn lại và tiền.
    /// </summary>
    public class ResourceBarsUI : MonoBehaviour
    {
        [SerializeField] private FishingEnergy energy;
        [SerializeField] private FishingMinigame minigame;
        [SerializeField] private Backpack backpack;
        [SerializeField] private EquipmentLoadout loadout;
        [SerializeField] private Sprite darkSprite;
        [SerializeField] private Sprite whiteSprite;

        static readonly Color Cream = new(1f, 0.94f, 0.76f);

        private Image _energyFill, _tensionFill;
        private GameObject _tensionRow;
        private TMP_Text _energyLabel, _info;

        private RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        private Image Bar(RectTransform row, string label, out TMP_Text labelText)
        {
            var bg = row.gameObject.AddComponent<Image>();
            bg.sprite = darkSprite; bg.type = Image.Type.Sliced; bg.color = new Color(1, 1, 1, 0.94f);
            var fillRt = Rect("Fill", row, new Vector2(6, -6), new Vector2(row.sizeDelta.x - 12, row.sizeDelta.y - 12));
            var fill = fillRt.gameObject.AddComponent<Image>();
            fill.sprite = whiteSprite; fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
            var tr = Rect("Label", row, new Vector2(10, 0), new Vector2(row.sizeDelta.x - 20, row.sizeDelta.y));
            labelText = tr.gameObject.AddComponent<TextMeshProUGUI>();
            labelText.text = label; labelText.fontSize = 16; labelText.color = Color.white; labelText.fontStyle = FontStyles.Bold;
            labelText.alignment = TextAlignmentOptions.Left; labelText.raycastTarget = false;
            tr.pivot = new Vector2(0, 0.5f); tr.anchorMin = tr.anchorMax = new Vector2(0, 0.5f);
            tr.anchoredPosition = new Vector2(10, 0);
            return fill;
        }

        private void Start()
        {
            var canvas = GetComponentInParent<Canvas>().transform;
            var root = Rect("ResourceBars", canvas, new Vector2(18, -78), new Vector2(330, 120));

            _energyFill = Bar(Rect("Energy", root, Vector2.zero, new Vector2(330, 30)), "Năng lượng", out _energyLabel);
            var tRow = Rect("Tension", root, new Vector2(0, -34), new Vector2(330, 30));
            _tensionFill = Bar(tRow, "Độ căng dây", out _);
            _tensionRow = tRow.gameObject;

            var plaque = Rect("InfoPlaque", root, new Vector2(0, -68), new Vector2(330, 56));
            var pimg = plaque.gameObject.AddComponent<Image>();
            pimg.sprite = darkSprite; pimg.type = Image.Type.Sliced; pimg.color = new Color(1, 1, 1, 0.94f); pimg.raycastTarget = false;
            var ir = Rect("Info", plaque, new Vector2(12, -5), new Vector2(306, 46));
            _info = ir.gameObject.AddComponent<TextMeshProUGUI>();
            _info.fontSize = 18; _info.color = Cream; _info.enableWordWrapping = false; _info.raycastTarget = false;
            _info.fontStyle = FontStyles.Bold;
        }

        private void Update()
        {
            if (_energyFill == null) return;
            float e = energy.Fraction;
            _energyFill.fillAmount = e;
            _energyFill.color = energy.Exhausted ? new Color(0.9f, 0.3f, 0.25f)
                : Color.Lerp(new Color(0.9f, 0.55f, 0.2f), new Color(0.4f, 0.85f, 0.35f), Mathf.Clamp01((e - 0.2f) / 0.6f));
            _energyLabel.text = energy.Exhausted ? "Kiệt sức!" : $"Năng lượng  {Mathf.CeilToInt(energy.Current)}/{Mathf.RoundToInt(energy.Max)}";

            bool reeling = minigame.IsRunning;
            _tensionRow.SetActive(reeling);
            if (reeling)
            {
                float t = minigame.Tension;
                _tensionFill.fillAmount = t;
                _tensionFill.color = Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.45f, 0.75f, 0.95f), Mathf.Clamp01(t * 1.6f));
            }

            var bait = loadout.Get(EquipmentSlot.Bait);
            string baitTxt = bait == null ? "không mồi" : $"{bait.displayName} x{backpack.BaitCount(bait)}";
            _info.text = $"Mồi: {baitTxt}\nTiền: {backpack.Money}g";
        }
    }
}
