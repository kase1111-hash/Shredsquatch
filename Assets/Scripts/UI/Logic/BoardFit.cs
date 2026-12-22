using System;
using System.Globalization;

namespace Shredsquatch.UI
{
    /// <summary>
    /// How a player's picture lies on a face of the board: how much it is blown up, which part of it is
    /// under the board, how it is turned and whether it is mirrored. The board is five times as long
    /// as it is wide and always covered whole, so of most pictures only a strip shows, and this says
    /// which. No UnityEngine.
    /// </summary>
    /// <remarks>
    /// Everything is told in the picture as it lies on the page, already turned and mirrored: X and Y
    /// are the point of it under the middle of the board, 0 to 1 from its left and its bottom, and the
    /// nose of the board is up. Pixels are R, G, B, A, bottom row first, as Unity has them.
    /// </remarks>
    public struct BoardFit
    {
        public const float MaxZoom = 6f;

        /// <summary>A face's length over its width.</summary>
        public const float FaceAspect = 5f;

        // One press of a key or the stick, and one step of a held one, as a share of a bar
        private const float Press = 0.01f, Held = 0.025f;

        /// <summary>1 is the smallest that covers the board.</summary>
        public float Zoom;

        public float X, Y;

        /// <summary>Quarter turns clockwise, 0 to 3, made before the mirroring.</summary>
        public int Turn;

        /// <summary>Mirrored, left to right as it lies on the page.</summary>
        public bool Flip;

        /// <summary>
        /// A picture of this size as it first lies: in the middle, as much of it as can be, and with its
        /// long side along the board.
        /// </summary>
        public static BoardFit Default(int width, int height)
        {
            return new BoardFit { Zoom = 1f, X = 0.5f, Y = 0.5f, Turn = width > height ? 1 : 0 };
        }

        #region Where the board is

        /// <summary>
        /// The board's size on the picture, as shares of the turned picture's width and height. Neither is
        /// ever over 1, and at zoom 1 one of them is 1.
        /// </summary>
        public void Window(int width, int height, out float across, out float along)
        {
            bool side = (Turn & 1) != 0;
            float w = Math.Max(1, side ? height : width), h = Math.Max(1, side ? width : height);

            // The least that covers: board widths to a pixel of the picture
            float scale = Math.Max(1f / w, FaceAspect / h) * Limit(Zoom, 1f, MaxZoom);
            across = Math.Min(1f, 1f / (scale * w));
            along = Math.Min(1f, FaceAspect / (scale * h));
        }

        /// <summary>The same fit with the board wholly on the picture and every number sound.</summary>
        public BoardFit Clamped(int width, int height)
        {
            BoardFit f = this;
            f.Zoom = Limit(f.Zoom, 1f, MaxZoom);
            f.Turn &= 3;
            f.Window(width, height, out float across, out float along);
            f.X = Limit(f.X, across * 0.5f, 1f - across * 0.5f);
            f.Y = Limit(f.Y, along * 0.5f, 1f - along * 0.5f);
            return f;
        }

        #endregion

        #region Changing it

        /// <summary>A quarter turn clockwise, as the player sees it, about the middle of the board.</summary>
        public BoardFit Turned(int width, int height)
        {
            BoardFit f = this;
            // Seen in the mirror, the picture itself turns the other way
            f.Turn = (Turn + (Flip ? 3 : 1)) & 3;
            f.X = Y;
            f.Y = 1f - X;
            return f.Clamped(width, height);
        }

        /// <summary>Mirrored about the board's length.</summary>
        public BoardFit Flipped(int width, int height)
        {
            BoardFit f = this;
            f.Flip = !Flip;
            f.X = 1f - X;
            return f.Clamped(width, height);
        }

