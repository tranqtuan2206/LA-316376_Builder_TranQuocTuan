using System.Collections.Generic;
using UnityEngine;

namespace MazeOut.EditorTools
{
    /// <summary>Một ảnh pixel: tên file + mảng màu (hàng dưới cùng trước, đúng quy ước Texture2D).</summary>
    public sealed class PixelImage
    {
        public string fileName;
        public int width;
        public int height;
        public Color32[] pixels;
    }

    /// <summary>
    /// Vẽ các placeholder pixel art bằng code (không cần file nguồn).
    /// Ảnh dạng "bản đồ ký tự" được viết từ TRÊN xuống DƯỚI cho dễ đọc, rồi lật lại khi đổ vào Texture2D.
    /// </summary>
    public static class PixelArtGenerator
    {
        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        private static readonly Color32 Outline = Hex(0x3B2F2F);

        public static List<PixelImage> CreateAll()
        {
            return new List<PixelImage>
            {
                GridDot(),
                ArrowHead(),
                Heart("heart_full.png", Hex(0xE4433A), Hex(0xFFB0A3), Hex(0xA8231C)),
                Heart("heart_empty.png", Hex(0xD9CBB0), Hex(0xE8DDC8), Hex(0xC4B391)),
                TimerIcon(),
                Frame("ui_panel.png", Hex(0xFFF8E7), Hex(0xFFFFFF), Hex(0xE9DCC0), 1),
                Frame("ui_button.png", Hex(0xF2B84B), Hex(0xF9D88E), Hex(0xC98A2B), 2),
            };
        }

        private static Color32 Hex(int rgb)
        {
            return new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), 255);
        }

        private static PixelImage NewImage(string name, int w, int h)
        {
            var img = new PixelImage { fileName = name, width = w, height = h, pixels = new Color32[w * h] };
            for (int i = 0; i < img.pixels.Length; i++) img.pixels[i] = Clear;
            return img;
        }

        private static void Set(PixelImage img, int x, int y, Color32 c)
        {
            if (x >= 0 && x < img.width && y >= 0 && y < img.height) img.pixels[y * img.width + x] = c;
        }

        /// <summary>rows[0] là hàng TRÊN CÙNG. Ký tự không có trong palette = trong suốt.</summary>
        private static PixelImage FromRows(string name, string[] rows, Dictionary<char, Color32> palette)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            PixelImage img = NewImage(name, w, h);
            for (int row = 0; row < h; row++)
            {
                int y = h - 1 - row;
                for (int x = 0; x < w && x < rows[row].Length; x++)
                {
                    Color32 c;
                    if (palette.TryGetValue(rows[row][x], out c)) Set(img, x, y, c);
                }
            }
            return img;
        }

        // 8x8: chấm 4x4 bo góc, lõi 2x2 đậm hơn.
        private static PixelImage GridDot()
        {
            string[] rows =
            {
                "........",
                "........",
                "...oo...",
                "..oxxo..",
                "..oxxo..",
                "...oo...",
                "........",
                "........",
            };
            return FromRows("grid_dot.png", rows, new Dictionary<char, Color32>
            {
                { 'o', new Color32(0xD3, 0xC2, 0x9F, 0xFF) },
                { 'x', new Color32(0xB9, 0xA4, 0x7C, 0xFF) },
            });
        }

        // 16x16: tam giác nhọn hướng PHẢI, màu trắng để tô màu theo từng mũi tên.
        // Cột c (7..13) phủ các hàng từ 7-k tới 8+k với k = 13 - c.
        private static PixelImage ArrowHead()
        {
            PixelImage img = NewImage("arrow_head.png", 16, 16);
            Color32 white = new Color32(255, 255, 255, 255);
            for (int c = 7; c <= 13; c++)
            {
                int k = 13 - c;
                for (int y = 7 - k; y <= 8 + k; y++) Set(img, c, y, white);
            }
            return img;
        }

        // 16x16: trái tim có viền, điểm sáng và bóng.
        private static PixelImage Heart(string name, Color32 fill, Color32 light, Color32 shade)
        {
            string[] rows =
            {
                "................",
                "...ooo....ooo...",
                "..orrro..orrro..",
                ".orhhrroorrrrro.",
                ".orhrrrrrrrrrro.",
                ".orrrrrrrrrrrso.",
                ".orrrrrrrrrrrso.",
                "..orrrrrrrrrso..",
                "...orrrrrrrso...",
                "....orrrrrso....",
                ".....orrrso.....",
                "......orso......",
                ".......oo.......",
                "................",
                "................",
                "................",
            };
            return FromRows(name, rows, new Dictionary<char, Color32>
            {
                { 'o', Outline },
                { 'r', fill },
                { 'h', light },
                { 's', shade },
            });
        }

        // 16x16: đồng hồ bấm giờ = hình tròn có viền + núm bấm + 2 kim.
        private static PixelImage TimerIcon()
        {
            PixelImage img = NewImage("timer_icon.png", 16, 16);
            Color32 face = Hex(0xFFF8E7);
            Color32 accent = Hex(0xE8A33D);
            var center = new Vector2(8f, 7f);
            const float radius = 6.5f;

            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    if (d <= radius - 1.2f) Set(img, x, y, face);
                    else if (d <= radius) Set(img, x, y, Outline);
                }
            }
            // Núm bấm phía trên.
            Set(img, 7, 14, Outline);
            Set(img, 8, 14, Outline);
            for (int x = 6; x <= 9; x++) Set(img, x, 15, accent);
            // Kim phút (lên) và kim giờ (sang phải).
            for (int y = 6; y <= 10; y++) Set(img, 7, y, Outline);
            for (int x = 8; x <= 10; x++) Set(img, x, 6, Outline);
            // Vạch 3h / 9h / 6h.
            Set(img, 12, 6, accent);
            Set(img, 2, 6, accent);
            Set(img, 7, 2, accent);
            return img;
        }

        // 16x16 khung 9-slice: góc vát 1px, viền 1px, sáng ở mép trên, bóng ở đáy (shadowRows hàng).
        private static PixelImage Frame(string name, Color32 fill, Color32 highlight, Color32 shadow, int shadowRows)
        {
            PixelImage img = NewImage(name, 16, 16);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    bool corner = (x == 0 || x == 15) && (y == 0 || y == 15);
                    if (corner) continue;

                    bool edge = x == 0 || x == 15 || y == 0 || y == 15;
                    bool innerCorner = (x == 1 || x == 14) && (y == 1 || y == 14);
                    Color32 c;
                    if (edge || innerCorner) c = Outline;
                    else if (y == 14) c = highlight;
                    else if (y <= shadowRows) c = shadow;
                    else c = fill;
                    Set(img, x, y, c);
                }
            }
            return img;
        }
    }
}
