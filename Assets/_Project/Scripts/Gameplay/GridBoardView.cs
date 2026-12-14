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

        private GameSpriteCatalog _catalog;
        private Transform _boardContainer;
        private readonly SpriteRenderer[] _slotHighlights = new SpriteRenderer[GridMapDefinition.SlotCount];
        private SpriteRenderer _rangeCircle;
        private bool _initialized;

        public void Initialize(GameSpriteCatalog catalog)
        {
            if (_initialized) return;
            _catalog = catalog;
            _initialized = true;

            _boardContainer = new GameObject("BoardTiles").transform;
            _boardContainer.SetParent(transform, false);

            float tileScale = GridMapDefinition.TileSize; // PPU 256 -> 256px sprite is 1.0 unit

            for (int y = 0; y < GridMapDefinition.Height; y++)
            {
                for (int x = 0; x < GridMapDefinition.Width; x++)
                {
                    var coord = new GridCoord(x, y);
                    (float wx, float wy) = GridMapDefinition.CellToWorld(coord);
                    Vector3 pos = new Vector3(wx, wy, 0f);

                    // Grass base everywhere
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

            // Entrance / Exit subtle markers
            GridCoord entry = GridMapDefinition.PathCells[0];
            (float ex, float ey) = GridMapDefinition.CellToWorld(entry);
            CreateTileSprite("EntryMarker", _catalog.ProjDart, new Vector3(ex - 0.36f, ey, 0f), 0.45f, 3, new Color(0.98f, 0.85f, 0.2f, 0.95f));

            GridCoord exit = GridMapDefinition.PathCells[GridMapDefinition.PathCells.Count - 1];
            (float ox, float oy) = GridMapDefinition.CellToWorld(exit);
            CreateTileSprite("ExitMarker", _catalog.PipStar, new Vector3(ox + 0.36f, oy, 0f), 0.34f, 3, new Color(0.95f, 0.32f, 0.32f, 0.95f));

            // Decorative bushes
            for (int i = 0; i < DecorBushCells.Length; i++)
            {
                GridCoord dc = DecorBushCells[i];
                (float dx, float dy) = GridMapDefinition.CellToWorld(dc);
                CreateTileSprite($"DecorBush_{i}", _catalog.DecorBush, new Vector3(dx, dy, 0f), tileScale * 0.72f, 2, Color.white);
            }

            // Shared Range Circle (512px @ PPU 256 -> radius 1.0 unit at scale 1.0)
            _rangeCircle = CreateTileSprite("RangeCirclePreview", _catalog.RangeCircle, Vector3.zero, 1f, 4, Color.white);
            _rangeCircle.enabled = false;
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
    }
}
