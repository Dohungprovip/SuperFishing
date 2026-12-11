using UnityEngine;

namespace FishingGame.Data
{
    public enum FishMovement
    {
        Mixed,      // Trộn lẫn
        Smooth,     // Bơi đều, dễ đoán
        Dart,       // Lao vọt đột ngột
        Sinker,     // Hay chìm xuống đáy
        Floater     // Hay nổi lên trên
    }

    /// <summary>Chất lượng cá như Stardew: câu "hoàn hảo" (cá không rời thanh) được chất lượng cao hơn.</summary>
    public enum FishQuality { Normal, Silver, Gold, Iridium }

    public enum Rarity { Common, Uncommon, Rare, Legendary }

    [CreateAssetMenu(menuName = "Fishing/Fish", fileName = "Fish_")]
    public class FishData : ScriptableObject
    {
        public string id;
        public string displayName;
        public Sprite icon;
        [TextArea] public string description;

        [Header("Độ khó")]
        [Range(1, 100)] public int difficulty = 30;
        public FishMovement movement = FishMovement.Mixed;

        [Header("Xuất hiện")]
        public Rarity rarity = Rarity.Common;
        [Min(0)] public float spawnWeight = 10f;
        [Tooltip("Id các map cá này sống (vd bai_bien_1). Để trống = map nào cũng gặp.")]
        public string[] habitats = new string[0];
        [Tooltip("Cá huyền thoại: chỉ xuất hiện khi Luck đủ cao, như Stardew.")]
        public float minLuck = 0f;

        [Header("Kích thước (cm)")]
        public int minLength = 10;
        public int maxLength = 40;

        [Header("Phần thưởng")]
        public int sellPrice = 20;
    }
}
