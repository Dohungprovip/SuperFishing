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
        [SerializeField] private FishingGame.Core.FishingEnergy energy;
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
        /// <summary>Tổng thời gian (giây) cá nằm ngoài thanh trong lần câu này.</summary>
        public float OutOfBarTime { get; private set; }
        /// <summary>Câu "hoàn hảo" kiểu Stardew: cá gần như không rời thanh.</summary>
        public bool Perfect => OutOfBarTime <= 0.6f;
        /// <summary>Chất lượng theo độ ổn định: hoàn hảo = Vàng, ít sơ sảy = Bạc, còn lại = Thường.</summary>
        public FishQuality Quality => Perfect ? FishQuality.Gold : OutOfBarTime <= 3f ? FishQuality.Silver : FishQuality.Normal;
        /// <summary>Độ căng còn lại của dây, 0..1. Về 0 là dây đứt, cá thoát.</summary>
        public float Tension => _tensionMax > 0f ? Mathf.Clamp01(_tension / _tensionMax) : 1f;
        public bool LineSnapped { get; private set; }
        private float _tension, _tensionMax;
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
            OutOfBarTime = 0f;
            LineSnapped = false;
            _tensionMax = _tension = Mathf.Max(10f, Stat(StatType.LineStrength));
            if (energy != null) energy.RegenScale = 0.5f;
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
            if (!IsRunning || IsPaused || Time.timeScale <= 0f) return;
            float dt = Time.deltaTime;
            bool holding = Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space);
            if (energy != null && holding)
            {
                if (energy.CanPull) energy.Pull(dt);
                else holding = false;                     // kiệt sức: không kéo được
            }

            UpdateBar(dt, holding);
            UpdateFish(dt);

            if (FishInBar) Progress += Stat(StatType.CatchRate) * dt;
            else
            {
                OutOfBarTime += dt;
                Progress -= progressDecay * (1f - Mathf.Clamp01(Stat(StatType.EscapeResist))) * dt;
            }

            // Độ căng dây: cá giằng ngoài thanh thì dây tụt (cá càng khó càng mạnh), vào lại thanh thì dây nghỉ.
            float diff = CurrentFish != null ? CurrentFish.difficulty / 100f : 0.3f;
            if (FishInBar) _tension = Mathf.Min(_tensionMax, _tension + 8f * dt);
            else _tension -= 14f * (0.4f + diff * 1.2f) * (1f - Mathf.Clamp(Stat(StatType.EscapeResist), 0f, 0.8f)) * dt;

            Progress = Mathf.Clamp01(Progress);
            if (_tension <= 0f) { LineSnapped = true; Finish(false); return; }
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

        // Hành vi cá theo Stardew: độ khó càng cao cá càng nhanh, đổi hướng nhanh và nhảy xa.
        //   Smooth  = bơi đều, hiếm khi đổi hướng gấp.
        //   Mixed   = trộn nhiều kiểu, thỉnh thoảng lao một cú.
        //   Dart    = đứng yên rồi lao vọt qua nửa khung (Pufferfish, Glacierfish...).
        //   Sinker  = hay lặn xuống đáy, Floater = hay nổi lên đỉnh.
        private float _dartCooldown;

        private void UpdateFish(float dt)
        {
            float diff = CurrentFish != null ? CurrentFish.difficulty / 100f : 0.3f;
            float slow = 1f - Mathf.Clamp(Stat(StatType.FishSlow), 0f, 0.8f);
            var move = CurrentFish != null ? CurrentFish.movement : FishMovement.Mixed;

            _retargetTimer -= dt;
            if (_retargetTimer <= 0f)
            {
                _fishTarget = PickTarget(diff, move);
                float interval = UnityEngine.Random.Range(0.4f, 1.6f) * (1.2f - diff);
                if (move == FishMovement.Smooth) interval *= 1.6f;
                _retargetTimer = interval;
            }

            float accel = Mathf.Lerp(1.5f, 9f, diff) * slow;
            if (move == FishMovement.Smooth) accel *= 0.7f;

            _dartCooldown -= dt;
            bool darts = move == FishMovement.Dart || (move == FishMovement.Mixed && diff > 0.45f);
            if (darts && _dartCooldown <= 0f && UnityEngine.Random.value < (move == FishMovement.Dart ? 0.9f : 0.35f) * diff * dt * 2f)
            {
                float dir = UnityEngine.Random.value < 0.5f ? -1f : 1f;
                _fishVelocity += dir * Mathf.Lerp(1.5f, 4.5f, diff) * slow;   // lao vọt
                _dartCooldown = Mathf.Lerp(1.4f, 0.5f, diff);
            }

            _fishVelocity += (_fishTarget - FishPosition) * accel * dt;
            _fishVelocity *= Mathf.Pow(0.1f, dt); // giảm dần vận tốc
            FishPosition = Mathf.Clamp01(FishPosition + _fishVelocity * dt);
        }

        private float PickTarget(float diff, FishMovement move)
        {
            float jump = UnityEngine.Random.Range(-1f, 1f) * Mathf.Lerp(0.2f, 0.8f, diff);
            float t = FishPosition + jump;
            switch (move)
            {
                case FishMovement.Smooth: t = FishPosition + jump * 0.5f; break;
                case FishMovement.Sinker: t -= 0.15f + 0.1f * diff; break;
                case FishMovement.Floater: t += 0.15f + 0.1f * diff; break;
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
            if (energy != null) energy.RegenScale = 1f;
            OnFinished?.Invoke(caught);
        }
    }
}
