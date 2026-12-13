using System;
using System.Collections;
using System.Collections.Generic;
using FishingGame.Data;
using FishingGame.Events;
using FishingGame.Fishing;
using FishingGame.Stats;
using FishingGame.World;
using UnityEngine;

namespace FishingGame.Core
{
    public enum FishingState { Idle, Waiting, Bite, Reeling, Result }

    /// <summary>
    /// Vòng lặp câu cá: Quăng câu -> Chờ cá cắn -> Giật câu -> Mini-game (có sự kiện) -> Kết quả.
    /// Một "chuyến câu" (run) gồm nhiều lần câu; chỉ số từ sự kiện mất khi kết thúc chuyến.
    /// </summary>
    public class FishingController : MonoBehaviour
    {
        [SerializeField] private PlayerStats playerStats;
        [SerializeField] private FishingMinigame minigame;
        [SerializeField] private RandomEventSystem eventSystem;
        [SerializeField] private List<FishData> fishPool = new();
        [Tooltip("Để trống nếu chỉ test mini-game, không cần map")]
        [SerializeField] private TopDownPlayer player;
        [SerializeField] private MapManager map;
        [SerializeField] private FishingEnergy energy;
        [SerializeField] private FishingGame.Inventory.Backpack backpack;
        [SerializeField] private FishingGame.Equipment.EquipmentLoadout loadout;
        [SerializeField] private float castEnergyCost = 8f;

        [Header("Thời gian")]
        [SerializeField] private Vector2 waitTimeRange = new(1.5f, 5f);
        [SerializeField] private float biteWindow = 1f;

        public FishingState State { get; private set; } = FishingState.Idle;
        public List<FishData> CaughtThisRun { get; } = new();

        public event Action<FishingState> OnStateChanged;
        public event Action<FishData, bool> OnCatchResult;

        /// <summary>Thông tin lần câu vừa xong (đã đặt trước khi OnCatchResult phát).</summary>
        public FishQuality LastQuality { get; private set; }
        public int LastLength { get; private set; }
        /// <summary>Lần câu vừa rồi dây bị đứt (cá thoát).</summary>
        public bool LastLineSnapped { get; private set; }
        /// <summary>Lý do không quăng được (để HUD báo), rỗng nếu quăng được.</summary>
        public string CastBlockReason =>
            energy != null && energy.Current < castEnergyCost ? "Mệt quá, nghỉ một lát rồi hãy quăng câu..." : "";

        private FishData _hookedFish;

        private void OnEnable() => minigame.OnFinished += HandleFinished;
        private void OnDisable() => minigame.OnFinished -= HandleFinished;

        private void Start() => StartRun();

        public void StartRun()
        {
            playerStats.Sheet.ClearRun();
            eventSystem.ResetRun();
            CaughtThisRun.Clear();
            SetState(FishingState.Idle);
        }

        public void EndRun()
        {
            // TODO: bán cá / lưu kết quả chuyến câu
            StartRun();
        }

        private void Update()
        {
            if (FishingGame.Inventory.Backpack.IsOpen) return;   // đang mở balo
            if (FishingGame.UI.GameMenuUI.IsOpen || FishingGame.UI.ShopUI.IsOpen) return;        // đang ở menu
            // bấm chuột lên nút giao diện (balo, ẩn chỉ số...) thì không tính là quăng câu
            var ui = UnityEngine.EventSystems.EventSystem.current;
            bool overButton = ui != null && ui.IsPointerOverGameObject()
                              && (State == FishingState.Idle || State == FishingState.Result);
            bool pressed = (Input.GetMouseButtonDown(0) && !overButton) || Input.GetKeyDown(KeyCode.Space);
            if (!pressed) return;

            if (State == FishingState.Idle || State == FishingState.Result)
            {
                // Có người chơi trên map thì chỉ quăng câu được khi đứng quay mặt ra nước
                if (player != null && !player.IsFacingWater) return;
                if (CastBlockReason.Length > 0) return;
                Cast();
            }
            else if (State == FishingState.Bite) Hook();
        }

        public void Cast()
        {
            StopAllCoroutines();
            if (energy != null) energy.TrySpend(castEnergyCost);
            if (backpack != null && loadout != null) backpack.ConsumeBait(loadout.Get(FishingGame.Data.EquipmentSlot.Bait));
            StartCoroutine(WaitForBite());
        }

        private IEnumerator WaitForBite()
        {
            SetState(FishingState.Waiting);
            float bite = 1f - Mathf.Clamp(playerStats.Get(StatType.BiteSpeed), -0.5f, 0.7f);   // mồi tốt = cá cắn sớm
            yield return new WaitForSeconds(UnityEngine.Random.Range(waitTimeRange.x, waitTimeRange.y) * bite);

            _hookedFish = FishSelector.Pick(fishPool, playerStats.Get(StatType.Luck),
                map != null && map.Current != null ? map.Current.id : null);
            SetState(FishingState.Bite);
            yield return new WaitForSeconds(biteWindow);

            if (State == FishingState.Bite) SetState(FishingState.Idle); // cá sổng vì giật trễ
        }

        private void Hook()
        {
            StopAllCoroutines();
            SetState(FishingState.Reeling);
            minigame.Begin(_hookedFish);
        }

        private void HandleFinished(bool caught)
        {
            LastLineSnapped = minigame.LineSnapped;
            if (caught && _hookedFish != null)
            {
                CaughtThisRun.Add(_hookedFish);
                LastQuality = minigame.Quality;
                // cá to nhỏ ngẫu nhiên trong khoảng của loài; câu hoàn hảo hay ra con to
                float t = Mathf.Clamp01(UnityEngine.Random.value * 0.7f + (minigame.Perfect ? 0.3f : 0f));
                LastLength = Mathf.RoundToInt(Mathf.Lerp(_hookedFish.minLength, _hookedFish.maxLength, t));
            }
            OnCatchResult?.Invoke(_hookedFish, caught);
            SetState(FishingState.Result);
        }

        private void SetState(FishingState s)
        {
            State = s;
            if (player != null)
            {
                player.CanMove = s == FishingState.Idle || s == FishingState.Result;
                player.SetFishPose(s switch
                {
                    FishingState.Waiting => TopDownPlayer.FishPose.Cast,
                    FishingState.Bite => TopDownPlayer.FishPose.Bite,
                    FishingState.Reeling => TopDownPlayer.FishPose.Reel,
                    _ => TopDownPlayer.FishPose.None,
                });
            }
            OnStateChanged?.Invoke(s);
        }
    }
}
