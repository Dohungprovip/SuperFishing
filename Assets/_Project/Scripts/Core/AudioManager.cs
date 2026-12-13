using UnityEngine;

namespace FishingGame.Core
{
    /// <summary>Nhạc nền + hiệu ứng. Âm lượng (Tổng / Nhạc / Hiệu ứng) được lưu bằng PlayerPrefs.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] private FishingController fishing;
        [SerializeField] private AudioClip titleMusic;
        [SerializeField] private AudioClip gameMusic;
        [SerializeField] private AudioClip click;
        [SerializeField] private AudioClip cast;
        [SerializeField] private AudioClip bite;
        [SerializeField] private AudioClip caughtFish;
        [SerializeField] private AudioClip lostFish;

        private const string MasterKey = "vol_master", MusicKey = "vol_music", SfxKey = "vol_sfx";
        private AudioSource _music, _sfx;

        public float Master { get => PlayerPrefs.GetFloat(MasterKey, 0.8f); set => Save(MasterKey, value); }
        public float Music { get => PlayerPrefs.GetFloat(MusicKey, 0.6f); set => Save(MusicKey, value); }
        public float Sfx { get => PlayerPrefs.GetFloat(SfxKey, 0.8f); set => Save(SfxKey, value); }

        private void Save(string key, float v)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(v));
            Apply();
        }

        private void Apply()
        {
            _music.volume = Master * Music;
            _sfx.volume = Master * Sfx;
        }

        private void Awake()
        {
            Instance = this;
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true; _music.playOnAwake = false; _music.ignoreListenerPause = true;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            Apply();
        }

        private void OnEnable()
        {
            if (fishing == null) return;
            fishing.OnStateChanged += HandleState;
            fishing.OnCatchResult += HandleCatch;
        }

        private void OnDisable()
        {
            if (fishing == null) return;
            fishing.OnStateChanged -= HandleState;
            fishing.OnCatchResult -= HandleCatch;
        }

        private void OnDestroy()
        {
            PlayerPrefs.Save();
            if (Instance == this) Instance = null;
        }

        private void HandleState(FishingState s)
        {
            if (s == FishingState.Waiting) Play(cast);
            else if (s == FishingState.Bite) Play(bite);
        }

        private void HandleCatch(FishingGame.Data.FishData fish, bool caught) => Play(caught ? caughtFish : lostFish);

        private void Play(AudioClip clip)
        {
            if (clip != null) _sfx.PlayOneShot(clip);
        }

        public static void Click()
        {
            if (Instance != null) Instance.Play(Instance.click);
        }

        public void PlayTitleMusic() => PlayMusic(titleMusic);
        public void PlayGameMusic() => PlayMusic(gameMusic);

        private void PlayMusic(AudioClip clip)
        {
            if (clip == null || (_music.clip == clip && _music.isPlaying)) return;
            _music.clip = clip;
            _music.Play();
        }
    }
}
