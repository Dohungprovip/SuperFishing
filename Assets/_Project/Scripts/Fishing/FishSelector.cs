using System.Collections.Generic;
using FishingGame.Data;
using UnityEngine;

namespace FishingGame.Fishing
{
    /// <summary>Chọn cá cắn câu theo trọng số; Luck làm cá hiếm dễ ra hơn.</summary>
    public static class FishSelector
    {
        public static FishData Pick(IReadOnlyList<FishData> pool, float luck)
        {
            if (pool == null || pool.Count == 0) return null;

            float total = 0f;
            var weights = new float[pool.Count];
            for (int i = 0; i < pool.Count; i++)
            {
                float rarityBoost = 1f + luck * (int)pool[i].rarity * 0.5f;
                weights[i] = Mathf.Max(0f, pool[i].spawnWeight * rarityBoost);
                total += weights[i];
            }

            float roll = Random.value * total;
            for (int i = 0; i < pool.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0f) return pool[i];
            }
            return pool[pool.Count - 1];
        }
    }
}
