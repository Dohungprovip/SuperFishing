using System;
using System.Collections.Generic;
using UnityEngine;

namespace FishingGame.World
{
    /// <summary>
    /// Đổi map bằng cách tạo prefab map tương ứng (Prefabs/World/Maps) và xoá map cũ.
    /// Va chạm, nước, cổng chuyển map đọc từ MapView.Data của prefab.
    /// </summary>
    public class MapManager : MonoBehaviour
    {
        [SerializeField] private MapView[] mapPrefabs;
        [SerializeField] private string startMap = "lang";
        [SerializeField] private string startSpawn = "plaza";
        [SerializeField] private Transform player;

        public MapData Current { get; private set; }
        public event Action<MapData> OnMapLoaded;

        private readonly Dictionary<string, MapView> _prefabs = new();
        private MapView _instance;
        private float _portalCooldown;

        private void Awake()
        {
            foreach (var p in mapPrefabs)
            {
                if (p == null) { Debug.LogError("MapManager: có ô map prefab trống - chạy FishingGame > 2. Build Everything"); continue; }
                _prefabs[p.Id] = p;
            }
        }

        private void Start() => Load(startMap, startSpawn);

        public void Load(string mapId, string spawnName)
        {
            if (!_prefabs.TryGetValue(mapId, out var prefab))
            {
                string keys = string.Join(",", _prefabs.Keys);
                int n = mapPrefabs == null ? -1 : mapPrefabs.Length;
                Debug.LogError("Không tìm thấy map " + mapId + ". Có " + _prefabs.Count + " map: [" + keys + "], mapPrefabs=" + n);
                return;
            }

            if (_instance != null) Destroy(_instance.gameObject);
            _instance = Instantiate(prefab, transform.position, Quaternion.identity, transform);
            Current = _instance.Data;

            var spawn = Current.FindSpawn(spawnName);
            if (player != null && spawn != null) player.position = CellCenter(spawn.x, spawn.y);

            _portalCooldown = 0.3f;
            OnMapLoaded?.Invoke(Current);
        }

        // ---------- Toạ độ: 1 ô = 1 unit, ô (x,row) có tâm tại (x+0.5, height-row-0.5)
        public Vector3 CellCenter(int x, int row) =>
            transform.position + new Vector3(x + 0.5f, Current.height - row - 0.5f, 0f);

        public Vector2Int WorldToCell(Vector3 world)
        {
            var local = world - transform.position;
            if (Current == null) return new Vector2Int(-1, -1);
            return new Vector2Int(Mathf.FloorToInt(local.x), Current.height - 1 - Mathf.FloorToInt(local.y));
        }

        public bool IsBlocked(Vector3 world)
        {
            var c = WorldToCell(world);
            return Current == null || Current.IsBlocked(c.x, c.y);
        }

        public bool IsWater(Vector3 world)
        {
            var c = WorldToCell(world);
            return Current != null && Current.IsWater(c.x, c.y);
        }

        private void Update()
        {
            if (player == null || Current == null) return;
            if (_portalCooldown > 0f) { _portalCooldown -= Time.deltaTime; return; }

            var c = WorldToCell(player.position);
            foreach (var p in Current.portals)
            {
                if (!p.Contains(c.x, c.y) || string.IsNullOrEmpty(p.target)) continue;
                Load(p.target, p.spawn);
                return;
            }
        }
    }
}