        /// <summary>
        /// The picture pushed by this much, in board widths, right and up, and blown up by zoomBy about
        /// a point on the page (in board widths from the board's middle): what one or two fingers do.
        /// </summary>
        public BoardFit Moved(int width, int height, float right, float up, float zoomBy = 1f, float aboutX = 0f, float aboutY = 0f)
        {
            BoardFit f = this;
            if (zoomBy > 0f && zoomBy != 1f)
            {
                f.Window(width, height, out float across, out float along);
                // The point of the picture under the fingers stays there
                float px = f.X + aboutX * across, py = f.Y + aboutY * along / FaceAspect;
                f.Zoom = Limit(f.Zoom * zoomBy, 1f, MaxZoom);
                f.Window(width, height, out across, out along);
                f.X = px - aboutX * across;
                f.Y = py - aboutY * along / FaceAspect;
            }

            f.Window(width, height, out float w, out float h);
            f.X -= right * w;
            f.Y -= up * h / FaceAspect;
            return f.Clamped(width, height);
        }

        // The three bars, 0 to 1. ACROSS and ALONG say where the picture has been pushed: more is
        // further right, and further towards the nose

        /// <summary>The zoom as a bar shows it: each step blows it up by the same factor.</summary>
        public float ZoomShare => (float)(Math.Log(Limit(Zoom, 1f, MaxZoom)) / Math.Log(MaxZoom));

        public BoardFit WithZoomShare(int width, int height, float share)
        {
            BoardFit f = this;
            f.Zoom = (float)Math.Pow(MaxZoom, Limit(share, 0f, 1f));
            return f.Clamped(width, height);
        }

        public float AcrossShare(int width, int height)
        {
            Window(width, height, out float across, out _);
            return Share(X, across);
        }

        public float AlongShare(int width, int height)
        {
            Window(width, height, out _, out float along);
            return Share(Y, along);
        }

        public BoardFit WithAcrossShare(int width, int height, float share)
        {
            BoardFit f = this;
            f.Window(width, height, out float across, out _);
            f.X = At(share, across);
            return f.Clamped(width, height);
        }

        public BoardFit WithAlongShare(int width, int height, float share)
        {
            BoardFit f = this;
            f.Window(width, height, out _, out float along);
            f.Y = At(share, along);
            return f.Clamped(width, height);
        }

        /// <summary>A bar's share after one step of a key, in whole hundredths for a press.</summary>
        public static float StepShare(float share, int direction, bool held)
        {
            return Limit(share + direction * (held ? Held : Press), 0f, 1f);
        }

        // A direction the picture fills exactly has nowhere to go, and says the middle
        private static float Share(float centre, float window)
        {
            float room = 1f - window;
            return room < 1e-4f ? 0.5f : Limit(1f - (centre - window * 0.5f) / room, 0f, 1f);
        }

        private static float At(float share, float window)
        {
            return window * 0.5f + (1f - Limit(share, 0f, 1f)) * (1f - window);
        }

        /// <summary>Whether the picture can be pushed at all across the board, and along it.</summary>
        public void Room(int width, int height, out bool across, out bool along)
        {
            Window(width, height, out float w, out float h);
            across = 1f - w >= 1e-4f;
            along = 1f - h >= 1e-4f;
        }

        #endregion

        #region Drawing it

