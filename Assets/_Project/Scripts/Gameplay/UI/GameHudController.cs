using System;
using System.Collections.Generic;
using MergeDefence.Core;
using MergeDefence.Gameplay.Leaderboard;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MergeDefence.Gameplay.UI
{
    public sealed class GameHudController : MonoBehaviour
    {
        private const string LangPrefKey = "DicePop_Lang";

        // Unified "Botanical Tabletop Luxury" Palette Tokens
        private static readonly Color DockBorder = new Color(0.208f, 0.329f, 0.298f, 1f);      // #35544C
        private static readonly Color DockFill = new Color(0.090f, 0.153f, 0.141f, 0.95f);     // #172724
        private static readonly Color PillBorder = new Color(0.247f, 0.388f, 0.353f, 1f);      // #3F635A
        private static readonly Color PillFill = new Color(0.125f, 0.212f, 0.196f, 1f);        // #203632
        private static readonly Color WellFill = new Color(0.067f, 0.118f, 0.110f, 1f);        // #111E1C
        private static readonly Color CardFillAfford = new Color(0.133f, 0.231f, 0.212f, 1f);  // #223B36
        private static readonly Color CardFillLocked = new Color(0.094f, 0.165f, 0.153f, 1f);  // #182A27
        private static readonly Color CardBorderLocked = new Color(0.173f, 0.275f, 0.251f, 1f);// #2C4640

        private static readonly Color CreamBorder = new Color(0.839f, 0.643f, 0.271f, 1f);     // #D6A445
        private static readonly Color CreamFill = new Color(0.980f, 0.965f, 0.933f, 1f);       // #FAF6EE
        private static readonly Color InkDark = new Color(0.102f, 0.169f, 0.157f, 1f);         // #1A2B28
        private static readonly Color InkMuted = new Color(0.322f, 0.408f, 0.388f, 1f);        // #526863
        private static readonly Color SlateMuted = new Color(0.561f, 0.663f, 0.635f, 1f);      // #8FA9A2

        private static readonly Color AccentGold = new Color(0.898f, 0.663f, 0.220f, 1f);      // #E5A938
        private static readonly Color AccentCaramelBtn = new Color(0.796f, 0.502f, 0.086f, 1f);// #CB8016 (richer CTA fill for crisp white label)
        private static readonly Color AccentEmerald = new Color(0.137f, 0.643f, 0.333f, 1f);   // #23A455
        private static readonly Color AccentTeal = new Color(0.161f, 0.537f, 0.769f, 1f);      // #2989C4
        private static readonly Color AccentCrimson = new Color(0.863f, 0.282f, 0.282f, 1f);   // #DC4848
        private static readonly Color AccentAmethyst = new Color(0.541f, 0.310f, 0.827f, 1f);  // #8A4FD3

        private static readonly Color TableHeaderBg = new Color(0.106f, 0.188f, 0.173f, 1f);   // #1B302C
        private static readonly Color TableBorder = new Color(0.835f, 0.812f, 0.753f, 1f);     // #D5CFC0
        private static readonly Color TableFill = new Color(0.937f, 0.925f, 0.894f, 1f);       // #EFECE4
        private static readonly Color TableRowAlt = new Color(0.969f, 0.957f, 0.929f, 1f);     // #F7F4ED

        [SerializeField] private GameManager gameManager;

        private AudioManager _audioManager;
        private BalloonManager _balloonManager;
        private DragInputController _dragController;
        private FloatingTextManager _floatingTexts;
        private LeaderboardService _leaderboardService;

        private TMP_FontAsset _displayFont;
        private TMP_FontAsset _uiBoldFont;
        private TMP_FontAsset _uiSemiFont;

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
        private TextMeshProUGUI _topHelpBtnText;
        private TextMeshProUGUI _topLangBtnText;
        private UnityEngine.UI.Image _muteBtnFace;
        private UnityEngine.UI.Image _muteIconImg;
        private UnityEngine.UI.Image _speedBtnFace;
        private TextMeshProUGUI _speedBtnText;
        private TextMeshProUGUI _restartBtnText;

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
        private UnityEngine.UI.Image _milestoneBorderImg;
        private UnityEngine.UI.Image _milestoneTopAccentBar;
        private UnityEngine.UI.Image _milestoneBottomAccentBar;
        private UnityEngine.UI.Image _milestoneBadgeBg;
        private TextMeshProUGUI _milestoneBadgeText;
        private TextMeshProUGUI _milestoneTitleText;
        private RectTransform _milestoneTitleRt;
        private TextMeshProUGUI _milestoneSubText;
        private float _milestoneElapsed;
        private float _milestoneDuration;
        private readonly Queue<AchievementBannerData> _bannerQueue = new Queue<AchievementBannerData>(4);

        // Tower Targeting & Skill Inspector
        private GameObject _inspectorObj;
        private UnityEngine.UI.Image _inspectorIcon;
        private TextMeshProUGUI _inspectorInfoText;
        private TextMeshProUGUI _inspectorTargetLabelText;
        private TextMeshProUGUI _inspectorTargetDescText;
        private readonly UnityEngine.UI.Image[] _targetModeFaces = new UnityEngine.UI.Image[3];
        private readonly TextMeshProUGUI[] _targetModeTexts = new TextMeshProUGUI[3];
        private readonly UnityEngine.UI.Image[] _skillChipBgs = new UnityEngine.UI.Image[3];
        private readonly TextMeshProUGUI[] _skillChipTexts = new TextMeshProUGUI[3];

        // Bottom Bar
        private readonly UnityEngine.UI.Button[] _powerBtns = new UnityEngine.UI.Button[5];
        private readonly UnityEngine.UI.Image[] _powerCardBorders = new UnityEngine.UI.Image[5];
        private readonly UnityEngine.UI.Image[] _powerCardFills = new UnityEngine.UI.Image[5];
        private readonly UnityEngine.UI.Image[,] _powerLvBars = new UnityEngine.UI.Image[5, EconomyState.MaxPowerUpLevel];
        private readonly TextMeshProUGUI[] _powerNameTexts = new TextMeshProUGUI[5];
        private readonly TextMeshProUGUI[] _powerLvTexts = new TextMeshProUGUI[5];
        private readonly TextMeshProUGUI[] _powerCostTexts = new TextMeshProUGUI[5];

        private UnityEngine.UI.Button _shuffleBtn;
        private UnityEngine.UI.Image _shuffleBtnFace;
        private TextMeshProUGUI _shuffleTitleText;
        private TextMeshProUGUI _shuffleCostText;
        private TextMeshProUGUI _shuffleSubText;

        private UnityEngine.UI.Button _nextWaveBtn;
        private UnityEngine.UI.Image _nextWaveBtnFace;
        private TextMeshProUGUI _nextWaveTitleText;
        private TextMeshProUGUI _nextWaveSubText;

        private UnityEngine.UI.Button _summonBtn;
        private UnityEngine.UI.Image _summonBtnFace;
        private TextMeshProUGUI _summonTitleText;
        private TextMeshProUGUI _summonCostText;
        private RectTransform _summonHoldFillRt;
        private UnityEngine.UI.Image _summonHoldFillImg;
        private CasualButtonJuice _summonJuice;

        private UnityEngine.UI.Button _autoMergeBtn;
        private UnityEngine.UI.Image _autoMergeBtnFace;
        private TextMeshProUGUI _autoMergeTitleText;
        private TextMeshProUGUI _autoMergeSubText;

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
        private bool _isTooltipPinned;
        private int _pinnedActionIndex = -1;
        private int _tooltipDismissedFrame = -1;
        private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>(16);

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
            public LayoutElement LayoutElem;
            public GameObject ColumnsGroup;
            public UnityEngine.UI.Image RankPill;
            public TextMeshProUGUI RankText;
            public TextMeshProUGUI PlayerText;
            public TextMeshProUGUI WaveText;
            public UnityEngine.UI.Image BadgePill;
            public TextMeshProUGUI BadgeText;
            public TextMeshProUGUI ScoreText;
            public GameObject EllipsisGroup;
            public TextMeshProUGUI EllipsisText;
        }

        private GameObject _titleOverlay;
        private RectTransform _titleCardRt;
        private CanvasGroup _titleCg;
        private float _titlePopTimer;
        private bool _wasTitleVisible;
        private TextMeshProUGUI _brandKickerText;
        private TextMeshProUGUI _titleSubText;
        private TextMeshProUGUI _titleModeTagText;
        private TextMeshProUGUI _titleLangBtnText;
        private TextMeshProUGUI _titleHelpBtnText;
        private TextMeshProUGUI _lbHeadingText;
        private readonly TextMeshProUGUI[] _lbHeaderCols = new TextMeshProUGUI[5];
        private RectTransform _lbHeaderColsRt;
        private TextMeshProUGUI _lbDiceMetaText;
        private TextMeshProUGUI _playBtnText;
        private UnityEngine.UI.Image _lbStatusPill;
        private TextMeshProUGUI _lbStatusText;
        private UnityEngine.UI.Button _lbToggleFullBtn;
        private UnityEngine.UI.Image _lbToggleFullFace;
        private TextMeshProUGUI _lbToggleFullText;
        private UnityEngine.UI.Button _lbRefreshBtn;
        private TextMeshProUGUI _lbRefreshText;
        private RectTransform _lbScrollAreaRt;
        private ScrollRect _lbScrollRect;
        private RectTransform _lbScrollbarRt;
        private Scrollbar _lbScrollbar;
        private TextMeshProUGUI _lbEmptyListText;
        private TextMeshProUGUI _lbFooterSummaryText;
        private UnityEngine.UI.Button _lbJumpToMeBtn;
        private TextMeshProUGUI _lbJumpToMeText;
        private bool _lbFullListMode;
        private int _lbFullMyRankIndex = -1;
        private int _lbFullTotalCount;
        private RectTransform _lbListContent;
        private readonly List<LeaderboardRowView> _lbRows = new List<LeaderboardRowView>(32);

        private GameObject _resultOverlay;
        private RectTransform _resultCardRt;
        private CanvasGroup _resultCg;
        private float _resultPopTimer;
        private bool _wasResultVisible;
        private TextMeshProUGUI _resultTitleText;
        private TextMeshProUGUI _resultDescText;
        private TextMeshProUGUI _resultStatsText;
        private TMP_InputField _nicknameInput;
        private TextMeshProUGUI _nicknamePlaceholderText;
        private UnityEngine.UI.Button _submitScoreBtn;
        private UnityEngine.UI.Image _submitScoreBtnFace;
        private TextMeshProUGUI _submitScoreBtnText;
        private GameObject _endlessBtnObj;
        private UnityEngine.UI.Image _endlessBtnFace;
        private TextMeshProUGUI _endlessBtnText;
        private TextMeshProUGUI _resultLeaderboardBtnText;
        private UnityEngine.UI.Image _resultPlayAgainBtnFace;
        private TextMeshProUGUI _resultPlayAgainBtnText;
        private bool _scoreSubmittedThisRun;
        private int _lastSubmittedRank;
        private bool _lastSubmitWasOnline;

        // Help Overlay
        private GameObject _helpOverlay;
        private RectTransform _helpCardRt;
        private CanvasGroup _helpCg;
        private float _helpPopTimer;
        private TextMeshProUGUI _helpKickerText;
        private TextMeshProUGUI _helpTitleText;
        private TextMeshProUGUI _helpCloseTopText;
        private TextMeshProUGUI _helpCloseBottomText;
        private TextMeshProUGUI _helpFooterTipText;
        private TextMeshProUGUI _helpLeftHeadingText;
        private TextMeshProUGUI _helpRightHeadingText;
        private readonly TextMeshProUGUI[] _helpActionBadges = new TextMeshProUGUI[4];
        private readonly TextMeshProUGUI[] _helpActionTitles = new TextMeshProUGUI[4];
        private readonly TextMeshProUGUI[] _helpActionDescs = new TextMeshProUGUI[4];
        private readonly TextMeshProUGUI[] _helpDiceNames = new TextMeshProUGUI[5];
        private readonly TextMeshProUGUI[] _helpDiceRoles = new TextMeshProUGUI[5];
        private readonly TextMeshProUGUI[] _helpDiceDescs = new TextMeshProUGUI[5];
        private TextMeshProUGUI _helpTipsTitleText;
        private TextMeshProUGUI _helpTipsDescText;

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
            GameLocalization.OnLanguageChanged += HandleLanguageChanged;
            ApplyLocalizedStaticTexts();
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
            GameLocalization.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void OnDestroy()
        {
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            ApplyLocalizedStaticTexts();
            Refresh();
        }

        private void ToggleLanguageAndSave()
        {
            GameLocalization.ToggleLanguage();
            PlayerPrefs.SetInt(LangPrefKey, (int)GameLocalization.Current);
            PlayerPrefs.Save();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_helpOverlay != null && _helpOverlay.activeSelf && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HideHelpOverlay();
            }

            if (IsTooltipPinned && Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
            {
                Vector2 pressPos = Pointer.current.position.ReadValue();
                if (!IsScreenPointOverUi(pressPos))
                {
                    TryDismissPinnedTooltipOnMapTap();
                }
            }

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
                _damageVignetteImg.color = new Color(0.86f, 0.24f, 0.24f, 0.34f * t);
                if (_vignetteTimer <= 0f) _damageVignetteImg.gameObject.SetActive(false);
            }

            // Gentle CTA pulse on START W# button during Prep (without fighting CasualButtonJuice)
            if (_nextWaveTitleText != null && _nextWaveBtnFace != null && _nextWaveBtn != null &&
                gameManager != null && gameManager.Phase == GamePhase.Prep && _nextWaveBtn.interactable)
            {
                float s01 = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
                float pulse = 1f + 0.04f * s01;
                _nextWaveTitleText.transform.localScale = new Vector3(pulse, pulse, 1f);
                SetArcadeButtonColor(_nextWaveBtnFace, Color.Lerp(
                    AccentEmerald,
                    new Color(0.200f, 0.780f, 0.420f, 1f),
                    s01));
            }
            else if (_nextWaveTitleText != null && _nextWaveTitleText.transform.localScale != Vector3.one)
            {
                _nextWaveTitleText.transform.localScale = Vector3.one;
            }

            // Overlay OutBack pop-in transitions
            TickOverlayTransition(_titleOverlay, _titleCardRt, _titleCg, ref _titlePopTimer, dt);
            TickOverlayTransition(_resultOverlay, _resultCardRt, _resultCg, ref _resultPopTimer, dt);
            TickOverlayTransition(_helpOverlay, _helpCardRt, _helpCg, ref _helpPopTimer, dt);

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

        public void ShowMilestoneBanner(AchievementBannerData data)
        {
            EnsureBuilt();
            if (_milestoneObj == null) return;
            if (_milestoneObj.activeSelf)
            {
                if (_bannerQueue.Count < 4)
                {
                    _bannerQueue.Enqueue(data);
                }
                _milestoneDuration = Mathf.Min(_milestoneDuration, Mathf.Max(_milestoneElapsed + 0.28f, 1.15f));
                return;
            }
            DisplayMilestoneBanner(data);
        }

        private void DisplayMilestoneBanner(AchievementBannerData data)
        {
            if (_milestoneObj == null) return;

            Color accent = data.Accent;
            if (_milestoneTopAccentBar != null) _milestoneTopAccentBar.color = new Color(accent.r, accent.g, accent.b, 0.95f);
            if (_milestoneBottomAccentBar != null) _milestoneBottomAccentBar.color = new Color(accent.r, accent.g, accent.b, 0.72f);
            if (_milestoneBadgeBg != null)
            {
                Color badgeCol = Color.Lerp(accent, new Color(0.06f, 0.09f, 0.11f, 1f), 0.30f);
                _milestoneBadgeBg.color = new Color(badgeCol.r, badgeCol.g, badgeCol.b, 0.90f);
            }
            if (_milestoneBadgeText != null) _milestoneBadgeText.text = string.IsNullOrEmpty(data.Badge) ? "★" : data.Badge;

            _milestoneTitleText.text = data.Title;
            _milestoneTitleText.color = Color.Lerp(accent, Color.white, 0.62f);
            if (_milestoneTitleRt != null) _milestoneTitleRt.localScale = Vector3.one;
            _milestoneSubText.text = data.Subtitle;

            _milestoneElapsed = 0f;
            _milestoneDuration = Mathf.Clamp(data.Duration * 0.78f, 1.25f, 1.80f);
            _milestoneObj.SetActive(true);
            _milestoneRt.anchoredPosition = new Vector2(0f, 52f);
            _milestoneRt.localScale = new Vector3(0.72f, 0.72f, 1f);
            _milestoneCg.alpha = 0f;
        }

        public void ClearMilestoneBanners()
        {
            _bannerQueue.Clear();
            if (_milestoneObj != null)
            {
                _milestoneObj.SetActive(false);
            }
        }

        private void TickMilestoneBanner(float dt)
        {
            if (_milestoneObj == null || !_milestoneObj.activeSelf) return;
            _milestoneElapsed += dt;
            if (_milestoneElapsed >= _milestoneDuration)
            {
                if (_bannerQueue.Count > 0)
                {
                    DisplayMilestoneBanner(_bannerQueue.Dequeue());
                }
                else
                {
                    _milestoneObj.SetActive(false);
                }
                return;
            }

            const float maxAlpha = 0.95f;
            float inDur = 0.22f;
            float outDur = 0.22f;
            float outStart = _milestoneDuration - outDur;
            if (_milestoneElapsed < inDur)
            {
                float p = _milestoneElapsed / inDur;
                float s = Mathf.LerpUnclamped(0.72f, 1.0f, Ease.OutBack(p));
                _milestoneRt.localScale = new Vector3(s, s, 1f);
                _milestoneCg.alpha = maxAlpha * Ease.OutCubic(p);
                _milestoneRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(52f, 74f, Ease.OutCubic(p)));
                if (_milestoneTitleRt != null) _milestoneTitleRt.localScale = Vector3.one;
            }
            else if (_milestoneElapsed >= outStart)
            {
                float p = (_milestoneElapsed - outStart) / outDur;
                float s = Mathf.Lerp(1.0f, 0.95f, p);
                _milestoneRt.localScale = new Vector3(s, s, 1f);
                _milestoneCg.alpha = maxAlpha * (1f - p);
                _milestoneRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(74f, 94f, p));
                if (_milestoneTitleRt != null) _milestoneTitleRt.localScale = Vector3.one;
            }
            else
            {
                _milestoneRt.localScale = Vector3.one;
                _milestoneCg.alpha = maxAlpha;
                _milestoneRt.anchoredPosition = new Vector2(0f, 74f);
                if (_milestoneTitleRt != null)
                {
                    float pulse = 1f + 0.016f * Mathf.Sin((_milestoneElapsed - inDur) * 5.5f);
                    _milestoneTitleRt.localScale = new Vector3(pulse, pulse, 1f);
                }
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
                _tooltipCardRt.anchoredPosition = new Vector2(0f, inspectorOpen ? 300f : 156f);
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

            _tooltipTitleText.text = GameLocalization.GetTowerTitle(type);
            _tooltipTitleText.color = InkDark;
            _tooltipRoleBg.color = accent;
            _tooltipRoleText.text = GameLocalization.GetTowerRoleTag(type);

            float dmgNow = TowerStatsTable.GetDamage(type, lv, 1);
            float cdNow = TowerStatsTable.GetCooldown(type, lv, 1);
            float rngNow = TowerStatsTable.GetRange(type, lv);
            if (cost < 0)
            {
                _tooltipStatsText.text = GameLocalization.L(
                    $"LV.{lv} (최대)  ·  공격 {dmgNow:0.0}  ·  공격 간격 {cdNow:0.00}초  ·  사거리 {rngNow:0.0}",
                    $"LV.{lv} (MAX)  ·  DMG {dmgNow:0.0}  ·  CD {cdNow:0.00}s  ·  RNG {rngNow:0.0}");
            }
            else
            {
                float dmgNext = TowerStatsTable.GetDamage(type, nextLv, 1);
                float cdNext = TowerStatsTable.GetCooldown(type, nextLv, 1);
                _tooltipStatsText.text = GameLocalization.L(
                    $"LV.{lv} -> LV.{nextLv} ({cost} SP)  ·  공격 {dmgNow:0.0} -> {dmgNext:0.0}  ·  공격 간격 {cdNow:0.00}초 -> {cdNext:0.00}초  ·  사거리 {rngNow:0.0}",
                    $"LV.{lv} -> LV.{nextLv} ({cost} SP)  ·  DMG {dmgNow:0.0} -> {dmgNext:0.0}  ·  CD {cdNow:0.00}s -> {cdNext:0.00}s  ·  RNG {rngNow:0.0}");
            }

            TowerSkillDefinition[] skills = TowerSkillDatabase.GetSkills(type);
            for (int i = 0; i < 3; i++)
            {
                _tooltipSkillRows[i].SetActive(true);
                _tooltipSkillBadges[i].color = i == 0 ? AccentEmerald : (i == 1 ? AccentTeal : AccentAmethyst);
                _tooltipSkillBadgeTexts[i].text = $"★{skills[i].UnlockPip}";
                string unitSec = GameLocalization.IsKorean ? "초" : "s";
                _tooltipSkillNameTexts[i].text = $"{GameLocalization.GetSkillName(type, i)} ({skills[i].CooldownSeconds:0.0}{unitSec})";
                _tooltipSkillDescTexts[i].text = GameLocalization.GetSkillDescription(type, i);
            }
        }

        public void ShowActionTooltip(string title, string badgeText, Color badgeColor, string description)
        {
            EnsureBuilt();
            if (_tooltipObj == null) return;

            if (_tooltipCardRt != null)
            {
                bool inspectorOpen = _inspectorObj != null && _inspectorObj.activeSelf;
                _tooltipCardRt.anchoredPosition = new Vector2(0f, inspectorOpen ? 300f : 156f);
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

        public bool IsTooltipPinned => _isTooltipPinned && _tooltipObj != null && _tooltipObj.activeSelf;
        public bool WasTooltipDismissedThisFrame => _tooltipDismissedFrame == Time.frameCount;

        public void PinTowerTooltip(TowerType type)
        {
            _isTooltipPinned = true;
            _pinnedTooltipTower = type;
            _pinnedActionIndex = -1;
            ShowTowerTooltip(type);
        }

        public void PinActionTooltip(int actionIndex)
        {
            _isTooltipPinned = true;
            _pinnedTooltipTower = null;
            _pinnedActionIndex = actionIndex;
            ShowActionTooltipByIndex(actionIndex);
        }

        public bool TryDismissPinnedTooltipOnMapTap()
        {
            if (!IsTooltipPinned) return false;
            HideTooltip();
            _tooltipDismissedFrame = Time.frameCount;
            return true;
        }

        private bool IsScreenPointOverUi(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;
            var eventData = new PointerEventData(EventSystem.current) { position = screenPos };
            _uiRaycastResults.Clear();
            EventSystem.current.RaycastAll(eventData, _uiRaycastResults);
            return _uiRaycastResults.Count > 0;
        }

        private void ShowActionTooltipByIndex(int actionIndex)
        {
            switch (actionIndex)
            {
                case 3:
                    ShowActionTooltip(
                        GameLocalization.L("공격 대상 · 선두", "TARGET · FIRST"),
                        GameLocalization.L("타깃팅", "TARGETING"),
                        AccentCaramelBtn,
                        GameLocalization.L(
                            "출구에 가장 가까운 앞선 적을 먼저 공격합니다. 돌파 방지에 가장 안정적인 기본 설정입니다.",
                            "Targets the enemy closest to the exit first. The most reliable default for preventing leaks."));
                    break;
                case 4:
                    ShowActionTooltip(
                        GameLocalization.L("공격 대상 · 최강", "TARGET · STRONG"),
                        GameLocalization.L("타깃팅", "TARGETING"),
                        AccentCaramelBtn,
                        GameLocalization.L(
                            "사거리 내 체력이 가장 높은 보스·강한 적을 우선 집중 공격합니다. MOAB·보스 웨이브에 추천!",
                            "Prioritizes the highest-HP enemy in range. Ideal for MOAB & Boss waves!"));
                    break;
                case 5:
                    ShowActionTooltip(
                        GameLocalization.L("공격 대상 · 근접", "TARGET · CLOSE"),
                        GameLocalization.L("타깃팅", "TARGETING"),
                        AccentCaramelBtn,
                        GameLocalization.L(
                            "이 타워에서 물리적 거리가 가장 가까운 적을 먼저 공격합니다. 명당 코너나 얼음·폭탄 타워에 유리!",
                            "Targets the enemy physically closest to this tower. Great for corners & Ice/Bomb!"));
                    break;
            }
        }

        public void ShowHelpOverlay()
        {
            EnsureBuilt();
            HideTooltip();
            if (_helpOverlay == null) return;
            _helpOverlay.SetActive(true);
            _helpPopTimer = 0.24f;
            if (_helpCardRt != null) _helpCardRt.localScale = new Vector3(0.86f, 0.86f, 1f);
            if (_helpCg != null) _helpCg.alpha = 0f;
            if (gameManager != null) gameManager.IsHelpPaused = true;
        }

        public void HideHelpOverlay()
        {
            if (_helpOverlay != null) _helpOverlay.SetActive(false);
            if (gameManager != null) gameManager.IsHelpPaused = false;
        }

        public void ToggleHelpOverlay()
        {
            if (_helpOverlay != null && _helpOverlay.activeSelf)
            {
                HideHelpOverlay();
            }
            else
            {
                ShowHelpOverlay();
            }
        }

        public void HideTooltip()
        {
            _isTooltipPinned = false;
            _pinnedTooltipTower = null;
            _pinnedActionIndex = -1;
            if (_tooltipObj != null)
            {
                _tooltipObj.SetActive(false);
            }
        }

        private void ApplyLocalizedStaticTexts()
        {
            bool ko = GameLocalization.IsKorean;

            string langRich = ko
                ? "<color=#F0BC4E>한</color> <color=#6E8B84>|</color> EN"
                : "한 <color=#6E8B84>|</color> <color=#F0BC4E>EN</color>";
            if (_topLangBtnText != null) _topLangBtnText.text = langRich;
            if (_titleLangBtnText != null) _titleLangBtnText.text = langRich;

            if (_restartBtnText != null)
            {
                _restartBtnText.text = ko ? "다시 시작" : "RESTART";
            }

            for (int i = 0; i < 5; i++)
            {
                if (_powerNameTexts[i] != null)
                {
                    _powerNameTexts[i].text = GameLocalization.GetTowerName((TowerType)i);
                }
            }

            if (_shuffleTitleText != null)
            {
                _shuffleTitleText.text = ko ? "명당 셔플" : "PRIME ROLL";
                float titleW = ko ? 80f : 96f;
                _shuffleTitleText.rectTransform.sizeDelta = new Vector2(titleW, 26f);
                var le = _shuffleTitleText.GetComponent<LayoutElement>();
                if (le != null)
                {
                    le.preferredWidth = titleW;
                    le.minWidth = titleW;
                }
            }
            if (_summonTitleText != null)
            {
                _summonTitleText.text = ko ? "타워 소환" : "SUMMON";
                _summonTitleText.fontSize = ko ? 24f : 26f;
            }
            if (_autoMergeTitleText != null)
            {
                _autoMergeTitleText.text = ko ? "자동 합성" : "AUTO MERGE";
                _autoMergeTitleText.fontSize = ko ? 24f : 22f;
            }

            if (_inspectorTargetLabelText != null)
            {
                _inspectorTargetLabelText.text = ko ? "공격 대상" : "TARGET";
            }

            for (int i = 0; i < 3; i++)
            {
                if (_targetModeTexts[i] != null)
                {
                    _targetModeTexts[i].text = GameLocalization.GetTargetingName((TargetingMode)i);
                }
            }
            RefreshInspector();

            if (_topHelpBtnText != null) _topHelpBtnText.text = ko ? "? 도움말" : "? HELP";
            if (_titleHelpBtnText != null) _titleHelpBtnText.text = ko ? "? 게임 도움말" : "? HOW TO PLAY";

            if (_brandKickerText != null) _brandKickerText.text = ko ? "캐주얼 머지 디펜스" : "CASUAL MERGE TD";
            if (_titleSubText != null)
            {
                _titleSubText.text = ko
                    ? "타워를 합쳐 ★스킬을 터뜨리고,\n명당(★) 재배치로 판을 뒤집는\n짜릿한 캐주얼 머지 디펜스"
                    : "Merge towers to unleash ★Skills,\nreposition on golden ★Prime slots,\nand turn the tide every wave.";
            }
            if (_titleModeTagText != null)
            {
                _titleModeTagText.text = ko
                    ? "W1–50 기본 모드  ·  W51–60 극한 도전  ·  랭킹 경쟁"
                    : "W1–50 CAMPAIGN  ·  W51–60 APEX  ·  RANKINGS";
            }

            ApplyHelpLocalizedTexts(ko);

            if (_lbHeadingText != null) _lbHeadingText.text = ko ? "리더보드" : "LEADERBOARD";

            string[] hdrKo = { "순위", "플레이어", "웨이브", "모드", "점수" };
            string[] hdrEn = { "RANK", "PLAYER", "WAVE", "MODE", "SCORE" };
            for (int i = 0; i < 5; i++)
            {
                if (_lbHeaderCols[i] != null)
                {
                    _lbHeaderCols[i].text = ko ? hdrKo[i] : hdrEn[i];
                    _lbHeaderCols[i].characterSpacing = ko ? 0f : 3f;
                }
            }

            if (_lbDiceMetaText != null) _lbDiceMetaText.text = ko ? "타워 5종  ·  ★스킬 15종" : "5 TOWERS  ·  15 ★SKILLS";
            if (_lbEmptyListText != null) _lbEmptyListText.text = ko ? "아직 등록된 기록이 없습니다 — 첫 도전자가 되어보세요!" : "NO SCORES RECORDED YET — PLAY TO CLAIM #1!";
            if (_lbJumpToMeText != null) _lbJumpToMeText.text = ko ? "내 순위로 이동" : "JUMP TO ME";
            if (_playBtnText != null) _playBtnText.text = ko ? "게임 시작" : "PLAY GAME";
            if (_nicknamePlaceholderText != null) _nicknamePlaceholderText.text = ko ? "닉네임 입력 (2-12자)..." : "ENTER NICKNAME (2-12)...";
            if (_resultLeaderboardBtnText != null) _resultLeaderboardBtnText.text = ko ? "리더보드" : "LEADERBOARD";
            if (_resultPlayAgainBtnText != null) _resultPlayAgainBtnText.text = ko ? "다시 하기" : "PLAY AGAIN";
        }

        public void Refresh()
        {
            EnsureBuilt();
            ResolveDependencies();
            if (gameManager == null || gameManager.Economy == null) return;

            bool ko = GameLocalization.IsKorean;
            EconomyState eco = gameManager.Economy;
            GamePhase phase = gameManager.Phase;

            if (phase != GamePhase.Prep && phase != GamePhase.Combat)
            {
                HideTooltip();
                ClearMilestoneBanners();
            }

            if (phase == GamePhase.Prep)
            {
                _scoreSubmittedThisRun = false;
                _lastSubmittedRank = 0;
                _lastSubmitWasOnline = false;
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
                    _lbFullListMode = false;
                }
                RefreshLeaderboardTable();
                if (!_wasTitleVisible && _lbScrollRect != null)
                {
                    _lbScrollRect.verticalNormalizedPosition = 1f;
                }
            }
            _wasTitleVisible = showTitle;

            bool isResult = phase == GamePhase.Victory || phase == GamePhase.GameOver;
            if (isResult) HideHelpOverlay();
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
                string rawBadge = LeaderboardScoreCalculator.GetModeBadge(clearedWave, gameManager.IsChallengeMode, gameManager.IsEndless);
                string dispBadge = GameLocalization.GetModeBadgeLabel(rawBadge);
                long runScore = LeaderboardScoreCalculator.CalculateScore(clearedWave, eco.Lives, gameManager.TotalSpEarned);

                if (win)
                {
                    bool firstCampaignWin = !gameManager.IsChallengeMode && !gameManager.IsEndless && gameManager.CurrentWave <= WaveDatabase.TotalCampaignWaves;
                    _resultTitleText.text = firstCampaignWin
                        ? (ko ? "캠페인 승리! (W50)" : "CAMPAIGN VICTORY! (W50)")
                        : (ko ? "극한 도전 정복! (W60)" : "APEX CONQUERED! (W60)");
                    _resultTitleText.color = firstCampaignWin ? AccentEmerald : AccentCaramelBtn;
                    if (_scoreSubmittedThisRun && _lastSubmittedRank > 0)
                    {
                        _resultDescText.text = firstCampaignWin
                            ? (ko
                                ? $"★ #{_lastSubmittedRank}위 랭킹 등록 완료! 현재 보드로 바로 극한 +10W (W51–60)에 도전하거나 리더보드를 확인하세요."
                                : $"★ Rank #{_lastSubmittedRank} saved! Your board is kept — continue into Extreme +10W (W51–60) or view the leaderboard.")
                            : (ko
                                ? $"★ #{_lastSubmittedRank}위 랭킹 등록 완료! 현재 보드로 무한 W61+에 계속 도전하거나 리더보드를 확인하세요."
                                : $"★ Rank #{_lastSubmittedRank} saved! Keep pushing into Endless W61+ with your board or view the leaderboard.");
                    }
                    else
                    {
                        _resultDescText.text = firstCampaignWin
                            ? (ko
                                ? "50 웨이브 클리어! 랭킹을 등록해도 보드가 유지되며, 바로 극한 +10W (W51–60)에 도전할 수 있습니다."
                                : "W50 CLEARED! Registering keeps your board — you can immediately continue into Extreme +10W (W51–60)!")
                            : (ko
                                ? "60 웨이브 완전 제패! 랭킹을 등록한 뒤 현재 보드로 무한 W61+에 계속 도전할 수 있습니다."
                                : "ALL 60 WAVES CONQUERED! Register your rank, then continue into Endless W61+ with your board!");
                    }

                    if (_endlessBtnText != null)
                        _endlessBtnText.text = firstCampaignWin ? (ko ? "극한 도전 +10W →" : "CHALLENGE +10W →") : (ko ? "무한 모드 W61+ →" : "ENDLESS W61+ →");
                    if (_endlessBtnFace != null)
                        SetArcadeButtonColor(_endlessBtnFace, firstCampaignWin ? AccentEmerald : AccentAmethyst);
                    if (_resultLeaderboardBtnText != null)
                        _resultLeaderboardBtnText.text = ko ? "리더보드 보기" : "LEADERBOARD";
                    if (_resultPlayAgainBtnText != null)
                        _resultPlayAgainBtnText.text = ko ? "새 게임" : "NEW GAME";
                    if (_resultPlayAgainBtnFace != null)
                        SetArcadeButtonColor(_resultPlayAgainBtnFace, new Color(0.24f, 0.29f, 0.28f, 1f));
                }
                else
                {
                    _resultTitleText.text = ko ? "게임 오버" : "GAME OVER";
                    _resultTitleText.color = AccentCrimson;
                    _resultDescText.text = ko
                        ? $"웨이브 {gameManager.CurrentWave}에서 방어 실패  (클리어 W{clearedWave})"
                        : $"DEFENSE FALLEN AT WAVE {gameManager.CurrentWave}  (CLEARED W{clearedWave})";
                    if (_resultLeaderboardBtnText != null)
                        _resultLeaderboardBtnText.text = ko ? "리더보드" : "LEADERBOARD";
                    if (_resultPlayAgainBtnText != null)
                        _resultPlayAgainBtnText.text = ko ? "다시 하기" : "PLAY AGAIN";
                    if (_resultPlayAgainBtnFace != null)
                        SetArcadeButtonColor(_resultPlayAgainBtnFace, AccentEmerald);
                }

                if (_resultStatsText != null)
                {
                    int pipDisp = Mathf.Max(1, gameManager.PeakMaxPip);
                    string secUnit = ko ? "초" : "s";
                    string scorePrefix = ko ? "점수" : "SCORE";
                    _resultStatsText.text = $"{scorePrefix} {runScore:N0}   ·   {dispBadge}   ·   <color=#EF4444>♥</color>{eco.Lives}   ·   <color=#D97706>★</color>{pipDisp}   ·   {(int)gameManager.RunPlayTimeSeconds}{secUnit}";
                }

                if (_nicknameInput != null && string.IsNullOrEmpty(_nicknameInput.text))
                {
                    _nicknameInput.SetTextWithoutNotify(LeaderboardService.GetSavedNickname());
                }

                if (_submitScoreBtn != null)
                {
                    bool busy = _leaderboardService != null && _leaderboardService.IsBusy;
                    _submitScoreBtn.interactable = !_scoreSubmittedThisRun && !busy;
                    SetArcadeButtonColor(_submitScoreBtnFace, _scoreSubmittedThisRun ? AccentEmerald : AccentTeal);
                    _submitScoreBtnText.text = _scoreSubmittedThisRun
                        ? (_lastSubmittedRank > 0
                            ? (ko ? $"✓ #{_lastSubmittedRank}위 등록 완료" : $"✓ RANK #{_lastSubmittedRank} SAVED")
                            : (ko ? "✓ 등록 완료" : "✓ REGISTERED"))
                        : (busy
                            ? (ko ? "저장 중..." : "SAVING...")
                            : (win ? (ko ? "1. 랭킹 등록" : "1. REGISTER RANK") : (ko ? "랭킹 등록" : "REGISTER RANK")));
                }

                _endlessBtnObj.SetActive(win);
            }

            string waveCap = gameManager.IsEndless
                ? (ko ? "무한" : "INF")
                : (gameManager.IsChallengeMode ? WaveDatabase.TotalChallengeWaves.ToString() : WaveDatabase.TotalCampaignWaves.ToString());
            _waveText.text = ko
                ? $"웨이브 {gameManager.CurrentWave}/{waveCap}"
                : $"WAVE {gameManager.CurrentWave}/{waveCap}";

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
                int freeLeft = eco.FreeRelocatesRemaining;
                if (freeLeft > 0)
                {
                    _phaseMoveBg.color = AccentTeal;
                    _phaseMoveText.text = ko
                        ? $"준비  ·  <color=#BBF7D0>자리 이동 ({freeLeft}/{EconomyState.FreeRelocatesPerPrep})</color>"
                        : $"PREP  ·  <color=#BBF7D0>MOVES ({freeLeft}/{EconomyState.FreeRelocatesPerPrep})</color>";
                }
                else
                {
                    _phaseMoveBg.color = PillFill;
                    _phaseMoveText.text = ko
                        ? $"준비  ·  이동 완료 (0/{EconomyState.FreeRelocatesPerPrep})"
                        : $"PREP  ·  MOVES (0/{EconomyState.FreeRelocatesPerPrep})";
                }
            }
            else if (phase == GamePhase.Combat)
            {
                _phaseMoveBg.color = isBoss ? AccentCrimson : new Color(0.847f, 0.420f, 0.125f, 1f);
                _phaseMoveText.text = isBoss
                    ? (ko ? "보스 웨이브!  ·  배치 잠금" : "BOSS WAVE!  ·  LOCKED")
                    : (ko ? "전투 중  ·  배치 잠금" : "COMBAT  ·  LOCKED");
            }
            else
            {
                _phaseMoveBg.color = PillFill;
                _phaseMoveText.text = phase == GamePhase.Title
                    ? (ko ? "로비  ·  리더보드" : "LOBBY  ·  LEADERBOARD")
                    : phase.ToString().ToUpper();
            }

            bool muted = _audioManager != null && _audioManager.IsMuted;
            SetArcadeButtonColor(_muteBtnFace, muted ? AccentCrimson : AccentEmerald);
            if (_muteIconImg != null && _catalog != null)
            {
                _muteIconImg.sprite = muted ? _catalog.UiIconSoundOff : _catalog.UiIconSoundOn;
            }

            _speedBtnText.text = $"{gameManager.GameSpeed}X";
            SetArcadeButtonColor(_speedBtnFace, gameManager.GameSpeed == 2 ? AccentGold : new Color(0.208f, 0.329f, 0.298f, 1f));

            // Power-up framed cards
            bool inMatch = phase == GamePhase.Prep || phase == GamePhase.Combat;
            bool w1Locked = gameManager.IsFirstWaveSummonOnly;
            for (int i = 0; i < 5; i++)
            {
                var t = (TowerType)i;
                int lv = eco.GetPowerUpLevel(t);
                int cost = eco.GetPowerUpCost(t);
                Color accent = GameSpriteCatalog.GetTowerAccentColor(t);

                _powerLvTexts[i].text = $"LV.{lv}/{EconomyState.MaxPowerUpLevel}";
                for (int d = 0; d < EconomyState.MaxPowerUpLevel; d++)
                {
                    _powerLvBars[i, d].color = d < lv ? accent : new Color(0.165f, 0.267f, 0.243f, 1f);
                }

                if (cost < 0)
                {
                    _powerCostTexts[i].text = ko ? "최대" : "MAX";
                    _powerCostTexts[i].color = new Color(0.32f, 0.90f, 0.54f, 1f);
                    _powerBtns[i].interactable = false;
                    _powerCardBorders[i].color = new Color(0.20f, 0.72f, 0.42f, 0.65f);
                    _powerCardFills[i].color = CardFillLocked;
                }
                else if (w1Locked)
                {
                    _powerCostTexts[i].text = ko ? "W2 해금" : "W2 LOCK";
                    _powerBtns[i].interactable = false;
                    _powerCostTexts[i].color = SlateMuted;
                    _powerCardBorders[i].color = CardBorderLocked;
                    _powerCardFills[i].color = CardFillLocked;
                }
                else
                {
                    _powerCostTexts[i].text = $"{cost} SP";
                    bool afford = inMatch && eco.Sp >= cost;
                    _powerBtns[i].interactable = afford;
                    _powerCostTexts[i].color = afford ? new Color(0.984f, 0.855f, 0.365f, 1f) : SlateMuted;
                    _powerCardBorders[i].color = afford
                        ? new Color(accent.r, accent.g, accent.b, 0.80f)
                        : CardBorderLocked;
                    _powerCardFills[i].color = afford ? CardFillAfford : CardFillLocked;
                }
            }

            if (_isTooltipPinned && _tooltipObj != null && _tooltipObj.activeSelf)
            {
                if (_pinnedTooltipTower.HasValue)
                {
                    ShowTowerTooltip(_pinnedTooltipTower.Value);
                }
                else if (_pinnedActionIndex >= 0)
                {
                    ShowActionTooltipByIndex(_pinnedActionIndex);
                }
            }

            int shuffleCost = eco.GetNextShuffleCost();
            int primeCount = gameManager.Board.PrimeSlotCount;
            bool canShuffle = phase == GamePhase.Prep && !w1Locked && primeCount >= 1 && primeCount < BoardState.SlotCount && eco.Sp >= shuffleCost;
            _shuffleBtn.interactable = canShuffle;
            _shuffleCostText.text = $"{shuffleCost} SP";
            _shuffleCostText.color = canShuffle ? new Color(0.996f, 0.941f, 0.541f, 1f) : SlateMuted;
            _shuffleSubText.text = w1Locked
                ? (ko ? "W2 해금" : "UNLOCKS W2")
                : (phase == GamePhase.Prep
                    ? (ko ? $"★ 명당 {primeCount}곳 변경" : $"REROLL {primeCount} ★PRIME")
                    : (ko ? "준비 전용" : "PREP ONLY"));
            _shuffleSubText.color = (phase == GamePhase.Prep && !w1Locked) ? new Color(0.878f, 0.961f, 0.988f, 1f) : SlateMuted;
            SetArcadeButtonColor(_shuffleBtnFace, (phase != GamePhase.Prep || w1Locked)
                ? CardFillLocked
                : (canShuffle ? AccentTeal : new Color(0.165f, 0.286f, 0.310f, 1f)));

            bool canStartWave = phase == GamePhase.Prep && (!w1Locked || gameManager.Board.OccupiedCount > 0);
            _nextWaveBtn.interactable = canStartWave;
            _nextWaveTitleText.text = phase == GamePhase.Prep
                ? (ko ? $"W{gameManager.CurrentWave} 시작" : $"START W{gameManager.CurrentWave}")
                : (ko ? "진행 중" : "IN WAVE");
            _nextWaveSubText.text = phase == GamePhase.Prep
                ? (canStartWave ? (ko ? "웨이브 출격" : "LAUNCH WAVE") : (ko ? "타워 소환 필요" : "SUMMON FIRST"))
                : (ko ? "배치 잠금" : "BOARD LOCKED");
            _nextWaveSubText.color = canStartWave ? new Color(0.863f, 0.988f, 0.906f, 1f) : SlateMuted;
            if (!canStartWave)
            {
                SetArcadeButtonColor(_nextWaveBtnFace, CardFillLocked);
            }

            int summonCost = eco.GetSummonCost();
            bool canSummon = inMatch && gameManager.Board.HasEmptySlot && eco.Sp >= summonCost;
            _summonBtn.interactable = canSummon;
            _summonCostText.text = gameManager.Board.HasEmptySlot ? $"{summonCost} SP" : (ko ? "가득 참" : "FULL");
            SetArcadeButtonColor(_summonBtnFace, canSummon
                ? AccentCaramelBtn
                : new Color(0.365f, 0.282f, 0.145f, 1f));
            if (!canSummon)
            {
                _summonJuice?.ResetHoldState();
            }

            int autoPairs = gameManager.Board.CountAutoMergePairs(2);
            bool isAutoMerging = inMatch && gameManager.IsAutoMerging;
            bool canAutoMerge = inMatch && autoPairs > 0;
            _autoMergeBtn.interactable = canAutoMerge && !isAutoMerging;
            _autoMergeSubText.text = isAutoMerging
                ? (ko ? $"합성 중 · {autoPairs}쌍" : $"MERGING · {autoPairs}")
                : (canAutoMerge
                    ? (ko ? $"★1–2 · {autoPairs}쌍" : $"★1–2 · {autoPairs} READY")
                    : (ko ? "★1–2 · 없음" : "★1–2 · NONE"));
            _autoMergeSubText.color = (canAutoMerge || isAutoMerging) ? new Color(0.953f, 0.910f, 1f, 1f) : SlateMuted;
            SetArcadeButtonColor(_autoMergeBtnFace, (canAutoMerge || isAutoMerging)
                ? AccentAmethyst
                : CardFillLocked);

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

            bool isPrime = gameManager.Board.IsPrimeSlot(slot);
            int lv = gameManager.Economy.GetPowerUpLevel(unit.Type);
            float dmg = TowerStatsTable.GetDamage(unit.Type, lv, unit.Pip, isPrime);
            float rng = TowerStatsTable.GetRange(unit.Type, lv, isPrime);
            string towerName = GameLocalization.GetTowerName(unit.Type);
            string pipStr = unit.Pip >= 7 ? "★7" : (GameLocalization.IsKorean ? $"★{unit.Pip}" : $"{unit.Pip}-PIP");
            string primeTag = isPrime
                ? GameLocalization.L("  <color=#F6D052>★명당 (+15%)</color>", "  <color=#F6D052>★PRIME (+15%)</color>")
                : string.Empty;
            _inspectorInfoText.richText = true;
            _inspectorInfoText.text = GameLocalization.L(
                $"{towerName} {pipStr}   ·   공격 {dmg:0.0}   ·   사거리 {rng:0.0}{primeTag}",
                $"{towerName} {pipStr}   ·   DMG {dmg:0.0}   ·   RNG {rng:0.0}{primeTag}");

            for (int i = 0; i < 3; i++)
            {
                bool active = (int)unit.Targeting == i;
                SetArcadeButtonColor(_targetModeFaces[i], active ? AccentCaramelBtn : new Color(0.188f, 0.298f, 0.271f, 1f));
            }

            if (_inspectorTargetDescText != null)
            {
                _inspectorTargetDescText.text = GetInspectorTargetingGuide(unit.Targeting);
            }

            UpdateInspectorSkillCooldowns();
        }

        private static string GetInspectorTargetingGuide(TargetingMode mode)
        {
            switch (mode)
            {
                case TargetingMode.Strong:
                    return GameLocalization.L(
                        "<color=#F6D052>공격 대상 [최강]</color>  ·  사거리 안에서 체력이 가장 높은 보스·강한 적을 우선 공격합니다 (보스전 추천)",
                        "<color=#F6D052>TARGET [STRONG]</color>  ·  Prioritizes the highest-HP enemy or Boss in range (best vs Bosses)");
                case TargetingMode.Close:
                    return GameLocalization.L(
                        "<color=#F6D052>공격 대상 [근접]</color>  ·  이 타워에서 거리가 가장 가까운 적을 먼저 공격합니다 (명당 코너·광역 추천)",
                        "<color=#F6D052>TARGET [CLOSE]</color>  ·  Targets the enemy closest to this tower first (great for corners & AoE)");
                default:
                    return GameLocalization.L(
                        "<color=#F6D052>공격 대상 [선두]</color>  ·  출구에 가장 가까운 앞선 적을 먼저 공격합니다 (돌파 방지 기본 추천)",
                        "<color=#F6D052>TARGET [FIRST]</color>  ·  Targets the enemy closest to the exit first (reliable default vs leaks)");
            }
        }

        private void UpdateInspectorSkillCooldowns()
        {
            if (_inspectorObj == null || !_inspectorObj.activeSelf || gameManager == null || _dragController == null) return;
            int slot = _dragController.InspectedSlot;
            if (slot < 0) return;

            TowerUnit unit = gameManager.Board.GetSlot(slot);
            TowerEntityView view = gameManager.GetTowerView(slot);
            if (unit == null) return;

            bool ko = GameLocalization.IsKorean;
            TowerSkillDefinition[] skills = TowerSkillDatabase.GetSkills(unit.Type);
            for (int s = 0; s < 3; s++)
            {
                bool unlocked = TowerSkillDatabase.IsSkillUnlocked(unit.Pip, s);
                string sName = GameLocalization.GetSkillName(unit.Type, s);
                if (!unlocked)
                {
                    _skillChipBgs[s].color = CardFillLocked;
                    _skillChipTexts[s].text = ko ? $"★{skills[s].UnlockPip} {sName}  [잠김]" : $"★{skills[s].UnlockPip} {sName}  [LOCKED]";
                    _skillChipTexts[s].color = SlateMuted;
                }
                else
                {
                    float rem = view != null ? view.GetSkillRemainingCooldown(s) : 0f;
                    bool ready = rem <= 0.05f;
                    _skillChipBgs[s].color = ready ? AccentEmerald : AccentTeal;
                    _skillChipTexts[s].text = ready
                        ? (ko ? $"★{skills[s].UnlockPip} {sName}  [준비]" : $"★{skills[s].UnlockPip} {sName}  [READY]")
                        : (ko ? $"★{skills[s].UnlockPip} {sName}  [{rem:0.0}초]" : $"★{skills[s].UnlockPip} {sName}  [{rem:0.0}s]");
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
                ? AccentEmerald
                : (boss.Tier == BalloonTier.Bfb ? AccentCrimson : AccentTeal);
            _bossLabelText.text = $"{GameLocalization.GetBossName(boss.Tier)}   {Mathf.CeilToInt(boss.CurrentHp):N0} / {Mathf.CeilToInt(boss.MaxHp):N0}";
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

            int savedLang = PlayerPrefs.GetInt(LangPrefKey, -1);
            if (savedLang == (int)GameLanguage.Korean || savedLang == (int)GameLanguage.English)
            {
                GameLocalization.SetLanguage((GameLanguage)savedLang);
            }
            else
            {
                GameLocalization.SetLanguage(Application.systemLanguage == SystemLanguage.Korean ? GameLanguage.Korean : GameLanguage.English);
            }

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
            BuildHelpOverlay();
            ApplyLocalizedStaticTexts();
        }

        private void LoadFontsAndMaterials()
        {
            _displayFont = Resources.Load<TMP_FontAsset>("Fonts/Font_Display_SDF");
            if (_displayFont == null) _displayFont = TMP_Settings.defaultFontAsset;

            _uiBoldFont = Resources.Load<TMP_FontAsset>("Fonts/Font_UiBold_SDF");
            if (_uiBoldFont == null) _uiBoldFont = _displayFont;

            _uiSemiFont = Resources.Load<TMP_FontAsset>("Fonts/Font_UiSemi_SDF");
            if (_uiSemiFont == null) _uiSemiFont = _uiBoldFont;
        }

        private void BuildFloatingTextLayer()
        {
            var go = new GameObject("FloatingTextsLayer", typeof(RectTransform), typeof(FloatingTextManager));
            go.transform.SetParent(transform, false);
            StretchFull(go.GetComponent<RectTransform>());
            _floatingTexts = go.GetComponent<FloatingTextManager>();
            _floatingTexts.Initialize(_displayFont, null, Camera.main, GetComponent<RectTransform>());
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
            leftRt.sizeDelta = new Vector2(500f, 48f);
            var leftHlg = leftGo.GetComponent<HorizontalLayoutGroup>();
            leftHlg.spacing = 10f;
            leftHlg.childAlignment = TextAnchor.MiddleLeft;
            leftHlg.childControlWidth = false;
            leftHlg.childControlHeight = false;
            leftHlg.childForceExpandWidth = false;
            leftHlg.childForceExpandHeight = false;

            RectTransform wavePill = CreateFramedPanel("WavePill", leftRt, PillBorder, PillFill, 1.5f, false, out _);
            SetLayoutSize(wavePill.gameObject, 184f, 46f);
            _waveText = CreateTmpLabel("WaveText", wavePill, "WAVE 1/50", 21f, TextAlignmentOptions.Midline, Color.white, _displayFont, null);
            StretchFull(_waveText.rectTransform);

            RectTransform phaseRt = CreatePanel("PhaseMovePill", leftRt, _cleanCapsule, AccentTeal);
            SetLayoutSize(phaseRt.gameObject, 304f, 46f);
            _phaseMoveBg = phaseRt.GetComponent<UnityEngine.UI.Image>();
            _phaseMoveBg.raycastTarget = false;
            _phaseMoveText = CreateTmpLabel("PhaseMoveText", phaseRt, "PREP  ·  MOVES (2/2)", 15f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, null);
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
                "20", null, new Color(1f, 0.45f, 0.45f, 1f), 122f, false, out _livesText);

            _spPillRt = CreateIconStatPill("SpPill", centerRt, _catalog != null ? _catalog.UiIconCoin : null,
                "100", "SP", AccentGold, 176f, true, out _spText);

            // Right Zone: Help + Lang Toggle + Mute + Speed + Restart
            var rightGo = new GameObject("RightZone", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rightGo.transform.SetParent(bar, false);
            var rightRt = rightGo.GetComponent<RectTransform>();
            rightRt.anchorMin = new Vector2(1f, 0.5f);
            rightRt.anchorMax = new Vector2(1f, 0.5f);
            rightRt.pivot = new Vector2(1f, 0.5f);
            rightRt.anchoredPosition = new Vector2(-14f, 0f);
            rightRt.sizeDelta = new Vector2(462f, 48f);
            var rightHlg = rightGo.GetComponent<HorizontalLayoutGroup>();
            rightHlg.spacing = 8f;
            rightHlg.childAlignment = TextAnchor.MiddleRight;
            rightHlg.childControlWidth = false;
            rightHlg.childControlHeight = false;
            rightHlg.childForceExpandWidth = false;
            rightHlg.childForceExpandHeight = false;

            CreateArcadeButton("HelpBtn", rightRt, "? 도움말", 14f, PillFill, 100f, 46f,
                ToggleHelpOverlay, false, out _, out _topHelpBtnText);

            CreateArcadeButton("TopLangBtn", rightRt, "한 | EN", 14f, PillFill, 82f, 46f,
                ToggleLanguageAndSave, false, out _, out _topLangBtnText);
            if (_topLangBtnText != null) _topLangBtnText.richText = true;

            CreateArcadeButton("MuteBtn", rightRt, string.Empty, 16f, AccentEmerald, 50f, 46f, () =>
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

            CreateArcadeButton("SpeedBtn", rightRt, "1X", 21f, DockBorder, 76f, 46f,
                () => gameManager?.ToggleSpeed(), true, out _speedBtnFace, out _speedBtnText);

            CreateArcadeButton("RestartBtn", rightRt, "RESTART", 15f, PillFill, 122f, 46f,
                () => gameManager?.StartNewGame(), false, out _, out _restartBtnText);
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
            label = CreateTmpLabel("Val", pill, initialText, 26f, valAlign, textColor, _displayFont, null);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(46f, 0f);
            label.rectTransform.offsetMax = new Vector2(rightPad, 0f);

            if (!string.IsNullOrEmpty(unitSuffix))
            {
                TextMeshProUGUI unitTxt = CreateTmpLabel("Unit", pill, unitSuffix, 13f, TextAlignmentOptions.MidlineRight, new Color(0.796f, 0.855f, 0.835f, 1f), _uiBoldFont, null);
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
            RectTransform bar = CreateFramedPanel("BossHpBar", transform, DockBorder, WellFill, 2f, true, out _);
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
            _bossGhostFillImg.color = new Color(1f, 0.94f, 0.72f, 0.90f);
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
            _bossFillImg.color = AccentCrimson;
            _bossFillImg.raycastTarget = false;

            _bossLabelText = CreateTmpLabel("BossLabel", bar, "ZOMG", 21f, TextAlignmentOptions.Midline, Color.white, _displayFont, null);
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
            bar.sizeDelta = new Vector2(1020f, 136f);
            _inspectorObj = bar.gameObject;

            // Top Left Zone (0%..56%): Icon + Stretched Info Text (prevents any horizontal push)
            var leftGo = new GameObject("InfoZone", typeof(RectTransform));
            leftGo.transform.SetParent(bar, false);
            var leftRt = leftGo.GetComponent<RectTransform>();
            leftRt.anchorMin = new Vector2(0f, 1f);
            leftRt.anchorMax = new Vector2(0.56f, 1f);
            leftRt.offsetMin = new Vector2(16f, -54f);
            leftRt.offsetMax = new Vector2(-8f, -10f);

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            iconGo.transform.SetParent(leftRt, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = Vector2.zero;
            iconRt.sizeDelta = new Vector2(40f, 40f);
            _inspectorIcon = iconGo.GetComponent<UnityEngine.UI.Image>();
            _inspectorIcon.preserveAspect = true;
            _inspectorIcon.raycastTarget = false;

            _inspectorInfoText = CreateTmpLabel("Info", leftRt, "DART", 18f, TextAlignmentOptions.MidlineLeft, Color.white, _uiBoldFont, null);
            _inspectorInfoText.overflowMode = TextOverflowModes.Ellipsis;
            _inspectorInfoText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _inspectorInfoText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _inspectorInfoText.rectTransform.offsetMin = new Vector2(50f, 0f);
            _inspectorInfoText.rectTransform.offsetMax = Vector2.zero;

            // Top Right Zone (56%..100%): "공격 대상" Label + 3 Targeting Buttons
            var rightGo = new GameObject("TargetZone", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rightGo.transform.SetParent(bar, false);
            var rightRt = rightGo.GetComponent<RectTransform>();
            rightRt.anchorMin = new Vector2(0.56f, 1f);
            rightRt.anchorMax = new Vector2(1f, 1f);
            rightRt.offsetMin = new Vector2(0f, -54f);
            rightRt.offsetMax = new Vector2(-16f, -10f);

            var rightLayout = rightGo.GetComponent<HorizontalLayoutGroup>();
            rightLayout.spacing = 8f;
            rightLayout.childAlignment = TextAnchor.MiddleRight;
            rightLayout.childControlWidth = false;
            rightLayout.childControlHeight = false;
            rightLayout.childForceExpandWidth = false;
            rightLayout.childForceExpandHeight = false;

            _inspectorTargetLabelText = CreateTmpLabel("TargetLabel", rightRt, "공격 대상", 13f, TextAlignmentOptions.MidlineRight, new Color(0.847f, 0.788f, 0.569f, 1f), _uiBoldFont, null);
            SetLayoutSize(_inspectorTargetLabelText.gameObject, 66f, 36f);

            var modes = new[] { TargetingMode.First, TargetingMode.Strong, TargetingMode.Close };
            for (int i = 0; i < 3; i++)
            {
                int modeIdx = i;
                TargetingMode mode = modes[i];
                CreateArcadeButton($"Target_{mode}", rightRt, mode.ToString().ToUpper(), 14.5f, new Color(0.188f, 0.298f, 0.271f, 1f), 102f, 38f, () =>
                {
                    if (_dragController != null && gameManager != null)
                    {
                        gameManager.SetTowerTargeting(_dragController.InspectedSlot, mode);
                    }
                }, false, out _targetModeFaces[i], out _targetModeTexts[i],
                hovered =>
                {
                    if (hovered)
                    {
                        if (!_isTooltipPinned) ShowActionTooltipByIndex(3 + modeIdx);
                    }
                    else if (!_isTooltipPinned)
                    {
                        HideTooltip();
                    }
                },
                () => PinActionTooltip(3 + modeIdx));
            }

            // Middle Row: Friendly Inline Targeting Guide Strip (always visible on mobile & PC)
            RectTransform descStrip = CreatePanel("TargetDescStrip", bar, _cleanCapsule, WellFill);
            descStrip.anchorMin = new Vector2(0f, 1f);
            descStrip.anchorMax = new Vector2(1f, 1f);
            descStrip.offsetMin = new Vector2(16f, -84f);
            descStrip.offsetMax = new Vector2(-16f, -58f);
            descStrip.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            _inspectorTargetDescText = CreateTmpLabel("TargetDesc", descStrip, string.Empty, 13.5f, TextAlignmentOptions.MidlineLeft, new Color(0.847f, 0.914f, 0.894f, 1f), _uiSemiFont, null);
            _inspectorTargetDescText.richText = true;
            _inspectorTargetDescText.overflowMode = TextOverflowModes.Ellipsis;
            StretchFull(_inspectorTargetDescText.rectTransform);
            _inspectorTargetDescText.rectTransform.offsetMin = new Vector2(14f, 0f);
            _inspectorTargetDescText.rectTransform.offsetMax = new Vector2(-14f, 0f);

            // Bottom Row: 3 Equal-Width Skill Chips
            var skillRow = new GameObject("SkillRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            skillRow.transform.SetParent(bar, false);
            var skillRt = skillRow.GetComponent<RectTransform>();
            skillRt.anchorMin = new Vector2(0f, 0f);
            skillRt.anchorMax = new Vector2(1f, 0f);
            skillRt.offsetMin = new Vector2(16f, 10f);
            skillRt.offsetMax = new Vector2(-16f, 46f);

            var skillLayout = skillRow.GetComponent<HorizontalLayoutGroup>();
            skillLayout.spacing = 10f;
            skillLayout.childAlignment = TextAnchor.MiddleCenter;
            skillLayout.childControlWidth = true;
            skillLayout.childControlHeight = true;
            skillLayout.childForceExpandWidth = true;
            skillLayout.childForceExpandHeight = true;

            for (int s = 0; s < 3; s++)
            {
                RectTransform chip = CreatePanel($"SkillChip_{s}", skillRt, _cleanRounded, CardFillLocked);
                _skillChipBgs[s] = chip.GetComponent<UnityEngine.UI.Image>();
                _skillChipBgs[s].raycastTarget = false;
                _skillChipTexts[s] = CreateTmpLabel("Label", chip, "★3", 14f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, null);
                StretchFull(_skillChipTexts[s].rectTransform);
                _skillChipTexts[s].rectTransform.offsetMin = new Vector2(8f, 0f);
                _skillChipTexts[s].rectTransform.offsetMax = new Vector2(-8f, 0f);
            }

            _inspectorObj.SetActive(false);
        }

        private void BuildBottomBar()
        {
            // Inner width = 1860px: 5 Cards (1080) + Divider (22) + Actions (192 + 10 + 252 + 10 + 294 = 758)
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

            for (int i = 0; i < 5; i++)
            {
                TowerType type = (TowerType)i;
                Color accent = GameSpriteCatalog.GetTowerAccentColor(type);

                RectTransform cardRt = CreateFramedPanel(
                    $"PowerUp_{type}",
                    bar,
                    new Color(accent.r, accent.g, accent.b, 0.78f),
                    CardFillAfford,
                    2f,
                    false,
                    out UnityEngine.UI.Image fillImg);
                SetLayoutSize(cardRt.gameObject, 208f, 116f);

                _powerCardBorders[i] = cardRt.GetComponent<UnityEngine.UI.Image>();
                _powerCardFills[i] = fillImg;

                var juice = cardRt.gameObject.AddComponent<CasualButtonJuice>();
                juice.Configure(
                    hovered =>
                    {
                        if (hovered)
                        {
                            if (!_isTooltipPinned) ShowTowerTooltip(type);
                        }
                        else if (!_isTooltipPinned)
                        {
                            HideTooltip();
                        }
                    },
                    () => PinTowerTooltip(type));

                var btn = cardRt.gameObject.AddComponent<UnityEngine.UI.Button>();
                _powerBtns[i] = btn;
                btn.onClick.AddListener(() =>
                {
                    if (juice.ConsumeSuppressedClick()) return;
                    gameManager?.TryPowerUp(type);
                });

                RectTransform strip = CreatePanel("AccentStrip", cardRt, _fallbackFlat, accent);
                strip.anchorMin = new Vector2(0f, 1f);
                strip.anchorMax = new Vector2(1f, 1f);
                strip.pivot = new Vector2(0.5f, 1f);
                strip.offsetMin = new Vector2(4f, -6f);
                strip.offsetMax = new Vector2(-4f, -2f);
                strip.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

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

                TextMeshProUGUI title = CreateTmpLabel("Name", cardRt, type.ToString().ToUpper(), 17f, TextAlignmentOptions.MidlineLeft, Color.white, _uiBoldFont, null);
                title.rectTransform.anchorMin = new Vector2(0f, 1f);
                title.rectTransform.anchorMax = new Vector2(1f, 1f);
                title.rectTransform.pivot = new Vector2(0f, 1f);
                title.rectTransform.offsetMin = new Vector2(90f, -34f);
                title.rectTransform.offsetMax = new Vector2(-34f, -10f);
                _powerNameTexts[i] = title;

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
                infoImg.color = PillBorder;
                TextMeshProUGUI qTxt = CreateTmpLabel("Q", infoRt, "?", 14f, TextAlignmentOptions.Midline, new Color(0.88f, 0.94f, 0.92f, 1f), _uiBoldFont, null);
                StretchFull(qTxt.rectTransform);

                infoGo.GetComponent<UnityEngine.UI.Button>().onClick.AddListener(() =>
                {
                    if (_isTooltipPinned && _pinnedTooltipTower == type && _tooltipObj.activeSelf)
                    {
                        HideTooltip();
                    }
                    else
                    {
                        PinTowerTooltip(type);
                    }
                });

                TextMeshProUGUI lvTxt = CreateTmpLabel("Lv", cardRt, "LV.1", 14f, TextAlignmentOptions.MidlineLeft, new Color(0.796f, 0.855f, 0.835f, 1f), _uiBoldFont, null);
                lvTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
                lvTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
                lvTxt.rectTransform.offsetMin = new Vector2(90f, -56f);
                lvTxt.rectTransform.offsetMax = new Vector2(-10f, -36f);
                _powerLvTexts[i] = lvTxt;

                var barsRow = new GameObject("LvBars", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                barsRow.transform.SetParent(cardRt, false);
                var barsRt = barsRow.GetComponent<RectTransform>();
                barsRt.anchorMin = new Vector2(0f, 1f);
                barsRt.anchorMax = new Vector2(1f, 1f);
                barsRt.offsetMin = new Vector2(90f, -68f);
                barsRt.offsetMax = new Vector2(-10f, -58f);
                var dhlg = barsRow.GetComponent<HorizontalLayoutGroup>();
                dhlg.spacing = 1.5f;
                dhlg.childAlignment = TextAnchor.MiddleLeft;
                dhlg.childControlWidth = false;
                dhlg.childControlHeight = false;
                dhlg.childForceExpandWidth = false;
                dhlg.childForceExpandHeight = false;

                for (int d = 0; d < EconomyState.MaxPowerUpLevel; d++)
                {
                    var segGo = new GameObject($"Bar_{d}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    segGo.transform.SetParent(barsRt, false);
                    SetLayoutSize(segGo, 9f, 6f);
                    var bImg = segGo.GetComponent<UnityEngine.UI.Image>();
                    bImg.sprite = _cleanCapsule;
                    bImg.type = UnityEngine.UI.Image.Type.Simple;
                    bImg.raycastTarget = false;
                    _powerLvBars[i, d] = bImg;
                }

                RectTransform costWell = CreatePanel("CostWell", cardRt, _cleanCapsule, WellFill);
                costWell.anchorMin = new Vector2(0f, 0f);
                costWell.anchorMax = new Vector2(1f, 0f);
                costWell.offsetMin = new Vector2(90f, 10f);
                costWell.offsetMax = new Vector2(-10f, 36f);
                costWell.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

                TextMeshProUGUI costTxt = CreateTmpLabel("Cost", costWell, "100 SP", 15f, TextAlignmentOptions.Midline, new Color(0.984f, 0.855f, 0.365f, 1f), _uiBoldFont, null);
                StretchFull(costTxt.rectTransform);
                _powerCostTexts[i] = costTxt;
            }

            RectTransform divider = CreatePanel("Divider", bar, _fallbackFlat, DockBorder);
            SetLayoutSize(divider.gameObject, 2f, 84f);
            divider.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            // 1. Shuffle Arcade Button (164x116)
            _shuffleBtn = CreateArcadeButton("ShuffleBtn", bar, string.Empty, 15f, AccentTeal, 164f, 116f,
                () => gameManager?.TryShuffle(), false, out _shuffleBtnFace, out _);

            var shTop = new GameObject("TopRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            shTop.transform.SetParent(_shuffleBtnFace.transform, false);
            var shTopRt = shTop.GetComponent<RectTransform>();
            shTopRt.anchorMin = new Vector2(0f, 0.58f);
            shTopRt.anchorMax = new Vector2(1f, 0.92f);
            shTopRt.offsetMin = new Vector2(6f, 0f);
            shTopRt.offsetMax = new Vector2(-6f, 0f);
            var shTopHlg = shTop.GetComponent<HorizontalLayoutGroup>();
            shTopHlg.spacing = 5f;
            shTopHlg.childAlignment = TextAnchor.MiddleCenter;
            shTopHlg.childControlWidth = false;
            shTopHlg.childControlHeight = false;
            shTopHlg.childForceExpandWidth = false;
            shTopHlg.childForceExpandHeight = false;

            if (_catalog != null && _catalog.UiIconShuffle != null)
            {
                var shIcon = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                shIcon.transform.SetParent(shTopRt, false);
                SetLayoutSize(shIcon, 20f, 20f);
                var shImg = shIcon.GetComponent<UnityEngine.UI.Image>();
                shImg.sprite = _catalog.UiIconShuffle;
                shImg.preserveAspect = true;
                shImg.raycastTarget = false;
            }

            _shuffleTitleText = CreateTmpLabel("Title", shTopRt, "SHUFFLE", 15f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, null);
            SetLayoutSize(_shuffleTitleText.gameObject, 96f, 26f);

            RectTransform shCostPill = CreatePanel("CostPill", _shuffleBtnFace.transform, _cleanCapsule, new Color(0f, 0f, 0f, 0.25f));
            shCostPill.anchorMin = new Vector2(0.12f, 0.30f);
            shCostPill.anchorMax = new Vector2(0.88f, 0.56f);
            shCostPill.offsetMin = Vector2.zero;
            shCostPill.offsetMax = Vector2.zero;
            shCostPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            _shuffleCostText = CreateTmpLabel("Cost", shCostPill, "15 SP", 15f, TextAlignmentOptions.Midline, new Color(0.996f, 0.941f, 0.541f, 1f), _uiBoldFont, null);
            StretchFull(_shuffleCostText.rectTransform);

            _shuffleSubText = CreateTmpLabel("Sub", _shuffleBtnFace.transform, "REROLL BOARD", 12f, TextAlignmentOptions.Midline, new Color(0.878f, 0.961f, 0.988f, 1f), _uiSemiFont, null);
            _shuffleSubText.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            _shuffleSubText.rectTransform.anchorMax = new Vector2(1f, 0.28f);
            _shuffleSubText.rectTransform.offsetMin = new Vector2(6f, 0f);
            _shuffleSubText.rectTransform.offsetMax = new Vector2(-6f, 0f);

            // 2. Next Wave Arcade Button (186x116)
            _nextWaveBtn = CreateArcadeButton("NextWaveBtn", bar, string.Empty, 24f, AccentEmerald, 186f, 116f,
                () => gameManager?.StartNextWave(), true, out _nextWaveBtnFace, out _);

            _nextWaveTitleText = CreateTmpLabel("WaveTitle", _nextWaveBtnFace.transform, "START W1", 24f, TextAlignmentOptions.Midline, Color.white, _displayFont, null);
            _nextWaveTitleText.enableAutoSizing = true;
            _nextWaveTitleText.fontSizeMin = 16f;
            _nextWaveTitleText.fontSizeMax = 24f;
            _nextWaveTitleText.rectTransform.anchorMin = new Vector2(0f, 0.36f);
            _nextWaveTitleText.rectTransform.anchorMax = new Vector2(1f, 0.90f);
            _nextWaveTitleText.rectTransform.offsetMin = new Vector2(8f, 0f);
            _nextWaveTitleText.rectTransform.offsetMax = new Vector2(-8f, 0f);

            _nextWaveSubText = CreateTmpLabel("WaveSub", _nextWaveBtnFace.transform, "LAUNCH WAVE", 12f, TextAlignmentOptions.Midline, new Color(0.863f, 0.988f, 0.906f, 1f), _uiSemiFont, null);
            _nextWaveSubText.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            _nextWaveSubText.rectTransform.anchorMax = new Vector2(1f, 0.34f);
            _nextWaveSubText.rectTransform.offsetMin = new Vector2(6f, 0f);
            _nextWaveSubText.rectTransform.offsetMax = new Vector2(-6f, 0f);

            // 3. Hero Summon Arcade Button (204x116)
            _summonBtn = CreateArcadeButton("SummonBtn", bar, string.Empty, 26f, AccentCaramelBtn, 204f, 116f,
                () => gameManager?.TrySummon(), true, out _summonBtnFace, out _);

            RectTransform holdMaskRt = CreatePanel("HoldFillMask", _summonBtnFace.transform, _cleanRounded, Color.white);
            StretchFull(holdMaskRt);
            holdMaskRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            var holdMask = holdMaskRt.gameObject.AddComponent<UnityEngine.UI.Mask>();
            holdMask.showMaskGraphic = false;

            _summonHoldFillRt = CreatePanel("HoldFill", holdMaskRt, _fallbackFlat, new Color(0.54f, 0.57f, 0.60f, 0.52f));
            _summonHoldFillRt.anchorMin = Vector2.zero;
            _summonHoldFillRt.anchorMax = new Vector2(0f, 1f);
            _summonHoldFillRt.offsetMin = Vector2.zero;
            _summonHoldFillRt.offsetMax = Vector2.zero;
            _summonHoldFillImg = _summonHoldFillRt.GetComponent<UnityEngine.UI.Image>();
            _summonHoldFillImg.raycastTarget = false;
            _summonHoldFillRt.gameObject.SetActive(false);

            _summonJuice = _summonBtn.GetComponent<CasualButtonJuice>();
            _summonJuice?.ConfigureHoldRepeat(
                1.0f,
                0.1f,
                CanSummonNow,
                () =>
                {
                    if (gameManager == null || !CanSummonNow()) return false;
                    bool ok = gameManager.TrySummon();
                    return ok && CanSummonNow();
                },
                SetSummonHoldVisual);

            _summonTitleText = CreateTmpLabel("SumTitle", _summonBtnFace.transform, "SUMMON", 26f, TextAlignmentOptions.Midline, Color.white, _displayFont, null);
            _summonTitleText.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            _summonTitleText.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            _summonTitleText.rectTransform.offsetMin = new Vector2(8f, 0f);
            _summonTitleText.rectTransform.offsetMax = new Vector2(-8f, 0f);

            RectTransform sumPill = CreatePanel("CostCapsule", _summonBtnFace.transform, _cleanCapsule, new Color(0.24f, 0.14f, 0.02f, 0.46f));
            sumPill.anchorMin = new Vector2(0.12f, 0.10f);
            sumPill.anchorMax = new Vector2(0.88f, 0.42f);
            sumPill.offsetMin = Vector2.zero;
            sumPill.offsetMax = Vector2.zero;
            sumPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            var sumCostHlg = sumPill.gameObject.AddComponent<HorizontalLayoutGroup>();
            sumCostHlg.spacing = 5f;
            sumCostHlg.childAlignment = TextAnchor.MiddleCenter;
            sumCostHlg.childControlWidth = false;
            sumCostHlg.childControlHeight = false;
            sumCostHlg.childForceExpandWidth = false;
            sumCostHlg.childForceExpandHeight = false;

            if (_catalog != null && _catalog.UiIconCoin != null)
            {
                var coinGo = new GameObject("Coin", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                coinGo.transform.SetParent(sumPill, false);
                SetLayoutSize(coinGo, 20f, 20f);
                var coinImg = coinGo.GetComponent<UnityEngine.UI.Image>();
                coinImg.sprite = _catalog.UiIconCoin;
                coinImg.preserveAspect = true;
                coinImg.raycastTarget = false;
            }

            _summonCostText = CreateTmpLabel("SumCost", sumPill, "10 SP", 19f, TextAlignmentOptions.MidlineLeft, new Color(0.996f, 0.941f, 0.541f, 1f), _displayFont, null);
            SetLayoutSize(_summonCostText.gameObject, 76f, 30f);

            // 4. Auto-Merge Below ★3 Arcade Button (174x116)
            _autoMergeBtn = CreateArcadeButton("AutoMergeBtn", bar, string.Empty, 22f, AccentAmethyst, 174f, 116f,
                () => gameManager?.TryAutoMergeBelowPip3(), false, out _autoMergeBtnFace, out _);

            _autoMergeTitleText = CreateTmpLabel("AutoMergeTitle", _autoMergeBtnFace.transform, "AUTO MERGE", 22f, TextAlignmentOptions.Midline, Color.white, _displayFont, null);
            _autoMergeTitleText.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            _autoMergeTitleText.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            _autoMergeTitleText.rectTransform.offsetMin = new Vector2(8f, 0f);
            _autoMergeTitleText.rectTransform.offsetMax = new Vector2(-8f, 0f);

            RectTransform amSubPill = CreatePanel("PairCapsule", _autoMergeBtnFace.transform, _cleanCapsule, new Color(0.18f, 0.08f, 0.32f, 0.48f));
            amSubPill.anchorMin = new Vector2(0.10f, 0.10f);
            amSubPill.anchorMax = new Vector2(0.90f, 0.42f);
            amSubPill.offsetMin = Vector2.zero;
            amSubPill.offsetMax = Vector2.zero;
            amSubPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            _autoMergeSubText = CreateTmpLabel("AutoMergeSub", amSubPill, "★1–2 · NONE", 13f, TextAlignmentOptions.Midline, SlateMuted, _uiBoldFont, null);
            StretchFull(_autoMergeSubText.rectTransform);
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
            _tooltipTitleText.rectTransform.sizeDelta = new Vector2(400f, 36f);

            RectTransform roleRt = CreatePanel("RoleBadge", card, _cleanCapsule, AccentTeal);
            roleRt.anchorMin = new Vector2(1f, 1f);
            roleRt.anchorMax = new Vector2(1f, 1f);
            roleRt.pivot = new Vector2(1f, 1f);
            roleRt.anchoredPosition = new Vector2(-22f, -20f);
            roleRt.sizeDelta = new Vector2(180f, 34f);
            roleRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            _tooltipRoleBg = roleRt.GetComponent<UnityEngine.UI.Image>();
            _tooltipRoleText = CreateTmpLabel("RoleText", roleRt, "FAST DPS", 14f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, null);
            StretchFull(_tooltipRoleText.rectTransform);

            _tooltipStatsText = CreateTmpLabel("Stats", card, "LV.1 -> LV.2", 16f, TextAlignmentOptions.MidlineLeft, InkMuted, _uiSemiFont, null);
            _tooltipStatsText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _tooltipStatsText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _tooltipStatsText.rectTransform.offsetMin = new Vector2(88f, -78f);
            _tooltipStatsText.rectTransform.offsetMax = new Vector2(-22f, -52f);

            RectTransform hDiv = CreatePanel("HDiv", card, _fallbackFlat, TableBorder);
            hDiv.anchorMin = new Vector2(0f, 1f);
            hDiv.anchorMax = new Vector2(1f, 1f);
            hDiv.offsetMin = new Vector2(22f, -90f);
            hDiv.offsetMax = new Vector2(-22f, -89f);
            hDiv.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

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

                RectTransform badgeRt = CreatePanel("Badge", rowRt, _cleanCapsule, AccentEmerald);
                badgeRt.anchorMin = new Vector2(0f, 0.5f);
                badgeRt.anchorMax = new Vector2(0f, 0.5f);
                badgeRt.pivot = new Vector2(0f, 0.5f);
                badgeRt.anchoredPosition = Vector2.zero;
                badgeRt.sizeDelta = new Vector2(62f, 30f);
                badgeRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                _tooltipSkillBadges[i] = badgeRt.GetComponent<UnityEngine.UI.Image>();
                _tooltipSkillBadgeTexts[i] = CreateTmpLabel("Star", badgeRt, $"★{i + 3}", 15f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, null);
                StretchFull(_tooltipSkillBadgeTexts[i].rectTransform);

                _tooltipSkillNameTexts[i] = CreateTmpLabel("SkillName", rowRt, "Skill", 16f, TextAlignmentOptions.MidlineLeft, InkDark, _uiBoldFont, null);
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
            RectTransform rt = CreateFramedPanel("ToastBanner", transform, DockBorder, DockFill, 1.5f, true, out UnityEngine.UI.Image fillImg);
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -88f);
            rt.sizeDelta = new Vector2(720f, 46f);
            rt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            fillImg.raycastTarget = false;
            _toastRect = rt;
            _toastText = CreateTmpLabel("ToastText", rt, string.Empty, 18f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, null);
            StretchFull(_toastText.rectTransform);
            _toastObj = rt.gameObject;
            _toastObj.SetActive(false);
        }

        private void BuildDamageVignette()
        {
            RectTransform rt = CreatePanel("DamageVignette", transform, _fallbackFlat, new Color(0.86f, 0.24f, 0.24f, 0f));
            StretchFull(rt);
            _damageVignetteImg = rt.GetComponent<UnityEngine.UI.Image>();
            _damageVignetteImg.raycastTarget = false;
            rt.gameObject.SetActive(false);
        }

        private void BuildMilestoneBanner()
        {
            var rootGo = new GameObject("MilestoneBanner", typeof(RectTransform), typeof(CanvasGroup));
            rootGo.transform.SetParent(transform, false);
            var rt = rootGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 74f);
            rt.sizeDelta = new Vector2(640f, 148f);

            _milestoneRt = rt;
            _milestoneCg = rootGo.GetComponent<CanvasGroup>();
            _milestoneCg.blocksRaycasts = false;
            _milestoneCg.interactable = false;

            RectTransform shadowRt = CreatePanel("CardShadow", rt, _cleanRounded, new Color(0.01f, 0.03f, 0.025f, 0.22f));
            shadowRt.anchorMin = Vector2.zero;
            shadowRt.anchorMax = Vector2.one;
            shadowRt.offsetMin = new Vector2(0f, -8f);
            shadowRt.offsetMax = new Vector2(0f, -8f);
            shadowRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            RectTransform frameRt = CreatePanel("BannerBg", rt, _cleanRounded, new Color(0.055f, 0.088f, 0.105f, 0.68f));
            StretchFull(frameRt);
            _milestoneBorderImg = null;
            frameRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            RectTransform topBar = CreatePanel("TopAccentBar", frameRt, _fallbackFlat, AccentGold);
            topBar.anchorMin = new Vector2(0f, 1f);
            topBar.anchorMax = new Vector2(1f, 1f);
            topBar.offsetMin = new Vector2(10f, -10f);
            topBar.offsetMax = new Vector2(-10f, -4f);
            _milestoneTopAccentBar = topBar.GetComponent<UnityEngine.UI.Image>();
            _milestoneTopAccentBar.raycastTarget = false;

            RectTransform botBar = CreatePanel("BottomAccentBar", frameRt, _fallbackFlat, new Color(AccentGold.r, AccentGold.g, AccentGold.b, 0.72f));
            botBar.anchorMin = new Vector2(0f, 0f);
            botBar.anchorMax = new Vector2(1f, 0f);
            botBar.offsetMin = new Vector2(28f, 4f);
            botBar.offsetMax = new Vector2(-28f, 7f);
            _milestoneBottomAccentBar = botBar.GetComponent<UnityEngine.UI.Image>();
            _milestoneBottomAccentBar.raycastTarget = false;

            RectTransform badgeRt = CreatePanel("BadgePill", frameRt, _cleanCapsule, AccentGold);
            badgeRt.anchorMin = new Vector2(0.5f, 1f);
            badgeRt.anchorMax = new Vector2(0.5f, 1f);
            badgeRt.anchoredPosition = new Vector2(0f, -28f);
            badgeRt.sizeDelta = new Vector2(320f, 26f);
            _milestoneBadgeBg = badgeRt.GetComponent<UnityEngine.UI.Image>();
            _milestoneBadgeBg.raycastTarget = false;

            _milestoneBadgeText = CreateTmpLabel("BadgeText", badgeRt, "★ PERFECT DEFENSE", 14f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, null);
            _milestoneBadgeText.enableAutoSizing = true;
            _milestoneBadgeText.fontSizeMin = 11.5f;
            _milestoneBadgeText.fontSizeMax = 14f;
            StretchFull(_milestoneBadgeText.rectTransform);
            _milestoneBadgeText.rectTransform.offsetMin = new Vector2(12f, 0f);
            _milestoneBadgeText.rectTransform.offsetMax = new Vector2(-12f, 0f);

            _milestoneTitleText = CreateTmpLabel("Title", frameRt, "WAVE 1 PERFECT CLEAR!", 36f, TextAlignmentOptions.Midline, AccentGold, _displayFont, null);
            _milestoneTitleText.enableAutoSizing = true;
            _milestoneTitleText.fontSizeMin = 22f;
            _milestoneTitleText.fontSizeMax = 38f;
            _milestoneTitleRt = _milestoneTitleText.rectTransform;
            _milestoneTitleRt.anchorMin = new Vector2(0f, 0.34f);
            _milestoneTitleRt.anchorMax = new Vector2(1f, 0.72f);
            _milestoneTitleRt.offsetMin = new Vector2(20f, 0f);
            _milestoneTitleRt.offsetMax = new Vector2(-20f, 0f);

            RectTransform subStrip = CreatePanel("SubStrip", frameRt, _cleanCapsule, new Color(0.035f, 0.058f, 0.072f, 0.58f));
            subStrip.anchorMin = new Vector2(0.5f, 0f);
            subStrip.anchorMax = new Vector2(0.5f, 0f);
            subStrip.anchoredPosition = new Vector2(0f, 26f);
            subStrip.sizeDelta = new Vector2(580f, 32f);
            subStrip.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            _milestoneSubText = CreateTmpLabel("Sub", subStrip, "+20 SP  ·  2 MOVES READY", 15.5f, TextAlignmentOptions.Midline, new Color(0.95f, 0.97f, 0.95f, 1f), _uiBoldFont, null);
            _milestoneSubText.enableAutoSizing = true;
            _milestoneSubText.fontSizeMin = 11.5f;
            _milestoneSubText.fontSizeMax = 16.5f;
            StretchFull(_milestoneSubText.rectTransform);
            _milestoneSubText.rectTransform.offsetMin = new Vector2(14f, 0f);
            _milestoneSubText.rectTransform.offsetMax = new Vector2(-14f, 0f);

            _milestoneObj = rootGo;
            _milestoneObj.SetActive(false);
        }

        private void BuildTitleOverlay()
        {
            RectTransform bg = CreatePanel("TitleOverlay", transform, _fallbackFlat, new Color(0.031f, 0.059f, 0.055f, 0.72f));
            StretchFull(bg);
            _titleOverlay = bg.gameObject;

            var cardRootGo = new GameObject("TitleCard", typeof(RectTransform), typeof(CanvasGroup));
            cardRootGo.transform.SetParent(bg, false);
            var cardRoot = cardRootGo.GetComponent<RectTransform>();
            cardRoot.anchorMin = new Vector2(0.5f, 0.5f);
            cardRoot.anchorMax = new Vector2(0.5f, 0.5f);
            cardRoot.sizeDelta = new Vector2(1340f, 700f);
            _titleCardRt = cardRoot;
            _titleCg = cardRootGo.GetComponent<CanvasGroup>();

            RectTransform cardShadow = CreatePanel("CardShadow", cardRoot, _cleanRounded, new Color(0.015f, 0.035f, 0.030f, 0.48f));
            cardShadow.anchorMin = Vector2.zero;
            cardShadow.anchorMax = Vector2.one;
            cardShadow.offsetMin = new Vector2(8f, -10f);
            cardShadow.offsetMax = new Vector2(8f, -10f);
            cardShadow.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            RectTransform card = CreateFramedPanel("TitleCardPanel", cardRoot, CreamBorder, CreamFill, 4f, false, out _);
            StretchFull(card);

            // =========================================================================
            // LEFT SECTOR (Dark Botanical Brand + How-To-Play + Play CTA, x=4..414)
            // =========================================================================
            RectTransform leftSector = CreatePanel("LeftBrandSector", card, _fallbackFlat, DockFill);
            leftSector.anchorMin = new Vector2(0f, 0f);
            leftSector.anchorMax = new Vector2(0f, 1f);
            leftSector.offsetMin = new Vector2(4f, 4f);
            leftSector.offsetMax = new Vector2(414f, -4f);
            leftSector.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            _brandKickerText = CreateTmpLabel("Kicker", leftSector, "CASUAL MERGE TD", 12f, TextAlignmentOptions.MidlineLeft, new Color(0.847f, 0.710f, 0.412f, 1f), _uiBoldFont, null);
            _brandKickerText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _brandKickerText.rectTransform.anchorMax = new Vector2(0f, 1f);
            _brandKickerText.rectTransform.pivot = new Vector2(0f, 1f);
            _brandKickerText.rectTransform.anchoredPosition = new Vector2(24f, -18f);
            _brandKickerText.rectTransform.sizeDelta = new Vector2(240f, 30f);

            UnityEngine.UI.Button langBtn = CreateArcadeButton("TitleLangBtn", leftSector, "한 | EN", 13f, PillFill, 82f, 32f,
                ToggleLanguageAndSave, false, out _, out _titleLangBtnText);
            var langRt = langBtn.GetComponent<RectTransform>();
            langRt.anchorMin = new Vector2(1f, 1f);
            langRt.anchorMax = new Vector2(1f, 1f);
            langRt.pivot = new Vector2(1f, 1f);
            langRt.anchoredPosition = new Vector2(-24f, -16f);
            if (_titleLangBtnText != null) _titleLangBtnText.richText = true;

            TextMeshProUGUI title = CreateTmpLabel("TitleText", leftSector, "Merge\nDefence", 40f, TextAlignmentOptions.TopLeft, AccentGold, _displayFont, null);
            title.textWrappingMode = TextWrappingModes.Normal;
            title.lineSpacing = -6f;
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = new Vector2(24f, -156f);
            title.rectTransform.offsetMax = new Vector2(-24f, -62f);

            RectTransform brandAccentBar = CreatePanel("BrandAccentBar", leftSector, _fallbackFlat, AccentGold);
            brandAccentBar.anchorMin = new Vector2(0f, 1f);
            brandAccentBar.anchorMax = new Vector2(0f, 1f);
            brandAccentBar.pivot = new Vector2(0f, 1f);
            brandAccentBar.anchoredPosition = new Vector2(24f, -168f);
            brandAccentBar.sizeDelta = new Vector2(72f, 3f);
            brandAccentBar.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            _titleSubText = CreateTmpLabel("Subtitle", leftSector, "Core fun pitch", 17.5f, TextAlignmentOptions.TopLeft, new Color(0.88f, 0.94f, 0.92f, 1f), _uiSemiFont, null);
            _titleSubText.textWrappingMode = TextWrappingModes.Normal;
            _titleSubText.overflowMode = TextOverflowModes.Overflow;
            _titleSubText.lineSpacing = 9f;
            _titleSubText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _titleSubText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _titleSubText.rectTransform.offsetMin = new Vector2(24f, -326f);
            _titleSubText.rectTransform.offsetMax = new Vector2(-24f, -188f);

            RectTransform modeTagPill = CreateFramedPanel("ModeTagPill", leftSector, PillBorder, PillFill, 1.5f, true, out UnityEngine.UI.Image modeTagFill);
            modeTagPill.anchorMin = new Vector2(0.5f, 1f);
            modeTagPill.anchorMax = new Vector2(0.5f, 1f);
            modeTagPill.pivot = new Vector2(0.5f, 1f);
            modeTagPill.anchoredPosition = new Vector2(0f, -342f);
            modeTagPill.sizeDelta = new Vector2(362f, 36f);
            modeTagPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            modeTagFill.raycastTarget = false;
            _titleModeTagText = CreateTmpLabel("ModeTagText", modeTagPill, "W1–50 CAMPAIGN  ·  W51–60 APEX", 12.5f, TextAlignmentOptions.Midline, AccentGold, _uiBoldFont, null);
            _titleModeTagText.enableAutoSizing = true;
            _titleModeTagText.fontSizeMin = 10.5f;
            _titleModeTagText.fontSizeMax = 12.5f;
            StretchFull(_titleModeTagText.rectTransform);
            _titleModeTagText.rectTransform.offsetMin = new Vector2(10f, 0f);
            _titleModeTagText.rectTransform.offsetMax = new Vector2(-10f, 0f);

            // Quiet 5-Dice Showcase Strip above CTAs
            var showcaseGo = new GameObject("TowerShowcaseFooter", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            showcaseGo.transform.SetParent(leftSector, false);
            var scRt = showcaseGo.GetComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0f, 0f);
            scRt.anchorMax = new Vector2(1f, 0f);
            scRt.offsetMin = new Vector2(24f, 158f);
            scRt.offsetMax = new Vector2(-24f, 206f);
            var scHlg = showcaseGo.GetComponent<HorizontalLayoutGroup>();
            scHlg.spacing = 6f;
            scHlg.childAlignment = TextAnchor.MiddleLeft;
            scHlg.childControlWidth = false;
            scHlg.childControlHeight = false;
            scHlg.childForceExpandWidth = false;
            scHlg.childForceExpandHeight = false;

            for (int i = 0; i < 5; i++)
            {
                RectTransform tile = CreateFramedPanel($"Tile_{i}", scRt, PillBorder, PillFill, 1.5f, false, out UnityEngine.UI.Image tileFill);
                SetLayoutSize(tile.gameObject, 38f, 38f);
                tile.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                tileFill.raycastTarget = false;

                var tGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                tGo.transform.SetParent(tile, false);
                var tRt = tGo.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.5f, 0.5f);
                tRt.anchorMax = new Vector2(0.5f, 0.5f);
                tRt.sizeDelta = new Vector2(30f, 30f);
                var img = tGo.GetComponent<UnityEngine.UI.Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                if (_catalog != null) img.sprite = _catalog.GetTowerSprite((TowerType)i);
            }

            _lbDiceMetaText = CreateTmpLabel("DiceMeta", scRt, "5 TOWERS  ·  15 ★SKILLS", 12.5f, TextAlignmentOptions.MidlineLeft, new Color(0.651f, 0.745f, 0.718f, 1f), _uiSemiFont, null);
            SetLayoutSize(_lbDiceMetaText.gameObject, 152f, 38f);

            UnityEngine.UI.Button titleHelpBtn = CreateArcadeButton("TitleHelpBtn", leftSector, "? 게임 도움말", 15f, PillFill, 362f, 46f,
                ShowHelpOverlay, false, out _, out _titleHelpBtnText);
            var titleHelpRt = titleHelpBtn.GetComponent<RectTransform>();
            titleHelpRt.anchorMin = new Vector2(0.5f, 0f);
            titleHelpRt.anchorMax = new Vector2(0.5f, 0f);
            titleHelpRt.pivot = new Vector2(0.5f, 0f);
            titleHelpRt.anchoredPosition = new Vector2(0f, 96f);

            UnityEngine.UI.Button playBtn = CreateArcadeButton("PlayBtn", leftSector, "PLAY GAME", 28f, AccentEmerald, 362f, 64f, () =>
            {
                _leaderboardService?.ClearHighlight();
                gameManager?.StartNewGame();
            }, true, out _, out _playBtnText);
            var playRt = playBtn.GetComponent<RectTransform>();
            playRt.anchorMin = new Vector2(0.5f, 0f);
            playRt.anchorMax = new Vector2(0.5f, 0f);
            playRt.pivot = new Vector2(0.5f, 0f);
            playRt.anchoredPosition = new Vector2(0f, 20f);

            // Vertical Sector Divider
            RectTransform vDiv = CreatePanel("SectorDivider", card, _fallbackFlat, TableBorder);
            vDiv.anchorMin = new Vector2(0f, 0f);
            vDiv.anchorMax = new Vector2(0f, 1f);
            vDiv.offsetMin = new Vector2(414f, 4f);
            vDiv.offsetMax = new Vector2(416f, -4f);
            vDiv.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            // =========================================================================
            // RIGHT SECTOR (Dedicated Leaderboard, x=416..1336)
            // =========================================================================
            var rightSectorGo = new GameObject("RightLeaderboardSector", typeof(RectTransform));
            rightSectorGo.transform.SetParent(card, false);
            var rightSector = rightSectorGo.GetComponent<RectTransform>();
            rightSector.anchorMin = new Vector2(0f, 0f);
            rightSector.anchorMax = new Vector2(1f, 1f);
            rightSector.offsetMin = new Vector2(416f, 4f);
            rightSector.offsetMax = new Vector2(-4f, -4f);

            // Header Left: Heading + Live Status Pill
            var lbHdrLeft = new GameObject("LbHeaderLeft", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            lbHdrLeft.transform.SetParent(rightSector, false);
            var lhlRt = lbHdrLeft.GetComponent<RectTransform>();
            lhlRt.anchorMin = new Vector2(0f, 1f);
            lhlRt.anchorMax = new Vector2(0f, 1f);
            lhlRt.pivot = new Vector2(0f, 1f);
            lhlRt.anchoredPosition = new Vector2(24f, -18f);
            lhlRt.sizeDelta = new Vector2(420f, 40f);
            var lhlHlg = lbHdrLeft.GetComponent<HorizontalLayoutGroup>();
            lhlHlg.spacing = 12f;
            lhlHlg.childAlignment = TextAnchor.MiddleLeft;
            lhlHlg.childControlWidth = false;
            lhlHlg.childControlHeight = false;
            lhlHlg.childForceExpandWidth = false;
            lhlHlg.childForceExpandHeight = false;

            _lbHeadingText = CreateTmpLabel("LbHeading", lhlRt, "LEADERBOARD", 26f, TextAlignmentOptions.MidlineLeft, InkDark, _displayFont, null);
            SetLayoutSize(_lbHeadingText.gameObject, 200f, 38f);

            RectTransform statusRt = CreatePanel("StatusPill", lhlRt, _cleanCapsule, InkMuted);
            SetLayoutSize(statusRt.gameObject, 148f, 32f);
            statusRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            _lbStatusPill = statusRt.GetComponent<UnityEngine.UI.Image>();
            _lbStatusText = CreateTmpLabel("StatusText", statusRt, "● LOCAL", 12.5f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, null);
            StretchFull(_lbStatusText.rectTransform);

            // Header Right: View All / Summary Toggle + Refresh Button
            var lbHdrRight = new GameObject("LbHeaderRight", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            lbHdrRight.transform.SetParent(rightSector, false);
            var lhrRt = lbHdrRight.GetComponent<RectTransform>();
            lhrRt.anchorMin = new Vector2(1f, 1f);
            lhrRt.anchorMax = new Vector2(1f, 1f);
            lhrRt.pivot = new Vector2(1f, 1f);
            lhrRt.anchoredPosition = new Vector2(-24f, -18f);
            lhrRt.sizeDelta = new Vector2(300f, 40f);
            var lhrHlg = lbHdrRight.GetComponent<HorizontalLayoutGroup>();
            lhrHlg.spacing = 10f;
            lhrHlg.childAlignment = TextAnchor.MiddleRight;
            lhrHlg.childControlWidth = false;
            lhrHlg.childControlHeight = false;
            lhrHlg.childForceExpandWidth = false;
            lhrHlg.childForceExpandHeight = false;

            _lbToggleFullBtn = CreateArcadeButton("ToggleFullListBtn", lhrRt, "VIEW ALL", 13.5f, AccentTeal, 168f, 38f, () =>
            {
                _lbFullListMode = !_lbFullListMode;
                RefreshLeaderboardTable();
                if (_lbScrollRect != null)
                {
                    _lbScrollRect.verticalNormalizedPosition = 1f;
                }
            }, false, out _lbToggleFullFace, out _lbToggleFullText);

            _lbRefreshBtn = CreateArcadeButton("RefreshBtn", lhrRt, "REFRESH", 13.5f, PillFill, 96f, 38f, () =>
            {
                _leaderboardService?.FetchTop();
            }, false, out _, out _lbRefreshText);

            // Leaderboard Table Container (Summary Mode: 8 fixed zero-scroll rows; Full Mode: Scrollable)
            RectTransform boardBox = CreateFramedPanel("LeaderboardTable", rightSector, TableBorder, TableFill, 1.5f, false, out _);
            boardBox.anchorMin = new Vector2(0f, 0f);
            boardBox.anchorMax = new Vector2(1f, 1f);
            boardBox.offsetMin = new Vector2(24f, 56f);
            boardBox.offsetMax = new Vector2(-24f, -74f);

            RectTransform hdr = CreatePanel("HeaderStrip", boardBox, _fallbackFlat, TableHeaderBg);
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
            _lbHeaderColsRt = hdrCols;
            _lbHeaderCols[0] = CreateHeaderCol(hdrCols, "RANK", 0.00f, 0.12f, TextAlignmentOptions.Midline);
            _lbHeaderCols[1] = CreateHeaderCol(hdrCols, "PLAYER", 0.12f, 0.45f, TextAlignmentOptions.MidlineLeft);
            _lbHeaderCols[2] = CreateHeaderCol(hdrCols, "WAVE", 0.45f, 0.61f, TextAlignmentOptions.Midline);
            _lbHeaderCols[3] = CreateHeaderCol(hdrCols, "MODE", 0.61f, 0.79f, TextAlignmentOptions.Midline);
            _lbHeaderCols[4] = CreateHeaderCol(hdrCols, "SCORE", 0.79f, 0.98f, TextAlignmentOptions.MidlineRight);

            var scrollGo = new GameObject("ScrollArea", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollGo.transform.SetParent(boardBox, false);
            var scrollImg = scrollGo.GetComponent<UnityEngine.UI.Image>();
            scrollImg.color = new Color(0f, 0f, 0f, 0f);
            scrollImg.raycastTarget = true; // Enables wheel/touch drag when Full List Mode is active
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(8f, 8f);
            scrollRt.offsetMax = new Vector2(-8f, -40f);
            _lbScrollAreaRt = scrollRt;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollRt, false);
            _lbListContent = contentGo.GetComponent<RectTransform>();
            _lbListContent.anchorMin = new Vector2(0f, 1f);
            _lbListContent.anchorMax = new Vector2(1f, 1f);
            _lbListContent.pivot = new Vector2(0.5f, 1f);
            _lbListContent.anchoredPosition = Vector2.zero;
            _lbListContent.sizeDelta = Vector2.zero;

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(2, 2, 8, 8);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _lbEmptyListText = CreateTmpLabel("EmptyListText", scrollRt, "NO SCORES RECORDED YET", 16f, TextAlignmentOptions.Midline, InkMuted, _uiSemiFont, null);
            StretchFull(_lbEmptyListText.rectTransform);
            _lbEmptyListText.gameObject.SetActive(false);

            // Slim Right-Side Scrollbar (active ONLY in Full List Mode when entries > 8)
            RectTransform sbTrack = CreatePanel("VerticalScrollbar", boardBox, _cleanCapsule, new Color(0.886f, 0.859f, 0.808f, 1f));
            sbTrack.anchorMin = new Vector2(1f, 0f);
            sbTrack.anchorMax = new Vector2(1f, 1f);
            sbTrack.pivot = new Vector2(1f, 0.5f);
            sbTrack.offsetMin = new Vector2(-16f, 12f);
            sbTrack.offsetMax = new Vector2(-6f, -44f);
            _lbScrollbarRt = sbTrack;

            var sbSlidingArea = new GameObject("SlidingArea", typeof(RectTransform));
            sbSlidingArea.transform.SetParent(sbTrack, false);
            var sbSlideRt = sbSlidingArea.GetComponent<RectTransform>();
            StretchFull(sbSlideRt);

            RectTransform sbHandle = CreatePanel("Handle", sbSlideRt, _cleanCapsule, new Color(0.471f, 0.580f, 0.553f, 1f));
            sbHandle.anchorMin = Vector2.zero;
            sbHandle.anchorMax = Vector2.one;
            sbHandle.offsetMin = Vector2.zero;
            sbHandle.offsetMax = Vector2.zero;
            var sbHandleImg = sbHandle.GetComponent<UnityEngine.UI.Image>();
            sbHandleImg.raycastTarget = true;

            _lbScrollbar = sbTrack.gameObject.AddComponent<Scrollbar>();
            _lbScrollbar.targetGraphic = sbHandleImg;
            _lbScrollbar.handleRect = sbHandle;
            _lbScrollbar.direction = Scrollbar.Direction.BottomToTop;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.viewport = scrollRt;
            sr.content = _lbListContent;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.elasticity = 0.08f;
            sr.inertia = true;
            sr.decelerationRate = 0.135f;
            sr.scrollSensitivity = 36f;
            sr.verticalScrollbar = _lbScrollbar;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            sr.enabled = false;
            _lbScrollRect = sr;

            // Right Footer Strip: Summary / My-Rank Note + Jump To Me (Full Mode)
            _lbFooterSummaryText = CreateTmpLabel("FooterSummary", rightSector, string.Empty, 14f, TextAlignmentOptions.MidlineLeft, InkMuted, _uiSemiFont, null);
            _lbFooterSummaryText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _lbFooterSummaryText.rectTransform.anchorMax = new Vector2(1f, 0f);
            _lbFooterSummaryText.rectTransform.offsetMin = new Vector2(24f, 12f);
            _lbFooterSummaryText.rectTransform.offsetMax = new Vector2(-180f, 48f);

            _lbJumpToMeBtn = CreateArcadeButton("JumpToMeBtn", rightSector, "JUMP TO ME", 12.5f, AccentGold, 144f, 32f,
                ScrollToMyRankInFullList, false, out _, out _lbJumpToMeText);
            var jtmRt = _lbJumpToMeBtn.GetComponent<RectTransform>();
            jtmRt.anchorMin = new Vector2(1f, 0f);
            jtmRt.anchorMax = new Vector2(1f, 0f);
            jtmRt.pivot = new Vector2(1f, 0f);
            jtmRt.anchoredPosition = new Vector2(-24f, 14f);
            _lbJumpToMeBtn.gameObject.SetActive(false);

            RefreshLeaderboardTable();
        }

        private TextMeshProUGUI CreateHeaderCol(RectTransform parent, string label, float minX, float maxX, TextAlignmentOptions align)
        {
            TextMeshProUGUI txt = CreateTmpLabel($"Hdr_{label}", parent, label, 13f, align, new Color(0.84f, 0.91f, 0.89f, 1f), _uiBoldFont, null);
            txt.characterSpacing = 3f;
            txt.rectTransform.anchorMin = new Vector2(minX, 0f);
            txt.rectTransform.anchorMax = new Vector2(maxX, 1f);
            txt.rectTransform.offsetMin = new Vector2(8f, 0f);
            txt.rectTransform.offsetMax = new Vector2(-8f, 0f);
            return txt;
        }

        private LeaderboardRowView BuildRowColumns(RectTransform rowRt, UnityEngine.UI.Image bgImg, LayoutElement le)
        {
            var colsGo = new GameObject("Columns", typeof(RectTransform));
            colsGo.transform.SetParent(rowRt, false);
            var colsRt = colsGo.GetComponent<RectTransform>();
            StretchFull(colsRt);

            RectTransform rankPill = CreatePanel("RankPill", colsRt, _cleanCapsule, TableHeaderBg);
            rankPill.anchorMin = new Vector2(0.060f, 0.5f);
            rankPill.anchorMax = new Vector2(0.060f, 0.5f);
            rankPill.pivot = new Vector2(0.5f, 0.5f);
            rankPill.anchoredPosition = Vector2.zero;
            rankPill.sizeDelta = new Vector2(68f, 30f);
            rankPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            TextMeshProUGUI rankTxt = CreateTmpLabel("RankTxt", rankPill, "#1", 14f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, null);
            StretchFull(rankTxt.rectTransform);

            TextMeshProUGUI playerTxt = CreateTmpLabel("PlayerTxt", colsRt, "PLAYER", 17f, TextAlignmentOptions.MidlineLeft, InkDark, _uiBoldFont, null);
            playerTxt.overflowMode = TextOverflowModes.Ellipsis;
            playerTxt.rectTransform.anchorMin = new Vector2(0.12f, 0f);
            playerTxt.rectTransform.anchorMax = new Vector2(0.45f, 1f);
            playerTxt.rectTransform.offsetMin = new Vector2(8f, 0f);
            playerTxt.rectTransform.offsetMax = new Vector2(-6f, 0f);

            TextMeshProUGUI waveTxt = CreateTmpLabel("WaveTxt", colsRt, "W50", 16f, TextAlignmentOptions.Midline, InkDark, _uiSemiFont, null);
            waveTxt.richText = true;
            waveTxt.rectTransform.anchorMin = new Vector2(0.45f, 0f);
            waveTxt.rectTransform.anchorMax = new Vector2(0.61f, 1f);
            waveTxt.rectTransform.offsetMin = Vector2.zero;
            waveTxt.rectTransform.offsetMax = Vector2.zero;

            RectTransform badgePill = CreatePanel("BadgePill", colsRt, _cleanCapsule, AccentTeal);
            badgePill.anchorMin = new Vector2(0.70f, 0.5f);
            badgePill.anchorMax = new Vector2(0.70f, 0.5f);
            badgePill.pivot = new Vector2(0.5f, 0.5f);
            badgePill.anchoredPosition = Vector2.zero;
            badgePill.sizeDelta = new Vector2(128f, 28f);
            badgePill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            TextMeshProUGUI badgeTxt = CreateTmpLabel("BadgeTxt", badgePill, "DEFENSE", 12.5f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, null);
            StretchFull(badgeTxt.rectTransform);

            TextMeshProUGUI scoreTxt = CreateTmpLabel("ScoreTxt", colsRt, "0", 18f, TextAlignmentOptions.MidlineRight, InkDark, _uiBoldFont, null);
            scoreTxt.rectTransform.anchorMin = new Vector2(0.79f, 0f);
            scoreTxt.rectTransform.anchorMax = new Vector2(0.98f, 1f);
            scoreTxt.rectTransform.offsetMin = new Vector2(4f, 0f);
            scoreTxt.rectTransform.offsetMax = new Vector2(-8f, 0f);

            var ellGo = new GameObject("EllipsisGroup", typeof(RectTransform));
            ellGo.transform.SetParent(rowRt, false);
            var ellRt = ellGo.GetComponent<RectTransform>();
            StretchFull(ellRt);

            RectTransform ellPill = CreatePanel("EllipsisPill", ellRt, _cleanCapsule, new Color(0.914f, 0.890f, 0.843f, 1f));
            ellPill.anchorMin = new Vector2(0.5f, 0.5f);
            ellPill.anchorMax = new Vector2(0.5f, 0.5f);
            ellPill.sizeDelta = new Vector2(240f, 28f);
            ellPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            TextMeshProUGUI ellTxt = CreateTmpLabel("EllipsisTxt", ellPill, "· · ·   225명 생략   · · ·", 13.5f, TextAlignmentOptions.Midline, InkMuted, _uiBoldFont, null);
            StretchFull(ellTxt.rectTransform);
            ellGo.SetActive(false);

            return new LeaderboardRowView
            {
                Root = rowRt.gameObject,
                Bg = bgImg,
                LayoutElem = le,
                ColumnsGroup = colsGo,
                RankPill = rankPill.GetComponent<UnityEngine.UI.Image>(),
                RankText = rankTxt,
                PlayerText = playerTxt,
                WaveText = waveTxt,
                BadgePill = badgePill.GetComponent<UnityEngine.UI.Image>(),
                BadgeText = badgeTxt,
                ScoreText = scoreTxt,
                EllipsisGroup = ellGo,
                EllipsisText = ellTxt
            };
        }

        private LeaderboardRowView GetOrCreateLeaderboardRow(int index)
        {
            while (_lbRows.Count <= index)
            {
                int rowIdx = _lbRows.Count;
                RectTransform rowRt = CreatePanel($"Row_{rowIdx}", _lbListContent, _cleanRounded, Color.white);
                SetLayoutSize(rowRt.gameObject, 840f, 54f);
                var bgImg = rowRt.GetComponent<UnityEngine.UI.Image>();
                bgImg.raycastTarget = false;
                var le = rowRt.GetComponent<LayoutElement>();
                _lbRows.Add(BuildRowColumns(rowRt, bgImg, le));
            }
            return _lbRows[index];
        }

        private void ScrollToMyRankInFullList()
        {
            if (!_lbFullListMode || _lbScrollRect == null || _lbListContent == null || _lbScrollAreaRt == null) return;
            if (_lbFullMyRankIndex < 0 || _lbFullTotalCount <= 0) return;

            float contentHeight = _lbListContent.rect.height;
            float viewportHeight = _lbScrollAreaRt.rect.height;
            float scrollable = contentHeight - viewportHeight;
            if (scrollable <= 1f) return;

            float rowCenterFromTop = 8f + _lbFullMyRankIndex * 60f + 27f;
            float desiredTop = Mathf.Clamp(rowCenterFromTop - viewportHeight * 0.5f, 0f, scrollable);
            _lbScrollRect.verticalNormalizedPosition = Mathf.Clamp01(1f - (desiredTop / scrollable));
        }

        private void RefreshLeaderboardTable()
        {
            if (_lbListContent == null || _lbStatusText == null || _lbStatusPill == null) return;

            bool ko = GameLocalization.IsKorean;

            if (_leaderboardService != null)
            {
                bool online = _leaderboardService.LastSyncWasOnline;
                bool busy = _leaderboardService.IsBusy;
                _lbStatusText.text = online
                    ? (ko ? "● 온라인 랭킹" : "● LIVE RANKING")
                    : (busy ? (ko ? "● 동기화 중..." : "● SYNCING...") : (ko ? "● 로컬 캐시" : "● LOCAL CACHE"));
                _lbStatusPill.color = online ? AccentEmerald : (busy ? AccentGold : InkMuted);
                if (_lbRefreshBtn != null) _lbRefreshBtn.interactable = !busy;
                if (_lbRefreshText != null) _lbRefreshText.text = busy ? "..." : (ko ? "새로고침" : "REFRESH");
            }

            IReadOnlyList<LeaderboardEntry> entries = _leaderboardService != null
                ? _leaderboardService.Entries
                : LeaderboardScoreCalculator.CreateDefaultSeedEntries();
            string highlightId = _leaderboardService != null ? _leaderboardService.LastHighlightedEntryId : null;
            int myRank = _leaderboardService != null ? _leaderboardService.LastRegisteredRank : -1;
            LeaderboardEntry fallbackMyEntry = _leaderboardService != null ? _leaderboardService.LastSubmittedEntry : null;

            int totalCount = entries.Count;
            if (_lbToggleFullText != null && _lbToggleFullBtn != null)
            {
                _lbToggleFullBtn.gameObject.SetActive(totalCount > 8 || _lbFullListMode);
                if (_lbFullListMode)
                {
                    _lbToggleFullText.text = ko ? "요약 보기" : "SUMMARY";
                    SetArcadeButtonColor(_lbToggleFullFace, PillFill);
                }
                else
                {
                    _lbToggleFullText.text = ko ? $"전체 보기 ({totalCount})" : $"VIEW ALL ({totalCount})";
                    SetArcadeButtonColor(_lbToggleFullFace, AccentTeal);
                }
            }

            int renderedRows = 0;
            _lbFullMyRankIndex = -1;
            _lbFullTotalCount = totalCount;

            if (!_lbFullListMode)
            {
                // SUMMARY MODE: #1,#2,#3 pinned + ... + my neighborhood (no drag/scroll)
                List<LeaderboardDisplayRow> summaryRows = LeaderboardScoreCalculator.BuildSummaryRows(
                    entries, highlightId, myRank, fallbackMyEntry, 8);
                renderedRows = summaryRows.Count;

                for (int i = 0; i < summaryRows.Count; i++)
                {
                    LeaderboardRowView row = GetOrCreateLeaderboardRow(i);
                    row.Root.SetActive(true);
                    ApplyDisplayRow(row, summaryRows[i], i, ko);
                }

                if (_lbScrollRect != null)
                {
                    _lbScrollRect.enabled = false;
                    _lbScrollRect.verticalNormalizedPosition = 1f;
                }
                if (_lbScrollAreaRt != null) _lbScrollAreaRt.offsetMax = new Vector2(-8f, -40f);
                if (_lbHeaderColsRt != null) _lbHeaderColsRt.offsetMax = new Vector2(-8f, 0f);
                if (_lbScrollbarRt != null) _lbScrollbarRt.gameObject.SetActive(false);
                if (_lbJumpToMeBtn != null) _lbJumpToMeBtn.gameObject.SetActive(false);
            }
            else
            {
                // FULL LIST MODE: All entries #1..#N with drag & scrollbar enabled
                renderedRows = totalCount;
                for (int i = 0; i < totalCount; i++)
                {
                    LeaderboardEntry e = entries[i];
                    bool isMe = !string.IsNullOrEmpty(highlightId) && e.id == highlightId;
                    if (isMe) _lbFullMyRankIndex = i;

                    LeaderboardRowView row = GetOrCreateLeaderboardRow(i);
                    row.Root.SetActive(true);
                    ApplyDisplayRow(row, LeaderboardDisplayRow.ForEntry(i + 1, e, isMe), i, ko);
                }

                if (_lbScrollRect != null) _lbScrollRect.enabled = true;
                bool showSb = totalCount > 8;
                float rightInset = showSb ? -22f : -8f;
                if (_lbScrollAreaRt != null) _lbScrollAreaRt.offsetMax = new Vector2(rightInset, -40f);
                if (_lbHeaderColsRt != null) _lbHeaderColsRt.offsetMax = new Vector2(rightInset, 0f);
                if (_lbScrollbarRt != null) _lbScrollbarRt.gameObject.SetActive(showSb);
                if (_lbJumpToMeBtn != null) _lbJumpToMeBtn.gameObject.SetActive(showSb && _lbFullMyRankIndex >= 8);
            }

            for (int i = renderedRows; i < _lbRows.Count; i++)
            {
                _lbRows[i].Root.SetActive(false);
            }

            if (_lbEmptyListText != null)
            {
                _lbEmptyListText.gameObject.SetActive(renderedRows == 0);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_lbListContent);

            if (_lbFooterSummaryText != null)
            {
                if (myRank > 0)
                {
                    _lbFooterSummaryText.color = new Color(0.64f, 0.36f, 0.04f, 1f);
                    _lbFooterSummaryText.text = ko
                        ? $"★ {totalCount}명 중 #{myRank}위로 등록되었습니다! 다시 도전해 기록을 경신하세요!"
                        : $"★ REGISTERED RANK #{myRank} OF {totalCount}!  PRESS PLAY GAME TO BEAT IT!";
                }
                else
                {
                    _lbFooterSummaryText.color = InkMuted;
                    _lbFooterSummaryText.text = _lbFullListMode
                        ? (ko ? $"전체 {totalCount}명 순위 · 드래그/휠로 스크롤하세요" : $"FULL RANKINGS ({totalCount} PLAYERS) · DRAG OR SCROLL")
                        : (ko ? $"상위 1~3위 고정 · 총 {totalCount}명 중 핵심 순위 요약" : $"TOP 3 PINNED · SHOWING SUMMARY OF {totalCount}");
                }
            }
        }

        private void ApplyDisplayRow(LeaderboardRowView row, LeaderboardDisplayRow item, int visualIndex, bool ko)
        {
            var rt = row.Root.GetComponent<RectTransform>();
            if (item.IsEllipsis)
            {
                row.ColumnsGroup.SetActive(false);
                row.EllipsisGroup.SetActive(true);
                row.Bg.color = new Color(0.957f, 0.937f, 0.898f, 1f);
                if (row.LayoutElem != null)
                {
                    row.LayoutElem.preferredHeight = 42f;
                    row.LayoutElem.minHeight = 42f;
                }
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, 42f);
                row.EllipsisText.text = ko
                    ? $"· · ·   {item.SkippedCount}명 생략   · · ·"
                    : $"· · ·   {item.SkippedCount} RANKS SKIPPED   · · ·";
                return;
            }

            row.ColumnsGroup.SetActive(true);
            row.EllipsisGroup.SetActive(false);
            if (row.LayoutElem != null)
            {
                row.LayoutElem.preferredHeight = 54f;
                row.LayoutElem.minHeight = 54f;
            }
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, 54f);

            int rankNum = item.Rank;
            LeaderboardEntry e = item.Entry;
            bool isMe = item.IsHighlighted;

            Color rowBg = (visualIndex % 2 == 0) ? Color.white : TableRowAlt;
            Color rankPillCol = PillFill;
            if (rankNum == 1)
            {
                rowBg = new Color(0.996f, 0.969f, 0.867f, 1f);
                rankPillCol = new Color(0.804f, 0.569f, 0.114f, 1f);
            }
            else if (rankNum == 2)
            {
                rowBg = new Color(0.945f, 0.961f, 0.965f, 1f);
                rankPillCol = new Color(0.435f, 0.506f, 0.514f, 1f);
            }
            else if (rankNum == 3)
            {
                rowBg = new Color(0.988f, 0.949f, 0.910f, 1f);
                rankPillCol = new Color(0.678f, 0.396f, 0.165f, 1f);
            }

            row.Bg.color = isMe ? new Color(0.996f, 0.933f, 0.725f, 1f) : rowBg;
            row.RankText.text = rankNum == 1 ? (ko ? "★ 1" : "★ 1") : $"#{rankNum}";
            row.RankPill.color = isMe ? new Color(0.855f, 0.518f, 0.086f, 1f) : rankPillCol;

            row.PlayerText.text = isMe
                ? (ko ? $"★ {e.nickname}  (내 기록)" : $"★ {e.nickname}  (YOU)")
                : e.nickname;
            row.PlayerText.color = isMe ? new Color(0.60f, 0.32f, 0.02f, 1f) : InkDark;
            row.WaveText.text = $"W{e.clearedWave}  <color=#DC4848>♥</color>{e.remainingLives}";

            string rawBadge = string.IsNullOrEmpty(e.modeBadge) ? "DEFENSE" : e.modeBadge;
            row.BadgeText.text = GameLocalization.GetModeBadgeLabel(rawBadge);
            row.BadgePill.color = GetModeBadgeColor(rawBadge);
            row.ScoreText.text = e.score.ToString("N0");
        }

        private static Color GetModeBadgeColor(string badge)
        {
            switch (badge)
            {
                case "APEX MASTER": return AccentAmethyst;
                case "APEX": return new Color(0.847f, 0.420f, 0.125f, 1f);
                case "CLEAR": return AccentEmerald;
                case "ENDLESS": return new Color(0.055f, 0.545f, 0.608f, 1f);
                default: return AccentTeal;
            }
        }

        private void BuildResultOverlay()
        {
            RectTransform bg = CreatePanel("ResultOverlay", transform, _fallbackFlat, new Color(0.031f, 0.059f, 0.055f, 0.80f));
            StretchFull(bg);
            _resultOverlay = bg.gameObject;

            RectTransform card = CreateFramedPanel("ResultCard", bg, CreamBorder, CreamFill, 4f, false, out _);
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = new Vector2(0f, 28f);
            card.sizeDelta = new Vector2(880f, 524f);
            _resultCardRt = card;
            _resultCg = card.gameObject.AddComponent<CanvasGroup>();

            _resultTitleText = CreateTmpLabel("ResultTitle", card, "VICTORY!", 46f, TextAlignmentOptions.Midline, Color.white, _displayFont, null);
            _resultTitleText.rectTransform.anchorMin = new Vector2(0f, 0.72f);
            _resultTitleText.rectTransform.anchorMax = new Vector2(1f, 0.93f);
            _resultTitleText.rectTransform.offsetMin = Vector2.zero;
            _resultTitleText.rectTransform.offsetMax = Vector2.zero;

            _resultDescText = CreateTmpLabel("ResultDesc", card, string.Empty, 17f, TextAlignmentOptions.Midline, InkMuted, _uiSemiFont, null);
            _resultDescText.rectTransform.anchorMin = new Vector2(0.04f, 0.58f);
            _resultDescText.rectTransform.anchorMax = new Vector2(0.96f, 0.71f);
            _resultDescText.rectTransform.offsetMin = Vector2.zero;
            _resultDescText.rectTransform.offsetMax = Vector2.zero;

            RectTransform statsPill = CreateFramedPanel("RunStatsPill", card, TableBorder, TableFill, 1.5f, true, out UnityEngine.UI.Image statsFill);
            statsPill.anchorMin = new Vector2(0.06f, 0.44f);
            statsPill.anchorMax = new Vector2(0.94f, 0.56f);
            statsPill.offsetMin = Vector2.zero;
            statsPill.offsetMax = Vector2.zero;
            statsPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            statsFill.raycastTarget = false;
            _resultStatsText = CreateTmpLabel("RunStatsText", statsPill, "SCORE 0", 17f, TextAlignmentOptions.Midline, InkDark, _uiBoldFont, null);
            _resultStatsText.richText = true;
            StretchFull(_resultStatsText.rectTransform);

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
            _submitScoreBtn = CreateArcadeButton("RegisterBtn", regRt, "REGISTER RANK", 20f, AccentTeal, 300f, 60f,
                HandleSubmitScoreClicked, false, out _submitScoreBtnFace, out _submitScoreBtnText);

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

            UnityEngine.UI.Button endlessBtn = CreateArcadeButton("EndlessBtn", rowRt, "CHALLENGE +10W →", 19f, AccentEmerald, 306f, 72f, () =>
            {
                if (gameManager == null) return;
                if (!gameManager.IsChallengeMode && !gameManager.IsEndless && gameManager.CurrentWave <= WaveDatabase.TotalCampaignWaves)
                    gameManager.StartChallenge10Waves();
                else
                    gameManager.ContinueEndlessMode();
            }, false, out _endlessBtnFace, out _endlessBtnText);
            _endlessBtnObj = endlessBtn.gameObject;

            CreateArcadeButton("LeaderboardBtn", rowRt, "LEADERBOARD", 19f, PillFill, 230f, 72f, () =>
            {
                gameManager?.ReturnToLeaderboardTitle();
            }, false, out _, out _resultLeaderboardBtnText);

            CreateArcadeButton("PlayAgainBtn", rowRt, "PLAY AGAIN", 21f, AccentEmerald, 220f, 72f,
                () => gameManager?.StartNewGame(), true, out _resultPlayAgainBtnFace, out _resultPlayAgainBtnText);
        }

        private void BuildHelpOverlay()
        {
            RectTransform bg = CreatePanel("HelpOverlay", transform, _fallbackFlat, new Color(0.025f, 0.050f, 0.046f, 0.78f));
            StretchFull(bg);
            var backdropBtn = bg.gameObject.AddComponent<UnityEngine.UI.Button>();
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(HideHelpOverlay);
            _helpOverlay = bg.gameObject;

            var cardRootGo = new GameObject("HelpCard", typeof(RectTransform), typeof(CanvasGroup));
            cardRootGo.transform.SetParent(bg, false);
            var cardRoot = cardRootGo.GetComponent<RectTransform>();
            cardRoot.anchorMin = new Vector2(0.5f, 0.5f);
            cardRoot.anchorMax = new Vector2(0.5f, 0.5f);
            cardRoot.sizeDelta = new Vector2(1140f, 680f);
            _helpCardRt = cardRoot;
            _helpCg = cardRootGo.GetComponent<CanvasGroup>();

            RectTransform cardShadow = CreatePanel("CardShadow", cardRoot, _cleanRounded, new Color(0.015f, 0.035f, 0.030f, 0.52f));
            cardShadow.anchorMin = Vector2.zero;
            cardShadow.anchorMax = Vector2.one;
            cardShadow.offsetMin = new Vector2(8f, -10f);
            cardShadow.offsetMax = new Vector2(8f, -10f);
            cardShadow.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            RectTransform card = CreateFramedPanel("HelpCardPanel", cardRoot, CreamBorder, CreamFill, 4f, false, out _);
            StretchFull(card);
            card.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            // Header Strip
            RectTransform header = CreatePanel("HelpHeader", card, _fallbackFlat, DockFill);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.offsetMin = new Vector2(4f, -78f);
            header.offsetMax = new Vector2(-4f, -4f);
            header.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            _helpKickerText = CreateTmpLabel("Kicker", header, "GAME GUIDE", 12f, TextAlignmentOptions.MidlineLeft, new Color(0.847f, 0.710f, 0.412f, 1f), _uiBoldFont, null);
            _helpKickerText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _helpKickerText.rectTransform.anchorMax = new Vector2(0.7f, 1f);
            _helpKickerText.rectTransform.offsetMin = new Vector2(24f, -26f);
            _helpKickerText.rectTransform.offsetMax = new Vector2(0f, -8f);

            _helpTitleText = CreateTmpLabel("Title", header, "게임 도움말", 28f, TextAlignmentOptions.MidlineLeft, AccentGold, _displayFont, null);
            _helpTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _helpTitleText.rectTransform.anchorMax = new Vector2(0.75f, 1f);
            _helpTitleText.rectTransform.offsetMin = new Vector2(24f, -66f);
            _helpTitleText.rectTransform.offsetMax = new Vector2(0f, -26f);

            UnityEngine.UI.Button closeTopBtn = CreateArcadeButton("CloseTopBtn", header, "✕ 닫기", 14f, PillFill, 104f, 40f,
                HideHelpOverlay, false, out _, out _helpCloseTopText);
            var closeTopRt = closeTopBtn.GetComponent<RectTransform>();
            closeTopRt.anchorMin = new Vector2(1f, 0.5f);
            closeTopRt.anchorMax = new Vector2(1f, 0.5f);
            closeTopRt.pivot = new Vector2(1f, 0.5f);
            closeTopRt.anchoredPosition = new Vector2(-20f, 0f);

            // Left Column: Core Controls & Rules (x=24..560)
            var leftColGo = new GameObject("LeftColumn", typeof(RectTransform), typeof(VerticalLayoutGroup));
            leftColGo.transform.SetParent(card, false);
            var leftColRt = leftColGo.GetComponent<RectTransform>();
            leftColRt.anchorMin = new Vector2(0f, 0f);
            leftColRt.anchorMax = new Vector2(0f, 1f);
            leftColRt.offsetMin = new Vector2(24f, 80f);
            leftColRt.offsetMax = new Vector2(560f, -88f);
            var leftVlg = leftColGo.GetComponent<VerticalLayoutGroup>();
            leftVlg.spacing = 10f;
            leftVlg.childControlWidth = true;
            leftVlg.childControlHeight = false;
            leftVlg.childForceExpandWidth = true;
            leftVlg.childForceExpandHeight = false;

            _helpLeftHeadingText = CreateTmpLabel("LeftHeading", leftColRt, "조작 & 핵심 규칙", 14f, TextAlignmentOptions.MidlineLeft, InkMuted, _uiBoldFont, null);
            SetLayoutSize(_helpLeftHeadingText.gameObject, 536f, 24f);

            Color[] badgeCols = { AccentCaramelBtn, new Color(0.745f, 0.490f, 0.086f, 1f), AccentTeal, AccentEmerald };
            for (int i = 0; i < 4; i++)
            {
                RectTransform acCard = CreateFramedPanel($"ActionGuide_{i}", leftColRt, TableBorder, TableFill, 1.5f, false, out UnityEngine.UI.Image acFill);
                SetLayoutSize(acCard.gameObject, 536f, 112f);
                acCard.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                acFill.raycastTarget = false;

                RectTransform badge = CreatePanel("Badge", acCard, _cleanCapsule, badgeCols[i]);
                badge.anchorMin = new Vector2(0f, 1f);
                badge.anchorMax = new Vector2(0f, 1f);
                badge.pivot = new Vector2(0f, 1f);
                badge.anchoredPosition = new Vector2(14f, -12f);
                badge.sizeDelta = new Vector2(104f, 24f);
                badge.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                _helpActionBadges[i] = CreateTmpLabel("BadgeText", badge, "ACTION", 11.5f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, null);
                StretchFull(_helpActionBadges[i].rectTransform);

                _helpActionTitles[i] = CreateTmpLabel("Title", acCard, "Title", 16.5f, TextAlignmentOptions.MidlineLeft, InkDark, _uiBoldFont, null);
                _helpActionTitles[i].rectTransform.anchorMin = new Vector2(0f, 1f);
                _helpActionTitles[i].rectTransform.anchorMax = new Vector2(1f, 1f);
                _helpActionTitles[i].rectTransform.offsetMin = new Vector2(128f, -38f);
                _helpActionTitles[i].rectTransform.offsetMax = new Vector2(-14f, -10f);

                _helpActionDescs[i] = CreateTmpLabel("Desc", acCard, "Description", 13.5f, TextAlignmentOptions.TopLeft, InkMuted, _uiSemiFont, null);
                _helpActionDescs[i].textWrappingMode = TextWrappingModes.Normal;
                _helpActionDescs[i].lineSpacing = 3f;
                _helpActionDescs[i].rectTransform.anchorMin = new Vector2(0f, 0f);
                _helpActionDescs[i].rectTransform.anchorMax = new Vector2(1f, 1f);
                _helpActionDescs[i].rectTransform.offsetMin = new Vector2(14f, 10f);
                _helpActionDescs[i].rectTransform.offsetMax = new Vector2(-14f, -44f);
            }

            // Right Column: 5 Dice & Wave Tips (x=580..1116)
            var rightColGo = new GameObject("RightColumn", typeof(RectTransform), typeof(VerticalLayoutGroup));
            rightColGo.transform.SetParent(card, false);
            var rightColRt = rightColGo.GetComponent<RectTransform>();
            rightColRt.anchorMin = new Vector2(0f, 0f);
            rightColRt.anchorMax = new Vector2(1f, 1f);
            rightColRt.offsetMin = new Vector2(580f, 80f);
            rightColRt.offsetMax = new Vector2(-24f, -88f);
            var rightVlg = rightColGo.GetComponent<VerticalLayoutGroup>();
            rightVlg.spacing = 7f;
            rightVlg.childControlWidth = true;
            rightVlg.childControlHeight = false;
            rightVlg.childForceExpandWidth = true;
            rightVlg.childForceExpandHeight = false;

            _helpRightHeadingText = CreateTmpLabel("RightHeading", rightColRt, "타워 5종 & ★3·5·7 스킬", 14f, TextAlignmentOptions.MidlineLeft, InkMuted, _uiBoldFont, null);
            SetLayoutSize(_helpRightHeadingText.gameObject, 536f, 24f);

            for (int i = 0; i < 5; i++)
            {
                TowerType tType = (TowerType)i;
                Color accent = GameSpriteCatalog.GetTowerAccentColor(tType);
                Color roleChipCol = Color.Lerp(accent, new Color(0.06f, 0.11f, 0.10f, 1f), 0.30f);

                RectTransform dCard = CreateFramedPanel($"DiceGuide_{tType}", rightColRt, TableBorder, TableRowAlt, 1.5f, false, out UnityEngine.UI.Image dFill);
                SetLayoutSize(dCard.gameObject, 536f, 64f);
                dCard.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                dFill.raycastTarget = false;

                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                iconGo.transform.SetParent(dCard, false);
                var iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0.5f);
                iconRt.anchoredPosition = new Vector2(12f, 0f);
                iconRt.sizeDelta = new Vector2(44f, 44f);
                var iconImg = iconGo.GetComponent<UnityEngine.UI.Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                if (_catalog != null) iconImg.sprite = _catalog.GetTowerSprite(tType);

                _helpDiceNames[i] = CreateTmpLabel("DiceName", dCard, tType.ToString(), 15.5f, TextAlignmentOptions.MidlineLeft, InkDark, _uiBoldFont, null);
                _helpDiceNames[i].rectTransform.anchorMin = new Vector2(0f, 1f);
                _helpDiceNames[i].rectTransform.anchorMax = new Vector2(1f, 1f);
                _helpDiceNames[i].rectTransform.offsetMin = new Vector2(68f, -32f);
                _helpDiceNames[i].rectTransform.offsetMax = new Vector2(-116f, -6f);

                RectTransform roleBadge = CreatePanel("RoleChip", dCard, _cleanCapsule, roleChipCol);
                roleBadge.anchorMin = new Vector2(1f, 1f);
                roleBadge.anchorMax = new Vector2(1f, 1f);
                roleBadge.pivot = new Vector2(1f, 1f);
                roleBadge.anchoredPosition = new Vector2(-12f, -8f);
                roleBadge.sizeDelta = new Vector2(96f, 22f);
                roleBadge.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                _helpDiceRoles[i] = CreateTmpLabel("RoleText", roleBadge, "ROLE", 11f, TextAlignmentOptions.Midline, Color.white, _uiBoldFont, null);
                StretchFull(_helpDiceRoles[i].rectTransform);

                _helpDiceDescs[i] = CreateTmpLabel("DiceDesc", dCard, "Role summary", 13f, TextAlignmentOptions.MidlineLeft, InkMuted, _uiSemiFont, null);
                _helpDiceDescs[i].enableAutoSizing = true;
                _helpDiceDescs[i].fontSizeMin = 10.5f;
                _helpDiceDescs[i].fontSizeMax = 13f;
                _helpDiceDescs[i].rectTransform.anchorMin = new Vector2(0f, 0f);
                _helpDiceDescs[i].rectTransform.anchorMax = new Vector2(1f, 1f);
                _helpDiceDescs[i].rectTransform.offsetMin = new Vector2(68f, 6f);
                _helpDiceDescs[i].rectTransform.offsetMax = new Vector2(-12f, -32f);
            }

            RectTransform tipsBox = CreateFramedPanel("StrategyTipsBox", rightColRt, DockBorder, DockFill, 2f, false, out UnityEngine.UI.Image tipsFill);
            SetLayoutSize(tipsBox.gameObject, 536f, 114f);
            tipsBox.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            tipsFill.raycastTarget = false;

            _helpTipsTitleText = CreateTmpLabel("TipsTitle", tipsBox, "웨이브 & 완벽 방어 팁", 15f, TextAlignmentOptions.MidlineLeft, AccentGold, _uiBoldFont, null);
            _helpTipsTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _helpTipsTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _helpTipsTitleText.rectTransform.offsetMin = new Vector2(16f, -34f);
            _helpTipsTitleText.rectTransform.offsetMax = new Vector2(-16f, -10f);

            _helpTipsDescText = CreateTmpLabel("TipsDesc", tipsBox, "Wave tips", 12.5f, TextAlignmentOptions.TopLeft, new Color(0.86f, 0.92f, 0.90f, 1f), _uiSemiFont, null);
            _helpTipsDescText.textWrappingMode = TextWrappingModes.Normal;
            _helpTipsDescText.lineSpacing = 2f;
            _helpTipsDescText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _helpTipsDescText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _helpTipsDescText.rectTransform.offsetMin = new Vector2(16f, 10f);
            _helpTipsDescText.rectTransform.offsetMax = new Vector2(-16f, -36f);

            // Footer Bar
            RectTransform footDiv = CreatePanel("FooterDivider", card, _fallbackFlat, TableBorder);
            footDiv.anchorMin = new Vector2(0f, 0f);
            footDiv.anchorMax = new Vector2(1f, 0f);
            footDiv.offsetMin = new Vector2(24f, 73f);
            footDiv.offsetMax = new Vector2(-24f, 74f);
            footDiv.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            var footRow = new GameObject("HelpFooter", typeof(RectTransform));
            footRow.transform.SetParent(card, false);
            var footRt = footRow.GetComponent<RectTransform>();
            footRt.anchorMin = new Vector2(0f, 0f);
            footRt.anchorMax = new Vector2(1f, 0f);
            footRt.offsetMin = new Vector2(24f, 14f);
            footRt.offsetMax = new Vector2(-24f, 68f);

            _helpFooterTipText = CreateTmpLabel("FooterTip", footRt, "Tip", 13.5f, TextAlignmentOptions.MidlineLeft, InkMuted, _uiSemiFont, null);
            _helpFooterTipText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _helpFooterTipText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _helpFooterTipText.rectTransform.offsetMin = Vector2.zero;
            _helpFooterTipText.rectTransform.offsetMax = new Vector2(-190f, 0f);

            UnityEngine.UI.Button closeBotBtn = CreateArcadeButton("CloseBottomBtn", footRt, "확인", 17f, AccentEmerald, 172f, 44f,
                HideHelpOverlay, false, out _, out _helpCloseBottomText);
            var closeBotRt = closeBotBtn.GetComponent<RectTransform>();
            closeBotRt.anchorMin = new Vector2(1f, 0.5f);
            closeBotRt.anchorMax = new Vector2(1f, 0.5f);
            closeBotRt.pivot = new Vector2(1f, 0.5f);
            closeBotRt.anchoredPosition = Vector2.zero;

            _helpOverlay.SetActive(false);
        }

        private void ApplyHelpLocalizedTexts(bool ko)
        {
            if (_helpOverlay == null) return;

            if (_helpKickerText != null) _helpKickerText.text = ko ? "게임 가이드" : "GAME GUIDE";
            if (_helpTitleText != null) _helpTitleText.text = ko ? "Merge Defence 도움말" : "MERGE DEFENCE GUIDE";
            if (_helpCloseTopText != null) _helpCloseTopText.text = ko ? "✕ 닫기" : "✕ CLOSE";
            if (_helpCloseBottomText != null) _helpCloseBottomText.text = ko ? "확인" : "GOT IT!";
            if (_helpLeftHeadingText != null) _helpLeftHeadingText.text = ko ? "조작 & 핵심 규칙" : "CONTROLS & CORE RULES";
            if (_helpRightHeadingText != null) _helpRightHeadingText.text = ko ? "타워 5종 & ★3·5·7 스킬" : "5 TOWERS & ★3/5/7 SKILLS";

            string[] badgesKo = { "소환 · 합성", "★ 명당 버프", "준비 · 출격", "강화 · 타깃" };
            string[] badgesEn = { "ROLL & MERGE", "★ PRIME", "PREP & WAVE", "UPGRADE" };

            string[] titlesKo =
            {
                "타워 소환 & 합성",
                "황금 ★명당 & 명당 셔플",
                "웨이브 간 자리 이동 (2회) & 시작",
                "하단 타워 강화 & 공격 대상"
            };
            string[] titlesEn =
            {
                "Summon & Merge Towers",
                "Golden ★Prime Slots & Reroll",
                "2 Prep Moves Per Wave & Launch",
                "Tower Power-Ups & Targeting"
            };

            string[] descsKo =
            {
                "빈 칸에 1성 타워를 무작위 소환합니다(1초간 꾹 누르면 0.1초마다 연속 소환!). 같은 종류·별 개수를 드래그해 합성하거나 [자동 합성]으로 ★3 아래(★1·★2)를 한 번에 합치세요! ★3/5/7 스킬 해금, 조커는 같은 별 복제!",
                "황금 ★명당 위의 타워는 공격력 +15%, 공속 +15%, 사거리 +10%를 받습니다! 시작 시 1곳, 10웨이브마다 +1곳씩 추가되며 [명당 셔플]로 위치를 다시 뽑을 수 있습니다.",
                "웨이브를 클리어할 때마다 준비 단계가 열리고 자리 이동 2회가 충전됩니다. [W# 시작]을 누르면 배치가 잠기고 전투가 시작됩니다. (W1은 타워 소환 전용)",
                "하단 카드 클릭 시 해당 타워 전체를 LV.10 MAX까지 강화합니다(W2 해금). 보드 타워 클릭 시 선두 · 최강 · 근접 공격 대상을 바꿀 수 있습니다."
            };
            string[] descsEn =
            {
                "Summon a random 1-Pip tower onto an open slot (hold [SUMMON] for 1s to rapid-summon every 0.1s!). Drag matching type & star towers to merge up to ★7, or use [AUTO MERGE] to merge ★1–2 pairs below ★3! Skills unlock at ★3/5/7.",
                "Towers on golden ★Prime slots gain +15% DMG, +15% Attack Speed, and +10% Range! Start with 1 Prime slot, +1 every 10 waves. Use [PRIME ROLL] in Prep to reroll positions.",
                "Clearing a wave grants 2 Prep moves to swap towers onto ★Prime slots or clear paths. Press [START W#] to lock the board and fight. (Wave 1 is summon-only)",
                "Click a bottom tower card (unlocks W2) to upgrade all towers of that type up to LV.10 MAX. Tap any placed tower to switch targeting: First (exit), Strong (Boss/HP), or Close."
            };

            for (int i = 0; i < 4; i++)
            {
                if (_helpActionBadges[i] != null) _helpActionBadges[i].text = ko ? badgesKo[i] : badgesEn[i];
                if (_helpActionTitles[i] != null) _helpActionTitles[i].text = ko ? titlesKo[i] : titlesEn[i];
                if (_helpActionDescs[i] != null) _helpActionDescs[i].text = ko ? descsKo[i] : descsEn[i];
            }

            string[] diceDescsKo =
            {
                "★3 연속 사격 · ★5 관통 저격(처형) · ★7 팬텀 일제사격 — 단일 집중 딜러",
                "★3 집속 폭격 · ★5 장갑 파쇄(받는 피해↑) · ★7 오메가 핵폭발 — 범위 폭발 · 장갑 파괴",
                "★3 서리 파동 · ★5 절대 영도(받는 피해↑) · ★7 빙하기 종말 — 적 감속 · 동결 제어",
                "★3 갈래 전격 · ★5 과충전 쇄도 · ★7 천벌 낙뢰 — 다수 연쇄 · 공속 버프",
                "같은 별 타워 복제 · ★3 행운 코인 · ★5 와일드 룰렛 · ★7 그랜드 잭팟 (SP·공속 버프)"
            };
            string[] diceDescsEn =
            {
                "★3 Triple Volley · ★5 Piercing Snipe · ★7 Phantom Barrage — Single-target assassin",
                "★3 Cluster Bombs · ★5 Armor Shatter · ★7 Omega Nuke — AoE & Armor Break",
                "★3 Frost Nova · ★5 Absolute Zero · ★7 Glacial Apocalypse — Cryo CC & Brittle",
                "★3 Forked Arc · ★5 Overcharge Surge · ★7 Skyfall Tempest — Chain bolts & SPD aura",
                "Copy on merge · ★3 Lucky Coin · ★5 Wild Roulette · ★7 Grand Jackpot (SP + Aura)"
            };

            for (int i = 0; i < 5; i++)
            {
                TowerType t = (TowerType)i;
                if (_helpDiceNames[i] != null) _helpDiceNames[i].text = GameLocalization.GetTowerTitle(t);
                if (_helpDiceRoles[i] != null) _helpDiceRoles[i].text = GameLocalization.GetTowerRoleTag(t);
                if (_helpDiceDescs[i] != null) _helpDiceDescs[i].text = ko ? diceDescsKo[i] : diceDescsEn[i];
            }

            if (_helpTipsTitleText != null) _helpTipsTitleText.text = ko ? "웨이브 & 완벽 방어 공략 팁" : "WAVES & PERFECT DEFENSE TIPS";
            if (_helpTipsDescText != null)
            {
                _helpTipsDescText.text = ko
                    ? "• 매 5웨이브마다 보스가 등장하며, 10웨이브 클리어마다 황금 ★명당이 1곳 추가됩니다.\n• 라이프 손실 없이 막으면 ★완벽 방어 보너스 & 연속 방어 기록이 쌓입니다.\n• W50 캠페인 클리어 후 극한 [도전 +10W (W51–60)] 및 무한 랭킹에 도전하세요!"
                    : "• A Boss arrives every 5 waves; clearing every 10th wave adds +1 golden ★Prime slot.\n• Clear waves with 0 leaks to build ★Perfect Defense streaks!\n• Beat Wave 50 to unlock extreme [CHALLENGE +10W] & Endless rankings.";
            }
            if (_helpFooterTipText != null)
            {
                _helpFooterTipText.text = ko
                    ? "팁: 하단 각 타워 카드의 (?) 버튼이나 길게 누르기로 상세 수치와 쿨다운을 볼 수 있습니다."
                    : "Tip: Tap (?) or long-press any tower card in the dock for exact LV stats & skill cooldowns.";
            }
        }

        private TMP_InputField CreateNicknameInput(RectTransform parent, float w, float h)
        {
            RectTransform box = CreateFramedPanel("NicknameInput", parent, TableBorder, Color.white, 2f, false, out UnityEngine.UI.Image fillImg);
            SetLayoutSize(box.gameObject, w, h);
            fillImg.raycastTarget = false;

            var viewportGo = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            viewportGo.transform.SetParent(box, false);
            var vpRt = viewportGo.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(16f, 6f);
            vpRt.offsetMax = new Vector2(-16f, -6f);

            _nicknamePlaceholderText = CreateTmpLabel("Placeholder", vpRt, "ENTER NICKNAME (2-12)...", 18f, TextAlignmentOptions.MidlineLeft, SlateMuted, _uiSemiFont, null);
            _nicknamePlaceholderText.richText = false;
            StretchFull(_nicknamePlaceholderText.rectTransform);

            TextMeshProUGUI textComp = CreateTmpLabel("Text", vpRt, string.Empty, 20f, TextAlignmentOptions.MidlineLeft, InkDark, _uiBoldFont, null);
            textComp.richText = false;
            StretchFull(textComp.rectTransform);

            var input = box.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = vpRt;
            input.placeholder = _nicknamePlaceholderText;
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
            bool stayOnVictory = win;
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
                    string modeTxt = GameLocalization.L(wasOnline ? "시트" : "로컬", wasOnline ? "SHEETS" : "LOCAL");
                    int safeRank = Mathf.Max(1, rank);
                    _lastSubmittedRank = safeRank;
                    _lastSubmitWasOnline = wasOnline;
                    if (stayOnVictory)
                    {
                        ShowToast(
                            GameLocalization.L(
                                $"#{safeRank}위 등록 완료 ({modeTxt})! 지금 바로 이어서 도전할 수 있습니다.",
                                $"RANK #{safeRank} SAVED ({modeTxt})! Ready to continue!"),
                            AccentGold);
                        Refresh();
                    }
                    else
                    {
                        ShowToast(
                            GameLocalization.L($"#{safeRank}위 등록 완료 ({modeTxt})!", $"RANK #{safeRank} REGISTERED ({modeTxt})!"),
                            AccentGold);
                        gameManager?.ReturnToLeaderboardTitle();
                    }
                });
        }

        private bool CanSummonNow()
        {
            return gameManager != null
                && gameManager.Board != null
                && gameManager.Economy != null
                && (gameManager.Phase == GamePhase.Prep || gameManager.Phase == GamePhase.Combat)
                && gameManager.Board.HasEmptySlot
                && gameManager.Economy.Sp >= gameManager.Economy.GetSummonCost();
        }

        public void SetSummonHoldVisual(float progress, bool isRepeating)
        {
            if (_summonHoldFillRt == null || _summonHoldFillImg == null) return;
            float clamped = Mathf.Clamp01(progress);
            if (clamped <= 0.001f)
            {
                if (_summonHoldFillRt.gameObject.activeSelf)
                {
                    _summonHoldFillRt.gameObject.SetActive(false);
                }
                _summonHoldFillRt.anchorMax = new Vector2(0f, 1f);
                return;
            }

            if (!_summonHoldFillRt.gameObject.activeSelf)
            {
                _summonHoldFillRt.gameObject.SetActive(true);
            }
            _summonHoldFillRt.anchorMax = new Vector2(clamped, 1f);
            _summonHoldFillImg.color = isRepeating
                ? new Color(0.66f, 0.70f, 0.72f, 0.58f)
                : new Color(0.54f, 0.57f, 0.60f, 0.52f);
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
            Action<bool> onHover = null,
            Action onLongPress = null)
        {
            RectTransform rootRt = CreatePanel(objName, parent, _cleanRounded, DarkenLip(bgColor));
            SetLayoutSize(rootRt.gameObject, w, h);

            var juice = rootRt.gameObject.AddComponent<CasualButtonJuice>();
            juice.Configure(onHover, onLongPress);
            var btn = rootRt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.onClick.AddListener(() =>
            {
                if (juice.ConsumeSuppressedClick()) return;
                onClick?.Invoke();
            });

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
                labelTxt = CreateTmpLabel("Label", faceRt, label, fontSize, TextAlignmentOptions.Midline, Color.white, font, null);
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
