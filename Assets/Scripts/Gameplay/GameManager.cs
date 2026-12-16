using System.Collections;
using System.Collections.Generic;
using MazeOut.Core;
using MazeOut.UI;
using UnityEngine;

namespace MazeOut.Gameplay
{
    public enum GameState
    {
        Idle,
        Playing,
        Won,
        Lost
    }

    /// <summary>
    /// Điều phối vòng chơi: nạp level, luật chạm/thoát, mạng, đồng hồ, thắng/thua, Auto-Solve.
    /// Luật logic nằm trong BoardState (pure C#); lớp này chỉ nối logic với View và UI.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public const string ReasonOutOfLives = "Bạng đi dồi";
        public const string ReasonTimeUp = "Hết giờ roàii";
        private const string LastLevelKey = "MazeOut.LastLevelIndex";

        [SerializeField] private BoardView boardView;
        [SerializeField] private CameraFitter cameraFitter;
        [SerializeField] private UIManager ui;

        [Header("Tuning")]
        [SerializeField, Min(0.05f)] private float autoSolveStepDelay = 0.3f;
        [SerializeField, Min(0f)] private float loseScreenDelay = 0.5f;
        [SerializeField, Min(0f)] private float timerWarningSeconds = 10f;

        private List<LevelData> _levels = new List<LevelData>();
        private int _levelIndex;
        private LevelData _level;
        private BoardState _board;
        private GameState _state = GameState.Idle;

        private int _lives;
        private int _moves;
        private int _pendingExits;
        private float _timeLeft;
        private bool _timerStarted;
        private bool _timerPaused;
        private bool _autoSolving;
        private bool _usedAutoSolve;
        private Coroutine _autoSolveRoutine;
        // Tăng mỗi lần nạp level; callback/coroutine của màn cũ so sánh session để tự bỏ qua.
        private int _session;

        public GameState State => _state;
        public int LevelCount => _levels.Count;
        public int CurrentLevelIndex => _levelIndex;
        public BoardState Board => _board;

        private void OnEnable()
        {
            if (boardView != null) boardView.ArrowTapped += HandleArrowTapped;
            if (ui != null)
            {
                ui.RestartRequested += RestartLevel;
                ui.NextRequested += NextLevel;
                ui.AutoSolveRequested += StartAutoSolve;
                ui.LevelSelected += LoadLevel;
                ui.LevelSelectVisibilityChanged += HandleLevelSelectVisibility;
            }
        }

        private void OnDisable()
        {
            if (boardView != null) boardView.ArrowTapped -= HandleArrowTapped;
            if (ui != null)
            {
                ui.RestartRequested -= RestartLevel;
                ui.NextRequested -= NextLevel;
                ui.AutoSolveRequested -= StartAutoSolve;
                ui.LevelSelected -= LoadLevel;
                ui.LevelSelectVisibilityChanged -= HandleLevelSelectVisibility;
            }
        }

        private void Start()
        {
            var errors = new List<string>();
            _levels = LevelLoader.LoadAll(errors);
            foreach (string error in errors) Debug.LogError("[MazeOut] Invalid level skipped -> " + error);

            if (_levels.Count == 0)
            {
                ui.ShowToast("No valid levels found in Resources/Levels", 9999f);
                return;
            }
            LoadLevel(PlayerPrefs.GetInt(LastLevelKey, 0));
        }

        // ------------------------------------------------------------------ Level flow

        public void LoadLevel(int index)
        {
            if (_levels.Count == 0) return;
            if (index < 0 || index >= _levels.Count) index = 0;

            StopAutoSolve();
            StopAllCoroutines();
            _session++;

            _levelIndex = index;
            _level = _levels[index];
            _board = new BoardState(_level);
            _lives = _level.maxLives;
            _moves = 0;
            _pendingExits = 0;
            _timeLeft = _level.timeLimitSeconds;
            _timerStarted = false;
            _timerPaused = false;
            _usedAutoSolve = false;
            _state = GameState.Playing;

            boardView.Build(_board);
            boardView.InputEnabled = true;
            cameraFitter.Fit(_level.gridWidth, _level.gridHeight);

            ui.HideAllPanels();
            ui.SetLevelInfo(index + 1, _level.levelName);
            ui.SetLives(_lives, _level.maxLives);
            ui.SetTimer(_timeLeft, false);
            ui.SetAutoSolveInteractable(true);
            ui.SetLevelCount(_levels.Count, index);

            PlayerPrefs.SetInt(LastLevelKey, index);
        }

        public void RestartLevel() => LoadLevel(_levelIndex);

        public void NextLevel() => LoadLevel((_levelIndex + 1) % Mathf.Max(1, _levels.Count));

        // ------------------------------------------------------------------ Timer

