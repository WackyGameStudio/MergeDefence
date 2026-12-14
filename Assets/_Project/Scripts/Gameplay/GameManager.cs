using System;
using System.Collections.Generic;
using MergeDefence.Core;
using MergeDefence.Gameplay.UI;
using UnityEngine;

namespace MergeDefence.Gameplay
{
    public sealed class GameManager : MonoBehaviour, ITowerSkillHost
    {
        private sealed class ActiveSpawnStream
        {
            public WaveSpawnEntry Entry;
            public float Timer;
            public int SpawnedCount;
            public bool Started;
        }

        [SerializeField] private GameSpriteCatalog spriteCatalog;

        private GridBoardView _boardView;
        private BalloonManager _balloonManager;
        private ProjectileManager _projectileManager;
        private SimpleVfxSpawner _vfxSpawner;
        private DragInputController _dragController;
        private AudioManager _audioManager;
        private CameraShake2D _cameraShake;
        private FloatingTextManager _floatingTexts;

        private readonly TowerEntityView[] _towerViews = new TowerEntityView[BoardState.SlotCount];
        private readonly List<ActiveSpawnStream> _spawnStreams = new List<ActiveSpawnStream>(8);
        private float _hitStopRemaining;

        public EconomyState Economy { get; private set; }
        public BoardState Board { get; private set; }
        public GamePhase Phase { get; private set; } = GamePhase.Title;
        public int CurrentWave { get; private set; } = 1;
        public bool IsFirstWaveSummonOnly => CurrentWave <= 1;
        public bool IsChallengeMode { get; private set; }
        public bool IsEndless { get; private set; }
        public int GameSpeed { get; private set; } = 1;
        public int ClearedWaves { get; private set; }
        public int TotalSpEarned { get; private set; }
        public int PeakMaxPip { get; private set; }
        public float RunPlayTimeSeconds { get; private set; }
        public GameSpriteCatalog SpriteCatalog => spriteCatalog;

        public event Action OnStateChanged;
        public event Action<string, Color> OnToast;
        public event Action<string, string, Color> OnMilestoneBanner;

        public void SetSpriteCatalog(GameSpriteCatalog catalog)
        {
            spriteCatalog = catalog;
        }

        public void SetFloatingTextManager(FloatingTextManager floatingTexts)
        {
            _floatingTexts = floatingTexts;
        }

        private void Awake()
        {
            _boardView = GetComponent<GridBoardView>();
            _balloonManager = GetComponent<BalloonManager>();
            _projectileManager = GetComponent<ProjectileManager>();
            _vfxSpawner = GetComponent<SimpleVfxSpawner>();
            _dragController = GetComponent<DragInputController>();
            _audioManager = GetComponent<AudioManager>();
            if (Camera.main != null)
            {
                _cameraShake = Camera.main.GetComponent<CameraShake2D>();
            }
            if (_floatingTexts == null)
            {
                _floatingTexts = FindFirstObjectByType<FloatingTextManager>();
            }

            Economy = new EconomyState();
            Board = new BoardState();
            _boardView?.SyncPrimeSlots(Board);

            if (spriteCatalog != null)
            {
                _boardView.Initialize(spriteCatalog);
                _boardView.SyncPrimeSlots(Board);
                _vfxSpawner.Initialize(spriteCatalog);
                _balloonManager.Initialize(spriteCatalog, _vfxSpawner, HandleSpEarned, HandleLifeLeaked, HandlePoppedFeedback);
                _projectileManager.Initialize(spriteCatalog, _balloonManager, _vfxSpawner, _audioManager, _cameraShake);
                _dragController.Initialize(this, _boardView, Camera.main);
            }
        }

        private void Start()
        {
            NotifyStateChanged();
        }

        private void OnDisable()
        {
            ResetHitStop();
        }

        private void TriggerHitStop(float duration = 0.05f)
        {
            _hitStopRemaining = Mathf.Max(_hitStopRemaining, duration);
            Time.timeScale = 0.25f;
        }

        private void ResetHitStop()
        {
            _hitStopRemaining = 0f;
            if (Time.timeScale != 1f) Time.timeScale = 1f;
        }

