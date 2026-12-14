using System.Collections.Generic;
using UnityEngine;

namespace MergeDefence.Gameplay
{
    public sealed class SimpleVfxSpawner : MonoBehaviour
    {
        private static readonly Color[] ConfettiPalette = new Color[]
        {
            new Color(0.99f, 0.82f, 0.18f, 1f),
            new Color(0.24f, 0.86f, 0.48f, 1f),
            new Color(0.26f, 0.74f, 0.99f, 1f),
            new Color(0.96f, 0.34f, 0.42f, 1f),
            new Color(0.76f, 0.44f, 0.99f, 1f)
        };

        private sealed class ActiveRing
        {
            public SpriteRenderer Renderer;
            public float Elapsed;
            public float Duration;
            public float StartScale;
            public float EndScale;
            public Color BaseColor;
        }

        private sealed class ActiveDot
        {
            public SpriteRenderer Renderer;
            public Vector3 Velocity;
            public float Gravity;
            public float StartScale;
            public float EndScale;
            public float SpinSpeed;
            public float Elapsed;
            public float Duration;
            public Color BaseColor;
        }

        private sealed class ActiveLine
        {
            public LineRenderer Line;
            public float StartWidth;
            public float EndWidth;
            public float Elapsed;
            public float Duration;
            public Color BaseColor;
        }

        private GameSpriteCatalog _catalog;
        private Material _lineMaterial;
        private readonly List<ActiveRing> _rings = new List<ActiveRing>(48);
        private readonly List<ActiveDot> _dots = new List<ActiveDot>(128);
        private readonly List<ActiveLine> _lines = new List<ActiveLine>(32);

        public void Initialize(GameSpriteCatalog catalog)
        {
            _catalog = catalog;
            if (_lineMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    _lineMaterial = new Material(shader);
                }
            }
        }

        public void TickVfx(float dt)
        {
            float unscaledDt = Time.unscaledDeltaTime;

            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                ActiveRing r = _rings[i];
                r.Elapsed += unscaledDt;
                float t = Mathf.Clamp01(r.Elapsed / r.Duration);
                float scale = Mathf.Lerp(r.StartScale, r.EndScale, Ease.OutCubic(t));
                r.Renderer.transform.localScale = new Vector3(scale, scale, 1f);
                Color c = r.BaseColor;
                c.a = r.BaseColor.a * (1f - t);
                r.Renderer.color = c;
                if (t >= 1f)
                {
                    Destroy(r.Renderer.gameObject);
                    _rings.RemoveAt(i);
                }
            }

            for (int i = _dots.Count - 1; i >= 0; i--)
            {
                ActiveDot d = _dots[i];
                d.Elapsed += unscaledDt;
                float t = Mathf.Clamp01(d.Elapsed / d.Duration);
                d.Velocity.y -= d.Gravity * unscaledDt;
                d.Renderer.transform.position += d.Velocity * unscaledDt;
                if (Mathf.Abs(d.SpinSpeed) > 0.1f)
                {
                    d.Renderer.transform.Rotate(0f, 0f, d.SpinSpeed * unscaledDt);
                }
                float s = Mathf.Lerp(d.StartScale, d.EndScale, t);
                d.Renderer.transform.localScale = new Vector3(s, s, 1f);
                Color c = d.BaseColor;
                c.a = d.BaseColor.a * (1f - t * t);
                d.Renderer.color = c;
                if (t >= 1f)
                {
                    Destroy(d.Renderer.gameObject);
                    _dots.RemoveAt(i);
                }
            }

