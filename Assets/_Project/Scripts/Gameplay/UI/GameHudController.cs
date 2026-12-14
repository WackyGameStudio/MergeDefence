using System;
using MergeDefence.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MergeDefence.Gameplay.UI
{
    public sealed class GameHudController : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;

        private AudioManager _audioManager;
        private BalloonManager _balloonManager;
        private DragInputController _dragController;
        private FloatingTextManager _floatingTexts;

        private Font _font;
        private Sprite _roundedSprite;
        private Sprite _flatSprite;
        private bool _built;

        // Top Bar
        private Text _waveText;
        private Image _phaseBadgeBg;
        private Text _phaseBadgeText;
        private Text _livesText;
        private Text _spText;
        private Text _relocateText;
        private Image _muteBtnBg;
        private Text _muteBtnText;
        private Image _speedBtnBg;
        private Text _speedBtnText;

        // Boss HP Bar
        private GameObject _bossBarObj;
        private Image _bossFillImg;
        private Text _bossLabelText;

        // Tower Targeting Inspector Bar
        private GameObject _inspectorObj;
        private Image _inspectorIcon;
        private Text _inspectorInfoText;
        private readonly Image[] _targetModeBgs = new Image[3];

        // Bottom Bar
        private readonly Button[] _powerBtns = new Button[5];
        private readonly Image[] _powerBtnBgs = new Image[5];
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

        // Toast
        private GameObject _toastObj;
        private Text _toastText;
        private RectTransform _toastRect;
        private float _toastTimer;

        // Overlays
        private GameObject _titleOverlay;
        private GameObject _resultOverlay;
        private Text _resultTitleText;
        private Text _resultDescText;
        private GameObject _endlessBtnObj;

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
            }
            if (_dragController != null)
            {
                _dragController.OnInspectedSlotChanged += HandleInspectedChanged;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (gameManager != null)
            {
                gameManager.OnStateChanged -= Refresh;
                gameManager.OnToast -= ShowToast;
            }
            if (_dragController != null)
            {
                _dragController.OnInspectedSlotChanged -= HandleInspectedChanged;
            }
        }

        private void Update()
        {
            if (_toastTimer > 0f && _toastObj != null)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f)
                {
                    _toastObj.SetActive(false);
                }
            }

            UpdateBossBar();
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

        public void Refresh()
        {
            EnsureBuilt();
            ResolveDependencies();
            if (gameManager == null || gameManager.Economy == null) return;

            EconomyState eco = gameManager.Economy;
            GamePhase phase = gameManager.Phase;

            // Overlays
            _titleOverlay.SetActive(phase == GamePhase.Title);
            bool isResult = phase == GamePhase.Victory || phase == GamePhase.GameOver;
            _resultOverlay.SetActive(isResult);

            if (isResult)
            {
                bool win = phase == GamePhase.Victory;
                _resultTitleText.text = win ? "VICTORY!" : "GAME OVER";
                _resultTitleText.color = win ? new Color(0.22f, 0.88f, 0.45f, 1f) : new Color(0.95f, 0.30f, 0.30f, 1f);
                _resultDescText.text = win
                    ? "ALL 20 WAVES CLEARED! CONTINUE IN ENDLESS?"
                    : $"DEFENSE FALLEN AT WAVE {gameManager.CurrentWave}";
                _endlessBtnObj.SetActive(win);
            }

            // Top stats
            string waveCap = gameManager.IsEndless ? "INF" : WaveDatabase.TotalCampaignWaves.ToString();
            _waveText.text = $"WAVE {gameManager.CurrentWave} / {waveCap}";
            _livesText.text = $"HP {eco.Lives}";
            _spText.text = $"SP {eco.Sp}";

            bool isBoss = WaveDatabase.GetWave(gameManager.CurrentWave).IsBossWave;
            if (phase == GamePhase.Prep)
            {
                _phaseBadgeText.text = "PREP PHASE";
                _phaseBadgeBg.color = new Color(0.12f, 0.56f, 0.88f, 1f);
            }
            else if (phase == GamePhase.Combat)
            {
                _phaseBadgeText.text = isBoss ? "BOSS WAVE!" : "COMBAT";
                _phaseBadgeBg.color = isBoss ? new Color(0.86f, 0.20f, 0.24f, 1f) : new Color(0.92f, 0.52f, 0.12f, 1f);
            }
            else
            {
                _phaseBadgeText.text = phase.ToString().ToUpper();
                _phaseBadgeBg.color = new Color(0.28f, 0.33f, 0.41f, 1f);
            }

            if (phase == GamePhase.Prep)
            {
                int relocCost = eco.GetNextRelocateCost();
                _relocateText.text = relocCost == 0 ? "MOVE: FREE (1)" : $"MOVE: {relocCost} SP";
                _relocateText.color = relocCost == 0 ? new Color(0.45f, 0.94f, 0.65f, 1f) : new Color(0.55f, 0.85f, 1f, 1f);
            }
            else
            {
                _relocateText.text = "MOVE LOCKED";
                _relocateText.color = new Color(0.65f, 0.72f, 0.80f, 1f);
            }

            bool muted = _audioManager != null && _audioManager.IsMuted;
            _muteBtnText.text = muted ? "MUTED" : "SFX ON";
            _muteBtnBg.color = muted ? new Color(0.55f, 0.24f, 0.28f, 1f) : new Color(0.18f, 0.42f, 0.34f, 1f);

            _speedBtnText.text = $"{gameManager.GameSpeed}X";
            _speedBtnBg.color = gameManager.GameSpeed == 2
                ? new Color(0.95f, 0.60f, 0.12f, 1f)
                : new Color(0.24f, 0.30f, 0.40f, 1f);

            // Power-up buttons
            bool inMatch = phase == GamePhase.Prep || phase == GamePhase.Combat;
            for (int i = 0; i < 5; i++)
            {
                var t = (TowerType)i;
                int lv = eco.GetPowerUpLevel(t);
                int cost = eco.GetPowerUpCost(t);
                _powerLvTexts[i].text = $"LV.{lv}";
                if (cost < 0)
                {
                    _powerCostTexts[i].text = "MAX";
                    _powerBtns[i].interactable = false;
                    _powerBtnBgs[i].color = new Color(0.18f, 0.23f, 0.31f, 0.88f);
                }
                else
                {
                    _powerCostTexts[i].text = $"{cost} SP";
                    bool afford = inMatch && eco.Sp >= cost;
                    _powerBtns[i].interactable = afford;
                    _powerBtnBgs[i].color = afford
                        ? new Color(0.16f, 0.22f, 0.32f, 0.96f)
                        : new Color(0.14f, 0.17f, 0.23f, 0.72f);
                }
            }

            // Shuffle button (Prep only + 2+ towers)
            int shuffleCost = eco.GetNextShuffleCost();
            bool canShuffle = phase == GamePhase.Prep && gameManager.Board.OccupiedCount >= 2 && eco.Sp >= shuffleCost;
            _shuffleBtn.interactable = canShuffle;
            _shuffleText.text = $"SHUFFLE\n{shuffleCost} SP";
            _shuffleBtnBg.color = phase != GamePhase.Prep
                ? new Color(0.20f, 0.24f, 0.30f, 0.55f)
                : (canShuffle ? new Color(0.08f, 0.55f, 0.82f, 1f) : new Color(0.22f, 0.30f, 0.38f, 0.85f));

            // Next Wave button (Prep only)
            _nextWaveBtn.interactable = phase == GamePhase.Prep;
            _nextWaveText.text = phase == GamePhase.Prep ? $"START W{gameManager.CurrentWave}" : "IN WAVE";
            _nextWaveBtnBg.color = phase == GamePhase.Prep
                ? new Color(0.13f, 0.72f, 0.35f, 1f)
                : new Color(0.22f, 0.27f, 0.34f, 0.65f);

            // Summon button
            int summonCost = eco.GetSummonCost();
            bool canSummon = inMatch && gameManager.Board.HasEmptySlot && eco.Sp >= summonCost;
            _summonBtn.interactable = canSummon;
            _summonCostText.text = gameManager.Board.HasEmptySlot ? $"{summonCost} SP" : "FULL";
            _summonBtnBg.color = canSummon
                ? new Color(0.96f, 0.56f, 0.08f, 1f)
                : new Color(0.45f, 0.32f, 0.18f, 0.75f);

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
            GameSpriteCatalog catalog = gameManager.SpriteCatalog;
            if (catalog != null)
            {
                _inspectorIcon.sprite = catalog.GetTowerSprite(unit.Type);
            }

            int lv = gameManager.Economy.GetPowerUpLevel(unit.Type);
            float dmg = TowerStatsTable.GetDamage(unit.Type, lv, unit.Pip);
            float rng = TowerStatsTable.GetRange(unit.Type, lv);
            string pipStr = unit.Pip >= 7 ? "★" : $"{unit.Pip}-PIP";
            _inspectorInfoText.text = $"{unit.Type.ToString().ToUpper()} {pipStr} · DMG {dmg:0.0} · RNG {rng:0.0}";
            _inspectorInfoText.color = GameSpriteCatalog.GetTowerAccentColor(unit.Type);

            for (int i = 0; i < 3; i++)
            {
                bool active = (int)unit.Targeting == i;
                _targetModeBgs[i].color = active
                    ? new Color(0.96f, 0.62f, 0.08f, 1f)
                    : new Color(0.22f, 0.28f, 0.38f, 1f);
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

            if (!_bossBarObj.activeSelf) _bossBarObj.SetActive(true);
            float ratio = Mathf.Clamp01(boss.CurrentHp / Mathf.Max(1f, boss.MaxHp));
            _bossFillImg.fillAmount = ratio;
            _bossLabelText.text = $"MOAB BOSS  {Mathf.CeilToInt(boss.CurrentHp)} / {Mathf.CeilToInt(boss.MaxHp)}";
        }

        private void ResolveDependencies()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (_audioManager == null) _audioManager = FindFirstObjectByType<AudioManager>();
            if (_balloonManager == null) _balloonManager = FindFirstObjectByType<BalloonManager>();
            if (_dragController == null) _dragController = FindFirstObjectByType<DragInputController>();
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
            _roundedSprite = CreateRoundedSprite();
            _flatSprite = CreateFlatSprite();

            ResolveDependencies();
            BuildFloatingTextLayer();
            BuildTopBar();
            BuildBossHpBar();
            BuildTowerInspectorBar();
            BuildBottomBar();
            BuildToastBanner();
            BuildTitleOverlay();
            BuildResultOverlay();
        }

        private void BuildFloatingTextLayer()
        {
            var go = new GameObject("FloatingTextsLayer", typeof(RectTransform), typeof(FloatingTextManager));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>();
            StretchFull(rt);
            _floatingTexts = go.GetComponent<FloatingTextManager>();
            _floatingTexts.Initialize(_font, Camera.main, GetComponent<RectTransform>());
            if (gameManager != null)
            {
                gameManager.SetFloatingTextManager(_floatingTexts);
            }
        }

        private void BuildTopBar()
        {
            RectTransform bar = CreatePanel("TopBar", transform, new Color(0.08f, 0.11f, 0.17f, 0.88f));
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.offsetMin = new Vector2(16f, -86f);
            bar.offsetMax = new Vector2(-16f, -8f);

            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 8, 8);
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            _waveText = CreateLabel("WaveText", bar, "WAVE 1 / 20", 29, TextAnchor.MiddleLeft, Color.white, 225f);

            RectTransform badgeRt = CreatePanel("PhaseBadge", bar, new Color(0.12f, 0.56f, 0.88f, 1f));
            SetLayoutSize(badgeRt.gameObject, 200f, 52f);
            _phaseBadgeBg = badgeRt.GetComponent<Image>();
            _phaseBadgeText = CreateLabel("PhaseText", badgeRt, "PREP PHASE", 22, TextAnchor.MiddleCenter, Color.white, 200f);
            StretchFull(_phaseBadgeText.rectTransform);

            _livesText = CreateLabel("LivesText", bar, "HP 20", 29, TextAnchor.MiddleCenter, new Color(0.99f, 0.45f, 0.45f, 1f), 130f);
            _spText = CreateLabel("SpText", bar, "SP 100", 29, TextAnchor.MiddleCenter, new Color(0.99f, 0.86f, 0.25f, 1f), 160f);
            _relocateText = CreateLabel("RelocateText", bar, "MOVE: FREE (1)", 23, TextAnchor.MiddleLeft, new Color(0.45f, 0.94f, 0.65f, 1f), 255f);

            var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(bar, false);
            spacer.GetComponent<LayoutElement>().flexibleWidth = 1f;

            Button muteBtn = CreateButton("MuteBtn", bar, "SFX ON", 21, new Color(0.18f, 0.42f, 0.34f, 1f), 126f, 56f, () =>
            {
                _audioManager?.ToggleMute();
                Refresh();
            });
            _muteBtnBg = muteBtn.GetComponent<Image>();
            _muteBtnText = muteBtn.GetComponentInChildren<Text>();

            Button speedBtn = CreateButton("SpeedBtn", bar, "1X", 26, new Color(0.24f, 0.30f, 0.40f, 1f), 110f, 56f, () => gameManager?.ToggleSpeed());
            _speedBtnBg = speedBtn.GetComponent<Image>();
            _speedBtnText = speedBtn.GetComponentInChildren<Text>();

            CreateButton("RestartBtn", bar, "RESTART", 21, new Color(0.32f, 0.37f, 0.46f, 1f), 140f, 56f, () => gameManager?.StartNewGame());
        }

        private void BuildBossHpBar()
        {
            RectTransform bar = CreatePanel("BossHpBar", transform, new Color(0.10f, 0.13f, 0.20f, 0.94f));
            bar.anchorMin = new Vector2(0.5f, 1f);
            bar.anchorMax = new Vector2(0.5f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(0f, -94f);
            bar.sizeDelta = new Vector2(600f, 40f);
            _bossBarObj = bar.gameObject;

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(bar, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(6f, 6f);
            fillRt.offsetMax = new Vector2(-6f, -6f);
            _bossFillImg = fillGo.GetComponent<Image>();
            _bossFillImg.sprite = _flatSprite;
            _bossFillImg.type = Image.Type.Filled;
            _bossFillImg.fillMethod = Image.FillMethod.Horizontal;
            _bossFillImg.color = new Color(0.88f, 0.22f, 0.28f, 1f);
            _bossFillImg.raycastTarget = false;

            _bossLabelText = CreateLabel("BossLabel", bar, "MOAB BOSS  90 / 90", 22, TextAnchor.MiddleCenter, Color.white, 580f);
            StretchFull(_bossLabelText.rectTransform);
            _bossBarObj.SetActive(false);
        }

        private void BuildTowerInspectorBar()
        {
            RectTransform bar = CreatePanel("TowerInspector", transform, new Color(0.08f, 0.11f, 0.18f, 0.94f));
            bar.anchorMin = new Vector2(0.5f, 0f);
            bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 152f);
            bar.sizeDelta = new Vector2(730f, 66f);
            _inspectorObj = bar.gameObject;

            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 8, 8);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(bar, false);
            SetLayoutSize(iconGo, 46f, 46f);
            _inspectorIcon = iconGo.GetComponent<Image>();
            _inspectorIcon.preserveAspect = true;
            _inspectorIcon.raycastTarget = false;

            _inspectorInfoText = CreateLabel("Info", bar, "DART 1-PIP · DMG 1.0 · RNG 3.2", 21, TextAnchor.MiddleLeft, Color.white, 330f);
            SetLayoutSize(_inspectorInfoText.gameObject, 330f, 48f);

            var modes = new[] { TargetingMode.First, TargetingMode.Strong, TargetingMode.Close };
            string[] modeNames = { "FIRST", "STRONG", "CLOSE" };
            for (int i = 0; i < 3; i++)
            {
                TargetingMode mode = modes[i];
                Button b = CreateButton($"Target_{modeNames[i]}", bar, modeNames[i], 19, new Color(0.22f, 0.28f, 0.38f, 1f), 98f, 48f, () =>
                {
                    if (_dragController != null && gameManager != null)
                    {
                        gameManager.SetTowerTargeting(_dragController.InspectedSlot, mode);
                    }
                });
                _targetModeBgs[i] = b.GetComponent<Image>();
            }

            _inspectorObj.SetActive(false);
        }

        private void BuildBottomBar()
        {
            RectTransform bar = CreatePanel("BottomBar", transform, new Color(0.08f, 0.11f, 0.17f, 0.90f));
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.offsetMin = new Vector2(16f, 8f);
            bar.offsetMax = new Vector2(-16f, 146f);

            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 10, 10);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            string[] names = { "DART", "BOMB", "ICE", "BOLT", "JOKER" };
            GameSpriteCatalog catalog = gameManager != null ? gameManager.SpriteCatalog : null;

            for (int i = 0; i < 5; i++)
            {
                TowerType type = (TowerType)i;
                Color accent = GameSpriteCatalog.GetTowerAccentColor(type);

                RectTransform cardRt = CreatePanel($"PowerUp_{names[i]}", bar, new Color(0.16f, 0.22f, 0.32f, 0.96f));
                SetLayoutSize(cardRt.gameObject, 196f, 118f);
                var btn = cardRt.gameObject.AddComponent<Button>();
                _powerBtns[i] = btn;
                _powerBtnBgs[i] = cardRt.GetComponent<Image>();
                btn.onClick.AddListener(() => gameManager?.TryPowerUp(type));

                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(cardRt, false);
                var iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0.5f);
                iconRt.anchoredPosition = new Vector2(10f, 0f);
                iconRt.sizeDelta = new Vector2(74f, 74f);
                var iconImg = iconGo.GetComponent<Image>();
                iconImg.preserveAspect = true;
                if (catalog != null) iconImg.sprite = catalog.GetTowerSprite(type);

                Text title = CreateLabel("Name", cardRt, names[i], 21, TextAnchor.MiddleLeft, accent, 100f);
                title.rectTransform.anchorMin = new Vector2(0f, 1f);
                title.rectTransform.anchorMax = new Vector2(1f, 1f);
                title.rectTransform.pivot = new Vector2(0f, 1f);
                title.rectTransform.offsetMin = new Vector2(90f, -38f);
                title.rectTransform.offsetMax = new Vector2(-8f, -8f);

                Text lvTxt = CreateLabel("Lv", cardRt, "LV.1", 21, TextAnchor.MiddleLeft, Color.white, 100f);
                lvTxt.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                lvTxt.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                lvTxt.rectTransform.pivot = new Vector2(0f, 0.5f);
                lvTxt.rectTransform.offsetMin = new Vector2(90f, -15f);
                lvTxt.rectTransform.offsetMax = new Vector2(-8f, 15f);
                _powerLvTexts[i] = lvTxt;

                Text costTxt = CreateLabel("Cost", cardRt, "100 SP", 20, TextAnchor.MiddleLeft, new Color(0.99f, 0.86f, 0.25f, 1f), 100f);
                costTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
                costTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
                costTxt.rectTransform.pivot = new Vector2(0f, 0f);
                costTxt.rectTransform.offsetMin = new Vector2(90f, 8f);
                costTxt.rectTransform.offsetMax = new Vector2(-8f, 38f);
                _powerCostTexts[i] = costTxt;
            }

            var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(bar, false);
            spacer.GetComponent<LayoutElement>().flexibleWidth = 1f;

            _shuffleBtn = CreateButton("ShuffleBtn", bar, "SHUFFLE\n15 SP", 22, new Color(0.08f, 0.55f, 0.82f, 1f), 185f, 118f, () => gameManager?.TryShuffle());
            _shuffleBtnBg = _shuffleBtn.GetComponent<Image>();
            _shuffleText = _shuffleBtn.GetComponentInChildren<Text>();

            _nextWaveBtn = CreateButton("NextWaveBtn", bar, "START W1", 26, new Color(0.13f, 0.72f, 0.35f, 1f), 220f, 118f, () => gameManager?.StartNextWave());
            _nextWaveBtnBg = _nextWaveBtn.GetComponent<Image>();
            _nextWaveText = _nextWaveBtn.GetComponentInChildren<Text>();

            RectTransform sumRt = CreatePanel("SummonBtn", bar, new Color(0.96f, 0.56f, 0.08f, 1f));
            SetLayoutSize(sumRt.gameObject, 260f, 118f);
            _summonBtn = sumRt.gameObject.AddComponent<Button>();
            _summonBtnBg = sumRt.GetComponent<Image>();
            _summonBtn.onClick.AddListener(() => gameManager?.TrySummon());

            Text sumTitle = CreateLabel("SumTitle", sumRt, "SUMMON", 30, TextAnchor.MiddleCenter, Color.white, 240f);
            sumTitle.rectTransform.anchorMin = new Vector2(0f, 0.45f);
            sumTitle.rectTransform.anchorMax = new Vector2(1f, 0.95f);
            sumTitle.rectTransform.offsetMin = Vector2.zero;
            sumTitle.rectTransform.offsetMax = Vector2.zero;

            _summonCostText = CreateLabel("SumCost", sumRt, "10 SP", 26, TextAnchor.MiddleCenter, new Color(1f, 0.96f, 0.75f, 1f), 240f);
            _summonCostText.rectTransform.anchorMin = new Vector2(0f, 0.05f);
            _summonCostText.rectTransform.anchorMax = new Vector2(1f, 0.48f);
            _summonCostText.rectTransform.offsetMin = Vector2.zero;
            _summonCostText.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildToastBanner()
        {
            RectTransform rt = CreatePanel("ToastBanner", transform, new Color(0.06f, 0.09f, 0.14f, 0.88f));
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -96f);
            rt.sizeDelta = new Vector2(720f, 50f);
            _toastRect = rt;
            _toastText = CreateLabel("ToastText", rt, "", 24, TextAnchor.MiddleCenter, Color.white, 700f);
            StretchFull(_toastText.rectTransform);
            _toastObj = rt.gameObject;
            _toastObj.SetActive(false);
        }

        private void BuildTitleOverlay()
        {
            RectTransform bg = CreatePanel("TitleOverlay", transform, new Color(0.05f, 0.08f, 0.13f, 0.76f));
            StretchFull(bg);
            _titleOverlay = bg.gameObject;

            RectTransform card = CreatePanel("TitleCard", bg, new Color(0.11f, 0.16f, 0.25f, 0.98f));
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(920f, 430f);

            Text title = CreateLabel("TitleText", card, "DICE POP DEFENSE", 58, TextAnchor.MiddleCenter, new Color(0.99f, 0.86f, 0.25f, 1f), 860f);
            title.rectTransform.anchorMin = new Vector2(0f, 0.62f);
            title.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            Text sub = CreateLabel(
                "Subtitle",
                card,
                "SUMMON RANDOM DICE · DRAG TO MERGE & JOKER COPY\nCLEAR WAVES TO RELOCATE OR SHUFFLE INTO CORNERS",
                23,
                TextAnchor.MiddleCenter,
                new Color(0.86f, 0.91f, 0.98f, 1f),
                860f);
            sub.rectTransform.anchorMin = new Vector2(0.04f, 0.34f);
            sub.rectTransform.anchorMax = new Vector2(0.96f, 0.60f);
            sub.rectTransform.offsetMin = Vector2.zero;
            sub.rectTransform.offsetMax = Vector2.zero;

            Button playBtn = CreateButton("PlayBtn", card, "PLAY GAME", 36, new Color(0.13f, 0.75f, 0.36f, 1f), 340f, 102f, () => gameManager?.StartNewGame());
            var playRt = playBtn.GetComponent<RectTransform>();
            playRt.anchorMin = new Vector2(0.5f, 0f);
            playRt.anchorMax = new Vector2(0.5f, 0f);
            playRt.pivot = new Vector2(0.5f, 0f);
            playRt.anchoredPosition = new Vector2(0f, 34f);
        }

        private void BuildResultOverlay()
        {
            RectTransform bg = CreatePanel("ResultOverlay", transform, new Color(0.05f, 0.08f, 0.13f, 0.82f));
            StretchFull(bg);
            _resultOverlay = bg.gameObject;

            RectTransform card = CreatePanel("ResultCard", bg, new Color(0.11f, 0.16f, 0.25f, 0.98f));
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(760f, 380f);

            _resultTitleText = CreateLabel("ResultTitle", card, "VICTORY!", 56, TextAnchor.MiddleCenter, Color.white, 700f);
            _resultTitleText.rectTransform.anchorMin = new Vector2(0f, 0.60f);
            _resultTitleText.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            _resultTitleText.rectTransform.offsetMin = Vector2.zero;
            _resultTitleText.rectTransform.offsetMax = Vector2.zero;

            _resultDescText = CreateLabel("ResultDesc", card, "", 26, TextAnchor.MiddleCenter, new Color(0.86f, 0.91f, 0.98f, 1f), 700f);
            _resultDescText.rectTransform.anchorMin = new Vector2(0.05f, 0.36f);
            _resultDescText.rectTransform.anchorMax = new Vector2(0.95f, 0.58f);
            _resultDescText.rectTransform.offsetMin = Vector2.zero;
            _resultDescText.rectTransform.offsetMax = Vector2.zero;

            var row = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(card, false);
            var rowRt = row.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 0f);
            rowRt.anchorMax = new Vector2(0.5f, 0f);
            rowRt.pivot = new Vector2(0.5f, 0f);
            rowRt.anchoredPosition = new Vector2(0f, 32f);
            rowRt.sizeDelta = new Vector2(640f, 100f);

            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 24f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            Button endlessBtn = CreateButton("EndlessBtn", rowRt, "ENDLESS MODE", 26, new Color(0.65f, 0.33f, 0.95f, 1f), 270f, 94f, () => gameManager?.ContinueEndlessMode());
            _endlessBtnObj = endlessBtn.gameObject;

            CreateButton("PlayAgainBtn", rowRt, "PLAY AGAIN", 28, new Color(0.13f, 0.75f, 0.36f, 1f), 270f, 94f, () => gameManager?.StartNewGame());
        }

        private RectTransform CreatePanel(string objName, Transform parent, Color color)
        {
            var go = new GameObject(objName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = _roundedSprite;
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
            outline.effectColor = new Color(0.04f, 0.06f, 0.10f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);
            return txt;
        }

        private Button CreateButton(string objName, Transform parent, string label, int fontSize, Color bgColor, float w, float h, Action onClick)
        {
            RectTransform rt = CreatePanel(objName, parent, bgColor);
            SetLayoutSize(rt.gameObject, w, h);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            Text txt = CreateLabel("Label", rt, label, fontSize, TextAnchor.MiddleCenter, Color.white, w - 12f);
            StretchFull(txt.rectTransform);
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
