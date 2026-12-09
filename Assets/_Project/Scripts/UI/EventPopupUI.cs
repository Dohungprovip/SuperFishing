using System.Collections.Generic;
using FishingGame.Data;
using FishingGame.Events;
using FishingGame.Stats;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FishingGame.UI
{
    /// <summary>Thẻ sự kiện ngẫu nhiên kiểu Keep Driving: tiêu đề, mô tả, các nút lựa chọn.</summary>
    public class EventPopupUI : MonoBehaviour
    {
        [SerializeField] private RandomEventSystem eventSystem;
        [SerializeField] private PlayerStats playerStats;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private Image eventImage;
        [SerializeField] private Transform choiceContainer;
        [SerializeField] private Button choiceButtonPrefab;

        private readonly List<Button> _buttons = new();

        private void OnEnable() => eventSystem.OnEventStarted += Show;
        private void OnDisable() => eventSystem.OnEventStarted -= Show;
        private void Start() => root.SetActive(false);

        private void Show(FishingEventData e)
        {
            root.SetActive(true);
            titleText.text = e.title;
            descriptionText.text = e.description;
            if (eventImage != null)
            {
                eventImage.sprite = e.image;
                eventImage.enabled = e.image != null;
            }

            foreach (var b in _buttons) Destroy(b.gameObject);
            _buttons.Clear();

            for (int i = 0; i < e.choices.Count; i++)
            {
                var choice = e.choices[i];
                var btn = Instantiate(choiceButtonPrefab, choiceContainer);
                btn.GetComponentInChildren<TMP_Text>().text = BuildLabel(choice);
                btn.interactable = choice.IsAvailable(playerStats.Sheet);

                int index = i;
                btn.onClick.AddListener(() => Pick(index));
                _buttons.Add(btn);
            }
        }

        private static string BuildLabel(EventChoice c)
        {
            string label = c.text;
            if (c.requiredValue > 0f) label += $"  <size=70%>[Cần {c.requiredStat} {c.requiredValue}]</size>";
            if (c.runModifiers.Count > 0) label += $"\n<size=70%>{string.Join(", ", c.runModifiers)}</size>";
            return label;
        }

        private void Pick(int index)
        {
            root.SetActive(false);
            eventSystem.Choose(index);
        }
    }
}
