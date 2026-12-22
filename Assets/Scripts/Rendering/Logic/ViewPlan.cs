using System;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// How finely a browser draws the game: how many of its pixels go to one CSS px of the page, and
    /// whether the view is drawn with four samples a pixel, off the screen, first (ViewSurface). A web
    /// page's own canvas gets no such samples from the engine. Bounded by pixels, not by devices: a
    /// phone's small screen gets two pixels for one where a tablet's gets a little over one. No UnityEngine.
    /// </summary>
    public static class ViewPlan
    {
        /// <summary>Samples a pixel: what every WebGL 2 browser can do.</summary>
        public const int Samples = 4;

        /// <summary>Above this many pixels the samples cost more than the edges are worth: such a screen's pixels are small anyway.</summary>
        public const int MostPixels = 4200000;

        /// <summary>Pixels drawn at most by choice, on a phone or tablet and on a computer.</summary>
        public const double TouchPixels = 1400000;
        public const double DeskPixels = 3700000;

        /// <summary>Sharper than two pixels for one, nobody sees on a phone in the hand.</summary>
        public const double MostRatio = 2;

        /// <summary>The ratio goes in these steps, so that a page's height changing by a little does not remake the picture.</summary>
        public const double RatioStep = 0.05;

        /// <summary>Whether a view this large is drawn with samples: the setting is on and it is not too large.</summary>
        public static bool Wanted(int width, int height, bool smooth)
        {
            return smooth && width > 0 && height > 0 && (long)width * height <= MostPixels;
        }

        /// <summary>Whether a picture of one size no longer fits a screen of another.</summary>
        public static bool MustRemake(int width, int height, int screenWidth, int screenHeight)
        {
            return screenWidth > 0 && screenHeight > 0 && (width != screenWidth || height != screenHeight);
        }

        /// <summary>About what the picture costs in video memory: colour and depth for each sample, and the finished pixels.</summary>
        public static long Bytes(int width, int height, int samples)
        {
            return (long)width * height * (8L * samples + 4L);
        }

        /// <summary>
        /// Pixels to draw for one CSS px of a page whose canvas is this large, on a screen with this
        /// many of its own: no more than the screen has, MostRatio, cap (ViewGuard's) or the pixels
        /// there are to spend, and never less than one. One with smooth edges off, the lightest there
        /// is. One for anything that is not known.
        /// </summary>
        public static double Ratio(double deviceRatio, double cssWidth, double cssHeight, bool touch, double cap, bool smooth)
        {
            double area = cssWidth * cssHeight;
            if (!smooth || !(deviceRatio > 1) || !(cap > 1) || !(area > 0) || double.IsInfinity(area)) return 1;

            double most = Math.Sqrt((touch ? TouchPixels : DeskPixels) / area);
            double ratio = Math.Min(Math.Min(deviceRatio, MostRatio), Math.Min(cap, most));

            // Down to a whole step (a hair over, so that 1.5 stays 1.5)
            ratio = Math.Round(Math.Floor(ratio / RatioStep + 1e-6) * RatioStep, 2);
            return Math.Max(1, ratio);
        }
    }
}
