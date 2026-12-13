#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FishingGame.Core;
using FishingGame.Data;
using FishingGame.Equipment;
using FishingGame.Events;
using FishingGame.Fishing;
using FishingGame.Inventory;
using FishingGame.Stats;
using FishingGame.UI;
using FishingGame.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace FishingGame.EditorTools
{
    /// <summary>
    /// Dựng toàn bộ game từ dữ liệu xuất bởi Tools/MapBuilder:
    ///  - cắt tileset thành sprite + Tile asset (chỉ những ô map dùng)
    ///  - prefab cây/bụi (Prefabs/World/Objects) và prefab map (Prefabs/World/Maps)
    ///  - dữ liệu cá, đồ câu, sự kiện mẫu
    ///  - scene Scenes/Game.unity đã nối sẵn mọi thứ
    /// Menu: FishingGame > ...  Dòng lệnh: -executeMethod FishingGame.EditorTools.GameBuilder.CommandLineBuild
    /// </summary>
    public static class GameBuilder
    {
        const string Root = "Assets/_Project";
        const string Tilesets = Root + "/Art/Tilesets";
        const string TilesDir = Root + "/Art/Tiles";
        const string ObjSprites = Root + "/Art/Sprites/World";
        const string MapsJson = Root + "/Data/Maps";
        const string ObjPrefabs = Root + "/Prefabs/World/Objects";
        const string MapPrefabs = Root + "/Prefabs/World/Maps";
        const string ScenePath = Root + "/Scenes/Game.unity";
        const string Character = "ngu_dan";
        const int TS = 16;

        // ------------------------------------------------------------------ menu
        [MenuItem("FishingGame/1. Import TMP Essentials")]
        public static void ImportTMP()
        {
            if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset")) { Debug.Log("[GameBuilder] TMP Essentials đã có"); return; }
            AssetDatabase.ImportPackage("Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage", false);
            AssetDatabase.Refresh();
            Debug.Log("[GameBuilder] Đã import TMP Essentials");
        }

        /// <summary>true = dựng lại prefab map từ JSON (mất chỉnh sửa tay). false = giữ prefab map đã có.</summary>
        static bool _forceMaps;

        [MenuItem("FishingGame/2. Build Everything (giữ map đã sửa tay)")]
        public static void BuildEverything() { _forceMaps = false; Build(); }

        [MenuItem("FishingGame/2b. Dựng lại TẤT CẢ map từ JSON (mất chỉnh sửa tay)")]
        public static void RebuildMapsFromJson()
        {
            if (!EditorUtility.DisplayDialog("Dựng lại map", "Tất cả chỉnh sửa tay trong prefab map sẽ bị ghi đè. Tiếp tục?", "Dựng lại", "Huỷ")) return;
            _forceMaps = true; Build();
        }

        public static void CommandLineRebuildMaps() { _forceMaps = true; Build(); }

        static void Build()
        {
            var maps = LoadMaps();
            ImportTilesets(maps);
            ImportSprites();
            var tiles = BuildTiles(maps);
            BuildPalettes(maps, tiles);
            var objPrefabs = BuildObjectPrefabs();
            BuildPropPrefabs();
            var mapPrefabs = BuildMapPrefabs(maps, tiles, objPrefabs);
            SetupPierreShop();
            RefreshMapTiles();
            var data = BuildData();
            BuildScene(mapPrefabs, data);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameBuilder] Xong: prefab map, prefab cây, scene Game.unity");
        }

        [MenuItem("FishingGame/3. Build Windows (.exe)")]
        public static void BuildWindows()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "Fishing Game";
            PlayerSettings.companyName = "School Project";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Windows/FishingGame.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            Debug.Log($"[GameBuilder] Build: {report.summary.result}, {report.summary.totalErrors} lỗi");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        public static void CommandLineBuild()
        {
            BuildEverything();
            BuildWindows();
        }

        /// <summary>Chụp ảnh từng prefab map (đã dựng trong Unity) ra Logs/Shots để kiểm tra.</summary>
        [MenuItem("FishingGame/4. Chụp ảnh các map")]
        public static void CaptureMaps()
        {
            Directory.CreateDirectory("Logs/Shots");
            EditorSceneManager.OpenScene(Root + "/Scenes/Game.unity");   // không tạo được scene phụ khi đang ở scene chưa lưu
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            foreach (var path in Directory.GetFiles(MapPrefabs, "*.prefab"))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\', '/'));
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var data = inst.GetComponent<MapView>().Data;
                var camGo = new GameObject("ShotCam");
                SceneManager.MoveGameObjectToScene(camGo, scene);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = data.height * 0.5f;
                cam.transform.position = new Vector3(data.width * 0.5f, data.height * 0.5f, -10);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.transparencySortMode = TransparencySortMode.CustomAxis;
                cam.transparencySortAxis = new Vector3(0, 1, 0);
                int w = data.width * 16, h = data.height * 16;
                cam.aspect = (float)w / h;
                var rt = new RenderTexture(w, h, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes($"Logs/Shots/{data.id}.png", tex.EncodeToPNG());
                RenderTexture.active = null;
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(inst);
            }
            EditorSceneManager.CloseScene(scene, true);
            Debug.Log("[GameBuilder] Đã chụp ảnh map vào Logs/Shots");
        }

        public static void CheckScene()
        {
            EditorSceneManager.OpenScene(Root + "/Scenes/Game.unity");
            var mm = Object.FindObjectOfType<MapManager>();
            var so = new SerializedObject(mm);
            var arr = so.FindProperty("mapPrefabs");
            Debug.Log("[Check] mapPrefabs=" + arr.arraySize);
            for (int i = 0; i < arr.arraySize; i++)
            {
                var v = arr.GetArrayElementAtIndex(i).objectReferenceValue as MapView;
                Debug.Log("[Check] " + i + " " + (v == null ? "NULL" : v.Id));
            }
        }

        public static void CommandLineBuildAndCapture()
        {
            BuildEverything();
            CaptureMaps();
            BuildWindows();
        }

        // ------------------------------------------------------------------ dữ liệu map
        class MapEntry { public TextAsset file; public MapData data; }

        static List<MapEntry> LoadMaps()
        {
            var list = new List<MapEntry>();
            foreach (var guid in AssetDatabase.FindAssets("t:TextAsset", new[] { MapsJson }))
            {
                var file = AssetDatabase.LoadAssetAtPath<TextAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (file == null || !AssetDatabase.GetAssetPath(file).EndsWith(".json")) continue;
                list.Add(new MapEntry { file = file, data = JsonUtility.FromJson<MapData>(file.text) });
            }
            return list;
        }

        static string SheetPath(string sheet) => $"{Tilesets}/{sheet}.png";
        static string TileName(string sheet, int index) => $"{sheet}_{index}";

        static (int w, int h) PngSize(string path)
        {
            var b = File.ReadAllBytes(path);
            int Read(int o) => (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3];
            return (Read(16), Read(20));
        }

        static TextureImporter PixelImporter(string path, SpriteImportMode mode)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = mode;
            imp.spritePixelsPerUnit = TS;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.maxTextureSize = 4096;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.wrapMode = TextureWrapMode.Clamp;
            return imp;
        }

        /// <summary>Cắt mỗi tileset thành sprite 16x16, chỉ những ô các map đang dùng.</summary>
        static void ImportTilesets(List<MapEntry> maps)
        {
            var first = maps[0].data;
            for (int s = 0; s < first.sheets.Length; s++)
            {
                string sheet = first.sheets[s];
                int cols = first.sheetColumns[s];
                var used = new SortedSet<int>();
                foreach (var m in maps)
                    foreach (var layer in m.data.layers)
                        foreach (int id in layer.tiles)
                            if (id >= 0 && id / 10000 == s) used.Add(id % 10000);

                string path = SheetPath(sheet);
                // cắt MỌI ô không trống của sheet để có đủ tile trong Tile Palette (tự sửa map)
                var tex = new Texture2D(2, 2);
                tex.LoadImage(File.ReadAllBytes(path));
                int rows = tex.height / TS;
                var px = tex.GetPixels32();
                for (int i = 0; i < cols * rows; i++)
                {
                    int x0 = i % cols * TS, y0 = tex.height - (i / cols + 1) * TS;
                    bool any = false;
                    for (int y = 0; y < TS && !any; y++)
                        for (int x = 0; x < TS; x++)
                            if (px[(y0 + y) * tex.width + x0 + x].a > 8) { any = true; break; }
                    if (any) used.Add(i);
                }
                Object.DestroyImmediate(tex);
                var (_, texH) = PngSize(path);
                var imp = PixelImporter(path, SpriteImportMode.Multiple);
#pragma warning disable 618
                imp.spritesheet = used.Select(i => new SpriteMetaData
                {
                    name = TileName(sheet, i),
                    rect = new Rect(i % cols * TS, texH - (i / cols + 1) * TS, TS, TS),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                }).ToArray();
#pragma warning restore 618
                imp.SaveAndReimport();
                StableSpriteIds(imp);
            }
        }

        // Cách cắt bằng imp.spritesheet để ID = 0 cho ô mới, mỗi máy tự sinh một ID khác
        // -> clone về thì Tile trỏ vào sprite không tồn tại (palette/map trống). Gán ID cố định theo tên ô.
        static void StableSpriteIds(TextureImporter imp)
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var data = factory.GetSpriteEditorDataProviderFromObject(imp);
            data.InitSpriteEditorDataProvider();
            var names = data.GetDataProvider<ISpriteNameFileIdDataProvider>();
            var rects = data.GetSpriteRects();
            using (var md5 = System.Security.Cryptography.MD5.Create())
                foreach (var r in rects)
                {
                    var hash = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes("tile/" + r.name));
                    r.spriteID = new GUID(System.BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant());
                }
            data.SetSpriteRects(rects);
            names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToArray());
            data.Apply();
            imp.SaveAndReimport();
        }

        const string PropSprites = Root + "/Art/Sprites/Props";
        const string PropPrefabs = Root + "/Prefabs/Props";

        /// <summary>Vật thể cắt nguyên khối (nhà, cây, đá...) -> sprite pivot góc dưới-trái + prefab, để kéo thả đặt lên map.</summary>
        static void BuildPropPrefabs()
        {
            if (!Directory.Exists(PropSprites)) return;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var path in Directory.GetFiles(PropSprites, "*.png", SearchOption.AllDirectories))
                {
                    var imp = PixelImporter(path.Replace('\\', '/'), SpriteImportMode.Single);
                    var st = new TextureImporterSettings();
                    imp.ReadTextureSettings(st);
                    st.spriteAlignment = (int)SpriteAlignment.Custom;
                    imp.SetTextureSettings(st);
                    imp.spritePivot = new Vector2(0f, 0f);
                    imp.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();

            foreach (var path in Directory.GetFiles(PropSprites, "*.png", SearchOption.AllDirectories))
            {
                string p = path.Replace('\\', '/');
                string sheet =Path.GetFileName(Path.GetDirectoryName(p));
                string name = Path.GetFileNameWithoutExtension(p);
                string dir = $"{PropPrefabs}/{sheet}";
                Directory.CreateDirectory(dir);
                var go = new GameObject(name);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                sr.spriteSortPoint = SpriteSortPoint.Pivot;
                PrefabUtility.SaveAsPrefabAsset(go, $"{dir}/{name}.prefab");
                Object.DestroyImmediate(go);
            }
        }

        [MenuItem("FishingGame/6. Chỗ lấy nhà / cây / đá để đặt (Prefabs/Props)")]
        public static void ShowProps()
        {
            var o = AssetDatabase.LoadAssetAtPath<Object>(PropPrefabs);
            if (o == null) { Debug.LogError("Chưa có Prefabs/Props, chạy 2. Build Everything"); return; }
            Selection.activeObject = o;
            EditorGUIUtility.PingObject(o);
        }

        static void ImportSprites()
        {
            // cây/bụi: pivot ở đáy giữa để sắp xếp theo gốc cây
            foreach (var path in Directory.GetFiles(ObjSprites, "*.png"))
            {
                var imp = PixelImporter(path.Replace('\\', '/'), SpriteImportMode.Single);
                var st = new TextureImporterSettings();
                imp.ReadTextureSettings(st);
                st.spriteAlignment = (int)SpriteAlignment.Custom;
                imp.SetTextureSettings(st);
                imp.spritePivot = new Vector2(0.5f, 0f);
                imp.SaveAndReimport();
            }

            // nhân vật: sheet đi bộ 4x4 ô 24x40 (hàng: xuống, phải, lên, trái)
            foreach (var path in Directory.GetFiles(Root + "/Art/Sprites/Characters/x1", "*_walk.png"))
            {
                string p = path.Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(p);
                var imp = PixelImporter(p, SpriteImportMode.Multiple);
                var metas = new List<SpriteMetaData>();
                for (int row = 0; row < 4; row++)
                    for (int col = 0; col < 4; col++)
                        metas.Add(new SpriteMetaData
                        {
                            name = $"{name}_{row * 4 + col}",
                            rect = new Rect(col * 24, 160 - (row + 1) * 40, 24, 40),
                            alignment = (int)SpriteAlignment.Custom,
                            pivot = new Vector2(0.5f, 2f / 40f)
                        });
#pragma warning disable 618
                imp.spritesheet = metas.ToArray();
#pragma warning restore 618
                imp.SaveAndReimport();
            }

            // nhân vật: sheet câu cá 9 cột x 2 hàng, ô 48x48 (hàng 1 quay phải, hàng 2 quay trái)
            foreach (var path in Directory.GetFiles(Root + "/Art/Sprites/Characters/x1", "*_fishing.png"))
            {
                string p = path.Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(p);
                var imp = PixelImporter(p, SpriteImportMode.Multiple);
                var metas = new List<SpriteMetaData>();
                for (int row = 0; row < 2; row++)
                    for (int col = 0; col < 9; col++)
                        metas.Add(new SpriteMetaData
                        {
                            name = $"{name}_{row * 9 + col}",
                            rect = new Rect(col * 48, 96 - (row + 1) * 48, 48, 48),
                            alignment = (int)SpriteAlignment.Custom,
                            pivot = new Vector2(0.5f, 3f / 48f)
                        });
#pragma warning disable 618
                imp.spritesheet = metas.ToArray();
#pragma warning restore 618
                imp.SaveAndReimport();
            }

            foreach (var path in Directory.GetFiles(Root + "/Art/Sprites/Fish", "*.png"))
                PixelImporter(path.Replace('\\', '/'), SpriteImportMode.Single).SaveAndReimport();
            foreach (var dir in new[] { "Items", "Equipment" })
                foreach (var path in Directory.GetFiles(Root + "/Art/Sprites/" + dir, "*.png"))
                    PixelImporter(path.Replace('\\', '/'), SpriteImportMode.Single).SaveAndReimport();

            foreach (var path in Directory.GetFiles(Root + "/Art/Menu", "*.png"))
                PixelImporter(path.Replace('\\', '/'), SpriteImportMode.Single).SaveAndReimport();

            // UI pixel-art: 1 pixel ảnh = 3 đơn vị canvas, có viền 9-slice
            var borders = new Dictionary<string, int>
            {
                ["panel_parchment"] = 10, ["panel_dark"] = 6, ["button"] = 6,
                ["track_frame"] = 6, ["catch_bar"] = 4, ["progress_frame"] = 3,
                ["water_gradient"] = 0, ["divider"] = 0,
            };
            foreach (var kv in borders)
            {
                string p = $"{Root}/Art/UI/{kv.Key}.png";
                if (!File.Exists(p)) continue;
                var imp = PixelImporter(p, SpriteImportMode.Single);
                imp.spritePixelsPerUnit = 100f / 3f;
                imp.spriteBorder = new Vector4(kv.Value, kv.Value, kv.Value, kv.Value);
                imp.SaveAndReimport();
            }
            PixelImporter(Root + "/Art/UI/white.png", SpriteImportMode.Single).SaveAndReimport();
        }

        static Dictionary<int, Tile> BuildTiles(List<MapEntry> maps)
        {
            var first = maps[0].data;
            var result = new Dictionary<int, Tile>();
            AssetDatabase.StartAssetEditing();
            try
            {
                for (int s = 0; s < first.sheets.Length; s++)
                {
                    string sheet = first.sheets[s];
                    string dir = $"{TilesDir}/{sheet}";
                    Directory.CreateDirectory(dir);
                    var sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath(sheet)).OfType<Sprite>()
                        .ToDictionary(sp => sp.name);
                    foreach (var kv in sprites)
                    {
                        int index = int.Parse(kv.Key.Substring(sheet.Length + 1));
                        string path = $"{dir}/{kv.Key}.asset";
                        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                        if (tile == null)
                        {
                            tile = ScriptableObject.CreateInstance<Tile>();
                            tile.sprite = kv.Value;
                            tile.colliderType = Tile.ColliderType.None;
                            AssetDatabase.CreateAsset(tile, path);
                        }
                        else
                        {
                            tile.sprite = kv.Value;
                            EditorUtility.SetDirty(tile);
                        }
                        result[s * 10000 + index] = tile;
                    }
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.SaveAssets();
            // nạp lại sau StopAssetEditing để có tham chiếu ổn định
            var stable = new Dictionary<int, Tile>();
            foreach (var kv in result)
                stable[kv.Key] = AssetDatabase.LoadAssetAtPath<Tile>(AssetDatabase.GetAssetPath(kv.Value)) ?? kv.Value;
            return stable;
        }

        // ------------------------------------------------------------------ prefab
        static Dictionary<string, GameObject> BuildObjectPrefabs()
        {
            Directory.CreateDirectory(ObjPrefabs);
            var result = new Dictionary<string, GameObject>();
            foreach (var path in Directory.GetFiles(ObjSprites, "*.png"))
            {
                string p = path.Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(p);
                var go = new GameObject(name);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                sr.spriteSortPoint = SpriteSortPoint.Pivot;
                result[name] = PrefabUtility.SaveAsPrefabAsset(go, $"{ObjPrefabs}/{name}.prefab");
                Object.DestroyImmediate(go);
            }
            return result;
        }

        static Tilemap MarkerTilemap(Transform parent, string name, int order, TileBase tile, int[] flags, MapData m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tm = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = order;
            var pos = new List<Vector3Int>();
            var arr = new List<TileBase>();
            for (int i = 0; i < flags.Length; i++)
            {
                if (flags[i] == 0) continue;
                pos.Add(new Vector3Int(i % m.width, m.height - 1 - i / m.width, 0));
                arr.Add(tile);
            }
            tm.SetTiles(pos.ToArray(), arr.ToArray());
            return tm;
        }

        static Tile MakeMarker(string file, Color color)
        {
            string path = $"{TilesDir}/{file}.asset";
            var t = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (t == null) { t = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(t, path); }
            var sp = White;
            t.sprite = sp; t.color = color;
            float k = sp != null ? 1f / sp.bounds.size.x : 1f;   // phủ đúng 1 ô
            t.transform = Matrix4x4.Scale(new Vector3(k, k, 1));
            EditorUtility.SetDirty(t);
            return t;
        }
        static Tile CollisionMarker => MakeMarker("Marker_Collision", new Color(1f, 0.15f, 0.15f, 0.30f));
        static Tile WaterMarker => MakeMarker("Marker_Water", new Color(0.2f, 0.5f, 1f, 0.30f));

        static readonly (string name, int order)[] Layers =
            { ("Ground", -30), ("Ground2", -20), ("Decor", -10), ("Front", 20) };

        const string PalettesDir = Root + "/Art/Palettes";

        /// <summary>Tạo Tile Palette cho từng sheet (đúng bố cục ảnh gốc) + palette dấu Va chạm/Nước.</summary>
        static void BuildPalettes(List<MapEntry> maps, Dictionary<int, Tile> tiles)
        {
            Directory.CreateDirectory(PalettesDir);
            var first = maps[0].data;
            for (int s = 0; s < first.sheets.Length; s++)
            {
                int cols = first.sheetColumns[s], rows = 0;
                var cells = new List<(Vector3Int, TileBase)>();
                foreach (var kv in tiles)
                    if (kv.Key / 10000 == s) rows = Mathf.Max(rows, kv.Key % 10000 / cols + 1);
                foreach (var kv in tiles)
                    if (kv.Key / 10000 == s)
                    {
                        int i = kv.Key % 10000;
                        cells.Add((new Vector3Int(i % cols, rows - 1 - i / cols, 0), kv.Value));
                    }
                MakePalette("Palette_" + first.sheets[s], cells);
            }
            MakePalette("Palette_Collision_Water", new List<(Vector3Int, TileBase)>
            {
                (new Vector3Int(0, 0, 0), CollisionMarker), (new Vector3Int(1, 0, 0), WaterMarker),
            });
        }

        static void MakePalette(string name, List<(Vector3Int, TileBase)> cells)
        {
            string path = $"{PalettesDir}/{name}.prefab";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var root = new GameObject(name);
            root.AddComponent<Grid>().cellSize = Vector3.one;
            var tmGo = new GameObject("Layer1");
            tmGo.transform.SetParent(root.transform, false);
            var tm = tmGo.AddComponent<Tilemap>();
            tmGo.AddComponent<TilemapRenderer>();
            tm.SetTiles(cells.Select(c => c.Item1).ToArray(), cells.Select(c => c.Item2).ToArray());
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            // dấu hiệu để Unity nhận prefab này là một Tile Palette
            var gp = ScriptableObject.CreateInstance<GridPalette>();
            gp.name = "Palette Settings";
            gp.cellSizing = GridPalette.CellSizing.Automatic;
            AssetDatabase.AddObjectToAsset(gp, saved);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("FishingGame/Sửa map/Tiệm Pierre's (pierre_shop)")] static void E9() => EditMap("pierre_shop");

        const string ShopArt = Root + "/Art/Shop";

        /// <summary>
        /// Tiệm Pierre's: cửa vào ở làng + nền trong tiệm + quầy + NPC. Chỉ thêm phần còn thiếu,
        /// không đụng tới những gì đã sửa tay trong map.
        /// </summary>
        static void SetupPierreShop()
        {
            var arts = new (string name, Vector2 pivot)[]
                { ("interior", Vector2.zero), ("counter", Vector2.zero), ("pierre", new Vector2(0.5f, 0f)), ("portrait", new Vector2(0.5f, 0.5f)) };
            foreach (var (name, pivot) in arts)
            {
                var imp = PixelImporter($"{ShopArt}/{name}.png", SpriteImportMode.Single);
                var st = new TextureImporterSettings();
                imp.ReadTextureSettings(st);
                st.spriteAlignment = (int)SpriteAlignment.Custom;
                imp.SetTextureSettings(st);
                imp.spritePivot = pivot;
                imp.SaveAndReimport();
            }
            Sprite Art(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ShopArt}/{n}.png");

            // --- cửa tiệm ở Làng Chài (ô cột 36-37, hàng 24 = hai cánh cửa kính)
            string villagePath = $"{MapPrefabs}/Map_lang.prefab";
            var village = PrefabUtility.LoadPrefabContents(villagePath);
            var view = village.GetComponent<MapView>();
            if (view.GetComponentsInChildren<MapPortalZone>(true).All(z => z.target != "pierre_shop"))
            {
                int h = view.Data.height;
                var door = new GameObject("Portal_pierre_shop");
                door.transform.SetParent(village.transform.Find("Portals"), false);
                door.transform.localPosition = new Vector3(36, h - 24 - 1, 0);
                var zone = door.AddComponent<MapPortalZone>();
                zone.target = "pierre_shop"; zone.spawn = "door"; zone.size = new Vector2Int(2, 1);

                var spawn = new GameObject("pierre_door");
                spawn.transform.SetParent(village.transform.Find("Spawns"), false);
                spawn.transform.localPosition = new Vector3(37 + 0.5f, h - 25 - 0.5f, 0);

                var collision = village.transform.Find("Collision").GetComponent<Tilemap>();
                foreach (int col in new[] { 36, 37 })
                    foreach (int row in new[] { 24, 25 })
                        collision.SetTile(new Vector3Int(col, h - 1 - row, 0), null);
                PrefabUtility.SaveAsPrefabAsset(village, villagePath);
            }
            PrefabUtility.UnloadPrefabContents(village);

            // --- trong tiệm
            string shopPath = $"{MapPrefabs}/Map_pierre_shop.prefab";
            var shop = PrefabUtility.LoadPrefabContents(shopPath);
            if (shop.transform.Find("Room") == null)
            {
                SpriteRenderer Add(string name, string art, Vector3 pos, int order)
                {
                    var go = new GameObject(name);
                    go.transform.SetParent(shop.transform, false);
                    go.transform.localPosition = pos;
                    var r = go.AddComponent<SpriteRenderer>();
                    r.sprite = Art(art);
                    r.sortingOrder = order;
                    r.spriteSortPoint = SpriteSortPoint.Pivot;
                    return r;
                }
                Add("Room", "interior", Vector3.zero, -30);
                // quầy và Pierre cùng lớp với người chơi: xếp trước/sau theo trục Y
                Add("Counter", "counter", new Vector3(42f / 16f, 15f - 92f / 16f, 0), 0);
                Add("Pierre", "pierre", new Vector3(57f / 16f, 15f - 72f / 16f, 0), 0).gameObject.AddComponent<ShopKeeper>();
                PrefabUtility.SaveAsPrefabAsset(shop, shopPath);
            }
            PrefabUtility.UnloadPrefabContents(shop);
        }

        /// <summary>
        /// Tilemap lưu sẵn sprite của từng ô. Map sửa tay trên máy khác có thể còn giữ ID cũ
        /// (ô hiện đen), nên làm mới lại từ Tile asset; ô đã vẽ không đổi.
        /// </summary>
        static void RefreshMapTiles()
        {
            foreach (var file in Directory.GetFiles(MapPrefabs, "*.prefab"))
            {
                string path = file.Replace('\\', '/');
                var root = PrefabUtility.LoadPrefabContents(path);
                foreach (var tm in root.GetComponentsInChildren<Tilemap>(true)) tm.RefreshAllTiles();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("FishingGame/5. Mở Tile Palette (vẽ map)")]
        public static void OpenTilePalette() => EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");

        static void EditMap(string id)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"{MapPrefabs}/Map_{id}.prefab");
            if (go == null) { Debug.LogError("Chưa có prefab map " + id + ", chạy 2. Build Everything"); return; }
            AssetDatabase.OpenAsset(go);
            OpenTilePalette();
        }
        [MenuItem("FishingGame/Sửa map/Làng Chài (lang)")] static void E1() => EditMap("lang");
        [MenuItem("FishingGame/Sửa map/Đường Ven Rừng (duong_noi)")] static void E2() => EditMap("duong_noi");
        [MenuItem("FishingGame/Sửa map/Lối Rừng Thông (loi_di_a)")] static void E3() => EditMap("loi_di_a");
        [MenuItem("FishingGame/Sửa map/Lối Đồi Cát (loi_di_b)")] static void E4() => EditMap("loi_di_b");
        [MenuItem("FishingGame/Sửa map/Bãi Biển Chính (bai_bien_1)")] static void E5() => EditMap("bai_bien_1");
        [MenuItem("FishingGame/Sửa map/Vịnh Dừa (bai_bien_2)")] static void E6() => EditMap("bai_bien_2");
        [MenuItem("FishingGame/Sửa map/Bến Thuyền (bai_bien_3)")] static void E7() => EditMap("bai_bien_3");
        [MenuItem("FishingGame/Sửa map/Mỏm Đá (bai_bien_4)")] static void E8() => EditMap("bai_bien_4");

        static List<MapView> BuildMapPrefabs(List<MapEntry> maps, Dictionary<int, Tile> tiles,
                                            Dictionary<string, GameObject> objects)
        {
            Directory.CreateDirectory(MapPrefabs);
            var result = new List<MapView>();
            foreach (var entry in maps)
            {
                var m = entry.data;
                string prefabPath = $"{MapPrefabs}/Map_{m.id}.prefab";
                var old = File.Exists(prefabPath) ? AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) : null;
                var oldView = old != null ? old.GetComponent<MapView>() : null;
                if (!_forceMaps && oldView != null && !string.IsNullOrEmpty(oldView.Id))
                {
                    result.Add(oldView);   // giữ nguyên bản đã sửa tay
                    continue;
                }
                var root = new GameObject("Map_" + m.id);
                root.AddComponent<Grid>().cellSize = Vector3.one;
                var view = root.AddComponent<MapView>();

                for (int l = 0; l < Layers.Length && l < m.layers.Length; l++)
                {
                    var go = new GameObject(Layers[l].name);
                    go.transform.SetParent(root.transform, false);
                    var tm = go.AddComponent<Tilemap>();
                    go.AddComponent<TilemapRenderer>().sortingOrder = Layers[l].order;
                    var ids = m.layers[l].tiles;
                    var pos = new List<Vector3Int>();
                    var arr = new List<TileBase>();
                    for (int i = 0; i < ids.Length; i++)
                    {
                        if (ids[i] < 0 || !tiles.TryGetValue(ids[i], out var t)) continue;
                        pos.Add(new Vector3Int(i % m.width, m.height - 1 - i / m.width, 0));
                        arr.Add(t);
                    }
                    tm.SetTiles(pos.ToArray(), arr.ToArray());
                    tm.CompressBounds();
                }

                var objRoot = new GameObject("Objects");
                objRoot.transform.SetParent(root.transform, false);
                if (m.objects != null)
                    foreach (var o in m.objects)
                    {
                        if (!objects.TryGetValue(o.prefab, out var prefab)) continue;
                        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, objRoot.transform);
                        // gốc cây (đáy giữa khung) trong toạ độ map: hàng 0 ở trên cùng
                        inst.transform.localPosition = new Vector3(o.x + o.w * 0.5f, m.height - (o.y + o.h), 0f);
                    }

                // --- lớp va chạm / nước (tilemap đánh dấu, sửa tay được)
                var colTm = MarkerTilemap(root.transform, "Collision", 50, CollisionMarker, m.collision, m);
                var watTm = MarkerTilemap(root.transform, "Water", 49, WaterMarker, m.water, m);

                // --- cổng chuyển map + điểm xuất hiện
                var portalsRoot = new GameObject("Portals").transform;
                portalsRoot.SetParent(root.transform, false);
                if (m.portals != null)
                    foreach (var p in m.portals)
                    {
                        var g = new GameObject("Portal_" + p.target);
                        g.transform.SetParent(portalsRoot, false);
                        g.transform.localPosition = new Vector3(p.x, m.height - (p.y + p.h), 0);
                        var z = g.AddComponent<MapPortalZone>();
                        z.target = p.target; z.spawn = p.spawn; z.size = new Vector2Int(p.w, p.h);
                    }
                var spawnsRoot = new GameObject("Spawns").transform;
                spawnsRoot.SetParent(root.transform, false);
                if (m.spawns != null)
                    foreach (var sp in m.spawns)
                    {
                        var g = new GameObject(sp.name);
                        g.transform.SetParent(spawnsRoot, false);
                        g.transform.localPosition = new Vector3(sp.x + 0.5f, m.height - sp.y - 0.5f, 0);
                    }
                view.Setup(m.id, m.name, m.width, m.height, colTm, watTm, portalsRoot, spawnsRoot);

                var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Object.DestroyImmediate(root);
                result.Add(saved.GetComponent<MapView>());
            }
            return result;
        }

        // ------------------------------------------------------------------ dữ liệu game mẫu
        class GameData
        {
            public List<FishData> fish = new();
            public List<EquipmentData> equipment = new();
            public List<EquipmentData> shop = new();
            public List<FishingEventData> events = new();
        }

        static readonly string[] FishNames =
        {
            "Cá cơm", "Cá trích", "Cá thu", "Cá ngừ", "Cá hồi", "Cá mòi", "Cá chép", "Cá rô", "Cá trê", "Cá lóc",
            "Cá bơn", "Cá đuối", "Cá mú", "Cá hồng", "Cá chim", "Cá nục", "Cá bống", "Cá kèo", "Cá chạch", "Cá chình",
            "Cá kiếm", "Cá mập con", "Cá nóc", "Cá ngựa", "Cá mặt trăng", "Cá vàng", "Cá rồng", "Cá huyền thoại", "Cá ma", "Cá thần"
        };

        static readonly string[] Sea = { "bai_bien_1", "bai_bien_2", "bai_bien_3", "bai_bien_4" };
        static readonly string[] Fresh = { "lang", "duong_noi", "loi_di_a", "loi_di_b" };

        // 20 loài cá mới (sprite fish_31..50), dựa trên cơ chế cá của Stardew Valley:
        // độ khó 1-100, kiểu bơi (Smooth/Mixed/Dart/Sinker/Floater), độ hiếm, nơi sống, cỡ cá.
        // Cột: tên, mô tả, độ khó, kiểu bơi, độ hiếm, trọng số, giá, nơi sống, Luck tối thiểu, cm tối thiểu/tối đa
        struct NewFish
        {
            public string name, desc; public int diff; public FishMovement move; public Rarity rarity;
            public float weight; public int price; public string[] home; public float minLuck; public int minCm, maxCm;
        }

        static NewFish NF(string name, string desc, int diff, FishMovement move, Rarity rarity, float weight, int price,
                          string[] home, float minLuck, int minCm, int maxCm) =>
            new() { name = name, desc = desc, diff = diff, move = move, rarity = rarity, weight = weight, price = price,
                    home = home, minLuck = minLuck, minCm = minCm, maxCm = maxCm };

        static readonly NewFish[] NewFishes =
        {
            NF("Cá nóc vàng", "Phồng lên như quả bóng khi bị dọa. Hay đứng im rồi lao vọt rất nhanh.", 80, FishMovement.Dart, Rarity.Rare, 3, 200, Sea, 0f, 12, 45),
            NF("Bạch tuộc", "Tám cái vòi trơn tuột, khó giữ trong thanh câu.", 95, FishMovement.Mixed, Rarity.Rare, 2, 150, Sea, 0f, 30, 110),
            NF("Cá ma xanh", "Trong mờ mờ, thường nấp ở nước tĩnh. Bơi lờ đờ nhưng hay đổi hướng.", 50, FishMovement.Mixed, Rarity.Uncommon, 6, 120, Fresh, 0f, 20, 70),
            NF("Lươn vàng", "Dài và trơn, bơi uốn lượn đều đặn nên rất dễ đoán.", 70, FishMovement.Smooth, Rarity.Uncommon, 7, 85, Sea, 0f, 40, 120),
            NF("Mực nang", "Hay lặn xuống đáy khi bị kéo.", 75, FishMovement.Sinker, Rarity.Uncommon, 7, 80, Sea, 0f, 15, 60),
            NF("Mực nửa đêm", "Phát sáng nhẹ trong nước sâu. Chỉ cắn câu khi có chút may mắn.", 55, FishMovement.Sinker, Rarity.Rare, 3, 100, Sea, 0.3f, 20, 55),
            NF("Cá hồi hư không", "Màu tím sẫm như bóng tối. Ít khi nổi lên mặt nước.", 80, FishMovement.Mixed, Rarity.Rare, 2, 150, Fresh, 0.3f, 30, 85),
            NF("Cá bơn trắng", "Nằm dẹp dưới đáy, bơi chậm. Món ăn quen thuộc của dân biển.", 50, FishMovement.Sinker, Rarity.Common, 14, 80, Sea, 0f, 25, 90),
            NF("Lươn dung nham", "Sống ở nơi nước nóng ran. Bơi mượt nhưng rất nhanh, kéo cực mệt.", 90, FishMovement.Smooth, Rarity.Legendary, 1, 700, Sea, 0.6f, 60, 160),
            NF("Cá cát", "Màu cát, lẫn vào đáy biển. Hay lao ngang bất ngờ.", 65, FishMovement.Dart, Rarity.Uncommon, 7, 75, Sea, 0f, 15, 50),
            NF("Cá vược miệng rộng", "Cá nước ngọt phổ biến, bơi thất thường nhưng không quá nhanh.", 50, FishMovement.Mixed, Rarity.Common, 14, 100, Fresh, 0f, 25, 80),
            NF("Cá đá", "Giống hòn đá rêu phủ. Nặng và hay chìm xuống.", 55, FishMovement.Sinker, Rarity.Uncommon, 6, 300, Fresh, 0f, 20, 55),
            NF("Cá bơn đốm", "Có đốm cam trên lưng. Nấp dưới đáy cát.", 50, FishMovement.Sinker, Rarity.Common, 14, 100, Sea, 0f, 20, 60),
            NF("Cá chép tím", "Chỉ hay lên cắn câu vào lúc trời sẩm tối. Bơi đều, nhẹ nhàng.", 55, FishMovement.Smooth, Rarity.Uncommon, 8, 150, Fresh, 0f, 30, 75),
            NF("Cá cần câu", "Huyền thoại nước ngọt, treo một chiếc đèn nhỏ trước đầu. Cực khó tìm.", 85, FishMovement.Smooth, Rarity.Legendary, 1, 900, Fresh, 0.6f, 70, 150),
            NF("Cá đỏ thẫm", "Huyền thoại của biển, đỏ như than hồng. Chạy loạn xạ khắp thanh câu.", 95, FishMovement.Mixed, Rarity.Legendary, 1, 1500, Sea, 0.6f, 55, 120),
            NF("Cá băng", "Chỉ xuất hiện ở vùng nước lạnh nhất. Đứng im rồi lao vọt khó lường.", 100, FishMovement.Dart, Rarity.Legendary, 1, 1000, Fresh, 0.6f, 60, 140),
            NF("Cá đuối điện", "Giật nhẹ khi chạm vào. Hay nổi lên rồi lặn xuống.", 60, FishMovement.Floater, Rarity.Uncommon, 6, 160, Sea, 0f, 40, 140),
            NF("Tôm đồng", "Nhỏ xíu, dễ bắt nhất trong các loài mới.", 25, FishMovement.Smooth, Rarity.Common, 18, 60, Fresh, 0f, 5, 15),
            NF("Cá chép đột biến", "Một con cá chép phát sáng kỳ lạ, rất khỏe nhưng bơi đều.", 80, FishMovement.Smooth, Rarity.Legendary, 1, 1000, Fresh, 0.6f, 50, 110),
        };

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static GameData BuildData()
        {
            var d = new GameData();
            Directory.CreateDirectory(Root + "/Data/Fish");
            Directory.CreateDirectory(Root + "/Data/Equipment");
            Directory.CreateDirectory(Root + "/Data/Events");

            var moves = (FishMovement[])System.Enum.GetValues(typeof(FishMovement));
            for (int i = 0; i < 30; i++)
            {
                var f = Asset<FishData>($"{Root}/Data/Fish/Fish_{i + 1:00}.asset");
                f.id = $"fish_{i + 1:00}";
                f.displayName = FishNames[i];
                f.icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Art/Sprites/Fish/fish_{i + 1:00}.png");
                f.difficulty = Mathf.Clamp(15 + i * 3, 10, 95);
                f.movement = moves[i % moves.Length];
                f.rarity = i < 12 ? Rarity.Common : i < 22 ? Rarity.Uncommon : i < 28 ? Rarity.Rare : Rarity.Legendary;
                f.spawnWeight = f.rarity switch { Rarity.Common => 20, Rarity.Uncommon => 8, Rarity.Rare => 3, _ => 1 };
                f.sellPrice = 10 + i * 8;
                f.habitats = new string[0];
                f.minLuck = 0f;
                f.minLength = 8 + i; f.maxLength = 25 + i * 3;
                EditorUtility.SetDirty(f);
                d.fish.Add(f);
            }
            for (int i = 0; i < NewFishes.Length; i++)
            {
                var n = NewFishes[i];
                int num = 31 + i;
                var f = Asset<FishData>($"{Root}/Data/Fish/Fish_{num:00}.asset");
                f.id = $"fish_{num:00}";
                f.displayName = n.name;
                f.description = n.desc;
                f.icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Art/Sprites/Fish/fish_{num:00}.png");
                f.difficulty = n.diff; f.movement = n.move; f.rarity = n.rarity;
                f.spawnWeight = n.weight; f.sellPrice = n.price;
                f.habitats = n.home; f.minLuck = n.minLuck;
                f.minLength = n.minCm; f.maxLength = n.maxCm;
                EditorUtility.SetDirty(f);
                d.fish.Add(f);
            }

            EquipmentData Equip(string id, string name, EquipmentSlot slot, params StatModifier[] mods) =>
                EquipDesc(id, name, "", slot, mods);
            EquipmentData EquipDesc(string id, string name, string desc, EquipmentSlot slot, params StatModifier[] mods)
            {
                var e = Asset<EquipmentData>($"{Root}/Data/Equipment/Equip_{id}.asset");
                e.id = id; e.displayName = name; e.slot = slot; e.description = desc;
                e.icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Art/Sprites/Items/{id}.png")
                      ?? AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Art/Sprites/Equipment/{id}.png");
                e.modifiers = mods.ToList();
                EditorUtility.SetDirty(e);
                return e;
            }
            d.equipment.Add(Equip("can_tre", "Cần tre", EquipmentSlot.Rod, new StatModifier(StatType.ReelPower, ModifierType.Flat, 0.3f)));
            d.equipment.Add(Equip("day_cuoc", "Dây cước", EquipmentSlot.Line, new StatModifier(StatType.EscapeResist, ModifierType.Flat, 0.15f)));
            d.equipment.Add(Equip("moi_giun", "Mồi giun", EquipmentSlot.Bait, new StatModifier(StatType.CatchRate, ModifierType.Percent, 0.1f)));
            d.equipment.Add(Equip("phao_go", "Phao gỗ", EquipmentSlot.Bobber, new StatModifier(StatType.BarSize, ModifierType.Flat, 0.03f)));
            // 4 lưỡi câu (sprite lấy từ Fish ST): mỗi cái một kiểu hỗ trợ như đồ câu Stardew
            d.equipment.Add(EquipDesc("hook_sat", "Lưỡi sắt có ngạnh", "Ngạnh giữ cá chắc hơn: cá ra khỏi thanh ít bị tụt tiến trình.", EquipmentSlot.Hook,
                new StatModifier(StatType.EscapeResist, ModifierType.Flat, 0.15f), new StatModifier(StatType.BarSize, ModifierType.Flat, 0.02f)));
            d.equipment.Add(EquipDesc("hook_phao", "Lưỡi phao bẫy", "Phao xanh làm cá bơi chậm lại một chút.", EquipmentSlot.Hook,
                new StatModifier(StatType.FishSlow, ModifierType.Flat, 0.12f)));
            d.equipment.Add(EquipDesc("hook_vang", "Móc vàng săn kho báu", "Dễ gặp cá hiếm và cá huyền thoại hơn.", EquipmentSlot.Hook,
                new StatModifier(StatType.Luck, ModifierType.Flat, 0.6f)));
            d.equipment.Add(EquipDesc("hook_moi", "Mồi giả xoay", "Mồi giả lấp lánh: thanh tiến trình đầy nhanh hơn khi cá nằm trong thanh.", EquipmentSlot.Hook,
                new StatModifier(StatType.CatchRate, ModifierType.Percent, 0.2f)));

            // giá + số lần quăng của món có sẵn (mồi giun: 20 lần đầu tiên, gói bán 10 lần)
            void Cost(EquipmentData e, int price, int stack = 0, string desc = null)
            {
                e.price = price; e.startStack = stack;
                if (desc != null) e.description = desc;
                EditorUtility.SetDirty(e);
            }
            Cost(d.equipment[0], 0, 0, "Cần tre đơn giản, đủ dùng cho người mới.");
            Cost(d.equipment[1], 0, 0, "Dây cước mảnh, tạm bền. Chống cá tuột một chút.");
            Cost(d.equipment[2], 15, 20, "Giun đất tươi. Khởi đầu có 20 lần quăng.");
            Cost(d.equipment[3], 0, 0, "Phao gỗ nhỏ, nổi ổn định.");

            // ---- đồ câu bán ở cửa hàng: mỗi loại thêm 3 món (cùng món có sẵn = 4 món)
            // Dây: độ bền (LineStrength) là "máu" của dây khi cá giằng; dây tốt chịu được cá khó hơn.
            EquipmentData Shop(string id, string name, string desc, EquipmentSlot slot, int price, int stack, params StatModifier[] mods)
            {
                var e = EquipDesc(id, name, desc, slot, mods);
                Cost(e, price, stack);
                d.shop.Add(e);
                return e;
            }
            StatModifier M(StatType t, float v, ModifierType mt = ModifierType.Flat) => new(t, mt, v);
            Shop("day_ben", "Dây bện", "Bện nhiều sợi: chịu giằng tốt hơn dây cước.", EquipmentSlot.Line, 120, 0,
                M(StatType.LineStrength, 40f), M(StatType.EscapeResist, 0.1f));
            Shop("day_thep", "Dây thép", "Rất khó đứt nhưng nặng tay, kéo tốn sức hơn.", EquipmentSlot.Line, 300, 0,
                M(StatType.LineStrength, 90f), M(StatType.EnergyDrain, 0.1f, ModifierType.Percent));
            Shop("day_to_vang", "Dây tơ vàng", "Nhẹ, bền và trơn: kéo đỡ tốn sức, ít bị tuột.", EquipmentSlot.Line, 600, 0,
                M(StatType.LineStrength, 60f), M(StatType.EscapeResist, 0.25f), M(StatType.EnergyDrain, -0.1f, ModifierType.Percent));
            Shop("phao_xanh", "Phao xanh", "Phao to hơn, đỡ mỏi tay khi kéo.", EquipmentSlot.Bobber, 100, 0,
                M(StatType.BarSize, 0.05f), M(StatType.EnergyDrain, -0.1f, ModifierType.Percent));
            Shop("phao_tim", "Phao tím", "Phao êm, giúp hồi sức nhanh khi nghỉ giữa các lần kéo.", EquipmentSlot.Bobber, 250, 0,
                M(StatType.BarSize, 0.04f), M(StatType.EnergyRegen, 3f));
            Shop("phao_vang", "Phao vàng", "Phao xịn: thanh dài, kéo nhẹ và hơi may mắn.", EquipmentSlot.Bobber, 550, 0,
                M(StatType.BarSize, 0.07f), M(StatType.Luck, 0.2f), M(StatType.EnergyDrain, -0.15f, ModifierType.Percent));
            Shop("moi_tom", "Mồi tôm", "Cá thích mùi tôm: cắn câu sớm hơn.", EquipmentSlot.Bait, 40, 0,
                M(StatType.BiteSpeed, 0.3f), M(StatType.Luck, 0.1f));
            Shop("moi_com", "Mồi cơm nắm", "Vừa là mồi vừa là bữa phụ: hồi sức nhanh hơn.", EquipmentSlot.Bait, 35, 0,
                M(StatType.EnergyRegen, 3f), M(StatType.CatchRate, 0.05f, ModifierType.Percent));
            Shop("moi_banh_mi", "Mồi bánh mì", "Mồi đắt tiền: cá cắn rất nhanh và dễ bắt.", EquipmentSlot.Bait, 80, 0,
                M(StatType.BiteSpeed, 0.5f), M(StatType.CatchRate, 0.15f, ModifierType.Percent));

            FishingEventData Ev(string id, string title, string desc, bool positive, params EventChoice[] choices)
            {
                var e = Asset<FishingEventData>($"{Root}/Data/Events/Event_{id}.asset");
                e.id = id; e.title = title; e.description = desc; e.isPositive = positive;
                e.weight = 10; e.oncePerRun = true;
                e.choices = choices.ToList();
                EditorUtility.SetDirty(e);
                return e;
            }
            EventChoice C(string text, float progress, params StatModifier[] mods) =>
                new() { text = text, progressDelta = progress, runModifiers = mods.ToList() };

            d.events.Add(Ev("gio_lon", "Gió lớn!", "Một cơn gió mạnh quật dây câu của bạn.", false,
                C("Ghì chặt cần", -0.05f, new StatModifier(StatType.ReelPower, ModifierType.Flat, 0.4f)),
                C("Thả lỏng dây", 0.05f, new StatModifier(StatType.BarGravity, ModifierType.Percent, 0.2f))));
            d.events.Add(Ev("hai_au", "Hải âu sà xuống", "Một con hải âu đang nhìn chằm chằm vào con cá của bạn.", false,
                C("Đuổi nó đi", -0.1f, new StatModifier(StatType.Luck, ModifierType.Flat, 0.3f)),
                C("Kệ nó", 0f, new StatModifier(StatType.CatchRate, ModifierType.Percent, -0.15f))));
            d.events.Add(Ev("nuoc_lang", "Mặt nước phẳng lặng", "Con cá có vẻ mệt rồi.", true,
                C("Kéo nhanh!", 0.15f),
                C("Từ từ, giữ sức", 0.05f, new StatModifier(StatType.FishSlow, ModifierType.Flat, 0.2f))));
            d.events.Add(Ev("dan_ca", "Đàn cá kéo đến", "Cả một đàn cá đang bơi quanh phao câu!", true,
                C("Tập trung vào con này", 0.1f, new StatModifier(StatType.BarSize, ModifierType.Flat, 0.04f)),
                C("Ghi nhớ chỗ này", 0f, new StatModifier(StatType.Luck, ModifierType.Flat, 0.5f))));
            return d;
        }

        // ------------------------------------------------------------------ scene
        static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"Không có field {field} trên {target}"); return; }
            switch (value)
            {
                case Object o: p.objectReferenceValue = o; break;
                case string s: p.stringValue = s; break;
                case float f: p.floatValue = f; break;
                case int i: p.intValue = i; break;
                case System.Collections.IList list:
                    p.arraySize = list.Count;
                    for (int i = 0; i < list.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = (Object)list[i];
                    break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Sprite White => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/UI/white.png");

        static RectTransform UI(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                                Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        static Sprite UiSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Art/UI/{name}.png");

        static Image Sliced(RectTransform rt, string sprite, Color c)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UiSprite(sprite); img.type = Image.Type.Sliced; img.color = c;
            return img;
        }

        static Image Img(RectTransform rt, Color c)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = White; img.color = c;
            return img;
        }

        static TextMeshProUGUI Text(RectTransform rt, string text, float size, TextAlignmentOptions align)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.alignment = align; t.color = Color.white;
            t.enableWordWrapping = true;
            return t;
        }

        static Button ChoiceButtonPrefab()
        {
            string path = Root + "/Prefabs/UI/ChoiceButton.prefab";
            Directory.CreateDirectory(Root + "/Prefabs/UI");
            var rt = UI("ChoiceButton", null, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460, 70));
            Sliced(rt, "button", Color.white);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.colors = new ColorBlock
            {
                normalColor = Color.white, highlightedColor = new Color(1.18f, 1.12f, 0.95f), pressedColor = new Color(0.78f, 0.72f, 0.62f),
                selectedColor = Color.white, disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f), colorMultiplier = 1f, fadeDuration = 0.08f,
            };
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 70;
            var label = UI("Label", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20, -8));
            var lt = Text(label, "Lựa chọn", 23, TextAlignmentOptions.Center);
            lt.color = new Color(1f, 0.95f, 0.8f); lt.fontStyle = FontStyles.Bold;
            var prefab = PrefabUtility.SaveAsPrefabAsset(rt.gameObject, path);
            Object.DestroyImmediate(rt.gameObject);
            return prefab.GetComponent<Button>();
        }

        static void BuildScene(List<MapView> maps, GameData data)
        {
            Directory.CreateDirectory(Root + "/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- thế giới
            var world = new GameObject("World");
            var mapManager = world.AddComponent<MapManager>();

            var player = new GameObject("Player");
            var sr = player.AddComponent<SpriteRenderer>();
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            var walk = AssetDatabase.LoadAllAssetsAtPath($"{Root}/Art/Sprites/Characters/x1/{Character}_walk.png")
                .OfType<Sprite>().OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();
            if (walk.Length > 0) sr.sprite = walk[0];
            var mover = player.AddComponent<TopDownPlayer>();
            Set(mover, "map", mapManager);
            Set(mover, "walkFrames", walk);
            var fishPose = AssetDatabase.LoadAllAssetsAtPath($"{Root}/Art/Sprites/Characters/x1/{Character}_fishing.png")
                .OfType<Sprite>().OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();
            Set(mover, "fishFrames", fishPose);
            Set(mover, "speed", 4.5f);

            Set(mapManager, "mapPrefabs", maps);
            Set(mapManager, "player", player.transform);
            Set(mapManager, "startMap", "lang");
            Set(mapManager, "startSpawn", "plaza");

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<CameraFollow>();
            Set(follow, "target", player.transform);
            Set(follow, "map", mapManager);

            // --- hệ thống câu cá
            var sys = new GameObject("FishingSystems");
            var stats = sys.AddComponent<PlayerStats>();
            var loadout = sys.AddComponent<EquipmentLoadout>();
            Set(loadout, "playerStats", stats);
            Set(loadout, "rod", data.equipment[0]);
            Set(loadout, "line", data.equipment[1]);
            Set(loadout, "bait", data.equipment[2]);
            Set(loadout, "bobber", data.equipment[3]);
            var energy = sys.AddComponent<FishingEnergy>();
            Set(energy, "playerStats", stats);
            var minigame = sys.AddComponent<FishingMinigame>();
            Set(minigame, "playerStats", stats);
            Set(minigame, "energy", energy);
            var events = sys.AddComponent<RandomEventSystem>();
            Set(events, "playerStats", stats);
            Set(events, "minigame", minigame);
            Set(events, "eventPool", data.events);
            var fishing = sys.AddComponent<FishingController>();
            Set(fishing, "playerStats", stats);
            Set(fishing, "minigame", minigame);
            Set(fishing, "eventSystem", events);
            Set(fishing, "fishPool", data.fish);
            Set(fishing, "player", mover);
            Set(fishing, "map", mapManager);
            Set(fishing, "energy", energy);
            Set(fishing, "loadout", loadout);

            // balo: dữ liệu (cá + đồ câu đang có). Trang bị đang dùng ở EquipmentLoadout.
            var backpack = sys.AddComponent<Backpack>();
            Set(backpack, "fishing", fishing);
            Set(backpack, "ownedEquipment", data.equipment);
            Set(backpack, "shopCatalog", data.shop);
            Set(fishing, "backpack", backpack);
            Set(loadout, "backpack", backpack);

            // --- UI
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();

            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var ct = canvasGo.transform;

            // ---- phong cách: khung gỗ + giấy da pixel-art (Art/UI), chữ nâu đậm trên giấy, kem trên gỗ
            var cream = new Color(1f, 0.94f, 0.76f);
            var ink = new Color(0.24f, 0.14f, 0.06f);

            // HUD: tấm biển tên map (trái) + tấm gợi ý (giữa)
            var top = UI("HUD", ct, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var mapPlaque = UI("MapPlaque", top, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -16), new Vector2(330, 54));
            Sliced(mapPlaque, "panel_dark", Color.white);
            var mapLabel = Text(UI("MapName", mapPlaque, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-30, -8)),
                "", 26, TextAlignmentOptions.Center);
            mapLabel.color = cream; mapLabel.fontStyle = FontStyles.Bold;
            var hintPlaque = UI("HintPlaque", top, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(90, -16), new Vector2(780, 54));
            Sliced(hintPlaque, "panel_dark", new Color(1, 1, 1, 0.92f));
            var hint = Text(UI("Hint", hintPlaque, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-30, -8)),
                "", 20, TextAlignmentOptions.Center);
            hint.color = cream;
            var hud = canvasGo.AddComponent<FishingHUD>();
            Set(hud, "fishing", fishing);
            Set(hud, "map", mapManager);
            Set(hud, "player", mover);
            Set(hud, "mapText", mapLabel);
            Set(hud, "hintText", hint);

            // bảng chỉ số (giấy da, góc dưới-trái)
            var statsPanel = UI("Stats", ct, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 16), new Vector2(270, 390));
            Sliced(statsPanel, "panel_parchment", Color.white);
            var statsTitle = Text(UI("Title", statsPanel, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(-60, 34)),
                "Chỉ số", 25, TextAlignmentOptions.Center);
            statsTitle.color = ink; statsTitle.fontStyle = FontStyles.Bold;
            var statsDiv = UI("Divider", statsPanel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(144, 15));
            Sliced(statsDiv, "divider", Color.white).type = Image.Type.Simple;
            var statsText = Text(UI("Text", statsPanel, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0, -34), new Vector2(-64, -112)),
                "", 16, TextAlignmentOptions.TopLeft);
            statsText.color = ink;
            var statsUI = statsPanel.gameObject.AddComponent<StatsPanelUI>();
            Set(statsUI, "playerStats", stats);
            Set(statsUI, "text", statsText);
            Set(statsUI, "buttonSprite", UiSprite("button"));

            // mini-game: khung giấy da bên phải; nước + thanh xanh trong khung gỗ; cột tiến trình bên cạnh
            var mgRoot = UI("Minigame", ct, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(210, 560));
            Sliced(mgRoot, "panel_parchment", Color.white);
            var fishName = Text(UI("FishName", mgRoot, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -32), new Vector2(-50, 36)),
                "", 22, TextAlignmentOptions.Center);
            fishName.color = ink; fishName.fontStyle = FontStyles.Bold;
            var track = UI("Track", mgRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-34, -22), new Vector2(48, 396));
            var water = track.gameObject.AddComponent<Image>();
            water.sprite = UiSprite("water_gradient"); water.type = Image.Type.Simple;
            var bar = UI("Bar", track, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(44, 80));
            var barImg = Sliced(bar, "catch_bar", Color.white);
            var fishIcon = UI("Fish", track, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
            var fishImg = fishIcon.gameObject.AddComponent<Image>();
            fishImg.sprite = data.fish[0].icon; fishImg.preserveAspect = true;
            var trackFrame = UI("TrackFrame", mgRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-34, -22), new Vector2(70, 418));
            Sliced(trackFrame, "track_frame", Color.white).raycastTarget = false;
            var progBg = UI("ProgressBg", mgRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(54, -22), new Vector2(30, 418));
            Sliced(progBg, "progress_frame", Color.white);
            var progFill = Img(UI("Fill", progBg, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-14, -14)), new Color(0.9f, 0.25f, 0.2f));
            progFill.type = Image.Type.Filled;
            progFill.fillMethod = Image.FillMethod.Vertical;
            progFill.fillOrigin = (int)Image.OriginVertical.Bottom;
            var mgUI = canvasGo.AddComponent<FishingMinigameUI>();
            Set(mgUI, "minigame", minigame);
            Set(mgUI, "root", mgRoot.gameObject);
            Set(mgUI, "track", track);
            Set(mgUI, "bar", bar);
            Set(mgUI, "fishIcon", fishIcon);
            Set(mgUI, "fishImage", fishImg);
            Set(mgUI, "barImage", barImg);
            Set(mgUI, "progressFill", progFill);
            Set(mgUI, "nameText", fishName);

            // thẻ sự kiện: giấy da lớn giữa màn hình
            var evRoot = UI("EventPopup", ct, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-70, 0), new Vector2(600, 450));
            Sliced(evRoot, "panel_parchment", Color.white);
            var title = Text(UI("Title", evRoot, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(-80, 52)),
                "", 34, TextAlignmentOptions.Center);
            title.color = ink; title.fontStyle = FontStyles.Bold;
            var evDiv = UI("Divider", evRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(240, 25));
            Sliced(evDiv, "divider", Color.white).type = Image.Type.Simple;
            var desc = Text(UI("Description", evRoot, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -122), new Vector2(-90, 80)),
                "", 22, TextAlignmentOptions.Top);
            desc.color = ink;
            var choices = UI("Choices", evRoot, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(-90, 190));
            var vl = choices.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 12; vl.childControlHeight = true; vl.childControlWidth = true;
            vl.childForceExpandHeight = false; vl.childAlignment = TextAnchor.LowerCenter;
            var evUI = canvasGo.AddComponent<EventPopupUI>();
            Set(evUI, "eventSystem", events);
            Set(evUI, "playerStats", stats);
            Set(evUI, "root", evRoot.gameObject);
            Set(evUI, "titleText", title);
            Set(evUI, "descriptionText", desc);
            Set(evUI, "choiceContainer", choices);
            Set(evUI, "choiceButtonPrefab", ChoiceButtonPrefab());

            // balo (phím B / I): giao diện tự dựng khi chạy, nằm dưới Canvas
            var bars = canvasGo.AddComponent<ResourceBarsUI>();
            Set(bars, "energy", energy);
            Set(bars, "minigame", minigame);
            Set(bars, "backpack", backpack);
            Set(bars, "loadout", loadout);
            Set(bars, "darkSprite", UiSprite("panel_dark"));
            Set(bars, "whiteSprite", White);

            // âm thanh + màn hình chính / menu Esc
            AudioClip Clip(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{n}.wav");
            var audio = sys.AddComponent<AudioManager>();
            Set(audio, "fishing", fishing);
            Set(audio, "titleMusic", Clip("music_title"));
            Set(audio, "gameMusic", Clip("music_game"));
            Set(audio, "click", Clip("sfx_click"));
            Set(audio, "cast", Clip("sfx_cast"));
            Set(audio, "bite", Clip("sfx_bite"));
            Set(audio, "caughtFish", Clip("sfx_catch"));
            Set(audio, "lostFish", Clip("sfx_fail"));

            Sprite MenuArt(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Art/Menu/{n}.png");
            var menu = new GameObject("GameMenu").AddComponent<GameMenuUI>();
            Set(menu, "background", MenuArt("bg"));
            Set(menu, "cloud", MenuArt("cloud"));
            Set(menu, "logo", MenuArt("logo"));
            Set(menu, "panelSprite", UiSprite("panel_parchment"));
            Set(menu, "darkSprite", UiSprite("panel_dark"));
            Set(menu, "buttonSprite", UiSprite("button"));
            Set(menu, "dividerSprite", UiSprite("divider"));
            Set(menu, "frameSprite", UiSprite("progress_frame"));
            Set(menu, "whiteSprite", White);

            var shopUI = canvasGo.AddComponent<ShopUI>();
            Set(shopUI, "backpack", backpack);
            Set(shopUI, "player", player.transform);
            Set(shopUI, "portrait", AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Art/Shop/portrait.png"));
            Set(shopUI, "panelSprite", UiSprite("panel_parchment"));
            Set(shopUI, "darkSprite", UiSprite("panel_dark"));
            Set(shopUI, "buttonSprite", UiSprite("button"));
            Set(shopUI, "whiteSprite", White);

            var bagUI = canvasGo.AddComponent<BackpackUI>();
            Set(bagUI, "backpack", backpack);
            Set(bagUI, "loadout", loadout);
            Set(bagUI, "panelSprite", UiSprite("panel_parchment"));
            Set(bagUI, "darkSprite", UiSprite("panel_dark"));
            Set(bagUI, "buttonSprite", UiSprite("button"));
            Set(bagUI, "dividerSprite", UiSprite("divider"));
            Set(bagUI, "whiteSprite", White);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
#endif
