using UnityEngine;

namespace MergeDefence.Gameplay
{
    public sealed class AudioManager : MonoBehaviour
    {
        private const string MutePrefKey = "DicePop_Muted";
        private const float MainTargetVolume = 0.36f;
        private const float BossTargetVolume = 0.40f;
        private const float CrossfadeSpeed = 1.8f;

        [SerializeField] private GameAudioCatalog audioCatalog;

        private AudioSource _mainBgmSource;
        private AudioSource _bossBgmSource;
        private AudioSource _sfxSource;

        private bool _bossActive;
        private float _bossMix;
        private float _lastPopTime = -10f;
        private float _lastCombatSfxTime = -10f;

        public bool IsMuted { get; private set; }
        public bool IsBossMusicActive => _bossActive;
        public GameAudioCatalog AudioCatalog => audioCatalog;

        public void SetAudioCatalog(GameAudioCatalog catalog)
        {
            audioCatalog = catalog;
        }

        private void Awake()
        {
            IsMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;

            _mainBgmSource = CreateChildSource("BgmMainSource", true);
            _bossBgmSource = CreateChildSource("BgmBossSource", true);
            _sfxSource = CreateChildSource("SfxSource", false);

            ApplyCatalogClips();
            ApplyMuteState();
        }

        private void Start()
        {
            if (_mainBgmSource != null && _mainBgmSource.clip != null && !_mainBgmSource.isPlaying)
            {
                _mainBgmSource.Play();
            }
            if (_bossBgmSource != null && _bossBgmSource.clip != null && !_bossBgmSource.isPlaying)
            {
                _bossBgmSource.Play();
            }
            UpdateBgmVolumes();
        }

        private void Update()
        {
            float targetMix = _bossActive ? 1f : 0f;
            if (!Mathf.Approximately(_bossMix, targetMix))
            {
                _bossMix = Mathf.MoveTowards(_bossMix, targetMix, Time.unscaledDeltaTime * CrossfadeSpeed);
                UpdateBgmVolumes();
            }
        }

        public void SetBossMusicActive(bool active)
        {
            _bossActive = active;
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            PlayerPrefs.SetInt(MutePrefKey, IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMuteState();
        }

        public void PlayPop()
        {
            if (Time.unscaledTime - _lastPopTime < 0.045f) return;
            _lastPopTime = Time.unscaledTime;
            PlaySfx(audioCatalog != null ? audioCatalog.SfxPop : null, 0.42f, 0.08f);
        }

        public void PlaySummon() => PlaySfx(audioCatalog != null ? audioCatalog.SfxSummon : null, 0.55f, 0.05f);
        public void PlayMerge() => PlaySfx(audioCatalog != null ? audioCatalog.SfxMerge : null, 0.72f, 0.03f);
        public void PlayJokerCopy() => PlaySfx(audioCatalog != null ? audioCatalog.SfxJoker : null, 0.72f, 0.04f);
        public void PlayRelocate() => PlaySfx(audioCatalog != null ? audioCatalog.SfxRelocate : null, 0.55f, 0.04f);
        public void PlayShuffle() => PlaySfx(audioCatalog != null ? audioCatalog.SfxShuffle : null, 0.65f, 0.04f);
        public void PlayBossWarning() => PlaySfx(audioCatalog != null ? audioCatalog.SfxBossWarn : null, 0.78f, 0f);
        public void PlayVictory() => PlaySfx(audioCatalog != null ? audioCatalog.SfxVictory : null, 0.80f, 0f);
        public void PlayGameOver() => PlaySfx(audioCatalog != null ? audioCatalog.SfxGameOver : null, 0.75f, 0f);
        public void PlayWaveClearPerfect() => PlaySfxFixedPitch(audioCatalog != null ? audioCatalog.SfxVictory : null, 0.56f, 1.08f);
        public void PlayWaveClearLeaked() => PlaySfxFixedPitch(audioCatalog != null ? audioCatalog.SfxMerge : null, 0.52f, 0.86f);
        public void PlayAchievement() => PlaySfxFixedPitch(audioCatalog != null ? audioCatalog.SfxVictory : null, 0.66f, 1.12f);

        public void PlayBomb()
        {
            if (Time.unscaledTime - _lastCombatSfxTime < 0.07f) return;
            _lastCombatSfxTime = Time.unscaledTime;
            PlaySfx(audioCatalog != null ? audioCatalog.SfxBomb : null, 0.46f, 0.07f);
        }

        public void PlayIce()
        {
            if (Time.unscaledTime - _lastCombatSfxTime < 0.08f) return;
            _lastCombatSfxTime = Time.unscaledTime;
            PlaySfx(audioCatalog != null ? audioCatalog.SfxIce : null, 0.36f, 0.07f);
        }

        public void PlayLightning()
        {
            if (Time.unscaledTime - _lastCombatSfxTime < 0.08f) return;
            _lastCombatSfxTime = Time.unscaledTime;
            PlaySfx(audioCatalog != null ? audioCatalog.SfxLightning : null, 0.36f, 0.08f);
        }

        private void PlaySfx(AudioClip clip, float volume, float pitchJitter)
        {
            if (IsMuted || clip == null || _sfxSource == null) return;
            _sfxSource.pitch = pitchJitter > 0f ? Random.Range(1f - pitchJitter, 1f + pitchJitter) : 1f;
            _sfxSource.PlayOneShot(clip, volume);
        }

        private void PlaySfxFixedPitch(AudioClip clip, float volume, float pitch)
        {
            if (IsMuted || clip == null || _sfxSource == null) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, volume);
        }

        private void ApplyCatalogClips()
        {
            if (audioCatalog == null) return;
            if (_mainBgmSource != null) _mainBgmSource.clip = audioCatalog.BgmMain;
            if (_bossBgmSource != null) _bossBgmSource.clip = audioCatalog.BgmBoss;
        }

        private void ApplyMuteState()
        {
            if (_mainBgmSource != null) _mainBgmSource.mute = IsMuted;
            if (_bossBgmSource != null) _bossBgmSource.mute = IsMuted;
            if (_sfxSource != null) _sfxSource.mute = IsMuted;
        }

        private void UpdateBgmVolumes()
        {
            if (_mainBgmSource != null) _mainBgmSource.volume = MainTargetVolume * (1f - _bossMix);
            if (_bossBgmSource != null) _bossBgmSource.volume = BossTargetVolume * _bossMix;
        }

        private AudioSource CreateChildSource(string objName, bool loop)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            return src;
        }
    }
}
