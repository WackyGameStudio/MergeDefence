using System.Collections.Generic;
using MergeDefence.Core;
using UnityEngine;

namespace MergeDefence.Gameplay
{
    public sealed class GridBoardView : MonoBehaviour
    {
        private static readonly GridCoord[] DecorBushCells = new GridCoord[]
        {
            new GridCoord(0, 6),
            new GridCoord(0, 4),
            new GridCoord(0, 2),
            new GridCoord(0, 0),
            new GridCoord(15, 6),
            new GridCoord(15, 5),
            new GridCoord(15, 3),
            new GridCoord(15, 0)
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
        private readonly SpriteRenderer[] _slotPads = new SpriteRenderer[GridMapDefinition.SlotCount];
        private readonly SpriteRenderer[] _slotPrimeStars = new SpriteRenderer[GridMapDefinition.SlotCount];
        private readonly SpriteRenderer[] _slotPrimeSheens = new SpriteRenderer[GridMapDefinition.SlotCount];
        private readonly List<Transform> _bushTransforms = new List<Transform>(8);
        private readonly List<SpriteRenderer> _pathChevrons = new List<SpriteRenderer>(8);
        private readonly List<MoteDot> _motes = new List<MoteDot>(16);
        private readonly Dictionary<int, Sprite> _pathSpritesByKey = new Dictionary<int, Sprite>(16);

        private Sprite _vignetteBackdrop;
        private Sprite _grassLightSprite;
        private Sprite _grassDarkSprite;
        private Sprite _slotNormalSprite;
        private Sprite _slotPrimeSprite;
        private Sprite _bushShadowSprite;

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
                Camera.main.backgroundColor = new Color(0.086f, 0.145f, 0.137f, 1f); // #162523
                float minOrthoForWidth = (GridMapDefinition.Width * GridMapDefinition.TileSize + 0.70f) / (2f * Mathf.Max(0.5f, Camera.main.aspect));
                Camera.main.orthographicSize = Mathf.Max(5.4f, minOrthoForWidth);
            }

            _boardContainer = new GameObject("BoardTiles").transform;
            _boardContainer.SetParent(transform, false);

            BuildProceduralBoardSprites();
            Vector3 boardCenter = ComputeBoardCenter();
            BuildAtmosphericBackdrop(boardCenter);
            BuildTabletopFrame(boardCenter);
            BuildPathWaypoints();

            float tileScale = GridMapDefinition.TileSize;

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
                        alt ? _grassDarkSprite : _grassLightSprite,
                        pos,
                        tileScale,
                        0,
                        Color.white);

