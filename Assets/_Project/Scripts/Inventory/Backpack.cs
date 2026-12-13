using System;
using System.Collections.Generic;
using FishingGame.Core;
using FishingGame.Data;
using UnityEngine;

namespace FishingGame.Inventory
{
    /// <summary>
    /// Balo: chứa cá đã câu (gộp theo loài) và các món đồ câu đang sở hữu.
    /// Phím mở balo xử lý ở BackpackUI; ở đây chỉ giữ dữ liệu.
    /// </summary>
    public class Backpack : MonoBehaviour
    {
        [SerializeField] private FishingController fishing;
        [SerializeField] private List<EquipmentData> ownedEquipment = new();
        [Tooltip("Đồ bán ở cửa hàng (mua trong balo).")]
        [SerializeField] private List<EquipmentData> shopCatalog = new();
        [SerializeField] private int startMoney = 40;
        public const int BaitPackSize = 10;

        /// <summary>True khi giao diện balo đang mở: chặn đi lại và quăng câu.</summary>
        public static bool IsOpen { get; set; }

        public IReadOnlyList<EquipmentData> OwnedEquipment => ownedEquipment;
        public IReadOnlyList<EquipmentData> ShopCatalog => shopCatalog;
        public int Money { get; private set; }

        public bool Owns(EquipmentData e) => ownedEquipment.Contains(e);

        /// <summary>Bán toàn bộ cá trong balo, trả về số tiền nhận được.</summary>
        public int SellAllFish()
        {
            int gain = TotalValue;
            if (gain <= 0 && TotalFish == 0) return 0;
            Money += gain;
            _order.Clear(); _counts.Clear(); _bestLength.Clear(); _bestQuality.Clear(); _value.Clear();
            TotalFish = 0; TotalValue = 0;
            OnChanged?.Invoke();
            return gain;
        }

        private readonly Dictionary<FishData, int> _value = new();

        /// <summary>Số tiền nhận được nếu bán hết loài này.</summary>
        public int ValueOf(FishData fish) => fish != null && _value.TryGetValue(fish, out var v) ? v : 0;

        /// <summary>Bán toàn bộ cá của một loài, trả về số tiền nhận được.</summary>
        public int SellSpecies(FishData fish)
        {
            int count = CountOf(fish);
            if (count <= 0) return 0;
            int gain = ValueOf(fish);
            Money += gain;
            TotalValue -= gain;
            TotalFish -= count;
            _order.Remove(fish); _counts.Remove(fish); _value.Remove(fish);
            _bestLength.Remove(fish); _bestQuality.Remove(fish);
            OnChanged?.Invoke();
            return gain;
        }

        /// <summary>Mồi mua theo gói 10 lần quăng; đồ khác mua một lần.</summary>
        public bool Buy(EquipmentData item)
        {
            if (item == null || Money < item.price) return false;
            if (item.slot == EquipmentSlot.Bait)
            {
                if (!Owns(item)) ownedEquipment.Add(item);
                _bait[item] = BaitCount(item) + BaitPackSize;
            }
            else
            {
                if (Owns(item)) return false;
                ownedEquipment.Add(item);
            }
            Money -= item.price;
            OnChanged?.Invoke();
            return true;
        }

        private readonly List<FishData> _order = new();
        private readonly Dictionary<FishData, int> _counts = new();

        public event Action OnChanged;

        public int TotalFish { get; private set; }
        public int TotalValue { get; private set; }
        public int SpeciesCount => _order.Count;

        private readonly Dictionary<EquipmentData, int> _bait = new();

        private void Awake()
        {
            Money = startMoney;
            foreach (var e in ownedEquipment)
                if (e != null && e.slot == EquipmentSlot.Bait) _bait[e] = e.startStack;
        }

        /// <summary>Số lần quăng còn lại của loại mồi này.</summary>
        public int BaitCount(EquipmentData bait) => bait != null && _bait.TryGetValue(bait, out var n) ? n : 0;

        /// <summary>Tốn 1 mồi cho một lần quăng. Trả về false nếu đã hết mồi.</summary>
        public bool ConsumeBait(EquipmentData bait)
        {
            if (BaitCount(bait) <= 0) return false;
            _bait[bait]--;
            OnChanged?.Invoke();
            return true;
        }

        private void OnEnable()
        {
            if (fishing != null) fishing.OnCatchResult += HandleCatch;
        }

        private void OnDisable()
        {
            if (fishing != null) fishing.OnCatchResult -= HandleCatch;
            IsOpen = false;
        }

        private void HandleCatch(FishData fish, bool caught)
        {
            if (caught && fish != null) Add(fish, 1, fishing.LastQuality, fishing.LastLength);
        }

        public static float QualityMultiplier(FishQuality q) => q switch
        {
            FishQuality.Silver => 1.25f, FishQuality.Gold => 1.5f, FishQuality.Iridium => 2f, _ => 1f,
        };

        public static string QualityName(FishQuality q) => q switch
        {
            FishQuality.Silver => "Bạc", FishQuality.Gold => "Vàng", FishQuality.Iridium => "Iridium", _ => "Thường",
        };

        private readonly Dictionary<FishData, int> _bestLength = new();
        private readonly Dictionary<FishData, FishQuality> _bestQuality = new();

        /// <summary>Con to nhất đã câu của loài này (cm), 0 nếu chưa có số đo.</summary>
        public int BestLength(FishData fish) => fish != null && _bestLength.TryGetValue(fish, out var l) ? l : 0;
        public FishQuality BestQuality(FishData fish) => fish != null && _bestQuality.TryGetValue(fish, out var q) ? q : FishQuality.Normal;

        public void Add(FishData fish, int amount = 1, FishQuality quality = FishQuality.Normal, int length = 0)
        {
            if (fish == null || amount <= 0) return;
            if (!_counts.ContainsKey(fish)) { _counts[fish] = 0; _order.Add(fish); }
            _counts[fish] += amount;
            TotalFish += amount;
            int value = Mathf.RoundToInt(fish.sellPrice * QualityMultiplier(quality)) * amount;
            _value[fish] = ValueOf(fish) + value;
            TotalValue += value;
            if (length > BestLength(fish)) _bestLength[fish] = length;
            if (!_bestQuality.TryGetValue(fish, out var bq) || quality > bq) _bestQuality[fish] = quality;
            OnChanged?.Invoke();
        }

        public int CountOf(FishData fish) => fish != null && _counts.TryGetValue(fish, out var c) ? c : 0;

        /// <summary>Các loài đã câu được, xếp theo thứ tự câu lần đầu.</summary>
        public IReadOnlyList<FishData> Species => _order;

        public IEnumerable<EquipmentData> OwnedOf(EquipmentSlot slot)
        {
            foreach (var e in ownedEquipment)
                if (e != null && e.slot == slot) yield return e;
        }

        public void AddEquipment(EquipmentData item)
        {
            if (item == null || ownedEquipment.Contains(item)) return;
            ownedEquipment.Add(item);
            OnChanged?.Invoke();
        }
    }
}
