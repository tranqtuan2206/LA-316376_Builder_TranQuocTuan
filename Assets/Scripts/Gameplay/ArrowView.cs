using System;
using System.Collections;
using System.Collections.Generic;
using MazeOut.Core;
using UnityEngine;

namespace MazeOut.Gameplay
{
    /// <summary>
    /// Phần hiển thị của một mũi tên: thân = LineRenderer chạy qua tâm các ô, đầu = SpriteRenderer xoay theo hướng.
    /// Tọa độ world của ô (x, y) chính là (x, y) => không cần chuyển đổi.
    /// </summary>
    public class ArrowView : MonoBehaviour
    {
        private static Material s_fallbackMaterial;

        private LineRenderer _line;
        private SpriteRenderer _head;
        private ThemeConfig _theme;
        private Color _baseColor;
        private Vector3[] _bodyPoints;
        private Vector3 _exitDir;
        private int _baseSortingOrder;
        private Coroutine _activeRoutine;
        private readonly List<Vector3> _buffer = new List<Vector3>(32);

        public int Index { get; private set; }
        public string ArrowId { get; private set; }
        public bool IsExiting { get; private set; }

        public static ArrowView Create(Transform parent, ArrowData data, int index, ThemeConfig theme)
        {
            var go = new GameObject("Arrow_" + data.id);
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<ArrowView>();
            view.Setup(data, index, theme);
            return view;
        }

        private void Setup(ArrowData data, int index, ThemeConfig theme)
        {
            _theme = theme;
            Index = index;
            ArrowId = data.id;
            _baseSortingOrder = 10 + index * 2;

            byte r, g, b, a;
            _baseColor = ColorHex.TryParse(data.colorHex, out r, out g, out b, out a)
                ? (Color)new Color32(r, g, b, a)
                : Color.black;

            _bodyPoints = new Vector3[data.points.Length];
            for (int i = 0; i < data.points.Length; i++)
                _bodyPoints[i] = new Vector3(data.points[i].x, data.points[i].y, 0f);

            GridPoint step = DirectionUtil.ToDelta(data.HeadDirection);
            _exitDir = new Vector3(step.x, step.y, 0f);

            Material material = theme.pixelMaterial != null ? theme.pixelMaterial : FallbackMaterial();

            _line = gameObject.AddComponent<LineRenderer>();
            _line.useWorldSpace = false;
            _line.loop = false;
            _line.alignment = LineAlignment.TransformZ;
            _line.textureMode = LineTextureMode.Stretch;
            _line.widthMultiplier = theme.lineWidth;
            _line.numCornerVertices = theme.lineCornerVertices;
            _line.numCapVertices = 0;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.sharedMaterial = material;

            var headGo = new GameObject("Head");
            headGo.transform.SetParent(transform, false);
            _head = headGo.AddComponent<SpriteRenderer>();
            _head.sprite = theme.arrowHead;
            if (theme.pixelMaterial != null) _head.sharedMaterial = theme.pixelMaterial;
            if (theme.arrowHead != null)
            {
                // Tự co giãn theo kích thước PNG để thay art (16px, 32px...) không cần chỉnh scale.
                Vector3 size = theme.arrowHead.bounds.size;
                float maxSide = Mathf.Max(size.x, size.y);
                if (maxSide > 0.0001f) headGo.transform.localScale = Vector3.one * (theme.headWorldSize / maxSide);
            }

            SetSortingOrder(_baseSortingOrder);
            SetColor(_baseColor);
            DrawStatic();
        }

        private static Material FallbackMaterial()
        {
            if (s_fallbackMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null) s_fallbackMaterial = new Material(shader);
            }
            return s_fallbackMaterial;
        }

        private void SetSortingOrder(int order)
        {
            _line.sortingOrder = order;
            _head.sortingOrder = order + 1;
        }

        private void SetColor(Color color)
        {
            _line.startColor = color;
            _line.endColor = color;
            _head.color = color;
        }

        private void DrawStatic()
        {
            _line.positionCount = _bodyPoints.Length;
            _line.SetPositions(_bodyPoints);
            PlaceHead(_bodyPoints[_bodyPoints.Length - 1], _exitDir);
        }

