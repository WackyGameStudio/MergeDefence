using System;
using System.Collections.Generic;
using MergeDefence.Core;
using UnityEngine;

namespace MergeDefence.Gameplay
{
    public sealed class BalloonManager : MonoBehaviour
    {
        private readonly List<BalloonEntityView> _active = new List<BalloonEntityView>(128);
        private Vector3[] _waypoints;
        private GameSpriteCatalog _catalog;
        private SimpleVfxSpawner _vfx;
        private Action<int> _onSpEarned;
        private Action<int> _onLifeLeaked;
        private Action<Vector3, int, bool> _onPoppedFeedback;

        public int ActiveCount => _active.Count;
        public IReadOnlyList<BalloonEntityView> ActiveBalloons => _active;

        public void Initialize(
            GameSpriteCatalog catalog,
            SimpleVfxSpawner vfx,
            Action<int> onSpEarned,
            Action<int> onLifeLeaked,
            Action<Vector3, int, bool> onPoppedFeedback = null)
        {
            _catalog = catalog;
            _vfx = vfx;
            _onSpEarned = onSpEarned;
            _onLifeLeaked = onLifeLeaked;
            _onPoppedFeedback = onPoppedFeedback;

            IReadOnlyList<GridCoord> corners = GridMapDefinition.WaypointCorners;
            _waypoints = new Vector3[corners.Count];
            for (int i = 0; i < corners.Count; i++)
            {
                (float wx, float wy) = GridMapDefinition.CellToWorld(corners[i]);
                _waypoints[i] = new Vector3(wx, wy, 0f);
            }
            // Start slightly off the left edge of WP 0 for smooth entrance
            _waypoints[0] += new Vector3(-0.6f, 0f, 0f);
            _waypoints[_waypoints.Length - 1] += new Vector3(0.6f, 0f, 0f);
        }

