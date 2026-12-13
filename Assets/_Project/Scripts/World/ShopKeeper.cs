using UnityEngine;

namespace FishingGame.World
{
    /// <summary>NPC đứng cố định trong tiệm. Lại gần quầy và nhấn E để mua bán (xử lý ở ShopUI).</summary>
    public class ShopKeeper : MonoBehaviour
    {
        [Tooltip("Khoảng cách từ NPC tới người chơi (đơn vị = ô) để nói chuyện được.")]
        public float range = 2.6f;

        /// <summary>NPC đang có mặt trên map hiện tại, null nếu map không có cửa hàng.</summary>
        public static ShopKeeper Current { get; private set; }

        private void OnEnable() => Current = this;
        private void OnDisable() { if (Current == this) Current = null; }

        public bool InRange(Vector3 player) => ((Vector2)(player - transform.position)).magnitude <= range;
    }
}
