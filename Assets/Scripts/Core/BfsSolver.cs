using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace MazeOut.Core
{
    public sealed class SolveResult
    {
        public bool isSolvable;
        /// <summary>Số lần chạm tối thiểu. Mỗi lần chạm hợp lệ xóa đúng 1 mũi tên nên luôn = số mũi tên còn lại nếu giải được.</summary>
        public int minSteps;
        /// <summary>Số "đợt" tối thiểu nếu được chạm song song mọi mũi tên đang thoát được. Thước đo độ khó (độ sâu chuỗi phụ thuộc).</summary>
        public int dependencyDepth;
        public List<string> solutionArrowIds = new List<string>();
        public List<string> deadlockedArrowIds = new List<string>();
        public int statesExplored;
        /// <summary>True nếu BFS chạm trần số trạng thái và phải dùng lời giải tham lam (vẫn đúng, xem ghi chú trong BfsSolver).</summary>
        public bool hitStateCap;
        public double elapsedMilliseconds;

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.Append(isSolvable ? "SOLVABLE" : "UNSOLVABLE");
            sb.Append(" | minSteps=").Append(minSteps);
            sb.Append(" | depth=").Append(dependencyDepth);
            sb.Append(" | states=").Append(statesExplored);
            if (hitStateCap) sb.Append(" (cap hit, greedy fallback)");
            sb.Append(" | ").Append(elapsedMilliseconds.ToString("0.0")).Append("ms");
            if (isSolvable) sb.Append(" | order: ").Append(string.Join(" > ", solutionArrowIds));
            else sb.Append(" | deadlocked: ").Append(string.Join(", ", deadlockedArrowIds));
            return sb.ToString();
        }
    }

    /// <summary>
    /// Bộ giải BFS trên không gian trạng thái "tập mũi tên còn lại", mã hóa bằng bitmask ulong (tối đa 64 mũi tên).
    ///
    /// Ý tưởng chính:
    /// 1) Tiền xử lý: với mỗi mũi tên i, tính blockerMask[i] = tập các mũi tên có ô nằm trên tia thoát của i
    ///    (tính trên bàn ban đầu, kể cả chính i nếu tia cắt thân nó).
    ///    Vì mũi tên không bao giờ di chuyển (chỉ biến mất), ở trạng thái S thì i thoát được
    ///    khi và chỉ khi (blockerMask[i] & S) == 0  => kiểm tra O(1) thay vì quét tia O(N).
    /// 2) BFS từ trạng thái hiện tại tới trạng thái 0 (bàn trống), lưu cha để dựng lại thứ tự chạm.
    ///
    /// Ghi chú quan trọng (tính đơn điệu): xóa một mũi tên chỉ làm GIẢI PHÓNG ô, không bao giờ chặn thêm mũi tên khác.
    /// Do đó mũi tên đã thoát được thì sẽ thoát được mãi => thuật toán tham lam (cứ xóa mũi tên nào thoát được)
    /// đã đủ để quyết định giải được hay không, và mọi lời giải đều dài đúng N bước.
    /// BFS vẫn được giữ theo yêu cầu đề bài (và để đếm statesExplored), có trần maxStates để không treo trên WebGL.
    /// Độ phức tạp BFS: O(số trạng thái đạt được * N) thời gian, tệ nhất O(2^N * N).
    /// Độ phức tạp tham lam/theo đợt: O(N^2).
    /// </summary>
    public static class BfsSolver
    {
        public const int DefaultMaxStates = 1000000;

        private struct ParentLink
        {
            public ulong parent;
            public int arrow;
        }

        public static SolveResult Solve(LevelData level, int maxStates = DefaultMaxStates)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            int n = level.ArrowCount;
            ulong full = n >= 64 ? ulong.MaxValue : (1UL << n) - 1UL;
            return Solve(level, full, maxStates);
        }

        /// <summary>Giải từ trạng thái giữa chừng của BoardState (dùng cho nút Auto-Solve).</summary>
        public static SolveResult Solve(BoardState board, int maxStates = DefaultMaxStates)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            return Solve(board.Level, board.RemainingMask, maxStates);
        }

        /// <summary>
        /// Kiểm tra nhanh O(N^2) xem màn chơi có giải được hay không, KHÔNG chạy BFS (an toàn cho WebGL đơn luồng).
        /// Dựa vào tính đơn điệu: xóa mũi tên chỉ giải phóng thêm ô, nên mô phỏng xóa theo đợt (SimulateWaves)
        /// cho kết quả chính xác 100% về khả năng giải và tập mũi tên bị kẹt (deadlocked).
        /// Không ném ngoại lệ khi vượt quá LevelValidator.MaxArrows (64), mà trả về false kèm thông báo lỗi.
        /// </summary>
        public static bool IsSolvable(LevelData level, out List<string> deadlockedArrowIds, out string error)
        {
            deadlockedArrowIds = new List<string>();
            error = null;

            if (level == null)
            {
                error = "Level is null.";
                return false;
            }

            int n = level.ArrowCount;
            if (n > LevelValidator.MaxArrows)
            {
                error = "Too many arrows (" + n + "), solver supports at most " + LevelValidator.MaxArrows + ".";
                return false;
            }

            if (level.gridWidth <= 0 || level.gridHeight <= 0)
            {
                error = "Invalid grid size " + level.gridWidth + "x" + level.gridHeight + ".";
                return false;
            }

            // Tạo bitmask đầy đủ cho n mũi tên; với n == 64 dùng ulong.MaxValue để tránh tràn phép dịch bit (1UL << 64).
            ulong full = n >= 64 ? ulong.MaxValue : (1UL << n) - 1UL;
            ulong[] blockers = BuildBlockerMasks(level);

            List<int> waveOrder;
            ulong leftover;
            SimulateWaves(blockers, n, full, out waveOrder, out leftover);

            // Nếu mọi bit đã về 0 thì toàn bộ mũi tên đều thoát được.
            if (leftover == 0) return true;

            // Các bit còn bật trong leftover chính là nhóm mũi tên chặn nhau thành vòng kẹt.
            for (int i = 0; i < n; i++)
            {
                if ((leftover & (1UL << i)) != 0)
                {
                    string id = string.IsNullOrEmpty(level.arrows[i].id) ? "#" + i : level.arrows[i].id;
                    deadlockedArrowIds.Add(id);
                }
            }

            error = "Level is unsolvable. Deadlocked arrows: " + string.Join(", ", deadlockedArrowIds) + ".";
            return false;
        }

        public static SolveResult Solve(LevelData level, ulong startMask, int maxStates)
        {
            var timer = Stopwatch.StartNew();
            var result = new SolveResult();
            int n = level.ArrowCount;
            if (n > LevelValidator.MaxArrows)
                throw new ArgumentException("BfsSolver supports at most " + LevelValidator.MaxArrows + " arrows.");

            ulong[] blockers = BuildBlockerMasks(level);

            // Bước 1: mô phỏng theo đợt (song song) => dependencyDepth + danh sách kẹt (deadlock). O(N^2).
            List<int> waveOrder;
            ulong leftover;
            result.dependencyDepth = SimulateWaves(blockers, n, startMask, out waveOrder, out leftover);
            result.isSolvable = leftover == 0;
            if (!result.isSolvable)
            {
                result.dependencyDepth = 0;
                for (int i = 0; i < n; i++)
                {
                    if ((leftover & (1UL << i)) != 0) result.deadlockedArrowIds.Add(level.arrows[i].id);
                }
            }

            // Bước 2: BFS trên bitmask.
            List<int> bfsPath;
            bool capHit;
            result.statesExplored = Bfs(blockers, n, startMask, maxStates, out bfsPath, out capHit);
            result.hitStateCap = capHit;

            if (result.isSolvable)
            {
                // Nếu BFS chạm trần, dùng thứ tự theo đợt (đúng theo tính đơn điệu ở trên).
                List<int> order = bfsPath ?? waveOrder;
                foreach (int i in order) result.solutionArrowIds.Add(level.arrows[i].id);
                result.minSteps = order.Count;
            }

            timer.Stop();
            result.elapsedMilliseconds = timer.Elapsed.TotalMilliseconds;
            return result;
        }

        /// <summary>
        /// blockerMask[i]: bit j bật nếu mũi tên j chiếm ít nhất 1 ô trên tia thoát của mũi tên i.
        /// Độ phức tạp: O(W*H + N*max(W,H)).
        /// </summary>
        public static ulong[] BuildBlockerMasks(LevelData level)
        {
            int n = level.ArrowCount;
            int w = level.gridWidth;
            int h = level.gridHeight;
            var owner = new int[w * h];
            for (int i = 0; i < owner.Length; i++) owner[i] = -1;

            for (int a = 0; a < n; a++)
            {
                foreach (GridPoint p in level.arrows[a].points)
                {
                    if (level.IsInside(p)) owner[p.y * w + p.x] = a;
                }
            }

            var masks = new ulong[n];
            for (int a = 0; a < n; a++)
            {
                ArrowData arrow = level.arrows[a];
                GridPoint step = DirectionUtil.ToDelta(arrow.HeadDirection);
                if (step == GridPoint.Zero)
                {
                    masks[a] = 1UL << a; // Hướng không hợp lệ => coi như tự chặn mình, không bao giờ thoát.
                    continue;
                }

                GridPoint p = arrow.Head + step;
                while (level.IsInside(p))
                {
                    int o = owner[p.y * w + p.x];
                    if (o >= 0) masks[a] |= 1UL << o;
                    p += step;
                }
            }
            return masks;
        }

        /// <summary>
        /// Mỗi đợt xóa TẤT CẢ mũi tên đang thoát được. Nhờ tính đơn điệu, số đợt này là tối thiểu
        /// (không cách sắp xếp nào xóa được một mũi tên sớm hơn đợt mà nó được giải phóng lần đầu).
        /// </summary>
        private static int SimulateWaves(ulong[] blockers, int n, ulong start, out List<int> order, out ulong leftover)
        {
            order = new List<int>(n);
            ulong state = start;
            int waves = 0;
            while (state != 0)
            {
                ulong freed = 0;
                for (int i = 0; i < n; i++)
                {
                    ulong bit = 1UL << i;
                    if ((state & bit) != 0 && (blockers[i] & state) == 0)
                    {
                        freed |= bit;
                        order.Add(i);
                    }
                }
                if (freed == 0) break;
                state &= ~freed;
                waves++;
            }
            leftover = state;
            return waves;
        }

        /// <summary>BFS chuẩn: hàng đợi FIFO + từ điển cha. Trả về số trạng thái đã khám phá.</summary>
        private static int Bfs(ulong[] blockers, int n, ulong start, int maxStates, out List<int> path, out bool capHit)
        {
            path = null;
            capHit = false;

            var parents = new Dictionary<ulong, ParentLink>();
            var queue = new Queue<ulong>();
            parents[start] = new ParentLink { parent = start, arrow = -1 };
            queue.Enqueue(start);
            bool found = start == 0;

            while (queue.Count > 0 && !found)
            {
                ulong state = queue.Dequeue();
                for (int i = 0; i < n; i++)
                {
                    ulong bit = 1UL << i;
                    if ((state & bit) == 0 || (blockers[i] & state) != 0) continue;

                    ulong next = state & ~bit;
                    if (parents.ContainsKey(next)) continue;

                    parents[next] = new ParentLink { parent = state, arrow = i };
                    if (next == 0)
                    {
                        found = true;
                        break;
                    }
                    if (parents.Count >= maxStates)
                    {
                        capHit = true;
                        return parents.Count;
                    }
                    queue.Enqueue(next);
                }
            }

            if (found)
            {
                path = new List<int>();
                ulong cur = 0;
                while (cur != start)
                {
                    ParentLink link = parents[cur];
                    path.Add(link.arrow);
                    cur = link.parent;
                }
                path.Reverse();
            }
            return parents.Count;
        }
    }
}