        public void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i] != null)
                {
                    Destroy(_active[i].gameObject);
                }
            }
            _active.Clear();
        }

        public BalloonEntityView GetActiveBoss()
        {
            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i] != null && _active[i].Tier == BalloonTier.Moab)
                {
                    return _active[i];
                }
            }
            return null;
        }

        public BalloonEntityView SpawnBalloon(
            BalloonTier tier,
            float customMoabHp = BalloonLayerLogic.MoabDefaultHp,
            int moabSplitCount = 2,
            int moabSpReward = 100)
        {
            return SpawnAtPosition(tier, customMoabHp, moabSplitCount, moabSpReward, 1, _waypoints[0], 0f);
        }

        private BalloonEntityView SpawnAtPosition(
            BalloonTier tier,
            float customMoabHp,
            int moabSplitCount,
            int moabSpReward,
            int nextWaypointIndex,
            Vector3 pos,
            float initialPathDistance)
        {
            var go = new GameObject($"Balloon_{tier}");
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<BalloonEntityView>();
            view.Initialize(_catalog, tier, customMoabHp, moabSplitCount, moabSpReward, nextWaypointIndex, pos);
            view.PathDistance = initialPathDistance;

            if (nextWaypointIndex < _waypoints.Length)
            {
                view.SetTravelDirection(_waypoints[nextWaypointIndex] - pos);
            }

            _active.Add(view);
            return view;
        }

        public void TickBalloons(float dt)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                BalloonEntityView b = _active[i];
                if (b == null)
                {
                    _active.RemoveAt(i);
                    continue;
                }

                b.TickSlow(dt);
                float remainingDist = b.GetEffectiveSpeed() * dt;
                Vector3 pos = b.transform.position;

                while (remainingDist > 0.0001f && b.WaypointIndex < _waypoints.Length)
                {
                    Vector3 target = _waypoints[b.WaypointIndex];
                    Vector3 delta = target - pos;
                    float segDist = delta.magnitude;

                    if (segDist <= 0.0001f)
                    {
                        b.WaypointIndex++;
                        continue;
                    }

                    Vector3 dir = delta / segDist;
                    b.SetTravelDirection(dir);

                    if (remainingDist >= segDist)
                    {
                        pos = target;
                        b.PathDistance += segDist;
                        remainingDist -= segDist;
                        b.WaypointIndex++;
                    }
                    else
                    {
                        pos += dir * remainingDist;
                        b.PathDistance += remainingDist;
                        remainingDist = 0f;
                    }
                }

                b.transform.position = pos;

                if (b.WaypointIndex >= _waypoints.Length)
                {
                    int lifeDmg = BalloonLayerLogic.GetLifeDamage(b.Tier);
                    _active.RemoveAt(i);
                    Destroy(b.gameObject);
                    _onLifeLeaked?.Invoke(lifeDmg);
                }
            }
        }

        public BalloonEntityView FindTarget(Vector3 origin, float range, TargetingMode mode)
        {
            float rangeSq = range * range;
            BalloonEntityView best = null;
            float bestScore = float.MinValue;

            for (int i = 0; i < _active.Count; i++)
            {
                BalloonEntityView b = _active[i];
                if (b == null) continue;

                float dSq = (b.transform.position - origin).sqrMagnitude;
                if (dSq > rangeSq) continue;

                float score;
                switch (mode)
                {
                    case TargetingMode.Strong:
                        score = (int)b.Tier * 10000f + b.CurrentHp * 10f + b.PathDistance;
                        break;
                    case TargetingMode.Close:
                        score = -dSq;
                        break;
                    default: // First
                        score = b.PathDistance;
                        break;
                }

                if (best == null || score > bestScore)
                {
                    best = b;
                    bestScore = score;
                }
            }

            return best;
        }

        public void FindBalloonsInRadius(Vector3 center, float radius, List<BalloonEntityView> results)
        {
            results.Clear();
            float rSq = radius * radius;
            for (int i = 0; i < _active.Count; i++)
            {
                BalloonEntityView b = _active[i];
                if (b == null) continue;
                if ((b.transform.position - center).sqrMagnitude <= rSq)
                {
                    results.Add(b);
                }
            }
        }

        public void FindStrongestTargets(Vector3 origin, float range, int maxCount, List<BalloonEntityView> results)
        {
            results.Clear();
            if (maxCount <= 0) return;

            float rangeSq = range * range;
            for (int i = 0; i < _active.Count; i++)
            {
                BalloonEntityView b = _active[i];
                if (b == null) continue;
                if ((b.transform.position - origin).sqrMagnitude <= rangeSq)
                {
                    results.Add(b);
                }
            }

            results.Sort((a, b) =>
            {
                float sa = (int)a.Tier * 10000f + a.CurrentHp * 10f + a.PathDistance;
                float sb = (int)b.Tier * 10000f + b.CurrentHp * 10f + b.PathDistance;
                return sb.CompareTo(sa);
            });

            if (results.Count > maxCount)
            {
                results.RemoveRange(maxCount, results.Count - maxCount);
            }
        }

        public void GetAllActiveBalloons(List<BalloonEntityView> results)
        {
            results.Clear();
            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i] != null)
                {
                    results.Add(_active[i]);
                }
            }
        }

        public void DamageBalloon(
            BalloonEntityView target,
            float rawDamage,
            bool isBombArmorBonus,
            float slowFactor = 0f,
            float slowDuration = 0f)
        {
            if (target == null) return;
            int idx = _active.IndexOf(target);
            if (idx < 0) return;

            BalloonTier prevTier = target.Tier;
            Vector3 hitPos = target.transform.position;

            DamageOutcome outcome = BalloonLayerLogic.ApplyDamage(
                target.Tier,
                target.CurrentHp,
                rawDamage,
                isBombArmorBonus,
                target.MoabSplitCount,
                target.MoabSpReward);

            if (outcome.SpEarned > 0)
            {
                _onSpEarned?.Invoke(outcome.SpEarned);
                _onPoppedFeedback?.Invoke(hitPos, outcome.SpEarned, outcome.IsDestroyed && prevTier == BalloonTier.Moab);
            }

            if (outcome.LayersPopped > 0 && _vfx != null)
            {
                Color popCol = prevTier == BalloonTier.Moab
                    ? new Color(0.22f, 0.74f, 0.97f, 1f)
                    : (prevTier == BalloonTier.Ceramic ? new Color(0.85f, 0.48f, 0.24f, 1f) : GameSpriteCatalog.GetBalloonColor(prevTier));
                _vfx.SpawnPopBurst(hitPos, popCol, prevTier == BalloonTier.Moab ? 1.1f : 0.48f);
            }

            if (outcome.IsDestroyed)
            {
                int wpIdx = target.WaypointIndex;
                float dist = target.PathDistance;
                int childCount = outcome.SplitChildCount;
                BalloonTier childTier = outcome.SplitChildTier;

                _active.RemoveAt(idx);
                Destroy(target.gameObject);

                if (childCount > 0)
                {
                    Vector3 backDir = Vector3.left;
                    if (wpIdx > 0 && wpIdx < _waypoints.Length)
                    {
                        Vector3 seg = _waypoints[wpIdx] - _waypoints[wpIdx - 1];
                        if (seg.sqrMagnitude > 0.0001f)
                        {
                            backDir = -seg.normalized;
                        }
                    }

                    for (int c = 0; c < childCount; c++)
                    {
                        float stagger = (c - (childCount - 1) * 0.5f) * 0.28f;
                        Vector3 childPos = hitPos + backDir * Mathf.Abs(stagger) + new Vector3(0f, stagger * 0.25f, 0f);
                        BalloonEntityView child = SpawnAtPosition(childTier, BalloonLayerLogic.MoabDefaultHp, 2, 100, wpIdx, childPos, dist - Mathf.Abs(stagger));
                        if (slowFactor > 0f)
                        {
                            child.ApplySlow(slowFactor, slowDuration);
                        }
                    }
                }
            }
            else
            {
                target.SetTierAndHp(outcome.ResultingTier, outcome.RemainingHp);
                if (slowFactor > 0f)
                {
                    target.ApplySlow(slowFactor, slowDuration);
                }
            }
        }
    }
}
