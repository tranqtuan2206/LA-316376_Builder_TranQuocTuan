using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MazeOut.EditorTools
{
    /// <summary>
    /// Thiết lập import chuẩn cho pixel art: Sprite, Point, Uncompressed, PPU 16, không mipmap.
    /// Được gọi bởi tool sinh placeholder VÀ tự động mỗi khi có PNG mới/ghi đè trong Assets/Art/Placeholders,
    /// nên khi bạn thả art Aseprite vào, mọi thiết lập được áp lại mà không cần thao tác tay.
    /// </summary>
    public static class PixelArtImportSettings
    {
        public const string Folder = "Assets/Art/Placeholders/";
        public const int PixelsPerUnit = 16;

        public static void Apply(TextureImporter importer, string fileNameWithoutExtension)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            // FullRect bắt buộc để 9-slice hoạt động đúng; pivot ở tâm để xoay đầu mũi tên quanh tâm ô.
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);

            // Khung UI: chỉ đặt border mặc định (1/3 cạnh) khi chưa có, để không ghi đè border bạn tự chỉnh.
            if (fileNameWithoutExtension.StartsWith("ui_", StringComparison.Ordinal) && importer.spriteBorder == Vector4.zero)
            {
                int border = 5;
                try
                {
                    int w, h;
                    importer.GetSourceTextureWidthAndHeight(out w, out h);
                    border = Mathf.Max(1, Mathf.Min(w, h) / 3);
                }
                catch (Exception)
                {
                    // Giữ giá trị mặc định cho ảnh 16x16.
                }
                importer.spriteBorder = new Vector4(border, border, border, border);
            }
        }
    }

    public class PixelArtImportPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(PixelArtImportSettings.Folder, StringComparison.Ordinal)) return;
            var importer = assetImporter as TextureImporter;
            if (importer == null) return;
            PixelArtImportSettings.Apply(importer, Path.GetFileNameWithoutExtension(assetPath));
        }
    }
}
