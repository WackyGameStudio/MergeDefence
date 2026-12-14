using System;
using System.Collections.Generic;
using MergeDefence.Core;
using UnityEngine;

namespace MergeDefence.Gameplay
{
    public sealed class GameManager : MonoBehaviour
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

        private readonly TowerEntityView[] _towerViews = new TowerEntityView[BoardState.SlotCount];
        private readonly List<ActiveSpawnStream> _spawnStreams = new List<ActiveSpawnStream>(8);

        public EconomyState Economy { get; private set; }
        public BoardState Board { get; private set; }
        public GamePhase Phase { get; private set; } = GamePhase.Title;
        public int CurrentWave { get; private set; } = 1;
        public bool IsEndless { get; private set; }
        public int GameSpeed { get; private set; } = 1;
        public GameSpriteCatalog SpriteCatalog => spriteCatalog;

        public event Action OnStateChanged;
        public event Action<string, Color> OnToast;

        public void SetSpriteCatalog(GameSpriteCatalog catalog)
        {
            spriteCatalog = catalog;
        }

        private void Awake()
        {
            _boardView = GetComponent<GridBoardView>();
            _balloonManager = GetComponent<BalloonManager>();
            _projectileManager = GetComponent<ProjectileManager>();
            _vfxSpawner = GetComponent<SimpleVfxSpawner>();
            _dragController = GetComponent<DragInputController>();

            Economy = new EconomyState();
            Board = new BoardState();

            if (spriteCatalog != null)
            {
                _boardView.Initialize(spriteCatalog);
                _vfxSpawner.Initialize(spriteCatalog);
                _balloonManager.Initialize(spriteCatalog, _vfxSpawner, HandleSpEarned, HandleLifeLeaked);
                _projectileManager.Initialize(spriteCatalog, _balloonManager, _vfxSpawner);
                _dragController.Initialize(this, _boardView, Camera.main);
            }
        }

        private void Start()
        {
            OnStateChanged?.Invoke();
        }

