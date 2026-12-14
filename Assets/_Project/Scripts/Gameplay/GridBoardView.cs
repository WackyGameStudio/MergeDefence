using System.Collections.Generic;
using MergeDefence.Core;
using UnityEngine;

namespace MergeDefence.Gameplay
{
    public sealed class GridBoardView : MonoBehaviour
    {
        private static readonly GridCoord[] DecorBushCells = new GridCoord[]
        {
            new GridCoord(0, 5),
            new GridCoord(2, 5),
            new GridCoord(10, 5),
            new GridCoord(11, 5),
            new GridCoord(0, 0),
            new GridCoord(1, 0),
            new GridCoord(10, 0),
            new GridCoord(11, 0),
            new GridCoord(0, 2),
            new GridCoord(11, 3)
        };

        private static Sprite _solidSprite;

        private sealed class MoteDot
        {
            public Transform Tf;
            public SpriteRenderer Sr;
            public Vector2 Vel;
            public float Phase;
            public float BaseAlpha;
        }

        private GameSpriteCatalog _catalog;
        private Transform _boardContainer;
        private readonly SpriteRenderer[] _slotHighlights = new SpriteRenderer[GridMapDefinition.SlotCount];
        private readonly List<SpriteRenderer> _primeSheens = new List<SpriteRenderer>(8);
        private readonly List<Transform> _bushTransforms = new List<Transform>(10);
        private readonly List<SpriteRenderer> _pathChevrons = new List<SpriteRenderer>(8);
        private readonly List<MoteDot> _motes = new List<MoteDot>(16);

        private Vector3[] _pathPoints;
        private float[] _pathSegLengths;
        private float _totalPathLength;
        private float _chevronScroll;
        private bool _isPrepVisuals = true;
        private SpriteRenderer _rangeCircle;
        private bool _initialized;

