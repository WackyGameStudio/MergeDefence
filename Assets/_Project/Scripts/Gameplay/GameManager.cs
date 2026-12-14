using System;
using System.Collections.Generic;
using MergeDefence.Core;
using MergeDefence.Gameplay.UI;
using UnityEngine;

namespace MergeDefence.Gameplay
{
    public readonly struct AchievementBannerData
    {
        public readonly string Badge;
        public readonly string Title;
        public readonly string Subtitle;
        public readonly Color Accent;
        public readonly float Duration;

        public AchievementBannerData(string badge, string title, string subtitle, Color accent, float duration = 2.15f)
        {
            Badge = badge;
            Title = title;
            Subtitle = subtitle;
            Accent = accent;
            Duration = duration;
        }
    }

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

        private const int MaxParallelAutoMerge = 3;
        private const float MagnetFlightDuration = 0.24f;
        private const float MagnetBatchPause = 0.06f;

        private struct ActiveMagnetFlight
        {
            public int FromSlot;
            public int ToSlot;
            public TowerEntityView FromView;
            public TowerEntityView ToView;
            public Vector3 StartPos;
            public Vector3 TargetPos;
            public Vector3 DirNorm;
            public Vector3 PerpDir;
            public float Distance;
            public float Elapsed;
            public float Duration;
        }

        private readonly TowerEntityView[] _towerViews = new TowerEntityView[BoardState.SlotCount];
        private readonly List<ActiveSpawnStream> _spawnStreams = new List<ActiveSpawnStream>(8);
        private readonly List<AutoMergePairCandidate> _magnetBatchCandidates = new List<AutoMergePairCandidate>(MaxParallelAutoMerge);
        private readonly List<ActiveMagnetFlight> _activeMagnetFlights = new List<ActiveMagnetFlight>(MaxParallelAutoMerge);
        private readonly List<AutoMergeRecord> _batchCommitRecords = new List<AutoMergeRecord>(MaxParallelAutoMerge);
        private float _hitStopRemaining;
        private int _livesLostThisWave;
        private bool _celebratedFirstStar3;
        private bool _isAutoMerging;
        private float _autoMergePauseTimer;
        private int _autoMergeTotalSteps;
        private int _autoMergeStar3Count;

        public EconomyState Economy { get; private set; }
        public BoardState Board { get; private set; }
        public bool IsAutoMerging => _isAutoMerging;
        public int ActiveAutoMergeFlightCount => _activeMagnetFlights.Count;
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
        public int LivesLostThisWave => _livesLostThisWave;
        public int PerfectWaveStreak { get; private set; }
        public bool IsHelpPaused { get; set; }
        public GameSpriteCatalog SpriteCatalog => spriteCatalog;

        public event Action OnStateChanged;
        public event Action<string, Color> OnToast;
        public event Action<AchievementBannerData> OnMilestoneBanner;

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
            Application.runInBackground = true;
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

            if (IsHelpPaused)
            {
                return;
            }

            if (Phase != GamePhase.Prep && Phase != GamePhase.Combat)
            {
                CancelAutoMerge();
                return;
            }

            RunPlayTimeSeconds += rawDt;

            if (_isAutoMerging)
            {
                if (_activeMagnetFlights.Count > 0)
                {
                    TickActiveMagnetFlights(Time.unscaledDeltaTime);
                }
                else
                {
                    _autoMergePauseTimer -= Time.unscaledDeltaTime;
                    if (_autoMergePauseTimer <= 0f)
                    {
                        if (!TryLaunchNextAutoMergeBatch())
                        {
                            FinishAutoMergeSequence();
                        }
                    }
                }
            }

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
            CancelAutoMerge();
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
            _livesLostThisWave = 0;
            PerfectWaveStreak = 0;
            _celebratedFirstStar3 = false;
            IsHelpPaused = false;
            Phase = GamePhase.Prep;

