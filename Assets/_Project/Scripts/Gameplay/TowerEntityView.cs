using System.Collections.Generic;
using MergeDefence.Core;
using UnityEngine;

namespace MergeDefence.Gameplay
{
    public interface ITowerSkillHost
    {
        void GrantSkillBonusSp(Vector3 worldPos, int amount, string label);
        void BuffNearbyTowers(Vector3 center, float radius, float bonusSpeed, float duration);
        void NotifySkillTriggered(Vector3 worldPos, string skillName, Color color);
        void TriggerCameraShake(float intensity, float duration);
    }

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

        private static readonly Color SkillReadyColor = new Color(0.28f, 0.96f, 0.52f, 1f);
        private static readonly Color SkillChargingColor = new Color(0.25f, 0.30f, 0.38f, 0.85f);

        private readonly List<SpriteRenderer> _pipRenderers = new List<SpriteRenderer>(6);
        private readonly SpriteRenderer[] _skillDots = new SpriteRenderer[TowerSkillDatabase.SkillSlotsPerTower];
        private readonly float[] _skillTimers = new float[TowerSkillDatabase.SkillSlotsPerTower];

        private readonly List<BalloonEntityView> _chainQuery = new List<BalloonEntityView>(24);
        private readonly HashSet<int> _chainVisited = new HashSet<int>();
        private readonly List<Vector3> _chainPoints = new List<Vector3>(8);
        private readonly List<BalloonEntityView> _skillTargets = new List<BalloonEntityView>(64);

        private GameSpriteCatalog _catalog;
        private SpriteRenderer _baseRenderer;
        private SpriteRenderer _shadowRenderer;
        private SpriteRenderer _buffAuraRenderer;
        private SpriteRenderer _primeStarBadge;
        private float _cooldownTimer;
        private float _animTimer;
        private float _animDuration = 0.22f;
        private bool _animIsPopIn;
        private bool _animIsMagnetSnap;
        private bool _isDragging;
        private bool _isMagnetAnimating;
        private bool _isOnPrimeSlot;
        private int _lastPip = -1;

        private float _speedBuffBonus;
        private float _speedBuffTimer;

        private static float BaseUnitScale => GridMapDefinition.TileSize / 1.25f;

        public TowerUnit Unit { get; private set; }
        public int SlotIndex { get; private set; }

        public void Initialize(GameSpriteCatalog catalog, TowerUnit unit, int slotIndex, Vector3 worldPos)
        {
            _catalog = catalog;
            Unit = unit;
            SlotIndex = slotIndex;
            transform.position = worldPos;
            transform.localScale = new Vector3(BaseUnitScale, BaseUnitScale, 1f);

            var baseGo = new GameObject("BaseSprite");
            baseGo.transform.SetParent(transform, false);
            _baseRenderer = baseGo.AddComponent<SpriteRenderer>();
            _baseRenderer.sortingOrder = 10;

            if (_catalog != null && _catalog.PipDot != null)
            {
                var shadowGo = new GameObject("GroundShadow");
                shadowGo.transform.SetParent(transform, false);
                shadowGo.transform.localPosition = new Vector3(0.03f, -0.43f, 0f);
                shadowGo.transform.localScale = new Vector3(0.84f, 0.34f, 1f);
                _shadowRenderer = shadowGo.AddComponent<SpriteRenderer>();
                _shadowRenderer.sprite = _catalog.PipDot;
                _shadowRenderer.color = new Color(0.04f, 0.08f, 0.05f, 0.44f);
                _shadowRenderer.sortingOrder = 8;
            }

            if (_catalog != null && _catalog.RangeCircle != null)
            {
                var auraGo = new GameObject("BuffAura");
                auraGo.transform.SetParent(transform, false);
                auraGo.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
                _buffAuraRenderer = auraGo.AddComponent<SpriteRenderer>();
                _buffAuraRenderer.sprite = _catalog.RangeCircle;
                _buffAuraRenderer.color = new Color(0.99f, 0.85f, 0.25f, 0.72f);
                _buffAuraRenderer.sortingOrder = 9;
                _buffAuraRenderer.enabled = false;
            }

            if (_catalog != null && _catalog.PipStar != null)
            {
                var badgeGo = new GameObject("PrimeBuffBadge");
                badgeGo.transform.SetParent(transform, false);
                badgeGo.transform.localPosition = new Vector3(0.36f, 0.36f, 0f);
                badgeGo.transform.localScale = new Vector3(0.22f, 0.22f, 1f);
                _primeStarBadge = badgeGo.AddComponent<SpriteRenderer>();
                _primeStarBadge.sprite = _catalog.PipStar;
                _primeStarBadge.color = new Color(0.969f, 0.820f, 0.329f, 1f);
                _primeStarBadge.sortingOrder = 15;
                _primeStarBadge.enabled = false;
            }

            ResetSkillTimersForPip(unit != null ? unit.Pip : 1);
            RefreshVisual();
            PlayPopIn();
        }

