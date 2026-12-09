using FishingGame.Fishing;
using UnityEngine;
using UnityEngine.UI;

namespace FishingGame.UI
{
    /// <summary>
    /// Vẽ mini-game: track là khung dọc, bar và fishIcon là con của track (anchor dưới-giữa).
    /// progressFill là Image kiểu Filled / Vertical.
    /// </summary>
    public class FishingMinigameUI : MonoBehaviour
    {
        [SerializeField] private FishingMinigame minigame;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform track;
        [SerializeField] private RectTransform bar;
        [SerializeField] private RectTransform fishIcon;
        [SerializeField] private Image fishImage;
        [SerializeField] private Image barImage;
        [SerializeField] private Image progressFill;
        [SerializeField] private TMPro.TMP_Text nameText;
        [SerializeField] private Color barInColor = new(1f, 1f, 1f, 1f);
        [SerializeField] private Color barOutColor = new(1f, 0.8f, 0.5f, 0.85f);

        private void OnEnable()
        {
            minigame.OnStarted += Show;
            minigame.OnFinished += Hide;
        }

        private void OnDisable()
        {
            minigame.OnStarted -= Show;
            minigame.OnFinished -= Hide;
        }

        private void Start() => root.SetActive(false);

        private void Show()
        {
            root.SetActive(true);
            if (progressFill != null) progressFill.fillAmount = minigame.Progress;
            if (fishImage != null && minigame.CurrentFish != null) fishImage.sprite = minigame.CurrentFish.icon;
            if (nameText != null && minigame.CurrentFish != null) nameText.text = minigame.CurrentFish.displayName;
        }

        private void Hide(bool _) => root.SetActive(false);

        private void Update()
        {
            if (!minigame.IsRunning) return;
            float h = track.rect.height;

            bar.sizeDelta = new Vector2(bar.sizeDelta.x, minigame.BarSize * h);
            bar.anchoredPosition = new Vector2(bar.anchoredPosition.x, (minigame.BarPosition - minigame.BarSize * 0.5f) * h);
            fishIcon.anchoredPosition = new Vector2(fishIcon.anchoredPosition.x, minigame.FishPosition * h);

            if (barImage != null) barImage.color = minigame.FishInBar ? barInColor : barOutColor;
            if (progressFill != null)
            {
                progressFill.fillAmount = minigame.Progress;
                float p = minigame.Progress;   // đỏ -> vàng -> xanh
                progressFill.color = p < 0.5f
                    ? Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.98f, 0.8f, 0.2f), p * 2f)
                    : Color.Lerp(new Color(0.98f, 0.8f, 0.2f), new Color(0.35f, 0.9f, 0.3f), (p - 0.5f) * 2f);
            }
            // cá nhún nhẹ cho sinh động, to hơn một chút khi đang nằm trong thanh
            float wob = 1f + Mathf.Sin(Time.time * 12f) * (minigame.FishInBar ? 0.06f : 0.1f);
            fishIcon.localScale = new Vector3(wob, 2f - wob, 1f);
        }
    }
}