        private void NotifyStateChanged()
        {
            _boardView?.SetPrepPhaseVisuals(Phase == GamePhase.Prep);
            OnStateChanged?.Invoke();
        }

        private void Update()
        {
            if (_hitStopRemaining > 0f)
            {
                _hitStopRemaining -= Time.unscaledDeltaTime;
                if (_hitStopRemaining <= 0f)
                {
                    ResetHitStop();
                }
            }

            float rawDt = Time.deltaTime;
            float simDt = rawDt * GameSpeed;

            if (_vfxSpawner != null)
            {
                _vfxSpawner.TickVfx(rawDt);
            }

            if (Economy == null || Board == null)
            {
                return;
            }

            if (Phase != GamePhase.Prep && Phase != GamePhase.Combat)
            {
                return;
            }

            RunPlayTimeSeconds += rawDt;

            for (int i = 0; i < _towerViews.Length; i++)
            {
                if (_towerViews[i] != null)
                {
                    _towerViews[i].TickVisual(rawDt);
                }
            }

            if (Phase != GamePhase.Combat)
            {
                return;
            }

            TickWaveSpawning(simDt);
            _balloonManager.TickBalloons(simDt);
            _projectileManager.TickProjectiles(simDt);

            for (int i = 0; i < _towerViews.Length; i++)
            {
                TowerEntityView tv = _towerViews[i];
                if (tv != null && tv.Unit != null)
                {
                    int lv = Economy.GetPowerUpLevel(tv.Unit.Type);
                    tv.TickCombat(simDt, lv, _balloonManager, _projectileManager, _vfxSpawner, _audioManager, this, Board.IsPrimeSlot(i));
                }
            }

            if (Phase == GamePhase.Combat && AreAllSpawnsFinished() && _balloonManager.ActiveCount == 0)
            {
                HandleWaveCleared();
            }
        }

        public TowerEntityView GetTowerView(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _towerViews.Length) return null;
            return _towerViews[slotIndex];
        }

        public void GrantSkillBonusSp(Vector3 worldPos, int amount, string label)
        {
            if (amount > 0)
            {
                Economy.AddSp(amount);
                TotalSpEarned += amount;
                OnStateChanged?.Invoke();
            }
            _floatingTexts?.SpawnWorldText(worldPos + new Vector3(0f, 0.35f, 0f), label, new Color(0.99f, 0.86f, 0.25f, 1f), 24);
        }

        public void BuffNearbyTowers(Vector3 center, float radius, float bonusSpeed, float duration)
        {
            float rSq = radius * radius;
            for (int i = 0; i < _towerViews.Length; i++)
            {
                TowerEntityView tv = _towerViews[i];
                if (tv == null) continue;
                if ((tv.transform.position - center).sqrMagnitude <= rSq)
                {
                    tv.ApplySpeedBuff(bonusSpeed, duration);
                }
            }
        }

        public void NotifySkillTriggered(Vector3 worldPos, string skillName, Color color)
        {
            _floatingTexts?.SpawnWorldText(worldPos + new Vector3(0f, 0.42f, 0f), skillName, color, 22);
        }

        public void TriggerCameraShake(float intensity, float duration)
        {
            _cameraShake?.Shake(intensity, duration);
        }

        public bool SetTowerTargeting(int slotIndex, TargetingMode mode)
        {
            TowerUnit unit = Board != null ? Board.GetSlot(slotIndex) : null;
            if (unit == null) return false;
            unit.Targeting = mode;
            OnStateChanged?.Invoke();
            return true;
        }

        public void StartNewGame()
        {
            _dragController?.CancelDrag();
            _balloonManager?.ClearAll();
            _projectileManager?.ClearAll();
            _vfxSpawner?.ClearAll();
            _floatingTexts?.ClearAll();
            _audioManager?.SetBossMusicActive(false);
            ClearTowerViews();
            _spawnStreams.Clear();

            ResetHitStop();
            Economy = new EconomyState();
            Board = new BoardState();
            _boardView?.SyncPrimeSlots(Board);
            CurrentWave = 1;
            IsChallengeMode = false;
            IsEndless = false;
            GameSpeed = 1;
            ClearedWaves = 0;
            TotalSpEarned = EconomyState.StartingSp;
            PeakMaxPip = 0;
            RunPlayTimeSeconds = 0f;
            Phase = GamePhase.Prep;

            OnToast?.Invoke(
                GameLocalization.L("타워를 소환하고 W1 시작을 누르세요!", "SUMMON TOWERS & PRESS START W1!"),
                new Color(0.95f, 0.76f, 0.24f, 1f));
            NotifyStateChanged();
        }