        public void Initialize(GameSpriteCatalog catalog)
        {
            if (_initialized) return;
            _catalog = catalog;
            _initialized = true;

            if (Camera.main != null)
            {
                Camera.main.backgroundColor = new Color(0.11f, 0.27f, 0.16f, 1f);
            }

            _boardContainer = new GameObject("BoardTiles").transform;
            _boardContainer.SetParent(transform, false);

            BuildTabletopFrame();
            BuildPathWaypoints();

            float tileScale = GridMapDefinition.TileSize; // PPU 256 -> 256px sprite is 1.0 unit

            for (int y = 0; y < GridMapDefinition.Height; y++)
            {
                for (int x = 0; x < GridMapDefinition.Width; x++)
                {
                    var coord = new GridCoord(x, y);
                    (float wx, float wy) = GridMapDefinition.CellToWorld(coord);
                    Vector3 pos = new Vector3(wx, wy, 0f);

                    bool alt = ((x + y) & 1) == 1;
                    CreateTileSprite(
                        $"Grass_{x}_{y}",
                        alt ? _catalog.TileGrassAlt : _catalog.TileGrass,
                        pos,
                        tileScale,
                        0,
                        Color.white);

                    TileType tileType = GridMapDefinition.GetTile(x, y);
                    if (tileType == TileType.Path)
                    {
                        CreateTileSprite($"Path_{x}_{y}", _catalog.TilePath, pos, tileScale, 1, Color.white);
                    }
                    else if (tileType == TileType.TowerSlot)
                    {
                        bool isPrime = GridMapDefinition.IsPrimeSlot(coord);
                        CreateTileSprite(
                            $"SlotPad_{x}_{y}",
                            isPrime ? _catalog.TileSlotPrime : _catalog.TileSlot,
                            pos,
                            tileScale,
                            2,
                            Color.white);

                        if (isPrime && _catalog.SlotHighlight != null)
                        {
                            SpriteRenderer sheen = CreateTileSprite(
                                $"PrimeSheen_{x}_{y}",
                                _catalog.SlotHighlight,
                                pos,
                                tileScale * 0.96f,
                                2,
                                new Color(1.0f, 0.85f, 0.25f, 0.25f));
                            _primeSheens.Add(sheen);
                        }

                        int slotIdx = GridMapDefinition.GetSlotIndex(coord);
                        if (slotIdx >= 0 && slotIdx < _slotHighlights.Length)
                        {
                            SpriteRenderer hl = CreateTileSprite(
                                $"SlotHighlight_{slotIdx}",
                                _catalog.SlotHighlight,
                                pos,
                                tileScale,
                                3,
                                Color.white);
                            hl.enabled = false;
                            _slotHighlights[slotIdx] = hl;
                        }
                    }
                }
            }

            // Entrance / Exit markers
            GridCoord entry = GridMapDefinition.PathCells[0];
            (float ex, float ey) = GridMapDefinition.CellToWorld(entry);
            CreateTileSprite("EntryMarker", _catalog.ProjDart, new Vector3(ex - 0.36f, ey, 0f), 0.48f, 3, new Color(0.98f, 0.85f, 0.22f, 0.95f));

            GridCoord exit = GridMapDefinition.PathCells[GridMapDefinition.PathCells.Count - 1];
            (float ox, float oy) = GridMapDefinition.CellToWorld(exit);
            CreateTileSprite("ExitMarker", _catalog.PipStar, new Vector3(ox + 0.36f, oy, 0f), 0.36f, 3, new Color(0.95f, 0.32f, 0.32f, 0.95f));

            // Animated Prep Path Flow Chevrons
            if (_catalog.ProjDart != null)
            {
                for (int i = 0; i < 8; i++)
                {
                    SpriteRenderer chev = CreateTileSprite($"PathChevron_{i}", _catalog.ProjDart, Vector3.zero, 0.30f, 3, new Color(1f, 0.90f, 0.35f, 0.65f));
                    _pathChevrons.Add(chev);
                }
            }

            // Decorative swaying bushes
            for (int i = 0; i < DecorBushCells.Length; i++)
            {
                GridCoord dc = DecorBushCells[i];
                (float dx, float dy) = GridMapDefinition.CellToWorld(dc);
                SpriteRenderer bush = CreateTileSprite($"DecorBush_{i}", _catalog.DecorBush, new Vector3(dx, dy, 0f), tileScale * 0.72f, 2, Color.white);
                _bushTransforms.Add(bush.transform);
            }

            // Sunlit ambient pollen motes
            if (_catalog.PipDot != null)
            {
                for (int i = 0; i < 14; i++)
                {
                    var go = new GameObject($"AmbientMote_{i}");
                    go.transform.SetParent(_boardContainer, false);
                    go.transform.position = new Vector3(Random.Range(-7.4f, 7.4f), Random.Range(-3.6f, 3.6f), 0f);
                    float s = Random.Range(0.06f, 0.12f);
                    go.transform.localScale = new Vector3(s, s, 1f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = _catalog.PipDot;
                    sr.sortingOrder = 28;
                    float alpha = Random.Range(0.18f, 0.38f);
                    sr.color = new Color(1.0f, 0.95f, 0.68f, alpha);
                    _motes.Add(new MoteDot
                    {
                        Tf = go.transform,
                        Sr = sr,
                        Vel = new Vector2(Random.Range(0.14f, 0.34f), Random.Range(-0.10f, 0.16f)),
                        Phase = Random.Range(0f, 6.28f),
                        BaseAlpha = alpha
                    });
                }
            }

            // Shared Range Circle
            _rangeCircle = CreateTileSprite("RangeCirclePreview", _catalog.RangeCircle, Vector3.zero, 1f, 4, Color.white);
            _rangeCircle.enabled = false;
        }

        public void SetPrepPhaseVisuals(bool isPrep)
        {
            _isPrepVisuals = isPrep;
        }

        private void Update()
        {
            if (!_initialized) return;

            float t = Time.unscaledTime;

            // 1. Bush wind sway
            for (int i = 0; i < _bushTransforms.Count; i++)
            {
                Transform b = _bushTransforms[i];
                if (b == null) continue;
                float sway = Mathf.Sin(t * 1.9f + i * 0.85f) * 3.2f;
                b.localRotation = Quaternion.Euler(0f, 0f, sway);
            }

            // 2. Prime slot golden sheen in Prep
            float primeAlpha = _isPrepVisuals ? (0.18f + 0.16f * Mathf.Sin(t * 3.4f)) : 0.04f;
            for (int i = 0; i < _primeSheens.Count; i++)
            {
                if (_primeSheens[i] != null)
                {
                    _primeSheens[i].color = new Color(1.0f, 0.84f, 0.25f, primeAlpha);
                }
            }

            // 3. Gliding path chevrons
            if (_pathChevrons.Count > 0 && _totalPathLength > 0.01f)
            {
                _chevronScroll = (_chevronScroll + Time.unscaledDeltaTime * 1.65f) % _totalPathLength;
                float spacing = _totalPathLength / _pathChevrons.Count;
                float chevAlpha = _isPrepVisuals ? 0.58f : 0.16f;
                for (int i = 0; i < _pathChevrons.Count; i++)
                {
                    SpriteRenderer chev = _pathChevrons[i];
                    if (chev == null) continue;
                    float dist = (_chevronScroll + i * spacing) % _totalPathLength;
                    SamplePath(dist, out Vector3 pos, out Vector3 dir);
                    chev.transform.position = pos;
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    chev.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                    chev.color = new Color(1.0f, 0.88f, 0.32f, chevAlpha);
                }
            }

            // 4. Drifting sunlit pollen motes
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _motes.Count; i++)
            {
                MoteDot m = _motes[i];
                if (m.Tf == null) continue;
                Vector3 p = m.Tf.position;
                p.x += m.Vel.x * dt;
                p.y += (m.Vel.y + Mathf.Sin(t * 1.4f + m.Phase) * 0.08f) * dt;
                if (p.x > 7.6f) p.x = -7.6f;
                if (p.y > 3.7f) p.y = -3.7f;
                if (p.y < -3.7f) p.y = 3.7f;
                m.Tf.position = p;

                float pulseA = m.BaseAlpha * (0.65f + 0.35f * Mathf.Sin(t * 2.1f + m.Phase));
                m.Sr.color = new Color(1.0f, 0.95f, 0.68f, pulseA);
            }
        }

