using System;
using System.Collections.Generic;
using MergeDefence.Core;
using MergeDefence.Gameplay.Leaderboard;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeDefence.Gameplay.UI
{
    public sealed class GameHudController : MonoBehaviour
    {
        // Design System Palette Tokens
        private static readonly Color DockBorder = new Color(0.169f, 0.239f, 0.357f, 1f);      // #2B3D5B
        private static readonly Color DockFill = new Color(0.067f, 0.102f, 0.157f, 0.95f);     // #111A28
        private static readonly Color PillBorder = new Color(0.180f, 0.259f, 0.388f, 1f);      // #2E4263
        private static readonly Color PillFill = new Color(0.106f, 0.161f, 0.251f, 1f);        // #1B2940
        private static readonly Color WellFill = new Color(0.055f, 0.082f, 0.133f, 1f);        // #0E1522
        private static readonly Color CreamBorder = new Color(0.961f, 0.718f, 0.153f, 1f);     // #F5B727
        private static readonly Color CreamFill = new Color(1.000f, 0.992f, 0.969f, 1f);       // #FFFDF7
        private static readonly Color InkDark = new Color(0.086f, 0.125f, 0.200f, 1f);         // #162033
        private static readonly Color InkMuted = new Color(0.278f, 0.333f, 0.412f, 1f);        // #475569
        private static readonly Color SlateMuted = new Color(0.580f, 0.639f, 0.722f, 1f);      // #94A3B8
        private static readonly Color OutlineInk = new Color(0.043f, 0.071f, 0.125f, 1f);      // #0B1220

        [SerializeField] private GameManager gameManager;

        private AudioManager _audioManager;
        private BalloonManager _balloonManager;
        private DragInputController _dragController;
        private FloatingTextManager _floatingTexts;
        private LeaderboardService _leaderboardService;

        private TMP_FontAsset _displayFont;
        private TMP_FontAsset _uiBoldFont;
        private TMP_FontAsset _uiSemiFont;
        private Material _displayOutlineMat;
        private Material _uiBoldOutlineMat;

        private GameSpriteCatalog _catalog;
        private Sprite _cleanRounded;
        private Sprite _cleanCapsule;
        private Sprite _cleanCircle;
        private Sprite _fallbackFlat;
        private bool _built;

        // Top Bar
        private TextMeshProUGUI _waveText;
        private UnityEngine.UI.Image _phaseMoveBg;
        private TextMeshProUGUI _phaseMoveText;
        private RectTransform _livesPillRt;
        private TextMeshProUGUI _livesText;
        private RectTransform _spPillRt;
        private TextMeshProUGUI _spText;
        private float _displayedSp = 100f;
        private int _targetSp = 100;
        private int _lastObservedLives = -1;
        private float _spPopTimer;
        private float _livesPopTimer;
        private UnityEngine.UI.Image _muteBtnFace;
        private UnityEngine.UI.Image _muteIconImg;
        private UnityEngine.UI.Image _speedBtnFace;
        private TextMeshProUGUI _speedBtnText;

        // Boss HP Bar
        private GameObject _bossBarObj;
        private UnityEngine.UI.Image _bossGhostFillImg;
        private UnityEngine.UI.Image _bossFillImg;
        private float _bossGhostRatio = 1f;
        private TextMeshProUGUI _bossLabelText;

        // Vignette & Milestone Banner
        private UnityEngine.UI.Image _damageVignetteImg;
        private float _vignetteTimer;
        private GameObject _milestoneObj;
        private CanvasGroup _milestoneCg;
        private RectTransform _milestoneRt;
        private TextMeshProUGUI _milestoneTitleText;
        private TextMeshProUGUI _milestoneSubText;
        private float _milestoneElapsed;
        private float _milestoneDuration;

        // Tower Targeting & Skill Inspector
        private GameObject _inspectorObj;
        private UnityEngine.UI.Image _inspectorIcon;
        private TextMeshProUGUI _inspectorInfoText;
        private readonly UnityEngine.UI.Image[] _targetModeFaces = new UnityEngine.UI.Image[3];
        private readonly UnityEngine.UI.Image[] _skillChipBgs = new UnityEngine.UI.Image[3];
        private readonly TextMeshProUGUI[] _skillChipTexts = new TextMeshProUGUI[3];

        // Bottom Bar
        private readonly UnityEngine.UI.Button[] _powerBtns = new UnityEngine.UI.Button[5];
        private readonly UnityEngine.UI.Image[] _powerCardBorders = new UnityEngine.UI.Image[5];
        private readonly UnityEngine.UI.Image[] _powerCardFills = new UnityEngine.UI.Image[5];
        private readonly UnityEngine.UI.Image[,] _powerLvBars = new UnityEngine.UI.Image[5, 5];
        private readonly TextMeshProUGUI[] _powerLvTexts = new TextMeshProUGUI[5];
        private readonly TextMeshProUGUI[] _powerCostTexts = new TextMeshProUGUI[5];

        private UnityEngine.UI.Button _shuffleBtn;
        private UnityEngine.UI.Image _shuffleBtnFace;
        private TextMeshProUGUI _shuffleCostText;
        private TextMeshProUGUI _shuffleSubText;

        private UnityEngine.UI.Button _nextWaveBtn;
        private UnityEngine.UI.Image _nextWaveBtnFace;
        private TextMeshProUGUI _nextWaveTitleText;
        private TextMeshProUGUI _nextWaveSubText;

        private UnityEngine.UI.Button _summonBtn;
        private UnityEngine.UI.Image _summonBtnFace;
        private TextMeshProUGUI _summonCostText;

        // Tooltip Card
        private GameObject _tooltipObj;
        private RectTransform _tooltipCardRt;
        private UnityEngine.UI.Image _tooltipIcon;
        private TextMeshProUGUI _tooltipTitleText;
        private UnityEngine.UI.Image _tooltipRoleBg;
        private TextMeshProUGUI _tooltipRoleText;
        private TextMeshProUGUI _tooltipStatsText;
        private readonly GameObject[] _tooltipSkillRows = new GameObject[3];
        private readonly UnityEngine.UI.Image[] _tooltipSkillBadges = new UnityEngine.UI.Image[3];
        private readonly TextMeshProUGUI[] _tooltipSkillBadgeTexts = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _tooltipSkillNameTexts = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _tooltipSkillDescTexts = new TextMeshProUGUI[3];
        private TextMeshProUGUI _tooltipActionDescText;
        private TowerType? _pinnedTooltipTower;

        // Toast
        private GameObject _toastObj;
        private TextMeshProUGUI _toastText;
        private RectTransform _toastRect;
        private float _toastTimer;

        // Overlays & Leaderboard
        private sealed class LeaderboardRowView
        {
            public GameObject Root;
            public UnityEngine.UI.Image Bg;
            public UnityEngine.UI.Image RankPill;
            public TextMeshProUGUI RankText;
            public TextMeshProUGUI PlayerText;
            public TextMeshProUGUI WaveText;
            public UnityEngine.UI.Image BadgePill;
            public TextMeshProUGUI BadgeText;
            public TextMeshProUGUI ScoreText;
        }

        private GameObject _titleOverlay;
        private RectTransform _titleCardRt;
        private CanvasGroup _titleCg;
        private float _titlePopTimer;
        private bool _wasTitleVisible;
        private UnityEngine.UI.Image _lbStatusPill;
        private TextMeshProUGUI _lbStatusText;
        private UnityEngine.UI.Button _lbRefreshBtn;
        private TextMeshProUGUI _lbRefreshText;
        private GameObject _lbShowcaseGroup;
        private TextMeshProUGUI _lbRankBannerText;
        private RectTransform _lbListContent;
        private readonly List<LeaderboardRowView> _lbRows = new List<LeaderboardRowView>(20);

        private GameObject _resultOverlay;
        private RectTransform _resultCardRt;
        private CanvasGroup _resultCg;
        private float _resultPopTimer;
        private bool _wasResultVisible;
        private TextMeshProUGUI _resultTitleText;
        private TextMeshProUGUI _resultDescText;
        private TextMeshProUGUI _resultStatsText;
        private TMP_InputField _nicknameInput;
        private UnityEngine.UI.Button _submitScoreBtn;
        private UnityEngine.UI.Image _submitScoreBtnFace;
        private TextMeshProUGUI _submitScoreBtnText;
        private GameObject _endlessBtnObj;
        private TextMeshProUGUI _endlessBtnText;
        private bool _scoreSubmittedThisRun;

        public void SetGameManager(GameManager gm)
        {
            gameManager = gm;
        }

        private void Awake()
        {
            EnsureBuilt();
        }

        private void OnEnable()
        {
            ResolveDependencies();
            if (gameManager != null)
            {
                gameManager.OnStateChanged += Refresh;
                gameManager.OnToast += ShowToast;
                gameManager.OnMilestoneBanner += ShowMilestoneBanner;
            }
            if (_dragController != null)
            {
                _dragController.OnInspectedSlotChanged += HandleInspectedChanged;
            }
            if (_leaderboardService != null)
            {
                _leaderboardService.OnEntriesUpdated += RefreshLeaderboardTable;
                _leaderboardService.FetchTop();
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (gameManager != null)
            {
                gameManager.OnStateChanged -= Refresh;
                gameManager.OnToast -= ShowToast;
                gameManager.OnMilestoneBanner -= ShowMilestoneBanner;
            }
            if (_dragController != null)
            {
                _dragController.OnInspectedSlotChanged -= HandleInspectedChanged;
            }
            if (_leaderboardService != null)
            {
                _leaderboardService.OnEntriesUpdated -= RefreshLeaderboardTable;
            }
        }

        private void OnDestroy()
        {
            if (_displayOutlineMat != null) Destroy(_displayOutlineMat);
            if (_uiBoldOutlineMat != null) Destroy(_uiBoldOutlineMat);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_toastTimer > 0f && _toastObj != null)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f)
                {
                    _toastObj.SetActive(false);
                }
            }

            // Rolling SP counter + pop
            if (_spText != null)
            {
                if (Mathf.Abs(_displayedSp - _targetSp) > 0.5f)
                {
                    float speed = Mathf.Max(45f, Mathf.Abs(_targetSp - _displayedSp) * 10f);
                    _displayedSp = Mathf.MoveTowards(_displayedSp, _targetSp, speed * dt);
                    _spText.text = Mathf.RoundToInt(_displayedSp).ToString();
                }
                else if (_displayedSp != _targetSp)
                {
                    _displayedSp = _targetSp;
                    _spText.text = _targetSp.ToString();
                }

                if (_spPopTimer > 0f && _spPillRt != null)
                {
                    _spPopTimer = Mathf.Max(0f, _spPopTimer - dt);
                    float s = 1f + 0.12f * Mathf.Sin((_spPopTimer / 0.18f) * Mathf.PI);
                    _spPillRt.localScale = new Vector3(s, s, 1f);
                }
            }

            // Lives pill punch + damage vignette fade
            if (_livesPopTimer > 0f && _livesPillRt != null)
            {
                _livesPopTimer = Mathf.Max(0f, _livesPopTimer - dt);
                float s = 1f + 0.22f * Mathf.Sin((_livesPopTimer / 0.24f) * Mathf.PI);
                _livesPillRt.localScale = new Vector3(s, s, 1f);
            }

            if (_vignetteTimer > 0f && _damageVignetteImg != null)
            {
                _vignetteTimer = Mathf.Max(0f, _vignetteTimer - dt);
                float t = _vignetteTimer / 0.34f;
                _damageVignetteImg.color = new Color(0.92f, 0.14f, 0.18f, 0.36f * t);
                if (_vignetteTimer <= 0f) _damageVignetteImg.gameObject.SetActive(false);
            }

            // Gentle CTA pulse on START W# button during Prep (color glow + label pulse without fighting CasualButtonJuice)
            if (_nextWaveTitleText != null && _nextWaveBtnFace != null && gameManager != null && gameManager.Phase == GamePhase.Prep)
            {
                float s01 = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
                float pulse = 1f + 0.04f * s01;
                _nextWaveTitleText.transform.localScale = new Vector3(pulse, pulse, 1f);
                SetArcadeButtonColor(_nextWaveBtnFace, Color.Lerp(
                    new Color(0.086f, 0.639f, 0.290f, 1f),
                    new Color(0.165f, 0.800f, 0.388f, 1f),
                    s01));
            }
            else if (_nextWaveTitleText != null && _nextWaveTitleText.transform.localScale != Vector3.one)
            {
                _nextWaveTitleText.transform.localScale = Vector3.one;
            }

            // Overlay OutBack pop-in transitions
            TickOverlayTransition(_titleOverlay, _titleCardRt, _titleCg, ref _titlePopTimer, dt);
            TickOverlayTransition(_resultOverlay, _resultCardRt, _resultCg, ref _resultPopTimer, dt);

            // Center Milestone Banner animation
            TickMilestoneBanner(dt);

            UpdateBossBar();
            UpdateInspectorSkillCooldowns();
        }

        private static void TickOverlayTransition(GameObject overlay, RectTransform cardRt, CanvasGroup cg, ref float timer, float dt)
        {
            if (overlay == null || !overlay.activeSelf || cardRt == null || cg == null || timer <= 0f) return;
            timer = Mathf.Max(0f, timer - dt);
            float p = 1f - (timer / 0.26f);
            float s = Mathf.LerpUnclamped(0.84f, 1.0f, Ease.OutBack(p));
            cardRt.localScale = new Vector3(s, s, 1f);
            cg.alpha = Ease.OutCubic(p);
        }

        public void ShowMilestoneBanner(string title, string subtitle, Color accent)
        {
            EnsureBuilt();
            if (_milestoneObj == null) return;
            _milestoneTitleText.text = title;
            _milestoneTitleText.color = accent;
            _milestoneSubText.text = subtitle;
            _milestoneElapsed = 0f;
            _milestoneDuration = 1.55f;
            _milestoneObj.SetActive(true);
            _milestoneRt.localScale = new Vector3(0.7f, 0.7f, 1f);
            _milestoneCg.alpha = 0f;
        }

        private void TickMilestoneBanner(float dt)
        {
            if (_milestoneObj == null || !_milestoneObj.activeSelf) return;
            _milestoneElapsed += dt;
            if (_milestoneElapsed >= _milestoneDuration)
            {
                _milestoneObj.SetActive(false);
                return;
            }

            float inDur = 0.26f;
            float outStart = _milestoneDuration - 0.24f;
            if (_milestoneElapsed < inDur)
            {
                float p = _milestoneElapsed / inDur;
                float s = Mathf.LerpUnclamped(0.68f, 1.0f, Ease.OutBack(p));
                _milestoneRt.localScale = new Vector3(s, s, 1f);
                _milestoneCg.alpha = Ease.OutCubic(p);
            }
            else if (_milestoneElapsed >= outStart)
            {
                float p = (_milestoneElapsed - outStart) / 0.24f;
                float s = Mathf.Lerp(1.0f, 0.90f, p);
                _milestoneRt.localScale = new Vector3(s, s, 1f);
                _milestoneCg.alpha = 1f - p;
            }
            else
            {
                _milestoneRt.localScale = Vector3.one;
                _milestoneCg.alpha = 1f;
            }
        }

        public void ShowToast(string msg, Color accentColor)
        {
            EnsureBuilt();
            if (_toastObj == null) return;
            _toastText.text = msg;
            _toastText.color = accentColor;
            bool bossVisible = _bossBarObj != null && _bossBarObj.activeSelf;
            _toastRect.anchoredPosition = new Vector2(0f, bossVisible ? -138f : -88f);
            _toastObj.SetActive(true);
            _toastTimer = 2.4f;
        }

        public void ShowTowerTooltip(TowerType type)
        {
            EnsureBuilt();
            ResolveDependencies();
            if (_tooltipObj == null || gameManager == null || gameManager.Economy == null) return;

            if (_tooltipCardRt != null)
            {
                bool inspectorOpen = _inspectorObj != null && _inspectorObj.activeSelf;
                _tooltipCardRt.anchoredPosition = new Vector2(0f, inspectorOpen ? 276f : 156f);
            }
            _tooltipObj.SetActive(true);
            _tooltipActionDescText.gameObject.SetActive(false);
            _tooltipStatsText.gameObject.SetActive(true);
            _tooltipRoleBg.gameObject.SetActive(true);

            if (_catalog != null)
            {
                _tooltipIcon.gameObject.SetActive(true);
                _tooltipIcon.sprite = _catalog.GetTowerSprite(type);
            }

            Color accent = GameSpriteCatalog.GetTowerAccentColor(type);
            int lv = gameManager.Economy.GetPowerUpLevel(type);
            int nextLv = Mathf.Min(EconomyState.MaxPowerUpLevel, lv + 1);
            int cost = gameManager.Economy.GetPowerUpCost(type);

            _tooltipTitleText.text = $"{type.ToString().ToUpper()} TOWER";
            _tooltipTitleText.color = InkDark;
            _tooltipRoleBg.color = accent;
            _tooltipRoleText.text = TowerSkillDatabase.GetTowerRoleTag(type);

            float dmgNow = TowerStatsTable.GetDamage(type, lv, 1);
            float cdNow = TowerStatsTable.GetCooldown(type, lv, 1);
            float rngNow = TowerStatsTable.GetRange(type, lv);
            if (cost < 0)
            {
                _tooltipStatsText.text = $"LV.{lv} (MAX)  ·  DMG {dmgNow:0.0}  ·  CD {cdNow:0.00}s  ·  RNG {rngNow:0.0}";
            }
            else
            {
                float dmgNext = TowerStatsTable.GetDamage(type, nextLv, 1);
                float cdNext = TowerStatsTable.GetCooldown(type, nextLv, 1);
                _tooltipStatsText.text = $"LV.{lv} -> LV.{nextLv} ({cost} SP)  ·  DMG {dmgNow:0.0} -> {dmgNext:0.0}  ·  CD {cdNow:0.00}s -> {cdNext:0.00}s  ·  RNG {rngNow:0.0}";
            }

            TowerSkillDefinition[] skills = TowerSkillDatabase.GetSkills(type);
            for (int i = 0; i < 3; i++)
            {
                _tooltipSkillRows[i].SetActive(true);
                _tooltipSkillBadges[i].color = i == 0
                    ? new Color(0.13f, 0.68f, 0.36f, 1f)
                    : (i == 1 ? new Color(0.12f, 0.54f, 0.92f, 1f) : new Color(0.66f, 0.30f, 0.90f, 1f));
                _tooltipSkillBadgeTexts[i].text = $"★{skills[i].UnlockPip}";
                _tooltipSkillNameTexts[i].text = $"{skills[i].Name} ({skills[i].CooldownSeconds:0.0}s)";
                _tooltipSkillDescTexts[i].text = skills[i].ShortDescription;
            }
        }

        public void ShowActionTooltip(string title, string badgeText, Color badgeColor, string description)
        {
            EnsureBuilt();
            if (_tooltipObj == null) return;

            if (_tooltipCardRt != null)
            {
                bool inspectorOpen = _inspectorObj != null && _inspectorObj.activeSelf;
                _tooltipCardRt.anchoredPosition = new Vector2(0f, inspectorOpen ? 276f : 156f);
            }
            _tooltipObj.SetActive(true);
            _tooltipIcon.gameObject.SetActive(false);
            _tooltipStatsText.gameObject.SetActive(false);
            for (int i = 0; i < 3; i++) _tooltipSkillRows[i].SetActive(false);

            _tooltipRoleBg.gameObject.SetActive(true);
            _tooltipRoleBg.color = badgeColor;
            _tooltipRoleText.text = badgeText;
            _tooltipTitleText.text = title;
            _tooltipTitleText.color = InkDark;

            _tooltipActionDescText.gameObject.SetActive(true);
            _tooltipActionDescText.text = description;
        }

        public void HideTooltip()
        {
            _pinnedTooltipTower = null;
            if (_tooltipObj != null)
            {
                _tooltipObj.SetActive(false);
            }
        }

        public void Refresh()
        {
            EnsureBuilt();
            ResolveDependencies();
            if (gameManager == null || gameManager.Economy == null) return;

            EconomyState eco = gameManager.Economy;
            GamePhase phase = gameManager.Phase;

            if (phase != GamePhase.Prep && phase != GamePhase.Combat)
            {
                HideTooltip();
            }

            if (phase == GamePhase.Prep && gameManager.CurrentWave == 1 && !gameManager.IsChallengeMode && !gameManager.IsEndless)
            {
                _scoreSubmittedThisRun = false;
            }

            bool showTitle = phase == GamePhase.Title;
            _titleOverlay.SetActive(showTitle);
            if (showTitle)
            {
                if (!_wasTitleVisible)
                {
                    _titlePopTimer = 0.26f;
                    if (_titleCardRt != null) _titleCardRt.localScale = new Vector3(0.84f, 0.84f, 1f);
                    if (_titleCg != null) _titleCg.alpha = 0f;
                }
                RefreshLeaderboardTable();
            }
            _wasTitleVisible = showTitle;

            bool isResult = phase == GamePhase.Victory || phase == GamePhase.GameOver;
            _resultOverlay.SetActive(isResult);
            if (isResult && !_wasResultVisible)
            {
                _resultPopTimer = 0.26f;
                if (_resultCardRt != null) _resultCardRt.localScale = new Vector3(0.84f, 0.84f, 1f);
                if (_resultCg != null) _resultCg.alpha = 0f;
            }
            _wasResultVisible = isResult;

            if (isResult)
            {
                bool win = phase == GamePhase.Victory;
                int clearedWave = win ? gameManager.CurrentWave : gameManager.ClearedWaves;
                string badge = LeaderboardScoreCalculator.GetModeBadge(clearedWave, gameManager.IsChallengeMode, gameManager.IsEndless);
                long runScore = LeaderboardScoreCalculator.CalculateScore(clearedWave, eco.Lives, gameManager.TotalSpEarned);

                if (win)
                {
                    bool firstCampaignWin = !gameManager.IsChallengeMode && !gameManager.IsEndless && gameManager.CurrentWave <= WaveDatabase.TotalCampaignWaves;
                    _resultTitleText.text = firstCampaignWin ? "CAMPAIGN VICTORY!" : "APEX VICTORY!";
                    _resultTitleText.color = firstCampaignWin ? new Color(0.086f, 0.639f, 0.290f, 1f) : new Color(0.961f, 0.620f, 0.043f, 1f);
                    _resultDescText.text = firstCampaignWin
                        ? $"ALL {WaveDatabase.TotalCampaignWaves} WAVES CLEARED! REGISTER OR TRY EXTREME +10W (51-60)?"
                        : $"ALL {WaveDatabase.TotalChallengeWaves} WAVES CONQUERED! REGISTER OR ENTER ENDLESS W61+?";
                    if (_endlessBtnText != null)
                        _endlessBtnText.text = firstCampaignWin ? "CHALLENGE +10W" : "ENDLESS W61+";
                }
                else
                {
                    _resultTitleText.text = "GAME OVER";
                    _resultTitleText.color = new Color(0.863f, 0.149f, 0.149f, 1f);
                    _resultDescText.text = $"DEFENSE FALLEN AT WAVE {gameManager.CurrentWave}  (CLEARED W{clearedWave})";
                }

                if (_resultStatsText != null)
                {
                    int pipDisp = Mathf.Max(1, gameManager.PeakMaxPip);
                    _resultStatsText.text = $"SCORE {runScore:N0}   ·   {badge}   ·   <color=#EF4444>♥</color>{eco.Lives}   ·   <color=#D97706>★</color>{pipDisp}   ·   {(int)gameManager.RunPlayTimeSeconds}s";
                }

                if (_nicknameInput != null && string.IsNullOrEmpty(_nicknameInput.text))
                {
                    _nicknameInput.SetTextWithoutNotify(LeaderboardService.GetSavedNickname());
                }

                if (_submitScoreBtn != null)
                {
                    bool busy = _leaderboardService != null && _leaderboardService.IsBusy;
                    _submitScoreBtn.interactable = !_scoreSubmittedThisRun && !busy;
                    SetArcadeButtonColor(_submitScoreBtnFace, _scoreSubmittedThisRun
                        ? new Color(0.39f, 0.45f, 0.55f, 1f)
                        : new Color(0.114f, 0.549f, 0.973f, 1f));
                    _submitScoreBtnText.text = _scoreSubmittedThisRun ? "REGISTERED" : (busy ? "SAVING..." : "REGISTER RANK");
                }

                _endlessBtnObj.SetActive(win);
            }

            string waveCap = gameManager.IsEndless
                ? "INF"
                : (gameManager.IsChallengeMode ? WaveDatabase.TotalChallengeWaves.ToString() : WaveDatabase.TotalCampaignWaves.ToString());
            _waveText.text = $"WAVE {gameManager.CurrentWave}/{waveCap}";

            if (_lastObservedLives >= 0 && eco.Lives < _lastObservedLives)
            {
                _livesPopTimer = 0.24f;
                _vignetteTimer = 0.34f;
                if (_damageVignetteImg != null) _damageVignetteImg.gameObject.SetActive(true);
            }
            _lastObservedLives = eco.Lives;
            _livesText.text = eco.Lives.ToString();

            if (eco.Sp > _targetSp)
            {
                _spPopTimer = 0.18f;
            }
            else if (eco.Sp < _targetSp && eco.Sp == EconomyState.StartingSp)
            {
                _displayedSp = eco.Sp;
                _spText.text = eco.Sp.ToString();
            }
            _targetSp = eco.Sp;

            bool isBoss = WaveDatabase.GetWave(gameManager.CurrentWave).IsBossWave;
            if (phase == GamePhase.Prep)
            {
                int relocCost = eco.GetNextRelocateCost();
                _phaseMoveBg.color = new Color(0.114f, 0.549f, 0.973f, 1f);
                _phaseMoveText.text = relocCost == 0
                    ? "PREP  ·  <color=#86EFAC>MOVE FREE (1)</color>"
                    : $"PREP  ·  MOVE {relocCost} SP";
            }
            else if (phase == GamePhase.Combat)
            {
                _phaseMoveBg.color = isBoss ? new Color(0.863f, 0.149f, 0.149f, 1f) : new Color(0.918f, 0.345f, 0.047f, 1f);
                _phaseMoveText.text = isBoss ? "BOSS WAVE!  ·  LOCKED" : "COMBAT  ·  LOCKED";
            }
            else
            {
                _phaseMoveBg.color = new Color(0.200f, 0.255f, 0.333f, 1f);
                _phaseMoveText.text = phase == GamePhase.Title ? "LOBBY  ·  LEADERBOARD" : phase.ToString().ToUpper();
            }

            bool muted = _audioManager != null && _audioManager.IsMuted;
            SetArcadeButtonColor(_muteBtnFace, muted ? new Color(0.75f, 0.24f, 0.28f, 1f) : new Color(0.086f, 0.639f, 0.353f, 1f));
            if (_muteIconImg != null && _catalog != null)
            {
                _muteIconImg.sprite = muted ? _catalog.UiIconSoundOff : _catalog.UiIconSoundOn;
            }

            _speedBtnText.text = $"{gameManager.GameSpeed}X";
            SetArcadeButtonColor(_speedBtnFace, gameManager.GameSpeed == 2
                ? new Color(0.961f, 0.620f, 0.043f, 1f)
                : new Color(0.231f, 0.318f, 0.459f, 1f));

            // Power-up framed cards
            bool inMatch = phase == GamePhase.Prep || phase == GamePhase.Combat;
            for (int i = 0; i < 5; i++)
            {
                var t = (TowerType)i;
                int lv = eco.GetPowerUpLevel(t);
                int cost = eco.GetPowerUpCost(t);
                Color accent = GameSpriteCatalog.GetTowerAccentColor(t);

                _powerLvTexts[i].text = $"LV.{lv}";
                for (int d = 0; d < 5; d++)
                {
                    _powerLvBars[i, d].color = d < lv ? accent : new Color(0.169f, 0.224f, 0.310f, 1f);
                }

                if (cost < 0)
                {
                    _powerCostTexts[i].text = "MAX";
                    _powerCostTexts[i].color = new Color(0.290f, 0.871f, 0.502f, 1f);
                    _powerBtns[i].interactable = false;
                    _powerCardBorders[i].color = new Color(0.290f, 0.871f, 0.502f, 0.60f);
                    _powerCardFills[i].color = new Color(0.118f, 0.173f, 0.263f, 1f);
                }
                else
                {
                    _powerCostTexts[i].text = $"{cost} SP";
                    bool afford = inMatch && eco.Sp >= cost;
                    _powerBtns[i].interactable = afford;
                    _powerCostTexts[i].color = afford ? new Color(0.992f, 0.878f, 0.278f, 1f) : SlateMuted;
                    _powerCardBorders[i].color = afford
                        ? new Color(accent.r, accent.g, accent.b, 0.78f)
                        : new Color(0.165f, 0.224f, 0.322f, 1f);
                    _powerCardFills[i].color = afford
                        ? new Color(0.129f, 0.188f, 0.286f, 1f)
                        : new Color(0.090f, 0.129f, 0.200f, 1f);
                }
            }

            if (_pinnedTooltipTower.HasValue && _tooltipObj != null && _tooltipObj.activeSelf)
            {
                ShowTowerTooltip(_pinnedTooltipTower.Value);
            }

            int shuffleCost = eco.GetNextShuffleCost();
            bool canShuffle = phase == GamePhase.Prep && gameManager.Board.OccupiedCount >= 2 && eco.Sp >= shuffleCost;
            _shuffleBtn.interactable = canShuffle;
            _shuffleCostText.text = $"{shuffleCost} SP";
            _shuffleCostText.color = canShuffle ? new Color(0.996f, 0.941f, 0.541f, 1f) : SlateMuted;
            _shuffleSubText.text = phase == GamePhase.Prep ? "REROLL BOARD" : "PREP ONLY";
            _shuffleSubText.color = phase == GamePhase.Prep ? new Color(0.878f, 0.949f, 1.0f, 1f) : SlateMuted;
            SetArcadeButtonColor(_shuffleBtnFace, phase != GamePhase.Prep
                ? new Color(0.176f, 0.227f, 0.310f, 1f)
                : (canShuffle ? new Color(0.055f, 0.647f, 0.914f, 1f) : new Color(0.200f, 0.290f, 0.388f, 1f)));

            _nextWaveBtn.interactable = phase == GamePhase.Prep;
            _nextWaveTitleText.text = phase == GamePhase.Prep ? $"START W{gameManager.CurrentWave}" : "IN WAVE";
            _nextWaveSubText.text = phase == GamePhase.Prep ? "LAUNCH WAVE" : "BOARD LOCKED";
            _nextWaveSubText.color = phase == GamePhase.Prep ? new Color(0.863f, 0.988f, 0.906f, 1f) : SlateMuted;
            if (phase != GamePhase.Prep)
            {
                SetArcadeButtonColor(_nextWaveBtnFace, new Color(0.176f, 0.227f, 0.310f, 1f));
            }

            int summonCost = eco.GetSummonCost();
            bool canSummon = inMatch && gameManager.Board.HasEmptySlot && eco.Sp >= summonCost;
            _summonBtn.interactable = canSummon;
            _summonCostText.text = gameManager.Board.HasEmptySlot ? $"{summonCost} SP" : "FULL";
            SetArcadeButtonColor(_summonBtnFace, canSummon
                ? new Color(0.961f, 0.620f, 0.043f, 1f)
                : new Color(0.392f, 0.290f, 0.165f, 1f));

            RefreshInspector();
            UpdateBossBar();
        }

        private void HandleInspectedChanged(int _)
        {
            RefreshInspector();
        }

        private void RefreshInspector()
        {
            if (_inspectorObj == null || gameManager == null || _dragController == null) return;
            int slot = _dragController.InspectedSlot;
            bool inMatch = gameManager.Phase == GamePhase.Prep || gameManager.Phase == GamePhase.Combat;
            TowerUnit unit = inMatch && slot >= 0 ? gameManager.Board.GetSlot(slot) : null;

            if (unit == null)
            {
                _inspectorObj.SetActive(false);
                return;
            }

            _inspectorObj.SetActive(true);
            if (_catalog != null)
            {
                _inspectorIcon.sprite = _catalog.GetTowerSprite(unit.Type);
            }

            int lv = gameManager.Economy.GetPowerUpLevel(unit.Type);
            float dmg = TowerStatsTable.GetDamage(unit.Type, lv, unit.Pip);
            float rng = TowerStatsTable.GetRange(unit.Type, lv);
            string pipStr = unit.Pip >= 7 ? "★7" : $"{unit.Pip}-PIP";
            _inspectorInfoText.text = $"{unit.Type.ToString().ToUpper()} {pipStr}   ·   DMG {dmg:0.0}   ·   RNG {rng:0.0}";

            for (int i = 0; i < 3; i++)
            {
                bool active = (int)unit.Targeting == i;
                SetArcadeButtonColor(_targetModeFaces[i], active
                    ? new Color(0.961f, 0.580f, 0.055f, 1f)
                    : new Color(0.220f, 0.294f, 0.420f, 1f));
            }

            UpdateInspectorSkillCooldowns();
        }

        private void UpdateInspectorSkillCooldowns()
        {
            if (_inspectorObj == null || !_inspectorObj.activeSelf || gameManager == null || _dragController == null) return;
            int slot = _dragController.InspectedSlot;
            if (slot < 0) return;

            TowerUnit unit = gameManager.Board.GetSlot(slot);
            TowerEntityView view = gameManager.GetTowerView(slot);
            if (unit == null) return;

            TowerSkillDefinition[] skills = TowerSkillDatabase.GetSkills(unit.Type);
            for (int s = 0; s < 3; s++)
            {
                bool unlocked = TowerSkillDatabase.IsSkillUnlocked(unit.Pip, s);
                if (!unlocked)
                {
                    _skillChipBgs[s].color = new Color(0.145f, 0.192f, 0.275f, 1f);
                    _skillChipTexts[s].text = $"★{skills[s].UnlockPip} {skills[s].Name}  [LOCKED]";
                    _skillChipTexts[s].color = SlateMuted;
                }
                else
                {
                    float rem = view != null ? view.GetSkillRemainingCooldown(s) : 0f;
                    bool ready = rem <= 0.05f;
                    _skillChipBgs[s].color = ready
                        ? new Color(0.086f, 0.639f, 0.290f, 1f)
                        : new Color(0.114f, 0.431f, 0.780f, 1f);
                    _skillChipTexts[s].text = ready
                        ? $"★{skills[s].UnlockPip} {skills[s].Name}  [READY]"
                        : $"★{skills[s].UnlockPip} {skills[s].Name}  [{rem:0.0}s]";
                    _skillChipTexts[s].color = Color.white;
                }
            }
        }

        private void UpdateBossBar()
        {
            if (_bossBarObj == null) return;
            BalloonEntityView boss = _balloonManager != null && gameManager != null && gameManager.Phase == GamePhase.Combat
                ? _balloonManager.GetActiveBoss()
                : null;

            if (boss == null)
            {
                if (_bossBarObj.activeSelf) _bossBarObj.SetActive(false);
                return;
            }

            if (!_bossBarObj.activeSelf)
            {
                _bossBarObj.SetActive(true);
                _bossGhostRatio = 1f;
            }
            float ratio = Mathf.Clamp01(boss.CurrentHp / Mathf.Max(1f, boss.MaxHp));
            _bossFillImg.fillAmount = Mathf.Lerp(_bossFillImg.fillAmount, ratio, Mathf.Clamp01(Time.unscaledDeltaTime * 16f));
            if (_bossGhostRatio < ratio) _bossGhostRatio = ratio;
            else _bossGhostRatio = Mathf.MoveTowards(_bossGhostRatio, ratio, Time.unscaledDeltaTime * 0.65f);
            if (_bossGhostFillImg != null) _bossGhostFillImg.fillAmount = _bossGhostRatio;

            _bossFillImg.color = boss.Tier == BalloonTier.Zomg
                ? new Color(0.133f, 0.773f, 0.369f, 1f)
                : (boss.Tier == BalloonTier.Bfb ? new Color(0.922f, 0.220f, 0.278f, 1f) : new Color(0.149f, 0.651f, 0.961f, 1f));
            _bossLabelText.text = $"{BalloonLayerLogic.GetBossDisplayName(boss.Tier)}   {Mathf.CeilToInt(boss.CurrentHp):N0} / {Mathf.CeilToInt(boss.MaxHp):N0}";
        }

        private void ResolveDependencies()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (_audioManager == null) _audioManager = FindFirstObjectByType<AudioManager>();
            if (_balloonManager == null) _balloonManager = FindFirstObjectByType<BalloonManager>();
            if (_dragController == null) _dragController = FindFirstObjectByType<DragInputController>();
            if (_leaderboardService == null) _leaderboardService = FindFirstObjectByType<LeaderboardService>();
            if (_leaderboardService == null && gameManager != null)
            {
                _leaderboardService = gameManager.gameObject.AddComponent<LeaderboardService>();
            }
            if (_catalog == null && gameManager != null) _catalog = gameManager.SpriteCatalog;
            if (gameManager != null && _floatingTexts != null)
            {
                gameManager.SetFloatingTextManager(_floatingTexts);
            }
        }

        private void EnsureBuilt()
        {
            if (_built) return;
            _built = true;

            LoadFontsAndMaterials();
            _cleanRounded = CreateAntiAliasedRoundedSprite(48, 12f, new Vector4(14f, 14f, 14f, 14f));
            _cleanCapsule = CreateAntiAliasedRoundedSprite(32, 11f, new Vector4(12f, 12f, 12f, 12f));
            _cleanCircle = CreateAntiAliasedRoundedSprite(64, 30f, Vector4.zero);
            _fallbackFlat = CreateFlatSprite();

            ResolveDependencies();
            BuildFloatingTextLayer();
            BuildDamageVignette();
            BuildTopBar();
            BuildBossHpBar();
            BuildTowerInspectorBar();
            BuildBottomBar();
            BuildTooltipPopup();
            BuildToastBanner();
            BuildMilestoneBanner();
            BuildTitleOverlay();
            BuildResultOverlay();
        }

        private void LoadFontsAndMaterials()
        {
            _displayFont = Resources.Load<TMP_FontAsset>("Fonts/Font_Display_SDF");
            if (_displayFont == null) _displayFont = TMP_Settings.defaultFontAsset;

            _uiBoldFont = Resources.Load<TMP_FontAsset>("Fonts/Font_UiBold_SDF");
            if (_uiBoldFont == null) _uiBoldFont = _displayFont;

            _uiSemiFont = Resources.Load<TMP_FontAsset>("Fonts/Font_UiSemi_SDF");
            if (_uiSemiFont == null) _uiSemiFont = _uiBoldFont;

            if (_displayFont != null && _displayFont.material != null)
            {
                _displayOutlineMat = new Material(_displayFont.material);
                ConfigureOutlineMaterial(_displayOutlineMat, 0.22f, 0.65f, -0.48f, 0.12f, 0.20f);
            }

            if (_uiBoldFont != null && _uiBoldFont.material != null)
            {
                _uiBoldOutlineMat = new Material(_uiBoldFont.material);
                ConfigureOutlineMaterial(_uiBoldOutlineMat, 0.14f, 0.42f, -0.32f, 0.04f, 0.18f);
            }
        }

        private static void ConfigureOutlineMaterial(
            Material mat,
            float outlineWidth,
            float underlayAlpha,
            float underlayOffsetY,
            float underlayDilate,
            float underlaySoftness)
        {
            mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            if (mat.HasProperty(ShaderUtilities.ID_OutlineWidth)) mat.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
            if (mat.HasProperty(ShaderUtilities.ID_OutlineColor)) mat.SetColor(ShaderUtilities.ID_OutlineColor, OutlineInk);
            if (mat.HasProperty(ShaderUtilities.ID_UnderlayColor)) mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.04f, 0.06f, 0.12f, underlayAlpha));
            if (mat.HasProperty(ShaderUtilities.ID_UnderlayOffsetX)) mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            if (mat.HasProperty(ShaderUtilities.ID_UnderlayOffsetY)) mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, underlayOffsetY);
            if (mat.HasProperty(ShaderUtilities.ID_UnderlayDilate)) mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, underlayDilate);
            if (mat.HasProperty(ShaderUtilities.ID_UnderlaySoftness)) mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, underlaySoftness);
        }

        private void BuildFloatingTextLayer()
        {
            var go = new GameObject("FloatingTextsLayer", typeof(RectTransform), typeof(FloatingTextManager));
            go.transform.SetParent(transform, false);
            StretchFull(go.GetComponent<RectTransform>());
            _floatingTexts = go.GetComponent<FloatingTextManager>();
            _floatingTexts.Initialize(_displayFont, _displayOutlineMat, Camera.main, GetComponent<RectTransform>());
            if (gameManager != null)
            {
                gameManager.SetFloatingTextManager(_floatingTexts);
            }
        }

        private void BuildTopBar()
        {
            RectTransform bar = CreateFramedPanel("TopBar", transform, DockBorder, DockFill, 2f, false, out _);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.offsetMin = new Vector2(16f, -78f);
            bar.offsetMax = new Vector2(-16f, -8f);

            // Left Zone: Wave Pill + Merged Phase/Move Hero Pill
            var leftGo = new GameObject("LeftZone", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            leftGo.transform.SetParent(bar, false);
            var leftRt = leftGo.GetComponent<RectTransform>();
            leftRt.anchorMin = new Vector2(0f, 0.5f);
            leftRt.anchorMax = new Vector2(0f, 0.5f);
            leftRt.pivot = new Vector2(0f, 0.5f);
            leftRt.anchoredPosition = new Vector2(14f, 0f);
            leftRt.sizeDelta = new Vector2(490f, 48f);
            var leftHlg = leftGo.GetComponent<HorizontalLayoutGroup>();
            leftHlg.spacing = 10f;
            leftHlg.childAlignment = TextAnchor.MiddleLeft;
            leftHlg.childControlWidth = false;
            leftHlg.childControlHeight = false;
            leftHlg.childForceExpandWidth = false;
            leftHlg.childForceExpandHeight = false;

            RectTransform wavePill = CreateFramedPanel("WavePill", leftRt, PillBorder, PillFill, 1.5f, false, out _);
            SetLayoutSize(wavePill.gameObject, 184f, 46f);
            _waveText = CreateTmpLabel("WaveText", wavePill, "WAVE 1/50", 22f, TextAlignmentOptions.Midline, Color.white, _displayFont, _displayOutlineMat);
            StretchFull(_waveText.rectTransform);

            RectTransform phaseRt = CreatePanel("PhaseMovePill", leftRt, _cleanCapsule, new Color(0.114f, 0.549f, 0.973f, 1f));
            SetLayoutSize(phaseRt.gameObject, 296f, 46f);
            _phaseMoveBg = phaseRt.GetComponent<UnityEngine.UI.Image>();
            _phaseMoveBg.raycastTarget = false;
            _phaseMoveText = CreateTmpLabel("PhaseMoveText", phaseRt, "PREP  ·  MOVE FREE (1)", 15f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, _uiBoldOutlineMat);
            _phaseMoveText.richText = true;
            StretchFull(_phaseMoveText.rectTransform);
            _phaseMoveText.rectTransform.offsetMin = new Vector2(10f, 0f);
            _phaseMoveText.rectTransform.offsetMax = new Vector2(-10f, 0f);

            // Center Zone: Lives + SP Counters
            var centerGo = new GameObject("CenterZone", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            centerGo.transform.SetParent(bar, false);
            var centerRt = centerGo.GetComponent<RectTransform>();
            centerRt.anchorMin = new Vector2(0.5f, 0.5f);
            centerRt.anchorMax = new Vector2(0.5f, 0.5f);
            centerRt.pivot = new Vector2(0.5f, 0.5f);
            centerRt.anchoredPosition = Vector2.zero;
            centerRt.sizeDelta = new Vector2(310f, 48f);
            var centerHlg = centerGo.GetComponent<HorizontalLayoutGroup>();
            centerHlg.spacing = 12f;
            centerHlg.childAlignment = TextAnchor.MiddleCenter;
            centerHlg.childControlWidth = false;
            centerHlg.childControlHeight = false;
            centerHlg.childForceExpandWidth = false;
            centerHlg.childForceExpandHeight = false;

            _livesPillRt = CreateIconStatPill("LivesPill", centerRt, _catalog != null ? _catalog.UiIconHeart : null,
                "20", null, new Color(1f, 0.42f, 0.42f, 1f), 122f, false, out _livesText);

            _spPillRt = CreateIconStatPill("SpPill", centerRt, _catalog != null ? _catalog.UiIconCoin : null,
                "100", "SP", new Color(0.984f, 0.749f, 0.141f, 1f), 176f, true, out _spText);

            // Right Zone: Mute + Speed + Restart
            var rightGo = new GameObject("RightZone", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rightGo.transform.SetParent(bar, false);
            var rightRt = rightGo.GetComponent<RectTransform>();
            rightRt.anchorMin = new Vector2(1f, 0.5f);
            rightRt.anchorMax = new Vector2(1f, 0.5f);
            rightRt.pivot = new Vector2(1f, 0.5f);
            rightRt.anchoredPosition = new Vector2(-14f, 0f);
            rightRt.sizeDelta = new Vector2(264f, 48f);
            var rightHlg = rightGo.GetComponent<HorizontalLayoutGroup>();
            rightHlg.spacing = 8f;
            rightHlg.childAlignment = TextAnchor.MiddleRight;
            rightHlg.childControlWidth = false;
            rightHlg.childControlHeight = false;
            rightHlg.childForceExpandWidth = false;
            rightHlg.childForceExpandHeight = false;

            UnityEngine.UI.Button muteBtn = CreateArcadeButton("MuteBtn", rightRt, string.Empty, 16f, new Color(0.086f, 0.639f, 0.353f, 1f), 50f, 46f, () =>
            {
                _audioManager?.ToggleMute();
                Refresh();
            }, false, out _muteBtnFace, out _);
            var muteIconGo = new GameObject("SoundIcon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            muteIconGo.transform.SetParent(_muteBtnFace.transform, false);
            var muteIconRt = muteIconGo.GetComponent<RectTransform>();
            muteIconRt.anchorMin = new Vector2(0.5f, 0.5f);
            muteIconRt.anchorMax = new Vector2(0.5f, 0.5f);
            muteIconRt.sizeDelta = new Vector2(26f, 26f);
            _muteIconImg = muteIconGo.GetComponent<UnityEngine.UI.Image>();
            _muteIconImg.preserveAspect = true;
            _muteIconImg.raycastTarget = false;
            if (_catalog != null) _muteIconImg.sprite = _catalog.UiIconSoundOn;

            CreateArcadeButton("SpeedBtn", rightRt, "1X", 21f, new Color(0.231f, 0.318f, 0.459f, 1f), 76f, 46f,
                () => gameManager?.ToggleSpeed(), true, out _speedBtnFace, out _speedBtnText);

            CreateArcadeButton("RestartBtn", rightRt, "RESTART", 15f, new Color(0.231f, 0.286f, 0.388f, 1f), 122f, 46f,
                () => gameManager?.StartNewGame(), false, out _, out _);
        }

        private RectTransform CreateIconStatPill(
            string objName,
            Transform parent,
            Sprite iconSprite,
            string initialText,
            string unitSuffix,
            Color textColor,
            float width,
            bool rightAlignVal,
            out TextMeshProUGUI label)
        {
            RectTransform pill = CreateFramedPanel(objName, parent, PillBorder, PillFill, 1.5f, false, out _);
            SetLayoutSize(pill.gameObject, width, 46f);

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            iconGo.transform.SetParent(pill, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(12f, 0f);
            iconRt.sizeDelta = new Vector2(28f, 28f);
            var img = iconGo.GetComponent<UnityEngine.UI.Image>();
            img.sprite = iconSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            float rightPad = string.IsNullOrEmpty(unitSuffix) ? -12f : -40f;
            TextAlignmentOptions valAlign = rightAlignVal ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
            label = CreateTmpLabel("Val", pill, initialText, 26f, valAlign, textColor, _displayFont, _displayOutlineMat);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(46f, 0f);
            label.rectTransform.offsetMax = new Vector2(rightPad, 0f);

            if (!string.IsNullOrEmpty(unitSuffix))
            {
                TextMeshProUGUI unitTxt = CreateTmpLabel("Unit", pill, unitSuffix, 13f, TextAlignmentOptions.MidlineRight, new Color(0.796f, 0.835f, 0.882f, 1f), _uiBoldFont, null);
                unitTxt.rectTransform.anchorMin = new Vector2(1f, 0f);
                unitTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
                unitTxt.rectTransform.pivot = new Vector2(1f, 0.5f);
                unitTxt.rectTransform.offsetMin = new Vector2(-38f, 0f);
                unitTxt.rectTransform.offsetMax = new Vector2(-12f, 0f);
            }

            return pill;
        }

        private void BuildBossHpBar()
        {
            RectTransform bar = CreateFramedPanel("BossHpBar", transform, DockBorder, new Color(0.059f, 0.090f, 0.165f, 0.96f), 2f, true, out _);
            bar.anchorMin = new Vector2(0.5f, 1f);
            bar.anchorMax = new Vector2(0.5f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(0f, -86f);
            bar.sizeDelta = new Vector2(620f, 44f);
            _bossBarObj = bar.gameObject;

            var ghostGo = new GameObject("GhostFill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            ghostGo.transform.SetParent(bar, false);
            var ghostRt = ghostGo.GetComponent<RectTransform>();
            ghostRt.anchorMin = Vector2.zero;
            ghostRt.anchorMax = Vector2.one;
            ghostRt.offsetMin = new Vector2(8f, 7f);
            ghostRt.offsetMax = new Vector2(-8f, -7f);
            _bossGhostFillImg = ghostGo.GetComponent<UnityEngine.UI.Image>();
            _bossGhostFillImg.sprite = _cleanCapsule;
            _bossGhostFillImg.type = UnityEngine.UI.Image.Type.Filled;
            _bossGhostFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            _bossGhostFillImg.color = new Color(1f, 0.96f, 0.72f, 0.90f);
            _bossGhostFillImg.raycastTarget = false;

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            fillGo.transform.SetParent(bar, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(8f, 7f);
            fillRt.offsetMax = new Vector2(-8f, -7f);
            _bossFillImg = fillGo.GetComponent<UnityEngine.UI.Image>();
            _bossFillImg.sprite = _cleanCapsule;
            _bossFillImg.type = UnityEngine.UI.Image.Type.Filled;
            _bossFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            _bossFillImg.color = new Color(0.92f, 0.22f, 0.28f, 1f);
            _bossFillImg.raycastTarget = false;

            _bossLabelText = CreateTmpLabel("BossLabel", bar, "MOAB BOSS  90 / 90", 21f, TextAlignmentOptions.Midline, Color.white, _displayFont, _displayOutlineMat);
            StretchFull(_bossLabelText.rectTransform);
            _bossBarObj.SetActive(false);
        }

        private void BuildTowerInspectorBar()
        {
            RectTransform bar = CreateFramedPanel("TowerInspector", transform, DockBorder, DockFill, 2f, false, out _);
            bar.anchorMin = new Vector2(0.5f, 0f);
            bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 154f);
            bar.sizeDelta = new Vector2(920f, 112f);
            _inspectorObj = bar.gameObject;

            // Top row: Icon + Info + Targeting buttons
            var topRow = new GameObject("TopRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            topRow.transform.SetParent(bar, false);
            var topRt = topRow.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 0.5f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.offsetMin = new Vector2(16f, 2f);
            topRt.offsetMax = new Vector2(-16f, -8f);

            var topLayout = topRow.GetComponent<HorizontalLayoutGroup>();
            topLayout.spacing = 10f;
            topLayout.childAlignment = TextAnchor.MiddleLeft;
            topLayout.childControlWidth = false;
            topLayout.childControlHeight = false;
            topLayout.childForceExpandWidth = false;
            topLayout.childForceExpandHeight = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            iconGo.transform.SetParent(topRt, false);
            SetLayoutSize(iconGo, 44f, 44f);
            _inspectorIcon = iconGo.GetComponent<UnityEngine.UI.Image>();
            _inspectorIcon.preserveAspect = true;
            _inspectorIcon.raycastTarget = false;

            _inspectorInfoText = CreateTmpLabel("Info", topRt, "DART 1-PIP  ·  DMG 1.0  ·  RNG 3.2", 19f, TextAlignmentOptions.MidlineLeft, Color.white, _uiBoldFont, _uiBoldOutlineMat);
            SetLayoutSize(_inspectorInfoText.gameObject, 510f, 44f);

            var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(topRt, false);
            spacer.GetComponent<LayoutElement>().flexibleWidth = 1f;

            var modes = new[] { TargetingMode.First, TargetingMode.Strong, TargetingMode.Close };
            string[] modeNames = { "FIRST", "STRONG", "CLOSE" };
            for (int i = 0; i < 3; i++)
            {
                TargetingMode mode = modes[i];
                CreateArcadeButton($"Target_{modeNames[i]}", topRt, modeNames[i], 15f, new Color(0.220f, 0.294f, 0.420f, 1f), 96f, 40f, () =>
                {
                    if (_dragController != null && gameManager != null)
                    {
                        gameManager.SetTowerTargeting(_dragController.InspectedSlot, mode);
                    }
                }, false, out _targetModeFaces[i], out _);
            }

            // Bottom row: 3 Equal-Width Skill Chips
            var skillRow = new GameObject("SkillRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            skillRow.transform.SetParent(bar, false);
            var skillRt = skillRow.GetComponent<RectTransform>();
            skillRt.anchorMin = new Vector2(0f, 0f);
            skillRt.anchorMax = new Vector2(1f, 0.5f);
            skillRt.offsetMin = new Vector2(16f, 10f);
            skillRt.offsetMax = new Vector2(-16f, -4f);

            var skillLayout = skillRow.GetComponent<HorizontalLayoutGroup>();
            skillLayout.spacing = 10f;
            skillLayout.childAlignment = TextAnchor.MiddleCenter;
            skillLayout.childControlWidth = true;
            skillLayout.childControlHeight = true;
            skillLayout.childForceExpandWidth = true;
            skillLayout.childForceExpandHeight = true;

            for (int s = 0; s < 3; s++)
            {
                RectTransform chip = CreatePanel($"SkillChip_{s}", skillRt, _cleanRounded, new Color(0.145f, 0.192f, 0.275f, 1f));
                _skillChipBgs[s] = chip.GetComponent<UnityEngine.UI.Image>();
                _skillChipBgs[s].raycastTarget = false;
                _skillChipTexts[s] = CreateTmpLabel("Label", chip, "★3 Skill  [LOCKED]", 14f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, _uiBoldOutlineMat);
                StretchFull(_skillChipTexts[s].rectTransform);
                _skillChipTexts[s].rectTransform.offsetMin = new Vector2(8f, 0f);
                _skillChipTexts[s].rectTransform.offsetMax = new Vector2(-8f, 0f);
            }

            _inspectorObj.SetActive(false);
        }

        private void BuildBottomBar()
        {
            // Width = 1920 - 32 = 1888px; inner = 1888 - 28 = 1860px
            // 5 Cards (5*208 + 4*10 = 1080) + Divider (2 + 20 = 22) + Actions (192 + 10 + 252 + 10 + 294 = 758) => 1860px exact
            RectTransform bar = CreateFramedPanel("BottomBar", transform, DockBorder, DockFill, 2f, false, out _);
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.offsetMin = new Vector2(16f, 8f);
            bar.offsetMax = new Vector2(-16f, 146f);

            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 10, 10);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            string[] names = { "DART", "BOMB", "ICE", "BOLT", "JOKER" };

            for (int i = 0; i < 5; i++)
            {
                TowerType type = (TowerType)i;
                Color accent = GameSpriteCatalog.GetTowerAccentColor(type);

                RectTransform cardRt = CreateFramedPanel(
                    $"PowerUp_{names[i]}",
                    bar,
                    new Color(accent.r, accent.g, accent.b, 0.78f),
                    new Color(0.129f, 0.188f, 0.286f, 1f),
                    2f,
                    false,
                    out UnityEngine.UI.Image fillImg);
                SetLayoutSize(cardRt.gameObject, 208f, 116f);

                _powerCardBorders[i] = cardRt.GetComponent<UnityEngine.UI.Image>();
                _powerCardFills[i] = fillImg;

                var btn = cardRt.gameObject.AddComponent<UnityEngine.UI.Button>();
                _powerBtns[i] = btn;
                btn.onClick.AddListener(() => gameManager?.TryPowerUp(type));

                var juice = cardRt.gameObject.AddComponent<CasualButtonJuice>();
                juice.Configure(hovered =>
                {
                    if (hovered)
                    {
                        ShowTowerTooltip(type);
                    }
                    else if (!_pinnedTooltipTower.HasValue)
                    {
                        HideTooltip();
                    }
                });

                // Top colored accent strip inside border
                RectTransform strip = CreatePanel("AccentStrip", cardRt, _fallbackFlat, accent);
                strip.anchorMin = new Vector2(0f, 1f);
                strip.anchorMax = new Vector2(1f, 1f);
                strip.pivot = new Vector2(0.5f, 1f);
                strip.offsetMin = new Vector2(4f, -6f);
                strip.offsetMax = new Vector2(-4f, -2f);
                strip.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

                // Left Icon Well (72x72)
                RectTransform well = CreatePanel("IconWell", cardRt, _cleanRounded, WellFill);
                well.anchorMin = new Vector2(0f, 0.5f);
                well.anchorMax = new Vector2(0f, 0.5f);
                well.pivot = new Vector2(0f, 0.5f);
                well.anchoredPosition = new Vector2(10f, 0f);
                well.sizeDelta = new Vector2(72f, 72f);
                well.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                iconGo.transform.SetParent(well, false);
                var iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0.5f, 0.5f);
                iconRt.anchorMax = new Vector2(0.5f, 0.5f);
                iconRt.sizeDelta = new Vector2(60f, 60f);
                var iconImg = iconGo.GetComponent<UnityEngine.UI.Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                if (_catalog != null) iconImg.sprite = _catalog.GetTowerSprite(type);

                // Tower Name (white crisp Poppins-Bold)
                TextMeshProUGUI title = CreateTmpLabel("Name", cardRt, names[i], 17f, TextAlignmentOptions.MidlineLeft, Color.white, _uiBoldFont, _uiBoldOutlineMat);
                title.rectTransform.anchorMin = new Vector2(0f, 1f);
                title.rectTransform.anchorMax = new Vector2(1f, 1f);
                title.rectTransform.pivot = new Vector2(0f, 1f);
                title.rectTransform.offsetMin = new Vector2(90f, -34f);
                title.rectTransform.offsetMax = new Vector2(-34f, -10f);

                // Top-right '?' Info chip
                var infoGo = new GameObject("InfoBtn", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                infoGo.transform.SetParent(cardRt, false);
                var infoRt = infoGo.GetComponent<RectTransform>();
                infoRt.anchorMin = new Vector2(1f, 1f);
                infoRt.anchorMax = new Vector2(1f, 1f);
                infoRt.pivot = new Vector2(1f, 1f);
                infoRt.anchoredPosition = new Vector2(-8f, -10f);
                infoRt.sizeDelta = new Vector2(24f, 24f);
                var infoImg = infoGo.GetComponent<UnityEngine.UI.Image>();
                infoImg.sprite = _cleanCircle;
                infoImg.type = UnityEngine.UI.Image.Type.Simple;
                infoImg.color = new Color(0.20f, 0.28f, 0.42f, 1f);
                TextMeshProUGUI qTxt = CreateTmpLabel("Q", infoRt, "?", 14f, TextAlignmentOptions.Midline, new Color(0.85f, 0.92f, 1f, 1f), _uiBoldFont, null);
                StretchFull(qTxt.rectTransform);

                infoGo.GetComponent<UnityEngine.UI.Button>().onClick.AddListener(() =>
                {
                    if (_pinnedTooltipTower == type && _tooltipObj.activeSelf)
                    {
                        HideTooltip();
                    }
                    else
                    {
                        _pinnedTooltipTower = type;
                        ShowTowerTooltip(type);
                    }
                });

                // LV.X label
                TextMeshProUGUI lvTxt = CreateTmpLabel("Lv", cardRt, "LV.1", 14f, TextAlignmentOptions.MidlineLeft, new Color(0.796f, 0.835f, 0.882f, 1f), _uiBoldFont, null);
                lvTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
                lvTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
                lvTxt.rectTransform.offsetMin = new Vector2(90f, -56f);
                lvTxt.rectTransform.offsetMax = new Vector2(-10f, -36f);
                _powerLvTexts[i] = lvTxt;

                // 5 Segmented Level Bars
                var barsRow = new GameObject("LvBars", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                barsRow.transform.SetParent(cardRt, false);
                var barsRt = barsRow.GetComponent<RectTransform>();
                barsRt.anchorMin = new Vector2(0f, 1f);
                barsRt.anchorMax = new Vector2(1f, 1f);
                barsRt.offsetMin = new Vector2(90f, -68f);
                barsRt.offsetMax = new Vector2(-10f, -58f);
                var dhlg = barsRow.GetComponent<HorizontalLayoutGroup>();
                dhlg.spacing = 3f;
                dhlg.childAlignment = TextAnchor.MiddleLeft;
                dhlg.childControlWidth = false;
                dhlg.childControlHeight = false;
                dhlg.childForceExpandWidth = false;
                dhlg.childForceExpandHeight = false;

                for (int d = 0; d < 5; d++)
                {
                    var segGo = new GameObject($"Bar_{d}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    segGo.transform.SetParent(barsRt, false);
                    SetLayoutSize(segGo, 18f, 6f);
                    var bImg = segGo.GetComponent<UnityEngine.UI.Image>();
                    bImg.sprite = _cleanCapsule;
                    bImg.type = UnityEngine.UI.Image.Type.Simple;
                    bImg.raycastTarget = false;
                    _powerLvBars[i, d] = bImg;
                }

                // Cost Pill Well
                RectTransform costWell = CreatePanel("CostWell", cardRt, _cleanCapsule, WellFill);
                costWell.anchorMin = new Vector2(0f, 0f);
                costWell.anchorMax = new Vector2(1f, 0f);
                costWell.offsetMin = new Vector2(90f, 10f);
                costWell.offsetMax = new Vector2(-10f, 36f);
                costWell.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

                TextMeshProUGUI costTxt = CreateTmpLabel("Cost", costWell, "100 SP", 15f, TextAlignmentOptions.Midline, new Color(0.992f, 0.878f, 0.278f, 1f), _uiBoldFont, null);
                StretchFull(costTxt.rectTransform);
                _powerCostTexts[i] = costTxt;
            }

            // Crisp Vertical Divider (2x84)
            RectTransform divider = CreatePanel("Divider", bar, _fallbackFlat, DockBorder);
            SetLayoutSize(divider.gameObject, 2f, 84f);
            divider.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            // 1. Shuffle Arcade Button (192x116)
            _shuffleBtn = CreateArcadeButton("ShuffleBtn", bar, string.Empty, 16f, new Color(0.055f, 0.647f, 0.914f, 1f), 192f, 116f,
                () => gameManager?.TryShuffle(), false, out _shuffleBtnFace, out _,
                hovered =>
                {
                    if (hovered)
                        ShowActionTooltip("BOARD SHUFFLE", "PREP ONLY", new Color(0.055f, 0.647f, 0.914f, 1f),
                            "Randomly shuffles all towers across the 16 grid slots. Cost resets to 15 SP after each wave!");
                    else if (!_pinnedTooltipTower.HasValue)
                        HideTooltip();
                });

            var shTop = new GameObject("TopRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            shTop.transform.SetParent(_shuffleBtnFace.transform, false);
            var shTopRt = shTop.GetComponent<RectTransform>();
            shTopRt.anchorMin = new Vector2(0f, 0.58f);
            shTopRt.anchorMax = new Vector2(1f, 0.92f);
            shTopRt.offsetMin = new Vector2(8f, 0f);
            shTopRt.offsetMax = new Vector2(-8f, 0f);
            var shTopHlg = shTop.GetComponent<HorizontalLayoutGroup>();
            shTopHlg.spacing = 6f;
            shTopHlg.childAlignment = TextAnchor.MiddleCenter;
            shTopHlg.childControlWidth = false;
            shTopHlg.childControlHeight = false;
            shTopHlg.childForceExpandWidth = false;
            shTopHlg.childForceExpandHeight = false;

            if (_catalog != null && _catalog.UiIconShuffle != null)
            {
                var shIcon = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                shIcon.transform.SetParent(shTopRt, false);
                SetLayoutSize(shIcon, 22f, 22f);
                var shImg = shIcon.GetComponent<UnityEngine.UI.Image>();
                shImg.sprite = _catalog.UiIconShuffle;
                shImg.preserveAspect = true;
                shImg.raycastTarget = false;
            }

            TextMeshProUGUI shTitle = CreateTmpLabel("Title", shTopRt, "SHUFFLE", 16f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, _uiBoldOutlineMat);
            SetLayoutSize(shTitle.gameObject, 92f, 26f);

            RectTransform shCostPill = CreatePanel("CostPill", _shuffleBtnFace.transform, _cleanCapsule, new Color(0f, 0f, 0f, 0.25f));
            shCostPill.anchorMin = new Vector2(0.16f, 0.30f);
            shCostPill.anchorMax = new Vector2(0.84f, 0.56f);
            shCostPill.offsetMin = Vector2.zero;
            shCostPill.offsetMax = Vector2.zero;
            shCostPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            _shuffleCostText = CreateTmpLabel("Cost", shCostPill, "15 SP", 16f, TextAlignmentOptions.Midline, new Color(0.996f, 0.941f, 0.541f, 1f), _uiBoldFont, null);
            StretchFull(_shuffleCostText.rectTransform);

            _shuffleSubText = CreateTmpLabel("Sub", _shuffleBtnFace.transform, "REROLL BOARD", 13f, TextAlignmentOptions.Midline, new Color(0.878f, 0.949f, 1f, 1f), _uiSemiFont, null);
            _shuffleSubText.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            _shuffleSubText.rectTransform.anchorMax = new Vector2(1f, 0.28f);
            _shuffleSubText.rectTransform.offsetMin = Vector2.zero;
            _shuffleSubText.rectTransform.offsetMax = Vector2.zero;

            // 2. Next Wave Arcade Button (252x116)
            _nextWaveBtn = CreateArcadeButton("NextWaveBtn", bar, string.Empty, 28f, new Color(0.086f, 0.639f, 0.290f, 1f), 252f, 116f,
                () => gameManager?.StartNextWave(), true, out _nextWaveBtnFace, out _,
                hovered =>
                {
                    if (hovered)
                        ShowActionTooltip("START NEXT WAVE", "WAVE", new Color(0.086f, 0.639f, 0.290f, 1f),
                            "Launches the next balloon wave! Towers stay fixed during combat; clear the wave to unlock free relocation.");
                    else if (!_pinnedTooltipTower.HasValue)
                        HideTooltip();
                });

            _nextWaveTitleText = CreateTmpLabel("WaveTitle", _nextWaveBtnFace.transform, "START W1", 28f, TextAlignmentOptions.Midline, Color.white, _displayFont, _displayOutlineMat);
            _nextWaveTitleText.rectTransform.anchorMin = new Vector2(0f, 0.36f);
            _nextWaveTitleText.rectTransform.anchorMax = new Vector2(1f, 0.90f);
            _nextWaveTitleText.rectTransform.offsetMin = new Vector2(8f, 0f);
            _nextWaveTitleText.rectTransform.offsetMax = new Vector2(-8f, 0f);

            _nextWaveSubText = CreateTmpLabel("WaveSub", _nextWaveBtnFace.transform, "LAUNCH WAVE", 13f, TextAlignmentOptions.Midline, new Color(0.863f, 0.988f, 0.906f, 1f), _uiSemiFont, null);
            _nextWaveSubText.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            _nextWaveSubText.rectTransform.anchorMax = new Vector2(1f, 0.34f);
            _nextWaveSubText.rectTransform.offsetMin = new Vector2(8f, 0f);
            _nextWaveSubText.rectTransform.offsetMax = new Vector2(-8f, 0f);

            // 3. Hero Summon Arcade Button (294x116)
            _summonBtn = CreateArcadeButton("SummonBtn", bar, string.Empty, 31f, new Color(0.961f, 0.620f, 0.043f, 1f), 294f, 116f,
                () => gameManager?.TrySummon(), true, out _summonBtnFace, out _,
                hovered =>
                {
                    if (hovered)
                        ShowActionTooltip("SUMMON TOWER", "1-PIP", new Color(0.961f, 0.620f, 0.043f, 1f),
                            "Spawns 1 random 1-Pip tower on an open slot. Drag matching towers together to merge up to ★3/4/5 Skills & ★7!");
                    else if (!_pinnedTooltipTower.HasValue)
                        HideTooltip();
                });

            TextMeshProUGUI sumTitle = CreateTmpLabel("SumTitle", _summonBtnFace.transform, "SUMMON", 31f, TextAlignmentOptions.Midline, Color.white, _displayFont, _displayOutlineMat);
            sumTitle.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            sumTitle.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            sumTitle.rectTransform.offsetMin = Vector2.zero;
            sumTitle.rectTransform.offsetMax = Vector2.zero;

            RectTransform sumPill = CreatePanel("CostCapsule", _summonBtnFace.transform, _cleanCapsule, new Color(0.28f, 0.14f, 0.02f, 0.48f));
            sumPill.anchorMin = new Vector2(0.18f, 0.10f);
            sumPill.anchorMax = new Vector2(0.82f, 0.42f);
            sumPill.offsetMin = Vector2.zero;
            sumPill.offsetMax = Vector2.zero;
            sumPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            var sumCostHlg = sumPill.gameObject.AddComponent<HorizontalLayoutGroup>();
            sumCostHlg.spacing = 6f;
            sumCostHlg.childAlignment = TextAnchor.MiddleCenter;
            sumCostHlg.childControlWidth = false;
            sumCostHlg.childControlHeight = false;
            sumCostHlg.childForceExpandWidth = false;
            sumCostHlg.childForceExpandHeight = false;

            if (_catalog != null && _catalog.UiIconCoin != null)
            {
                var coinGo = new GameObject("Coin", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                coinGo.transform.SetParent(sumPill, false);
                SetLayoutSize(coinGo, 22f, 22f);
                var coinImg = coinGo.GetComponent<UnityEngine.UI.Image>();
                coinImg.sprite = _catalog.UiIconCoin;
                coinImg.preserveAspect = true;
                coinImg.raycastTarget = false;
            }

            _summonCostText = CreateTmpLabel("SumCost", sumPill, "10 SP", 21f, TextAlignmentOptions.MidlineLeft, new Color(0.996f, 0.941f, 0.541f, 1f), _displayFont, _displayOutlineMat);
            SetLayoutSize(_summonCostText.gameObject, 78f, 30f);
        }

        private void BuildTooltipPopup()
        {
            RectTransform card = CreateFramedPanel("TooltipCard", transform, CreamBorder, CreamFill, 3f, false, out UnityEngine.UI.Image cardFill);
            card.anchorMin = new Vector2(0.5f, 0f);
            card.anchorMax = new Vector2(0.5f, 0f);
            card.pivot = new Vector2(0.5f, 0f);
            card.anchoredPosition = new Vector2(0f, 156f);
            card.sizeDelta = new Vector2(840f, 274f);
            _tooltipCardRt = card;

            var cg = card.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;
            card.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            cardFill.raycastTarget = false;

            // Header Icon + Title + Role Capsule
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            iconGo.transform.SetParent(card, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 1f);
            iconRt.anchorMax = new Vector2(0f, 1f);
            iconRt.pivot = new Vector2(0f, 1f);
            iconRt.anchoredPosition = new Vector2(22f, -18f);
            iconRt.sizeDelta = new Vector2(54f, 54f);
            _tooltipIcon = iconGo.GetComponent<UnityEngine.UI.Image>();
            _tooltipIcon.preserveAspect = true;
            _tooltipIcon.raycastTarget = false;

            _tooltipTitleText = CreateTmpLabel("Title", card, "DART TOWER", 26f, TextAlignmentOptions.MidlineLeft, InkDark, _displayFont, null);
            _tooltipTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _tooltipTitleText.rectTransform.anchorMax = new Vector2(0f, 1f);
            _tooltipTitleText.rectTransform.pivot = new Vector2(0f, 1f);
            _tooltipTitleText.rectTransform.anchoredPosition = new Vector2(88f, -16f);
            _tooltipTitleText.rectTransform.sizeDelta = new Vector2(360f, 36f);

            RectTransform roleRt = CreatePanel("RoleBadge", card, _cleanCapsule, new Color(0.23f, 0.51f, 0.96f, 1f));
            roleRt.anchorMin = new Vector2(1f, 1f);
            roleRt.anchorMax = new Vector2(1f, 1f);
            roleRt.pivot = new Vector2(1f, 1f);
            roleRt.anchoredPosition = new Vector2(-22f, -20f);
            roleRt.sizeDelta = new Vector2(180f, 34f);
            roleRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            _tooltipRoleBg = roleRt.GetComponent<UnityEngine.UI.Image>();
            _tooltipRoleText = CreateTmpLabel("RoleText", roleRt, "FAST DPS", 14f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, _uiBoldOutlineMat);
            StretchFull(_tooltipRoleText.rectTransform);

            _tooltipStatsText = CreateTmpLabel("Stats", card, "LV.1 -> LV.2", 16f, TextAlignmentOptions.MidlineLeft, InkMuted, _uiSemiFont, null);
            _tooltipStatsText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _tooltipStatsText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _tooltipStatsText.rectTransform.offsetMin = new Vector2(88f, -78f);
            _tooltipStatsText.rectTransform.offsetMax = new Vector2(-22f, -52f);

            // Subtle Horizontal Divider
            RectTransform hDiv = CreatePanel("HDiv", card, _fallbackFlat, new Color(0.886f, 0.910f, 0.941f, 1f));
            hDiv.anchorMin = new Vector2(0f, 1f);
            hDiv.anchorMax = new Vector2(1f, 1f);
            hDiv.offsetMin = new Vector2(22f, -90f);
            hDiv.offsetMax = new Vector2(-22f, -89f);
            hDiv.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            // Skill Rows Container (VerticalLayoutGroup)
            var skillsBox = new GameObject("SkillsBox", typeof(RectTransform), typeof(VerticalLayoutGroup));
            skillsBox.transform.SetParent(card, false);
            var sbRt = skillsBox.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.offsetMin = new Vector2(22f, 20f);
            sbRt.offsetMax = new Vector2(-22f, -102f);
            var sbVlg = skillsBox.GetComponent<VerticalLayoutGroup>();
            sbVlg.spacing = 6f;
            sbVlg.childControlWidth = true;
            sbVlg.childControlHeight = false;
            sbVlg.childForceExpandWidth = true;
            sbVlg.childForceExpandHeight = false;

            for (int i = 0; i < 3; i++)
            {
                var rowGo = new GameObject($"SkillRow_{i}", typeof(RectTransform), typeof(LayoutElement));
                rowGo.transform.SetParent(sbRt, false);
                var le = rowGo.GetComponent<LayoutElement>();
                le.preferredHeight = 42f;
                le.minHeight = 42f;
                var rowRt = rowGo.GetComponent<RectTransform>();
                rowRt.sizeDelta = new Vector2(796f, 42f);
                _tooltipSkillRows[i] = rowGo;

                RectTransform badgeRt = CreatePanel("Badge", rowRt, _cleanCapsule, new Color(0.13f, 0.68f, 0.36f, 1f));
                badgeRt.anchorMin = new Vector2(0f, 0.5f);
                badgeRt.anchorMax = new Vector2(0f, 0.5f);
                badgeRt.pivot = new Vector2(0f, 0.5f);
                badgeRt.anchoredPosition = Vector2.zero;
                badgeRt.sizeDelta = new Vector2(62f, 30f);
                badgeRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                _tooltipSkillBadges[i] = badgeRt.GetComponent<UnityEngine.UI.Image>();
                _tooltipSkillBadgeTexts[i] = CreateTmpLabel("Star", badgeRt, $"★{i + 3}", 15f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, _uiBoldOutlineMat);
                StretchFull(_tooltipSkillBadgeTexts[i].rectTransform);

                _tooltipSkillNameTexts[i] = CreateTmpLabel("SkillName", rowRt, "Skill Name (6.0s)", 16f, TextAlignmentOptions.MidlineLeft, InkDark, _uiBoldFont, null);
                _tooltipSkillNameTexts[i].rectTransform.anchorMin = new Vector2(0f, 0f);
                _tooltipSkillNameTexts[i].rectTransform.anchorMax = new Vector2(0f, 1f);
                _tooltipSkillNameTexts[i].rectTransform.offsetMin = new Vector2(76f, 0f);
                _tooltipSkillNameTexts[i].rectTransform.offsetMax = new Vector2(360f, 0f);

                _tooltipSkillDescTexts[i] = CreateTmpLabel("SkillDesc", rowRt, "Description", 15f, TextAlignmentOptions.MidlineLeft, InkMuted, _uiSemiFont, null);
                _tooltipSkillDescTexts[i].rectTransform.anchorMin = new Vector2(0f, 0f);
                _tooltipSkillDescTexts[i].rectTransform.anchorMax = new Vector2(1f, 1f);
                _tooltipSkillDescTexts[i].rectTransform.offsetMin = new Vector2(372f, 0f);
                _tooltipSkillDescTexts[i].rectTransform.offsetMax = Vector2.zero;
            }

            // Action button description fallback
            _tooltipActionDescText = CreateTmpLabel("ActionDesc", card, string.Empty, 19f, TextAlignmentOptions.TopLeft, InkMuted, _uiSemiFont, null);
            _tooltipActionDescText.textWrappingMode = TextWrappingModes.Normal;
            _tooltipActionDescText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _tooltipActionDescText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _tooltipActionDescText.rectTransform.offsetMin = new Vector2(24f, 22f);
            _tooltipActionDescText.rectTransform.offsetMax = new Vector2(-24f, -104f);
            _tooltipActionDescText.gameObject.SetActive(false);

            _tooltipObj = card.gameObject;
            _tooltipObj.SetActive(false);
        }

        private void BuildToastBanner()
        {
            RectTransform rt = CreateFramedPanel("ToastBanner", transform, DockBorder, new Color(0.059f, 0.090f, 0.165f, 0.94f), 1.5f, true, out UnityEngine.UI.Image fillImg);
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -88f);
            rt.sizeDelta = new Vector2(720f, 46f);
            rt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            fillImg.raycastTarget = false;
            _toastRect = rt;
            _toastText = CreateTmpLabel("ToastText", rt, string.Empty, 18f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, _uiBoldOutlineMat);
            StretchFull(_toastText.rectTransform);
            _toastObj = rt.gameObject;
            _toastObj.SetActive(false);
        }

        private void BuildDamageVignette()
        {
            RectTransform rt = CreatePanel("DamageVignette", transform, _fallbackFlat, new Color(0.92f, 0.14f, 0.18f, 0f));
            StretchFull(rt);
            _damageVignetteImg = rt.GetComponent<UnityEngine.UI.Image>();
            _damageVignetteImg.raycastTarget = false;
            rt.gameObject.SetActive(false);
        }

        private void BuildMilestoneBanner()
        {
            RectTransform rt = CreateFramedPanel("MilestoneBanner", transform, CreamBorder, new Color(0.067f, 0.102f, 0.165f, 0.96f), 2f, false, out UnityEngine.UI.Image fillImg);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 175f);
            rt.sizeDelta = new Vector2(560f, 96f);
            rt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            fillImg.raycastTarget = false;

            _milestoneRt = rt;
            _milestoneCg = rt.gameObject.AddComponent<CanvasGroup>();
            _milestoneCg.blocksRaycasts = false;
            _milestoneCg.interactable = false;

            _milestoneTitleText = CreateTmpLabel("Title", rt, "BOSS WAVE!", 32f, TextAlignmentOptions.Midline, new Color(0.99f, 0.84f, 0.22f, 1f), _displayFont, _displayOutlineMat);
            _milestoneTitleText.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            _milestoneTitleText.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            _milestoneTitleText.rectTransform.offsetMin = new Vector2(16f, 0f);
            _milestoneTitleText.rectTransform.offsetMax = new Vector2(-16f, 0f);

            _milestoneSubText = CreateTmpLabel("Sub", rt, "HOLD THE PRIME CORNERS!", 16f, TextAlignmentOptions.Midline, new Color(0.86f, 0.92f, 0.99f, 1f), _uiSemiFont, null);
            _milestoneSubText.rectTransform.anchorMin = new Vector2(0f, 0.10f);
            _milestoneSubText.rectTransform.anchorMax = new Vector2(1f, 0.46f);
            _milestoneSubText.rectTransform.offsetMin = new Vector2(16f, 0f);
            _milestoneSubText.rectTransform.offsetMax = new Vector2(-16f, 0f);

            _milestoneObj = rt.gameObject;
            _milestoneObj.SetActive(false);
        }

        private void BuildTitleOverlay()
        {
            RectTransform bg = CreatePanel("TitleOverlay", transform, _fallbackFlat, new Color(0.035f, 0.060f, 0.110f, 0.74f));
            StretchFull(bg);
            _titleOverlay = bg.gameObject;

            var cardRootGo = new GameObject("TitleCard", typeof(RectTransform), typeof(CanvasGroup));
            cardRootGo.transform.SetParent(bg, false);
            var cardRoot = cardRootGo.GetComponent<RectTransform>();
            cardRoot.anchorMin = new Vector2(0.5f, 0.5f);
            cardRoot.anchorMax = new Vector2(0.5f, 0.5f);
            cardRoot.sizeDelta = new Vector2(1120f, 650f);
            _titleCardRt = cardRoot;
            _titleCg = cardRootGo.GetComponent<CanvasGroup>();

            // Soft drop shadow behind framed TitleCard
            RectTransform cardShadow = CreatePanel("CardShadow", cardRoot, _cleanRounded, new Color(0.02f, 0.04f, 0.08f, 0.45f));
            cardShadow.anchorMin = Vector2.zero;
            cardShadow.anchorMax = Vector2.one;
            cardShadow.offsetMin = new Vector2(8f, -10f);
            cardShadow.offsetMax = new Vector2(8f, -10f);
            cardShadow.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            RectTransform card = CreateFramedPanel("TitleCardPanel", cardRoot, CreamBorder, CreamFill, 4f, false, out _);
            StretchFull(card);

            // Header Left: Display Title + Core Fun One-Liner Subtitle
            TextMeshProUGUI title = CreateTmpLabel("TitleText", card, "DICE POP DEFENSE", 40f, TextAlignmentOptions.MidlineLeft, new Color(0.961f, 0.620f, 0.043f, 1f), _displayFont, _displayOutlineMat);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(0f, 1f);
            title.rectTransform.pivot = new Vector2(0f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(28f, -12f);
            title.rectTransform.sizeDelta = new Vector2(680f, 54f);

            TextMeshProUGUI sub = CreateTmpLabel("Subtitle", card, "MERGE DICE FOR ★SKILLS  ·  REPOSITION ON ★PRIME SLOTS", 14f, TextAlignmentOptions.MidlineLeft, InkMuted, _uiSemiFont, null);
            sub.rectTransform.anchorMin = new Vector2(0f, 1f);
            sub.rectTransform.anchorMax = new Vector2(0f, 1f);
            sub.rectTransform.pivot = new Vector2(0f, 1f);
            sub.rectTransform.anchoredPosition = new Vector2(30f, -66f);
            sub.rectTransform.sizeDelta = new Vector2(680f, 24f);

            // Header Right: Live Status Capsule + Refresh Arcade Button
            var hdrRight = new GameObject("HeaderRight", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            hdrRight.transform.SetParent(card, false);
            var hrRt = hdrRight.GetComponent<RectTransform>();
            hrRt.anchorMin = new Vector2(1f, 1f);
            hrRt.anchorMax = new Vector2(1f, 1f);
            hrRt.pivot = new Vector2(1f, 1f);
            hrRt.anchoredPosition = new Vector2(-28f, -26f);
            hrRt.sizeDelta = new Vector2(290f, 40f);
            var hrHlg = hdrRight.GetComponent<HorizontalLayoutGroup>();
            hrHlg.spacing = 10f;
            hrHlg.childAlignment = TextAnchor.MiddleRight;
            hrHlg.childControlWidth = false;
            hrHlg.childControlHeight = false;
            hrHlg.childForceExpandWidth = false;
            hrHlg.childForceExpandHeight = false;

            RectTransform statusRt = CreatePanel("StatusPill", hrRt, _cleanCapsule, new Color(0.28f, 0.34f, 0.44f, 1f));
            SetLayoutSize(statusRt.gameObject, 164f, 38f);
            statusRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            _lbStatusPill = statusRt.GetComponent<UnityEngine.UI.Image>();
            _lbStatusText = CreateTmpLabel("StatusText", statusRt, "● LOCAL", 13f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, _uiBoldOutlineMat);
            StretchFull(_lbStatusText.rectTransform);

            _lbRefreshBtn = CreateArcadeButton("RefreshBtn", hrRt, "REFRESH", 14f, new Color(0.055f, 0.647f, 0.914f, 1f), 112f, 38f, () =>
            {
                _leaderboardService?.FetchTop();
            }, false, out _, out _lbRefreshText);

            // Core Loop 3-Step Strip (directly aligned with the Core Fun One-Liner)
            var loopStrip = new GameObject("CoreLoopStrip", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            loopStrip.transform.SetParent(card, false);
            var lsRt = loopStrip.GetComponent<RectTransform>();
            lsRt.anchorMin = new Vector2(0f, 1f);
            lsRt.anchorMax = new Vector2(1f, 1f);
            lsRt.offsetMin = new Vector2(28f, -158f);
            lsRt.offsetMax = new Vector2(-28f, -100f);
            var lsHlg = loopStrip.GetComponent<HorizontalLayoutGroup>();
            lsHlg.spacing = 12f;
            lsHlg.childControlWidth = true;
            lsHlg.childControlHeight = true;
            lsHlg.childForceExpandWidth = true;
            lsHlg.childForceExpandHeight = true;

            CreateCoreLoopCard(lsRt, "Step1_Merge",
                new Color(0.749f, 0.859f, 0.996f, 1f), new Color(0.937f, 0.965f, 1.000f, 1f),
                _catalog != null ? _catalog.GetTowerSprite(TowerType.Dart) : null, null,
                "1. ROLL & MERGE", new Color(0.118f, 0.227f, 0.541f, 1f),
                "Unlock ★3~7 Skills");

            CreateCoreLoopCard(lsRt, "Step2_Move",
                new Color(0.992f, 0.902f, 0.541f, 1f), new Color(1.000f, 0.984f, 0.922f, 1f),
                null, "★",
                "2. REPOSITION", new Color(0.573f, 0.251f, 0.055f, 1f),
                "Free Move to ★Prime");

            CreateCoreLoopCard(lsRt, "Step3_Defend",
                new Color(0.655f, 0.953f, 0.816f, 1f), new Color(0.925f, 0.992f, 0.961f, 1f),
                _catalog != null ? _catalog.GetTowerSprite(TowerType.Joker) : null, null,
                "3. DEFEND W1-60", new Color(0.024f, 0.373f, 0.275f, 1f),
                "Beat Bosses & Rank Up");

            // Leaderboard Table Container
            RectTransform boardBox = CreateFramedPanel("LeaderboardTable", card, new Color(0.796f, 0.835f, 0.882f, 1f), new Color(0.918f, 0.941f, 0.973f, 1f), 1.5f, false, out _);
            boardBox.anchorMin = new Vector2(0f, 0f);
            boardBox.anchorMax = new Vector2(1f, 1f);
            boardBox.offsetMin = new Vector2(28f, 104f);
            boardBox.offsetMax = new Vector2(-28f, -170f);

            RectTransform hdr = CreatePanel("HeaderStrip", boardBox, _fallbackFlat, new Color(0.086f, 0.133f, 0.220f, 1f));
            hdr.anchorMin = new Vector2(0f, 1f);
            hdr.anchorMax = new Vector2(1f, 1f);
            hdr.pivot = new Vector2(0.5f, 1f);
            hdr.offsetMin = new Vector2(2f, -38f);
            hdr.offsetMax = new Vector2(-2f, -2f);
            var hdrColsGo = new GameObject("Cols", typeof(RectTransform));
            hdrColsGo.transform.SetParent(hdr, false);
            var hdrCols = hdrColsGo.GetComponent<RectTransform>();
            hdrCols.anchorMin = Vector2.zero;
            hdrCols.anchorMax = Vector2.one;
            hdrCols.offsetMin = new Vector2(8f, 0f);
            hdrCols.offsetMax = new Vector2(-8f, 0f);
            CreateHeaderCol(hdrCols, "RANK", 0.00f, 0.11f, TextAlignmentOptions.Midline);
            CreateHeaderCol(hdrCols, "PLAYER", 0.11f, 0.44f, TextAlignmentOptions.MidlineLeft);
            CreateHeaderCol(hdrCols, "WAVE", 0.44f, 0.60f, TextAlignmentOptions.Midline);
            CreateHeaderCol(hdrCols, "MODE", 0.60f, 0.78f, TextAlignmentOptions.Midline);
            CreateHeaderCol(hdrCols, "SCORE", 0.78f, 0.98f, TextAlignmentOptions.MidlineRight);

            // ScrollRect + RectMask2D Viewport
            var scrollGo = new GameObject("ScrollArea", typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
            scrollGo.transform.SetParent(boardBox, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(8f, 8f);
            scrollRt.offsetMax = new Vector2(-8f, -40f);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollRt, false);
            _lbListContent = contentGo.GetComponent<RectTransform>();
            _lbListContent.anchorMin = new Vector2(0f, 1f);
            _lbListContent.anchorMax = new Vector2(1f, 1f);
            _lbListContent.pivot = new Vector2(0.5f, 1f);
            _lbListContent.anchoredPosition = Vector2.zero;
            _lbListContent.sizeDelta = Vector2.zero;

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.padding = new RectOffset(2, 2, 4, 4);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.viewport = scrollRt;
            sr.content = _lbListContent;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;

            // Footer Left: 5-Tower Showcase Strip (or dynamic Rank confirmation)
            var showcaseGo = new GameObject("TowerShowcaseFooter", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            showcaseGo.transform.SetParent(card, false);
            var scRt = showcaseGo.GetComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0f, 0f);
            scRt.anchorMax = new Vector2(0f, 0f);
            scRt.pivot = new Vector2(0f, 0f);
            scRt.anchoredPosition = new Vector2(28f, 24f);
            scRt.sizeDelta = new Vector2(680f, 52f);
            var scHlg = showcaseGo.GetComponent<HorizontalLayoutGroup>();
            scHlg.spacing = 8f;
            scHlg.childAlignment = TextAnchor.MiddleLeft;
            scHlg.childControlWidth = false;
            scHlg.childControlHeight = false;
            scHlg.childForceExpandWidth = false;
            scHlg.childForceExpandHeight = false;
            _lbShowcaseGroup = showcaseGo;

            for (int i = 0; i < 5; i++)
            {
                RectTransform tile = CreateFramedPanel($"Tile_{i}", scRt, new Color(0.796f, 0.835f, 0.882f, 1f), new Color(0.945f, 0.961f, 0.976f, 1f), 1.5f, false, out UnityEngine.UI.Image tileFill);
                SetLayoutSize(tile.gameObject, 44f, 44f);
                tile.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                tileFill.raycastTarget = false;

                var tGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                tGo.transform.SetParent(tile, false);
                var tRt = tGo.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.5f, 0.5f);
                tRt.anchorMax = new Vector2(0.5f, 0.5f);
                tRt.sizeDelta = new Vector2(36f, 36f);
                var img = tGo.GetComponent<UnityEngine.UI.Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                if (_catalog != null) img.sprite = _catalog.GetTowerSprite((TowerType)i);
            }

            TextMeshProUGUI diceMeta = CreateTmpLabel("DiceMeta", scRt, "5 DICE  ·  15 ★SKILLS", 13f, TextAlignmentOptions.MidlineLeft, InkMuted, _uiSemiFont, null);
            SetLayoutSize(diceMeta.gameObject, 190f, 44f);

            _lbRankBannerText = CreateTmpLabel("RankBanner", card, string.Empty, 16f, TextAlignmentOptions.MidlineLeft, new Color(0.706f, 0.325f, 0.035f, 1f), _uiBoldFont, null);
            _lbRankBannerText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _lbRankBannerText.rectTransform.anchorMax = new Vector2(0f, 0f);
            _lbRankBannerText.rectTransform.pivot = new Vector2(0f, 0f);
            _lbRankBannerText.rectTransform.anchoredPosition = new Vector2(28f, 24f);
            _lbRankBannerText.rectTransform.sizeDelta = new Vector2(730f, 52f);
            _lbRankBannerText.gameObject.SetActive(false);

            // Footer Right: PLAY GAME Hero CTA Button
            UnityEngine.UI.Button playBtn = CreateArcadeButton("PlayBtn", card, "PLAY GAME", 30f, new Color(0.086f, 0.639f, 0.290f, 1f), 290f, 68f, () =>
            {
                _leaderboardService?.ClearHighlight();
                gameManager?.StartNewGame();
            }, true, out _, out _);
            var playRt = playBtn.GetComponent<RectTransform>();
            playRt.anchorMin = new Vector2(1f, 0f);
            playRt.anchorMax = new Vector2(1f, 0f);
            playRt.pivot = new Vector2(1f, 0f);
            playRt.anchoredPosition = new Vector2(-28f, 18f);

            RefreshLeaderboardTable();
        }

        private void CreateCoreLoopCard(
            RectTransform parent,
            string objName,
            Color borderCol,
            Color fillCol,
            Sprite iconSprite,
            string badgeSymbol,
            string title,
            Color titleCol,
            string subtitle)
        {
            RectTransform card = CreateFramedPanel(objName, parent, borderCol, fillCol, 1.5f, false, out UnityEngine.UI.Image fillImg);
            card.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            fillImg.raycastTarget = false;

            if (iconSprite != null)
            {
                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                iconGo.transform.SetParent(card, false);
                var iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0.5f);
                iconRt.anchoredPosition = new Vector2(12f, 0f);
                iconRt.sizeDelta = new Vector2(36f, 36f);
                var img = iconGo.GetComponent<UnityEngine.UI.Image>();
                img.sprite = iconSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
            else
            {
                RectTransform circle = CreatePanel("StarBadge", card, _cleanCircle, CreamBorder);
                circle.anchorMin = new Vector2(0f, 0.5f);
                circle.anchorMax = new Vector2(0f, 0.5f);
                circle.pivot = new Vector2(0f, 0.5f);
                circle.anchoredPosition = new Vector2(12f, 0f);
                circle.sizeDelta = new Vector2(36f, 36f);
                var cImg = circle.GetComponent<UnityEngine.UI.Image>();
                cImg.type = UnityEngine.UI.Image.Type.Simple;
                cImg.raycastTarget = false;
                TextMeshProUGUI sym = CreateTmpLabel("Sym", circle, badgeSymbol ?? "★", 18f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, _uiBoldOutlineMat);
                StretchFull(sym.rectTransform);
            }

            TextMeshProUGUI t = CreateTmpLabel("Title", card, title, 14f, TextAlignmentOptions.MidlineLeft, titleCol, _uiBoldFont, null);
            t.rectTransform.anchorMin = new Vector2(0f, 0.50f);
            t.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            t.rectTransform.offsetMin = new Vector2(58f, 0f);
            t.rectTransform.offsetMax = new Vector2(-10f, 0f);

            TextMeshProUGUI s = CreateTmpLabel("Sub", card, subtitle, 13f, TextAlignmentOptions.MidlineLeft, InkMuted, _uiSemiFont, null);
            s.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            s.rectTransform.anchorMax = new Vector2(1f, 0.50f);
            s.rectTransform.offsetMin = new Vector2(58f, 0f);
            s.rectTransform.offsetMax = new Vector2(-10f, 0f);
        }

        private void CreateHeaderCol(RectTransform parent, string label, float minX, float maxX, TextAlignmentOptions align)
        {
            TextMeshProUGUI txt = CreateTmpLabel($"Hdr_{label}", parent, label, 13f, align, new Color(0.84f, 0.90f, 0.98f, 1f), _uiBoldFont, null);
            txt.characterSpacing = 3f;
            txt.rectTransform.anchorMin = new Vector2(minX, 0f);
            txt.rectTransform.anchorMax = new Vector2(maxX, 1f);
            txt.rectTransform.offsetMin = new Vector2(8f, 0f);
            txt.rectTransform.offsetMax = new Vector2(-8f, 0f);
        }

        private LeaderboardRowView GetOrCreateLeaderboardRow(int index)
        {
            while (_lbRows.Count <= index)
            {
                int rowIdx = _lbRows.Count;

                RectTransform rowRt = CreatePanel($"Row_{rowIdx}", _lbListContent, _cleanRounded, Color.white);
                SetLayoutSize(rowRt.gameObject, 980f, 40f);
                rowRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

                RectTransform rankPill = CreatePanel("RankPill", rowRt, _cleanCapsule, new Color(0.20f, 0.25f, 0.33f, 1f));
                rankPill.anchorMin = new Vector2(0.055f, 0.5f);
                rankPill.anchorMax = new Vector2(0.055f, 0.5f);
                rankPill.pivot = new Vector2(0.5f, 0.5f);
                rankPill.anchoredPosition = Vector2.zero;
                rankPill.sizeDelta = new Vector2(60f, 26f);
                rankPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                TextMeshProUGUI rankTxt = CreateTmpLabel("RankTxt", rankPill, "#1", 14f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, null);
                StretchFull(rankTxt.rectTransform);

                TextMeshProUGUI playerTxt = CreateTmpLabel("PlayerTxt", rowRt, "PLAYER", 17f, TextAlignmentOptions.MidlineLeft, InkDark, _uiBoldFont, null);
                playerTxt.overflowMode = TextOverflowModes.Ellipsis;
                playerTxt.rectTransform.anchorMin = new Vector2(0.11f, 0f);
                playerTxt.rectTransform.anchorMax = new Vector2(0.44f, 1f);
                playerTxt.rectTransform.offsetMin = new Vector2(8f, 0f);
                playerTxt.rectTransform.offsetMax = new Vector2(-6f, 0f);

                TextMeshProUGUI waveTxt = CreateTmpLabel("WaveTxt", rowRt, "W50", 16f, TextAlignmentOptions.Midline, InkDark, _uiSemiFont, null);
                waveTxt.richText = true;
                waveTxt.rectTransform.anchorMin = new Vector2(0.44f, 0f);
                waveTxt.rectTransform.anchorMax = new Vector2(0.60f, 1f);
                waveTxt.rectTransform.offsetMin = Vector2.zero;
                waveTxt.rectTransform.offsetMax = Vector2.zero;

                RectTransform badgePill = CreatePanel("BadgePill", rowRt, _cleanCapsule, new Color(0.20f, 0.56f, 0.92f, 1f));
                badgePill.anchorMin = new Vector2(0.69f, 0.5f);
                badgePill.anchorMax = new Vector2(0.69f, 0.5f);
                badgePill.pivot = new Vector2(0.5f, 0.5f);
                badgePill.anchoredPosition = Vector2.zero;
                badgePill.sizeDelta = new Vector2(126f, 26f);
                badgePill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                TextMeshProUGUI badgeTxt = CreateTmpLabel("BadgeTxt", badgePill, "DEFENSE", 13f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, null);
                StretchFull(badgeTxt.rectTransform);

                TextMeshProUGUI scoreTxt = CreateTmpLabel("ScoreTxt", rowRt, "0", 18f, TextAlignmentOptions.MidlineRight, InkDark, _uiBoldFont, null);
                scoreTxt.rectTransform.anchorMin = new Vector2(0.78f, 0f);
                scoreTxt.rectTransform.anchorMax = new Vector2(0.98f, 1f);
                scoreTxt.rectTransform.offsetMin = new Vector2(4f, 0f);
                scoreTxt.rectTransform.offsetMax = new Vector2(-8f, 0f);

                _lbRows.Add(new LeaderboardRowView
                {
                    Root = rowRt.gameObject,
                    Bg = rowRt.GetComponent<UnityEngine.UI.Image>(),
                    RankPill = rankPill.GetComponent<UnityEngine.UI.Image>(),
                    RankText = rankTxt,
                    PlayerText = playerTxt,
                    WaveText = waveTxt,
                    BadgePill = badgePill.GetComponent<UnityEngine.UI.Image>(),
                    BadgeText = badgeTxt,
                    ScoreText = scoreTxt
                });
            }
            return _lbRows[index];
        }

        private void RefreshLeaderboardTable()
        {
            if (_lbListContent == null || _lbStatusText == null || _lbStatusPill == null) return;

            if (_leaderboardService != null)
            {
                bool online = _leaderboardService.LastSyncWasOnline;
                bool busy = _leaderboardService.IsBusy;
                _lbStatusText.text = online ? "● LIVE SHEETS" : (busy ? "● SYNCING..." : "● LOCAL CACHE");
                _lbStatusPill.color = online
                    ? new Color(0.086f, 0.639f, 0.290f, 1f)
                    : (busy ? new Color(0.961f, 0.620f, 0.043f, 1f) : new Color(0.278f, 0.333f, 0.412f, 1f));
                if (_lbRefreshBtn != null) _lbRefreshBtn.interactable = !busy;
                if (_lbRefreshText != null) _lbRefreshText.text = busy ? "..." : "REFRESH";
            }

            IReadOnlyList<LeaderboardEntry> entries = _leaderboardService != null
                ? _leaderboardService.Entries
                : LeaderboardScoreCalculator.CreateDefaultSeedEntries();
            string highlightId = _leaderboardService != null ? _leaderboardService.LastHighlightedEntryId : null;
            int myRank = _leaderboardService != null ? _leaderboardService.LastRegisteredRank : -1;

            int showCount = Mathf.Min(20, entries.Count);
            for (int i = 0; i < showCount; i++)
            {
                LeaderboardEntry e = entries[i];
                LeaderboardRowView row = GetOrCreateLeaderboardRow(i);
                row.Root.SetActive(true);

                bool isMe = !string.IsNullOrEmpty(highlightId) && e.id == highlightId;
                row.Bg.color = isMe
                    ? new Color(0.996f, 0.953f, 0.780f, 1f)
                    : ((i % 2 == 0) ? Color.white : new Color(0.957f, 0.973f, 0.996f, 1f));

                int rankNum = i + 1;
                row.RankText.text = rankNum == 1 ? "★ 1" : $"#{rankNum}";
                if (rankNum == 1) row.RankPill.color = new Color(0.961f, 0.620f, 0.043f, 1f);
                else if (rankNum == 2) row.RankPill.color = new Color(0.392f, 0.455f, 0.545f, 1f);
                else if (rankNum == 3) row.RankPill.color = new Color(0.706f, 0.325f, 0.035f, 1f);
                else row.RankPill.color = new Color(0.200f, 0.255f, 0.333f, 1f);

                row.PlayerText.text = isMe ? $"★ {e.nickname}  (NEW)" : e.nickname;
                row.PlayerText.color = isMe ? new Color(0.706f, 0.325f, 0.035f, 1f) : InkDark;
                row.WaveText.text = $"W{e.clearedWave}  <color=#EF4444>♥</color>{e.remainingLives}";
                row.BadgeText.text = string.IsNullOrEmpty(e.modeBadge) ? "DEFENSE" : e.modeBadge;
                row.BadgePill.color = GetModeBadgeColor(row.BadgeText.text);
                row.ScoreText.text = e.score.ToString("N0");
            }

            for (int i = showCount; i < _lbRows.Count; i++)
            {
                _lbRows[i].Root.SetActive(false);
            }

            if (_lbRankBannerText != null && _lbShowcaseGroup != null)
            {
                bool showRankBanner = myRank > 0;
                _lbRankBannerText.gameObject.SetActive(showRankBanner);
                _lbShowcaseGroup.SetActive(!showRankBanner);
                if (showRankBanner)
                {
                    _lbRankBannerText.text = $"★ YOUR RUN REGISTERED AT RANK #{myRank}!  PRESS PLAY GAME TO BEAT IT!";
                }
            }
        }

        private static Color GetModeBadgeColor(string badge)
        {
            switch (badge)
            {
                case "APEX MASTER": return new Color(0.576f, 0.200f, 0.918f, 1f);
                case "APEX": return new Color(0.918f, 0.345f, 0.047f, 1f);
                case "CLEAR": return new Color(0.086f, 0.639f, 0.290f, 1f);
                case "ENDLESS": return new Color(0.031f, 0.569f, 0.698f, 1f);
                default: return new Color(0.145f, 0.388f, 0.922f, 1f);
            }
        }

        private void BuildResultOverlay()
        {
            RectTransform bg = CreatePanel("ResultOverlay", transform, _fallbackFlat, new Color(0.035f, 0.060f, 0.110f, 0.80f));
            StretchFull(bg);
            _resultOverlay = bg.gameObject;

            // Shifted +28px up so Android soft keyboard stays below Nickname InputField
            RectTransform card = CreateFramedPanel("ResultCard", bg, CreamBorder, CreamFill, 4f, false, out _);
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = new Vector2(0f, 28f);
            card.sizeDelta = new Vector2(880f, 524f);
            _resultCardRt = card;
            _resultCg = card.gameObject.AddComponent<CanvasGroup>();

            _resultTitleText = CreateTmpLabel("ResultTitle", card, "VICTORY!", 46f, TextAlignmentOptions.Midline, Color.white, _displayFont, _displayOutlineMat);
            _resultTitleText.rectTransform.anchorMin = new Vector2(0f, 0.72f);
            _resultTitleText.rectTransform.anchorMax = new Vector2(1f, 0.93f);
            _resultTitleText.rectTransform.offsetMin = Vector2.zero;
            _resultTitleText.rectTransform.offsetMax = Vector2.zero;

            _resultDescText = CreateTmpLabel("ResultDesc", card, string.Empty, 17f, TextAlignmentOptions.Midline, InkMuted, _uiSemiFont, null);
            _resultDescText.rectTransform.anchorMin = new Vector2(0.04f, 0.58f);
            _resultDescText.rectTransform.anchorMax = new Vector2(0.96f, 0.71f);
            _resultDescText.rectTransform.offsetMin = Vector2.zero;
            _resultDescText.rectTransform.offsetMax = Vector2.zero;

            RectTransform statsPill = CreateFramedPanel("RunStatsPill", card, new Color(0.796f, 0.835f, 0.882f, 1f), new Color(0.937f, 0.957f, 0.980f, 1f), 1.5f, true, out UnityEngine.UI.Image statsFill);
            statsPill.anchorMin = new Vector2(0.06f, 0.44f);
            statsPill.anchorMax = new Vector2(0.94f, 0.56f);
            statsPill.offsetMin = Vector2.zero;
            statsPill.offsetMax = Vector2.zero;
            statsPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            statsFill.raycastTarget = false;
            _resultStatsText = CreateTmpLabel("RunStatsText", statsPill, "SCORE 0", 17f, TextAlignmentOptions.Midline, InkDark, _uiBoldFont, null);
            _resultStatsText.richText = true;
            StretchFull(_resultStatsText.rectTransform);

            // Nickname + Register Score Row
            var regRow = new GameObject("RegisterRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            regRow.transform.SetParent(card, false);
            var regRt = regRow.GetComponent<RectTransform>();
            regRt.anchorMin = new Vector2(0.5f, 0.25f);
            regRt.anchorMax = new Vector2(0.5f, 0.40f);
            regRt.sizeDelta = new Vector2(780f, 64f);
            var regHlg = regRow.GetComponent<HorizontalLayoutGroup>();
            regHlg.spacing = 16f;
            regHlg.childAlignment = TextAnchor.MiddleCenter;
            regHlg.childControlWidth = false;
            regHlg.childControlHeight = false;
            regHlg.childForceExpandWidth = false;
            regHlg.childForceExpandHeight = false;

            _nicknameInput = CreateNicknameInput(regRt, 420f, 60f);
            _submitScoreBtn = CreateArcadeButton("RegisterBtn", regRt, "REGISTER RANK", 20f, new Color(0.114f, 0.549f, 0.973f, 1f), 300f, 60f,
                HandleSubmitScoreClicked, false, out _submitScoreBtnFace, out _submitScoreBtnText);

            // Bottom Action Buttons Row
            var row = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(card, false);
            var rowRt = row.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 0f);
            rowRt.anchorMax = new Vector2(0.5f, 0f);
            rowRt.pivot = new Vector2(0.5f, 0f);
            rowRt.anchoredPosition = new Vector2(0f, 24f);
            rowRt.sizeDelta = new Vector2(820f, 80f);

            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            UnityEngine.UI.Button endlessBtn = CreateArcadeButton("EndlessBtn", rowRt, "CHALLENGE +10W", 19f, new Color(0.576f, 0.200f, 0.918f, 1f), 256f, 72f, () =>
            {
                if (gameManager == null) return;
                if (!gameManager.IsChallengeMode && !gameManager.IsEndless && gameManager.CurrentWave <= WaveDatabase.TotalCampaignWaves)
                    gameManager.StartChallenge10Waves();
                else
                    gameManager.ContinueEndlessMode();
            }, false, out _, out _endlessBtnText);
            _endlessBtnObj = endlessBtn.gameObject;

            CreateArcadeButton("LeaderboardBtn", rowRt, "LEADERBOARD", 19f, new Color(0.278f, 0.333f, 0.412f, 1f), 248f, 72f, () =>
            {
                gameManager?.ReturnToLeaderboardTitle();
            }, false, out _, out _);

            CreateArcadeButton("PlayAgainBtn", rowRt, "PLAY AGAIN", 24f, new Color(0.086f, 0.639f, 0.290f, 1f), 256f, 72f,
                () => gameManager?.StartNewGame(), true, out _, out _);
        }

        private TMP_InputField CreateNicknameInput(RectTransform parent, float w, float h)
        {
            RectTransform box = CreateFramedPanel("NicknameInput", parent, new Color(0.796f, 0.835f, 0.882f, 1f), Color.white, 2f, false, out UnityEngine.UI.Image fillImg);
            SetLayoutSize(box.gameObject, w, h);
            fillImg.raycastTarget = false;

            var viewportGo = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            viewportGo.transform.SetParent(box, false);
            var vpRt = viewportGo.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(16f, 6f);
            vpRt.offsetMax = new Vector2(-16f, -6f);

            TextMeshProUGUI placeholder = CreateTmpLabel("Placeholder", vpRt, "ENTER NICKNAME (2-12)...", 18f, TextAlignmentOptions.MidlineLeft, SlateMuted, _uiSemiFont, null);
            placeholder.richText = false;
            StretchFull(placeholder.rectTransform);

            TextMeshProUGUI textComp = CreateTmpLabel("Text", vpRt, string.Empty, 20f, TextAlignmentOptions.MidlineLeft, InkDark, _uiBoldFont, null);
            textComp.richText = false;
            StretchFull(textComp.rectTransform);

            var input = box.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = vpRt;
            input.placeholder = placeholder;
            input.textComponent = textComp;
            if (_uiBoldFont != null) input.fontAsset = _uiBoldFont;
            input.pointSize = 20f;
            input.characterLimit = 12;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = TMP_InputField.ContentType.Standard;
            input.keyboardType = TouchScreenKeyboardType.Default;
            input.SetTextWithoutNotify(LeaderboardService.GetSavedNickname());
            return input;
        }

        private void HandleSubmitScoreClicked()
        {
            if (_scoreSubmittedThisRun || gameManager == null || _leaderboardService == null || _leaderboardService.IsBusy)
            {
                return;
            }

            _scoreSubmittedThisRun = true;
            string nick = _nicknameInput != null ? _nicknameInput.text : LeaderboardService.GetSavedNickname();
            bool win = gameManager.Phase == GamePhase.Victory;
            int clearedWave = win ? gameManager.CurrentWave : gameManager.ClearedWaves;
            int lives = gameManager.Economy != null ? gameManager.Economy.Lives : 0;
            int pip = Mathf.Max(1, gameManager.PeakMaxPip);
            int totalSp = gameManager.TotalSpEarned;
            float playSec = gameManager.RunPlayTimeSeconds;

            Refresh();

            _leaderboardService.SubmitScore(
                nick,
                clearedWave,
                gameManager.IsChallengeMode,
                gameManager.IsEndless,
                lives,
                pip,
                totalSp,
                playSec,
                (ok, rank, wasOnline) =>
                {
                    string modeTxt = wasOnline ? "SHEETS" : "LOCAL";
                    ShowToast($"RANK #{Mathf.Max(1, rank)} REGISTERED ({modeTxt})!", new Color(0.98f, 0.82f, 0.20f, 1f));
                    gameManager?.ReturnToLeaderboardTitle();
                });
        }

        private RectTransform CreatePanel(string objName, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(objName, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = sprite != null ? sprite : _cleanRounded;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = color;
            return go.GetComponent<RectTransform>();
        }

        private RectTransform CreateFramedPanel(
            string objName,
            Transform parent,
            Color borderColor,
            Color fillColor,
            float borderPx,
            bool useCapsule,
            out UnityEngine.UI.Image fillImg)
        {
            Sprite spr = useCapsule ? _cleanCapsule : _cleanRounded;
            RectTransform outer = CreatePanel(objName, parent, spr, borderColor);
            RectTransform fill = CreatePanel("Fill", outer, spr, fillColor);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = new Vector2(borderPx, borderPx);
            fill.offsetMax = new Vector2(-borderPx, -borderPx);
            fillImg = fill.GetComponent<UnityEngine.UI.Image>();
            fillImg.raycastTarget = false;
            return outer;
        }

        private TextMeshProUGUI CreateTmpLabel(
            string objName,
            Transform parent,
            string text,
            float fontSize,
            TextAlignmentOptions align,
            Color color,
            TMP_FontAsset font,
            Material sharedMaterial)
        {
            var go = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(200f, 44f);

            var txt = go.GetComponent<TextMeshProUGUI>();
            if (font != null)
            {
                txt.font = font;
                if (sharedMaterial != null)
                {
                    txt.fontSharedMaterial = sharedMaterial;
                }
            }
            txt.text = text;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            txt.overflowMode = TextOverflowModes.Overflow;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private UnityEngine.UI.Button CreateArcadeButton(
            string objName,
            Transform parent,
            string label,
            float fontSize,
            Color bgColor,
            float w,
            float h,
            Action onClick,
            bool useDisplayFont,
            out UnityEngine.UI.Image faceImg,
            out TextMeshProUGUI labelTxt,
            Action<bool> onHover = null)
        {
            RectTransform rootRt = CreatePanel(objName, parent, _cleanRounded, DarkenLip(bgColor));
            SetLayoutSize(rootRt.gameObject, w, h);

            var btn = rootRt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            rootRt.gameObject.AddComponent<CasualButtonJuice>().Configure(onHover);

            RectTransform faceRt = CreatePanel("Face", rootRt, _cleanRounded, bgColor);
            faceRt.anchorMin = Vector2.zero;
            faceRt.anchorMax = Vector2.one;
            faceRt.offsetMin = new Vector2(0f, 5f);
            faceRt.offsetMax = Vector2.zero;
            faceImg = faceRt.GetComponent<UnityEngine.UI.Image>();
            faceImg.raycastTarget = false;

            RectTransform glossRt = CreatePanel("Gloss", faceRt, _cleanRounded, new Color(1f, 1f, 1f, 0.09f));
            glossRt.anchorMin = new Vector2(0f, 0.64f);
            glossRt.anchorMax = Vector2.one;
            glossRt.offsetMin = new Vector2(4f, 0f);
            glossRt.offsetMax = new Vector2(-4f, -3f);
            glossRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            labelTxt = null;
            if (!string.IsNullOrEmpty(label))
            {
                TMP_FontAsset font = useDisplayFont ? _displayFont : _uiBoldFont;
                Material mat = useDisplayFont ? _displayOutlineMat : _uiBoldOutlineMat;
                labelTxt = CreateTmpLabel("Label", faceRt, label, fontSize, TextAlignmentOptions.Midline, Color.white, font, mat);
                StretchFull(labelTxt.rectTransform);
                labelTxt.rectTransform.offsetMin = new Vector2(6f, 2f);
                labelTxt.rectTransform.offsetMax = new Vector2(-6f, -2f);
            }

            return btn;
        }

        private static Color DarkenLip(Color c)
        {
            return new Color(c.r * 0.62f, c.g * 0.62f, c.b * 0.62f, c.a);
        }

        private static void SetArcadeButtonColor(UnityEngine.UI.Image faceImg, Color faceColor)
        {
            if (faceImg == null) return;
            faceImg.color = faceColor;
            Transform parent = faceImg.transform.parent;
            if (parent != null)
            {
                var lip = parent.GetComponent<UnityEngine.UI.Image>();
                if (lip != null) lip.color = DarkenLip(faceColor);
            }
        }

        private static void SetLayoutSize(GameObject go, float w, float h)
        {
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth = w;
            le.preferredHeight = h;
            le.minWidth = w;
            le.minHeight = h;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Sprite CreateFlatSprite()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color32[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateAntiAliasedRoundedSprite(int size, float radius, Vector4 border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];

            float half = size * 0.5f;
            float innerHalf = half - radius;

            for (int y = 0; y < size; y++)
            {
                float py = y + 0.5f - half;
                float dy = Mathf.Max(0f, Mathf.Abs(py) - innerHalf);
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - half;
                    float dx = Mathf.Max(0f, Mathf.Abs(px) - innerHalf);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                    float alpha01 = Mathf.Clamp01(0.75f - dist / 1.5f);
                    byte a = (byte)Mathf.RoundToInt(alpha01 * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                border);
        }
    }
}
