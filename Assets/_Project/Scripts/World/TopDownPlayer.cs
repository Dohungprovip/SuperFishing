using UnityEngine;

namespace FishingGame.World
{
    /// <summary>
    /// Di chuyển 4 hướng bằng WASD / mũi tên, chặn theo lưới collision của MapManager.
    /// Gán sprite đã slice từ sheet "_walk" (hàng: xuống, phải, lên, trái; mỗi hàng 4 frame).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class TopDownPlayer : MonoBehaviour
    {
        public enum Facing { Down, Right, Up, Left }

        [SerializeField] private MapManager map;
        [SerializeField] private float speed = 4f;
        [SerializeField] private float feetRadius = 0.3f;

        [Header("Walk sheet đã slice: 16 sprite theo thứ tự hàng")]
        [SerializeField] private Sprite[] walkFrames = new Sprite[16];
        [SerializeField] private float frameRate = 8f;

        [Header("Sheet câu cá đã slice: 18 sprite (hàng 1 quay phải, hàng 2 quay trái, mỗi hàng 9 khung)")]
        [SerializeField] private Sprite[] fishFrames = new Sprite[18];
        [SerializeField] private float castFps = 11f;

        /// <summary>Tư thế câu: None = đi bộ bình thường.</summary>
        public enum FishPose { None, Cast, Wait, Bite, Reel }

        public Facing Direction { get; private set; } = Facing.Down;
        public bool CanMove { get; set; } = true;

        /// <summary>Ô ngay trước mặt có phải nước không, dùng để cho phép quăng câu.</summary>
        public bool IsFacingWater => map != null && map.IsWater(transform.position + (Vector3)DirVector(Direction));

        private SpriteRenderer _sr;
        private float _animTime;

        private FishPose _pose = FishPose.None;
        private float _poseTime;
        private bool _faceLeft;
        private SpriteRenderer _bobber, _alert;
        private LineRenderer _line;

        public void Face(Facing f) { Direction = f; if (f == Facing.Left) _faceLeft = true; else if (f == Facing.Right) _faceLeft = false; }

        public void SetFishPose(FishPose pose)
        {
            if (pose == _pose) return;
            _pose = pose;
            _poseTime = 0f;
            if (pose == FishPose.None) HideFishingProps();
        }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            BuildFishingProps();
        }