                    TileType tileType = GridMapDefinition.GetTile(x, y);
                    if (tileType == TileType.Path)
                    {
                        Sprite roadSprite = GetOrCreateSeamlessPathSprite(x, y);
                        CreateTileSprite($"Path_{x}_{y}", roadSprite, pos, tileScale, 1, Color.white);
                    }
                    else if (tileType == TileType.TowerSlot)
                    {
                        int slotIdx = GridMapDefinition.GetSlotIndex(coord);
                        SpriteRenderer pad = CreateTileSprite(
                            $"SlotPad_{x}_{y}",
                            _slotNormalSprite,
                            pos,
                            tileScale,
                            2,
                            Color.white);

                        SpriteRenderer primeStar = null;
                        if (_catalog.PipStar != null)
                        {
                            primeStar = CreateTileSprite(
                                $"PrimeStar_{x}_{y}",
                                _catalog.PipStar,
                                pos,
                                tileScale * 0.34f,
                                2,
                                new Color(0.953f, 0.808f, 0.447f, 0.78f));
                            primeStar.enabled = false;
                        }

                        SpriteRenderer sheen = null;
                        if (_catalog.SlotHighlight != null)
                        {
                            sheen = CreateTileSprite(
                                $"PrimeSheen_{x}_{y}",
                                _catalog.SlotHighlight,
                                pos,
                                tileScale * 0.96f,
                                2,
                                new Color(0.94f, 0.78f, 0.37f, 0.22f));
                            sheen.enabled = false;
                        }

                        if (slotIdx >= 0 && slotIdx < _slotHighlights.Length)
                        {
                            _slotPads[slotIdx] = pad;
                            _slotPrimeStars[slotIdx] = primeStar;
                            _slotPrimeSheens[slotIdx] = sheen;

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
            CreateTileSprite("EntryMarker", _catalog.ProjDart, new Vector3(ex - tileScale * 0.28f, ey, 0f), 0.42f, 3, new Color(0.94f, 0.78f, 0.37f, 0.92f));

            GridCoord exit = GridMapDefinition.PathCells[GridMapDefinition.PathCells.Count - 1];
            (float ox, float oy) = GridMapDefinition.CellToWorld(exit);
            CreateTileSprite("ExitMarker", _catalog.PipStar, new Vector3(ox + tileScale * 0.28f, oy, 0f), 0.32f, 3, new Color(0.86f, 0.28f, 0.28f, 0.92f));

            // Animated Prep Path Flow Chevrons
            if (_catalog.ProjDart != null)
            {
                for (int i = 0; i < 12; i++)
                {
                    SpriteRenderer chev = CreateTileSprite($"PathChevron_{i}", _catalog.ProjDart, Vector3.zero, 0.26f, 3, new Color(0.94f, 0.78f, 0.37f, 0.55f));
                    _pathChevrons.Add(chev);
                }
            }

            // Decorative grounded swaying bushes
            for (int i = 0; i < DecorBushCells.Length; i++)
            {
                GridCoord dc = DecorBushCells[i];
                (float dx, float dy) = GridMapDefinition.CellToWorld(dc);
                Vector3 bPos = new Vector3(dx, dy, 0f);
                CreateTileSprite($"DecorBushShadow_{i}", _bushShadowSprite, bPos + new Vector3(0.03f, -0.11f, 0f), tileScale * 0.66f, 1, Color.white);
                SpriteRenderer bush = CreateTileSprite($"DecorBush_{i}", _catalog.DecorBush, bPos, tileScale * 0.70f, 2, new Color(0.76f, 0.85f, 0.77f, 0.94f));
                _bushTransforms.Add(bush.transform);
            }

            // Sunlit ambient champagne motes
            if (_catalog.PipDot != null)
            {
                for (int i = 0; i < 14; i++)
                {
                    var go = new GameObject($"AmbientMote_{i}");
                    go.transform.SetParent(_boardContainer, false);
                    go.transform.position = new Vector3(Random.Range(-8.8f, 8.8f), Random.Range(-3.5f, 4.2f), 0f);
                    float s = Random.Range(0.055f, 0.11f);
                    go.transform.localScale = new Vector3(s, s, 1f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = _catalog.PipDot;
                    sr.sortingOrder = 28;
                    float alpha = Random.Range(0.14f, 0.30f);
                    sr.color = new Color(0.96f, 0.88f, 0.62f, alpha);
                    _motes.Add(new MoteDot
                    {
                        Tf = go.transform,
                        Sr = sr,
                        Vel = new Vector2(Random.Range(0.14f, 0.32f), Random.Range(-0.08f, 0.14f)),
                        Phase = Random.Range(0f, 6.28f),
                        BaseAlpha = alpha
                    });
                }
            }

            // Shared Range Circle
            _rangeCircle = CreateTileSprite("RangeCirclePreview", _catalog.RangeCircle, Vector3.zero, 1f, 4, Color.white);
            _rangeCircle.enabled = false;
        }

        public void SyncPrimeSlots(BoardState board)
        {
            if (!_initialized) return;
            for (int i = 0; i < GridMapDefinition.SlotCount; i++)
            {
                bool isPrime = board != null && board.IsPrimeSlot(i);
                if (_slotPads[i] != null)
                {
                    _slotPads[i].sprite = isPrime ? _slotPrimeSprite : _slotNormalSprite;
                }
                if (_slotPrimeStars[i] != null)
                {
                    _slotPrimeStars[i].enabled = isPrime;
                }
                if (_slotPrimeSheens[i] != null)
                {
                    _slotPrimeSheens[i].enabled = isPrime;
                }
            }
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
                float sway = Mathf.Sin(t * 1.9f + i * 0.85f) * 2.8f;
                b.localRotation = Quaternion.Euler(0f, 0f, sway);
            }

            // 2. Prime slot champagne-gold sheen in Prep
            float primeAlpha = _isPrepVisuals ? (0.14f + 0.12f * Mathf.Sin(t * 3.4f)) : 0.04f;
            for (int i = 0; i < _slotPrimeSheens.Length; i++)
            {
                SpriteRenderer sheen = _slotPrimeSheens[i];
                if (sheen != null && sheen.enabled)
                {
                    sheen.color = new Color(0.94f, 0.78f, 0.37f, primeAlpha);
                }
            }

            // 3. Gliding path chevrons
            if (_pathChevrons.Count > 0 && _totalPathLength > 0.01f)
            {
                _chevronScroll = (_chevronScroll + Time.unscaledDeltaTime * 1.65f) % _totalPathLength;
                float spacing = _totalPathLength / _pathChevrons.Count;
                float chevAlpha = _isPrepVisuals ? 0.52f : 0.16f;
                for (int i = 0; i < _pathChevrons.Count; i++)
                {
                    SpriteRenderer chev = _pathChevrons[i];
                    if (chev == null) continue;
                    float dist = (_chevronScroll + i * spacing) % _totalPathLength;
                    SamplePath(dist, out Vector3 pos, out Vector3 dir);
                    chev.transform.position = pos;
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    chev.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                    chev.color = new Color(0.94f, 0.78f, 0.37f, chevAlpha);
                }
            }

            // 4. Drifting champagne motes
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _motes.Count; i++)
            {
                MoteDot m = _motes[i];
                if (m.Tf == null) continue;
                Vector3 p = m.Tf.position;
                p.x += m.Vel.x * dt;
                p.y += (m.Vel.y + Mathf.Sin(t * 1.4f + m.Phase) * 0.07f) * dt;
                if (p.x > 9.0f) p.x = -9.0f;
                if (p.y > 4.3f) p.y = -3.6f;
                if (p.y < -3.6f) p.y = 4.3f;
                m.Tf.position = p;

                float pulseA = m.BaseAlpha * (0.65f + 0.35f * Mathf.Sin(t * 2.1f + m.Phase));
                m.Sr.color = new Color(0.96f, 0.88f, 0.62f, pulseA);
            }
        }

