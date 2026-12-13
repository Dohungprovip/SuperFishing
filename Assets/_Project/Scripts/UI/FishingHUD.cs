using FishingGame.Core;
using FishingGame.Data;
using FishingGame.World;
using TMPro;
using UnityEngine;

namespace FishingGame.UI
{
    /// <summary>Dòng chữ hướng dẫn: tên map, trạng thái câu, cá vừa câu được.</summary>
    public class FishingHUD : MonoBehaviour
    {
        [SerializeField] private FishingController fishing;
        [SerializeField] private MapManager map;
        [SerializeField] private TopDownPlayer player;
        [SerializeField] private TMP_Text mapText;
        [SerializeField] private TMP_Text hintText;

        private string _result = "";
        private float _resultTimer;

        private void OnEnable()
        {
            fishing.OnCatchResult += HandleCatch;
            map.OnMapLoaded += HandleMap;
        }

        private void OnDisable()
        {
            fishing.OnCatchResult -= HandleCatch;
            map.OnMapLoaded -= HandleMap;
        }

        private void HandleMap(MapData m) => mapText.text = m.name;

        private void HandleCatch(FishData fish, bool caught)
        {
            string name = fish != null ? fish.displayName : "cá";
            string q = fishing.LastQuality == FishQuality.Normal ? "" : $" [{FishingGame.Inventory.Backpack.QualityName(fishing.LastQuality)}]";
            _result = caught ? $"Câu được <b>{name}</b>{q} dài {fishing.LastLength} cm! (tổng {fishing.CaughtThisRun.Count} con)" : fishing.LastLineSnapped ? $"Dây đứt! {name} thoát mất rồi..." : $"{name} đã sổng mất...";
            _resultTimer = 3f;
        }

        private void Update()
        {
            if (_resultTimer > 0f) _resultTimer -= Time.deltaTime;

            hintText.text = fishing.State switch
            {
                FishingState.Waiting => "Đang chờ cá cắn câu...",
                FishingState.Bite => "<color=#ffd84a><b>CÁ CẮN CÂU! Nhấn Space / chuột trái!</b></color>",
                FishingState.Reeling => "Giữ Space / chuột trái để kéo thanh xanh trùm lên con cá",
                _ => ShopUI.CanTalk ? "<color=#ffd84a><b>Nhấn E để mua bán với Pierre</b></color>"
                    : _resultTimer > 0f ? _result
                    : player != null && player.IsFacingWater
                        ? (fishing.CastBlockReason.Length > 0 ? "<color=#ff9a8a>" + fishing.CastBlockReason + "</color>" : "Nhấn Space / chuột trái để quăng câu")
                    : "WASD / mũi tên để đi · Đứng sát mép nước để câu · B / I: mở balo"
            };
        }
    }
}
