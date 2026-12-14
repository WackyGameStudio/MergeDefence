using System;
using System.Collections.Generic;
using MergeDefence.Core;
using MergeDefence.Gameplay.Leaderboard;
using UnityEngine;
using UnityEngine.UI;

namespace MergeDefence.Gameplay.UI
{
    public sealed class GameHudController : MonoBehaviour
    {
        private static readonly Color InkDark = new Color(0.118f, 0.161f, 0.231f, 1f);
        private static readonly Color InkMuted = new Color(0.36f, 0.42f, 0.52f, 1f);

        [SerializeField] private GameManager gameManager;

        private AudioManager _audioManager;
        private BalloonManager _balloonManager;
        private DragInputController _dragController;
        private FloatingTextManager _floatingTexts;
        private LeaderboardService _leaderboardService;

        private Font _font;
        private GameSpriteCatalog _catalog;
        private Sprite _fallbackRounded;
        private Sprite _fallbackFlat;
        private bool _built;

        // Top Bar
        private Text _waveText;
        private Image _phaseBadgeBg;
        private Text _phaseBadgeText;
        private RectTransform _livesPillRt;
        private Text _livesText;
        private RectTransform _spPillRt;
        private Text _spText;
        private float _displayedSp = 100f;
        private int _targetSp = 100;
        private int _lastObservedLives = -1;
        private float _spPopTimer;
        private float _livesPopTimer;
        private Text _relocateText;
        private Image _muteBtnBg;
        private Image _muteIconImg;
        private Image _speedBtnBg;
        private Text _speedBtnText;

        // Boss HP Bar
        private GameObject _bossBarObj;
        private Image _bossGhostFillImg;
        private Image _bossFillImg;
        private float _bossGhostRatio = 1f;
        private Text _bossLabelText;

        // Vignette & Milestone Banner
        private Image _damageVignetteImg;
        private float _vignetteTimer;
        private GameObject _milestoneObj;
        private CanvasGroup _milestoneCg;
        private RectTransform _milestoneRt;
        private Image _milestoneBg;
        private Text _milestoneTitleText;
        private Text _milestoneSubText;
        private float _milestoneElapsed;
        private float _milestoneDuration;

        // Tower Targeting & Skill Inspector
        private GameObject _inspectorObj;
        private Image _inspectorIcon;
        private Text _inspectorInfoText;
        private readonly Image[] _targetModeBgs = new Image[3];
        private readonly Image[] _skillChipBgs = new Image[3];
        private readonly Text[] _skillChipTexts = new Text[3];

        // Bottom Bar
        private readonly Button[] _powerBtns = new Button[5];
        private readonly Image[] _powerBtnBgs = new Image[5];
        private readonly Image[,] _powerLvDots = new Image[5, 5];
        private readonly Text[] _powerLvTexts = new Text[5];
        private readonly Text[] _powerCostTexts = new Text[5];

        private Button _shuffleBtn;
        private Image _shuffleBtnBg;
        private Text _shuffleText;

        private Button _nextWaveBtn;
        private Image _nextWaveBtnBg;
        private Text _nextWaveText;

        private Button _summonBtn;
        private Image _summonBtnBg;
        private Text _summonCostText;

        // Tooltip Card
        private GameObject _tooltipObj;
        private Image _tooltipIcon;
        private Text _tooltipTitleText;
        private Image _tooltipRoleBg;
        private Text _tooltipRoleText;
        private Text _tooltipStatsText;
        private readonly GameObject[] _tooltipSkillRows = new GameObject[3];
        private readonly Image[] _tooltipSkillBadges = new Image[3];
        private readonly Text[] _tooltipSkillBadgeTexts = new Text[3];
        private readonly Text[] _tooltipSkillNameTexts = new Text[3];
        private readonly Text[] _tooltipSkillDescTexts = new Text[3];
        private Text _tooltipActionDescText;
        private TowerType? _pinnedTooltipTower;

        // Toast
        private GameObject _toastObj;
        private Text _toastText;
        private RectTransform _toastRect;
        private float _toastTimer;

        // Overlays & Leaderboard
        private sealed class LeaderboardRowView
        {
            public GameObject Root;
            public Image Bg;
            public Image RankPill;
            public Text RankText;
            public Text PlayerText;
            public Text WaveText;
            public Image BadgePill;
            public Text BadgeText;
            public Text ScoreText;
        }

        private GameObject _titleOverlay;
        private RectTransform _titleCardRt;
        private CanvasGroup _titleCg;
        private float _titlePopTimer;
        private bool _wasTitleVisible;
        private Image _lbStatusPill;
        private Text _lbStatusText;
        private Button _lbRefreshBtn;
        private Text _lbRefreshText;
        private Text _lbFooterHintText;
        private RectTransform _lbListContent;
        private readonly List<LeaderboardRowView> _lbRows = new List<LeaderboardRowView>(20);

        private GameObject _resultOverlay;
        private RectTransform _resultCardRt;
        private CanvasGroup _resultCg;
        private float _resultPopTimer;
        private bool _wasResultVisible;
        private Text _resultTitleText;
        private Text _resultDescText;
        private Text _resultStatsText;
        private InputField _nicknameInput;
        private Button _submitScoreBtn;
        private Image _submitScoreBtnBg;
        private Text _submitScoreBtnText;
        private GameObject _endlessBtnObj;
        private Text _endlessBtnText;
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

            // Gentle CTA pulse on START W# button during Prep (color glow + label pulse without fighting button juice)
            if (_nextWaveText != null && _nextWaveBtnBg != null && gameManager != null && gameManager.Phase == GamePhase.Prep)
            {
                float s01 = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
                float pulse = 1f + 0.04f * s01;
                _nextWaveText.transform.localScale = new Vector3(pulse, pulse, 1f);
                _nextWaveBtnBg.color = Color.Lerp(new Color(0.14f, 0.74f, 0.36f, 1f), new Color(0.26f, 0.90f, 0.48f, 1f), s01);
            }
            else if (_nextWaveText != null && _nextWaveText.transform.localScale != Vector3.one)
            {
                _nextWaveText.transform.localScale = Vector3.one;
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
            _toastRect.anchoredPosition = new Vector2(0f, bossVisible ? -144f : -96f);
            _toastObj.SetActive(true);
            _toastTimer = 2.4f;
        }

        public void ShowTowerTooltip(TowerType type)
        {
            EnsureBuilt();
            ResolveDependencies();
            if (_tooltipObj == null || gameManager == null || gameManager.Economy == null) return;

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
                _tooltipStatsText.text = $"LV.{lv} (MAX) · DMG {dmgNow:0.0} · CD {cdNow:0.00}s · RNG {rngNow:0.0}";
            }
            else
            {
                float dmgNext = TowerStatsTable.GetDamage(type, nextLv, 1);
                float cdNext = TowerStatsTable.GetCooldown(type, nextLv, 1);
                _tooltipStatsText.text = $"LV.{lv} -> LV.{nextLv} ({cost} SP) · DMG {dmgNow:0.0}->{dmgNext:0.0} · CD {cdNow:0.00}s->{cdNext:0.00}s · RNG {rngNow:0.0}";
            }

            TowerSkillDefinition[] skills = TowerSkillDatabase.GetSkills(type);
            for (int i = 0; i < 3; i++)
            {
                _tooltipSkillRows[i].SetActive(true);
                _tooltipSkillBadges[i].color = i == 0
                    ? new Color(0.22f, 0.72f, 0.38f, 1f)
                    : (i == 1 ? new Color(0.18f, 0.56f, 0.92f, 1f) : new Color(0.75f, 0.38f, 0.94f, 1f));
                _tooltipSkillBadgeTexts[i].text = $"★{skills[i].UnlockPip}";
                _tooltipSkillNameTexts[i].text = $"{skills[i].Name}  ({skills[i].CooldownSeconds:0.0}s CD)";
                _tooltipSkillDescTexts[i].text = skills[i].ShortDescription;
            }
        }

        public void ShowActionTooltip(string title, string badgeText, Color badgeColor, string description)
        {
            EnsureBuilt();
            if (_tooltipObj == null) return;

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
                    _resultTitleText.color = firstCampaignWin ? new Color(0.13f, 0.72f, 0.35f, 1f) : new Color(0.95f, 0.62f, 0.08f, 1f);
                    _resultDescText.text = firstCampaignWin
                        ? $"ALL {WaveDatabase.TotalCampaignWaves} WAVES CLEARED! REGISTER OR TRY EXTREME +10W (51-60)?"
                        : $"ALL {WaveDatabase.TotalChallengeWaves} WAVES CONQUERED! REGISTER OR ENTER ENDLESS W61+?";
                    if (_endlessBtnText != null)
                        _endlessBtnText.text = firstCampaignWin ? "CHALLENGE +10W" : "ENDLESS W61+";
                }
                else
                {
                    _resultTitleText.text = "GAME OVER";
                    _resultTitleText.color = new Color(0.90f, 0.22f, 0.25f, 1f);
                    _resultDescText.text = $"DEFENSE FALLEN AT WAVE {gameManager.CurrentWave} (CLEARED W{clearedWave})";
                }