        private void PlaceHead(Vector3 position, Vector3 direction)
        {
            _head.transform.localPosition = position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            _head.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // ------------------------------------------------------------------ Blocked

        /// <summary>Bị chặn: nhích về phía vật cản, nháy đỏ, rung nhẹ rồi trở về vị trí cũ.</summary>
        public void PlayBump()
        {
            if (IsExiting || !isActiveAndEnabled) return;
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(BumpRoutine());
        }

        private IEnumerator BumpRoutine()
        {
            Vector3 perpendicular = new Vector3(-_exitDir.y, _exitDir.x, 0f);
            float duration = Mathf.Max(0.05f, _theme.bumpDuration);
            float t = 0f;

            while (t < duration)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / duration);

                // Nửa đầu: lao tới rồi bật lại (sin 0..π). Nửa sau: rung ngang tắt dần.
                float push = Mathf.Sin(Mathf.Min(1f, p * 2f) * Mathf.PI) * _theme.bumpDistance;
                float shake = p > 0.3f ? Mathf.Sin(t * _theme.shakeFrequency) * _theme.shakeAmplitude * (1f - p) : 0f;
                transform.localPosition = _exitDir * push + perpendicular * shake;

                SetColor(Color.Lerp(_theme.blockedFlashColor, _baseColor, p * p));
                yield return null;
            }

            transform.localPosition = Vector3.zero;
            SetColor(_baseColor);
            _activeRoutine = null;
        }

        // ------------------------------------------------------------------ Exit

        /// <summary>
        /// Thoát: mũi tên "trườn" dọc theo chính polyline của nó rồi bay thẳng ra khỏi màn hình.
        /// travelBeyondHead = quãng đường đuôi phải đi thêm sau khi tới vị trí đầu cũ để ra khỏi camera.
        /// </summary>
        public void PlayExit(float travelBeyondHead, Action onComplete)
        {
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(ExitRoutine(travelBeyondHead, onComplete));
        }

        private IEnumerator ExitRoutine(float travelBeyondHead, Action onComplete)
        {
            IsExiting = true;
            transform.localPosition = Vector3.zero;
            SetColor(_baseColor);
            SetSortingOrder(_baseSortingOrder + 1000);

            // Đường mở rộng: đuôi -> ... -> đầu -> điểm xa ngoài màn hình.
            float bodyLength = _bodyPoints.Length - 1; // mỗi đoạn dài đúng 1 ô
            var path = new List<Vector3>(_bodyPoints);
            Vector3 head = _bodyPoints[_bodyPoints.Length - 1];
            path.Add(head + _exitDir * (bodyLength + travelBeyondHead + 1f));

            float[] cumulative = new float[path.Count];
            for (int i = 1; i < path.Count; i++)
                cumulative[i] = cumulative[i - 1] + Vector3.Distance(path[i - 1], path[i]);

            // Đuôi đi từ s = 0 tới s = bodyLength + travelBeyondHead; đầu luôn ở s + bodyLength.
            // Tăng s đều theo thời gian => cả thân trượt cùng tốc độ, tự "bẻ cua" ở các góc.
            float end = bodyLength + travelBeyondHead;
            float s = 0f;
            float speed = _theme.exitStartSpeed;

            while (s < end)
            {
                speed = Mathf.Min(_theme.exitMaxSpeed, speed + _theme.exitAcceleration * Time.deltaTime);
                s = Mathf.Min(end, s + speed * Time.deltaTime);
                ApplyWindow(path, cumulative, s, s + bodyLength);
                yield return null;
            }

            _activeRoutine = null;
            IsExiting = false;
            if (onComplete != null) onComplete();
            gameObject.SetActive(false);
        }

        /// <summary>Vẽ đoạn đường [from, to] của path: điểm đầu, các đỉnh nằm giữa, điểm cuối. O(số đỉnh).</summary>
        private void ApplyWindow(List<Vector3> path, float[] cumulative, float from, float to)
        {
            _buffer.Clear();
            _buffer.Add(Sample(path, cumulative, from));
            for (int i = 0; i < path.Count; i++)
            {
                if (cumulative[i] > from && cumulative[i] < to) _buffer.Add(path[i]);
            }
            Vector3 headPos = Sample(path, cumulative, to);
            _buffer.Add(headPos);

            _line.positionCount = _buffer.Count;
            for (int i = 0; i < _buffer.Count; i++) _line.SetPosition(i, _buffer[i]);

            PlaceHead(headPos, SegmentDirection(path, cumulative, to));
        }

        private static int SegmentIndex(float[] cumulative, float t)
        {
            int last = cumulative.Length - 2;
            for (int i = 0; i < last; i++)
            {
                if (t < cumulative[i + 1]) return i;
            }
            return last;
        }

        private static Vector3 Sample(List<Vector3> path, float[] cumulative, float t)
        {
            int i = SegmentIndex(cumulative, t);
            float segLength = cumulative[i + 1] - cumulative[i];
            float k = segLength > 0f ? Mathf.Clamp01((t - cumulative[i]) / segLength) : 0f;
            return Vector3.Lerp(path[i], path[i + 1], k);
        }

        private static Vector3 SegmentDirection(List<Vector3> path, float[] cumulative, float t)
        {
            int i = SegmentIndex(cumulative, t);
            return (path[i + 1] - path[i]).normalized;
        }
    }
}