        public void ReturnToLeaderboardTitle()
        {
            ResetHitStop();
            _dragController?.CancelDrag();
            _balloonManager?.ClearAll();
            _projectileManager?.ClearAll();
            _vfxSpawner?.ClearAll();
            _floatingTexts?.ClearAll();
            _audioManager?.SetBossMusicActive(false);
            ClearTowerViews();
            _spawnStreams.Clear();

            Phase = GamePhase.Title;
            NotifyStateChanged();
        }

        public void StartNextWave()
        {
            if (Phase != GamePhase.Prep) return;
            if (IsFirstWaveSummonOnly && Board != null && Board.OccupiedCount == 0)
            {
                OnToast?.Invoke(
                    GameLocalization.L("먼저 타워를 1개 이상 소환하세요!", "SUMMON AT LEAST 1 TOWER FIRST!"),
                    new Color(0.98f, 0.45f, 0.45f, 1f));
                return;
            }
            _dragController?.CancelDrag();

            WaveDefinition wave = WaveDatabase.GetWave(CurrentWave);
            _spawnStreams.Clear();
            for (int i = 0; i < wave.Entries.Count; i++)
            {
                _spawnStreams.Add(new ActiveSpawnStream
                {
                    Entry = wave.Entries[i],
                    Timer = wave.Entries[i].StartDelaySeconds,
                    SpawnedCount = 0,
                    Started = false
                });
            }

            Phase = GamePhase.Combat;
            if (wave.IsBossWave)
            {
                _audioManager?.PlayBossWarning();
                _audioManager?.SetBossMusicActive(true);
                _cameraShake?.Shake(0.14f, 0.28f);
                OnToast?.Invoke(
                    GameLocalization.L($"보스 출현! 웨이브 {CurrentWave}", $"BOSS INCOMING! WAVE {CurrentWave}"),
                    new Color(0.95f, 0.30f, 0.30f, 1f));
                OnMilestoneBanner?.Invoke(
                    GameLocalization.L($"보스 웨이브 {CurrentWave}!", $"BOSS WAVE {CurrentWave}!"),
                    GameLocalization.L("명당(★) 코너를 사수하세요!", "HOLD THE PRIME CORNERS!"),
                    new Color(0.95f, 0.28f, 0.32f, 1f));
            }
            else
            {
                _audioManager?.SetBossMusicActive(false);
                OnToast?.Invoke(
                    GameLocalization.L($"웨이브 {CurrentWave} 시작!", $"WAVE {CurrentWave} STARTED!"),
                    new Color(0.35f, 0.85f, 1f, 1f));
            }
            NotifyStateChanged();
        }

        public void StartChallenge10Waves()
        {
            if (Phase != GamePhase.Victory || IsEndless || IsChallengeMode) return;
            IsChallengeMode = true;
            CurrentWave++;
            Economy.ResetPrepPhaseCounters();
            Phase = GamePhase.Prep;
            TryAddWaveMilestonePrimeSlot();
            OnToast?.Invoke(
                GameLocalization.L("에이펙스 챌린지 W51-60! 극한 난이도", "APEX CHALLENGE W51-60! EXTREME DIFFICULTY"),
                new Color(1.0f, 0.45f, 0.22f, 1f));
            OnMilestoneBanner?.Invoke(
                GameLocalization.L("에이펙스 챌린지!", "APEX CHALLENGE!"),
                GameLocalization.L("웨이브 51 - 60 해금", "WAVES 51 - 60 UNLOCKED"),
                new Color(0.98f, 0.52f, 0.16f, 1f));
            NotifyStateChanged();
        }

