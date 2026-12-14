using System.Collections.Generic;
using MergeDefence.Core;
using UnityEngine;

namespace MergeDefence.Gameplay
{
    public sealed class ProjectileManager : MonoBehaviour
    {
        private sealed class ActiveProjectile
        {
            public SpriteRenderer Renderer;
            public TowerType SourceType;
            public int PowerUpLevel;
            public float Damage;
            public float RadiusMultiplier;
            public bool ForceArmorBonus;
            public float Speed;
            public float TrailTimer;
            public Color TrailColor;
            public BalloonEntityView Target;
            public Vector3 LastTargetPos;
        }

        private readonly List<ActiveProjectile> _projectiles = new List<ActiveProjectile>(64);
        private readonly List<BalloonEntityView> _splashBuffer = new List<BalloonEntityView>(32);
        private GameSpriteCatalog _catalog;
        private BalloonManager _balloons;
        private SimpleVfxSpawner _vfx;
        private AudioManager _audio;
        private CameraShake2D _shake;

        public void Initialize(
            GameSpriteCatalog catalog,
            BalloonManager balloons,
            SimpleVfxSpawner vfx,
            AudioManager audio = null,
            CameraShake2D shake = null)
        {
            _catalog = catalog;
            _balloons = balloons;
            _vfx = vfx;
            _audio = audio;
            _shake = shake;
        }

        public void ClearAll()
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                if (_projectiles[i].Renderer != null)
                {
                    Destroy(_projectiles[i].Renderer.gameObject);
                }
            }
            _projectiles.Clear();
        }

        public void SpawnProjectile(
            TowerType sourceType,
            int powerUpLevel,
            float damage,
            Vector3 startPos,
            BalloonEntityView target,
            float radiusMultiplier = 1f,
            bool forceArmorBonus = false,
            float scaleMultiplier = 1f,
            Color? customTint = null)
        {
            if (_catalog == null || target == null) return;

            var go = new GameObject($"Proj_{sourceType}");
            go.transform.SetParent(transform, false);
            go.transform.position = startPos;
            float scale = (sourceType == TowerType.Bomb ? 0.34f : 0.30f) * scaleMultiplier;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _catalog.GetProjectileSprite(sourceType);
            sr.sortingOrder = 21;
            if (customTint.HasValue)
            {
                sr.color = customTint.Value;
            }

            float speed = sourceType == TowerType.Dart ? 14f : (sourceType == TowerType.Bomb ? 9.5f : 11.5f);
            if (scaleMultiplier > 1.15f && sourceType == TowerType.Dart)
            {
                speed = 18f;
            }

            Color trailCol = customTint.HasValue ? customTint.Value : GameSpriteCatalog.GetTowerAccentColor(sourceType);
            _vfx?.SpawnMuzzleFlash(startPos, trailCol);

            _projectiles.Add(new ActiveProjectile
            {
                Renderer = sr,
                SourceType = sourceType,
                PowerUpLevel = powerUpLevel,
                Damage = damage,
                RadiusMultiplier = Mathf.Max(0.5f, radiusMultiplier),
                ForceArmorBonus = forceArmorBonus,
                Speed = speed,
                TrailTimer = 0.02f,
                TrailColor = trailCol,
                Target = target,
                LastTargetPos = target.transform.position
            });
        }

        public void TickProjectiles(float dt)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                ActiveProjectile p = _projectiles[i];
                if (p.Renderer == null)
                {
                    _projectiles.RemoveAt(i);
                    continue;
                }

                if (p.Target != null)
                {
                    p.LastTargetPos = p.Target.transform.position;
                }

                Vector3 pos = p.Renderer.transform.position;
                Vector3 toTarget = p.LastTargetPos - pos;
                float dist = toTarget.magnitude;
                float step = p.Speed * dt;

                if (dist > 0.001f)
                {
                    float angle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
                    p.Renderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                }

                if (dist <= step || dist <= 0.18f)
                {
                    Impact(p);
                    Destroy(p.Renderer.gameObject);
                    _projectiles.RemoveAt(i);
                }
                else
                {
                    Vector3 nextPos = pos + (toTarget / dist) * step;
                    p.Renderer.transform.position = nextPos;
                    p.TrailTimer -= dt;
                    if (p.TrailTimer <= 0f)
                    {
                        p.TrailTimer = 0.032f;
                        _vfx?.SpawnTrailDot(nextPos, p.TrailColor, p.SourceType == TowerType.Bomb ? 0.13f : 0.09f);
                    }
                }
            }
        }

        private void Impact(ActiveProjectile p)
        {
            if (_balloons == null) return;

            if (p.SourceType == TowerType.Bomb)
            {
                float radius = TowerStatsTable.GetSplashRadius(TowerType.Bomb, p.PowerUpLevel) * p.RadiusMultiplier;
                _balloons.FindBalloonsInRadius(p.LastTargetPos, radius, _splashBuffer);
                for (int i = 0; i < _splashBuffer.Count; i++)
                {
                    _balloons.DamageBalloon(_splashBuffer[i], p.Damage, DamageSourceType.Explosive);
                }
                if (_vfx != null)
                {
                    _vfx.SpawnExplosionRing(p.LastTargetPos, radius, new Color(1f, 0.45f, 0.22f, 0.85f));
                }
                _audio?.PlayBomb();
                _shake?.Shake(p.RadiusMultiplier > 1.15f ? 0.10f : 0.06f, 0.12f);
            }
            else if (p.SourceType == TowerType.Ice)
            {
                float radius = TowerStatsTable.GetSplashRadius(TowerType.Ice, p.PowerUpLevel) * p.RadiusMultiplier;
                float slowDur = TowerStatsTable.GetSlowDuration(p.PowerUpLevel);
                _balloons.FindBalloonsInRadius(p.LastTargetPos, radius, _splashBuffer);
                for (int i = 0; i < _splashBuffer.Count; i++)
                {
                    BalloonEntityView b = _splashBuffer[i];
                    float slow = TowerStatsTable.GetSlowFactor(p.PowerUpLevel, b.Tier);
                    _balloons.DamageBalloon(b, p.Damage, DamageSourceType.Frost, slow, slowDur);
                }
                if (_vfx != null)
                {
                    _vfx.SpawnExplosionRing(p.LastTargetPos, radius, new Color(0.25f, 0.88f, 1f, 0.85f));
                }
                _audio?.PlayIce();
            }
            else
            {
                if (p.Target != null)
                {
                    DamageSourceType src = p.ForceArmorBonus ? DamageSourceType.Piercing : DamageSourceType.Physical;
                    _balloons.DamageBalloon(p.Target, p.Damage, src);
                }
            }
        }
    }
}
