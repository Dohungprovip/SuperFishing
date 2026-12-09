using System;

namespace FishingGame.Stats
{
    [Serializable]
    public struct StatModifier
    {
        public StatType stat;
        public ModifierType type;
        public float value;

        public StatModifier(StatType stat, ModifierType type, float value)
        {
            this.stat = stat;
            this.type = type;
            this.value = value;
        }

        public override string ToString()
        {
            string sign = value >= 0 ? "+" : "";
            return type == ModifierType.Percent
                ? $"{stat} {sign}{value * 100f:0}%"
                : $"{stat} {sign}{value:0.##}";
        }
    }
}
