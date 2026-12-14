using System.Collections.Generic;
using MergeDefence.Core;
using UnityEngine;

namespace MergeDefence.Gameplay
{
    public sealed class TowerEntityView : MonoBehaviour
    {
        private static readonly Vector2[][] PipOffsets = new Vector2[][]
        {
            System.Array.Empty<Vector2>(),
            new Vector2[] { new Vector2(0f, -0.34f) },
            new Vector2[] { new Vector2(-0.19f, -0.34f), new Vector2(0.19f, -0.34f) },
            new Vector2[] { new Vector2(-0.24f, -0.34f), new Vector2(0f, -0.34f), new Vector2(0.24f, -0.34f) },
            new Vector2[] { new Vector2(-0.28f, 0.28f), new Vector2(0.28f, 0.28f), new Vector2(-0.28f, -0.28f), new Vector2(0.28f, -0.28f) },
            new Vector2[] { new Vector2(-0.28f, 0.28f), new Vector2(0.28f, 0.28f), new Vector2(-0.28f, -0.30f), new Vector2(0f, -0.34f), new Vector2(0.28f, -0.30f) },
            new Vector2[] { new Vector2(-0.26f, 0.31f), new Vector2(0f, 0.33f), new Vector2(0.26f, 0.31f), new Vector2(-0.26f, -0.31f), new Vector2(0f, -0.33f), new Vector2(0.26f, -0.31f) }
        };

        private readonly List<SpriteRenderer> _pipRenderers = new List<SpriteRenderer>(6);
        private readonly List<BalloonEntityView> _chainQuery = new List<BalloonEntityView>(24);
        private readonly HashSet<int> _chainVisited = new HashSet<int>();
        private readonly List<Vector3> _chainPoints = new List<Vector3>(8);

        private GameSpriteCatalog _catalog;
        private SpriteRenderer _baseRenderer;
        private float _cooldownTimer;
        private float _animTimer;
        private float _animScaleBoost = 1f;
        private bool _isDragging;

        public TowerUnit Unit { get; private set; }
        public int SlotIndex { get; private set; }

        public void Initialize(GameSpriteCatalog catalog, TowerUnit unit, int slotIndex, Vector3 worldPos)
        {
            _catalog = catalog;
            Unit = unit;
            SlotIndex = slotIndex;
            transform.position = worldPos;

            var baseGo = new GameObject("BaseSprite");
            baseGo.transform.SetParent(transform, false);
            _baseRenderer = baseGo.AddComponent<SpriteRenderer>();
            _baseRenderer.sortingOrder = 10;

            RefreshVisual();
            PlayPopIn();
        }

        public void SyncUnit(TowerUnit unit, int slotIndex, Vector3 worldPos, bool playPop)
        {
            Unit = unit;
            SlotIndex = slotIndex;
            if (!_isDragging)
            {
                transform.position = worldPos;
            }
            RefreshVisual();
            if (playPop)
            {
                PlayPopIn();
            }
        }

        public void RefreshVisual()
        {
            if (_baseRenderer == null || Unit == null || _catalog == null) return;

            _baseRenderer.sprite = _catalog.GetTowerSprite(Unit.Type);
            _baseRenderer.transform.localScale = new Vector3(1.04f, 1.04f, 1f);

            for (int i = 0; i < _pipRenderers.Count; i++)
            {
                if (_pipRenderers[i] != null)
                {
                    Destroy(_pipRenderers[i].gameObject);
                }
            }
            _pipRenderers.Clear();

            if (Unit.Pip >= 7)
            {
                var starGo = new GameObject("PipStar");
                starGo.transform.SetParent(transform, false);
                starGo.transform.localPosition = new Vector3(0f, -0.34f, 0f);
                starGo.transform.localScale = new Vector3(0.36f, 0.36f, 1f);
                var sr = starGo.AddComponent<SpriteRenderer>();
                sr.sprite = _catalog.PipStar;
                sr.sortingOrder = 12;
                _pipRenderers.Add(sr);
                return;
            }

            int pip = Mathf.Clamp(Unit.Pip, 1, 6);
            Vector2[] offsets = PipOffsets[pip];
            for (int i = 0; i < offsets.Length; i++)
            {
                var dotGo = new GameObject($"Pip_{i}");
                dotGo.transform.SetParent(transform, false);
                dotGo.transform.localPosition = new Vector3(offsets[i].x, offsets[i].y, 0f);
                dotGo.transform.localScale = new Vector3(0.16f, 0.16f, 1f);
                var sr = dotGo.AddComponent<SpriteRenderer>();
                sr.sprite = _catalog.PipDot;
                sr.sortingOrder = 12;
                _pipRenderers.Add(sr);
            }
        }

