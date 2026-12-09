using System;
using FishingGame.Data;
using FishingGame.Stats;
using UnityEngine;

namespace FishingGame.Fishing
{
    /// <summary>
    /// Mini-game giữ thanh câu trùm lên con cá. Mọi vị trí chuẩn hoá 0 (đáy) .. 1 (đỉnh).
    /// Giữ chuột trái hoặc Space để kéo thanh lên, thả ra thì thanh rơi xuống.
    /// </summary>
    public class FishingMinigame : MonoBehaviour
    {
        [SerializeField] private PlayerStats playerStats;
        [SerializeField] private float startProgress = 0.3f;
        [SerializeField] private float progressDecay = 0.18f;
        [SerializeField] private float bounce = 0.4f;

        public event Action OnStarted;
        public event Action<bool> OnFinished; // true = câu được

        public bool IsRunning { get; private set; }
        public bool IsPaused { get; set; }
        public FishData CurrentFish { get; private set; }

        public float BarPosition { get; private set; }  // tâm thanh
        public float BarSize => Mathf.Clamp(Stat(StatType.BarSize), 0.05f, 0.9f);
        public float FishPosition { get; private set; }
        public float Progress { get; private set; }
        public bool FishInBar => Mathf.Abs(FishPosition - BarPosition) <= BarSize * 0.5f;

        private float _barVelocity;
        private float _fishTarget;
        private float _fishVelocity;
        private float _retargetTimer;

        private float Stat(StatType t) => playerStats.Get(t);

        public void Begin(FishData fish)
        {
            CurrentFish = fish;
            BarPosition = BarSize * 0.5f;
            _barVelocity = 0f;
            FishPosition = _fishTarget = 0.3f;
            _fishVelocity = 0f;
            _retargetTimer = 0f;
            Progress = startProgress;
            IsPaused = false;
            IsRunning = true;
            OnStarted?.Invoke();
        }

        /// <summary>Dùng cho sự kiện ngẫu nhiên: cộng/trừ tiến trình ngay.</summary>
        public void AddProgress(float delta)
        {
            Progress = Mathf.Clamp01(Progress + delta);
            CheckFinish();
        }

        private void Update()
        {
            if (!IsRunning || IsPaused) return;
            float dt = Time.deltaTime;
            bool holding = Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space);

            UpdateBar(dt, holding);
            UpdateFish(dt);

            if (FishInBar) Progress += Stat(StatType.CatchRate) * dt;
            else Progress -= progressDecay * (1f - Mathf.Clamp01(Stat(StatType.EscapeResist))) * dt;

            Progress = Mathf.Clamp01(Progress);
            CheckFinish();
        }

        private void UpdateBar(float dt, bool holding)
        {
            _barVelocity += (holding ? Stat(StatType.ReelPower) : -Stat(StatType.BarGravity)) * dt;
            BarPosition += _barVelocity * dt;

            float half = BarSize * 0.5f;
            if (BarPosition < half) { BarPosition = half; _barVelocity = -_barVelocity * bounce; }
            if (BarPosition > 1f - half) { BarPosition = 1f - half; _barVelocity = 0f; }
        }

        private void UpdateFish(float dt)
        {
            float diff = CurrentFish != null ? CurrentFish.difficulty / 100f : 0.3f;
            float slow = 1f - Mathf.Clamp(Stat(StatType.FishSlow), 0f, 0.8f);

            _retargetTimer -= dt;
            if (_retargetTimer <= 0f)
            {
                _fishTarget = PickTarget(diff);
                _retargetTimer = UnityEngine.Random.Range(0.4f, 1.6f) * (1.2f - diff);
            }

            float accel = Mathf.Lerp(1.5f, 9f, diff) * slow;
            if (CurrentFish != null && CurrentFish.movement == FishMovement.Dart &&
                UnityEngine.Random.value < diff * dt * 2f)
                _fishVelocity += UnityEngine.Random.Range(-1f, 1f) * 2f; // lao vọt

            _fishVelocity += (_fishTarget - FishPosition) * accel * dt;
            _fishVelocity *= Mathf.Pow(0.1f, dt); // giảm dần vận tốc
            FishPosition = Mathf.Clamp01(FishPosition + _fishVelocity * dt);
        }

        private float PickTarget(float diff)
        {
            float jump = UnityEngine.Random.Range(-1f, 1f) * Mathf.Lerp(0.2f, 0.8f, diff);
            float t = FishPosition + jump;
            switch (CurrentFish != null ? CurrentFish.movement : FishMovement.Mixed)
            {
                case FishMovement.Smooth: t = FishPosition + jump * 0.5f; break;
                case FishMovement.Sinker: t -= 0.15f; break;
                case FishMovement.Floater: t += 0.15f; break;
            }
            return Mathf.Clamp01(t);
        }

        private void CheckFinish()
        {
            if (!IsRunning) return;
            if (Progress >= 1f) Finish(true);
            else if (Progress <= 0f) Finish(false);
        }

        private void Finish(bool caught)
        {
            IsRunning = false;
            OnFinished?.Invoke(caught);
        }
    }
}