        private void Update()
        {
            if (_state != GameState.Playing || !_timerStarted || _timerPaused) return;
            if (_board.IsCleared) return; // Đã dọn sạch: dừng đồng hồ, chờ animation cuối rồi hiện Win.

            _timeLeft -= Time.deltaTime;
            if (_timeLeft <= 0f)
            {
                _timeLeft = 0f;
                ui.SetTimer(0f, true);
                Lose(ReasonTimeUp);
                return;
            }
            ui.SetTimer(_timeLeft, _timeLeft <= timerWarningSeconds);
        }

        private void HandleLevelSelectVisibility(bool open)
        {
            _timerPaused = open;
        }

        // ------------------------------------------------------------------ Moves

        private void HandleArrowTapped(int index)
        {
            if (_autoSolving) return; // Khóa chạm của người chơi khi Auto-Solve đang chạy.
            ExecuteMove(index);
        }

        /// <summary>
        /// Một lượt chạm. BoardState được cập nhật NGAY khi chạm hợp lệ, animation chỉ là hiển thị,
        /// nên người chơi có thể chạm tiếp các mũi tên khác trong lúc mũi tên trước đang bay ra.
        /// </summary>
        private bool ExecuteMove(int index)
        {
            if (_state != GameState.Playing || _board == null) return false;
            if (index < 0 || index >= _board.ArrowCount || _board.IsRemoved(index)) return false;

            _timerStarted = true; // Đồng hồ chỉ bắt đầu từ lần chạm đầu tiên.
            _moves++;
            ArrowView view = boardView.GetArrowView(index);

            if (_board.TryRemove(index))
            {
                _pendingExits++;
                int session = _session;
                float travel = boardView.ComputeExitTravel(index);
                view.PlayExit(travel, () => OnExitFinished(session));

                if (_board.IsCleared)
                {
                    boardView.InputEnabled = false;
                    ui.SetAutoSolveInteractable(false);
                }
                return true;
            }

            view.PlayBump();
            _lives = Mathf.Max(0, _lives - 1);
            ui.SetLives(_lives, _level.maxLives);
            if (_lives <= 0) Lose(ReasonOutOfLives);
            return false;
        }

        private void OnExitFinished(int session)
        {
            if (session != _session) return;
            _pendingExits--;
            if (_state == GameState.Playing && _board.IsCleared && _pendingExits <= 0) Win();
        }

        private void Win()
        {
            _state = GameState.Won;
            StopAutoSolve();
            boardView.InputEnabled = false;
            float timeTaken = _level.timeLimitSeconds - _timeLeft;
            ui.ShowWin(timeTaken, _moves, _usedAutoSolve, _levelIndex < _levels.Count - 1);
        }

        private void Lose(string reason)
        {
            if (_state != GameState.Playing) return;
            _state = GameState.Lost;
            StopAutoSolve();
            boardView.InputEnabled = false;
            ui.SetAutoSolveInteractable(false);
            StartCoroutine(ShowLoseRoutine(reason, _session));
        }

        private IEnumerator ShowLoseRoutine(string reason, int session)
        {
            // Đợi animation va chạm cuối cùng chạy xong để người chơi thấy vì sao thua.
            if (reason == ReasonOutOfLives && loseScreenDelay > 0f) yield return new WaitForSeconds(loseScreenDelay);
            if (session == _session) ui.ShowLose(reason);
        }

        // ------------------------------------------------------------------ Auto-Solve

        public void StartAutoSolve()
        {
            if (_state != GameState.Playing || _autoSolving || _board == null || _board.IsCleared) return;

            // Giải từ trạng thái HIỆN TẠI (có thể đã chạm vài mũi tên).
            SolveResult result = BfsSolver.Solve(_board);
            Debug.Log("[MazeOut] Auto-Solve (level " + (_levelIndex + 1) + "): " + result);

            if (!result.isSolvable)
            {
                ui.ShowToast("Deadlocked: " + string.Join(", ", result.deadlockedArrowIds), 3f);
                return;
            }

            ui.ShowToast("BFS: " + result.minSteps + " taps, depth " + result.dependencyDepth +
                         ", " + result.statesExplored + " states", 3f);
            _autoSolveRoutine = StartCoroutine(AutoSolveRoutine(result, _session));
        }

        private IEnumerator AutoSolveRoutine(SolveResult result, int session)
        {
            _autoSolving = true;
            _usedAutoSolve = true;
            ui.SetAutoSolveInteractable(false);

            foreach (string id in result.solutionArrowIds)
            {
                if (session != _session || _state != GameState.Playing) break;
                int index = _board.IndexOf(id);
                if (index >= 0 && !_board.IsRemoved(index)) ExecuteMove(index);
                yield return new WaitForSeconds(autoSolveStepDelay);
            }

            _autoSolving = false;
            _autoSolveRoutine = null;
        }

        private void StopAutoSolve()
        {
            if (_autoSolveRoutine != null) StopCoroutine(_autoSolveRoutine);
            _autoSolveRoutine = null;
            _autoSolving = false;
        }
    }
}
