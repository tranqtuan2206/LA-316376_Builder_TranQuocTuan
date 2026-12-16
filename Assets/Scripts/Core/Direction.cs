namespace MazeOut.Core
{
    public enum Direction
    {
        None = 0,
        Up,
        Down,
        Left,
        Right
    }

    public static class DirectionUtil
    {
        /// <summary>Đổi vector chênh lệch (dx, dy) có độ dài 1 thành hướng. Trả về None nếu không hợp lệ.</summary>
        public static Direction FromDelta(GridPoint delta)
        {
            if (delta == GridPoint.Up) return Direction.Up;
            if (delta == GridPoint.Down) return Direction.Down;
            if (delta == GridPoint.Left) return Direction.Left;
            if (delta == GridPoint.Right) return Direction.Right;
            return Direction.None;
        }

        public static GridPoint ToDelta(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return GridPoint.Up;
                case Direction.Down: return GridPoint.Down;
                case Direction.Left: return GridPoint.Left;
                case Direction.Right: return GridPoint.Right;
                default: return GridPoint.Zero;
            }
        }

        /// <summary>Góc quay (độ) cho sprite mặc định hướng sang Phải.</summary>
        public static float ToAngleDegrees(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return 90f;
                case Direction.Left: return 180f;
                case Direction.Down: return 270f;
                default: return 0f;
            }
        }
    }
}
