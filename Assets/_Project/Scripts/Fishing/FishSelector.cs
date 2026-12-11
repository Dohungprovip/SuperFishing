using System.Collections.Generic;
using FishingGame.Data;
using UnityEngine;

namespace FishingGame.Fishing
{
    /// <summary>
    /// Chọn cá cắn câu theo trọng số, giống Stardew: chỉ lấy cá sống ở map hiện tại,
    /// cá huyền thoại cần đủ Luck, và Luck làm cá hiếm dễ ra hơn.
    /// </summary>
    public static class FishSelector
    {
        public static bool LivesIn(FishData f, string mapId) =>
            f.habitats == null || f.habitats.Length == 0 || string.IsNullOrEmpty(mapId) || System.Array.IndexOf(f.habitats, mapId) >= 0;

        public static FishData Pick(IReadOnlyList<FishData> pool, float luck, string mapId = null)
        {
            if (pool == null || pool.Count == 0) return null;

            var list = new List<FishData>();
            foreach (var f in pool)
                if (f != null && LivesIn(f, mapId) && luck >= f.minLuck) list.Add(f);
            if (list.Count == 0) list.AddRange(pool);   // map lạ: không để trống

            float total = 0f;
            var weights = new float[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                float rarityBoost = 1f + luck * (int)list[i].rarity * 0.5f;
                weights[i] = Mathf.Max(0f, list[i].spawnWeight * rarityBoost);
                total += weights[i];
            }

            float roll = Random.value * total;
            for (int i = 0; i < list.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0f) return list[i];
            }
            return list[list.Count - 1];
        }
    }
}
