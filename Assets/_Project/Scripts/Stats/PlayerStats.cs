using System;
using System.Collections.Generic;
using UnityEngine;

namespace FishingGame.Stats
{
    /// <summary>Giữ StatSheet của người chơi và chỉ số gốc chỉnh trong Inspector.</summary>
    public class PlayerStats : MonoBehaviour
    {
        [Serializable]
        public struct BaseStat
        {
            public StatType stat;
            public float value;
        }

        [SerializeField]
        private List<BaseStat> baseStats = new()
        {
            new BaseStat { stat = StatType.BarSize, value = 0.22f },
            new BaseStat { stat = StatType.ReelPower, value = 2.2f },
            new BaseStat { stat = StatType.BarGravity, value = 1.8f },
            new BaseStat { stat = StatType.CatchRate, value = 0.25f },
            new BaseStat { stat = StatType.EscapeResist, value = 0f },
            new BaseStat { stat = StatType.FishSlow, value = 0f },
            new BaseStat { stat = StatType.Luck, value = 0f },
            new BaseStat { stat = StatType.EventChance, value = 0.25f },
            new BaseStat { stat = StatType.MaxEnergy, value = 100f },
            new BaseStat { stat = StatType.EnergyDrain, value = 9f },
            new BaseStat { stat = StatType.EnergyRegen, value = 6f },
            new BaseStat { stat = StatType.LineStrength, value = 100f },
            new BaseStat { stat = StatType.BiteSpeed, value = 0f },
        };

        public StatSheet Sheet { get; } = new StatSheet();

        private void Awake()
        {
            foreach (var s in baseStats) Sheet.SetBase(s.stat, s.value);
        }

        public float Get(StatType stat) => Sheet.Get(stat);
    }
}
