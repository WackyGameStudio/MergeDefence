using MergeDefence.Core;
using UnityEngine;

namespace MergeDefence.Gameplay
{
    public sealed class BalloonEntityView : MonoBehaviour
    {
        private static int _nextKey = 1;
        private static Sprite _solidPixelSprite;

        private GameSpriteCatalog _catalog;
        private SpriteRenderer _spriteRenderer;
        private SpriteRenderer _hpBg;
        private SpriteRenderer _hpFill;
        private Transform _hpBarRoot;

        public int InstanceKey { get; private set; }
        public BalloonTier Tier { get; private set; }
        public float CurrentHp { get; private set; }
        public float MaxHp { get; private set; }
        public int WaypointIndex { get; set; }
        public float PathDistance { get; set; }
        public float SlowFactor { get; private set; }
        public float SlowTimer { get; private set; }
        public int MoabSplitCount { get; private set; }
        public int MoabSpReward { get; private set; }

        public void Initialize(
            GameSpriteCatalog catalog,
            BalloonTier tier,
            float customBossHp,
            int bossSplitCount,
            int bossSpReward,
            int startWaypointIndex,
            Vector3 startPos)
        {
            _catalog = catalog;
            InstanceKey = _nextKey++;
            Tier = tier;
            MaxHp = BalloonLayerLogic.GetInitialHp(tier, customBossHp);
            CurrentHp = MaxHp;
            WaypointIndex = startWaypointIndex;
            MoabSplitCount = bossSplitCount;
            MoabSpReward = bossSpReward;

            transform.position = startPos;

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(transform, false);
            _spriteRenderer = bodyGo.AddComponent<SpriteRenderer>();
            _spriteRenderer.sortingOrder = BalloonLayerLogic.IsBoss(tier) ? 18 : 16;

            BuildHpBar();
            RefreshAppearance();
        }

        public void SetTierAndHp(BalloonTier tier, float newHp)
        {
            Tier = tier;
            CurrentHp = newHp;
            if (BalloonLayerLogic.HasShellHp(tier) && !BalloonLayerLogic.IsBoss(tier))
            {
                MaxHp = BalloonLayerLogic.GetInitialHp(tier);
            }
            RefreshAppearance();
        }

        public void ApplySlow(float factor, float duration)
        {
            if (factor <= 0f || duration <= 0f) return;
            if (factor >= SlowFactor)
            {
                SlowFactor = factor;
                SlowTimer = Mathf.Max(SlowTimer, duration);
            }
            else
            {
                SlowTimer = Mathf.Max(SlowTimer, duration * 0.5f);
            }
            RefreshColorTint();
        }

        public void TickSlowAndRegen(float dt)
        {
            if (SlowTimer > 0f)
            {
                SlowTimer -= dt;
                if (SlowTimer <= 0f)
                {
                    SlowTimer = 0f;
                    SlowFactor = 0f;
                    RefreshColorTint();
                }
            }

            float regen = BalloonLayerLogic.GetRegenRatePerSecond(Tier, SlowTimer > 0f);
            if (regen > 0f && CurrentHp < MaxHp)
            {
                CurrentHp = Mathf.Min(MaxHp, CurrentHp + regen * dt);
                RefreshHpBar();
            }
        }

        public float GetEffectiveSpeed()
        {
            return BalloonLayerLogic.GetMoveSpeed(Tier) * (1f - Mathf.Clamp01(SlowFactor));
        }

