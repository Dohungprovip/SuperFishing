using UnityEngine;

namespace FishingGame.World
{
    public class ShopKeeper : MonoBehaviour
    {
        [Tooltip("Khoảng cách từ NPC tới người chơi (đơn vị = ô) để nói chuyện được.")]
        public float range = 2.6f;

        public static ShopKeeper Current { get; private set; }

        private void OnEnable() => Current = this;
        private void OnDisable() { if (Current == this) Current = null; }

        public bool InRange(Vector3 player) => ((Vector2)(player - transform.position)).magnitude <= range;
    }
}
