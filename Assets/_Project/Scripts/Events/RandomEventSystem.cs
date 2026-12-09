using System;
using System.Collections.Generic;
using FishingGame.Data;
using FishingGame.Fishing;
using FishingGame.Stats;
using UnityEngine;

namespace FishingGame.Events
{
    /// <summary>
    /// Trong lúc kéo cá, cứ mỗi checkInterval giây sẽ tung xúc xắc theo EventChance.
    /// Khi ra sự kiện: tạm dừng mini-game, UI hiện lựa chọn, người chơi chọn thì nhận chỉ số.
    /// </summary>
    public class RandomEventSystem : MonoBehaviour
    {
        [SerializeField] private PlayerStats playerStats;
        [SerializeField] private FishingMinigame minigame;
        [SerializeField] private List<FishingEventData> eventPool = new();
        [SerializeField] private float checkInterval = 3f;
        [SerializeField] private int maxEventsPerCatch = 2;

        public event Action<FishingEventData> OnEventStarted;
        public event Action<EventChoice> OnEventResolved;

        public FishingEventData CurrentEvent { get; private set; }

        private readonly HashSet<FishingEventData> _usedThisRun = new();
        private float _timer;
        private int _eventsThisCatch;

        private void OnEnable() => minigame.OnStarted += ResetCatch;
        private void OnDisable() => minigame.OnStarted -= ResetCatch;

        private void ResetCatch()
        {
            _timer = checkInterval;
            _eventsThisCatch = 0;
        }

        /// <summary>Gọi khi bắt đầu chuyến câu mới.</summary>
        public void ResetRun() => _usedThisRun.Clear();

        private void Update()
        {
            if (!minigame.IsRunning || minigame.IsPaused || CurrentEvent != null) return;
            if (_eventsThisCatch >= maxEventsPerCatch) return;

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = checkInterval;

            if (UnityEngine.Random.value < playerStats.Get(StatType.EventChance))
                Trigger(PickEvent());
        }

        private FishingEventData PickEvent()
        {
            float luck = playerStats.Get(StatType.Luck);
            var candidates = new List<(FishingEventData e, float w)>();
            float total = 0f;

            foreach (var e in eventPool)
            {
                if (e == null || (e.oncePerRun && _usedThisRun.Contains(e))) continue;
                float w = e.weight * (e.isPositive ? 1f + luck : 1f / (1f + Mathf.Max(0f, luck)));
                candidates.Add((e, w));
                total += w;
            }
            if (candidates.Count == 0) return null;

            float roll = UnityEngine.Random.value * total;
            foreach (var (e, w) in candidates)
            {
                roll -= w;
                if (roll <= 0f) return e;
            }
            return candidates[candidates.Count - 1].e;
        }

        private void Trigger(FishingEventData e)
        {
            if (e == null) return;
            CurrentEvent = e;
            _eventsThisCatch++;
            _usedThisRun.Add(e);
            minigame.IsPaused = true;
            OnEventStarted?.Invoke(e);
        }

        /// <summary>UI gọi khi người chơi bấm một lựa chọn.</summary>
        public void Choose(int index)
        {
            if (CurrentEvent == null || index < 0 || index >= CurrentEvent.choices.Count) return;
            var choice = CurrentEvent.choices[index];
            if (!choice.IsAvailable(playerStats.Sheet)) return;

            foreach (var m in choice.runModifiers) playerStats.Sheet.AddRunModifier(m);

            CurrentEvent = null;
            minigame.IsPaused = false;
            OnEventResolved?.Invoke(choice);
            minigame.AddProgress(choice.progressDelta);
        }
    }
}