        public void ContinueEndlessMode()
        {
            if (Phase != GamePhase.Victory) return;
            IsEndless = true;
            IsChallengeMode = false;
            CurrentWave++;
            Economy.ResetPrepPhaseCounters();
            Phase = GamePhase.Prep;
            TryAddWaveMilestonePrimeSlot();
            OnToast?.Invoke(
                GameLocalization.L("무한 모드! 타워를 재배치하세요", "ENDLESS MODE! RELOCATE & PREPARE"),
                new Color(0.75f, 0.52f, 0.99f, 1f));
            NotifyStateChanged();
        }

        public void ToggleSpeed()
        {
            GameSpeed = GameSpeed == 1 ? 2 : 1;
            OnStateChanged?.Invoke();
        }

        public bool TrySummon()
        {
            if (Economy == null || Board == null) return false;
            if (Phase != GamePhase.Prep && Phase != GamePhase.Combat) return false;
            if (!Board.TrySummonRandom(Economy, out int slotIndex, out TowerUnit unit))
            {
                OnToast?.Invoke(
                    Board.HasEmptySlot
                        ? GameLocalization.L("SP가 부족합니다!", "NOT ENOUGH SP!")
                        : GameLocalization.L("보드가 가득 찼습니다! 타워를 합성하세요!", "BOARD FULL! MERGE TOWERS!"),
                    new Color(0.98f, 0.45f, 0.45f, 1f));
                return false;
            }

            CreateTowerView(slotIndex, unit);
            if (unit.Pip > PeakMaxPip) PeakMaxPip = unit.Pip;
            Vector3 pos = _boardView.GetSlotWorldPosition(slotIndex);
            _vfxSpawner?.SpawnPopBurst(pos, GameSpriteCatalog.GetTowerAccentColor(unit.Type), 0.65f);
            _audioManager?.PlaySummon();
            OnStateChanged?.Invoke();
            return true;
        }

        public bool TryPowerUp(TowerType type)
        {
            if (Economy == null || Board == null) return false;
            if (Phase != GamePhase.Prep && Phase != GamePhase.Combat) return false;
            if (IsFirstWaveSummonOnly)
            {
                OnToast?.Invoke(
                    GameLocalization.L("첫 라운드에서는 타워 소환만 가능합니다! (W2 해금)", "SUMMON ONLY IN WAVE 1! (UPGRADES UNLOCK AT W2)"),
                    new Color(0.95f, 0.76f, 0.24f, 1f));
                return false;
            }
            if (!Economy.TryPowerUp(type))
            {
                OnToast?.Invoke(
                    GameLocalization.L("SP 부족 또는 최대 레벨입니다!", "NOT ENOUGH SP OR MAX LV!"),
                    new Color(0.98f, 0.45f, 0.45f, 1f));
                return false;
            }

            _audioManager?.PlayMerge();
            OnToast?.Invoke(
                GameLocalization.L(
                    $"{GameLocalization.GetTowerName(type)} LV.{Economy.GetPowerUpLevel(type)} 강화!",
                    $"{type.ToString().ToUpper()} UPGRADED TO LV.{Economy.GetPowerUpLevel(type)}!"),
                GameSpriteCatalog.GetTowerAccentColor(type));
            OnStateChanged?.Invoke();
            return true;
        }

        public bool TryShuffle()
        {
            if (Phase != GamePhase.Prep) return false;
            if (IsFirstWaveSummonOnly)
            {
                OnToast?.Invoke(
                    GameLocalization.L("명당 셔플은 웨이브 2부터 가능합니다!", "PRIME SHUFFLE UNLOCKS AT WAVE 2!"),
                    new Color(0.95f, 0.76f, 0.24f, 1f));
                return false;
            }
            if (!Board.TryShufflePrimeSlots(Phase, Economy))
            {
                OnToast?.Invoke(
                    GameLocalization.L("명당 셔플에 SP가 부족합니다!", "NEED MORE SP FOR PRIME SHUFFLE!"),
                    new Color(0.98f, 0.45f, 0.45f, 1f));
                return false;
            }

            _boardView?.SyncPrimeSlots(Board);
            SyncTowerPrimeVisuals();
            if (_vfxSpawner != null && _boardView != null)
            {
                for (int i = 0; i < BoardState.SlotCount; i++)
                {
                    if (Board.IsPrimeSlot(i))
                    {
                        _vfxSpawner.SpawnPopBurst(_boardView.GetSlotWorldPosition(i), new Color(0.99f, 0.85f, 0.25f, 1f), 0.72f);
                    }
                }
            }
            _audioManager?.PlayShuffle();
            OnToast?.Invoke(
                GameLocalization.L($"명당(★) {Board.PrimeSlotCount}곳 위치 셔플!", $"SHUFFLED {Board.PrimeSlotCount} ★PRIME SLOTS!"),
                new Color(0.96f, 0.78f, 0.24f, 1f));
            OnStateChanged?.Invoke();
            return true;
        }

