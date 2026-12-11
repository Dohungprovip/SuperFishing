using System;
using FishingGame.Stats;
using UnityEngine;

namespace FishingGame.Core
{
    /// <summary>
    /// Năng lượng khi câu, kiểu Keep Driving: tài nguyên dùng chung giữa các lần câu.
    /// Quăng câu tốn một ít, giữ nút kéo cá tốn liên tục, thả ra / chờ thì hồi dần.
    /// Cạn hết thì kiệt sức: không kéo được cho tới khi hồi lại một chút.
    /// </summary>
    public class FishingEnergy : MonoBehaviour
    {
        [SerializeField] private PlayerStats playerStats;
        [SerializeField] private float recoverThreshold = 12f;

        public float Current { get; private set; }
        public float Max => Mathf.Max(1f, playerStats.Get(StatType.MaxEnergy));
        public float Fraction => Mathf.Clamp01(Current / Max);
        public bool Exhausted { get; private set; }
        public bool CanPull => !Exhausted && Current > 0f;
        /// <summary>Nhân tốc độ hồi: nhỏ hơn 1 khi đang kéo cá (không kịp nghỉ).</summary>
        public float RegenScale { get; set; } = 1f;

        public event Action OnChanged;

        private bool _pulled;
        private bool _init;

        private void Start()
        {
            Current = Max;
            _init = true;
            OnChanged?.Invoke();
        }

        /// <summary>Gọi mỗi frame khi đang giữ nút kéo.</summary>
        public void Pull(float dt)
        {
            if (!CanPull) return;
            Current = Mathf.Max(0f, Current - playerStats.Get(StatType.EnergyDrain) * dt);
            _pulled = true;
            if (Current <= 0f) Exhausted = true;
            OnChanged?.Invoke();
        }

        public bool TrySpend(float amount)
        {
            if (Current < amount) return false;
            Current -= amount;
            OnChanged?.Invoke();
            return true;
        }

        private void LateUpdate()
        {
            if (!_init) return;
            float before = Current;
            if (!_pulled) Current += playerStats.Get(StatType.EnergyRegen) * RegenScale * Time.deltaTime;
            Current = Mathf.Min(Current, Max);
            if (Exhausted && Current >= recoverThreshold) Exhausted = false;
            _pulled = false;
            if (!Mathf.Approximately(before, Current)) OnChanged?.Invoke();
        }
    }
}
