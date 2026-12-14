using System;
using System.Collections.Generic;

namespace MergeDefence.Core
{
    /// <summary>
    /// Fixed 16x7 grid map definition ("Meadow Switchback Courtyard") with 34 path cells and 66 tower slots (10 Prime + 56 Outer).
    /// </summary>
    public static class GridMapDefinition
    {
        public const int Width = 16;
        public const int Height = 7;
        public const float TileSize = 1.14f;
        public const float BoardCenterX = 0f;
        public const float BoardCenterY = 0.34f;

        private static readonly GridCoord[] WaypointCornerCoords = new GridCoord[]
        {
            new GridCoord(0, 5),
            new GridCoord(5, 5),
            new GridCoord(5, 3),
            new GridCoord(2, 3),
            new GridCoord(2, 1),
            new GridCoord(10, 1),
            new GridCoord(10, 5),
            new GridCoord(13, 5),
            new GridCoord(13, 1),
            new GridCoord(15, 1)
        };

        private static readonly GridCoord[] PrimeSlotCoords = new GridCoord[]
        {
            // Left hairpin pocket (2)
            new GridCoord(3, 4),
            new GridCoord(4, 4),
            // Center arena 2x2 (4)
            new GridCoord(8, 3),
            new GridCoord(9, 3),
            new GridCoord(8, 2),
            new GridCoord(9, 2),
            // Right courtyard 2x2 (4)
            new GridCoord(11, 4),
            new GridCoord(12, 4),
            new GridCoord(11, 3),
            new GridCoord(12, 3)
        };

        private static readonly GridCoord[] OuterSlotCoords;

        private static readonly GridCoord[] AllSlotCoords;
        private static readonly GridCoord[] OrderedPathCoords;
        private static readonly TileType[,] GridTiles;
        private static readonly Dictionary<GridCoord, int> SlotIndexByCoord;
        private static readonly HashSet<GridCoord> PrimeSlotSet;

        static GridMapDefinition()
        {
            GridTiles = new TileType[Width, Height];
            SlotIndexByCoord = new Dictionary<GridCoord, int>(66);
            PrimeSlotSet = new HashSet<GridCoord>(PrimeSlotCoords);

            var pathList = new List<GridCoord>(36);
            for (int i = 0; i < WaypointCornerCoords.Length - 1; i++)
            {
                GridCoord a = WaypointCornerCoords[i];
                GridCoord b = WaypointCornerCoords[i + 1];
                int dx = Math.Sign(b.X - a.X);
                int dy = Math.Sign(b.Y - a.Y);

                int cx = a.X;
                int cy = a.Y;
                if (i == 0)
                {
                    AddPathCell(pathList, new GridCoord(cx, cy));
                }

                while (cx != b.X || cy != b.Y)
                {
                    cx += dx;
                    cy += dy;
                    AddPathCell(pathList, new GridCoord(cx, cy));
                }
            }
            OrderedPathCoords = pathList.ToArray();

            var outerList = new List<GridCoord>(56);
            for (int y = Height - 1; y >= 0; y--)
            {
                for (int x = 1; x <= Width - 2; x++)
                {
                    var coord = new GridCoord(x, y);
                    if (GridTiles[x, y] != TileType.Path && !PrimeSlotSet.Contains(coord))
                    {
                        outerList.Add(coord);
                    }
                }
            }
            OuterSlotCoords = outerList.ToArray();

            var slotList = new List<GridCoord>(66);
            slotList.AddRange(PrimeSlotCoords);
            slotList.AddRange(OuterSlotCoords);
            AllSlotCoords = slotList.ToArray();

            for (int i = 0; i < AllSlotCoords.Length; i++)
            {
                GridCoord coord = AllSlotCoords[i];
                GridTiles[coord.X, coord.Y] = TileType.TowerSlot;
                SlotIndexByCoord[coord] = i;
            }
        }

        private static void AddPathCell(List<GridCoord> list, GridCoord coord)
        {
            list.Add(coord);
            GridTiles[coord.X, coord.Y] = TileType.Path;
        }

        public static IReadOnlyList<GridCoord> WaypointCorners => WaypointCornerCoords;
        public static IReadOnlyList<GridCoord> PathCells => OrderedPathCoords;
        public static IReadOnlyList<GridCoord> SlotCoords => AllSlotCoords;
        public static int SlotCount => AllSlotCoords.Length;

        public static TileType GetTile(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height)
            {
                return TileType.Decor;
            }
            return GridTiles[x, y];
        }

        public static bool IsInBounds(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }

        public static bool IsPrimeSlot(GridCoord coord)
        {
            return PrimeSlotSet.Contains(coord);
        }

        public static int GetSlotIndex(GridCoord coord)
        {
            return SlotIndexByCoord.TryGetValue(coord, out int idx) ? idx : -1;
        }

        public static GridCoord GetSlotCoord(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= AllSlotCoords.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            }
            return AllSlotCoords[slotIndex];
        }

        public static (float x, float y) CellToWorld(GridCoord coord)
        {
            float originX = BoardCenterX - (Width - 1) * 0.5f * TileSize;
            float originY = BoardCenterY - (Height - 1) * 0.5f * TileSize;
            return (originX + coord.X * TileSize, originY + coord.Y * TileSize);
        }

        public static bool TryWorldToCell(float wx, float wy, out GridCoord coord)
        {
            float originX = BoardCenterX - (Width - 1) * 0.5f * TileSize;
            float originY = BoardCenterY - (Height - 1) * 0.5f * TileSize;
            int gx = (int)Math.Round((wx - originX) / TileSize, MidpointRounding.AwayFromZero);
            int gy = (int)Math.Round((wy - originY) / TileSize, MidpointRounding.AwayFromZero);

            if (!IsInBounds(gx, gy))
            {
                coord = default(GridCoord);
                return false;
            }

            // Ensure pointer actually lies within the tile bounds (half-tile threshold)
            (float cx, float cy) = CellToWorld(new GridCoord(gx, gy));
            float half = TileSize * 0.52f;
            if (Math.Abs(wx - cx) > half || Math.Abs(wy - cy) > half)
            {
                coord = default(GridCoord);
                return false;
            }

            coord = new GridCoord(gx, gy);
            return true;
        }
    }
}
