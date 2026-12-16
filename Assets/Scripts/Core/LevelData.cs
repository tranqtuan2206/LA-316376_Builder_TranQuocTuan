using System;

namespace MazeOut.Core
{
    /// <summary>
    /// Một mũi tên gấp khúc. points được sắp xếp từ ĐUÔI (points[0]) tới ĐẦU (points[last]).
    /// Hai điểm liên tiếp phải kề nhau theo chiều ngang/dọc (khoảng cách Manhattan = 1).
    /// </summary>
    [Serializable]
    public class ArrowData
    {
        public string id;
        public string colorHex;
        public GridPoint[] points;

        public int Length => points == null ? 0 : points.Length;
        public GridPoint Tail => points[0];
        public GridPoint Head => points[points.Length - 1];

        /// <summary>Hướng của đầu mũi tên = points[last] - points[last - 1].</summary>
        public Direction HeadDirection
        {
            get
            {
                if (Length < 2) return Direction.None;
                return DirectionUtil.FromDelta(points[points.Length - 1] - points[points.Length - 2]);
            }
        }
    }

    /// <summary>
    /// Dữ liệu một màn chơi, tương thích JsonUtility (chỉ dùng field public, mảng, struct [Serializable]).
    /// </summary>
    [Serializable]
    public class LevelData
    {
        public const int DefaultMaxLives = 3;
        public const float DefaultTimeLimit = 60f;

        public int levelId;
        public string levelName;
        public int gridWidth;
        public int gridHeight;
        public float timeLimitSeconds;
        public int maxLives = DefaultMaxLives;
        public ArrowData[] arrows;

        public int ArrowCount => arrows == null ? 0 : arrows.Length;

        /// <summary>Điền giá trị mặc định cho các trường bị thiếu/không hợp lệ trong JSON.</summary>
        public void Normalize()
        {
            if (arrows == null) arrows = new ArrowData[0];
            if (maxLives <= 0) maxLives = DefaultMaxLives;
            if (timeLimitSeconds <= 0f) timeLimitSeconds = DefaultTimeLimit;
            if (string.IsNullOrEmpty(levelName)) levelName = "Level " + levelId;
            for (int i = 0; i < arrows.Length; i++)
            {
                if (arrows[i] == null) continue;
                if (string.IsNullOrEmpty(arrows[i].id)) arrows[i].id = "A" + (i + 1);
                if (arrows[i].points == null) arrows[i].points = new GridPoint[0];
            }
        }

        public bool IsInside(GridPoint p)
        {
            return p.x >= 0 && p.x < gridWidth && p.y >= 0 && p.y < gridHeight;
        }
    }
}