        public void SyncUnit(TowerUnit unit, int slotIndex, Vector3 worldPos, bool playPop)
        {
            int newPip = unit != null ? unit.Pip : 1;
            bool pipChanged = newPip != _lastPip;
            Unit = unit;
            SlotIndex = slotIndex;
            if (!_isDragging)
            {
                transform.position = worldPos;
            }
            if (pipChanged)
            {
                ResetSkillTimersForPip(newPip);
            }
            RefreshVisual();
            if (playPop)
            {
                PlayPopIn();
            }
        }

        public void SetPrimeBuffVisual(bool isPrime)
        {
            _isOnPrimeSlot = isPrime;
            if (_primeStarBadge != null)
            {
                _primeStarBadge.enabled = isPrime;
            }
            if (_buffAuraRenderer != null)
            {
                _buffAuraRenderer.enabled = _speedBuffTimer > 0f || _isOnPrimeSlot || (Unit != null && Unit.Pip >= 5);
            }
        }

        public float GetSkillRemainingCooldown(int slotIdx)
        {
            if (slotIdx < 0 || slotIdx >= _skillTimers.Length) return 0f;
            return Mathf.Max(0f, _skillTimers[slotIdx]);
        }

        public float GetSkillMaxCooldown(int slotIdx, int pip)
        {
            return TowerSkillDatabase.GetEffectiveCooldown(Unit != null ? Unit.Type : TowerType.Dart, slotIdx, pip);
        }

        public void ApplySpeedBuff(float bonusRate, float duration)
        {
            if (bonusRate <= 0f || duration <= 0f) return;
            if (bonusRate >= _speedBuffBonus)
            {
                _speedBuffBonus = bonusRate;
                _speedBuffTimer = Mathf.Max(_speedBuffTimer, duration);
            }
            else
            {
                _speedBuffTimer = Mathf.Max(_speedBuffTimer, duration * 0.5f);
            }
            if (_buffAuraRenderer != null) _buffAuraRenderer.enabled = true;
        }