        public void SetDragging(bool dragging)
        {
            _isDragging = dragging;
            int baseOrder = dragging ? 30 : 10;
            int pipOrder = dragging ? 32 : 12;
            if (_baseRenderer != null) _baseRenderer.sortingOrder = baseOrder;
            for (int i = 0; i < _pipRenderers.Count; i++)
            {
                if (_pipRenderers[i] != null) _pipRenderers[i].sortingOrder = pipOrder;
            }
            transform.localScale = dragging ? new Vector3(1.16f, 1.16f, 1f) : Vector3.one;
        }

        public void PlayPopIn()
        {
            _animTimer = 0.22f;
            _animScaleBoost = 1.28f;
        }

        public void PlayAttackRecoil()
        {
            _animTimer = 0.12f;
            _animScaleBoost = 1.13f;
        }

        public void TickVisual(float dt)
        {
            if (_isDragging) return;

            if (_animTimer > 0f)
            {
                _animTimer = Mathf.Max(0f, _animTimer - dt);
                float t = _animTimer / 0.22f;
                float s = Mathf.Lerp(1f, _animScaleBoost, t);
                transform.localScale = new Vector3(s, s, 1f);
            }
            else if (Unit != null && Unit.Pip >= 7 && _pipRenderers.Count > 0 && _pipRenderers[0] != null)
            {
                float pulse = 0.36f + Mathf.Sin(Time.time * 4.5f) * 0.03f;
                _pipRenderers[0].transform.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        public void TickCombat(
            float dt,
            int powerUpLevel,
            BalloonManager balloons,
            ProjectileManager projectiles,
            SimpleVfxSpawner vfx,
            AudioManager audio = null)
        {
            if (Unit == null || _isDragging || balloons == null) return;

            _cooldownTimer -= dt;
            if (_cooldownTimer > 0f) return;

            float range = TowerStatsTable.GetRange(Unit.Type, powerUpLevel);
            BalloonEntityView target = balloons.FindTarget(transform.position, range, Unit.Targeting);
            if (target == null) return;

            _cooldownTimer = TowerStatsTable.GetCooldown(Unit.Type, powerUpLevel, Unit.Pip);
            float damage = TowerStatsTable.GetDamage(Unit.Type, powerUpLevel, Unit.Pip);
            PlayAttackRecoil();

            if (Unit.Type == TowerType.Lightning)
            {
                FireLightningChain(target, damage, powerUpLevel, balloons, vfx);
                audio?.PlayLightning();
            }
            else
            {
                projectiles.SpawnProjectile(Unit.Type, powerUpLevel, damage, transform.position, target);
            }
        }

        private void FireLightningChain(
            BalloonEntityView firstTarget,
            float damage,
            int powerUpLevel,
            BalloonManager balloons,
            SimpleVfxSpawner vfx)
        {
            int maxTargets = TowerStatsTable.GetChainTargets(powerUpLevel);
            float chainRadius = TowerStatsTable.GetChainRadius();

            _chainVisited.Clear();
            _chainPoints.Clear();
            _chainPoints.Add(transform.position);

            BalloonEntityView current = firstTarget;
            for (int step = 0; step < maxTargets && current != null; step++)
            {
                _chainVisited.Add(current.InstanceKey);
                Vector3 hitPos = current.transform.position;
                _chainPoints.Add(hitPos);

                BalloonEntityView nextTarget = null;
                if (step + 1 < maxTargets)
                {
                    balloons.FindBalloonsInRadius(hitPos, chainRadius, _chainQuery);
                    float bestDistSq = float.MaxValue;
                    for (int i = 0; i < _chainQuery.Count; i++)
                    {
                        BalloonEntityView cand = _chainQuery[i];
                        if (!_chainVisited.Contains(cand.InstanceKey))
                        {
                            float dSq = (cand.transform.position - hitPos).sqrMagnitude;
                            if (dSq < bestDistSq)
                            {
                                bestDistSq = dSq;
                                nextTarget = cand;
                            }
                        }
                    }
                }

                balloons.DamageBalloon(current, damage, false);
                current = nextTarget;
            }

            if (vfx != null)
            {
                vfx.SpawnLightningChain(_chainPoints);
            }
        }
    }
}
