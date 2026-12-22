using System;
using System.Collections.Generic;

namespace Celestial
{
    [Serializable]
    public struct Cell : IEquatable<Cell>
    {
        public int x, y;
        public Cell(int x, int y) { this.x = x; this.y = y; }
        public bool Equals(Cell other) => x == other.x && y == other.y;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => unchecked(x * 397 ^ y);
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
        public static Cell operator +(Cell a, Cell b) => new Cell(a.x + b.x, a.y + b.y);
        public static Cell operator -(Cell a, Cell b) => new Cell(a.x - b.x, a.y - b.y);
        public override string ToString() => $"({x}, {y})";
    }

    public enum Direction { Up, Right, Down, Left }
    public static class Directions
    {
        private static readonly Cell[] Vectors = {new Cell(0,1),new Cell(1,0),new Cell(0,-1),new Cell(-1,0)};
        public static Cell Vector(this Direction direction) => Vectors[(int)direction];
    }

    [Serializable]
    public sealed class ArrowData
    {
        public int id, colorIndex, twinId, keyId;
        public List<Cell> cells = new List<Cell>();
        public Direction direction;
        public Cell Head => cells[cells.Count - 1];
    }

    public enum TileType { Obstacle, RotationClockwise, RotationCounterclockwise, Wormhole, Orbit, Fragile, Gravity }

    [Serializable]
    public sealed class TileData
    {
        public Cell cell, destination;
        public TileType type;
        public Direction direction;
        public int triggerId;
        public List<Cell> orbit = new List<Cell>();
    }

    [Serializable]
    public sealed class LevelData
    {
        public int width = 5, height = 5, seed, generatorVersion = 1, levelId;
        public List<ArrowData> arrows = new List<ArrowData>();
        public List<TileData> tiles = new List<TileData>();
        public List<int> solution = new List<int>();
        public List<int> constellationChain = new List<int>();
        public float difficulty;
        public bool usedFallback;
        public bool Contains(Cell cell) => cell.x >= 0 && cell.y >= 0 && cell.x < width && cell.y < height;
    }

    public sealed class ArrowRoute
    {
        public int ArrowId { get; internal set; }
        public List<Cell> HeadPath { get; } = new List<Cell>();
        public List<int> PortalSteps { get; } = new List<int>();
    }

    public sealed class MoveResult
    {
        public bool Success { get; internal set; }
        public Cell? BlockedAt { get; internal set; }
        public int BlockerId { get; internal set; }
        public string Reason { get; internal set; } = "";
        public List<ArrowRoute> Routes { get; } = new List<ArrowRoute>();
    }
}

