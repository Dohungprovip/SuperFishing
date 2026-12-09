using System;
using System.Collections.Generic;
using FishingGame.Stats;
using UnityEngine;

namespace FishingGame.Data
{
    [Serializable]
    public class EventChoice
    {
        public string text;

        [Header("Điều kiện (để trống requiredValue = 0 nếu không cần)")]
        public StatType requiredStat;
        public float requiredValue;

        [Header("Kết quả")]
        [Tooltip("Cộng/trừ ngay vào thanh tiến trình (-1..1)")]
        [Range(-1f, 1f)] public float progressDelta;
        [Tooltip("Chỉ số nhận được, giữ tới hết chuyến câu")]
        public List<StatModifier> runModifiers = new();
        [TextArea] public string resultText;

        public bool IsAvailable(StatSheet stats) =>
            requiredValue <= 0f || stats.Get(requiredStat) >= requiredValue;
    }

    /// <summary>Sự kiện ngẫu nhiên giữa lúc câu, người chơi chọn 1 trong các lựa chọn.</summary>
    [CreateAssetMenu(menuName = "Fishing/Random Event", fileName = "Event_")]
    public class FishingEventData : ScriptableObject
    {
        public string id;
        public string title;
        public Sprite image;
        [TextArea(2, 5)] public string description;

        [Min(0)] public float weight = 10f;
        [Tooltip("Sự kiện tốt được Luck tăng tỉ lệ, sự kiện xấu bị Luck giảm tỉ lệ")]
        public bool isPositive;
        [Tooltip("Mỗi chuyến câu chỉ xuất hiện 1 lần")]
        public bool oncePerRun = true;

        public List<EventChoice> choices = new();
    }
}