                if (_resultStatsText != null)
                {
                    int pipDisp = Mathf.Max(1, gameManager.PeakMaxPip);
                    _resultStatsText.text = $"SCORE {runScore:N0}  ·  {badge}  ·  ♥{eco.Lives}  ·  ★{pipDisp}  ·  {(int)gameManager.RunPlayTimeSeconds}s";
                }

                if (_nicknameInput != null && string.IsNullOrEmpty(_nicknameInput.text))
                {
                    _nicknameInput.SetTextWithoutNotify(LeaderboardService.GetSavedNickname());
                }

                if (_submitScoreBtn != null)
                {
                    bool busy = _leaderboardService != null && _leaderboardService.IsBusy;
                    _submitScoreBtn.interactable = !_scoreSubmittedThisRun && !busy;
                    _submitScoreBtnBg.color = _scoreSubmittedThisRun
                        ? new Color(0.55f, 0.62f, 0.72f, 1f)
                        : new Color(0.16f, 0.58f, 0.96f, 1f);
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
                _phaseBadgeText.text = "PREP PHASE";
                _phaseBadgeBg.color = new Color(0.16f, 0.60f, 0.94f, 1f);
            }
            else if (phase == GamePhase.Combat)
            {
                _phaseBadgeText.text = isBoss ? "BOSS WAVE!" : "COMBAT";
                _phaseBadgeBg.color = isBoss ? new Color(0.90f, 0.22f, 0.28f, 1f) : new Color(0.96f, 0.56f, 0.12f, 1f);
            }
            else
            {
                _phaseBadgeText.text = phase.ToString().ToUpper();
                _phaseBadgeBg.color = new Color(0.32f, 0.38f, 0.48f, 1f);
            }

            if (phase == GamePhase.Prep)
            {
                int relocCost = eco.GetNextRelocateCost();
                _relocateText.text = relocCost == 0 ? "MOVE: FREE (1)" : $"MOVE: {relocCost} SP";
                _relocateText.color = relocCost == 0 ? new Color(0.45f, 0.96f, 0.65f, 1f) : new Color(0.55f, 0.88f, 1f, 1f);
            }
            else
            {
                _relocateText.text = "MOVE LOCKED";
                _relocateText.color = new Color(0.68f, 0.74f, 0.82f, 1f);
            }

            bool muted = _audioManager != null && _audioManager.IsMuted;
            _muteBtnBg.color = muted ? new Color(0.75f, 0.26f, 0.30f, 1f) : new Color(0.16f, 0.62f, 0.45f, 1f);
            if (_muteIconImg != null && _catalog != null)
            {
                _muteIconImg.sprite = muted ? _catalog.UiIconSoundOff : _catalog.UiIconSoundOn;
            }

            _speedBtnText.text = $"{gameManager.GameSpeed}X";
            _speedBtnBg.color = gameManager.GameSpeed == 2
                ? new Color(0.96f, 0.58f, 0.10f, 1f)
                : new Color(0.26f, 0.36f, 0.52f, 1f);