        private void TryAddWaveMilestonePrimeSlot()
        {
            if (CurrentWave < 10 || CurrentWave % 10 != 0) return;
            if (!Board.TryAddRandomPrimeSlot(out int newSlot)) return;

            _boardView?.SyncPrimeSlots(Board);
            SyncTowerPrimeVisuals();
            if (_boardView != null)
            {
                Vector3 pos = _boardView.GetSlotWorldPosition(newSlot);
                _vfxSpawner?.SpawnConfettiBurst(pos, 16);
                _vfxSpawner?.SpawnPopBurst(pos, new Color(0.99f, 0.85f, 0.25f, 1f), 0.95f);
                _floatingTexts?.SpawnWorldText(
                    pos + new Vector3(0f, 0.35f, 0f),
                    GameLocalization.L("★ 새 명당!", "★ NEW PRIME!"),
                    new Color(0.99f, 0.86f, 0.25f, 1f),
                    26);
            }
            OnToast?.Invoke(
                GameLocalization.L($"W{CurrentWave} ★ 새 명당 출현! (총 {Board.PrimeSlotCount}칸)", $"W{CurrentWave} ★ NEW PRIME SLOT! ({Board.PrimeSlotCount} TOTAL)"),
                new Color(0.98f, 0.80f, 0.24f, 1f));
        }

        private void SyncTowerPrimeVisuals()
        {
            for (int i = 0; i < _towerViews.Length; i++)
            {
                TowerEntityView tv = _towerViews[i];
                if (tv != null)
                {
                    tv.SetPrimeBuffVisual(Board.IsPrimeSlot(i));
                }
            }
        }

        public bool TryExecuteDrag(int fromSlot, int toSlot)
        {
            if (!Board.TryExecuteDrag(fromSlot, toSlot, Phase, Economy, out DragActionType action, out TowerUnit affected))
            {
                return false;
            }

            SyncAllTowerViews(playPop: false);
            if (affected != null && affected.Pip > PeakMaxPip) PeakMaxPip = affected.Pip;

            int fxSlot = action == DragActionType.JokerCopy ? fromSlot : toSlot;
            TowerEntityView fxView = GetTowerView(fxSlot);
            if (fxView != null)
            {
                fxView.PlayPopIn();
            }
            if (action == DragActionType.RelocateSwap)
            {
                GetTowerView(fromSlot)?.PlayPopIn();
            }

            Vector3 fxPos = _boardView.GetSlotWorldPosition(fxSlot);
            if (action == DragActionType.StandardMerge)
            {
                _vfxSpawner?.SpawnPopBurst(fxPos, new Color(0.99f, 0.88f, 0.28f, 1f), 0.90f);
                _audioManager?.PlayMerge();
                string pipLabel = affected.Pip == 7 ? "★7" : (GameLocalization.IsKorean ? $"★{affected.Pip}" : $"{affected.Pip}-PIP");
                string towerName = GameLocalization.GetTowerName(affected.Type);
                OnToast?.Invoke(
                    GameLocalization.L($"합성 성공! {towerName} {pipLabel}", $"MERGED! {towerName} {pipLabel}"),
                    new Color(0.99f, 0.88f, 0.28f, 1f));
                if (affected.Pip >= 5)
                {
                    _vfxSpawner?.SpawnConfettiBurst(fxPos, 18);
                    OnMilestoneBanner?.Invoke(
                        $"{pipLabel} {towerName}!",
                        GameLocalization.L("궁극 스킬 해금!", "ULTIMATE SKILL UNLOCKED!"),
                        GameSpriteCatalog.GetTowerAccentColor(affected.Type));
                }
            }
            else if (action == DragActionType.JokerCopy)
            {
                _vfxSpawner?.SpawnPopBurst(fxPos, new Color(0.75f, 0.52f, 0.99f, 1f), 0.85f);
                _audioManager?.PlayJokerCopy();
                string copiedName = GameLocalization.GetTowerName(affected.Type);
                OnToast?.Invoke(
                    GameLocalization.L($"조커가 {copiedName} 복제!", $"JOKER COPIED {copiedName}!"),
                    new Color(0.75f, 0.52f, 0.99f, 1f));
            }
            else
            {
                _vfxSpawner?.SpawnPopBurst(fxPos, new Color(0.22f, 0.74f, 0.97f, 1f), 0.55f);
                _audioManager?.PlayRelocate();
            }

            OnStateChanged?.Invoke();
            return true;
        }

