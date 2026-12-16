using UnityEngine;

namespace MazeOut.Gameplay
{
    /// <summary>
    /// Toàn bộ tham chiếu art + thông số hình ảnh nằm ở đây.
    /// Muốn thay art: ghi đè file PNG trong Assets/Art/Placeholders (giữ nguyên tên) -> GUID không đổi -> không cần sửa code.
    /// </summary>
    [CreateAssetMenu(fileName = "MazeOutTheme", menuName = "MazeOut/Theme Config")]
    public class ThemeConfig : ScriptableObject
    {
        [Header("Pixel Sprites (overwrite the PNG files to reskin)")]
        public Sprite gridDot;
        [Tooltip("Vẽ màu trắng/xám: sprite được tô theo colorHex của từng mũi tên. Mặc định hướng sang PHẢI.")]
        public Sprite arrowHead;
        public Sprite heartFull;
        public Sprite heartEmpty;
        public Sprite timerIcon;
        [Tooltip("Khung 9-slice (Sprite Editor > Border).")]
        public Sprite uiPanel;
        [Tooltip("Khung 9-slice (Sprite Editor > Border).")]
        public Sprite uiButton;

        [Header("Rendering")]
        [Tooltip("Material unlit dùng chung cho LineRenderer và SpriteRenderer. Phải là asset để shader không bị strip khi build WebGL.")]
        public Material pixelMaterial;
        [Tooltip("Để trống = LegacyRuntime.ttf. Có thể kéo font pixel vào đây.")]
        public Font uiFont;

        [Header("Colors")]
        public Color backgroundColor = new Color32(0xF5, 0xEB, 0xD6, 0xFF);
        public Color dotColor = Color.white;
        public Color blockedFlashColor = new Color32(0xFF, 0x2D, 0x2D, 0xFF);
        public Color textColor = new Color32(0x3B, 0x2F, 0x2F, 0xFF);
        public Color buttonTextColor = new Color32(0x3B, 0x2F, 0x2F, 0xFF);
        public Color panelTint = Color.white;
        public Color buttonTint = Color.white;
        public Color highlightButtonTint = new Color32(0xB8, 0xE0, 0xC2, 0xFF);
        public Color overlayColor = new Color(0.12f, 0.09f, 0.07f, 0.6f);
        public Color warningColor = new Color32(0xD1, 0x2E, 0x2E, 0xFF);

        [Header("Board")]
        [Range(0.1f, 0.8f)] public float lineWidth = 0.34f;
        [Tooltip("Kích thước đầu mũi tên theo world unit (1 = 1 ô). Sprite tự scale theo kích thước PNG.")]
        public float headWorldSize = 1f;
        public float dotWorldSize = 0.5f;
        [Tooltip("Bán kính (world unit) quanh tâm ô để chấp nhận chạm gần.")]
        public float tapTolerance = 0.8f;
        [Tooltip("Lề quanh bàn chơi (tính theo số ô) khi camera tự canh.")]
        public float boardPaddingCells = 0.6f;
        [Range(0, 8)] public int lineCornerVertices = 3;

        [Header("Exit Animation")]
        public float exitStartSpeed = 6f;
        public float exitMaxSpeed = 24f;
        public float exitAcceleration = 70f;

        [Header("Blocked Animation")]
        public float bumpDistance = 0.22f;
        public float bumpDuration = 0.38f;
        public float shakeAmplitude = 0.07f;
        public float shakeFrequency = 45f;

        [Header("UI")]
        [Tooltip("Sprite PPU 16, Canvas reference PPU 100 => 1 pixel art = 6.25 canvas unit. 1.5625 => đúng 4 unit/pixel.")]
        public float uiPixelsPerUnitMultiplier = 1.5625f;
    }
}
