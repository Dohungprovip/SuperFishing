using System;
using System.Collections.Generic;
using FishingGame.Data;
using FishingGame.Stats;
using UnityEngine;

namespace FishingGame.Equipment
{
    /// <summary>Bộ đồ câu đang dùng. Mọi chỉ số ở đây là vĩnh viễn, áp dụng cho mọi lần câu.</summary>
    public class EquipmentLoadout : MonoBehaviour
    {
        [SerializeField] private PlayerStats playerStats;
        [SerializeField] private EquipmentData rod;
        [SerializeField] private EquipmentData line;
        [SerializeField] private EquipmentData bait;
        [SerializeField] private EquipmentData bobber;
        [SerializeField] private EquipmentData hook;
        [SerializeField] private FishingGame.Inventory.Backpack backpack;

        public event Action OnLoadoutChanged;

        private void Start()
        {
            if (backpack != null) backpack.OnChanged += Apply;   // mồi hết/đổi -> tính lại chỉ số
            Apply();
        }

        private void OnDestroy()
        {
            if (backpack != null) backpack.OnChanged -= Apply;
        }

        public EquipmentData Get(EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.Rod => rod,
            EquipmentSlot.Line => line,
            EquipmentSlot.Bait => bait,
            EquipmentSlot.Bobber => bobber,
            EquipmentSlot.Hook => hook,
            _ => null
        };

        public void Equip(EquipmentData item)
        {
            if (item == null) return;
            switch (item.slot)
            {
                case EquipmentSlot.Rod: rod = item; break;
                case EquipmentSlot.Line: line = item; break;
                case EquipmentSlot.Bait: bait = item; break;
                case EquipmentSlot.Bobber: bobber = item; break;
                case EquipmentSlot.Hook: hook = item; break;
            }
            Apply();
        }

        public void Apply()
        {
            var all = new List<StatModifier>();
            foreach (var item in new[] { rod, line, bait, bobber, hook })
            {
                if (item == null) continue;
                if (item == bait && backpack != null && backpack.BaitCount(bait) <= 0) continue; // hết mồi
                all.AddRange(item.modifiers);
            }

            playerStats.Sheet.SetPermanent(all);
            OnLoadoutChanged?.Invoke();
        }
    }
}