        private void ResetSkillTimersForPip(int pip)
        {
            _lastPip = pip;
            for (int s = 0; s < TowerSkillDatabase.SkillSlotsPerTower; s++)
            {
                _skillTimers[s] = 1.6f + s * 1.1f;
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
            }
            else
            {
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

            if (_buffAuraRenderer != null)
            {
                _buffAuraRenderer.enabled = _speedBuffTimer > 0f || _isOnPrimeSlot || Unit.Pip >= 5;
            }

            RefreshSkillIndicatorDots();
        }

        private void RefreshSkillIndicatorDots()
        {
            int unlocked = Unit != null ? TowerSkillDatabase.GetUnlockedSkillCount(Unit.Pip) : 0;
            for (int s = 0; s < TowerSkillDatabase.SkillSlotsPerTower; s++)
            {
                if (_skillDots[s] == null && _catalog != null && _catalog.PipDot != null)
                {
                    var go = new GameObject($"SkillDot_{s}");
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3((s - 1) * 0.18f, 0.48f, 0f);
                    go.transform.localScale = new Vector3(0.11f, 0.11f, 1f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = _catalog.PipDot;
                    sr.sortingOrder = 14;
                    _skillDots[s] = sr;
                }

                if (_skillDots[s] != null)
                {
                    bool active = s < unlocked;
                    _skillDots[s].enabled = active;
                    if (active)
                    {
                        _skillDots[s].color = _skillTimers[s] <= 0.05f ? SkillReadyColor : SkillChargingColor;
                    }
                }
            }
        }

        public void SetDragging(bool dragging)
        {
            _isDragging = dragging;
            int baseOrder = dragging ? 30 : 10;
            int pipOrder = dragging ? 32 : 12;
            if (_baseRenderer != null) _baseRenderer.sortingOrder = baseOrder;
            if (_shadowRenderer != null) _shadowRenderer.enabled = !dragging;
            for (int i = 0; i < _pipRenderers.Count; i++)
            {
                if (_pipRenderers[i] != null) _pipRenderers[i].sortingOrder = pipOrder;
            }
            for (int s = 0; s < _skillDots.Length; s++)
            {
                if (_skillDots[s] != null) _skillDots[s].sortingOrder = dragging ? 34 : 14;
            }
            float unitScale = BaseUnitScale;
            transform.localScale = dragging ? new Vector3(unitScale * 1.16f, unitScale * 1.16f, 1f) : new Vector3(unitScale, unitScale, 1f);
        }

        public void PlayPopIn()
        {
            _animIsPopIn = true;
            _animIsMagnetSnap = false;
            _animDuration = 0.28f;
            _animTimer = _animDuration;
        }

        public void PlayMagnetSnapImpact()
        {
            _animIsPopIn = false;
            _animIsMagnetSnap = true;
            _animDuration = 0.24f;
            _animTimer = _animDuration;
        }

        public void PlayAttackRecoil()
        {
            if ((_animIsPopIn || _animIsMagnetSnap) && _animTimer > 0.08f) return;
            _animIsPopIn = false;
            _animIsMagnetSnap = false;
            _animDuration = 0.13f;
            _animTimer = _animDuration;
        }

        public void SetMagnetAnimating(bool active, bool elevated)
        {
            _isMagnetAnimating = active;
            bool raise = active && elevated;
            int baseOrder = raise ? 32 : 10;
            int pipOrder = raise ? 34 : 12;
            if (_baseRenderer != null) _baseRenderer.sortingOrder = baseOrder;
            if (_shadowRenderer != null) _shadowRenderer.enabled = !active;
            if (_primeStarBadge != null) _primeStarBadge.sortingOrder = raise ? 37 : 15;
            for (int i = 0; i < _pipRenderers.Count; i++)
            {
                if (_pipRenderers[i] != null) _pipRenderers[i].sortingOrder = pipOrder;
            }
            for (int s = 0; s < _skillDots.Length; s++)
            {
                if (_skillDots[s] != null) _skillDots[s].sortingOrder = raise ? 36 : 14;
            }
            if (!active)
            {
                transform.rotation = Quaternion.identity;
                transform.localScale = new Vector3(BaseUnitScale, BaseUnitScale, 1f);
            }
        }

        public void ApplyMagnetTransform(Vector3 worldPos, float scaleX, float scaleY, float angleDeg)
        {
            float unitScale = BaseUnitScale;
            transform.position = worldPos;
            transform.localScale = new Vector3(scaleX * unitScale, scaleY * unitScale, 1f);
            transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
        }

        public void TickVisual(float dt)
        {
            if (_isDragging || _isMagnetAnimating) return;

            float unitScale = BaseUnitScale;
            if (_animTimer > 0f)
            {
                _animTimer = Mathf.Max(0f, _animTimer - dt);
                float progress = 1f - (_animTimer / Mathf.Max(0.001f, _animDuration));
                if (_animIsPopIn)
                {
                    float s = Mathf.LerpUnclamped(0.45f, 1.0f, Ease.OutBack(progress)) * unitScale;
                    transform.localScale = new Vector3(s, s, 1f);
                }
                else if (_animIsMagnetSnap)
                {
                    float decay = Mathf.Exp(-progress * 5.2f);
                    float wave = Mathf.Cos(progress * Mathf.PI * 2.5f);
                    float sx = (1f + 0.28f * decay * wave) * unitScale;
                    float sy = (1f - 0.24f * decay * wave) * unitScale;
                    transform.localScale = new Vector3(sx, sy, 1f);
                }
                else
                {
                    float punch = Mathf.Sin(progress * Mathf.PI);
                    transform.localScale = new Vector3((1f + 0.14f * punch) * unitScale, (1f - 0.11f * punch) * unitScale, 1f);
                }
            }
            else
            {
                float breath = Mathf.Sin(Time.unscaledTime * 2.6f + SlotIndex * 0.72f);
                transform.localScale = new Vector3((1f + breath * 0.018f) * unitScale, (1f - breath * 0.018f) * unitScale, 1f);

                if (Unit != null && Unit.Pip >= 7 && _pipRenderers.Count > 0 && _pipRenderers[0] != null)
                {
                    float pulse = 0.36f + Mathf.Sin(Time.unscaledTime * 4.5f) * 0.035f;
                    _pipRenderers[0].transform.localScale = new Vector3(pulse, pulse, 1f);
                }
            }

            if (_buffAuraRenderer != null && _buffAuraRenderer.enabled)
            {
                bool hasSpeedBuff = _speedBuffTimer > 0f;
                float freq = hasSpeedBuff ? 6.5f : 3.0f;
                float a = (hasSpeedBuff ? 0.42f : 0.20f) + 0.18f * Mathf.Sin(Time.unscaledTime * freq + SlotIndex * 0.5f);
                _buffAuraRenderer.color = hasSpeedBuff
                    ? new Color(0.42f, 0.94f, 1f, a)
                    : new Color(0.99f, 0.85f, 0.25f, a);
            }
        }

        public void TickCombat(
            float dt,
            int powerUpLevel,
            BalloonManager balloons,
            ProjectileManager projectiles,
            SimpleVfxSpawner vfx,
            AudioManager audio = null,
            ITowerSkillHost skillHost = null,
            bool isPrimeSlot = false)
        {
            if (Unit == null || _isDragging || _isMagnetAnimating || balloons == null) return;

            if (_speedBuffTimer > 0f)
            {
                _speedBuffTimer -= dt;
                if (_speedBuffTimer <= 0f)
                {
                    _speedBuffTimer = 0f;
                    _speedBuffBonus = 0f;
                    if (_buffAuraRenderer != null) _buffAuraRenderer.enabled = _isOnPrimeSlot || Unit.Pip >= 5;
                }
            }

            float speedFactor = 1f + _speedBuffBonus + (isPrimeSlot ? TowerStatsTable.PrimeAttackSpeedBonus : 0f);
            float range = TowerStatsTable.GetRange(Unit.Type, powerUpLevel, isPrimeSlot);
            float baseDamage = TowerStatsTable.GetDamage(Unit.Type, powerUpLevel, Unit.Pip, isPrimeSlot);

            // 1. Tick unlocked 3/4/5-Pip Skills
            int unlockedSkills = TowerSkillDatabase.GetUnlockedSkillCount(Unit.Pip);
            for (int s = 0; s < unlockedSkills; s++)
            {
                if (_skillTimers[s] > 0f)
                {
                    _skillTimers[s] = Mathf.Max(0f, _skillTimers[s] - dt);
                }

                if (_skillTimers[s] <= 0f)
                {
                    if (TryCastSkill(s, powerUpLevel, range, baseDamage, balloons, projectiles, vfx, audio, skillHost))
                    {
                        _skillTimers[s] = TowerSkillDatabase.GetEffectiveCooldown(Unit.Type, s, Unit.Pip);
                    }
                }

                if (_skillDots[s] != null)
                {
                    _skillDots[s].color = _skillTimers[s] <= 0.05f ? SkillReadyColor : SkillChargingColor;
                }
            }

            // 2. Basic Attack
            _cooldownTimer -= dt * speedFactor;
            if (_cooldownTimer > 0f) return;

            BalloonEntityView target = balloons.FindTarget(transform.position, range, Unit.Targeting);
            if (target == null) return;

            _cooldownTimer = TowerStatsTable.GetCooldown(Unit.Type, powerUpLevel, Unit.Pip);
            PlayAttackRecoil();

            if (Unit.Type == TowerType.Lightning)
            {
                FireLightningChain(target, baseDamage, TowerStatsTable.GetChainTargets(powerUpLevel), balloons, vfx);
                audio?.PlayLightning();
            }
            else
            {
                projectiles.SpawnProjectile(Unit.Type, powerUpLevel, baseDamage, transform.position, target);
            }
        }

        private bool TryCastSkill(
            int slotIdx,
            int powerUpLevel,
            float range,
            float baseDamage,
            BalloonManager balloons,
            ProjectileManager projectiles,
            SimpleVfxSpawner vfx,
            AudioManager audio,
            ITowerSkillHost skillHost)
        {
            TowerSkillDefinition def = TowerSkillDatabase.GetSkill(Unit.Type, slotIdx);
            Color accent = GameSpriteCatalog.GetTowerAccentColor(Unit.Type);

            switch (Unit.Type)
            {
                case TowerType.Dart:
                    return CastDartSkill(slotIdx, def, powerUpLevel, range, baseDamage, balloons, projectiles, vfx, audio, skillHost, accent);
                case TowerType.Bomb:
                    return CastBombSkill(slotIdx, def, powerUpLevel, range, baseDamage, balloons, projectiles, vfx, audio, skillHost, accent);
                case TowerType.Ice:
                    return CastIceSkill(slotIdx, def, powerUpLevel, range, baseDamage, balloons, vfx, audio, skillHost, accent);
                case TowerType.Lightning:
                    return CastLightningSkill(slotIdx, def, powerUpLevel, range, baseDamage, balloons, vfx, audio, skillHost, accent);
                case TowerType.Joker:
                    return CastJokerSkill(slotIdx, def, powerUpLevel, range, baseDamage, balloons, projectiles, vfx, audio, skillHost, accent);
                default:
                    return false;
            }
        }

        private bool CastDartSkill(
            int slotIdx,
            TowerSkillDefinition def,
            int lv,
            float range,
            float baseDamage,
            BalloonManager balloons,
            ProjectileManager projectiles,
            SimpleVfxSpawner vfx,
            AudioManager audio,
            ITowerSkillHost skillHost,
            Color accent)
        {
            if (slotIdx == 0) // Triple Volley
            {
                balloons.FindStrongestTargets(transform.position, range, 3, _skillTargets);
                if (_skillTargets.Count == 0) return false;
                for (int i = 0; i < TowerSkillDatabase.DartTripleVolleyCount; i++)
                {
                    BalloonEntityView t = _skillTargets[i % _skillTargets.Count];
                    projectiles.SpawnProjectile(TowerType.Dart, lv, baseDamage * TowerSkillDatabase.DartTripleVolleyDmgMult, transform.position, t, 1f, false, 1.1f, Color.white);
                }
            }
            else if (slotIdx == 1) // Piercing Crit
            {
                balloons.FindStrongestTargets(transform.position, range * 1.15f, 1, _skillTargets);
                if (_skillTargets.Count == 0) return false;
                projectiles.SpawnProjectile(TowerType.Dart, lv, baseDamage * TowerSkillDatabase.DartPiercingCritDmgMult, transform.position, _skillTargets[0], 1f, true, 1.45f, new Color(1f, 0.90f, 0.35f, 1f));
            }
            else // Arrow Rain
            {
                balloons.FindStrongestTargets(transform.position, range * 1.35f, TowerSkillDatabase.DartArrowRainCount, _skillTargets);
                if (_skillTargets.Count == 0) return false;
                for (int i = 0; i < TowerSkillDatabase.DartArrowRainCount; i++)
                {
                    BalloonEntityView t = _skillTargets[i % _skillTargets.Count];
                    projectiles.SpawnProjectile(TowerType.Dart, lv, baseDamage * TowerSkillDatabase.DartArrowRainDmgMult, transform.position, t, 1f, false, 1.15f, new Color(0.60f, 0.85f, 1f, 1f));
                }
            }

            PlayAttackRecoil();
            vfx?.SpawnPopBurst(transform.position, accent, 0.65f);
            audio?.PlaySummon();
            NotifyLocalizedSkill(skillHost, TowerType.Dart, slotIdx, def, accent);
            return true;
        }

        private bool CastBombSkill(
            int slotIdx,
            TowerSkillDefinition def,
            int lv,
            float range,
            float baseDamage,
            BalloonManager balloons,
            ProjectileManager projectiles,
            SimpleVfxSpawner vfx,
            AudioManager audio,
            ITowerSkillHost skillHost,
            Color accent)
        {
            if (slotIdx == 0) // Cluster Mine
            {
                BalloonEntityView t = balloons.FindTarget(transform.position, range, Unit.Targeting);
                if (t == null) return false;
                projectiles.SpawnProjectile(TowerType.Bomb, lv, baseDamage * TowerSkillDatabase.BombClusterMineDmgMult, transform.position, t, 1.30f, true, 1.25f, new Color(1f, 0.72f, 0.35f, 1f));
            }
            else if (slotIdx == 1) // Armor Breaker
            {
                balloons.FindStrongestTargets(transform.position, range, 1, _skillTargets);
                if (_skillTargets.Count == 0) return false;
                projectiles.SpawnProjectile(TowerType.Bomb, lv, baseDamage * TowerSkillDatabase.BombArmorBreakerDmgMult, transform.position, _skillTargets[0], 1.15f, true, 1.40f, new Color(1f, 0.45f, 0.25f, 1f));
            }
            else // Mega Nuke
            {
                balloons.FindStrongestTargets(transform.position, range * 1.2f, 1, _skillTargets);
                if (_skillTargets.Count == 0) return false;
                Vector3 center = _skillTargets[0].transform.position;
                balloons.FindBalloonsInRadius(center, 3.2f, _skillTargets);
                for (int i = 0; i < _skillTargets.Count; i++)
                {
                    balloons.DamageBalloon(_skillTargets[i], baseDamage * TowerSkillDatabase.BombMegaNukeDmgMult, DamageSourceType.Explosive);
                }
                vfx?.SpawnExplosionRing(center, 3.2f, new Color(1f, 0.38f, 0.16f, 0.92f));
                audio?.PlayBomb();
                skillHost?.TriggerCameraShake(0.14f, 0.22f);
            }

            PlayAttackRecoil();
            vfx?.SpawnPopBurst(transform.position, accent, 0.65f);
            NotifyLocalizedSkill(skillHost, TowerType.Bomb, slotIdx, def, accent);
            return true;
        }

        private bool CastIceSkill(
            int slotIdx,
            TowerSkillDefinition def,
            int lv,
            float range,
            float baseDamage,
            BalloonManager balloons,
            SimpleVfxSpawner vfx,
            AudioManager audio,
            ITowerSkillHost skillHost,
            Color accent)
        {
            if (slotIdx == 0) // Frost Nova
            {
                balloons.FindBalloonsInRadius(transform.position, range, _skillTargets);
                if (_skillTargets.Count == 0) return false;
                for (int i = 0; i < _skillTargets.Count; i++)
                {
                    BalloonEntityView b = _skillTargets[i];
                    float slow = 0.55f * (1f - BalloonLayerLogic.GetSlowResistance(b.Tier));
                    balloons.DamageBalloon(b, baseDamage * TowerSkillDatabase.IceFrostNovaDmgMult, DamageSourceType.Frost, slow, 3.0f);
                }
                vfx?.SpawnExplosionRing(transform.position, range, new Color(0.25f, 0.92f, 1f, 0.85f));
            }
            else if (slotIdx == 1) // Deep Freeze
            {
                balloons.FindStrongestTargets(transform.position, range, 1, _skillTargets);
                if (_skillTargets.Count == 0) return false;
                Vector3 center = _skillTargets[0].transform.position;
                balloons.FindBalloonsInRadius(center, 1.6f, _skillTargets);
                for (int i = 0; i < _skillTargets.Count; i++)
                {
                    BalloonEntityView b = _skillTargets[i];
                    float slow = 0.90f * (1f - BalloonLayerLogic.GetSlowResistance(b.Tier));
                    balloons.DamageBalloon(b, baseDamage * TowerSkillDatabase.IceDeepFreezeDmgMult, DamageSourceType.Frost, slow, 2.2f);
                }
                vfx?.SpawnExplosionRing(center, 1.6f, new Color(0.45f, 0.96f, 1f, 0.92f));
            }
            else // Blizzard Storm (all balloons on track)
            {
                balloons.GetAllActiveBalloons(_skillTargets);
                if (_skillTargets.Count == 0) return false;
                for (int i = 0; i < _skillTargets.Count; i++)
                {
                    BalloonEntityView b = _skillTargets[i];
                    float slow = 0.50f * (1f - BalloonLayerLogic.GetSlowResistance(b.Tier));
                    balloons.DamageBalloon(b, baseDamage * TowerSkillDatabase.IceBlizzardStormDmgMult, DamageSourceType.Frost, slow, 3.5f);
                }
                vfx?.SpawnExplosionRing(transform.position, 4.5f, new Color(0.40f, 0.94f, 1f, 0.78f));
            }

            PlayAttackRecoil();
            audio?.PlayIce();
            NotifyLocalizedSkill(skillHost, TowerType.Ice, slotIdx, def, accent);
            return true;
        }

        private bool CastLightningSkill(
            int slotIdx,
            TowerSkillDefinition def,
            int lv,
            float range,
            float baseDamage,
            BalloonManager balloons,
            SimpleVfxSpawner vfx,
            AudioManager audio,
            ITowerSkillHost skillHost,
            Color accent)
        {
            if (slotIdx == 0) // Forked Arc
            {
                BalloonEntityView t = balloons.FindTarget(transform.position, range, Unit.Targeting);
                if (t == null) return false;
                FireLightningChain(t, baseDamage * TowerSkillDatabase.LightningForkedArcDmgMult, TowerStatsTable.GetChainTargets(lv) + 3, balloons, vfx);
                audio?.PlayLightning();
            }
            else if (slotIdx == 1) // Overcharge
            {
                if (balloons.ActiveCount == 0) return false;
                ApplySpeedBuff(0.65f, 4.0f);
                vfx?.SpawnExplosionRing(transform.position, 1.2f, new Color(1f, 0.92f, 0.28f, 0.90f));
                audio?.PlayJokerCopy();
            }
            else // Thunderstorm (5 targets anywhere on track)
            {
                balloons.FindStrongestTargets(transform.position, 50f, 5, _skillTargets);
                if (_skillTargets.Count == 0) return false;
                _chainPoints.Clear();
                _chainPoints.Add(transform.position);
                for (int i = 0; i < _skillTargets.Count; i++)
                {
                    BalloonEntityView b = _skillTargets[i];
                    if (b == null) continue;
                    _chainPoints.Add(b.transform.position);
                    balloons.DamageBalloon(b, baseDamage * TowerSkillDatabase.LightningThunderstormDmgMult, DamageSourceType.Electric);
                }
                vfx?.SpawnLightningChain(_chainPoints);
                audio?.PlayLightning();
                skillHost?.TriggerCameraShake(0.09f, 0.16f);
            }

            PlayAttackRecoil();
            NotifyLocalizedSkill(skillHost, TowerType.Lightning, slotIdx, def, accent);
            return true;
        }

        private bool CastJokerSkill(
            int slotIdx,
            TowerSkillDefinition def,
            int lv,
            float range,
            float baseDamage,
            BalloonManager balloons,
            ProjectileManager projectiles,
            SimpleVfxSpawner vfx,
            AudioManager audio,
            ITowerSkillHost skillHost,
            Color accent)
        {
            if (slotIdx == 0) // Lucky Coin
            {
                if (balloons.ActiveCount == 0) return false;
                int bonus = TowerSkillDatabase.JokerLuckyCoinBaseSp + (lv - 1) * TowerSkillDatabase.JokerLuckyCoinSpPerLv;
                skillHost?.GrantSkillBonusSp(
                    transform.position,
                    bonus,
                    GameLocalization.L($"행운 +{bonus} SP!", $"LUCKY +{bonus} SP!"));
                vfx?.SpawnPopBurst(transform.position, new Color(0.99f, 0.86f, 0.25f, 1f), 0.75f);
                audio?.PlayJokerCopy();
            }
            else if (slotIdx == 1) // Wild Volley
            {
                int roll = Random.Range(0, 3);
                if (roll == 0)
                {
                    BalloonEntityView t = balloons.FindTarget(transform.position, range, Unit.Targeting);
                    if (t == null) return false;
                    projectiles.SpawnProjectile(TowerType.Bomb, lv, baseDamage * TowerSkillDatabase.JokerWildBombDmgMult, transform.position, t, 1.25f, true, 1.25f, accent);
                }
                else if (roll == 1)
                {
                    balloons.FindBalloonsInRadius(transform.position, range, _skillTargets);
                    if (_skillTargets.Count == 0) return false;
                    for (int i = 0; i < _skillTargets.Count; i++)
                    {
                        BalloonEntityView b = _skillTargets[i];
                        float slow = 0.50f * (1f - BalloonLayerLogic.GetSlowResistance(b.Tier));
                        balloons.DamageBalloon(b, baseDamage * TowerSkillDatabase.JokerWildIceDmgMult, DamageSourceType.Frost, slow, 2.8f);
                    }
                    vfx?.SpawnExplosionRing(transform.position, range, new Color(0.55f, 0.88f, 1f, 0.85f));
                    audio?.PlayIce();
                }
                else
                {
                    BalloonEntityView t = balloons.FindTarget(transform.position, range, Unit.Targeting);
                    if (t == null) return false;
                    FireLightningChain(t, baseDamage * TowerSkillDatabase.JokerWildLightningDmgMult, 5, balloons, vfx);
                    audio?.PlayLightning();
                }
                NotifyLocalizedSkill(skillHost, TowerType.Joker, slotIdx, def, accent);
            }
            else // Jackpot Aura
            {
                if (balloons.ActiveCount == 0) return false;
                skillHost?.BuffNearbyTowers(transform.position, 2.75f, 0.50f, 4.5f);
                skillHost?.GrantSkillBonusSp(
                    transform.position,
                    TowerSkillDatabase.JokerJackpotAuraSp,
                    GameLocalization.L($"잭팟 +{TowerSkillDatabase.JokerJackpotAuraSp} SP!", $"JACKPOT +{TowerSkillDatabase.JokerJackpotAuraSp} SP!"));
                vfx?.SpawnExplosionRing(transform.position, 2.75f, new Color(0.85f, 0.55f, 0.99f, 0.85f));
                audio?.PlayJokerCopy();
            }

            PlayAttackRecoil();
            return true;
        }

        private void NotifyLocalizedSkill(
            ITowerSkillHost skillHost,
            TowerType type,
            int slotIdx,
            TowerSkillDefinition def,
            Color accent)
        {
            string label = GameLocalization.IsKorean
                ? GameLocalization.GetSkillName(type, slotIdx) + "!"
                : def.Name.ToUpper() + "!";
            skillHost?.NotifySkillTriggered(transform.position, label, accent);
        }

        private void FireLightningChain(
            BalloonEntityView firstTarget,
            float damage,
            int maxTargets,
            BalloonManager balloons,
            SimpleVfxSpawner vfx)
        {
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

                balloons.DamageBalloon(current, damage, DamageSourceType.Electric);
                current = nextTarget;
            }

            if (vfx != null)
            {
                vfx.SpawnLightningChain(_chainPoints);
            }
        }
    }
}
