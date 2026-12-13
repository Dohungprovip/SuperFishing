using System;
using System.Collections.Generic;

namespace FishingGame.World
{
    [Serializable]
    public class MapData
    {
        public string id;
        public string name;
        public int width;
        public int height;
        public int tileSize = 16;
        public string[] sheets;
        public int[] sheetColumns;
        public MapLayer[] layers;
        public int[] collision;
        public int[] water;
        public MapPortal[] portals;
        public MapSpawn[] spawns;
        public MapObject[] objects;

        public int Index(int x, int row) => row * width + x;
        public bool InBounds(int x, int row) => x >= 0 && row >= 0 && x < width && row < height;
        public bool IsBlocked(int x, int row) => !InBounds(x, row) || collision[Index(x, row)] != 0;
        public bool IsWater(int x, int row) => InBounds(x, row) && water[Index(x, row)] != 0;

        public MapSpawn FindSpawn(string name)
        {
            foreach (var s in spawns) if (s.name == name) return s;
            return spawns.Length > 0 ? spawns[0] : null;
        }
    }

    [Serializable]
    public class MapLayer
    {
        public string name;
        public int[] tiles;
    }

    [Serializable]
    public class MapPortal
    {
        public int x, y, w, h;
        public string target;
        public string spawn;

        public bool Contains(int cx, int row) => cx >= x && cx < x + w && row >= y && row < y + h;
    }

    [Serializable]
    public class MapSpawn
    {
        public string name;
        public int x, y;
    }

    [Serializable]
    public class MapObject
    {
        public string prefab;
        public int x, y, w, h;
    }
}