            OnToast?.Invoke(
                GameLocalization.L("타워를 소환하고 W1 시작을 누르세요!", "SUMMON TOWERS & PRESS START W1!"),
                new Color(0.95f, 0.76f, 0.24f, 1f));
            NotifyStateChanged();
        }

        public void ReturnToLeaderboardTitle()
        {
            ResetHitStop();
            CancelAutoMerge();
            _dragController?.CancelDrag();
            _balloonManager?.ClearAll();
            _projectileManager?.ClearAll();
            _vfxSpawner?.ClearAll();
            _floatingTexts?.ClearAll();
            _audioManager?.SetBossMusicActive(false);
            ClearTowerViews();
            _spawnStreams.Clear();

            IsHelpPaused = false;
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

            _livesLostThisWave = 0;
            Phase = GamePhase.Combat;
            if (wave.IsBossWave)
            {
                _audioManager?.PlayBossWarning();
                _audioManager?.SetBossMusicActive(true);
                _cameraShake?.Shake(0.14f, 0.28f);
                OnMilestoneBanner?.Invoke(new AchievementBannerData(
                    GameLocalization.L("⚠ 보스 경보", "⚠ BOSS ALERT"),
                    GameLocalization.L($"보스 웨이브 {CurrentWave}!", $"BOSS WAVE {CurrentWave}!"),
                    GameLocalization.L("명당(★) 코너를 사수하세요!", "HOLD THE PRIME CORNERS!"),
                    new Color(0.92f, 0.28f, 0.30f, 1f),
                    2.10f));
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
            OnMilestoneBanner?.Invoke(new AchievementBannerData(
                GameLocalization.L("★ 극한 챌린지", "★ EXTREME CHALLENGE"),
                GameLocalization.L("에이펙스 챌린지!", "APEX CHALLENGE!"),
                GameLocalization.L("웨이브 51–60 극한 난이도 해금", "WAVES 51–60 EXTREME DIFFICULTY UNLOCKED"),
                new Color(0.98f, 0.52f, 0.16f, 1f),
                2.20f));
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

            int newLv = Economy.GetPowerUpLevel(type);
            Color accent = GameSpriteCatalog.GetTowerAccentColor(type);
            string towerName = GameLocalization.GetTowerName(type);
            string towerTitle = GameLocalization.GetTowerTitle(type);
            bool isMaxLv = newLv >= EconomyState.MaxPowerUpLevel;

            int matchedCount = 0;
            for (int i = 0; i < _towerViews.Length; i++)
            {
                TowerEntityView tv = _towerViews[i];
                if (tv == null || tv.Unit == null || tv.Unit.Type != type) continue;

                tv.PlayPopIn();
                _vfxSpawner?.SpawnPopBurst(tv.transform.position, accent, 0.72f);
                if (matchedCount < 6)
                {
                    _floatingTexts?.SpawnWorldText(
                        tv.transform.position + new Vector3(0f, 0.35f, 0f),
                        $"LV.{newLv}!",
                        accent,
                        22);
                }
                if (isMaxLv && matchedCount < 3)
                {
                    _vfxSpawner?.SpawnConfettiBurst(tv.transform.position, 14);
                }
                matchedCount++;
            }

            if (isMaxLv)
            {
                if (matchedCount == 0)
                {
                    _vfxSpawner?.SpawnConfettiBurst(new Vector3(0f, GridMapDefinition.BoardCenterY, 0f), 22);
                }
                _audioManager?.PlayAchievement();
                OnMilestoneBanner?.Invoke(new AchievementBannerData(
                    GameLocalization.L("★ 최고 레벨 달성!", "★ MAX LEVEL REACHED!"),
                    GameLocalization.L($"{towerTitle} MAX 강화!", $"{towerTitle} MAXED!"),
                    GameLocalization.L($"LV.{newLv} 완성  ·  모든 {towerName} 타워 화력 극대화!", $"LV.{newLv} COMPLETE  ·  ALL {towerName} AT PEAK POWER!"),
                    Color.Lerp(accent, Color.white, 0.14f),
                    2.10f));
            }
            else
            {
                _audioManager?.PlayMerge();
                OnToast?.Invoke(
                    GameLocalization.L(
                        $"{towerName} LV.{newLv} 강화!",
                        $"{type.ToString().ToUpper()} UPGRADED TO LV.{newLv}!"),
                    accent);
            }
            OnStateChanged?.Invoke();
            return true;
        }

        private void CancelAutoMerge()
        {
            for (int i = 0; i < _activeMagnetFlights.Count; i++)
            {
                ActiveMagnetFlight flight = _activeMagnetFlights[i];
                if (flight.FromView != null)
                {
                    flight.FromView.SetMagnetAnimating(false, false);
                    if (_boardView != null)
                    {
                        flight.FromView.transform.position = _boardView.GetSlotWorldPosition(flight.FromSlot);
                    }
                }
                if (flight.ToView != null)
                {
                    flight.ToView.SetMagnetAnimating(false, false);
                    if (_boardView != null)
                    {
                        flight.ToView.transform.position = _boardView.GetSlotWorldPosition(flight.ToSlot);
                    }
                }
            }
            _activeMagnetFlights.Clear();
            _magnetBatchCandidates.Clear();
            _batchCommitRecords.Clear();
            _isAutoMerging = false;
            _autoMergePauseTimer = 0f;
            _autoMergeTotalSteps = 0;
            _autoMergeStar3Count = 0;
        }

        private bool TryLaunchNextAutoMergeBatch()
        {
            if (Board == null) return false;
            _dragController?.CancelDrag();

            int count = Board.FindAutoMergeBatchBelowPip(3, Phase, MaxParallelAutoMerge, _magnetBatchCandidates);
            if (count == 0) return false;

            _activeMagnetFlights.Clear();
            for (int i = 0; i < count; i++)
            {
                AutoMergePairCandidate cand = _magnetBatchCandidates[i];
                TowerEntityView fromView = GetTowerView(cand.FromSlot);
                TowerEntityView toView = GetTowerView(cand.ToSlot);
                Vector3 startPos = _boardView != null
                    ? _boardView.GetSlotWorldPosition(cand.FromSlot)
                    : (fromView != null ? fromView.transform.position : Vector3.zero);
                Vector3 targetPos = _boardView != null
                    ? _boardView.GetSlotWorldPosition(cand.ToSlot)
                    : (toView != null ? toView.transform.position : Vector3.zero);

                Vector3 delta = targetPos - startPos;
                float dist = delta.magnitude;
                Vector3 dirNorm = dist > 0.001f ? delta / dist : Vector3.right;
                Vector3 perpDir = new Vector3(-dirNorm.y, dirNorm.x, 0f) * (i % 2 == 0 ? 1f : -1f);

                fromView?.SetMagnetAnimating(true, elevated: true);
                toView?.SetMagnetAnimating(true, elevated: false);

                _activeMagnetFlights.Add(new ActiveMagnetFlight
                {
                    FromSlot = cand.FromSlot,
                    ToSlot = cand.ToSlot,
                    FromView = fromView,
                    ToView = toView,
                    StartPos = startPos,
                    TargetPos = targetPos,
                    DirNorm = dirNorm,
                    PerpDir = perpDir,
                    Distance = dist,
                    Elapsed = -i * 0.015f,
                    Duration = MagnetFlightDuration
                });
            }

            return true;
        }

        private void TickActiveMagnetFlights(float unscaledDt)
        {
            bool allFinished = true;
            for (int i = 0; i < _activeMagnetFlights.Count; i++)
            {
                ActiveMagnetFlight flight = _activeMagnetFlights[i];
                flight.Elapsed += unscaledDt;
                _activeMagnetFlights[i] = flight;

                if (flight.Elapsed < flight.Duration)
                {
                    allFinished = false;
                }

                if (flight.Elapsed < 0f) continue;

                float u = Mathf.Clamp01(flight.Elapsed / flight.Duration);
                if (u < 0.20f)
                {
                    float p = u / 0.20f;
                    float pullBack = Mathf.Sin(p * Mathf.PI) * 0.11f;
                    float pullAngle = (i % 2 == 0 ? -5f : 5f) * Mathf.Sin(p * Mathf.PI);
                    flight.FromView?.ApplyMagnetTransform(flight.StartPos - flight.DirNorm * pullBack, 1.06f, 0.94f, pullAngle);
                    flight.ToView?.ApplyMagnetTransform(flight.TargetPos - flight.DirNorm * (0.03f * p), 1f + 0.05f * p, 1f + 0.05f * p, 0f);
                }
                else
                {
                    float t = (u - 0.20f) / 0.80f;
                    float magnetEase = t * t * t * (0.35f + 0.65f * t);
                    float arc = Mathf.Sin(t * Mathf.PI) * Mathf.Min(0.20f, flight.Distance * 0.07f) * (1f - t * 0.6f);
                    Vector3 pos = Vector3.LerpUnclamped(flight.StartPos, flight.TargetPos, magnetEase) + flight.PerpDir * arc;
                    float stretch = 1f + 0.22f * t * t;
                    float squeeze = 1f / Mathf.Sqrt(stretch);
                    float travelTilt = Mathf.Clamp(flight.DirNorm.x * -10f * t, -10f, 10f);
                    flight.FromView?.ApplyMagnetTransform(pos, stretch, squeeze, travelTilt);
                    flight.ToView?.ApplyMagnetTransform(flight.TargetPos - flight.DirNorm * (0.07f * t * t), 1.05f - 0.08f * t * t, 1.05f + 0.06f * t * t, 0f);
                }
            }

            if (allFinished)
            {
                CommitFinishedMagnetBatch();
            }
        }

        private void CommitFinishedMagnetBatch()
        {
            _batchCommitRecords.Clear();
            for (int i = 0; i < _activeMagnetFlights.Count; i++)
            {
                ActiveMagnetFlight flight = _activeMagnetFlights[i];
                flight.FromView?.SetMagnetAnimating(false, false);
                flight.ToView?.SetMagnetAnimating(false, false);
                if (Board != null && Board.TryExecuteAutoMergePair(flight.FromSlot, flight.ToSlot, 3, Phase, out AutoMergeRecord rec))
                {
                    _batchCommitRecords.Add(rec);
                }
            }
            _activeMagnetFlights.Clear();

            if (_batchCommitRecords.Count > 0)
            {
                SyncAllTowerViews(playPop: false);
                _audioManager?.PlayMerge();

                for (int i = 0; i < _batchCommitRecords.Count; i++)
                {
                    AutoMergeRecord rec = _batchCommitRecords[i];
                    _autoMergeTotalSteps++;
                    if (rec.ResultTower.Pip > PeakMaxPip) PeakMaxPip = rec.ResultTower.Pip;

                    TowerEntityView fxView = GetTowerView(rec.ToSlot);
                    fxView?.PlayMagnetSnapImpact();

                    Vector3 fxPos = _boardView != null ? _boardView.GetSlotWorldPosition(rec.ToSlot) : Vector3.zero;
                    Color towerAccent = GameSpriteCatalog.GetTowerAccentColor(rec.ResultTower.Type);
                    Color ringColor = rec.ResultTower.Pip >= 3
                        ? new Color(0.99f, 0.88f, 0.28f, 0.85f)
                        : new Color(towerAccent.r, towerAccent.g, towerAccent.b, 0.72f);

                    _vfxSpawner?.SpawnPopBurst(
                        fxPos,
                        rec.ResultTower.Pip >= 3 ? new Color(0.99f, 0.88f, 0.28f, 1f) : towerAccent,
                        rec.ResultTower.Pip >= 3 ? 0.90f : 0.72f);
                    _vfxSpawner?.SpawnExplosionRing(fxPos, 0.72f, ringColor);

                    if (rec.ResultTower.Pip == 3)
                    {
                        _autoMergeStar3Count++;
                        _vfxSpawner?.SpawnConfettiBurst(fxPos, 10);
                        string unlockedSkill = GameLocalization.GetSkillName(rec.ResultTower.Type, 0);
                        _floatingTexts?.SpawnWorldText(
                            fxPos + new Vector3(0f, 0.36f, 0f),
                            $"★3 {unlockedSkill}!",
                            new Color(0.99f, 0.88f, 0.28f, 1f),
                            24);

                        if (!_celebratedFirstStar3)
                        {
                            _celebratedFirstStar3 = true;
                            string towerName = GameLocalization.GetTowerName(rec.ResultTower.Type);
                            OnMilestoneBanner?.Invoke(new AchievementBannerData(
                                GameLocalization.L("★ 첫 스킬 해금!", "★ FIRST SKILL UNLOCKED!"),
                                $"★3 {towerName}!",
                                GameLocalization.L($"[{unlockedSkill}] 스킬이 자동 발동됩니다!", $"[{unlockedSkill}] SKILL NOW ACTIVE!"),
                                towerAccent,
                                2.00f));
                        }
                    }
                    else
                    {
                        _floatingTexts?.SpawnWorldText(
                            fxPos + new Vector3(0f, 0.32f, 0f),
                            $"★{rec.ResultTower.Pip}!",
                            new Color(0.99f, 0.88f, 0.28f, 1f),
                            21);
                    }
                }
            }

            OnStateChanged?.Invoke();

            if (Board != null && Board.CountAutoMergePairs(2) > 0)
            {
                _autoMergePauseTimer = MagnetBatchPause;
            }
            else
            {
                FinishAutoMergeSequence();
            }
        }

        private void FinishAutoMergeSequence()
        {
            int totalSteps = _autoMergeTotalSteps;
            int star3Count = _autoMergeStar3Count;
            CancelAutoMerge();

            if (totalSteps > 0)
            {
                OnToast?.Invoke(
                    star3Count > 0
                        ? GameLocalization.L($"3성 아래 {totalSteps}쌍 자동 합성! (★3 {star3Count}기 탄생)", $"AUTO-MERGED {totalSteps} PAIRS! ({star3Count} ★3 FORMED)")
                        : GameLocalization.L($"3성 아래 {totalSteps}쌍 자동 합성 완료!", $"AUTO-MERGED {totalSteps} PAIRS BELOW ★3!"),
                    new Color(0.99f, 0.88f, 0.28f, 1f));
            }
            OnStateChanged?.Invoke();
        }

        public int TryAutoMergeBelowPip3()
        {
            if (Board == null || _isAutoMerging) return 0;
            if (Phase != GamePhase.Prep && Phase != GamePhase.Combat) return 0;

            if (!TryLaunchNextAutoMergeBatch())
            {
                OnToast?.Invoke(
                    GameLocalization.L("3성 아래 합성 가능한 쌍이 없습니다!", "NO PAIRS BELOW ★3 TO MERGE!"),
                    new Color(0.95f, 0.76f, 0.24f, 1f));
                return 0;
            }

            _isAutoMerging = true;
            _autoMergePauseTimer = 0f;
            _autoMergeTotalSteps = 0;
            _autoMergeStar3Count = 0;
            OnStateChanged?.Invoke();
            return _activeMagnetFlights.Count;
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
                _vfxSpawner?.SpawnExplosionRing(pos, 1.5f, new Color(0.99f, 0.85f, 0.25f, 0.85f));
                _floatingTexts?.SpawnWorldText(
                    pos + new Vector3(0f, 0.35f, 0f),
                    GameLocalization.L("★ 새 명당!", "★ NEW PRIME!"),
                    new Color(0.99f, 0.86f, 0.25f, 1f),
                    26);
            }
            _audioManager?.PlayAchievement();
            OnMilestoneBanner?.Invoke(new AchievementBannerData(
                GameLocalization.L($"★ 웨이브 {CurrentWave} 보너스", $"★ WAVE {CurrentWave} BONUS"),
                GameLocalization.L("★ 새 명당 출현!", "★ NEW PRIME SLOT!"),
                GameLocalization.L($"명당 총 {Board.PrimeSlotCount}곳  ·  공격+15% · 공속+15% · 사거리+10%", $"{Board.PrimeSlotCount} PRIME SLOTS  ·  +15% DMG · +15% SPD · +10% RNG"),
                new Color(0.96f, 0.78f, 0.22f, 1f),
                2.15f));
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
                Color towerAccent = GameSpriteCatalog.GetTowerAccentColor(affected.Type);
                string towerName = GameLocalization.GetTowerName(affected.Type);
                string pipLabel = $"★{affected.Pip}";
                int unlockedSlot = TowerSkillDatabase.GetSkillSlotUnlockedAtPip(affected.Pip);
                string unlockedSkill = unlockedSlot >= 0
                    ? GameLocalization.GetSkillName(affected.Type, unlockedSlot)
                    : null;

                _vfxSpawner?.SpawnPopBurst(fxPos, new Color(0.99f, 0.88f, 0.28f, 1f), 0.90f);
                _audioManager?.PlayMerge();
                _floatingTexts?.SpawnWorldText(
                    fxPos + new Vector3(0f, 0.36f, 0f),
                    unlockedSkill != null ? $"★{affected.Pip} {unlockedSkill}!" : $"{pipLabel}!",
                    new Color(0.99f, 0.88f, 0.28f, 1f),
                    affected.Pip >= 6 ? 28 : (unlockedSkill != null ? 24 : 22));

                if (affected.Pip == 7)
                {
                    _vfxSpawner?.SpawnConfettiBurst(fxPos, 38);
                    _vfxSpawner?.SpawnExplosionRing(fxPos, 2.2f, new Color(1f, 0.85f, 0.25f, 0.90f));
                    _cameraShake?.Shake(0.12f, 0.20f);
                    _audioManager?.PlayAchievement();
                    OnMilestoneBanner?.Invoke(new AchievementBannerData(
                        GameLocalization.L("★ 전설 궁극기 해금!", "★ LEGENDARY ULTIMATE!"),
                        $"★7 {towerName}!",
                        unlockedSkill != null
                            ? GameLocalization.L($"[{unlockedSkill}] 전설 궁극기 활성화!", $"[{unlockedSkill}] LEGENDARY ULTIMATE ACTIVE!")
                            : GameLocalization.L("최고 등급 전설 완성! 전장을 지배하세요!", "MAX STAR LEGEND! DOMINATE THE BOARD!"),
                        new Color(1f, 0.82f, 0.22f, 1f),
                        2.35f));
                }
                else if (affected.Pip == 6)
                {
                    _vfxSpawner?.SpawnConfettiBurst(fxPos, 28);
                    _audioManager?.PlayAchievement();
                    OnMilestoneBanner?.Invoke(new AchievementBannerData(
                        GameLocalization.L("★ 초월 합성!", "★ TRANSCENDENT MERGE!"),
                        $"★6 {towerName}!",
                        GameLocalization.L("압도적 화력 돌파!", "HYPER-SPEED FIREPOWER UNLEASHED!"),
                        new Color(0.98f, 0.78f, 0.24f, 1f),
                        2.15f));
                }
                else if (affected.Pip == 5)
                {
                    _vfxSpawner?.SpawnConfettiBurst(fxPos, 22);
                    _audioManager?.PlayAchievement();
                    OnMilestoneBanner?.Invoke(new AchievementBannerData(
                        GameLocalization.L("★ 고급 스킬 해금!", "★ ADVANCED SKILL!"),
                        $"★5 {towerName}!",
                        GameLocalization.L($"[{unlockedSkill}] 스킬 활성화!", $"[{unlockedSkill}] SKILL ACTIVE!"),
                        towerAccent,
                        2.15f));
                }
                else if (affected.Pip == 4)
                {
                    _vfxSpawner?.SpawnConfettiBurst(fxPos, 10);
                    OnToast?.Invoke(
                        GameLocalization.L($"합성 성공! {towerName} ★4", $"MERGED! {towerName} ★4"),
                        towerAccent);
                }
                else if (affected.Pip == 3)
                {
                    _vfxSpawner?.SpawnConfettiBurst(fxPos, 10);
                    if (!_celebratedFirstStar3)
                    {
                        _celebratedFirstStar3 = true;
                        OnMilestoneBanner?.Invoke(new AchievementBannerData(
                            GameLocalization.L("★ 첫 스킬 해금!", "★ FIRST SKILL UNLOCKED!"),
                            $"★3 {towerName}!",
                            GameLocalization.L($"[{unlockedSkill}] 스킬이 자동 발동됩니다!", $"[{unlockedSkill}] SKILL NOW ACTIVE!"),
                            towerAccent,
                            2.00f));
                    }
                    else
                    {
                        OnToast?.Invoke(
                            GameLocalization.L($"스킬 해금! {towerName} ★3 [{unlockedSkill}]", $"SKILL UNLOCKED! {towerName} ★3 [{unlockedSkill}]"),
                            towerAccent);
                    }
                }
                else
                {
                    OnToast?.Invoke(
                        GameLocalization.L($"합성 성공! {towerName} {pipLabel}", $"MERGED! {towerName} {pipLabel}"),
                        new Color(0.99f, 0.88f, 0.28f, 1f));
                }
            }
            else if (action == DragActionType.JokerCopy)
            {
                _vfxSpawner?.SpawnPopBurst(fxPos, new Color(0.75f, 0.52f, 0.99f, 1f), 0.85f);
                _audioManager?.PlayJokerCopy();
                string copiedName = GameLocalization.GetTowerName(affected.Type);
                _floatingTexts?.SpawnWorldText(
                    fxPos + new Vector3(0f, 0.35f, 0f),
                    GameLocalization.L("조커 복제!", "COPIED!"),
                    new Color(0.84f, 0.66f, 1f, 1f),
                    22);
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

            int clearedWave = CurrentWave;
            bool isPerfect = _livesLostThisWave <= 0;
            int leakedCount = _livesLostThisWave;

            CurrentWave++;
            Economy.ResetPrepPhaseCounters();
            Phase = GamePhase.Prep;

            if (isPerfect)
            {
                PerfectWaveStreak++;
                _audioManager?.PlayWaveClearPerfect();
                int perSide = cleared.IsBossWave ? 24 : 16;
                _vfxSpawner?.SpawnConfettiBurst(new Vector3(-2.8f, 0.6f, 0f), perSide);
                _vfxSpawner?.SpawnConfettiBurst(new Vector3(2.8f, 0.6f, 0f), perSide);
                _vfxSpawner?.SpawnExplosionRing(new Vector3(0f, GridMapDefinition.BoardCenterY, 0f), 2.5f, new Color(0.20f, 0.86f, 0.48f, 0.72f));
                string badge = PerfectWaveStreak >= 2
                    ? GameLocalization.L($"★ 완벽 방어 · {PerfectWaveStreak}연속!", $"★ PERFECT DEFENSE · {PerfectWaveStreak} STREAK!")
                    : GameLocalization.L("★ 완벽 방어!", "★ PERFECT DEFENSE!");
                Color accent = (PerfectWaveStreak >= 3 || cleared.IsBossWave)
                    ? new Color(1.0f, 0.86f, 0.28f, 1f)
                    : new Color(1.0f, 0.80f, 0.20f, 1f);
                OnMilestoneBanner?.Invoke(new AchievementBannerData(
                    badge,
                    GameLocalization.L($"웨이브 {clearedWave} 완벽 클리어!", $"WAVE {clearedWave} PERFECT CLEAR!"),
                    GameLocalization.L($"+{cleared.ClearBonusSp} SP 획득  ·  자리 이동 {EconomyState.FreeRelocatesPerPrep}회 충전", $"+{cleared.ClearBonusSp} SP EARNED  ·  {EconomyState.FreeRelocatesPerPrep} MOVES READY"),
                    accent,
                    2.25f));
            }
            else
            {
                PerfectWaveStreak = 0;
                _audioManager?.PlayWaveClearLeaked();
                _vfxSpawner?.SpawnExplosionRing(new Vector3(0f, GridMapDefinition.BoardCenterY, 0f), 1.9f, new Color(0.98f, 0.46f, 0.26f, 0.62f));
                OnMilestoneBanner?.Invoke(new AchievementBannerData(
                    GameLocalization.L($"아쉬워요 · ♥ -{leakedCount}", $"CLOSE CALL · ♥ -{leakedCount}"),
                    GameLocalization.L($"웨이브 {clearedWave} 클리어", $"WAVE {clearedWave} CLEARED"),
                    GameLocalization.L($"+{cleared.ClearBonusSp} SP  ·  자리 이동 {EconomyState.FreeRelocatesPerPrep}회  ·  다음엔 무피해 도전!", $"+{cleared.ClearBonusSp} SP  ·  {EconomyState.FreeRelocatesPerPrep} MOVES  ·  AIM FOR NO LEAKS!"),
                    new Color(0.98f, 0.46f, 0.26f, 1f),
                    2.25f));
            }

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
                _audioManager?.PlayAchievement();
                OnMilestoneBanner?.Invoke(new AchievementBannerData(
                    GameLocalization.L("★ 보스 토벌!", "★ BOSS SLAIN!"),
                    GameLocalization.L("보스 격파!", "BOSS DEFEATED!"),
                    GameLocalization.L($"+{spEarned} SP 현상금 획득!", $"+{spEarned} SP BOUNTY EARNED!"),
                    new Color(0.99f, 0.78f, 0.20f, 1f),
                    2.05f));
            }
            else if (spEarned >= 3)
            {
                Color col = spEarned >= 9 ? new Color(0.99f, 0.86f, 0.25f, 1f) : new Color(0.85f, 0.97f, 0.55f, 1f);
                _floatingTexts?.SpawnWorldText(worldPos, $"+{spEarned}", col, spEarned >= 9 ? 25 : 21);
            }
        }

        private void HandleLifeLeaked(int lifeDamage)
        {
            _livesLostThisWave += lifeDamage;
            Economy.ApplyLifeDamage(lifeDamage);
            _cameraShake?.Shake(0.11f, 0.16f);
            (float ex, float ey) = GridMapDefinition.CellToWorld(new GridCoord(15, 1));
            Vector3 exitPos = new Vector3(ex - 0.35f, ey + 0.35f, 0f);
            _vfxSpawner?.SpawnPopBurst(new Vector3(ex, ey, 0f), new Color(0.96f, 0.28f, 0.28f, 1f), 0.75f);
            _floatingTexts?.SpawnWorldText(exitPos, $"-{lifeDamage} ♥", new Color(1f, 0.38f, 0.38f, 1f), 28);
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