        private void TickWaveSpawning(float dt)
        {
            for (int i = 0; i < _spawnStreams.Count; i++)
            {
                ActiveSpawnStream s = _spawnStreams[i];
                if (s.SpawnedCount >= s.Entry.Count) continue;

                s.Timer -= dt;
                while (s.Timer <= 0f && s.SpawnedCount < s.Entry.Count)
                {
                    _balloonManager.SpawnBalloon(
                        s.Entry.Tier,
                        s.Entry.BossHp,
                        s.Entry.BossSplitCount,
                        s.Entry.BossSpReward);
                    s.SpawnedCount++;
                    s.Timer += Mathf.Max(0.05f, s.Entry.IntervalSeconds);
                }
            }
        }

        private bool AreAllSpawnsFinished()
        {
            for (int i = 0; i < _spawnStreams.Count; i++)
            {
                if (_spawnStreams[i].SpawnedCount < _spawnStreams[i].Entry.Count)
                {
                    return false;
                }
            }
            return true;
        }

        private void HandleWaveCleared()
        {
            _projectileManager.ClearAll();
            _audioManager?.SetBossMusicActive(false);
            WaveDefinition cleared = WaveDatabase.GetWave(CurrentWave);
            Economy.AddSp(cleared.ClearBonusSp);
            TotalSpEarned += cleared.ClearBonusSp;
            if (CurrentWave > ClearedWaves) ClearedWaves = CurrentWave;

            if (!IsEndless && !IsChallengeMode && CurrentWave >= WaveDatabase.TotalCampaignWaves)
            {
                Phase = GamePhase.Victory;
                _audioManager?.PlayVictory();
                _vfxSpawner?.SpawnConfettiBurst(Vector3.zero, 42);
                OnToast?.Invoke(
                    GameLocalization.L($"캠페인 클리어! +{cleared.ClearBonusSp} SP", $"CAMPAIGN CLEARED! +{cleared.ClearBonusSp} SP"),
                    new Color(0.22f, 0.88f, 0.45f, 1f));
                NotifyStateChanged();
                return;
            }

            if (!IsEndless && IsChallengeMode && CurrentWave >= WaveDatabase.TotalChallengeWaves)
            {
                Phase = GamePhase.Victory;
                _audioManager?.PlayVictory();
                _vfxSpawner?.SpawnConfettiBurst(Vector3.zero, 52);
                OnToast?.Invoke(
                    GameLocalization.L($"에이펙스 60W 클리어! +{cleared.ClearBonusSp} SP", $"APEX 60W CLEARED! +{cleared.ClearBonusSp} SP"),
                    new Color(1.0f, 0.78f, 0.22f, 1f));
                NotifyStateChanged();
                return;
            }

            CurrentWave++;
            Economy.ResetPrepPhaseCounters();
            Phase = GamePhase.Prep;
            _audioManager?.PlayMerge();
            OnToast?.Invoke(
                GameLocalization.L($"웨이브 클리어! +{cleared.ClearBonusSp} SP · 무료 이동 {EconomyState.FreeRelocatesPerPrep}회 충전", $"WAVE CLEARED! +{cleared.ClearBonusSp} SP · {EconomyState.FreeRelocatesPerPrep} FREE MOVES READY"),
                new Color(0.22f, 0.88f, 0.45f, 1f));
            TryAddWaveMilestonePrimeSlot();
            NotifyStateChanged();
        }

        private void HandleSpEarned(int amount)
        {
            Economy.AddSp(amount);
            if (amount > 0) TotalSpEarned += amount;
            OnStateChanged?.Invoke();
        }

