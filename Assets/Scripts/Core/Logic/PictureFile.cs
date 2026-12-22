namespace Shredsquatch.Core
{
    /// <summary>
    /// Reads what a picture file says of itself before anything decodes it: a small file can claim a
    /// picture too big for the memory, and a phone's photo is often stored lying on its side. The file
    /// is a stranger's, so every step is checked, nothing is trusted and nothing is thrown. No
    /// UnityEngine.
    /// </summary>
    public static class PictureFile
    {
        /// <summary>The biggest file read, in bytes.</summary>
        public const int MaxBytes = 25 * 1024 * 1024;

        /// <summary>The most pixels decoded: at four bytes each this is 160 MB for a moment.</summary>
        public const long MaxPixels = 40L * 1000 * 1000;

        // Neither side longer than this, whatever the area: no graphics card takes more
        private const int MaxSide = 16384;

        /// <summary>The kind, size and way up, or Kind None for anything that is no sound JPG or PNG.</summary>
        public static PictureInfo Inspect(byte[] file)
        {
            var info = new PictureInfo { Orientation = 1 };
            if (file == null) return info;
            if (IsPng(file)) ReadPng(file, ref info);
            else if (file.Length > 3 && file[0] == 0xFF && file[1] == 0xD8 && file[2] == 0xFF) ReadJpeg(file, ref info);
            if (info.Width <= 0 || info.Height <= 0) info.Kind = PictureKind.None;
            return info;
        }

        /// <summary>Whether a picture this size may be decoded.</summary>
        public static bool Fits(PictureInfo info)
        {
            return info.Width <= MaxSide && info.Height <= MaxSide && (long)info.Width * info.Height <= MaxPixels;
        }

        private static bool IsPng(byte[] f)
        {
            return f.Length >= 24 && f[0] == 0x89 && f[1] == 0x50 && f[2] == 0x4E && f[3] == 0x47
                && f[4] == 0x0D && f[5] == 0x0A && f[6] == 0x1A && f[7] == 0x0A;
        }

        private static void ReadPng(byte[] f, ref PictureInfo info)
        {
            // The first chunk has to be the header: length, "IHDR", width, height
            if (f[12] != 'I' || f[13] != 'H' || f[14] != 'D' || f[15] != 'R') return;
            uint width = Big32(f, 16), height = Big32(f, 20);
            if (width > int.MaxValue || height > int.MaxValue) return;
            info.Kind = PictureKind.Png;
            info.Width = (int)width;
            info.Height = (int)height;
        }

        private static void ReadJpeg(byte[] f, ref PictureInfo info)
        {
            int at = 2;
            while (at + 4 <= f.Length)
            {
                if (f[at] != 0xFF) return;
                int marker = f[at + 1];
                if (marker == 0xFF)
                {
                    at++;                               // padding before a marker
                    continue;
                }
                if (marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7))
                {
                    at += 2;                            // a marker with nothing after it
                    continue;
                }
                if (marker == 0xD9 || marker == 0xDA) return;   // the end, or the picture itself, with no size said

                int length = f[at + 2] << 8 | f[at + 3];
                if (length < 2) return;                 // would go round for ever
                int body = at + 4, end = at + 2 + length;
                if (end > f.Length) return;

                // The frame header (any kind of frame, but not the three tables with numbers among them)
                if (marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC)
                {
                    if (end - body < 5) return;
                    info.Kind = PictureKind.Jpeg;
                    info.Height = f[body + 1] << 8 | f[body + 2];
                    info.Width = f[body + 3] << 8 | f[body + 4];
                    return;
                }
                if (marker == 0xE1)
                {
                    int turned = ReadOrientation(f, body, end);
                    if (turned != 0) info.Orientation = turned;
                }
                at = end;
            }
        }

        // The orientation in a camera's block of notes ("Exif", then a TIFF header and its first list of
        // entries), or 0 when it says none
        private static int ReadOrientation(byte[] f, int from, int end)
        {
            if (end - from < 14) return 0;
            if (f[from] != 'E' || f[from + 1] != 'x' || f[from + 2] != 'i' || f[from + 3] != 'f') return 0;

            int tiff = from + 6;
            bool little = f[tiff] == 'I' && f[tiff + 1] == 'I';
            if (!little && (f[tiff] != 'M' || f[tiff + 1] != 'M')) return 0;

            uint list = little ? Little32(f, tiff + 4) : Big32(f, tiff + 4);
            if (list > (uint)(end - tiff)) return 0;
            int at = tiff + (int)list;
            if (at + 2 > end) return 0;
            int count = Short(f, at, little);
            at += 2;
            for (int i = 0; i < count && at + 12 <= end; i++, at += 12)
            {
                if (Short(f, at, little) != 0x0112) continue;
                int turned = Short(f, at + 8, little);
                return turned >= 1 && turned <= 8 ? turned : 0;
            }
            return 0;
        }

        /// <summary>
        /// The picture the right way up: pixels of four bytes, bottom row first, as Unity decodes a file,
        /// turned and mirrored as the orientation says. Gives back the same array when it is 1.
        /// </summary>
        public static byte[] Upright(byte[] pixels, ref int width, ref int height, int orientation)
        {
            if (orientation <= 1 || orientation > 8) return pixels;

            int w = width, h = height;
            bool side = orientation >= 5;
            int newWidth = side ? h : w, newHeight = side ? w : h;
            var turned = new byte[pixels.Length];
            for (int y = 0; y < newHeight; y++)
            for (int x = 0; x < newWidth; x++)
            {
                // Told from the top, as the cameras' numbers are: which stored pixel shows at (x, y)
                int sx, sy;
                switch (orientation)
                {
                    case 2: sx = w - 1 - x; sy = y; break;
                    case 3: sx = w - 1 - x; sy = h - 1 - y; break;
                    case 4: sx = x; sy = h - 1 - y; break;
                    case 5: sx = y; sy = x; break;
                    case 6: sx = y; sy = h - 1 - x; break;
                    case 7: sx = w - 1 - y; sy = h - 1 - x; break;
                    default: sx = w - 1 - y; sy = x; break;
                }
                int from = ((h - 1 - sy) * w + sx) * 4, to = ((newHeight - 1 - y) * newWidth + x) * 4;
                turned[to] = pixels[from];
                turned[to + 1] = pixels[from + 1];
                turned[to + 2] = pixels[from + 2];
                turned[to + 3] = pixels[from + 3];
            }
            width = newWidth;
            height = newHeight;
            return turned;
        }

        /// <summary>
        /// The picture no longer than this on its long side, each new pixel the mean of the old ones it
        /// covers. Gives back the same array when it is small enough already.
        /// </summary>
        public static byte[] Shrink(byte[] pixels, ref int width, ref int height, int longest)
        {
            int side = width > height ? width : height;
            if (side <= longest || longest < 1) return pixels;

            int w = width, h = height;
            int newWidth = Least1((int)((long)w * longest / side)), newHeight = Least1((int)((long)h * longest / side));
            var small = new byte[newWidth * newHeight * 4];
            for (int y = 0; y < newHeight; y++)
            {
                int y0 = (int)((long)y * h / newHeight), y1 = (int)((long)(y + 1) * h / newHeight);
                for (int x = 0; x < newWidth; x++)
                {
                    int x0 = (int)((long)x * w / newWidth), x1 = (int)((long)(x + 1) * w / newWidth);
                    int r = 0, g = 0, b = 0, a = 0;
                    for (int sy = y0; sy < y1; sy++)
                    {
                        for (int at = (sy * w + x0) * 4, end = at + (x1 - x0) * 4; at < end; at += 4)
                        {
                            r += pixels[at];
                            g += pixels[at + 1];
                            b += pixels[at + 2];
                            a += pixels[at + 3];
                        }
                    }
                    int count = (y1 - y0) * (x1 - x0), half = count / 2, to = (y * newWidth + x) * 4;
                    small[to] = (byte)((r + half) / count);
                    small[to + 1] = (byte)((g + half) / count);
                    small[to + 2] = (byte)((b + half) / count);
                    small[to + 3] = (byte)((a + half) / count);
                }
            }
            width = newWidth;
            height = newHeight;
            return small;
        }

        private static int Least1(int v) => v < 1 ? 1 : v;

        private static uint Big32(byte[] f, int at) => (uint)f[at] << 24 | (uint)f[at + 1] << 16 | (uint)f[at + 2] << 8 | f[at + 3];

        private static uint Little32(byte[] f, int at) => (uint)f[at + 3] << 24 | (uint)f[at + 2] << 16 | (uint)f[at + 1] << 8 | f[at];

        private static int Short(byte[] f, int at, bool little) => little ? f[at + 1] << 8 | f[at] : f[at] << 8 | f[at + 1];
    }
}
