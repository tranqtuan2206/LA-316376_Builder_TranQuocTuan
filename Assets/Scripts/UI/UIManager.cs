using System;
using System.Collections;
using System.Collections.Generic;
using MazeOut.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace MazeOut.UI
{
    /// <summary>
    /// Hiển thị HUD + panel và phát sự kiện khi người chơi bấm nút.
    /// Không biết gì về luật chơi: GameManager gọi các hàm Set*/Show* và lắng nghe các event.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [SerializeField] private ThemeConfig theme;
        [SerializeField] private UIReferences refs = new UIReferences();

        private readonly List<Image> _hearts = new List<Image>();
        private readonly List<Button> _levelButtons = new List<Button>();
        private CanvasGroup _toastGroup;
        private Coroutine _toastRoutine;
        private int _levelCount;
        private int _currentLevelIndex;

        public event Action RestartRequested;
        public event Action NextRequested;
        public event Action AutoSolveRequested;
        public event Action<int> LevelSelected;
        public event Action<bool> LevelSelectVisibilityChanged;

        public UIReferences References => refs;

        /// <summary>Editor tool gọi hàm này sau khi dựng layout để serialize tham chiếu.</summary>
        public void AssignReferences(ThemeConfig themeConfig, UIReferences references)
        {
            theme = themeConfig;
            refs = references;
        }

        private void Awake()
        {
            UILayoutBuilder.EnsureEventSystem();

            // Dự phòng: nếu scene thiếu tham chiếu (vd. dựng tay), tự dựng layout lúc chạy.
            if (refs == null || !refs.IsComplete)
            {
                Debug.LogWarning("[MazeOut] UIManager references incomplete, building UI at runtime. Run Tools/MazeOut/2. Setup Main Scene to bake it.");
                refs = UILayoutBuilder.BuildLayout(transform, theme);
                var fitter = FindFirstObjectByType<CameraFitter>();
                if (fitter != null) fitter.SetBoardArea(refs.boardArea);
            }

            _toastGroup = refs.toastText.GetComponent<CanvasGroup>();
            if (_toastGroup == null) _toastGroup = refs.toastText.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;

            refs.restartButton.onClick.AddListener(() => Raise(RestartRequested));
            refs.levelSelectButton.onClick.AddListener(OpenLevelSelect);
            refs.autoSolveButton.onClick.AddListener(() => Raise(AutoSolveRequested));
            refs.replayButton.onClick.AddListener(() => Raise(RestartRequested));
            refs.nextButton.onClick.AddListener(() => Raise(NextRequested));
            refs.loseRestartButton.onClick.AddListener(() => Raise(RestartRequested));
            refs.closeLevelSelectButton.onClick.AddListener(CloseLevelSelect);

            HideAllPanels();
        }

        private static void Raise(Action action)
        {
            if (action != null) action();
        }

        // ------------------------------------------------------------------ HUD

        public void SetLevelInfo(int levelNumber, string levelName)
        {
            refs.levelText.text = "LEVEL " + levelNumber + "\n<size=16>" + levelName + "</size>";
        }

        public void SetTimer(float secondsLeft, bool warning)
        {
            refs.timerText.text = FormatCountdown(secondsLeft);
            refs.timerText.color = warning ? theme.warningColor : theme.textColor;
        }

        public void SetLives(int current, int max)
        {
            // Tạo thêm tim khi maxLives của level lớn hơn số tim đang có.
            while (_hearts.Count < max)
            {
                Image heart = Instantiate(refs.heartTemplate, refs.heartsRoot);
                heart.name = "Heart_" + (_hearts.Count + 1);
                _hearts.Add(heart);
            }
            for (int i = 0; i < _hearts.Count; i++)
            {
                bool visible = i < max;
                _hearts[i].gameObject.SetActive(visible);
                if (visible) _hearts[i].sprite = i < current ? theme.heartFull : theme.heartEmpty;
            }
        }

        public void SetAutoSolveInteractable(bool interactable)
        {
            refs.autoSolveButton.interactable = interactable;
        }

        public void SetLevelCount(int levelCount, int currentIndex)
        {
            _levelCount = levelCount;
            _currentLevelIndex = currentIndex;
        }

        // ------------------------------------------------------------------ Panels

        public void HideAllPanels()
        {
            refs.winPanel.SetActive(false);
            refs.losePanel.SetActive(false);
            bool wasOpen = refs.levelSelectPanel.activeSelf;
            refs.levelSelectPanel.SetActive(false);
            if (wasOpen && LevelSelectVisibilityChanged != null) LevelSelectVisibilityChanged(false);
        }

        public void ShowWin(float timeTakenSeconds, int moves, bool autoSolved, bool hasNextLevel)
        {
            HideAllPanels();
            string stats = "Time: " + FormatElapsed(timeTakenSeconds) + "\nMoves: " + moves;
            if (autoSolved) stats += "\n<size=20>(Auto-Solved)</size>";
            refs.winStatsText.text = stats;
            refs.nextButtonLabel.text = hasNextLevel ? "Next Level" : "Level 1";
            refs.winPanel.SetActive(true);
        }

        public void ShowLose(string reason)
        {
            HideAllPanels();
            refs.loseReasonText.text = reason;
            refs.losePanel.SetActive(true);
        }

        private void OpenLevelSelect()
        {
            // Tạo nút 1..N theo số level đã nạp (thêm JSON là tự có nút mới).
            while (_levelButtons.Count < _levelCount)
            {
                int index = _levelButtons.Count;
                Button button = Instantiate(refs.levelButtonTemplate, refs.levelGrid);
                button.name = "Level_" + (index + 1);
                button.gameObject.SetActive(true);
                button.GetComponentInChildren<Text>().text = (index + 1).ToString();
                button.onClick.AddListener(() => SelectLevel(index));
                _levelButtons.Add(button);
            }
            for (int i = 0; i < _levelButtons.Count; i++)
            {
                _levelButtons[i].gameObject.SetActive(i < _levelCount);
                var image = (Image)_levelButtons[i].targetGraphic;
                image.color = i == _currentLevelIndex ? theme.highlightButtonTint : theme.buttonTint;
            }

            refs.levelSelectPanel.SetActive(true);
            if (LevelSelectVisibilityChanged != null) LevelSelectVisibilityChanged(true);
        }

        private void CloseLevelSelect()
        {
            refs.levelSelectPanel.SetActive(false);
            if (LevelSelectVisibilityChanged != null) LevelSelectVisibilityChanged(false);
        }

        private void SelectLevel(int index)
        {
            CloseLevelSelect();
            if (LevelSelected != null) LevelSelected(index);
        }

        // ------------------------------------------------------------------ Toast

        public void ShowToast(string message, float duration = 2.5f)
        {
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine(message, duration));
        }

        private IEnumerator ToastRoutine(string message, float duration)
        {
            refs.toastText.text = message;
            _toastGroup.alpha = 1f;
            yield return new WaitForSeconds(duration);
            const float fade = 0.4f;
            for (float t = 0f; t < fade; t += Time.deltaTime)
            {
                _toastGroup.alpha = 1f - t / fade;
                yield return null;
            }
            _toastGroup.alpha = 0f;
            _toastRoutine = null;
        }

        // ------------------------------------------------------------------ Formatting

        /// <summary>Đếm ngược: làm tròn LÊN để "00:01" chỉ biến thành "00:00" khi thực sự hết giờ.</summary>
        public static string FormatCountdown(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        public static string FormatElapsed(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }
    }
}