            // Power-up glossy cards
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
                    _powerLvDots[i, d].color = d < lv ? accent : new Color(0.32f, 0.38f, 0.48f, 0.65f);
                }

                if (cost < 0)
                {
                    _powerCostTexts[i].text = "MAX";
                    _powerCostTexts[i].color = new Color(0.45f, 0.96f, 0.65f, 1f);
                    _powerBtns[i].interactable = false;
                    _powerBtnBgs[i].color = new Color(0.24f, 0.30f, 0.40f, 0.95f);
                }
                else
                {
                    _powerCostTexts[i].text = $"{cost} SP";
                    bool afford = inMatch && eco.Sp >= cost;
                    _powerBtns[i].interactable = afford;
                    _powerCostTexts[i].color = afford ? new Color(0.99f, 0.86f, 0.25f, 1f) : new Color(0.65f, 0.70f, 0.78f, 1f);
                    _powerBtnBgs[i].color = afford
                        ? Color.Lerp(new Color(0.20f, 0.28f, 0.42f, 1f), accent, 0.25f)
                        : new Color(0.17f, 0.22f, 0.31f, 0.85f);
                }
            }

            if (_pinnedTooltipTower.HasValue && _tooltipObj != null && _tooltipObj.activeSelf)
            {
                ShowTowerTooltip(_pinnedTooltipTower.Value);
            }

            int shuffleCost = eco.GetNextShuffleCost();
            bool canShuffle = phase == GamePhase.Prep && gameManager.Board.OccupiedCount >= 2 && eco.Sp >= shuffleCost;
            _shuffleBtn.interactable = canShuffle;
            _shuffleText.text = $"SHUFFLE\n{shuffleCost} SP";
            _shuffleBtnBg.color = phase != GamePhase.Prep
                ? new Color(0.26f, 0.32f, 0.40f, 0.65f)
                : (canShuffle ? new Color(0.12f, 0.64f, 0.94f, 1f) : new Color(0.25f, 0.35f, 0.46f, 0.9f));

            _nextWaveBtn.interactable = phase == GamePhase.Prep;
            _nextWaveText.text = phase == GamePhase.Prep ? $"START W{gameManager.CurrentWave}" : "IN WAVE";
            _nextWaveBtnBg.color = phase == GamePhase.Prep
                ? new Color(0.16f, 0.78f, 0.38f, 1f)
                : new Color(0.26f, 0.32f, 0.40f, 0.75f);

            int summonCost = eco.GetSummonCost();
            bool canSummon = inMatch && gameManager.Board.HasEmptySlot && eco.Sp >= summonCost;
            _summonBtn.interactable = canSummon;
            _summonCostText.text = gameManager.Board.HasEmptySlot ? $"{summonCost} SP" : "FULL";
            _summonBtnBg.color = canSummon
                ? new Color(0.98f, 0.58f, 0.10f, 1f)
                : new Color(0.48f, 0.36f, 0.22f, 0.82f);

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
            _inspectorInfoText.text = $"{unit.Type.ToString().ToUpper()} {pipStr} · DMG {dmg:0.0} · RNG {rng:0.0}";

            for (int i = 0; i < 3; i++)
            {
                bool active = (int)unit.Targeting == i;
                _targetModeBgs[i].color = active
                    ? new Color(0.98f, 0.62f, 0.10f, 1f)
                    : new Color(0.26f, 0.34f, 0.48f, 1f);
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
                    _skillChipBgs[s].color = new Color(0.22f, 0.27f, 0.36f, 0.90f);
                    _skillChipTexts[s].text = $"★{skills[s].UnlockPip} {skills[s].Name} [LOCKED]";
                    _skillChipTexts[s].color = new Color(0.68f, 0.74f, 0.82f, 1f);
                }
                else
                {
                    float rem = view != null ? view.GetSkillRemainingCooldown(s) : 0f;
                    bool ready = rem <= 0.05f;
                    _skillChipBgs[s].color = ready
                        ? new Color(0.14f, 0.68f, 0.36f, 1f)
                        : new Color(0.18f, 0.44f, 0.74f, 1f);
                    _skillChipTexts[s].text = ready
                        ? $"★{skills[s].UnlockPip} {skills[s].Name} [READY]"
                        : $"★{skills[s].UnlockPip} {skills[s].Name} [{rem:0.0}s]";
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
                ? new Color(0.18f, 0.82f, 0.42f, 1f)
                : (boss.Tier == BalloonTier.Bfb ? new Color(0.92f, 0.22f, 0.28f, 1f) : new Color(0.18f, 0.68f, 0.96f, 1f));
            _bossLabelText.text = $"{BalloonLayerLogic.GetBossDisplayName(boss.Tier)}  {Mathf.CeilToInt(boss.CurrentHp):N0} / {Mathf.CeilToInt(boss.MaxHp):N0}";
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

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _fallbackRounded = CreateRoundedSprite();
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

        private void BuildFloatingTextLayer()
        {
            var go = new GameObject("FloatingTextsLayer", typeof(RectTransform), typeof(FloatingTextManager));
            go.transform.SetParent(transform, false);
            StretchFull(go.GetComponent<RectTransform>());
            _floatingTexts = go.GetComponent<FloatingTextManager>();
            _floatingTexts.Initialize(_font, Camera.main, GetComponent<RectTransform>());
            if (gameManager != null)
            {
                gameManager.SetFloatingTextManager(_floatingTexts);
            }
        }

        private void BuildTopBar()
        {
            Sprite barSprite = _catalog != null && _catalog.UiBarFrame != null ? _catalog.UiBarFrame : _fallbackRounded;
            Sprite pillSprite = _catalog != null && _catalog.UiPillBadge != null ? _catalog.UiPillBadge : _fallbackRounded;

            RectTransform bar = CreatePanel("TopBar", transform, barSprite, Color.white);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.offsetMin = new Vector2(14f, -86f);
            bar.offsetMax = new Vector2(-14f, -6f);

            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 8, 10);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            // Wave pill
            RectTransform wavePill = CreatePanel("WavePill", bar, pillSprite, new Color(0.22f, 0.32f, 0.48f, 1f));
            SetLayoutSize(wavePill.gameObject, 205f, 52f);
            _waveText = CreateLabel("WaveText", wavePill, "WAVE 1/20", 25, TextAnchor.MiddleCenter, Color.white, 200f);
            StretchFull(_waveText.rectTransform);

            // Phase pill
            RectTransform badgeRt = CreatePanel("PhaseBadge", bar, pillSprite, new Color(0.16f, 0.60f, 0.94f, 1f));
            SetLayoutSize(badgeRt.gameObject, 195f, 52f);
            _phaseBadgeBg = badgeRt.GetComponent<Image>();
            _phaseBadgeText = CreateLabel("PhaseText", badgeRt, "PREP PHASE", 21, TextAnchor.MiddleCenter, Color.white, 190f);
            StretchFull(_phaseBadgeText.rectTransform);

            // Lives pill with Heart icon
            _livesPillRt = CreateIconStatPill("LivesPill", bar, pillSprite, new Color(0.22f, 0.28f, 0.40f, 1f),
                _catalog != null ? _catalog.UiIconHeart : null, "20", new Color(0.99f, 0.48f, 0.48f, 1f), 135f, out _livesText);

            // SP pill with Coin icon
            _spPillRt = CreateIconStatPill("SpPill", bar, pillSprite, new Color(0.22f, 0.28f, 0.40f, 1f),
                _catalog != null ? _catalog.UiIconCoin : null, "100", new Color(0.99f, 0.86f, 0.25f, 1f), 165f, out _spText);

            _relocateText = CreateLabel("RelocateText", bar, "MOVE: FREE (1)", 22, TextAnchor.MiddleLeft, new Color(0.45f, 0.96f, 0.65f, 1f), 235f);

            var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(bar, false);
            spacer.GetComponent<LayoutElement>().flexibleWidth = 1f;

            // Glossy Mute icon button
            Button muteBtn = CreateGlossyButton("MuteBtn", bar, "", 20, new Color(0.16f, 0.62f, 0.45f, 1f), 64f, 54f, () =>
            {
                _audioManager?.ToggleMute();
                Refresh();
            });
            _muteBtnBg = muteBtn.GetComponent<Image>();
            var muteIconGo = new GameObject("SoundIcon", typeof(RectTransform), typeof(Image));
            muteIconGo.transform.SetParent(muteBtn.transform, false);
            var muteIconRt = muteIconGo.GetComponent<RectTransform>();
            muteIconRt.anchorMin = new Vector2(0.5f, 0.5f);
            muteIconRt.anchorMax = new Vector2(0.5f, 0.5f);
            muteIconRt.sizeDelta = new Vector2(34f, 34f);
            _muteIconImg = muteIconGo.GetComponent<Image>();
            _muteIconImg.preserveAspect = true;
            _muteIconImg.raycastTarget = false;
            if (_catalog != null) _muteIconImg.sprite = _catalog.UiIconSoundOn;

            Button speedBtn = CreateGlossyButton("SpeedBtn", bar, "1X", 24, new Color(0.26f, 0.36f, 0.52f, 1f), 96f, 54f, () => gameManager?.ToggleSpeed());
            _speedBtnBg = speedBtn.GetComponent<Image>();
            _speedBtnText = speedBtn.GetComponentInChildren<Text>();

            CreateGlossyButton("RestartBtn", bar, "RESTART", 20, new Color(0.36f, 0.42f, 0.54f, 1f), 134f, 54f, () => gameManager?.StartNewGame());
        }

        private RectTransform CreateIconStatPill(
            string objName,
            Transform parent,
            Sprite pillSprite,
            Color bgCol,
            Sprite iconSprite,
            string initialText,
            Color textColor,
            float width,
            out Text label)
        {
            RectTransform pill = CreatePanel(objName, parent, pillSprite, bgCol);
            SetLayoutSize(pill.gameObject, width, 52f);

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(pill, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(12f, 1f);
            iconRt.sizeDelta = new Vector2(34f, 34f);
            var img = iconGo.GetComponent<Image>();
            img.sprite = iconSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            label = CreateLabel("Val", pill, initialText, 27, TextAnchor.MiddleLeft, textColor, width - 54f);
            label.rectTransform.anchorMin = new Vector2(0f, 0f);
            label.rectTransform.anchorMax = new Vector2(1f, 1f);
            label.rectTransform.offsetMin = new Vector2(52f, 2f);
            label.rectTransform.offsetMax = new Vector2(-10f, 0f);
            return pill;
        }

        private void BuildBossHpBar()
        {
            Sprite pillSprite = _catalog != null && _catalog.UiPillBadge != null ? _catalog.UiPillBadge : _fallbackRounded;
            RectTransform bar = CreatePanel("BossHpBar", transform, pillSprite, new Color(0.10f, 0.14f, 0.22f, 0.96f));
            bar.anchorMin = new Vector2(0.5f, 1f);
            bar.anchorMax = new Vector2(0.5f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(0f, -94f);
            bar.sizeDelta = new Vector2(600f, 42f);
            _bossBarObj = bar.gameObject;

            var ghostGo = new GameObject("GhostFill", typeof(RectTransform), typeof(Image));
            ghostGo.transform.SetParent(bar, false);
            var ghostRt = ghostGo.GetComponent<RectTransform>();
            ghostRt.anchorMin = Vector2.zero;
            ghostRt.anchorMax = Vector2.one;
            ghostRt.offsetMin = new Vector2(14f, 8f);
            ghostRt.offsetMax = new Vector2(-14f, -8f);
            _bossGhostFillImg = ghostGo.GetComponent<Image>();
            _bossGhostFillImg.sprite = _fallbackRounded;
            _bossGhostFillImg.type = Image.Type.Filled;
            _bossGhostFillImg.fillMethod = Image.FillMethod.Horizontal;
            _bossGhostFillImg.color = new Color(1f, 0.96f, 0.72f, 0.90f);
            _bossGhostFillImg.raycastTarget = false;

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(bar, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(14f, 8f);
            fillRt.offsetMax = new Vector2(-14f, -8f);
            _bossFillImg = fillGo.GetComponent<Image>();
            _bossFillImg.sprite = _fallbackRounded;
            _bossFillImg.type = Image.Type.Filled;
            _bossFillImg.fillMethod = Image.FillMethod.Horizontal;
            _bossFillImg.color = new Color(0.92f, 0.22f, 0.28f, 1f);
            _bossFillImg.raycastTarget = false;

            _bossLabelText = CreateLabel("BossLabel", bar, "MOAB BOSS  90 / 90", 22, TextAnchor.MiddleCenter, Color.white, 580f);
            StretchFull(_bossLabelText.rectTransform);
            _bossBarObj.SetActive(false);
        }

        private void BuildTowerInspectorBar()
        {
            Sprite cardSprite = _catalog != null && _catalog.UiCardGlossy != null ? _catalog.UiCardGlossy : _fallbackRounded;
            Sprite pillSprite = _catalog != null && _catalog.UiPillBadge != null ? _catalog.UiPillBadge : _fallbackRounded;

            RectTransform bar = CreatePanel("TowerInspector", transform, cardSprite, new Color(0.12f, 0.18f, 0.28f, 0.97f));
            bar.anchorMin = new Vector2(0.5f, 0f);
            bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 162f);
            bar.sizeDelta = new Vector2(900f, 108f);
            _inspectorObj = bar.gameObject;

            // Top row: Icon + Info + Targeting buttons
            var topRow = new GameObject("TopRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            topRow.transform.SetParent(bar, false);
            var topRt = topRow.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 0.5f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.offsetMin = new Vector2(14f, 2f);
            topRt.offsetMax = new Vector2(-14f, -8f);

            var topLayout = topRow.GetComponent<HorizontalLayoutGroup>();
            topLayout.spacing = 10f;
            topLayout.childAlignment = TextAnchor.MiddleLeft;
            topLayout.childControlWidth = false;
            topLayout.childControlHeight = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(topRt, false);
            SetLayoutSize(iconGo, 44f, 44f);
            _inspectorIcon = iconGo.GetComponent<Image>();
            _inspectorIcon.preserveAspect = true;
            _inspectorIcon.raycastTarget = false;

            _inspectorInfoText = CreateLabel("Info", topRt, "DART 1-PIP · DMG 1.0 · RNG 3.2", 21, TextAnchor.MiddleLeft, Color.white, 470f);
            SetLayoutSize(_inspectorInfoText.gameObject, 470f, 44f);

            var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(topRt, false);
            spacer.GetComponent<LayoutElement>().flexibleWidth = 1f;

            var modes = new[] { TargetingMode.First, TargetingMode.Strong, TargetingMode.Close };
            string[] modeNames = { "FIRST", "STRONG", "CLOSE" };
            for (int i = 0; i < 3; i++)
            {
                TargetingMode mode = modes[i];
                Button b = CreateGlossyButton($"Target_{modeNames[i]}", topRt, modeNames[i], 18, new Color(0.26f, 0.34f, 0.48f, 1f), 96f, 42f, () =>
                {
                    if (_dragController != null && gameManager != null)
                    {
                        gameManager.SetTowerTargeting(_dragController.InspectedSlot, mode);
                    }
                });
                _targetModeBgs[i] = b.GetComponent<Image>();
            }

            // Bottom row: 3 Skill Chips (★3 / ★4 / ★5 + live cooldown)
            var skillRow = new GameObject("SkillRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            skillRow.transform.SetParent(bar, false);
            var skillRt = skillRow.GetComponent<RectTransform>();
            skillRt.anchorMin = new Vector2(0f, 0f);
            skillRt.anchorMax = new Vector2(1f, 0.5f);
            skillRt.offsetMin = new Vector2(14f, 10f);
            skillRt.offsetMax = new Vector2(-14f, -2f);

            var skillLayout = skillRow.GetComponent<HorizontalLayoutGroup>();
            skillLayout.spacing = 10f;
            skillLayout.childAlignment = TextAnchor.MiddleCenter;
            skillLayout.childControlWidth = false;
            skillLayout.childControlHeight = false;

            for (int s = 0; s < 3; s++)
            {
                RectTransform chip = CreatePanel($"SkillChip_{s}", skillRt, pillSprite, new Color(0.22f, 0.27f, 0.36f, 0.90f));
                SetLayoutSize(chip.gameObject, 282f, 36f);
                _skillChipBgs[s] = chip.GetComponent<Image>();
                _skillChipTexts[s] = CreateLabel("Label", chip, "★3 Skill [LOCKED]", 16, TextAnchor.MiddleCenter, Color.white, 270f);
                StretchFull(_skillChipTexts[s].rectTransform);
            }

            _inspectorObj.SetActive(false);
        }

        private void BuildBottomBar()
        {
            Sprite barSprite = _catalog != null && _catalog.UiBarFrame != null ? _catalog.UiBarFrame : _fallbackRounded;
            Sprite cardSprite = _catalog != null && _catalog.UiCardGlossy != null ? _catalog.UiCardGlossy : _fallbackRounded;
            Sprite dotSprite = _catalog != null && _catalog.PipDot != null ? _catalog.PipDot : _fallbackFlat;

            RectTransform bar = CreatePanel("BottomBar", transform, barSprite, Color.white);
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.offsetMin = new Vector2(14f, 6f);
            bar.offsetMax = new Vector2(-14f, 156f);

            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 10, 12);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            string[] names = { "DART", "BOMB", "ICE", "BOLT", "JOKER" };

            for (int i = 0; i < 5; i++)
            {
                TowerType type = (TowerType)i;
                Color accent = GameSpriteCatalog.GetTowerAccentColor(type);

                RectTransform cardRt = CreatePanel($"PowerUp_{names[i]}", bar, cardSprite, new Color(0.20f, 0.28f, 0.42f, 1f));
                SetLayoutSize(cardRt.gameObject, 204f, 126f);
                var btn = cardRt.gameObject.AddComponent<Button>();
                _powerBtns[i] = btn;
                _powerBtnBgs[i] = cardRt.GetComponent<Image>();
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

                // Left Tower Icon
                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(cardRt, false);
                var iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0.5f);
                iconRt.anchoredPosition = new Vector2(10f, 2f);
                iconRt.sizeDelta = new Vector2(72f, 72f);
                var iconImg = iconGo.GetComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                if (_catalog != null) iconImg.sprite = _catalog.GetTowerSprite(type);

                // Name
                Text title = CreateLabel("Name", cardRt, names[i], 19, TextAnchor.MiddleLeft, accent, 82f);
                title.rectTransform.anchorMin = new Vector2(0f, 1f);
                title.rectTransform.anchorMax = new Vector2(1f, 1f);
                title.rectTransform.pivot = new Vector2(0f, 1f);
                title.rectTransform.offsetMin = new Vector2(88f, -43f);
                title.rectTransform.offsetMax = new Vector2(-34f, -15f);

                // Level text
                Text lvTxt = CreateLabel("Lv", cardRt, "LV.1", 17, TextAnchor.MiddleLeft, Color.white, 70f);
                lvTxt.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                lvTxt.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                lvTxt.rectTransform.pivot = new Vector2(0f, 0.5f);
                lvTxt.rectTransform.offsetMin = new Vector2(88f, -4f);
                lvTxt.rectTransform.offsetMax = new Vector2(-10f, 22f);
                _powerLvTexts[i] = lvTxt;

                // 5 Level Progress Dots
                var dotsRow = new GameObject("Dots", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                dotsRow.transform.SetParent(cardRt, false);
                var dotsRt = dotsRow.GetComponent<RectTransform>();
                dotsRt.anchorMin = new Vector2(0f, 0.5f);
                dotsRt.anchorMax = new Vector2(1f, 0.5f);
                dotsRt.offsetMin = new Vector2(88f, -24f);
                dotsRt.offsetMax = new Vector2(-10f, -8f);
                var dhlg = dotsRow.GetComponent<HorizontalLayoutGroup>();
                dhlg.spacing = 4f;
                dhlg.childAlignment = TextAnchor.MiddleLeft;
                dhlg.childControlWidth = false;
                dhlg.childControlHeight = false;

                for (int d = 0; d < 5; d++)
                {
                    var dotGo = new GameObject($"Dot_{d}", typeof(RectTransform), typeof(Image));
                    dotGo.transform.SetParent(dotsRt, false);
                    SetLayoutSize(dotGo, 13f, 13f);
                    var dImg = dotGo.GetComponent<Image>();
                    dImg.sprite = dotSprite;
                    dImg.raycastTarget = false;
                    _powerLvDots[i, d] = dImg;
                }

                // Cost label
                Text costTxt = CreateLabel("Cost", cardRt, "100 SP", 20, TextAnchor.MiddleLeft, new Color(0.99f, 0.86f, 0.25f, 1f), 106f);
                costTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
                costTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
                costTxt.rectTransform.pivot = new Vector2(0f, 0f);
                costTxt.rectTransform.offsetMin = new Vector2(88f, 10f);
                costTxt.rectTransform.offsetMax = new Vector2(-8f, 38f);
                _powerCostTexts[i] = costTxt;

                // Top-right '?' Info button for mobile tap tooltip
                var infoGo = new GameObject("InfoBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                infoGo.transform.SetParent(cardRt, false);
                var infoRt = infoGo.GetComponent<RectTransform>();
                infoRt.anchorMin = new Vector2(1f, 1f);
                infoRt.anchorMax = new Vector2(1f, 1f);
                infoRt.pivot = new Vector2(1f, 1f);
                infoRt.anchoredPosition = new Vector2(-6f, -6f);
                infoRt.sizeDelta = new Vector2(28f, 28f);
                var infoImg = infoGo.GetComponent<Image>();
                infoImg.sprite = _catalog != null && _catalog.UiIconInfo != null ? _catalog.UiIconInfo : dotSprite;
                infoImg.preserveAspect = true;
                infoGo.GetComponent<Button>().onClick.AddListener(() =>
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
            }

            var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(bar, false);
            spacer.GetComponent<LayoutElement>().flexibleWidth = 1f;

            // Shuffle Button with icon
            _shuffleBtn = CreateGlossyButton("ShuffleBtn", bar, "SHUFFLE\n15 SP", 19, new Color(0.12f, 0.64f, 0.94f, 1f), 178f, 126f,
                () => gameManager?.TryShuffle(),
                hovered =>
                {
                    if (hovered)
                        ShowActionTooltip("BOARD SHUFFLE", "PREP ONLY", new Color(0.12f, 0.64f, 0.94f, 1f),
                            "Randomly shuffles all towers across the 16 grid slots. Cost resets to 15 SP after each wave!");
                    else if (!_pinnedTooltipTower.HasValue)
                        HideTooltip();
                });
            _shuffleBtnBg = _shuffleBtn.GetComponent<Image>();
            _shuffleText = _shuffleBtn.GetComponentInChildren<Text>();
            _shuffleText.rectTransform.offsetMin = new Vector2(44f, 6f);
            _shuffleText.rectTransform.offsetMax = new Vector2(-8f, -6f);
            if (_catalog != null && _catalog.UiIconShuffle != null)
            {
                var shIcon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                shIcon.transform.SetParent(_shuffleBtn.transform, false);
                var shRt = shIcon.GetComponent<RectTransform>();
                shRt.anchorMin = new Vector2(0f, 0.5f);
                shRt.anchorMax = new Vector2(0f, 0.5f);
                shRt.pivot = new Vector2(0f, 0.5f);
                shRt.anchoredPosition = new Vector2(12f, 2f);
                shRt.sizeDelta = new Vector2(36f, 36f);
                var shImg = shIcon.GetComponent<Image>();
                shImg.sprite = _catalog.UiIconShuffle;
                shImg.preserveAspect = true;
                shImg.raycastTarget = false;
            }

            // Next Wave Button
            _nextWaveBtn = CreateGlossyButton("NextWaveBtn", bar, "START W1", 25, new Color(0.16f, 0.78f, 0.38f, 1f), 206f, 126f,
                () => gameManager?.StartNextWave(),
                hovered =>
                {
                    if (hovered)
                        ShowActionTooltip("START NEXT WAVE", "WAVE", new Color(0.16f, 0.78f, 0.38f, 1f),
                            "Launches the next balloon wave! Towers stay fixed during combat; clear the wave to unlock free relocation.");
                    else if (!_pinnedTooltipTower.HasValue)
                        HideTooltip();
                });
            _nextWaveBtnBg = _nextWaveBtn.GetComponent<Image>();
            _nextWaveText = _nextWaveBtn.GetComponentInChildren<Text>();

            // Big Summon Button
            Sprite btnSprite = _catalog != null && _catalog.UiBtnGlossy != null ? _catalog.UiBtnGlossy : _fallbackRounded;
            RectTransform sumRt = CreatePanel("SummonBtn", bar, btnSprite, new Color(0.98f, 0.58f, 0.10f, 1f));
            SetLayoutSize(sumRt.gameObject, 244f, 126f);
            _summonBtn = sumRt.gameObject.AddComponent<Button>();
            _summonBtnBg = sumRt.GetComponent<Image>();
            _summonBtn.onClick.AddListener(() => gameManager?.TrySummon());
            sumRt.gameObject.AddComponent<CasualButtonJuice>().Configure(hovered =>
            {
                if (hovered)
                    ShowActionTooltip("SUMMON TOWER", "1-PIP", new Color(0.98f, 0.58f, 0.10f, 1f),
                        "Spawns 1 random 1-Pip tower on an open slot. Drag matching towers together to merge up to 3/4/5-Pip Skills & 7★!");
                else if (!_pinnedTooltipTower.HasValue)
                    HideTooltip();
            });

            Text sumTitle = CreateLabel("SumTitle", sumRt, "SUMMON", 28, TextAnchor.MiddleCenter, Color.white, 224f);
            sumTitle.rectTransform.anchorMin = new Vector2(0f, 0.46f);
            sumTitle.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            sumTitle.rectTransform.offsetMin = Vector2.zero;
            sumTitle.rectTransform.offsetMax = Vector2.zero;

            _summonCostText = CreateLabel("SumCost", sumRt, "10 SP", 25, TextAnchor.MiddleCenter, new Color(1f, 0.96f, 0.75f, 1f), 224f);
            _summonCostText.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            _summonCostText.rectTransform.anchorMax = new Vector2(1f, 0.48f);
            _summonCostText.rectTransform.offsetMin = Vector2.zero;
            _summonCostText.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildTooltipPopup()
        {
            Sprite creamSprite = _catalog != null && _catalog.UiPanelCream != null ? _catalog.UiPanelCream : _fallbackRounded;
            Sprite pillSprite = _catalog != null && _catalog.UiPillBadge != null ? _catalog.UiPillBadge : _fallbackRounded;

            RectTransform card = CreatePanel("TooltipCard", transform, creamSprite, Color.white);
            card.anchorMin = new Vector2(0.5f, 0f);
            card.anchorMax = new Vector2(0.5f, 0f);
            card.pivot = new Vector2(0.5f, 0f);
            card.anchoredPosition = new Vector2(0f, 166f);
            card.sizeDelta = new Vector2(820f, 250f);

            var cg = card.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;
            card.GetComponent<Image>().raycastTarget = false;

            // Header Row
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(card, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 1f);
            iconRt.anchorMax = new Vector2(0f, 1f);
            iconRt.pivot = new Vector2(0f, 1f);
            iconRt.anchoredPosition = new Vector2(22f, -18f);
            iconRt.sizeDelta = new Vector2(56f, 56f);
            _tooltipIcon = iconGo.GetComponent<Image>();
            _tooltipIcon.preserveAspect = true;
            _tooltipIcon.raycastTarget = false;

            _tooltipTitleText = CreateDarkLabel("Title", card, "DART TOWER", 28, TextAnchor.MiddleLeft, InkDark, 320f);
            _tooltipTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _tooltipTitleText.rectTransform.anchorMax = new Vector2(0f, 1f);
            _tooltipTitleText.rectTransform.pivot = new Vector2(0f, 1f);
            _tooltipTitleText.rectTransform.anchoredPosition = new Vector2(88f, -18f);
            _tooltipTitleText.rectTransform.sizeDelta = new Vector2(320f, 40f);

            RectTransform roleRt = CreatePanel("RoleBadge", card, pillSprite, new Color(0.23f, 0.51f, 0.96f, 1f));
            roleRt.anchorMin = new Vector2(1f, 1f);
            roleRt.anchorMax = new Vector2(1f, 1f);
            roleRt.pivot = new Vector2(1f, 1f);
            roleRt.anchoredPosition = new Vector2(-22f, -20f);
            roleRt.sizeDelta = new Vector2(180f, 36f);
            roleRt.GetComponent<Image>().raycastTarget = false;
            _tooltipRoleBg = roleRt.GetComponent<Image>();
            _tooltipRoleText = CreateLabel("RoleText", roleRt, "FAST DPS", 18, TextAnchor.MiddleCenter, Color.white, 170f);
            StretchFull(_tooltipRoleText.rectTransform);

            _tooltipStatsText = CreateDarkLabel("Stats", card, "LV.1 -> LV.2", 18, TextAnchor.MiddleLeft, InkMuted, 700f);
            _tooltipStatsText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _tooltipStatsText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _tooltipStatsText.rectTransform.pivot = new Vector2(0f, 1f);
            _tooltipStatsText.rectTransform.offsetMin = new Vector2(88f, -84f);
            _tooltipStatsText.rectTransform.offsetMax = new Vector2(-22f, -54f);

            // 3 Skill Rows
            for (int i = 0; i < 3; i++)
            {
                var rowGo = new GameObject($"SkillRow_{i}", typeof(RectTransform));
                rowGo.transform.SetParent(card, false);
                var rowRt = rowGo.GetComponent<RectTransform>();
                rowRt.anchorMin = new Vector2(0f, 1f);
                rowRt.anchorMax = new Vector2(1f, 1f);
                rowRt.pivot = new Vector2(0.5f, 1f);
                rowRt.offsetMin = new Vector2(22f, -132f - i * 44f);
                rowRt.offsetMax = new Vector2(-22f, -92f - i * 44f);
                _tooltipSkillRows[i] = rowGo;

                RectTransform badgeRt = CreatePanel("Badge", rowRt, pillSprite, new Color(0.22f, 0.72f, 0.38f, 1f));
                badgeRt.anchorMin = new Vector2(0f, 0.5f);
                badgeRt.anchorMax = new Vector2(0f, 0.5f);
                badgeRt.pivot = new Vector2(0f, 0.5f);
                badgeRt.anchoredPosition = Vector2.zero;
                badgeRt.sizeDelta = new Vector2(64f, 34f);
                badgeRt.GetComponent<Image>().raycastTarget = false;
                _tooltipSkillBadges[i] = badgeRt.GetComponent<Image>();
                _tooltipSkillBadgeTexts[i] = CreateLabel("Star", badgeRt, $"★{i + 3}", 18, TextAnchor.MiddleCenter, Color.white, 60f);
                StretchFull(_tooltipSkillBadgeTexts[i].rectTransform);

                _tooltipSkillNameTexts[i] = CreateDarkLabel("SkillName", rowRt, "Skill Name (6.0s)", 19, TextAnchor.MiddleLeft, InkDark, 290f);
                _tooltipSkillNameTexts[i].rectTransform.anchorMin = new Vector2(0f, 0f);
                _tooltipSkillNameTexts[i].rectTransform.anchorMax = new Vector2(0f, 1f);
                _tooltipSkillNameTexts[i].rectTransform.offsetMin = new Vector2(76f, 0f);
                _tooltipSkillNameTexts[i].rectTransform.offsetMax = new Vector2(365f, 0f);

                _tooltipSkillDescTexts[i] = CreateDarkLabel("SkillDesc", rowRt, "Description", 17, TextAnchor.MiddleLeft, InkMuted, 400f);
                _tooltipSkillDescTexts[i].rectTransform.anchorMin = new Vector2(0f, 0f);
                _tooltipSkillDescTexts[i].rectTransform.anchorMax = new Vector2(1f, 1f);
                _tooltipSkillDescTexts[i].rectTransform.offsetMin = new Vector2(372f, 0f);
                _tooltipSkillDescTexts[i].rectTransform.offsetMax = Vector2.zero;
            }

            // Action button description fallback
            _tooltipActionDescText = CreateDarkLabel("ActionDesc", card, "", 22, TextAnchor.UpperLeft, InkMuted, 760f);
            _tooltipActionDescText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _tooltipActionDescText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _tooltipActionDescText.rectTransform.offsetMin = new Vector2(26f, 24f);
            _tooltipActionDescText.rectTransform.offsetMax = new Vector2(-26f, -72f);
            _tooltipActionDescText.gameObject.SetActive(false);

            _tooltipObj = card.gameObject;
            _tooltipObj.SetActive(false);
        }

        private void BuildToastBanner()
        {
            Sprite pillSprite = _catalog != null && _catalog.UiPillBadge != null ? _catalog.UiPillBadge : _fallbackRounded;
            RectTransform rt = CreatePanel("ToastBanner", transform, pillSprite, new Color(0.08f, 0.12f, 0.20f, 0.92f));
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -96f);
            rt.sizeDelta = new Vector2(720f, 48f);
            rt.GetComponent<Image>().raycastTarget = false;
            _toastRect = rt;
            _toastText = CreateLabel("ToastText", rt, "", 23, TextAnchor.MiddleCenter, Color.white, 700f);
            StretchFull(_toastText.rectTransform);
            _toastObj = rt.gameObject;
            _toastObj.SetActive(false);
        }

        private void BuildDamageVignette()
        {
            RectTransform rt = CreatePanel("DamageVignette", transform, _fallbackFlat, new Color(0.92f, 0.14f, 0.18f, 0f));
            StretchFull(rt);
            _damageVignetteImg = rt.GetComponent<Image>();
            _damageVignetteImg.raycastTarget = false;
            rt.gameObject.SetActive(false);
        }

        private void BuildMilestoneBanner()
        {
            Sprite barSprite = _catalog != null && _catalog.UiBarFrame != null ? _catalog.UiBarFrame : _fallbackRounded;
            RectTransform rt = CreatePanel("MilestoneBanner", transform, barSprite, new Color(0.10f, 0.15f, 0.24f, 0.95f));
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 185f);
            rt.sizeDelta = new Vector2(540f, 94f);
            rt.GetComponent<Image>().raycastTarget = false;

            _milestoneRt = rt;
            _milestoneBg = rt.GetComponent<Image>();
            _milestoneCg = rt.gameObject.AddComponent<CanvasGroup>();
            _milestoneCg.blocksRaycasts = false;
            _milestoneCg.interactable = false;

            _milestoneTitleText = CreateLabel("Title", rt, "BOSS WAVE!", 30, TextAnchor.MiddleCenter, new Color(0.99f, 0.84f, 0.22f, 1f), 500f);
            _milestoneTitleText.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            _milestoneTitleText.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            _milestoneTitleText.rectTransform.offsetMin = new Vector2(16f, 0f);
            _milestoneTitleText.rectTransform.offsetMax = new Vector2(-16f, 0f);

            _milestoneSubText = CreateLabel("Sub", rt, "HOLD THE PRIME CORNERS!", 17, TextAnchor.MiddleCenter, new Color(0.86f, 0.92f, 0.99f, 1f), 500f);
            _milestoneSubText.rectTransform.anchorMin = new Vector2(0f, 0.10f);
            _milestoneSubText.rectTransform.anchorMax = new Vector2(1f, 0.46f);
            _milestoneSubText.rectTransform.offsetMin = new Vector2(16f, 0f);
            _milestoneSubText.rectTransform.offsetMax = new Vector2(-16f, 0f);

            _milestoneObj = rt.gameObject;
            _milestoneObj.SetActive(false);
        }

        private void BuildTitleOverlay()
        {
            Sprite creamSprite = _catalog != null && _catalog.UiPanelCream != null ? _catalog.UiPanelCream : _fallbackRounded;
            Sprite pillSprite = _catalog != null && _catalog.UiPillBadge != null ? _catalog.UiPillBadge : _fallbackRounded;

            RectTransform bg = CreatePanel("TitleOverlay", transform, _fallbackFlat, new Color(0.04f, 0.07f, 0.12f, 0.72f));
            StretchFull(bg);
            _titleOverlay = bg.gameObject;

            RectTransform card = CreatePanel("TitleCard", bg, creamSprite, Color.white);
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(1060f, 610f);
            _titleCardRt = card;
            _titleCg = card.gameObject.AddComponent<CanvasGroup>();

            // Left Header Zone: Brand Title + Subtitle (non-crowded)
            Text title = CreateLabel("TitleText", card, "DICE POP DEFENSE", 34, TextAnchor.MiddleLeft, new Color(0.98f, 0.65f, 0.06f, 1f), 420f);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(0f, 1f);
            title.rectTransform.pivot = new Vector2(0f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(30f, -15f);
            title.rectTransform.sizeDelta = new Vector2(420f, 40f);

            Text sub = CreateDarkLabel("Subtitle", card, "LIVE LEADERBOARD · MERGE & DEFEND W1-60", 14, TextAnchor.MiddleLeft, InkMuted, 420f);
            sub.rectTransform.anchorMin = new Vector2(0f, 1f);
            sub.rectTransform.anchorMax = new Vector2(0f, 1f);
            sub.rectTransform.pivot = new Vector2(0f, 1f);
            sub.rectTransform.anchoredPosition = new Vector2(32f, -56f);
            sub.rectTransform.sizeDelta = new Vector2(420f, 22f);

            // Center-Right Showcase Pill of all 5 Nano Banana Towers
            RectTransform scWrap = CreatePanel("TowerShowcasePill", card, pillSprite, new Color(0.90f, 0.94f, 0.98f, 1f));
            scWrap.anchorMin = new Vector2(0.5f, 1f);
            scWrap.anchorMax = new Vector2(0.5f, 1f);
            scWrap.pivot = new Vector2(0.5f, 1f);
            scWrap.anchoredPosition = new Vector2(40f, -18f);
            scWrap.sizeDelta = new Vector2(236f, 52f);
            scWrap.GetComponent<Image>().raycastTarget = false;

            var scLayout = scWrap.gameObject.AddComponent<HorizontalLayoutGroup>();
            scLayout.padding = new RectOffset(10, 10, 4, 4);
            scLayout.spacing = 6f;
            scLayout.childAlignment = TextAnchor.MiddleCenter;
            scLayout.childControlWidth = false;
            scLayout.childControlHeight = false;

            for (int i = 0; i < 5; i++)
            {
                var tGo = new GameObject($"Showcase_{i}", typeof(RectTransform), typeof(Image));
                tGo.transform.SetParent(scWrap, false);
                SetLayoutSize(tGo, 38f, 38f);
                var img = tGo.GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                if (_catalog != null) img.sprite = _catalog.GetTowerSprite((TowerType)i);
            }

            // Far-Right Online Status Pill & Refresh Button
            RectTransform statusRt = CreatePanel("StatusPill", card, pillSprite, new Color(0.18f, 0.32f, 0.52f, 1f));
            statusRt.anchorMin = new Vector2(1f, 1f);
            statusRt.anchorMax = new Vector2(1f, 1f);
            statusRt.pivot = new Vector2(1f, 1f);
            statusRt.anchoredPosition = new Vector2(-148f, -24f);
            statusRt.sizeDelta = new Vector2(196f, 36f);
            statusRt.GetComponent<Image>().raycastTarget = false;
            _lbStatusPill = statusRt.GetComponent<Image>();
            _lbStatusText = CreateLabel("StatusText", statusRt, "LOCAL ARCADE", 13, TextAnchor.MiddleCenter, Color.white, 186f);
            StretchFull(_lbStatusText.rectTransform);

            _lbRefreshBtn = CreateGlossyButton("RefreshBtn", card, "REFRESH", 15, new Color(0.18f, 0.56f, 0.92f, 1f), 110f, 42f, () =>
            {
                _leaderboardService?.FetchTop();
            });
            var refRt = _lbRefreshBtn.GetComponent<RectTransform>();
            refRt.anchorMin = new Vector2(1f, 1f);
            refRt.anchorMax = new Vector2(1f, 1f);
            refRt.pivot = new Vector2(1f, 1f);
            refRt.anchoredPosition = new Vector2(-28f, -21f);
            _lbRefreshText = _lbRefreshBtn.GetComponentInChildren<Text>();

            // Leaderboard Table Container
            RectTransform boardBox = CreatePanel("LeaderboardTable", card, _fallbackRounded, new Color(0.91f, 0.94f, 0.98f, 1f));
            boardBox.anchorMin = new Vector2(0.03f, 0.19f);
            boardBox.anchorMax = new Vector2(0.97f, 0.84f);
            boardBox.offsetMin = Vector2.zero;
            boardBox.offsetMax = Vector2.zero;

            RectTransform hdr = CreatePanel("HeaderStrip", boardBox, _fallbackFlat, new Color(0.118f, 0.161f, 0.231f, 1f));
            hdr.anchorMin = new Vector2(0f, 1f);
            hdr.anchorMax = new Vector2(1f, 1f);
            hdr.pivot = new Vector2(0.5f, 1f);
            hdr.anchoredPosition = Vector2.zero;
            hdr.sizeDelta = new Vector2(0f, 36f);
            CreateHeaderCol(hdr, "RANK", 0.00f, 0.10f, TextAnchor.MiddleCenter);
            CreateHeaderCol(hdr, "PLAYER", 0.10f, 0.42f, TextAnchor.MiddleLeft);
            CreateHeaderCol(hdr, "WAVE", 0.42f, 0.58f, TextAnchor.MiddleCenter);
            CreateHeaderCol(hdr, "MODE", 0.58f, 0.78f, TextAnchor.MiddleCenter);
            CreateHeaderCol(hdr, "SCORE", 0.78f, 0.98f, TextAnchor.MiddleRight);

            // ScrollRect + Masked Viewport
            var scrollGo = new GameObject("ScrollArea", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            scrollGo.transform.SetParent(boardBox, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(6f, 6f);
            scrollRt.offsetMax = new Vector2(-6f, -38f);
            var maskImg = scrollGo.GetComponent<Image>();
            maskImg.color = new Color(1f, 1f, 1f, 0.02f);
            scrollGo.GetComponent<Mask>().showMaskGraphic = false;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollRt, false);
            _lbListContent = contentGo.GetComponent<RectTransform>();
            _lbListContent.anchorMin = new Vector2(0f, 1f);
            _lbListContent.anchorMax = new Vector2(1f, 1f);
            _lbListContent.pivot = new Vector2(0.5f, 1f);
            _lbListContent.anchoredPosition = Vector2.zero;
            _lbListContent.sizeDelta = new Vector2(0f, 0f);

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

            // Footer: Rank Notice + PLAY GAME Button
            _lbFooterHintText = CreateDarkLabel("FooterHint", card, "① SUMMON   ▶   ② MERGE ★3~7   ▶   ③ MOVE IN PREP", 16, TextAnchor.MiddleLeft, InkMuted, 640f);
            _lbFooterHintText.rectTransform.anchorMin = new Vector2(0.03f, 0.03f);
            _lbFooterHintText.rectTransform.anchorMax = new Vector2(0.62f, 0.16f);
            _lbFooterHintText.rectTransform.offsetMin = Vector2.zero;
            _lbFooterHintText.rectTransform.offsetMax = Vector2.zero;

            Button playBtn = CreateGlossyButton("PlayBtn", card, "PLAY GAME", 30, new Color(0.16f, 0.78f, 0.38f, 1f), 320f, 76f, () =>
            {
                _leaderboardService?.ClearHighlight();
                gameManager?.StartNewGame();
            });
            var playRt = playBtn.GetComponent<RectTransform>();
            playRt.anchorMin = new Vector2(1f, 0f);
            playRt.anchorMax = new Vector2(1f, 0f);
            playRt.pivot = new Vector2(1f, 0f);
            playRt.anchoredPosition = new Vector2(-32f, 20f);

            RefreshLeaderboardTable();
        }

        private void CreateHeaderCol(RectTransform parent, string label, float minX, float maxX, TextAnchor align)
        {
            Text txt = CreateLabel($"Hdr_{label}", parent, label, 15, align, new Color(0.84f, 0.90f, 0.98f, 1f), 200f);
            txt.rectTransform.anchorMin = new Vector2(minX, 0f);
            txt.rectTransform.anchorMax = new Vector2(maxX, 1f);
            txt.rectTransform.offsetMin = new Vector2(6f, 0f);
            txt.rectTransform.offsetMax = new Vector2(-6f, 0f);
        }

        private LeaderboardRowView GetOrCreateLeaderboardRow(int index)
        {
            while (_lbRows.Count <= index)
            {
                int rowIdx = _lbRows.Count;
                Sprite pillSprite = _catalog != null && _catalog.UiPillBadge != null ? _catalog.UiPillBadge : _fallbackRounded;

                RectTransform rowRt = CreatePanel($"Row_{rowIdx}", _lbListContent, _fallbackRounded, Color.white);
                SetLayoutSize(rowRt.gameObject, 940f, 36f);
                rowRt.GetComponent<Image>().raycastTarget = false;

                RectTransform rankPill = CreatePanel("RankPill", rowRt, pillSprite, new Color(0.28f, 0.36f, 0.48f, 1f));
                rankPill.anchorMin = new Vector2(0.05f, 0.5f);
                rankPill.anchorMax = new Vector2(0.05f, 0.5f);
                rankPill.pivot = new Vector2(0.5f, 0.5f);
                rankPill.anchoredPosition = Vector2.zero;
                rankPill.sizeDelta = new Vector2(56f, 26f);
                rankPill.GetComponent<Image>().raycastTarget = false;
                Text rankTxt = CreateLabel("RankTxt", rankPill, "#1", 15, TextAnchor.MiddleCenter, Color.white, 54f);
                StretchFull(rankTxt.rectTransform);

                Text playerTxt = CreateDarkLabel("PlayerTxt", rowRt, "PLAYER", 18, TextAnchor.MiddleLeft, InkDark, 280f);
                playerTxt.rectTransform.anchorMin = new Vector2(0.10f, 0f);
                playerTxt.rectTransform.anchorMax = new Vector2(0.42f, 1f);
                playerTxt.rectTransform.offsetMin = new Vector2(6f, 0f);
                playerTxt.rectTransform.offsetMax = new Vector2(-4f, 0f);

                Text waveTxt = CreateDarkLabel("WaveTxt", rowRt, "W50", 17, TextAnchor.MiddleCenter, InkDark, 140f);
                waveTxt.rectTransform.anchorMin = new Vector2(0.42f, 0f);
                waveTxt.rectTransform.anchorMax = new Vector2(0.58f, 1f);
                waveTxt.rectTransform.offsetMin = Vector2.zero;
                waveTxt.rectTransform.offsetMax = Vector2.zero;

                RectTransform badgePill = CreatePanel("BadgePill", rowRt, pillSprite, new Color(0.20f, 0.56f, 0.92f, 1f));
                badgePill.anchorMin = new Vector2(0.68f, 0.5f);
                badgePill.anchorMax = new Vector2(0.68f, 0.5f);
                badgePill.pivot = new Vector2(0.5f, 0.5f);
                badgePill.anchoredPosition = Vector2.zero;
                badgePill.sizeDelta = new Vector2(142f, 25f);
                badgePill.GetComponent<Image>().raycastTarget = false;
                Text badgeTxt = CreateLabel("BadgeTxt", badgePill, "DEFENSE", 13, TextAnchor.MiddleCenter, Color.white, 136f);
                StretchFull(badgeTxt.rectTransform);

                Text scoreTxt = CreateDarkLabel("ScoreTxt", rowRt, "0", 18, TextAnchor.MiddleRight, InkDark, 200f);
                scoreTxt.rectTransform.anchorMin = new Vector2(0.78f, 0f);
                scoreTxt.rectTransform.anchorMax = new Vector2(0.98f, 1f);
                scoreTxt.rectTransform.offsetMin = new Vector2(4f, 0f);
                scoreTxt.rectTransform.offsetMax = new Vector2(-8f, 0f);

                _lbRows.Add(new LeaderboardRowView
                {
                    Root = rowRt.gameObject,
                    Bg = rowRt.GetComponent<Image>(),
                    RankPill = rankPill.GetComponent<Image>(),
                    RankText = rankTxt,
                    PlayerText = playerTxt,
                    WaveText = waveTxt,
                    BadgePill = badgePill.GetComponent<Image>(),
                    BadgeText = badgeTxt,
                    ScoreText = scoreTxt
                });
            }
            return _lbRows[index];
        }

        private void RefreshLeaderboardTable()
        {
            if (_lbListContent == null) return;

            if (_leaderboardService != null)
            {
                _lbStatusText.text = _leaderboardService.LastStatusMessage;
                _lbStatusPill.color = _leaderboardService.LastSyncWasOnline
                    ? new Color(0.14f, 0.64f, 0.36f, 1f)
                    : (_leaderboardService.IsBusy ? new Color(0.92f, 0.55f, 0.12f, 1f) : new Color(0.24f, 0.36f, 0.54f, 1f));
                if (_lbRefreshBtn != null) _lbRefreshBtn.interactable = !_leaderboardService.IsBusy;
                if (_lbRefreshText != null) _lbRefreshText.text = _leaderboardService.IsBusy ? "..." : "REFRESH";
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
                    ? new Color(1.0f, 0.94f, 0.68f, 1f)
                    : ((i % 2 == 0) ? Color.white : new Color(0.95f, 0.97f, 1.0f, 1f));

                int rankNum = i + 1;
                row.RankText.text = rankNum == 1 ? "★#1" : $"#{rankNum}";
                if (rankNum == 1) row.RankPill.color = new Color(0.95f, 0.68f, 0.08f, 1f);
                else if (rankNum == 2) row.RankPill.color = new Color(0.55f, 0.62f, 0.72f, 1f);
                else if (rankNum == 3) row.RankPill.color = new Color(0.76f, 0.45f, 0.22f, 1f);
                else row.RankPill.color = new Color(0.24f, 0.32f, 0.45f, 1f);

                row.PlayerText.text = isMe ? $"★ {e.nickname}  (NEW)" : e.nickname;
                row.PlayerText.color = isMe ? new Color(0.68f, 0.34f, 0.02f, 1f) : InkDark;
                row.WaveText.text = $"W{e.clearedWave} · ♥{e.remainingLives}";
                row.BadgeText.text = string.IsNullOrEmpty(e.modeBadge) ? "DEFENSE" : e.modeBadge;
                row.BadgePill.color = GetModeBadgeColor(row.BadgeText.text);
                row.ScoreText.text = e.score.ToString("N0");
            }

            for (int i = showCount; i < _lbRows.Count; i++)
            {
                _lbRows[i].Root.SetActive(false);
            }

            if (_lbFooterHintText != null)
            {
                if (myRank > 0)
                {
                    _lbFooterHintText.text = $"★ YOUR RUN REGISTERED AT RANK #{myRank}! PRESS PLAY GAME TO BEAT IT!";
                    _lbFooterHintText.color = new Color(0.75f, 0.36f, 0.02f, 1f);
                }
                else
                {
                    _lbFooterHintText.text = "① SUMMON   ▶   ② MERGE ★3~7   ▶   ③ MOVE IN PREP";
                    _lbFooterHintText.color = InkMuted;
                }
            }
        }

        private static Color GetModeBadgeColor(string badge)
        {
            switch (badge)
            {
                case "APEX MASTER": return new Color(0.66f, 0.26f, 0.92f, 1f);
                case "APEX": return new Color(0.94f, 0.44f, 0.14f, 1f);
                case "CLEAR": return new Color(0.14f, 0.70f, 0.36f, 1f);
                case "ENDLESS": return new Color(0.08f, 0.65f, 0.72f, 1f);
                default: return new Color(0.22f, 0.52f, 0.88f, 1f);
            }
        }

        private void BuildResultOverlay()
        {
            Sprite creamSprite = _catalog != null && _catalog.UiPanelCream != null ? _catalog.UiPanelCream : _fallbackRounded;
            Sprite pillSprite = _catalog != null && _catalog.UiPillBadge != null ? _catalog.UiPillBadge : _fallbackRounded;

            RectTransform bg = CreatePanel("ResultOverlay", transform, _fallbackFlat, new Color(0.04f, 0.07f, 0.12f, 0.80f));
            StretchFull(bg);
            _resultOverlay = bg.gameObject;

            // Shifted +28px up so Android soft keyboard stays below Nickname InputField
            RectTransform card = CreatePanel("ResultCard", bg, creamSprite, Color.white);
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = new Vector2(0f, 28f);
            card.sizeDelta = new Vector2(880f, 510f);
            _resultCardRt = card;
            _resultCg = card.gameObject.AddComponent<CanvasGroup>();

            _resultTitleText = CreateLabel("ResultTitle", card, "VICTORY!", 48, TextAnchor.MiddleCenter, Color.white, 820f);
            _resultTitleText.rectTransform.anchorMin = new Vector2(0f, 0.71f);
            _resultTitleText.rectTransform.anchorMax = new Vector2(1f, 0.93f);
            _resultTitleText.rectTransform.offsetMin = Vector2.zero;
            _resultTitleText.rectTransform.offsetMax = Vector2.zero;

            _resultDescText = CreateDarkLabel("ResultDesc", card, "", 20, TextAnchor.MiddleCenter, InkMuted, 820f);
            _resultDescText.rectTransform.anchorMin = new Vector2(0.04f, 0.58f);
            _resultDescText.rectTransform.anchorMax = new Vector2(0.96f, 0.70f);
            _resultDescText.rectTransform.offsetMin = Vector2.zero;
            _resultDescText.rectTransform.offsetMax = Vector2.zero;

            RectTransform statsPill = CreatePanel("RunStatsPill", card, pillSprite, new Color(0.90f, 0.94f, 0.99f, 1f));
            statsPill.anchorMin = new Vector2(0.06f, 0.44f);
            statsPill.anchorMax = new Vector2(0.94f, 0.56f);
            statsPill.offsetMin = Vector2.zero;
            statsPill.offsetMax = Vector2.zero;
            statsPill.GetComponent<Image>().raycastTarget = false;
            _resultStatsText = CreateDarkLabel("RunStatsText", statsPill, "SCORE 0", 19, TextAnchor.MiddleCenter, InkDark, 760f);
            StretchFull(_resultStatsText.rectTransform);

            // Nickname + Register Score Row
            var regRow = new GameObject("RegisterRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            regRow.transform.SetParent(card, false);
            var regRt = regRow.GetComponent<RectTransform>();
            regRt.anchorMin = new Vector2(0.5f, 0.24f);
            regRt.anchorMax = new Vector2(0.5f, 0.40f);
            regRt.sizeDelta = new Vector2(780f, 68f);
            var regHlg = regRow.GetComponent<HorizontalLayoutGroup>();
            regHlg.spacing = 18f;
            regHlg.childAlignment = TextAnchor.MiddleCenter;
            regHlg.childControlWidth = false;
            regHlg.childControlHeight = false;

            _nicknameInput = CreateNicknameInput(regRt, 420f, 64f);
            _submitScoreBtn = CreateGlossyButton("RegisterBtn", regRt, "REGISTER RANK", 22, new Color(0.16f, 0.58f, 0.96f, 1f), 320f, 64f, HandleSubmitScoreClicked);
            _submitScoreBtnBg = _submitScoreBtn.GetComponent<Image>();
            _submitScoreBtnText = _submitScoreBtn.GetComponentInChildren<Text>();

            // Bottom Action Buttons Row
            var row = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(card, false);
            var rowRt = row.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 0f);
            rowRt.anchorMax = new Vector2(0.5f, 0f);
            rowRt.pivot = new Vector2(0.5f, 0f);
            rowRt.anchoredPosition = new Vector2(0f, 22f);
            rowRt.sizeDelta = new Vector2(820f, 88f);

            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 18f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            Button endlessBtn = CreateGlossyButton("EndlessBtn", rowRt, "CHALLENGE +10W", 21, new Color(0.66f, 0.34f, 0.96f, 1f), 255f, 80f, () =>
            {
                if (gameManager == null) return;
                if (!gameManager.IsChallengeMode && !gameManager.IsEndless && gameManager.CurrentWave <= WaveDatabase.TotalCampaignWaves)
                    gameManager.StartChallenge10Waves();
                else
                    gameManager.ContinueEndlessMode();
            });
            _endlessBtnObj = endlessBtn.gameObject;
            _endlessBtnText = endlessBtn.GetComponentInChildren<Text>();

            CreateGlossyButton("LeaderboardBtn", rowRt, "LEADERBOARD", 21, new Color(0.28f, 0.38f, 0.52f, 1f), 245f, 80f, () =>
            {
                gameManager?.ReturnToLeaderboardTitle();
            });

            CreateGlossyButton("PlayAgainBtn", rowRt, "PLAY AGAIN", 23, new Color(0.16f, 0.78f, 0.38f, 1f), 255f, 80f, () => gameManager?.StartNewGame());
        }

        private InputField CreateNicknameInput(RectTransform parent, float w, float h)
        {
            RectTransform box = CreatePanel("NicknameInput", parent, _fallbackRounded, new Color(0.95f, 0.97f, 1.0f, 1f));
            SetLayoutSize(box.gameObject, w, h);

            var input = box.gameObject.AddComponent<InputField>();
            input.characterLimit = 12;
            input.lineType = InputField.LineType.SingleLine;
            input.contentType = InputField.ContentType.Standard;
            input.keyboardType = TouchScreenKeyboardType.Default;

            Text placeholder = CreateDarkLabel("Placeholder", box, "ENTER NICKNAME (2-12)...", 19, TextAnchor.MiddleLeft, new Color(0.55f, 0.62f, 0.72f, 1f), w - 28f);
            placeholder.supportRichText = false;
            StretchFull(placeholder.rectTransform);
            placeholder.rectTransform.offsetMin = new Vector2(16f, 6f);
            placeholder.rectTransform.offsetMax = new Vector2(-16f, -6f);

            Text textComp = CreateDarkLabel("Text", box, "", 23, TextAnchor.MiddleLeft, InkDark, w - 28f);
            textComp.supportRichText = false;
            StretchFull(textComp.rectTransform);
            textComp.rectTransform.offsetMin = new Vector2(16f, 6f);
            textComp.rectTransform.offsetMax = new Vector2(-16f, -6f);

            input.placeholder = placeholder;
            input.textComponent = textComp;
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
            var go = new GameObject(objName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite != null ? sprite : _fallbackRounded;
            img.type = Image.Type.Sliced;
            img.color = color;
            return go.GetComponent<RectTransform>();
        }

        private Text CreateLabel(string objName, Transform parent, string text, int fontSize, TextAnchor align, Color color, float width)
        {
            var go = new GameObject(objName, typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, 50f);

            var txt = go.GetComponent<Text>();
            txt.font = _font;
            txt.text = text;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;

            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.08f, 0.14f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);
            return txt;
        }

        private Text CreateDarkLabel(string objName, Transform parent, string text, int fontSize, TextAnchor align, Color color, float width)
        {
            var go = new GameObject(objName, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, 50f);

            var txt = go.GetComponent<Text>();
            txt.font = _font;
            txt.text = text;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private Button CreateGlossyButton(
            string objName,
            Transform parent,
            string label,
            int fontSize,
            Color bgColor,
            float w,
            float h,
            Action onClick,
            Action<bool> onHover = null)
        {
            Sprite btnSprite = _catalog != null && _catalog.UiBtnGlossy != null ? _catalog.UiBtnGlossy : _fallbackRounded;
            RectTransform rt = CreatePanel(objName, parent, btnSprite, bgColor);
            SetLayoutSize(rt.gameObject, w, h);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            rt.gameObject.AddComponent<CasualButtonJuice>().Configure(onHover);

            if (!string.IsNullOrEmpty(label))
            {
                Text txt = CreateLabel("Label", rt, label, fontSize, TextAnchor.MiddleCenter, Color.white, w - 12f);
                StretchFull(txt.rectTransform);
                txt.rectTransform.offsetMin = new Vector2(6f, 6f);
                txt.rectTransform.offsetMax = new Vector2(-6f, -4f);
            }
            return btn;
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

        private static Sprite CreateRoundedSprite()
        {
            const int size = 32;
            const int radius = 8;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = 0;
                    int dy = 0;
                    if (x < radius) dx = radius - x;
                    else if (x >= size - radius) dx = x - (size - radius - 1);
                    if (y < radius) dy = radius - y;
                    else if (y >= size - radius) dy = y - (size - radius - 1);

                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    byte alpha = dist <= radius ? (byte)255 : (byte)0;
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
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
                new Vector4(radius, radius, radius, radius));
        }
    }
}
