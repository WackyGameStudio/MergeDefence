using System.Collections.Generic;
using UnityEngine;

namespace MergeDefence.Gameplay
{
    public sealed class SimpleVfxSpawner : MonoBehaviour
    {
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
            public float Elapsed;
            public float Duration;
            public Color BaseColor;
        }

        private sealed class ActiveLine
        {
            public LineRenderer Line;
            public float Elapsed;
            public float Duration;
            public Color BaseColor;
        }

        private GameSpriteCatalog _catalog;
        private Material _lineMaterial;
        private readonly List<ActiveRing> _rings = new List<ActiveRing>(32);
        private readonly List<ActiveDot> _dots = new List<ActiveDot>(64);
        private readonly List<ActiveLine> _lines = new List<ActiveLine>(16);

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
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                ActiveRing r = _rings[i];
                r.Elapsed += dt;
                float t = Mathf.Clamp01(r.Elapsed / r.Duration);
                float scale = Mathf.Lerp(r.StartScale, r.EndScale, 1f - (1f - t) * (1f - t));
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
                d.Elapsed += dt;
                float t = Mathf.Clamp01(d.Elapsed / d.Duration);
                d.Renderer.transform.position += d.Velocity * dt;
                float s = Mathf.Lerp(0.18f, 0.04f, t);
                d.Renderer.transform.localScale = new Vector3(s, s, 1f);
                Color c = d.BaseColor;
                c.a = 1f - t;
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
                l.Elapsed += dt;
                float t = Mathf.Clamp01(l.Elapsed / l.Duration);
                Color c = l.BaseColor;
                c.a = 1f - t;
                l.Line.startColor = c;
                l.Line.endColor = c;
                l.Line.widthMultiplier = Mathf.Lerp(0.14f, 0.02f, t);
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

        public void SpawnPopBurst(Vector3 pos, Color color, float scale = 0.45f)
        {
            if (_catalog == null) return;

            SpawnRingInternal(pos, 0.15f, scale, color, 0.22f, 25);

            if (_catalog.PipDot == null) return;
            for (int i = 0; i < 4; i++)
            {
                float angle = (i * 90f + Random.Range(-22f, 22f)) * Mathf.Deg2Rad;
                var go = new GameObject("VfxDot");
                go.transform.SetParent(transform, false);
                go.transform.position = pos;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _catalog.PipDot;
                sr.sortingOrder = 26;
                sr.color = color;

                _dots.Add(new ActiveDot
                {
                    Renderer = sr,
                    Velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * Random.Range(1.4f, 2.3f),
                    Elapsed = 0f,
                    Duration = 0.24f,
                    BaseColor = color
                });
            }
        }

        public void SpawnExplosionRing(Vector3 pos, float radius, Color color)
        {
            if (_catalog == null) return;
            // range_circle.png is 512px at PPU 256 -> 2.0 world units diameter -> scale = radius matches radius!
            SpawnRingInternal(pos, radius * 0.25f, radius, color, 0.26f, 24);
        }

        public void SpawnLightningChain(IReadOnlyList<Vector3> points)
        {
            if (points == null || points.Count < 2) return;

            var go = new GameObject("VfxLightning");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.sortingOrder = 27;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            if (_lineMaterial != null)
            {
                lr.sharedMaterial = _lineMaterial;
            }

            var jagged = new List<Vector3>(points.Count * 2);
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector3 a = points[i];
                Vector3 b = points[i + 1];
                Vector3 mid = (a + b) * 0.5f;
                Vector3 dir = (b - a).normalized;
                Vector3 perp = new Vector3(-dir.y, dir.x, 0f);
                mid += perp * Random.Range(-0.22f, 0.22f);
                jagged.Add(a);
                jagged.Add(mid);
            }
            jagged.Add(points[points.Count - 1]);

            lr.positionCount = jagged.Count;
            lr.SetPositions(jagged.ToArray());

            Color c = new Color(1f, 0.94f, 0.35f, 1f);
            lr.startColor = c;
            lr.endColor = c;
            lr.widthMultiplier = 0.14f;

            _lines.Add(new ActiveLine
            {
                Line = lr,
                Elapsed = 0f,
                Duration = 0.16f,
                BaseColor = c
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
