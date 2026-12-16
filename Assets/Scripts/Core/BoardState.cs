using System;
using System.Collections.Generic;

namespace MazeOut.Core
{
    /// <summary>
    /// Trạng thái logic của bàn chơi (không phụ thuộc Unity).
    /// - cells[y * width + x] lưu chỉ số mũi tên đang chiếm ô đó, -1 nếu trống.
    /// - Khi một mũi tên thoát, các ô của nó được giải phóng NGAY (trước khi animation chạy xong),
    ///   nên nhiều mũi tên có thể thoát song song mà không làm hỏng trạng thái.
    /// </summary>
    public sealed class BoardState
    {
        private readonly int[] _cells;
        private readonly bool[] _removed;
        private readonly LevelData _level;

        public int Width { get; }
        public int Height { get; }
        public int ArrowCount { get; }
        public int RemainingCount { get; private set; }
        public bool IsCleared => RemainingCount == 0;
        public LevelData Level => _level;

        public BoardState(LevelData level)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            _level = level;
            Width = level.gridWidth;
            Height = level.gridHeight;
            ArrowCount = level.ArrowCount;
            RemainingCount = ArrowCount;

            _cells = new int[Width * Height];
            for (int i = 0; i < _cells.Length; i++) _cells[i] = -1;
            _removed = new bool[ArrowCount];

            for (int a = 0; a < ArrowCount; a++)
            {
                foreach (GridPoint p in level.arrows[a].points)
                {
                    if (IsInside(p)) _cells[p.y * Width + p.x] = a;
                }
            }
        }

        public ArrowData GetArrow(int index) => _level.arrows[index];

        public bool IsInside(GridPoint p) => p.x >= 0 && p.x < Width && p.y >= 0 && p.y < Height;

        public bool IsRemoved(int index) => _removed[index];

        /// <summary>Chỉ số mũi tên đang chiếm ô p (đã loại bỏ mũi tên đã thoát), hoặc -1.</summary>
        public int GetArrowIndexAt(GridPoint p)
        {
            return IsInside(p) ? _cells[p.y * Width + p.x] : -1;
        }

        public int IndexOf(string arrowId)
        {
            for (int i = 0; i < ArrowCount; i++)
            {
                if (_level.arrows[i].id == arrowId) return i;
            }
            return -1;
        }

        /// <summary>
        /// Quét tia thẳng từ (head + hướng) cho tới khi ra khỏi lưới.
        /// Gặp ô bị chiếm (kể cả bởi chính thân mũi tên này) => bị chặn.
        /// Độ phức tạp: O(max(Width, Height)).
        /// </summary>
        public bool TryGetBlocker(int index, out GridPoint blockerCell, out int blockerArrow)
        {
            blockerCell = GridPoint.Zero;
            blockerArrow = -1;

            ArrowData arrow = _level.arrows[index];
            GridPoint step = DirectionUtil.ToDelta(arrow.HeadDirection);
            if (step == GridPoint.Zero) return false;

            GridPoint p = arrow.Head + step;
            while (IsInside(p))
            {
                int occupant = _cells[p.y * Width + p.x];
                if (occupant >= 0)
                {
                    blockerCell = p;
                    blockerArrow = occupant;
                    return true;
                }
                p += step;
            }
            return false;
        }

        public bool CanExit(int index)
        {
            if (index < 0 || index >= ArrowCount || _removed[index]) return false;
            GridPoint cell;
            int other;
            return !TryGetBlocker(index, out cell, out other);
        }

        /// <summary>Xóa mũi tên khỏi trạng thái logic nếu đường thoát trống. Trả về false nếu bị chặn.</summary>
        public bool TryRemove(int index)
        {
            if (!CanExit(index)) return false;

            foreach (GridPoint p in _level.arrows[index].points)
            {
                if (IsInside(p) && _cells[p.y * Width + p.x] == index) _cells[p.y * Width + p.x] = -1;
            }
            _removed[index] = true;
            RemainingCount--;
            return true;
        }

        /// <summary>Bitmask các mũi tên còn lại (bit i = 1 nếu mũi tên i còn trên bàn). Dùng cho BfsSolver.</summary>
        public ulong RemainingMask
        {
            get
            {
                ulong mask = 0;
                for (int i = 0; i < ArrowCount; i++)
                {
                    if (!_removed[i]) mask |= 1UL << i;
                }
                return mask;
            }
        }

        public List<int> GetRemainingIndices()
        {
            var list = new List<int>(RemainingCount);
            for (int i = 0; i < ArrowCount; i++)
            {
                if (!_removed[i]) list.Add(i);
            }
            return list;
        }
    }
}
