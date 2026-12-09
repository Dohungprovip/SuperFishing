using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FishingGame.World
{
    /// <summary>
    /// Gắn trên prefab map. Mọi thứ sửa tay được ngay trong prefab (Open Prefab):
    ///  - Ground / Ground2 / Decor / Front: vẽ tile bằng Tile Palette.
    ///  - Objects: kéo thả / xoá / nhân bản prefab cây, bụi.
    ///  - Collision: tilemap đỏ, ô nào có tile là ĐI KHÔNG ĐƯỢC.
    ///  - Water: tilemap xanh, ô nào có tile là NƯỚC (đứng cạnh để câu cá).
    ///  - Portals: mỗi con là một cổng (MapPortalZone), di chuyển / đổi cỡ / đổi đích.
    ///  - Spawns: mỗi con là một điểm xuất hiện, tên trùng với "spawn" của cổng.
    /// 1 ô = 1 unit; gốc map ở góc dưới-trái của prefab.
    /// </summary>
    public class MapView : MonoBehaviour
    {
        [SerializeField] private string mapId;
        [SerializeField] private string mapName;
        [SerializeField] private int width = 40;
        [SerializeField] private int height = 30;
        [SerializeField] private Tilemap collisionTilemap;
        [SerializeField] private Tilemap waterTilemap;
        [SerializeField] private Transform portalsRoot;
        [SerializeField] private Transform spawnsRoot;

        private MapData _data;

        public string Id => mapId;
        public MapData Data => _data ??= Bake();

        private void Awake()
        {
            // lớp đánh dấu chỉ để nhìn trong editor, ẩn khi chơi
            foreach (var t in new[] { collisionTilemap, waterTilemap })
                if (t != null && t.TryGetComponent<TilemapRenderer>(out var r)) r.enabled = false;
        }

        /// <summary>Đọc lại các tilemap / cổng / điểm xuất hiện thành dữ liệu va chạm cho game.</summary>
        private MapData Bake()
        {
            var d = new MapData
            {
                id = mapId, name = string.IsNullOrEmpty(mapName) ? mapId : mapName,
                width = width, height = height,
                collision = new int[width * height], water = new int[width * height],
            };
            for (int row = 0; row < height; row++)
                for (int x = 0; x < width; x++)
                {
                    var cell = new Vector3Int(x, height - 1 - row, 0);
                    if (collisionTilemap != null && collisionTilemap.HasTile(cell)) d.collision[row * width + x] = 1;
                    if (waterTilemap != null && waterTilemap.HasTile(cell)) d.water[row * width + x] = 1;
                }

            var portals = new List<MapPortal>();
            if (portalsRoot != null)
                foreach (var z in portalsRoot.GetComponentsInChildren<MapPortalZone>())
                {
                    var p = z.transform.localPosition;
                    int w = Mathf.Max(1, z.size.x), h = Mathf.Max(1, z.size.y);
                    portals.Add(new MapPortal
                    {
                        x = Mathf.RoundToInt(p.x), y = height - Mathf.RoundToInt(p.y) - h,
                        w = w, h = h, target = z.target, spawn = z.spawn,
                    });
                }
            d.portals = portals.ToArray();

            var spawns = new List<MapSpawn>();
            if (spawnsRoot != null)
                foreach (Transform s in spawnsRoot)
                {
                    var p = s.localPosition;
                    spawns.Add(new MapSpawn { name = s.name, x = Mathf.FloorToInt(p.x), y = height - 1 - Mathf.FloorToInt(p.y) });
                }
            d.spawns = spawns.ToArray();
            return d;
        }

#if UNITY_EDITOR
        public void Setup(string id, string displayName, int w, int h, Tilemap collision, Tilemap water,
                          Transform portals, Transform spawns)
        {
            mapId = id; mapName = displayName; width = w; height = h;
            collisionTilemap = collision; waterTilemap = water; portalsRoot = portals; spawnsRoot = spawns;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1, 1, 1, 0.35f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(width * 0.5f, height * 0.5f, 0), new Vector3(width, height, 0));
            if (spawnsRoot == null) return;
            Gizmos.color = Color.yellow;
            foreach (Transform s in spawnsRoot)
                Gizmos.DrawWireSphere(s.localPosition, 0.4f);
        }
#endif
    }
}
