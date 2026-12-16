using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MazeOut.Core;
using MazeOut.Gameplay;
using MazeOut.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MazeOut.EditorTools
{
    /// <summary>
    /// Menu Tools/MazeOut:
    ///   1. Generate Pixel Placeholders  -> ghi PNG pixel art vào Assets/Art/Placeholders + cấu hình import.
    ///   2. Setup Main Scene             -> dựng toàn bộ scene, nối tham chiếu, lưu Assets/Scenes/Main.unity.
    ///   3. Validate All Levels (BFS)    -> kiểm tra hình học + chạy BfsSolver cho mọi JSON, in bảng tóm tắt.
    /// </summary>
    public static class MazeOutEditorTools
    {
        public const string ArtFolder = "Assets/Art/Placeholders";
        public const string MaterialFolder = "Assets/Art/Materials";
        public const string MaterialPath = MaterialFolder + "/PixelUnlit.mat";
        public const string SettingsFolder = "Assets/Settings";
        public const string ThemePath = SettingsFolder + "/MazeOutTheme.asset";
        public const string SceneFolder = "Assets/Scenes";
        public const string ScenePath = SceneFolder + "/Main.unity";
        public const string LevelsFolder = "Assets/Resources/Levels";

        // ================================================================== 1. Placeholders

        [MenuItem("Tools/MazeOut/1. Generate Pixel Placeholders", false, 1)]
        public static void GeneratePixelPlaceholdersMenu()
        {
            GeneratePlaceholders(true);
        }

        /// <param name="interactive">true: hỏi trước khi ghi đè file đã có (có thể là art của bạn). false: chỉ tạo file còn thiếu.</param>
        private static bool GeneratePlaceholders(bool interactive)
        {
            EnsureFolder(ArtFolder);
            List<PixelImage> images = PixelArtGenerator.CreateAll();

            int existingCount = images.Count(img => File.Exists(ToFullPath(ArtFolder + "/" + img.fileName)));
            bool skipExisting = !interactive;
            if (interactive && existingCount > 0)
            {
                int choice = EditorUtility.DisplayDialogComplex(
                    "MazeOut - Pixel Placeholders",
                    existingCount + " PNG file(s) already exist in " + ArtFolder + ".\nThey may be your own art.",
                    "Overwrite all", "Cancel", "Only create missing");
                if (choice == 1) return false;
                skipExisting = choice == 2;
            }

            var written = new List<string>();
            foreach (PixelImage img in images)
            {
                string assetPath = ArtFolder + "/" + img.fileName;
                string fullPath = ToFullPath(assetPath);
                if (skipExisting && File.Exists(fullPath)) continue;

                var texture = new Texture2D(img.width, img.height, TextureFormat.RGBA32, false);
                texture.SetPixels32(img.pixels);
                texture.Apply();
                File.WriteAllBytes(fullPath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                written.Add(assetPath);
            }

            AssetDatabase.Refresh();

            // Áp thiết lập import rõ ràng (postprocessor cũng làm việc này, đây là lớp bảo hiểm).
            foreach (string assetPath in written)
            {
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;
                string name = Path.GetFileNameWithoutExtension(assetPath);
                if (name.StartsWith("ui_", StringComparison.Ordinal)) importer.spriteBorder = new Vector4(5, 5, 5, 5);
                PixelArtImportSettings.Apply(importer, name);
                importer.SaveAndReimport();
            }

            Debug.Log("[MazeOut] Pixel placeholders: wrote " + written.Count + " file(s) to " + ArtFolder +
                      (written.Count > 0 ? "\n - " + string.Join("\n - ", written) : ""));
            return true;
        }

        private static bool AllPlaceholdersExist()
        {
            return PixelArtGenerator.CreateAll().All(img => File.Exists(ToFullPath(ArtFolder + "/" + img.fileName)));
        }

        // ================================================================== 2. Scene

        [MenuItem("Tools/MazeOut/2. Setup Main Scene", false, 2)]
        public static void SetupMainScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (!AllPlaceholdersExist()) GeneratePlaceholders(false);
            Material material = EnsureMaterial();
            ThemeConfig theme = EnsureTheme(material);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var cam = cameraGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = theme.backgroundColor;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 50f;
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            cameraGo.AddComponent<AudioListener>();
            var fitter = cameraGo.AddComponent<CameraFitter>();

            // Board
            var boardGo = new GameObject("Board");
            var boardView = boardGo.AddComponent<BoardView>();

            // UI
            Canvas canvas = UILayoutBuilder.CreateCanvas("UI");
            var ui = canvas.gameObject.AddComponent<UIManager>();
            UIReferences refs = UILayoutBuilder.BuildLayout(canvas.transform, theme);
            ui.AssignReferences(theme, refs);
            EditorUtility.SetDirty(ui);
            UILayoutBuilder.EnsureEventSystem();

            // GameManager
            var managerGo = new GameObject("GameManager");
            var manager = managerGo.AddComponent<GameManager>();

            // Nối tham chiếu qua SerializedObject (giữ field private, vẫn serialize vào scene).
            Wire(boardView, "theme", theme);
            Wire(boardView, "worldCamera", cam);
            Wire(fitter, "theme", theme);
            Wire(fitter, "boardArea", refs.boardArea);
            Wire(manager, "boardView", boardView);
            Wire(manager, "cameraFitter", fitter);
            Wire(manager, "ui", ui);

            EnsureFolder(SceneFolder);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            // Đưa Main.unity lên đầu Build Settings.
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            // Kích thước canvas WebGL mặc định (dọc 540x960).
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;

            Selection.activeGameObject = managerGo;
            Debug.Log("[MazeOut] Scene ready at " + ScenePath + ". Press Play.");
        }

        private static Material EnsureMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null) return material;

            // URP 2D project: Sprite-Unlit-Default (không cần Light2D). Built-in: Sprites/Default.
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogError("[MazeOut] Could not find an unlit sprite shader. Assign ThemeConfig.pixelMaterial manually.");
                return null;
            }

            EnsureFolder(MaterialFolder);
            material = new Material(shader) { name = "PixelUnlit" };
            AssetDatabase.CreateAsset(material, MaterialPath);
            AssetDatabase.SaveAssets();
            return material;
        }

        private static ThemeConfig EnsureTheme(Material material)
        {
            var theme = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemePath);
            if (theme == null)
            {
                EnsureFolder(SettingsFolder);
                theme = ScriptableObject.CreateInstance<ThemeConfig>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }

            // Chỉ điền ô còn trống => không ghi đè sprite bạn đã tự gán.
            if (theme.gridDot == null) theme.gridDot = LoadSprite("grid_dot.png");
            if (theme.arrowHead == null) theme.arrowHead = LoadSprite("arrow_head.png");
            if (theme.heartFull == null) theme.heartFull = LoadSprite("heart_full.png");
            if (theme.heartEmpty == null) theme.heartEmpty = LoadSprite("heart_empty.png");
            if (theme.timerIcon == null) theme.timerIcon = LoadSprite("timer_icon.png");
            if (theme.uiPanel == null) theme.uiPanel = LoadSprite("ui_panel.png");
            if (theme.uiButton == null) theme.uiButton = LoadSprite("ui_button.png");
            if (theme.pixelMaterial == null) theme.pixelMaterial = material;

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            return theme;
        }

        private static Sprite LoadSprite(string fileName)
        {
            string path = ArtFolder + "/" + fileName;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning("[MazeOut] Sprite not found at " + path + " (run step 1).");
            return sprite;
        }

        private static void Wire(Object target, string propertyName, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogError("[MazeOut] Field '" + propertyName + "' not found on " + target.GetType().Name);
                return;
            }
            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ================================================================== 3. Validate

        [MenuItem("Tools/MazeOut/3. Validate All Levels (BFS)", false, 3)]
        public static void ValidateAllLevels()
        {
            string folder = ToFullPath(LevelsFolder);
            if (!Directory.Exists(folder))
            {
                Debug.LogError("[MazeOut] Folder not found: " + LevelsFolder);
                return;
            }

            string[] files = Directory.GetFiles(folder, "*.json");
            Array.Sort(files, (a, b) => string.CompareOrdinal(Path.GetFileName(a), Path.GetFileName(b)));

            var table = new StringBuilder();
            table.AppendLine("[MazeOut] Level validation (" + files.Length + " file(s))");
            table.AppendLine(Row("File", "Grid", "Arrows", "Time", "Lives", "Geometry", "Solvable", "MinSteps", "Depth", "States", "ms"));
            table.AppendLine(new string('-', 118));

            int passed = 0;
            foreach (string file in files)
            {
                string name = Path.GetFileName(file);
                LevelData level;
                string parseError;
                if (!LevelLoader.TryParse(File.ReadAllText(file), out level, out parseError))
                {
                    table.AppendLine(Row(name, "-", "-", "-", "-", "PARSE ERR", "-", "-", "-", "-", "-"));
                    Debug.LogError("[MazeOut] " + name + ": " + parseError);
                    continue;
                }

                string grid = level.gridWidth + "x" + level.gridHeight;
                List<string> errors = LevelValidator.Validate(level);
                if (errors.Count > 0)
                {
                    table.AppendLine(Row(name, grid, level.ArrowCount.ToString(), level.timeLimitSeconds.ToString("0"),
                        level.maxLives.ToString(), "INVALID", "-", "-", "-", "-", "-"));
                    Debug.LogError("[MazeOut] " + name + " geometry errors:\n - " + string.Join("\n - ", errors));
                    continue;
                }

                SolveResult r = BfsSolver.Solve(level);
                table.AppendLine(Row(name, grid, level.ArrowCount.ToString(), level.timeLimitSeconds.ToString("0"),
                    level.maxLives.ToString(), "OK", r.isSolvable ? "YES" : "NO",
                    r.isSolvable ? r.minSteps.ToString() : "-",
                    r.isSolvable ? r.dependencyDepth.ToString() : "-",
                    r.statesExplored + (r.hitStateCap ? "*" : ""),
                    r.elapsedMilliseconds.ToString("0.0")));

                if (r.isSolvable)
                {
                    passed++;
                    table.AppendLine("      order: " + string.Join(" > ", r.solutionArrowIds));
                }
                else
                {
                    Debug.LogError("[MazeOut] " + name + " is UNSOLVABLE. Deadlocked arrows: " + string.Join(", ", r.deadlockedArrowIds));
                }
            }

            table.AppendLine(new string('-', 118));
            table.AppendLine("Passed " + passed + "/" + files.Length + "   (* = BFS state cap hit, greedy fallback used)");
            if (passed == files.Length) Debug.Log(table.ToString());
            else Debug.LogWarning(table.ToString());

            EditorUtility.DisplayDialog("MazeOut - Validate Levels",
                "Passed " + passed + "/" + files.Length + " level(s).\nSee the Console for the full table.", "OK");
        }

        private static string Row(params string[] cells)
        {
            int[] widths = { 16, 7, 8, 6, 7, 11, 10, 10, 7, 10, 8 };
            var sb = new StringBuilder();
            for (int i = 0; i < cells.Length; i++) sb.Append(cells[i].PadRight(i < widths.Length ? widths[i] : 10));
            return sb.ToString();
        }

        // ================================================================== Helpers

        private static string ToFullPath(string assetPath)
        {
            // Application.dataPath = ".../Project/Assets"
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, assetPath);
        }

        private static void EnsureFolder(string assetFolder)
        {
            string full = ToFullPath(assetFolder);
            if (Directory.Exists(full)) return;
            Directory.CreateDirectory(full);
            AssetDatabase.Refresh();
        }
    }
}
