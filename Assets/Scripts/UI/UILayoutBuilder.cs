using MazeOut.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace MazeOut.UI
{
    /// <summary>
    /// Dựng toàn bộ UI (Canvas, HUD, các panel) bằng code với UnityEngine.UI + LegacyRuntime.ttf.
    /// Dùng chung cho Editor tool "Setup Main Scene" (dựng 1 lần rồi lưu scene) và làm phương án dự phòng lúc runtime.
    /// Mọi kích thước tính theo reference resolution 540x960.
    /// </summary>
    public static class UILayoutBuilder
    {
        public const float ReferenceWidth = 540f;
        public const float ReferenceHeight = 960f;
        public const float HudHeight = 170f;
        public const float HudTopMargin = 10f;
        public const float BottomReservedHeight = 150f;

        private static Font s_builtinFont;

        public static Font ResolveFont(ThemeConfig theme)
        {
            if (theme != null && theme.uiFont != null) return theme.uiFont;
            if (s_builtinFont == null) s_builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return s_builtinFont;
        }

        // ------------------------------------------------------------------ Canvas / EventSystem

        public static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;

            go.AddComponent<AdaptiveCanvasScaler>();
            return canvas;
        }

        /// <summary>Tạo EventSystem với input module đúng với Active Input Handling (tránh lỗi InvalidOperationException).</summary>
        public static EventSystem EnsureEventSystem()
        {
            EventSystem existing = Object.FindFirstObjectByType<EventSystem>();
            if (existing != null) return existing;

            var go = new GameObject("EventSystem");
            var eventSystem = go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
            return eventSystem;
        }

        // ------------------------------------------------------------------ Full layout

        public static UIReferences BuildLayout(Transform canvasRoot, ThemeConfig theme)
        {
            var refs = new UIReferences();
            Font font = ResolveFont(theme);

            // Vùng bàn chơi: CameraFitter canh bàn vào giữa rect này. Không vẽ gì, không chặn raycast.
            refs.boardArea = CreateRect("BoardArea", canvasRoot);
            Stretch(refs.boardArea, 12f, 12f, HudTopMargin + HudHeight + 12f, BottomReservedHeight);

            // Khoảng trống dưới cùng dành cho booster sau này (hiện để trống).
            refs.boosterBar = CreateRect("BoosterBar_Reserved", canvasRoot);
            SetAnchors(refs.boosterBar, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f));
            refs.boosterBar.anchoredPosition = Vector2.zero;
            refs.boosterBar.sizeDelta = new Vector2(0f, BottomReservedHeight);

            BuildHud(canvasRoot, theme, font, refs);
            BuildWinPanel(canvasRoot, theme, font, refs);
            BuildLosePanel(canvasRoot, theme, font, refs);
            BuildLevelSelectPanel(canvasRoot, theme, font, refs);

            refs.toastText = CreateText("Toast", canvasRoot, "", 22, theme.textColor, TextAnchor.MiddleCenter, font);
            RectTransform toastRect = refs.toastText.rectTransform;
            SetAnchors(toastRect, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f));
            toastRect.anchoredPosition = new Vector2(0f, 40f);
            toastRect.sizeDelta = new Vector2(-40f, 70f);
            refs.toastText.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
            refs.toastText.raycastTarget = false;

            return refs;
        }

        private static void BuildHud(Transform root, ThemeConfig theme, Font font, UIReferences refs)
        {
            Image hud = CreateImage("HUD", root, theme.uiPanel, theme.panelTint, theme, true);
            RectTransform hudRect = hud.rectTransform;
            SetAnchors(hudRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
            hudRect.anchoredPosition = new Vector2(0f, -HudTopMargin);
            hudRect.sizeDelta = new Vector2(-20f, HudHeight);

            // Hàng 1: Level | Đồng hồ | Tim
            refs.levelText = CreateText("LevelText", hudRect, "LEVEL 1", 26, theme.textColor, TextAnchor.MiddleLeft, font);
            refs.levelText.supportRichText = true;
            Place(refs.levelText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -12f), new Vector2(180f, 68f));

            RectTransform timerGroup = CreateRect("TimerGroup", hudRect);
            Place(timerGroup, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(150f, 60f));
            refs.timerIcon = CreateImage("TimerIcon", timerGroup, theme.timerIcon, Color.white, theme, false);
            Place(refs.timerIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(40f, 40f));
            refs.timerText = CreateText("TimerText", timerGroup, "00:00", 34, theme.textColor, TextAnchor.MiddleLeft, font);
            RectTransform timerTextRect = refs.timerText.rectTransform;
            SetAnchors(timerTextRect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
            timerTextRect.offsetMin = new Vector2(48f, 0f);
            timerTextRect.offsetMax = Vector2.zero;

            refs.heartsRoot = CreateRect("Hearts", hudRect);
            Place(refs.heartsRoot, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -18f), new Vector2(160f, 48f));
            var layout = refs.heartsRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.spacing = 6f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            refs.heartTemplate = CreateImage("HeartTemplate", refs.heartsRoot, theme.heartFull, Color.white, theme, false);
            refs.heartTemplate.rectTransform.sizeDelta = new Vector2(40f, 40f);
            refs.heartTemplate.gameObject.SetActive(false);

            // Hàng 2: Restart | Levels | Auto-Solve
            Text unused;
            refs.restartButton = CreateButton("RestartButton", hudRect, "Restart", theme, font, 22, out unused);
            Place((RectTransform)refs.restartButton.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -98f), new Vector2(150f, 56f));
            refs.levelSelectButton = CreateButton("LevelSelectButton", hudRect, "Levels", theme, font, 22, out unused);
            Place((RectTransform)refs.levelSelectButton.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -98f), new Vector2(150f, 56f));
            refs.autoSolveButton = CreateButton("AutoSolveButton", hudRect, "Auto-Solve", theme, font, 22, out unused);
            Place((RectTransform)refs.autoSolveButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -98f), new Vector2(150f, 56f));
        }

        private static RectTransform CreateModal(string name, Transform root, ThemeConfig theme, Vector2 windowSize, out GameObject panelRoot)
        {
            Image overlay = CreateImage(name, root, null, theme.overlayColor, theme, false);
            overlay.raycastTarget = true; // chặn chạm xuống bàn chơi
            Stretch(overlay.rectTransform, 0f, 0f, 0f, 0f);
            panelRoot = overlay.gameObject;

            Image window = CreateImage("Window", overlay.rectTransform, theme.uiPanel, theme.panelTint, theme, true);
            Place(window.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, windowSize);
            return window.rectTransform;
        }

        private static Text CreateTitle(RectTransform window, string text, ThemeConfig theme, Font font)
        {
            Text title = CreateText("Title", window, text, 38, theme.textColor, TextAnchor.MiddleCenter, font);
            title.fontStyle = FontStyle.Bold;
            RectTransform rt = title.rectTransform;
            SetAnchors(rt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
            rt.anchoredPosition = new Vector2(0f, -28f);
            rt.sizeDelta = new Vector2(-40f, 60f);
            return title;
        }

        private static void BuildWinPanel(Transform root, ThemeConfig theme, Font font, UIReferences refs)
        {
            GameObject panel;
            RectTransform window = CreateModal("WinPanel", root, theme, new Vector2(440f, 400f), out panel);
            refs.winPanel = panel;
            CreateTitle(window, "LEVEL CLEAR!", theme, font);

            refs.winStatsText = CreateText("Stats", window, "", 28, theme.textColor, TextAnchor.MiddleCenter, font);
            refs.winStatsText.supportRichText = true;
            Place(refs.winStatsText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(380f, 150f));

            Text unused;
            refs.replayButton = CreateButton("ReplayButton", window, "Replay", theme, font, 24, out unused);
            Place((RectTransform)refs.replayButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-102f, 36f), new Vector2(180f, 64f));
            refs.nextButton = CreateButton("NextButton", window, "Next Level", theme, font, 24, out refs.nextButtonLabel);
            Place((RectTransform)refs.nextButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(102f, 36f), new Vector2(180f, 64f));
            panel.SetActive(false);
        }

        private static void BuildLosePanel(Transform root, ThemeConfig theme, Font font, UIReferences refs)
        {
            GameObject panel;
            RectTransform window = CreateModal("LosePanel", root, theme, new Vector2(440f, 360f), out panel);
            refs.losePanel = panel;
            CreateTitle(window, "GAME OVER", theme, font);

            refs.loseReasonText = CreateText("Reason", window, "", 32, theme.warningColor, TextAnchor.MiddleCenter, font);
            Place(refs.loseReasonText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(380f, 90f));

            Text unused;
            refs.loseRestartButton = CreateButton("RestartButton", window, "Restart", theme, font, 26, out unused);
            Place((RectTransform)refs.loseRestartButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(220f, 68f));
            panel.SetActive(false);
        }

        private static void BuildLevelSelectPanel(Transform root, ThemeConfig theme, Font font, UIReferences refs)
        {
            GameObject panel;
            RectTransform window = CreateModal("LevelSelectPanel", root, theme, new Vector2(460f, 600f), out panel);
            refs.levelSelectPanel = panel;
            CreateTitle(window, "SELECT LEVEL", theme, font);

            refs.levelGrid = CreateRect("Grid", window);
            Stretch(refs.levelGrid, 30f, 30f, 100f, 110f);
            var grid = refs.levelGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(88f, 88f);
            grid.spacing = new Vector2(12f, 12f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperCenter;

            Text unused;
            refs.levelButtonTemplate = CreateButton("LevelButtonTemplate", refs.levelGrid, "1", theme, font, 32, out unused);
            refs.levelButtonTemplate.gameObject.SetActive(false);

            refs.closeLevelSelectButton = CreateButton("CloseButton", window, "Close", theme, font, 24, out unused);
            Place((RectTransform)refs.closeLevelSelectButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(200f, 64f));
            panel.SetActive(false);
        }

        // ------------------------------------------------------------------ Primitives

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static Image CreateImage(string name, Transform parent, Sprite sprite, Color color, ThemeConfig theme, bool sliced)
        {
            RectTransform rt = CreateRect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = sprite != null && sliced;
            if (sprite != null && sliced)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = theme != null ? theme.uiPixelsPerUnitMultiplier : 1f;
            }
            else
            {
                image.preserveAspect = sprite != null;
            }
            return image;
        }

        public static Text CreateText(string name, Transform parent, string content, int size, Color color, TextAnchor alignment, Font font)
        {
            RectTransform rt = CreateRect(name, parent);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Button CreateButton(string name, Transform parent, string label, ThemeConfig theme, Font font, int fontSize, out Text labelText)
        {
            Image background = CreateImage(name, parent, theme.uiButton, theme.buttonTint, theme, true);
            background.raycastTarget = true;
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.6f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;

            labelText = CreateText("Label", background.rectTransform, label, fontSize, theme.buttonTextColor, TextAnchor.MiddleCenter, font);
            labelText.fontStyle = FontStyle.Bold;
            Stretch(labelText.rectTransform, 6f, 6f, 4f, 8f); // lệch lên 2px vì khung nút có bóng đáy
            return button;
        }

        public static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot;
        }

        /// <summary>Neo vào một điểm, pivot trùng anchor, đặt vị trí + kích thước cố định.</summary>
        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            SetAnchors(rt, anchor, anchor, pivot);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        /// <summary>Kéo giãn theo cha với lề trái/phải/trên/dưới.</summary>
        public static void Stretch(RectTransform rt, float left, float right, float top, float bottom)
        {
            SetAnchors(rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }
}