        private static Vector3 ComputeBoardCenter()
        {
            (float x0, float y0) = GridMapDefinition.CellToWorld(new GridCoord(0, 0));
            (float x1, float y1) = GridMapDefinition.CellToWorld(new GridCoord(GridMapDefinition.Width - 1, GridMapDefinition.Height - 1));
            return new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f);
        }

        private void BuildAtmosphericBackdrop(Vector3 center)
        {
            var go = new GameObject("AtmosphericBackdrop");
            go.transform.SetParent(_boardContainer, false);
            go.transform.position = new Vector3(center.x, 0f, 0f);
            go.transform.localScale = new Vector3(26f, 15f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _vignetteBackdrop;
            sr.sortingOrder = -5;
        }

        private void BuildTabletopFrame(Vector3 center)
        {
            Sprite px = GetSolidSprite();
            float boardW = GridMapDefinition.Width * GridMapDefinition.TileSize;
            float boardH = GridMapDefinition.Height * GridMapDefinition.TileSize;

            CreateFrameBox("BoardShadow", px, center + new Vector3(0.06f, -0.06f, 0f), boardW + 0.44f, boardH + 0.44f, -4, new Color(0.024f, 0.051f, 0.047f, 0.60f));
            CreateFrameBox("BoardOuterBevel", px, center, boardW + 0.32f, boardH + 0.32f, -3, new Color(0.137f, 0.204f, 0.188f, 1f)); // #233430
            CreateFrameBox("BoardInnerTrim", px, center, boardW + 0.12f, boardH + 0.12f, -2, new Color(0.788f, 0.643f, 0.337f, 0.92f)); // #C9A456
            CreateFrameBox("BoardInnerGroove", px, center, boardW + 0.04f, boardH + 0.04f, -1, new Color(0.098f, 0.157f, 0.145f, 1f)); // #192825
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

        private void BuildProceduralBoardSprites()
        {
            _vignetteBackdrop = CreateRadialVignetteSprite(64);
            _grassLightSprite = CreateSageGrassTile(128, new Color(0.435f, 0.608f, 0.482f, 1f), 11.3f); // #6F9B7B
            _grassDarkSprite = CreateSageGrassTile(128, new Color(0.400f, 0.569f, 0.447f, 1f), 47.9f);  // #669172
            _slotNormalSprite = CreateSlotPedestalSprite(128, false);
            _slotPrimeSprite = CreateSlotPedestalSprite(128, true);
            _bushShadowSprite = CreateSoftEllipseShadowSprite(64);
        }

        private static Sprite CreateRadialVignetteSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color centerCol = new Color(0.133f, 0.227f, 0.208f, 1f); // #223A35
            Color edgeCol = new Color(0.055f, 0.098f, 0.090f, 1f);   // #0E1917
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float dist = Mathf.Clamp01(Mathf.Sqrt(nx * nx * 0.72f + ny * ny));
                    float smooth = dist * dist * (3f - 2f * dist);
                    pixels[y * size + x] = Color.Lerp(centerCol, edgeCol, smooth);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateSageGrassTile(int size, Color baseCol, float seed)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.075f + seed, y * 0.075f + seed);
                    float fine = Mathf.PerlinNoise(x * 0.22f + seed * 2f, y * 0.22f - seed);
                    float delta = (n - 0.5f) * 0.045f + (fine - 0.5f) * 0.018f;
                    Color c = new Color(
                        Mathf.Clamp01(baseCol.r + delta * 0.85f),
                        Mathf.Clamp01(baseCol.g + delta),
                        Mathf.Clamp01(baseCol.b + delta * 0.80f),
                        1f);
                    pixels[y * size + x] = c;
                }
            }

            // Subtle organic botanical tufts (soft darker sage dots, never raw bright spots)
            Color tuft = new Color(baseCol.r * 0.88f, baseCol.g * 0.90f, baseCol.b * 0.88f, 1f);
            StampTuft(pixels, size, Mathf.RoundToInt(size * 0.28f), Mathf.RoundToInt(size * 0.70f), tuft);
            StampTuft(pixels, size, Mathf.RoundToInt(size * 0.72f), Mathf.RoundToInt(size * 0.30f), tuft);

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static void StampTuft(Color[] pixels, int size, int cx, int cy, Color col)
        {
            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -4; dx <= 4; dx++)
                {
                    int px = cx + dx;
                    int py = cy + dy;
                    if (px < 0 || px >= size || py < 0 || py >= size) continue;
                    float d = (dx * dx) / 16f + (dy * dy) / 4f;
                    if (d <= 1f)
                    {
                        float blend = (1f - d) * 0.55f;
                        int idx = py * size + px;
                        pixels[idx] = Color.Lerp(pixels[idx], col, blend);
                    }
                }
            }
        }

        private static Sprite CreateSlotPedestalSprite(int size, bool isPrime)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];

            Color rimCol = isPrime
                ? new Color(0.878f, 0.706f, 0.314f, 1f)  // #E0B450 brushed champagne gold
                : new Color(0.525f, 0.690f, 0.576f, 1f); // #86B093 soft sage chamfer
            Color recessCol = new Color(0.239f, 0.369f, 0.286f, 1f); // #3D5E49
            Color fillCol = isPrime
                ? new Color(0.306f, 0.455f, 0.357f, 1f)  // #4E745B
                : new Color(0.294f, 0.439f, 0.345f, 1f); // #4B7058

            float half = size * 0.5f;
            float margin = 8f;
            float outerHalf = half - margin;
            float rimThickness = isPrime ? 5.5f : 3.8f;
            float cornerR = 16f;

            for (int y = 0; y < size; y++)
            {
                float py = y + 0.5f - half;
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - half;
                    float sdf = SignedRoundBox(px, py, outerHalf, outerHalf, cornerR);
                    if (sdf > 1.5f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float outerAlpha = Mathf.Clamp01(0.75f - sdf / 1.5f);
                    Color c;
                    if (sdf > -rimThickness)
                    {
                        c = rimCol;
                    }
                    else if (sdf > -(rimThickness + 3.2f))
                    {
                        c = recessCol;
                    }
                    else
                    {
                        float shade = (py / outerHalf) * 0.03f;
                        c = new Color(
                            Mathf.Clamp01(fillCol.r + shade),
                            Mathf.Clamp01(fillCol.g + shade),
                            Mathf.Clamp01(fillCol.b + shade),
                            1f);
                    }

                    // Soft drop shadow just outside bottom edge
                    c.a *= outerAlpha;
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private Sprite GetOrCreateSeamlessPathSprite(int x, int y)
        {
            GridCoord entry = GridMapDefinition.PathCells[0];
            GridCoord exit = GridMapDefinition.PathCells[GridMapDefinition.PathCells.Count - 1];
            bool n = IsPathNeighbor(x, y + 1);
            bool e = IsPathNeighbor(x + 1, y) || (x == exit.X && y == exit.Y && exit.X == GridMapDefinition.Width - 1);
            bool s = IsPathNeighbor(x, y - 1);
            bool w = IsPathNeighbor(x - 1, y) || (x == entry.X && y == entry.Y && entry.X == 0);

            // Diagonal inner-corner checks so 90-degree turns curve cleanly without corner artifacts
            bool neMissing = n && e && !IsPathNeighbor(x + 1, y + 1);
            bool nwMissing = n && w && !IsPathNeighbor(x - 1, y + 1);
            bool seMissing = s && e && !IsPathNeighbor(x + 1, y - 1);
            bool swMissing = s && w && !IsPathNeighbor(x - 1, y - 1);

            int key =
                (n ? 1 : 0) |
                (e ? 2 : 0) |
                (s ? 4 : 0) |
                (w ? 8 : 0) |
                (neMissing ? 16 : 0) |
                (nwMissing ? 32 : 0) |
                (seMissing ? 64 : 0) |
                (swMissing ? 128 : 0);

            if (_pathSpritesByKey.TryGetValue(key, out Sprite cached))
            {
                return cached;
            }

            const int size = 128;
            const float shadowBand = 3.2f;
            const float curbWidth = 7.5f;
            const float outerCornerR = 18f;
            const float innerCornerR = 14f;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];

            Color stoneBase = new Color(0.875f, 0.839f, 0.765f, 1f);  // #DFD6C3 Warm Limestone
            Color curbLit = new Color(0.765f, 0.714f, 0.616f, 1f);    // #C3B69D
            Color curbShade = new Color(0.686f, 0.631f, 0.529f, 1f);  // #AF9F87
            Color grassShadow = new Color(0.275f, 0.420f, 0.325f, 0.44f);

            for (int py = 0; py < size; py++)
            {
                float fy = py + 0.5f;
                float dN = n ? 999f : (size - fy);
                float dS = s ? 999f : fy;

                for (int px = 0; px < size; px++)
                {
                    float fx = px + 0.5f;
                    float dE = e ? 999f : (size - fx);
                    float dW = w ? 999f : fx;

                    // Distance inward from any exposed outer grass border
                    float edgeDist = Mathf.Min(Mathf.Min(dN, dS), Mathf.Min(dE, dW));

                    // Round off convex outer corners where two adjacent edges meet grass
                    if (!n && !w && fx < outerCornerR && (size - fy) < outerCornerR)
                    {
                        float dx = outerCornerR - fx;
                        float dy = outerCornerR - (size - fy);
                        edgeDist = Mathf.Min(edgeDist, outerCornerR - Mathf.Sqrt(dx * dx + dy * dy));
                    }
                    if (!n && !e && (size - fx) < outerCornerR && (size - fy) < outerCornerR)
                    {
                        float dx = outerCornerR - (size - fx);
                        float dy = outerCornerR - (size - fy);
                        edgeDist = Mathf.Min(edgeDist, outerCornerR - Mathf.Sqrt(dx * dx + dy * dy));
                    }
                    if (!s && !w && fx < outerCornerR && fy < outerCornerR)
                    {
                        float dx = outerCornerR - fx;
                        float dy = outerCornerR - fy;
                        edgeDist = Mathf.Min(edgeDist, outerCornerR - Mathf.Sqrt(dx * dx + dy * dy));
                    }
                    if (!s && !e && (size - fx) < outerCornerR && fy < outerCornerR)
                    {
                        float dx = outerCornerR - (size - fx);
                        float dy = outerCornerR - fy;
                        edgeDist = Mathf.Min(edgeDist, outerCornerR - Mathf.Sqrt(dx * dx + dy * dy));
                    }

                    // Concave inner-corner curb nibs where two road segments turn 90 degrees
                    if (nwMissing && fx < innerCornerR && (size - fy) < innerCornerR)
                    {
                        float cornerDist = Mathf.Sqrt(fx * fx + (size - fy) * (size - fy)) - 4f;
                        edgeDist = Mathf.Min(edgeDist, cornerDist);
                    }
                    if (neMissing && (size - fx) < innerCornerR && (size - fy) < innerCornerR)
                    {
                        float cornerDist = Mathf.Sqrt((size - fx) * (size - fx) + (size - fy) * (size - fy)) - 4f;
                        edgeDist = Mathf.Min(edgeDist, cornerDist);
                    }
                    if (swMissing && fx < innerCornerR && fy < innerCornerR)
                    {
                        float cornerDist = Mathf.Sqrt(fx * fx + fy * fy) - 4f;
                        edgeDist = Mathf.Min(edgeDist, cornerDist);
                    }
                    if (seMissing && (size - fx) < innerCornerR && fy < innerCornerR)
                    {
                        float cornerDist = Mathf.Sqrt((size - fx) * (size - fx) + fy * fy) - 4f;
                        edgeDist = Mathf.Min(edgeDist, cornerDist);
                    }

                    float grain = (Mathf.PerlinNoise(fx * 0.11f + 3.1f, fy * 0.11f + 7.4f) - 0.5f) * 0.042f;
                    float fine = (Mathf.PerlinNoise(fx * 0.28f + 1.2f, fy * 0.28f + 2.8f) - 0.5f) * 0.018f;
                    float d = grain + fine;
                    Color innerStone = new Color(
                        Mathf.Clamp01(stoneBase.r + d),
                        Mathf.Clamp01(stoneBase.g + d * 0.96f),
                        Mathf.Clamp01(stoneBase.b + d * 0.88f),
                        1f);

                    float curbEdge = shadowBand + curbWidth;
                    if (edgeDist < shadowBand)
                    {
                        float a = Mathf.Clamp01(edgeDist / shadowBand);
                        pixels[py * size + px] = new Color(grassShadow.r, grassShadow.g, grassShadow.b, grassShadow.a * a);
                    }
                    else if (edgeDist < curbEdge + 1.5f)
                    {
                        float bevelT = Mathf.Clamp01((fy / size) * 0.65f + (1f - fx / size) * 0.35f);
                        Color curbCol = Color.Lerp(curbShade, curbLit, bevelT);
                        float blend = Mathf.Clamp01((edgeDist - (curbEdge - 0.75f)) / 2.25f);
                        pixels[py * size + px] = Color.Lerp(curbCol, innerStone, blend);
                    }
                    else
                    {
                        pixels[py * size + px] = innerStone;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            Sprite spr = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _pathSpritesByKey[key] = spr;
            return spr;
        }

        private static bool IsPathNeighbor(int x, int y)
        {
            if (x < 0 || x >= GridMapDefinition.Width || y < 0 || y >= GridMapDefinition.Height)
            {
                return false;
            }
            return GridMapDefinition.GetTile(x, y) == TileType.Path;
        }

        private static float SignedRoundBox(float px, float py, float halfW, float halfH, float radius)
        {
            float qx = Mathf.Abs(px) - (halfW - radius);
            float qy = Mathf.Abs(py) - (halfH - radius);
            float outLen = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            return outLen + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        private static Sprite CreateSoftEllipseShadowSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx * 0.92f + ny * ny * 1.65f);
                    float a = Mathf.Clamp01(1f - r) * 0.30f;
                    pixels[y * size + x] = new Color(0.06f, 0.14f, 0.09f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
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
