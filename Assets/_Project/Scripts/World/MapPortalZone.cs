using UnityEngine;

namespace FishingGame.World
{
    /// <summary>
    /// Cổng chuyển map. Vị trí (localPosition) là góc DƯỚI-TRÁI của vùng cổng, size tính bằng ô.
    /// Đi vào vùng này sẽ sang map "target", xuất hiện ở điểm tên "spawn".
    /// </summary>
    public class MapPortalZone : MonoBehaviour
    {
        public string target;
        public string spawn;
        public Vector2Int size = new Vector2Int(1, 1);

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.9f);
            Gizmos.matrix = transform.localToWorldMatrix;
            var c = new Vector3(size.x * 0.5f, size.y * 0.5f, 0);
            Gizmos.DrawWireCube(c, new Vector3(size.x, size.y, 0));
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.2f);
            Gizmos.DrawCube(c, new Vector3(size.x, size.y, 0));
            UnityEditor.Handles.Label(transform.position + new Vector3(0, size.y + 0.3f, 0), "→ " + target + " / " + spawn);
        }
#endif
    }
}
