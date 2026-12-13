using System;
using System.Collections.Generic;

namespace FishingGame.Stats
{
    public class StatSheet
    {
        private readonly Dictionary<StatType, float> _base = new();
        private readonly List<StatModifier> _permanent = new();
        private readonly List<StatModifier> _run = new();

        public event Action OnChanged;

        public IReadOnlyList<StatModifier> RunModifiers => _run;

        public void SetBase(StatType stat, float value)
        {
            _base[stat] = value;
            OnChanged?.Invoke();
        }

        public void SetPermanent(IEnumerable<StatModifier> modifiers)
        {
            _permanent.Clear();
            _permanent.AddRange(modifiers);
            OnChanged?.Invoke();
        }

        public void AddRunModifier(StatModifier modifier)
        {
            _run.Add(modifier);
            OnChanged?.Invoke();
        }

        public void ClearRun()
        {
            _run.Clear();
            OnChanged?.Invoke();
        }

        public float Get(StatType stat)
        {
            _base.TryGetValue(stat, out float flat);
            float percent = 0f;
            Accumulate(_permanent, stat, ref flat, ref percent);
            Accumulate(_run, stat, ref flat, ref percent);
            return flat * (1f + percent);
        }

        private static void Accumulate(List<StatModifier> list, StatType stat, ref float flat, ref float percent)
        {
            foreach (var m in list)
            {
                if (m.stat != stat) continue;
                if (m.type == ModifierType.Flat) flat += m.value;
                else percent += m.value;
            }
        }
    }
}
