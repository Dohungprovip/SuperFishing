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

        private void Start()
        {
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