        private void BuildTabletopFrame()
        {
            Sprite px = GetSolidSprite();
            float boardW = GridMapDefinition.Width * GridMapDefinition.TileSize;
            float boardH = GridMapDefinition.Height * GridMapDefinition.TileSize;

            (float x0, float y0) = GridMapDefinition.CellToWorld(new GridCoord(0, 0));
            (float x1, float y1) = GridMapDefinition.CellToWorld(new GridCoord(GridMapDefinition.Width - 1, GridMapDefinition.Height - 1));
            Vector3 center = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f);

            CreateFrameBox("BoardShadow", px, center + new Vector3(0.08f, -0.10f, 0f), boardW + 0.50f, boardH + 0.50f, -3, new Color(0.03f, 0.07f, 0.05f, 0.62f));
            CreateFrameBox("BoardOuterBevel", px, center, boardW + 0.32f, boardH + 0.32f, -2, new Color(0.11f, 0.16f, 0.24f, 1f));
            CreateFrameBox("BoardInnerTrim", px, center, boardW + 0.12f, boardH + 0.12f, -1, new Color(0.76f, 0.60f, 0.22f, 0.95f));
        }

        private void CreateFrameBox(string name, Sprite sprite, Vector3 pos, float w, float h, int order, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_boardContainer, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(w, h, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.color = color;
        }

        private void BuildPathWaypoints()
        {
            IReadOnlyList<GridCoord> corners = GridMapDefinition.WaypointCorners;
            _pathPoints = new Vector3[corners.Count];
            for (int i = 0; i < corners.Count; i++)
            {
                (float wx, float wy) = GridMapDefinition.CellToWorld(corners[i]);
                _pathPoints[i] = new Vector3(wx, wy, 0f);
            }

            _pathSegLengths = new float[Mathf.Max(0, _pathPoints.Length - 1)];
            _totalPathLength = 0f;
            for (int i = 0; i < _pathSegLengths.Length; i++)
            {
                float d = Vector3.Distance(_pathPoints[i], _pathPoints[i + 1]);
                _pathSegLengths[i] = d;
                _totalPathLength += d;
            }
        }

        private void SamplePath(float dist, out Vector3 pos, out Vector3 dir)
        {
            if (_pathPoints == null || _pathPoints.Length < 2)
            {
                pos = Vector3.zero;
                dir = Vector3.right;
                return;
            }

            float rem = dist;
            for (int i = 0; i < _pathSegLengths.Length; i++)
            {
                float len = _pathSegLengths[i];
                if (rem <= len || i == _pathSegLengths.Length - 1)
                {
                    float frac = len > 0.0001f ? Mathf.Clamp01(rem / len) : 0f;
                    pos = Vector3.Lerp(_pathPoints[i], _pathPoints[i + 1], frac);
                    dir = (_pathPoints[i + 1] - _pathPoints[i]).normalized;
                    return;
                }
                rem -= len;
            }

            pos = _pathPoints[_pathPoints.Length - 1];
            dir = Vector3.right;
        }

        public Vector3 GetSlotWorldPosition(int slotIndex)
        {
            GridCoord coord = GridMapDefinition.GetSlotCoord(slotIndex);
            (float x, float y) = GridMapDefinition.CellToWorld(coord);
            return new Vector3(x, y, 0f);
        }

        public void SetSlotHighlight(int slotIndex, Color? color)
        {
            if (slotIndex < 0 || slotIndex >= _slotHighlights.Length) return;
            SpriteRenderer hl = _slotHighlights[slotIndex];
            if (hl == null) return;

            if (color.HasValue)
            {
                hl.color = color.Value;
                hl.enabled = true;
            }
            else
            {
                hl.enabled = false;
            }
        }

        public void ClearAllHighlights()
        {
            for (int i = 0; i < _slotHighlights.Length; i++)
            {
                if (_slotHighlights[i] != null)
                {
                    _slotHighlights[i].enabled = false;
                }
            }
        }

        public void ShowRange(Vector3 worldPos, float range, Color color)
        {
            if (_rangeCircle == null) return;
            _rangeCircle.transform.position = worldPos;
            _rangeCircle.transform.localScale = new Vector3(range, range, 1f);
            _rangeCircle.color = new Color(color.r, color.g, color.b, 0.55f);
            _rangeCircle.enabled = true;
        }

        public void HideRange()
        {
            if (_rangeCircle != null)
            {
                _rangeCircle.enabled = false;
            }
        }

        private SpriteRenderer CreateTileSprite(string objName, Sprite sprite, Vector3 pos, float scale, int sortingOrder, Color color)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(_boardContainer, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.color = color;
            return sr;
        }

        private static Sprite GetSolidSprite()
        {
            if (_solidSprite != null) return _solidSprite;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            _solidSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
            return _solidSprite;
        }
    }
}
