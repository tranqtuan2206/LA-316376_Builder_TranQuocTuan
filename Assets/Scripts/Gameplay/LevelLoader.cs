using System;
using System.Collections.Generic;
using MazeOut.Core;
using UnityEngine;

namespace MazeOut.Gameplay
{
    /// <summary>
    /// Nạp mọi file JSON trong Assets/Resources/Levels/, sắp xếp theo tên file (ordinal).
    /// Thêm level_06.json là tự có Level 6, không cần sửa code.
    /// Lưu ý: luôn đặt tên có số 0 đứng trước (level_06, level_10) để thứ tự chữ cái = thứ tự số.
    /// </summary>
    public static class LevelLoader
    {
        public const string ResourcesFolder = "Levels";

        public static List<LevelData> LoadAll(List<string> errors = null)
        {
            TextAsset[] assets = Resources.LoadAll<TextAsset>(ResourcesFolder);
            Array.Sort(assets, (a, b) => string.CompareOrdinal(a.name, b.name));

            var levels = new List<LevelData>(assets.Length);
            foreach (TextAsset asset in assets)
            {
                LevelData level;
                string parseError;
                if (!TryParse(asset.text, out level, out parseError))
                {
                    if (errors != null) errors.Add(asset.name + ": " + parseError);
                    continue;
                }

                List<string> problems = LevelValidator.Validate(level);
                if (problems.Count > 0)
                {
                    if (errors != null) errors.Add(asset.name + ": " + string.Join(" | ", problems));
                    continue;
                }

                // Kiểm tra nhanh khả năng giải O(N^2) để loại màn có vòng kẹt ngay lúc nạp (không chạy BFS).
                List<string> deadlockedArrowIds;
                string solveError;
                if (!BfsSolver.IsSolvable(level, out deadlockedArrowIds, out solveError))
                {
                    if (errors != null) errors.Add(asset.name + ": " + solveError);
                    continue;
                }
                levels.Add(level);
            }
            return levels;
        }

        public static bool TryParse(string json, out LevelData level, out string error)
        {
            level = null;
            error = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Empty JSON.";
                return false;
            }
            try
            {
                level = JsonUtility.FromJson<LevelData>(json);
            }
            catch (Exception e)
            {
                error = "JSON parse error: " + e.Message;
                return false;
            }
            if (level == null)
            {
                error = "JSON parse returned null.";
                return false;
            }
            level.Normalize();
            return true;
        }
    }
}
