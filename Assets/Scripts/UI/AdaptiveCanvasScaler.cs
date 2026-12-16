using UnityEngine;
using UnityEngine.UI;

namespace MazeOut.UI
{
    /// <summary>
    /// Giữ vùng an toàn 540x960 luôn nằm trọn trong màn hình:
    /// màn hẹp hơn 9:16 (điện thoại dài) => match theo chiều rộng; màn rộng hơn (desktop, WebGL ngang) => match theo chiều cao.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public class AdaptiveCanvasScaler : MonoBehaviour
    {
        private CanvasScaler _scaler;
        private int _lastWidth;
        private int _lastHeight;

        private void OnEnable()
        {
            _scaler = GetComponent<CanvasScaler>();
            Apply();
        }

        private void Update()
        {
            if (Screen.width != _lastWidth || Screen.height != _lastHeight) Apply();
        }

        private void Apply()
        {
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            if (_scaler == null || Screen.height <= 0) return;

            Vector2 reference = _scaler.referenceResolution;
            float screenAspect = (float)Screen.width / Screen.height;
            float referenceAspect = reference.x / Mathf.Max(1f, reference.y);
            _scaler.matchWidthOrHeight = screenAspect < referenceAspect ? 0f : 1f;
        }
    }
}