        private void Update()
        {
            float rawDt = Time.deltaTime;
            float simDt = rawDt * GameSpeed;

            if (_vfxSpawner != null)
            {
                _vfxSpawner.TickVfx(rawDt);
            }

            if (Phase != GamePhase.Prep && Phase != GamePhase.Combat)
            {
                return;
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
                    tv.TickCombat(simDt, lv, _balloonManager, _projectileManager, _vfxSpawner);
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

        public void StartNewGame()
        {
            _dragController?.CancelDrag();
            _balloonManager?.ClearAll();
            _projectileManager?.ClearAll();
            _vfxSpawner?.ClearAll();
            ClearTowerViews();
            _spawnStreams.Clear();

            Economy = new EconomyState();
            Board = new BoardState();
            CurrentWave = 1;
            IsEndless = false;
            GameSpeed = 1;
            Phase = GamePhase.Prep;

            OnToast?.Invoke("SUMMON TOWERS & PRESS START W1!", new Color(0.98f, 0.85f, 0.25f, 1f));
            OnStateChanged?.Invoke();
        }

        public void StartNextWave()
        {
            if (Phase != GamePhase.Prep) return;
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
                OnToast?.Invoke($"BOSS INCOMING! WAVE {CurrentWave}", new Color(0.95f, 0.30f, 0.30f, 1f));
            }
            else
            {
                OnToast?.Invoke($"WAVE {CurrentWave} STARTED!", new Color(0.35f, 0.85f, 1f, 1f));
            }
            OnStateChanged?.Invoke();
        }

        public void ContinueEndlessMode()
        {
            if (Phase != GamePhase.Victory) return;
            IsEndless = true;
            CurrentWave++;
            Economy.ResetPrepPhaseCounters();
            Phase = GamePhase.Prep;
            OnToast?.Invoke("ENDLESS MODE! RELOCATE & PREPARE", new Color(0.75f, 0.52f, 0.99f, 1f));
            OnStateChanged?.Invoke();
        }

        public void ToggleSpeed()
        {
            GameSpeed = GameSpeed == 1 ? 2 : 1;
            OnStateChanged?.Invoke();
        }

        public bool TrySummon()
        {
            if (Phase != GamePhase.Prep && Phase != GamePhase.Combat) return false;
            if (!Board.TrySummonRandom(Economy, out int slotIndex, out TowerUnit unit))
            {
                OnToast?.Invoke(Board.HasEmptySlot ? "NOT ENOUGH SP!" : "BOARD FULL! MERGE TOWERS!", new Color(0.98f, 0.45f, 0.45f, 1f));
                return false;
            }

            CreateTowerView(slotIndex, unit);
            Vector3 pos = _boardView.GetSlotWorldPosition(slotIndex);
            _vfxSpawner?.SpawnPopBurst(pos, GameSpriteCatalog.GetTowerAccentColor(unit.Type), 0.65f);
            OnStateChanged?.Invoke();
            return true;
        }

        public bool TryPowerUp(TowerType type)
        {
            if (Phase != GamePhase.Prep && Phase != GamePhase.Combat) return false;
            if (!Economy.TryPowerUp(type))
            {
                OnToast?.Invoke("NOT ENOUGH SP OR MAX LV!", new Color(0.98f, 0.45f, 0.45f, 1f));
                return false;
            }

            OnToast?.Invoke($"{type.ToString().ToUpper()} UPGRADED TO LV.{Economy.GetPowerUpLevel(type)}!", GameSpriteCatalog.GetTowerAccentColor(type));
            OnStateChanged?.Invoke();
            return true;
        }

        public bool TryShuffle()
        {
            if (Phase != GamePhase.Prep) return false;
            if (!Board.TryShuffleBoard(Phase, Economy))
            {
                OnToast?.Invoke("NEED 2+ TOWERS & SP TO SHUFFLE!", new Color(0.98f, 0.45f, 0.45f, 1f));
                return false;
            }

            SyncAllTowerViews(playPop: true);
            OnToast?.Invoke("BOARD SHUFFLED!", new Color(0.22f, 0.74f, 0.97f, 1f));
            OnStateChanged?.Invoke();
            return true;
        }

        public bool TryExecuteDrag(int fromSlot, int toSlot)
        {
            if (!Board.TryExecuteDrag(fromSlot, toSlot, Phase, Economy, out DragActionType action, out TowerUnit affected))
            {
                return false;
            }

            SyncAllTowerViews(playPop: false);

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
                _vfxSpawner?.SpawnPopBurst(fxPos, new Color(0.99f, 0.88f, 0.28f, 1f), 0.85f);
                OnToast?.Invoke($"MERGED! {affected.Type.ToString().ToUpper()} {(affected.Pip == 7 ? "★" : affected.Pip + "-PIP")}", new Color(0.99f, 0.88f, 0.28f, 1f));
            }
            else if (action == DragActionType.JokerCopy)
            {
                _vfxSpawner?.SpawnPopBurst(fxPos, new Color(0.75f, 0.52f, 0.99f, 1f), 0.85f);
                OnToast?.Invoke($"JOKER COPIED {affected.Type.ToString().ToUpper()}!", new Color(0.75f, 0.52f, 0.99f, 1f));
            }
            else
            {
                _vfxSpawner?.SpawnPopBurst(fxPos, new Color(0.22f, 0.74f, 0.97f, 1f), 0.55f);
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
            WaveDefinition cleared = WaveDatabase.GetWave(CurrentWave);
            Economy.AddSp(cleared.ClearBonusSp);

            if (!IsEndless && CurrentWave >= WaveDatabase.TotalCampaignWaves)
            {
                Phase = GamePhase.Victory;
                OnToast?.Invoke($"VICTORY! +{cleared.ClearBonusSp} SP", new Color(0.22f, 0.88f, 0.45f, 1f));
                OnStateChanged?.Invoke();
                return;
            }

            CurrentWave++;
            Economy.ResetPrepPhaseCounters();
            Phase = GamePhase.Prep;
            OnToast?.Invoke($"WAVE CLEARED! +{cleared.ClearBonusSp} SP · 1 FREE MOVE READY", new Color(0.22f, 0.88f, 0.45f, 1f));
            OnStateChanged?.Invoke();
        }

        private void HandleSpEarned(int amount)
        {
            Economy.AddSp(amount);
            OnStateChanged?.Invoke();
        }

        private void HandleLifeLeaked(int lifeDamage)
        {
            Economy.ApplyLifeDamage(lifeDamage);
            if (Economy.Lives <= 0 && Phase != GamePhase.GameOver)
            {
                _dragController?.CancelDrag();
                Phase = GamePhase.GameOver;
                OnToast?.Invoke("GAME OVER!", new Color(0.95f, 0.27f, 0.27f, 1f));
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