        private void HandlePoppedFeedback(Vector3 worldPos, int spEarned, bool wasBossKill)
        {
            _audioManager?.PlayPop();
            if (wasBossKill)
            {
                _cameraShake?.Shake(0.20f, 0.34f);
                TriggerHitStop(0.055f);
                _vfxSpawner?.SpawnConfettiBurst(worldPos, 24);
                _audioManager?.SetBossMusicActive(false);
                _floatingTexts?.SpawnWorldText(
                    worldPos,
                    GameLocalization.L($"보스 격파 +{spEarned} SP!", $"BOSS +{spEarned} SP!"),
                    new Color(0.99f, 0.86f, 0.25f, 1f),
                    30);
                OnMilestoneBanner?.Invoke(
                    GameLocalization.L("보스 격파!", "BOSS DEFEATED!"),
                    GameLocalization.L($"+{spEarned} SP 보너스", $"+{spEarned} SP BONUS"),
                    new Color(0.99f, 0.80f, 0.20f, 1f));
            }
            else if (spEarned >= 3)
            {
                Color col = spEarned >= 9 ? new Color(0.99f, 0.86f, 0.25f, 1f) : new Color(0.85f, 0.97f, 0.55f, 1f);
                _floatingTexts?.SpawnWorldText(worldPos, $"+{spEarned}", col, spEarned >= 9 ? 25 : 21);
            }
        }

        private void HandleLifeLeaked(int lifeDamage)
        {
            Economy.ApplyLifeDamage(lifeDamage);
            _cameraShake?.Shake(0.11f, 0.16f);
            if (Economy.Lives <= 0 && Phase != GamePhase.GameOver)
            {
                _dragController?.CancelDrag();
                _audioManager?.SetBossMusicActive(false);
                _audioManager?.PlayGameOver();
                Phase = GamePhase.GameOver;
                OnToast?.Invoke(
                    GameLocalization.L("게임 오버!", "GAME OVER!"),
                    new Color(0.95f, 0.27f, 0.27f, 1f));
            }
            OnStateChanged?.Invoke();
        }

        private void ClearTowerViews()
        {
            for (int i = 0; i < _towerViews.Length; i++)
            {
                if (_towerViews[i] != null)
                {
                    Destroy(_towerViews[i].gameObject);
                    _towerViews[i] = null;
                }
            }
        }

        private void CreateTowerView(int slotIndex, TowerUnit unit)
        {
            var go = new GameObject($"Tower_{slotIndex}_{unit.Type}");
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<TowerEntityView>();
            view.Initialize(spriteCatalog, unit, slotIndex, _boardView.GetSlotWorldPosition(slotIndex));
            view.SetPrimeBuffVisual(Board != null && Board.IsPrimeSlot(slotIndex));
            _towerViews[slotIndex] = view;
        }

        private void SyncAllTowerViews(bool playPop)
        {
            var existingById = new Dictionary<int, TowerEntityView>(BoardState.SlotCount);
            for (int i = 0; i < _towerViews.Length; i++)
            {
                TowerEntityView v = _towerViews[i];
                if (v != null && v.Unit != null)
                {
                    existingById[v.Unit.Id] = v;
                }
                _towerViews[i] = null;
            }

            var reused = new HashSet<int>();
            for (int i = 0; i < BoardState.SlotCount; i++)
            {
                TowerUnit unit = Board.GetSlot(i);
                if (unit == null) continue;

                Vector3 pos = _boardView.GetSlotWorldPosition(i);
                if (existingById.TryGetValue(unit.Id, out TowerEntityView view))
                {
                    view.SyncUnit(unit, i, pos, playPop);
                    _towerViews[i] = view;
                    reused.Add(unit.Id);
                }
                else
                {
                    CreateTowerView(i, unit);
                }
                _towerViews[i]?.SetPrimeBuffVisual(Board.IsPrimeSlot(i));
            }

            foreach (KeyValuePair<int, TowerEntityView> kv in existingById)
            {
                if (!reused.Contains(kv.Key) && kv.Value != null)
                {
                    Destroy(kv.Value.gameObject);
                }
            }
        }
    }
}
