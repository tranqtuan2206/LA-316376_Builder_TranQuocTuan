using System.Collections.Generic;

namespace MazeOut.Core
{
    /// <summary>
    /// Kiểm tra hình học của level: kích thước lưới, id trùng, điểm trong biên,
    /// các điểm liên tiếp kề nhau (Manhattan = 1), và không có ô nào bị 2 mũi tên (hoặc 1 mũi tên 2 lần) chiếm.
    /// Độ phức tạp: O(tổng số điểm) nhờ HashSet.
    /// </summary>
    public static class LevelValidator
    {
        /// <summary>Giới hạn do BfsSolver dùng bitmask ulong (64 bit).</summary>
        public const int MaxArrows = 64;

        public static List<string> Validate(LevelData level)
        {
            var errors = new List<string>();
            if (level == null)
            {
                errors.Add("Level is null (JSON parse failed?).");
                return errors;
            }

            if (level.gridWidth <= 0 || level.gridHeight <= 0)
                errors.Add("Invalid grid size " + level.gridWidth + "x" + level.gridHeight + ".");

            if (level.arrows == null || level.arrows.Length == 0)
            {
                errors.Add("Level has no arrows.");
                return errors;
            }

            if (level.arrows.Length > MaxArrows)
                errors.Add("Too many arrows (" + level.arrows.Length + "), solver supports at most " + MaxArrows + ".");

            var ids = new HashSet<string>();
            var occupied = new Dictionary<GridPoint, string>();

            for (int a = 0; a < level.arrows.Length; a++)
            {
                ArrowData arrow = level.arrows[a];
                if (arrow == null)
                {
                    errors.Add("Arrow #" + a + " is null.");
                    continue;
                }

                string id = string.IsNullOrEmpty(arrow.id) ? "#" + a : arrow.id;
                if (!ids.Add(id)) errors.Add("Duplicate arrow id '" + id + "'.");

                byte r, g, b, al;
                if (!ColorHex.TryParse(arrow.colorHex, out r, out g, out b, out al))
                    errors.Add("Arrow " + id + ": invalid colorHex '" + arrow.colorHex + "'.");

                if (arrow.points == null || arrow.points.Length < 2)
                {
                    errors.Add("Arrow " + id + ": needs at least 2 points.");
                    continue;
                }

                for (int i = 0; i < arrow.points.Length; i++)
                {
                    GridPoint p = arrow.points[i];
                    if (!level.IsInside(p))
                        errors.Add("Arrow " + id + ": point " + p + " is out of bounds.");

                    if (i > 0 && p.ManhattanDistance(arrow.points[i - 1]) != 1)
                        errors.Add("Arrow " + id + ": points " + arrow.points[i - 1] + " -> " + p + " are not orthogonally adjacent.");

                    string owner;
                    if (occupied.TryGetValue(p, out owner))
                        errors.Add("Arrow " + id + ": cell " + p + " overlaps arrow " + owner + ".");
                    else
                        occupied[p] = id;
                }
            }

            return errors;
        }
    }
}