        // ---------- phao, dây câu và dấu "!" tạo bằng code (không cần file ảnh)
        private static Sprite PixelSprite(string[] rows, System.Func<char, Color32> palette, float ppu, Vector2 pivot)
        {
            int h = rows.Length, w = rows[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, h - 1 - y, palette(rows[y][x]));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), pivot, ppu);
        }

        private void BuildFishingProps()
        {
            var bobberSprite = PixelSprite(new[]
            {
                ".KKK.",
                "KRRRK",
                "KRRRK",
                "KWWWK",
                "KWWWK",
                ".KKK.",
            }, c => c switch { 'K' => new Color32(40, 24, 12, 255), 'R' => new Color32(232, 64, 52, 255),
                               'W' => new Color32(250, 246, 236, 255), _ => new Color32(0, 0, 0, 0) },
                16f, new Vector2(0.5f, 0.3f));
            var alertSprite = PixelSprite(new[]
            {
                ".KKK.",
                "KYYYK",
                "KYYYK",
                "KYYYK",
                ".KYK.",
                ".KYK.",
                "..K..",
                ".KKK.",
                "KYYYK",
                ".KKK.",
            }, c => c switch { 'K' => new Color32(60, 30, 8, 255), 'Y' => new Color32(255, 214, 64, 255),
                               _ => new Color32(0, 0, 0, 0) },
                16f, new Vector2(0.5f, 0f));

            _bobber = MakeProp("Bobber", bobberSprite, 30);
            _alert = MakeProp("Alert", alertSprite, 40);
            _line = new GameObject("FishingLine").AddComponent<LineRenderer>();
            _line.transform.SetParent(transform, false);
            _line.useWorldSpace = true;
            _line.positionCount = 7;
            _line.widthMultiplier = 0.045f;
            _line.material = new Material(Shader.Find("Sprites/Default"));
            _line.startColor = _line.endColor = new Color(0.96f, 0.94f, 0.86f, 0.95f);
            _line.sortingOrder = 29;
            HideFishingProps();
        }

        private SpriteRenderer MakeProp(string n, Sprite sprite, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite; sr.sortingOrder = order;
            return sr;
        }

        private void HideFishingProps()
        {
            if (_bobber != null) _bobber.enabled = false;
            if (_alert != null) _alert.enabled = false;
            if (_line != null) _line.enabled = false;
        }

        /// <summary>Phao rơi ở ô nước xa nhất (tối đa 4 ô) phía trước mặt.</summary>
        private Vector3 BobberTarget()
        {
            Vector3 dir = (Vector3)DirVector(Direction);
            Vector3 best = transform.position + dir;
            for (int i = 1; i <= 4; i++)
            {
                Vector3 p = transform.position + dir * i;
                if (map != null && map.IsWater(p)) best = p; else if (i > 1) break;
            }
            return best;
        }

        private void UpdateFishing()
        {
            _poseTime += Time.deltaTime;
            int row = _faceLeft ? 1 : 0;
            int col;
            switch (_pose)
            {
                case FishPose.Cast:      // giơ cần ra sau rồi quăng: khung 0..3, giữ ở khung 4
                {
                    float ct = _poseTime * castFps;
                    col = ct < 4f ? Mathf.FloorToInt(ct) : 4;   // quăng xong thì giữ cần yên
                    break;
                }
                case FishPose.Bite:      // cá giật: cần nhún nhanh
                    col = 6;   // cần căng thẳng, đứng yên
                    break;
                case FishPose.Reel:      // kéo cần: rung nhẹ liên tục
                    col = 7;   // cần cong lên suốt lúc kéo, không rung
                    break;
                default:                 // chờ: cần chúc nhẹ, nhấp nhô chậm
                    col = 4;
                    break;
            }
            int idx = row * 9 + col;
            if (fishFrames != null && idx < fishFrames.Length && fishFrames[idx] != null) _sr.sprite = fishFrames[idx];

            bool lineOut = _pose != FishPose.Cast || _poseTime > 4f / castFps;
            Vector3 head = transform.position + new Vector3(0, 1.75f, 0);
            _alert.enabled = _pose == FishPose.Bite;
            if (_alert.enabled)
            {
                float pop = Mathf.Min(1f, _poseTime * 8f);
                _alert.transform.position = head + new Vector3(0, 0.25f + Mathf.Sin(_poseTime * 14f) * 0.06f, 0);
                _alert.transform.localScale = Vector3.one * (0.6f + 0.4f * pop);
            }

            _bobber.enabled = _line.enabled = lineOut;
            if (!lineOut) return;

            // đầu cần ~ trước mặt, phao nhấp nhô; khi cá cắn thì chìm giật mạnh
            Vector3 target = BobberTarget();
            float landing = Mathf.Clamp01((_poseTime - 4f / castFps) * 3f);
            float bob = _pose == FishPose.Bite ? -0.12f + Mathf.Sin(_poseTime * 40f) * 0.06f : Mathf.Sin(Time.time * 2.4f) * 0.04f;
            float tipY = _pose == FishPose.Bite || _pose == FishPose.Reel ? 1.1f : 0.65f;   // đầu cần theo từng khung
            Vector3 tip = transform.position + new Vector3(_faceLeft ? -1.5f : 1.5f, tipY, 0);
            Vector3 bobberPos = Vector3.Lerp(tip, target, landing) + new Vector3(0, bob + Mathf.Sin(landing * Mathf.PI) * 1.2f * (1 - landing), 0);
            _bobber.transform.position = bobberPos;
            for (int i = 0; i < _line.positionCount; i++)
            {
                float t = i / (float)(_line.positionCount - 1);
                var pt = Vector3.Lerp(tip, bobberPos, t);
                pt.y -= Mathf.Sin(t * Mathf.PI) * 0.35f * (_pose == FishPose.Reel ? 0.2f : 1f);   // dây chùng
                _line.SetPosition(i, pt);
            }
        }

        private void Update()
        {
            if (_pose != FishPose.None) { UpdateFishing(); return; }

            Vector2 input = CanMove && !FishingGame.Inventory.Backpack.IsOpen && !FishingGame.UI.GameMenuUI.IsOpen && !FishingGame.UI.ShopUI.IsOpen
                ? new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"))
                : Vector2.zero;

            bool moving = input.sqrMagnitude > 0.01f;
            if (moving)
            {
                if (Mathf.Abs(input.x) > 0.01f) _faceLeft = input.x < 0;
                // đi chéo: sprite quay theo trục chính (ưu tiên ngang khi bằng nhau)
                Direction = Mathf.Abs(input.x) >= Mathf.Abs(input.y)
                    ? (input.x > 0 ? Facing.Right : Facing.Left)
                    : (input.y > 0 ? Facing.Up : Facing.Down);
                Vector3 delta = (Vector3)(input.normalized * speed * Time.deltaTime);
                TryMove(new Vector3(delta.x, 0f, 0f));
                TryMove(new Vector3(0f, delta.y, 0f));
                _animTime += Time.deltaTime * frameRate;
            }
            else _animTime = 0f;

            int frame = moving ? Mathf.FloorToInt(_animTime) % 4 : 0;
            int index = (int)Direction * 4 + frame;
            if (walkFrames != null && index < walkFrames.Length && walkFrames[index] != null)
                _sr.sprite = walkFrames[index];
        }

        private void TryMove(Vector3 delta)
        {
            if (delta == Vector3.zero || map == null) { transform.position += delta; return; }
            Vector3 next = transform.position + delta;
            // kiểm tra 2 điểm ở chân theo hướng di chuyển
            Vector3 side = delta.x != 0 ? new Vector3(0, feetRadius * 0.5f, 0) : new Vector3(feetRadius, 0, 0);
            Vector3 ahead = next + delta.normalized * feetRadius;
            if (map.IsBlocked(ahead + side) || map.IsBlocked(ahead - side)) return;
            transform.position = next;
        }

        private static Vector2 DirVector(Facing f) => f switch
        {
            Facing.Right => Vector2.right,
            Facing.Up => Vector2.up,
            Facing.Left => Vector2.left,
            _ => Vector2.down
        };
    }
}
