using FishingGame.Core;
using FishingGame.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FishingGame.UI
{
    /// <summary>
    /// Màn hình chính kiểu Stardew Valley và menu nhỏ trong game (phím Esc). Tự dựng bằng code lúc chạy.
    /// Menu chính đè lên game đang tạm dừng, nên "Tiếp tục" giữ nguyên tiến độ; "Chơi mới" nạp lại scene.
    /// </summary>
    public class GameMenuUI : MonoBehaviour
    {
        [SerializeField] private Sprite background;
        [SerializeField] private Sprite cloud;
        [SerializeField] private Sprite logo;
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Sprite darkSprite;
        [SerializeField] private Sprite buttonSprite;
        [SerializeField] private Sprite dividerSprite;
        [SerializeField] private Sprite frameSprite;
        [SerializeField] private Sprite whiteSprite;

        /// <summary>True khi đang ở menu chính hoặc menu tạm dừng: chặn mọi thao tác trong game.</summary>
        public static bool IsOpen { get; private set; }

        private static bool _skipTitleOnce;     // sau khi "Chơi mới" thì vào game luôn

        static readonly Color Ink = new(0.24f, 0.14f, 0.06f);

        private GameObject _title, _pause, _dim, _settings;
        private RectTransform _cloudA, _cloudB;
        private TMP_Text _playLabel, _newLabel;
        private GameObject _newButton;
        private RectTransform _volumeButton, _quitButton;
        private bool _started, _confirmNew;
        private float _cloudX, _clickCooldown;

        private void Start()
        {
            if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false; // Space không "bấm lại" nút
            Build();
            if (_skipTitleOnce) { _skipTitleOnce = false; StartGame(); }
            else ShowTitle();
        }

        private void OnDestroy()
        {
            IsOpen = false;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (_title.activeSelf)
            {
                _cloudX = (_cloudX + 14f * Time.unscaledDeltaTime) % 1280f;
                _cloudA.anchoredPosition = new Vector2(_cloudX, -30);
                _cloudB.anchoredPosition = new Vector2(_cloudX - 1280f, -30);
            }
            _clickCooldown -= Time.unscaledDeltaTime;

            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (_settings.activeSelf) CloseSettings();
            else if (_pause.activeSelf) Resume();
            else if (!_title.activeSelf && !Backpack.IsOpen && !ShopUI.IsOpen
                     && BackpackUI.ClosedFrame != Time.frameCount && ShopUI.ClosedFrame != Time.frameCount) OpenPause();
        }

        // ------------------------------------------------------------ chuyển màn
        private void SetOpen(bool title, bool pause)
        {
            _title.SetActive(title);
            _pause.SetActive(pause);
            _dim.SetActive(pause);
            _settings.SetActive(false);
            IsOpen = title || pause;
            Time.timeScale = IsOpen ? 0f : 1f;
        }

        public void ShowTitle()
        {
            _confirmNew = false;
            _playLabel.text = _started ? "Tiếp tục" : "Bắt đầu";
            _newLabel.text = "Chơi mới";
            _newButton.SetActive(_started);
            float y = _started ? -146 : -78;              // ẩn "Chơi mới" thì dồn nút lên
            _volumeButton.anchoredPosition = new Vector2(0, y);
            _quitButton.anchoredPosition = new Vector2(0, y - 68);
            SetOpen(true, false);
            AudioManager.Instance?.PlayTitleMusic();
        }

        public void StartGame()
        {
            _started = true;
            SetOpen(false, false);
            AudioManager.Instance?.PlayGameMusic();
        }

        public void OpenPause() => SetOpen(false, true);
        private void Resume() => SetOpen(false, false);

        public void OpenSettings()
        {
            _settings.SetActive(true);
            _settings.transform.SetAsLastSibling();
        }

        private void CloseSettings() => _settings.SetActive(false);

        private void NewGame()
        {
            if (!_confirmNew) { _confirmNew = true; _newLabel.text = "Mất tiến độ. Bấm lại!"; return; }
            _skipTitleOnce = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------ dựng giao diện
        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        private static RectTransform Center(string name, Transform parent, Vector2 pos, Vector2 size) =>
            Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);

        private static RectTransform Stretch(string name, Transform parent)
        {
            var rt = Center(name, parent, Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            return rt;
        }

        private static Image Picture(RectTransform rt, Sprite s, Color c, bool sliced = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s; img.color = c;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            return img;
        }

        private static TMP_Text Label(Transform parent, Vector2 pos, Vector2 size, string text, float fontSize, Color c,
                                      TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = Center("Text", parent, pos, size).gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = fontSize; t.color = c; t.alignment = align;
            t.fontStyle = FontStyles.Bold; t.raycastTarget = false;
            return t;
        }

        private TMP_Text MakeButton(Transform parent, Vector2 pos, Vector2 size, string text, UnityEngine.Events.UnityAction action)
        {
            var rt = Center("Button", parent, pos, size);
            var img = Picture(rt, buttonSprite, Color.white, true);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = new ColorBlock
            {
                normalColor = Color.white, highlightedColor = new Color(1.2f, 1.14f, 0.9f), pressedColor = new Color(0.76f, 0.7f, 0.6f),
                selectedColor = Color.white, disabledColor = Color.gray, colorMultiplier = 1f, fadeDuration = 0.05f,
            };
            btn.onClick.AddListener(() => { AudioManager.Click(); action(); });
            return Label(rt, Vector2.zero, size - new Vector2(16, 8), text, 24, Ink);
        }

        private RectTransform Panel(Transform parent, string name, Vector2 size, string title)
        {
            var rt = Center(name, parent, Vector2.zero, size);
            Picture(rt, panelSprite, Color.white, true);
            Label(rt, new Vector2(0, size.y * 0.5f - 46), new Vector2(size.x - 60, 44), title, 32, Ink);
            Picture(Center("Divider", rt, new Vector2(0, size.y * 0.5f - 82), new Vector2(200, 21)), dividerSprite, Color.white).raycastTarget = false;
            return rt;
        }

        private void Build()
        {
            var canvasGo = new GameObject("MenuCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var root = canvasGo.transform;

            // ---- menu chính
            _title = Stretch("Title", root).gameObject;
            Picture((RectTransform)Stretch("Backdrop", _title.transform), whiteSprite, new Color(0.24f, 0.49f, 0.84f));
            var bg = Center("Scene", _title.transform, Vector2.zero, new Vector2(1280, 720));
            Picture(bg, background, Color.white);
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;
            _cloudA = Rect("CloudA", _title.transform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1280, 240));
            _cloudB = Rect("CloudB", _title.transform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1280, 240));
            Picture(_cloudA, cloud, Color.white).raycastTarget = false;
            Picture(_cloudB, cloud, Color.white).raycastTarget = false;
            Picture(Center("Logo", _title.transform, new Vector2(0, 188), new Vector2(672, 296)), logo, Color.white).raycastTarget = false;

            _playLabel = MakeButton(_title.transform, new Vector2(0, -10), new Vector2(300, 60), "Bắt đầu", StartGame);
            _newLabel = MakeButton(_title.transform, new Vector2(0, -78), new Vector2(300, 60), "Chơi mới", NewGame);
            _newButton = _newLabel.transform.parent.gameObject;
            _volumeButton = (RectTransform)MakeButton(_title.transform, new Vector2(0, -146), new Vector2(300, 60), "Âm lượng", OpenSettings).transform.parent;
            _quitButton = (RectTransform)MakeButton(_title.transform, new Vector2(0, -214), new Vector2(300, 60), "Thoát game", Quit).transform.parent;

            // ---- lớp làm mờ + menu nhỏ trong game
            var dim = Stretch("Dim", root);
            Picture(dim, whiteSprite, new Color(0, 0, 0, 0.55f));
            _dim = dim.gameObject;
            var pause = Panel(root, "Pause", new Vector2(420, 440), "Tạm dừng");
            _pause = pause.gameObject;
            MakeButton(pause, new Vector2(0, 76), new Vector2(300, 58), "Tiếp tục", Resume);
            MakeButton(pause, new Vector2(0, 8), new Vector2(300, 58), "Âm lượng", OpenSettings);
            MakeButton(pause, new Vector2(0, -60), new Vector2(300, 58), "Về menu chính", ShowTitle);
            MakeButton(pause, new Vector2(0, -128), new Vector2(300, 58), "Thoát game", Quit);
            Label(pause, new Vector2(0, -184), new Vector2(360, 26), "Esc: quay lại game", 16, new Color(Ink.r, Ink.g, Ink.b, 0.65f));

            // ---- chỉnh âm lượng (dùng chung cho cả hai menu)
            var settingsRoot = Stretch("Settings", root);
            Picture(settingsRoot, whiteSprite, new Color(0, 0, 0, 0.45f));
            _settings = settingsRoot.gameObject;
            var box = Panel(settingsRoot, "Box", new Vector2(560, 420), "Âm lượng");
            var audio = AudioManager.Instance;
            VolumeRow(box, 62, "Tổng", audio != null ? audio.Master : 1f, v => { if (audio != null) audio.Master = v; });
            VolumeRow(box, 2, "Nhạc nền", audio != null ? audio.Music : 1f, v => { if (audio != null) audio.Music = v; });
            VolumeRow(box, -58, "Hiệu ứng", audio != null ? audio.Sfx : 1f, v => { if (audio != null) audio.Sfx = v; });
            MakeButton(box, new Vector2(0, -140), new Vector2(240, 56), "Quay lại", CloseSettings);
        }

        private void VolumeRow(RectTransform parent, float y, string name, float value, System.Action<float> apply)
        {
            Label(parent, new Vector2(-170, y), new Vector2(150, 30), name, 22, Ink, TextAlignmentOptions.Left);
            var percent = Label(parent, new Vector2(214, y), new Vector2(80, 30), Mathf.RoundToInt(value * 100) + "%", 20, Ink,
                                TextAlignmentOptions.Right);

            var rt = Center("Slider", parent, new Vector2(36, y), new Vector2(250, 26));
            Picture(rt, frameSprite, Color.white, true);
            var fillArea = Stretch("FillArea", rt);
            fillArea.offsetMin = new Vector2(7, 7); fillArea.offsetMax = new Vector2(-7, -7);
            var fill = Stretch("Fill", fillArea);
            Picture(fill, whiteSprite, new Color(0.45f, 0.8f, 0.35f));
            var handleArea = Stretch("HandleArea", rt);
            handleArea.offsetMin = new Vector2(10, 0); handleArea.offsetMax = new Vector2(-10, 0);
            var handle = Stretch("Handle", handleArea);
            handle.sizeDelta = new Vector2(24, 12);
            var handleImg = Picture(handle, buttonSprite, Color.white, true);

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v =>
            {
                apply(v);
                percent.text = Mathf.RoundToInt(v * 100) + "%";
                if (_clickCooldown <= 0f) { _clickCooldown = 0.12f; AudioManager.Click(); }   // nghe thử mức mới
            });
        }
    }
}