            for (int i = _lines.Count - 1; i >= 0; i--)
            {
                ActiveLine l = _lines[i];
                l.Elapsed += unscaledDt;
                float t = Mathf.Clamp01(l.Elapsed / l.Duration);
                Color c = l.BaseColor;
                c.a = l.BaseColor.a * (1f - t);
                l.Line.startColor = c;
                l.Line.endColor = c;
                l.Line.widthMultiplier = Mathf.Lerp(l.StartWidth, l.EndWidth, t);
                if (t >= 1f)
                {
                    Destroy(l.Line.gameObject);
                    _lines.RemoveAt(i);
                }
            }
        }

        public void ClearAll()
        {
            for (int i = 0; i < _rings.Count; i++)
            {
                if (_rings[i].Renderer != null) Destroy(_rings[i].Renderer.gameObject);
            }
            for (int i = 0; i < _dots.Count; i++)
            {
                if (_dots[i].Renderer != null) Destroy(_dots[i].Renderer.gameObject);
            }
            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i].Line != null) Destroy(_lines[i].Line.gameObject);
            }
            _rings.Clear();
            _dots.Clear();
            _lines.Clear();
        }

        public void SpawnMuzzleFlash(Vector3 pos, Color color)
        {
            if (_catalog == null) return;
            SpawnRingInternal(pos, 0.08f, 0.30f, new Color(color.r, color.g, color.b, 0.78f), 0.12f, 24);
        }

        public void SpawnTrailDot(Vector3 pos, Color color, float startScale = 0.11f)
        {
            if (_catalog == null || _catalog.PipDot == null || _dots.Count > 110) return;

            var go = new GameObject("VfxTrail");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(startScale, startScale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _catalog.PipDot;
            sr.sortingOrder = 20;
            Color col = new Color(color.r, color.g, color.b, 0.65f);
            sr.color = col;

            _dots.Add(new ActiveDot
            {
                Renderer = sr,
                Velocity = Vector3.zero,
                Gravity = 0f,
                StartScale = startScale,
                EndScale = 0.01f,
                SpinSpeed = 0f,
                Elapsed = 0f,
                Duration = 0.15f,
                BaseColor = col
            });
        }

        public void SpawnPopBurst(Vector3 pos, Color color, float scale = 0.45f)
        {
            if (_catalog == null) return;

            SpawnRingInternal(pos, 0.14f, scale, color, 0.24f, 25);

            if (_catalog.PipDot == null) return;
            int count = scale >= 0.8f ? 10 : 7;
            for (int i = 0; i < count; i++)
            {
                float startScale = scale >= 0.8f ? 0.22f : 0.16f;
                float angle = (i * (360f / count) + Random.Range(-18f, 18f)) * Mathf.Deg2Rad;
                var go = new GameObject("VfxDot");
                go.transform.SetParent(transform, false);
                go.transform.position = pos;
                go.transform.localScale = new Vector3(startScale, startScale, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _catalog.PipDot;
                sr.sortingOrder = 26;
                sr.color = color;

                float spd = Random.Range(1.5f, 2.8f) * (scale >= 0.8f ? 1.35f : 1f);
                _dots.Add(new ActiveDot
                {
                    Renderer = sr,
                    Velocity = new Vector3(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd + 0.45f, 0f),
                    Gravity = 3.2f,
                    StartScale = startScale,
                    EndScale = 0.01f,
                    SpinSpeed = 0f,
                    Elapsed = 0f,
                    Duration = 0.28f,
                    BaseColor = color
                });
            }
        }

        public void SpawnConfettiBurst(Vector3 center, int count = 32)
        {
            if (_catalog == null) return;
            Sprite spr = _catalog.PipStar != null ? _catalog.PipStar : _catalog.PipDot;
            if (spr == null) return;

            for (int i = 0; i < count; i++)
            {
                Color col = ConfettiPalette[i % ConfettiPalette.Length];
                float startS = Random.Range(0.14f, 0.24f);
                var go = new GameObject("VfxConfetti");
                go.transform.SetParent(transform, false);
                go.transform.position = center + new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(-0.2f, 0.2f), 0f);
                go.transform.localScale = new Vector3(startS, startS, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.sortingOrder = 29;
                sr.color = col;

                float angle = Random.Range(35f, 145f) * Mathf.Deg2Rad;
                float spd = Random.Range(3.2f, 6.4f);
                _dots.Add(new ActiveDot
                {
                    Renderer = sr,
                    Velocity = new Vector3(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd, 0f),
                    Gravity = 7.5f,
                    StartScale = startS,
                    EndScale = 0.02f,
                    SpinSpeed = Random.Range(-360f, 360f),
                    Elapsed = 0f,
                    Duration = Random.Range(0.75f, 1.15f),
                    BaseColor = col
                });
            }
        }

        public void SpawnExplosionRing(Vector3 pos, float radius, Color color)
        {
            if (_catalog == null) return;
            SpawnRingInternal(pos, radius * 0.22f, radius, color, 0.28f, 24);
            SpawnRingInternal(pos, radius * 0.10f, radius * 0.68f, new Color(1f, 0.94f, 0.72f, color.a * 0.85f), 0.20f, 25);
        }

        public void SpawnLightningChain(IReadOnlyList<Vector3> points)
        {
            if (points == null || points.Count < 2) return;

            var jagged = new List<Vector3>(points.Count * 2);
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector3 a = points[i];
                Vector3 b = points[i + 1];
                Vector3 mid = (a + b) * 0.5f;
                Vector3 dir = (b - a).normalized;
                Vector3 perp = new Vector3(-dir.y, dir.x, 0f);
                mid += perp * Random.Range(-0.24f, 0.24f);
                jagged.Add(a);
                jagged.Add(mid);
            }
            jagged.Add(points[points.Count - 1]);
            Vector3[] ptsArr = jagged.ToArray();

            // Outer glowing aura bolt
            CreateLineBolt(ptsArr, new Color(0.35f, 0.88f, 1f, 0.65f), 0.22f, 0.03f, 0.19f, 26);
            // Crisp bright inner core
            CreateLineBolt(ptsArr, new Color(1f, 0.97f, 0.68f, 1f), 0.08f, 0.01f, 0.15f, 27);
        }

        public void SpawnSniperBeam(Vector3 from, Vector3 to, Color color)
        {
            var pts = new Vector3[] { from, to };
            Color outer = new Color(color.r, color.g, color.b, 0.72f);
            CreateLineBolt(pts, outer, 0.18f, 0.02f, 0.22f, 26);
            CreateLineBolt(pts, new Color(1f, 0.96f, 0.78f, 1f), 0.07f, 0.01f, 0.17f, 27);
            SpawnPopBurst(to, color, 0.78f);
        }

        public void SpawnSkyBolt(Vector3 targetPos)
        {
            Vector3 skyTop = targetPos + new Vector3(Random.Range(-0.22f, 0.22f), 4.5f, 0f);
            Vector3 midUpper = Vector3.Lerp(skyTop, targetPos, 0.35f) + new Vector3(Random.Range(-0.28f, 0.28f), 0f, 0f);
            Vector3 midLower = Vector3.Lerp(skyTop, targetPos, 0.70f) + new Vector3(Random.Range(-0.24f, 0.24f), 0f, 0f);
            var pts = new Vector3[] { skyTop, midUpper, midLower, targetPos };
            CreateLineBolt(pts, new Color(0.45f, 0.88f, 1f, 0.78f), 0.28f, 0.04f, 0.23f, 26);
            CreateLineBolt(pts, new Color(1f, 0.98f, 0.75f, 1f), 0.11f, 0.02f, 0.18f, 27);
            SpawnExplosionRing(targetPos, 1.15f, new Color(0.99f, 0.88f, 0.30f, 0.90f));
        }

        private void CreateLineBolt(Vector3[] pts, Color col, float startW, float endW, float dur, int order)
        {
            var go = new GameObject("VfxLightning");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.sortingOrder = order;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            if (_lineMaterial != null)
            {
                lr.sharedMaterial = _lineMaterial;
            }
            lr.positionCount = pts.Length;
            lr.SetPositions(pts);
            lr.startColor = col;
            lr.endColor = col;
            lr.widthMultiplier = startW;

            _lines.Add(new ActiveLine
            {
                Line = lr,
                StartWidth = startW,
                EndWidth = endW,
                Elapsed = 0f,
                Duration = dur,
                BaseColor = col
            });
        }

        private void SpawnRingInternal(Vector3 pos, float startScale, float endScale, Color color, float duration, int sortingOrder)
        {
            if (_catalog.RangeCircle == null) return;
            var go = new GameObject("VfxRing");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(startScale, startScale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _catalog.RangeCircle;
            sr.sortingOrder = sortingOrder;
            sr.color = color;

            _rings.Add(new ActiveRing
            {
                Renderer = sr,
                Elapsed = 0f,
                Duration = duration,
                StartScale = startScale,
                EndScale = endScale,
                BaseColor = color
            });
        }
    }
}
