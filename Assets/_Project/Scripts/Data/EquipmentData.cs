using System.Collections.Generic;
using FishingGame.Stats;
using UnityEngine;

namespace FishingGame.Data
{
    public enum EquipmentSlot { Rod, Line, Bait, Bobber, Hook }

    /// <summary>Cần, dây, mồi, phao, lưỡi câu: mỗi món cho chỉ số vĩnh viễn ở mọi lần câu.</summary>
    [CreateAssetMenu(menuName = "Fishing/Equipment", fileName = "Equip_")]
    public class EquipmentData : ScriptableObject
    {
        public string id;
        public string displayName;
        public EquipmentSlot slot;
        public Sprite icon;
        [TextArea] public string description;
        public int price;
        [Tooltip("Chỉ dùng cho mồi: số lần quăng mồi dùng được lúc bắt đầu (mỗi lần quăng tốn 1).")]
        public int startStack = 0;

        public List<StatModifier> modifiers = new();
    }
}