        public void SetTravelDirection(Vector3 dir)
        {
            if (!BalloonLayerLogic.IsBoss(Tier) || _spriteRenderer == null) return;
            if (dir.sqrMagnitude < 0.0001f) return;

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            _spriteRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void RefreshAppearance()
        {
            if (_spriteRenderer == null || _catalog == null) return;

            float scale;
            switch (Tier)
            {
                case BalloonTier.Red:
                    _spriteRenderer.sprite = _catalog.BalloonBasic;
                    scale = 0.58f;
                    break;
                case BalloonTier.Blue:
                    _spriteRenderer.sprite = _catalog.BalloonBasic;
                    scale = 0.62f;
                    break;
                case BalloonTier.Green:
                    _spriteRenderer.sprite = _catalog.BalloonBasic;
                    scale = 0.66f;
                    break;
                case BalloonTier.Yellow:
                    _spriteRenderer.sprite = _catalog.BalloonBasic;
                    scale = 0.70f;
                    break;
                case BalloonTier.Pink:
                    _spriteRenderer.sprite = _catalog.BalloonBasic;
                    scale = 0.74f;
                    break;
                case BalloonTier.Lead:
                    _spriteRenderer.sprite = _catalog.BalloonLead != null ? _catalog.BalloonLead : _catalog.BalloonCeramic;
                    scale = 0.78f;
                    break;
                case BalloonTier.Regrow:
                    _spriteRenderer.sprite = _catalog.BalloonRegrow != null ? _catalog.BalloonRegrow : _catalog.BalloonBasic;
                    scale = 0.78f;
                    break;
                case BalloonTier.Ceramic:
                    _spriteRenderer.sprite = _catalog.BalloonCeramic;
                    scale = 0.84f;
                    break;
                case BalloonTier.Shielded:
                    _spriteRenderer.sprite = _catalog.BalloonShielded != null ? _catalog.BalloonShielded : _catalog.BalloonCeramic;
                    scale = 0.86f;
                    break;
                case BalloonTier.Turbo:
                    _spriteRenderer.sprite = _catalog.BalloonTurbo != null ? _catalog.BalloonTurbo : _catalog.BalloonBasic;
                    scale = 0.80f;
                    break;
                case BalloonTier.Moab:
                    _spriteRenderer.sprite = _catalog.BossMoab;
                    scale = 1.42f;
                    break;
                case BalloonTier.Bfb:
                    _spriteRenderer.sprite = _catalog.BossBfb != null ? _catalog.BossBfb : _catalog.BossMoab;
                    scale = 1.68f;
                    break;
                case BalloonTier.Zomg:
                    _spriteRenderer.sprite = _catalog.BossZomg != null ? _catalog.BossZomg : _catalog.BossMoab;
                    scale = 1.92f;
                    break;
                default:
                    _spriteRenderer.sprite = _catalog.BalloonBasic;
                    scale = 0.6f;
                    break;
            }

            _spriteRenderer.transform.localScale = new Vector3(scale, scale, 1f);
            if (!BalloonLayerLogic.IsBoss(Tier))
            {
                _spriteRenderer.transform.localRotation = Quaternion.identity;
            }

            RefreshColorTint();
            RefreshHpBar();
        }

        private void RefreshColorTint()
        {
            if (_spriteRenderer == null) return;
            Color baseCol = GameSpriteCatalog.GetBalloonColor(Tier);
            if (SlowTimer > 0f)
            {
                baseCol = Color.Lerp(baseCol, new Color(0.55f, 0.92f, 1f, 1f), 0.45f);
            }
            _spriteRenderer.color = baseCol;
        }

        private void RefreshHpBar()
        {
            if (_hpBarRoot == null) return;
            bool show = BalloonLayerLogic.HasShellHp(Tier);
            _hpBarRoot.gameObject.SetActive(show);
            if (!show) return;

            float ratio = Mathf.Clamp01(CurrentHp / Mathf.Max(1f, MaxHp));
            float width = Tier == BalloonTier.Zomg ? 1.75f : (Tier == BalloonTier.Bfb ? 1.55f : (Tier == BalloonTier.Moab ? 1.35f : 0.74f));
            float yOff = Tier == BalloonTier.Zomg ? 1.05f : (Tier == BalloonTier.Bfb ? 0.94f : (Tier == BalloonTier.Moab ? 0.82f : 0.54f));
            _hpBarRoot.localPosition = new Vector3(0f, yOff, 0f);
            _hpBg.transform.localScale = new Vector3(width, 0.11f, 1f);
            _hpFill.transform.localScale = new Vector3(width * ratio, 0.08f, 1f);
            _hpFill.transform.localPosition = new Vector3(-width * 0.5f * (1f - ratio), 0f, 0f);

            switch (Tier)
            {
                case BalloonTier.Zomg: _hpFill.color = new Color(0.18f, 0.85f, 0.44f, 1f); break;
                case BalloonTier.Bfb: _hpFill.color = new Color(0.92f, 0.22f, 0.28f, 1f); break;
                case BalloonTier.Moab: _hpFill.color = new Color(0.22f, 0.74f, 0.97f, 1f); break;
                case BalloonTier.Shielded: _hpFill.color = new Color(0.22f, 0.82f, 0.98f, 1f); break;
                case BalloonTier.Regrow: _hpFill.color = new Color(0.52f, 0.88f, 0.15f, 1f); break;
                case BalloonTier.Lead: _hpFill.color = new Color(0.75f, 0.80f, 0.88f, 1f); break;
                case BalloonTier.Turbo: _hpFill.color = new Color(0.99f, 0.58f, 0.15f, 1f); break;
                default: _hpFill.color = new Color(0.96f, 0.62f, 0.12f, 1f); break;
            }
        }

        private void BuildHpBar()
        {
            Sprite px = GetSolidSprite();
            var root = new GameObject("HpBar");
            root.transform.SetParent(transform, false);
            _hpBarRoot = root.transform;

            var bgGo = new GameObject("Bg");
            bgGo.transform.SetParent(_hpBarRoot, false);
            _hpBg = bgGo.AddComponent<SpriteRenderer>();
            _hpBg.sprite = px;
            _hpBg.color = new Color(0.08f, 0.10f, 0.14f, 0.88f);
            _hpBg.sortingOrder = 22;

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(_hpBarRoot, false);
            _hpFill = fillGo.AddComponent<SpriteRenderer>();
            _hpFill.sprite = px;
            _hpFill.color = new Color(0.22f, 0.74f, 0.97f, 1f);
            _hpFill.sortingOrder = 23;
        }

        private static Sprite GetSolidSprite()
        {
            if (_solidPixelSprite != null) return _solidPixelSprite;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            _solidPixelSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
            return _solidPixelSprite;
        }
    }
}
