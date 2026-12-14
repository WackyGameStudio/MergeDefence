using System;

namespace MergeDefence.Core
{
    public enum TowerType
    {
        Dart = 0,
        Bomb = 1,
        Ice = 2,
        Lightning = 3,
        Joker = 4
    }

    public enum BalloonTier
    {
        Red = 0,
        Blue = 1,
        Green = 2,
        Yellow = 3,
        Pink = 4,
        Ceramic = 5,
        Moab = 6,
        Lead = 7,
        Regrow = 8,
        Shielded = 9,
        Turbo = 10,
        Bfb = 11,
        Zomg = 12
    }

    public enum DamageSourceType
    {
        Physical = 0,
        Explosive = 1,
        Frost = 2,
        Electric = 3,
        Piercing = 4
    }

    public enum GamePhase
    {
        Title = 0,
        Prep = 1,
        Combat = 2,
        Victory = 3,
        GameOver = 4
    }

    public enum TileType
    {
        Decor = 0,
        Path = 1,
        TowerSlot = 2
    }

    public enum TargetingMode
    {
        First = 0,
        Strong = 1,
        Close = 2
    }

    public enum DragActionType
    {
        None = 0,
        StandardMerge = 1,
        JokerCopy = 2,
        RelocateMove = 3,
        RelocateSwap = 4
    }

    public readonly struct GridCoord : IEquatable<GridCoord>
    {
        public readonly int X;
        public readonly int Y;

        public GridCoord(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(GridCoord other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is GridCoord other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (X * 397) ^ Y;
            }
        }

        public static bool operator ==(GridCoord left, GridCoord right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(GridCoord left, GridCoord right)
        {
            return !left.Equals(right);
        }

        public override string ToString()
        {
            return "(" + X + ", " + Y + ")";
        }
    }

    public sealed class TowerUnit
    {
        public int Id { get; }
        public TowerType Type { get; internal set; }
        public int Pip { get; internal set; }
        public TargetingMode Targeting { get; set; }

        public TowerUnit(int id, TowerType type, int pip, TargetingMode targeting = TargetingMode.First)
        {
            Id = id;
            Type = type;
            Pip = pip;
            Targeting = targeting;
        }
    }

    public readonly struct DragEvaluation
    {
        public readonly DragActionType Action;
        public readonly int SpCost;
        public readonly bool CanAfford;
        public readonly bool IsAllowed;

        public DragEvaluation(DragActionType action, int spCost, bool canAfford, bool isAllowed)
        {
            Action = action;
            SpCost = spCost;
            CanAfford = canAfford;
            IsAllowed = isAllowed;
        }
    }
}
