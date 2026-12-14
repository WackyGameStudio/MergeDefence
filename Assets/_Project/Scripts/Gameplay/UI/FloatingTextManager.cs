using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MergeDefence.Gameplay.UI
{
    public sealed class FloatingTextManager : MonoBehaviour
    {
        private sealed class ActiveEntry
        {
            public RectTransform Rect;
            public TextMeshProUGUI Label;
            public Color BaseColor;
            public float Elapsed;
            public float Duration;
        }

        private readonly List<ActiveEntry> _entries = new List<ActiveEntry>(32);
        private TMP_FontAsset _font;
        private Material _sharedOutlineMat;
        private Camera _cam;
        private RectTransform _canvasRect;

        public void Initialize(TMP_FontAsset font, Material sharedOutlineMat, Camera cam, RectTransform parentRect)
        {
            _font = font;
            _sharedOutlineMat = sharedOutlineMat;
            _cam = cam;
            _canvasRect = parentRect;
        }

        public void SpawnWorldText(Vector3 worldPos, string text, Color color, int fontSize = 24)
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null || _canvasRect == null) return;
            if (_entries.Count >= 28) return; // Cap simultaneous floating labels for visual clarity

            Vector3 screenPos = _cam.WorldToScreenPoint(worldPos);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPos, null, out Vector2 localPos))
            {
                return;
            }

            var go = new GameObject("FloatText", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(transform, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = localPos + new Vector2(Random.Range(-14f, 14f), 14f);
            rt.sizeDelta = new Vector2(260f, 52f);

            var lbl = go.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = _font != null ? _font : TMP_Settings.defaultFontAsset;
            if (font != null)
            {
                lbl.font = font;
                if (_sharedOutlineMat != null)
                {
                    lbl.fontSharedMaterial = _sharedOutlineMat;
                }
            }
            lbl.text = text;
            lbl.fontSize = fontSize;
            lbl.alignment = TextAlignmentOptions.Midline;
            lbl.textWrappingMode = TextWrappingModes.NoWrap;
            lbl.overflowMode = TextOverflowModes.Overflow;
            lbl.color = color;
            lbl.raycastTarget = false;

            _entries.Add(new ActiveEntry
            {
                Rect = rt,
                Label = lbl,
                BaseColor = color,
                Elapsed = 0f,
                Duration = 0.72f
            });
        }

        public void ClearAll()
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (_entries[i].Rect != null)
                {
                    Destroy(_entries[i].Rect.gameObject);
                }
            }
            _entries.Clear();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                ActiveEntry e = _entries[i];
                if (e.Rect == null)
                {
                    _entries.RemoveAt(i);
                    continue;
                }

                e.Elapsed += dt;
                float t = Mathf.Clamp01(e.Elapsed / e.Duration);
                e.Rect.anchoredPosition += new Vector2(0f, 68f * dt);

                if (t < 0.22f)
                {
                    float pop = Mathf.LerpUnclamped(0.60f, 1.0f, Ease.OutBack(t / 0.22f));
                    e.Rect.localScale = new Vector3(pop, pop, 1f);
                }
                else
                {
                    e.Rect.localScale = Vector3.one;
                }

                Color c = e.BaseColor;
                c.a = t < 0.35f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.35f) / 0.65f);
                e.Label.color = c;

                if (t >= 1f)
                {
                    Destroy(e.Rect.gameObject);
                    _entries.RemoveAt(i);
                }
            }
        }
    }
}
