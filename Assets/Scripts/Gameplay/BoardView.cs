using System;
using System.Collections.Generic;
using MazeOut.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MazeOut.Gameplay
{
    /// <summary>
    /// Dựng hình bàn chơi (chấm lưới + mũi tên) từ BoardState và chuyển chạm màn hình thành chỉ số mũi tên.
    /// Không chứa luật chơi: chỉ phát sự kiện ArrowTapped, GameManager quyết định hợp lệ hay không.
    /// </summary>
    public class BoardView : MonoBehaviour
    {
        [SerializeField] private ThemeConfig theme;
        [SerializeField] private Camera worldCamera;

        private readonly List<ArrowView> _arrows = new List<ArrowView>();
        private static readonly List<RaycastResult> s_uiHits = new List<RaycastResult>();
        private Transform _dotsRoot;
        private Transform _arrowsRoot;
        private BoardState _board;

        public event Action<int> ArrowTapped;

        public bool InputEnabled { get; set; }
        public ThemeConfig Theme => theme;
        public Camera WorldCamera => worldCamera != null ? worldCamera : Camera.main;

        public void Build(BoardState board)
        {
            Clear();
            _board = board;

            _dotsRoot = new GameObject("Dots").transform;
            _dotsRoot.SetParent(transform, false);
            _arrowsRoot = new GameObject("Arrows").transform;
            _arrowsRoot.SetParent(transform, false);

            BuildDots(board.Width, board.Height);
            for (int i = 0; i < board.ArrowCount; i++)
                _arrows.Add(ArrowView.Create(_arrowsRoot, board.GetArrow(i), i, theme));
        }

        public void Clear()
        {
            _arrows.Clear();
            _board = null;
            // Hủy ngay để màn mới không bị trùng object trong cùng frame.
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        private void BuildDots(int width, int height)
        {
            if (theme.gridDot == null) return;
            Vector3 size = theme.gridDot.bounds.size;
            float maxSide = Mathf.Max(size.x, size.y);
            float scale = maxSide > 0.0001f ? theme.dotWorldSize / maxSide : 1f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var dot = new GameObject("Dot_" + x + "_" + y);
                    dot.transform.SetParent(_dotsRoot, false);
                    dot.transform.localPosition = new Vector3(x, y, 0f);
                    dot.transform.localScale = Vector3.one * scale;
                    var sr = dot.AddComponent<SpriteRenderer>();
                    sr.sprite = theme.gridDot;
                    sr.color = theme.dotColor;
                    sr.sortingOrder = -10;
                    if (theme.pixelMaterial != null) sr.sharedMaterial = theme.pixelMaterial;
                }
            }
        }

        public ArrowView GetArrowView(int index)
        {
            return index >= 0 && index < _arrows.Count ? _arrows[index] : null;
        }

        /// <summary>Quãng đường cần bay thêm (tính từ vị trí đầu) để toàn bộ mũi tên ra khỏi khung camera.</summary>
        public float ComputeExitTravel(int index)
        {
            Camera cam = WorldCamera;
            ArrowData arrow = _board.GetArrow(index);
            Vector2 head = new Vector2(arrow.Head.x, arrow.Head.y);
            float margin = theme.headWorldSize + theme.lineWidth + 0.5f;
            if (cam == null || !cam.orthographic) return Mathf.Max(_board.Width, _board.Height) * 2f + margin;

            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            Vector3 c = cam.transform.position;
            float distance;
            switch (arrow.HeadDirection)
            {
                case Direction.Right: distance = c.x + halfW - head.x; break;
                case Direction.Left: distance = head.x - (c.x - halfW); break;
                case Direction.Up: distance = c.y + halfH - head.y; break;
                default: distance = head.y - (c.y - halfH); break;
            }
            return Mathf.Max(0f, distance) + margin;
        }

        private void Update()
        {
            if (!InputEnabled || _board == null) return;

            Vector2 screenPos;
            if (!PointerInput.TryGetPressDown(out screenPos)) return;
            if (IsPointerOverUI(screenPos)) return;

            Camera cam = WorldCamera;
            if (cam == null) return;
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            int index = PickArrow(new Vector2(world.x, world.y));
            if (index >= 0 && ArrowTapped != null) ArrowTapped(index);
        }

        /// <summary>
        /// Chọn mũi tên tại ô gần nhất; nếu ô trống thì xét 8 ô lân cận trong bán kính tapTolerance.
        /// O(9) mỗi lần chạm.
        /// </summary>
        public int PickArrow(Vector2 world)
        {
            if (_board == null) return -1;
            int cx = Mathf.RoundToInt(world.x);
            int cy = Mathf.RoundToInt(world.y);

            int best = -1;
            float bestDistance = theme.tapTolerance;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var cell = new GridPoint(cx + dx, cy + dy);
                    int index = _board.GetArrowIndexAt(cell);
                    if (index < 0) continue;
                    float d = Vector2.Distance(world, new Vector2(cell.x, cell.y));
                    if (d <= bestDistance)
                    {
                        bestDistance = d;
                        best = index;
                    }
                }
            }
            return best;
        }

        /// <summary>Tự raycast UI thay vì IsPointerOverGameObject để đúng cả với chạm đầu tiên trên mobile/WebGL.</summary>
        private static bool IsPointerOverUI(Vector2 screenPos)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;
            var data = new PointerEventData(eventSystem) { position = screenPos };
            s_uiHits.Clear();
            eventSystem.RaycastAll(data, s_uiHits);
            return s_uiHits.Count > 0;
        }
    }
}
