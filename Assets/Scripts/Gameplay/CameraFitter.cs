using UnityEngine;

namespace MazeOut.Gameplay
{
    /// <summary>
    /// Camera orthographic cố định, tự tính orthographicSize để bàn chơi vừa khít vùng "BoardArea" của UI
    /// (vùng giữa HUD trên và khoảng trống dưới). Tự canh lại khi cửa sổ WebGL đổi kích thước.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFitter : MonoBehaviour
    {
        [SerializeField] private ThemeConfig theme;
        [Tooltip("RectTransform trong Canvas đánh dấu vùng dành cho bàn chơi. Bỏ trống = toàn màn hình.")]
        [SerializeField] private RectTransform boardArea;

        private Camera _camera;
        private int _gridWidth;
        private int _gridHeight;
        private Vector2Int _lastScreen;
        private Rect _lastRect;
        private readonly Vector3[] _corners = new Vector3[4];

        public void SetBoardArea(RectTransform area) => boardArea = area;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
        }

        public void Fit(int gridWidth, int gridHeight)
        {
            _gridWidth = gridWidth;
            _gridHeight = gridHeight;
            Refit();
        }

        private void LateUpdate()
        {
            if (_gridWidth <= 0) return;
            if (_lastScreen.x != Screen.width || _lastScreen.y != Screen.height || GetTargetScreenRect() != _lastRect)
                Refit();
        }

        private void Refit()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            if (_gridWidth <= 0 || _gridHeight <= 0 || Screen.height <= 0) return;

            Canvas.ForceUpdateCanvases();
            Rect target = GetTargetScreenRect();
            _lastScreen = new Vector2Int(Screen.width, Screen.height);
            _lastRect = target;

            float pad = theme != null ? theme.boardPaddingCells : 0.5f;
            // Ô (x, y) có tâm tại (x, y) => bàn trải từ -0.5 tới W-0.5.
            float needW = _gridWidth + pad * 2f;
            float needH = _gridHeight + pad * 2f;

            // unitsPerPixel = 2 * size / Screen.height. Cần: needW <= rect.width * upp và needH <= rect.height * upp.
            float sizeByWidth = needW * Screen.height / (2f * Mathf.Max(1f, target.width));
            float sizeByHeight = needH * Screen.height / (2f * Mathf.Max(1f, target.height));
            float size = Mathf.Max(sizeByWidth, sizeByHeight);
            _camera.orthographicSize = size;

            // Dịch camera để tâm bàn chơi trùng tâm vùng target (không phải tâm màn hình).
            float unitsPerPixel = 2f * size / Screen.height;
            Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 offsetWorld = (target.center - screenCenter) * unitsPerPixel;
            Vector2 boardCenter = new Vector2((_gridWidth - 1) * 0.5f, (_gridHeight - 1) * 0.5f);

            transform.position = new Vector3(boardCenter.x - offsetWorld.x, boardCenter.y - offsetWorld.y, -10f);
        }

        private Rect GetTargetScreenRect()
        {
            if (boardArea == null) return new Rect(0f, 0f, Screen.width, Screen.height);

            Canvas canvas = boardArea.GetComponentInParent<Canvas>();
            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            boardArea.GetWorldCorners(_corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(uiCamera, _corners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(uiCamera, _corners[2]);
            Rect rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            if (rect.width < 8f || rect.height < 8f) return new Rect(0f, 0f, Screen.width, Screen.height);
            return rect;
        }
    }
}