        /// <summary>
        /// Draw the face: what is under the board, from the picture's pixels (width x height) into
        /// faceWidth x faceHeight of them, blending between neighbours. The result is solid.
        /// </summary>
        public void Render(byte[] picture, int width, int height, byte[] face, int faceWidth, int faceHeight)
        {
            BoardFit f = Clamped(width, height);
            f.Window(width, height, out float across, out float along);

            // The picture's own point at the face's left bottom corner, and the steps to the next pixel
            // across and up, by asking where three corners are
            float left = f.X - across * 0.5f, bottom = f.Y - along * 0.5f;
            f.Source(left, bottom, out float ox, out float oy);
            f.Source(left + across, bottom, out float rx, out float ry);
            f.Source(left, bottom + along, out float ux, out float uy);
            double stepXx = (rx - ox) * (double)width / faceWidth, stepXy = (ry - oy) * (double)height / faceWidth;
            double stepYx = (ux - ox) * (double)width / faceHeight, stepYy = (uy - oy) * (double)height / faceHeight;

            // In 65536ths of a pixel, measured from the middle of the first
            const double One = 65536.0;
            int maxX = width - 1, maxY = height - 1;
            long limitX = (long)maxX << 16, limitY = (long)maxY << 16;
            long addX = (long)(stepXx * One), addY = (long)(stepXy * One);
            int at = 0;
            for (int y = 0; y < faceHeight; y++)
            {
                double sx = ox * width - 0.5 + stepXx * 0.5 + stepYx * (y + 0.5);
                double sy = oy * height - 0.5 + stepXy * 0.5 + stepYy * (y + 0.5);
                long fx = (long)(sx * One), fy = (long)(sy * One);
                for (int x = 0; x < faceWidth; x++, fx += addX, fy += addY)
                {
                    long cx = fx < 0 ? 0 : fx > limitX ? limitX : fx;
                    long cy = fy < 0 ? 0 : fy > limitY ? limitY : fy;
                    int x0 = (int)(cx >> 16), y0 = (int)(cy >> 16);
                    int tx = (int)(cx & 0xFFFF) >> 8, ty = (int)(cy & 0xFFFF) >> 8;
                    int a = (y0 * width + x0) * 4;
                    int b = x0 < maxX ? a + 4 : a;
                    int c = y0 < maxY ? a + width * 4 : a;
                    int d = c + (b - a);

                    int wa = (256 - tx) * (256 - ty), wb = tx * (256 - ty), wc = (256 - tx) * ty, wd = tx * ty;
                    face[at] = (byte)((picture[a] * wa + picture[b] * wb + picture[c] * wc + picture[d] * wd + 32768) >> 16);
                    face[at + 1] = (byte)((picture[a + 1] * wa + picture[b + 1] * wb + picture[c + 1] * wc + picture[d + 1] * wd + 32768) >> 16);
                    face[at + 2] = (byte)((picture[a + 2] * wa + picture[b + 2] * wb + picture[c + 2] * wc + picture[d + 2] * wd + 32768) >> 16);
                    face[at + 3] = 255;
                    at += 4;
                }
            }
        }

        // From a point of the picture as it lies on the page to the same point of the file's own
        private void Source(float x, float y, out float sx, out float sy)
        {
            if (Flip) x = 1f - x;
            for (int i = Turn & 3; i > 0; i--)
            {
                float was = x;
                x = 1f - y;
                y = was;
            }
            sx = x;
            sy = y;
        }

        #endregion

        #region Keeping it

        private const string Version = "v1";

        /// <summary>The fit in a line of text, for the saved settings.</summary>
        public string Save()
        {
            CultureInfo plain = CultureInfo.InvariantCulture;
            return string.Join(";", Version, Zoom.ToString("0.####", plain), X.ToString("0.#####", plain), Y.ToString("0.#####", plain),
                (Turn & 3).ToString(plain), Flip ? "1" : "0");
        }

        /// <summary>The fit a line says for a picture of this size, or its first one when the line says nothing sound.</summary>
        public static BoardFit Load(string text, int width, int height)
        {
            BoardFit f = Default(width, height);
            string[] parts = (text ?? string.Empty).Split(';');
            if (parts.Length != 6 || parts[0] != Version) return f;

            if (!Number(parts[1], out float zoom) || !Number(parts[2], out float x) || !Number(parts[3], out float y)
                || !Number(parts[4], out float turn))
            {
                return f;
            }
            return new BoardFit { Zoom = zoom, X = x, Y = y, Turn = (int)turn, Flip = parts[5] == "1" }.Clamped(width, height);
        }

        private static bool Number(string text, out float value)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && Math.Abs(value) < 1000f;
        }

        #endregion

        // Whatever is no number becomes the least
        private static float Limit(float v, float min, float max) => v > min ? (v < max ? v : max) : min;
    }
}
