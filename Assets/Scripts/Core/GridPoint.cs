using System;

namespace MazeOut.Core
{
    /// <summary>
    /// Tọa độ một ô lưới. Quy ước: (0,0) ở góc dưới-trái, x tăng sang phải, y tăng lên trên.
    /// Là struct [Serializable] để JsonUtility đọc được trực tiếp từ JSON: { "x": 1, "y": 2 }.
    /// </summary>
    [Serializable]
    public struct GridPoint : IEquatable<GridPoint>
    {
        public int x;
        public int y;

        public GridPoint(int x, int y)
        {
            this.x = x;
            this.y = y;
        }

        public static readonly GridPoint Zero = new GridPoint(0, 0);
        public static readonly GridPoint Up = new GridPoint(0, 1);
        public static readonly GridPoint Down = new GridPoint(0, -1);
        public static readonly GridPoint Left = new GridPoint(-1, 0);
        public static readonly GridPoint Right = new GridPoint(1, 0);

        public int ManhattanDistance(GridPoint other)
        {
            return Math.Abs(x - other.x) + Math.Abs(y - other.y);
        }

        public static GridPoint operator +(GridPoint a, GridPoint b) => new GridPoint(a.x + b.x, a.y + b.y);
        public static GridPoint operator -(GridPoint a, GridPoint b) => new GridPoint(a.x - b.x, a.y - b.y);
        public static bool operator ==(GridPoint a, GridPoint b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(GridPoint a, GridPoint b) => !(a == b);

        public bool Equals(GridPoint other) => this == other;
        public override bool Equals(object obj) => obj is GridPoint other && this == other;
        public override int GetHashCode() => (x * 397) ^ y;
        public override string ToString() => "(" + x + "," + y + ")";
    }
}
