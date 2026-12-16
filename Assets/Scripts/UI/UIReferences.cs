using System;
using UnityEngine;
using UnityEngine.UI;

namespace MazeOut.UI
{
    /// <summary>
    /// Gom mọi tham chiếu UI vào một chỗ. UILayoutBuilder tạo và trả về object này;
    /// Editor tool gán nó vào UIManager rồi lưu scene => tham chiếu được serialize sẵn.
    /// </summary>
    [Serializable]
    public class UIReferences
    {
        [Header("Layout")]
        public RectTransform boardArea;
        public RectTransform boosterBar;

        [Header("HUD")]
        public Text levelText;
        public Image timerIcon;
        public Text timerText;
        public RectTransform heartsRoot;
        public Image heartTemplate;
        public Button restartButton;
        public Button levelSelectButton;
        public Button autoSolveButton;

        [Header("Win Panel")]
        public GameObject winPanel;
        public Text winStatsText;
        public Button replayButton;
        public Button nextButton;
        public Text nextButtonLabel;

        [Header("Lose Panel")]
        public GameObject losePanel;
        public Text loseReasonText;
        public Button loseRestartButton;

        [Header("Level Select")]
        public GameObject levelSelectPanel;
        public RectTransform levelGrid;
        public Button levelButtonTemplate;
        public Button closeLevelSelectButton;

        [Header("Toast")]
        public Text toastText;

        public bool IsComplete =>
            boardArea != null && levelText != null && timerText != null && heartsRoot != null && heartTemplate != null &&
            restartButton != null && levelSelectButton != null && autoSolveButton != null &&
            winPanel != null && winStatsText != null && replayButton != null && nextButton != null &&
            losePanel != null && loseReasonText != null && loseRestartButton != null &&
            levelSelectPanel != null && levelGrid != null && levelButtonTemplate != null &&
            closeLevelSelectButton != null && toastText != null;
    }
}
