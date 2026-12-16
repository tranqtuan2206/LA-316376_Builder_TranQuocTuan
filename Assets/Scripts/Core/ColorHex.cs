using System.Globalization;

namespace MazeOut.Core
{
    /// <summary>Parse màu "#RRGGBB" hoặc "#RRGGBBAA" mà không phụ thuộc UnityEngine.</summary>
    public static class ColorHex
    {
        public static bool TryParse(string hex, out byte r, out byte g, out byte b, out byte a)
        {
            r = g = b = 0;
            a = 255;
            if (string.IsNullOrEmpty(hex)) return false;

            string s = hex[0] == '#' ? hex.Substring(1) : hex;
            if (s.Length != 6 && s.Length != 8) return false;

            uint value;
            if (!uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value)) return false;

            if (s.Length == 6)
            {
                r = (byte)((value >> 16) & 0xFF);
                g = (byte)((value >> 8) & 0xFF);
                b = (byte)(value & 0xFF);
            }
            else
            {
                r = (byte)((value >> 24) & 0xFF);
                g = (byte)((value >> 16) & 0xFF);
                b = (byte)((value >> 8) & 0xFF);
                a = (byte)(value & 0xFF);
            }
            return true;
        }
    }
}
