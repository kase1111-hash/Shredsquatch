namespace Shredsquatch.Art
{
    /// <summary>
    /// The slalom's models: a gate pole with its pennant (one part, red or blue) and the start and
    /// finish arches with their words in the block font. The poles stand on y 0; the arches span
    /// +-PostSpread on x with their banners facing -z, towards a rider coming down the hill.
    /// </summary>
    public static class SlalomArt
    {
        /// <summary>The pole's height and radius.</summary>
        public const float PoleHeight = 1.9f, PoleRadius = 0.035f;

        /// <summary>
        /// The arch posts' distance from its centre, the banner's centre height and its height. The arch
        /// stands on the lowest snow of its middle and its posts, and the snow between them may lie well
        /// over that (up to 2.4 m where measured), so the cloth hangs high: a full jump and the camera
        /// behind the rider pass under it.
        /// </summary>
        public const float PostSpread = 12f, BannerY = 6.4f, BannerHeight = 1.3f;

        /// <summary>A post's radius at its foot (its solid's too, SlalomDirector) and at its top, and that top's height.</summary>
        public const float PostRadius = 0.16f, PostTopRadius = 0.12f, PostTop = BannerY + BannerHeight * 0.5f + 0.2f;

        /// <summary>The block font's cell on the banner.</summary>
        public const float LetterCell = 0.22f;

        /// <summary>The red gates' colour, and the blue gates'.</summary>
        public static readonly ArtColor Red = new ArtColor(0.86f, 0.14f, 0.12f);
        public static readonly ArtColor Blue = new ArtColor(0.14f, 0.34f, 0.86f);

        private static readonly ArtColor Steel = new ArtColor(0.42f, 0.46f, 0.52f);
        private static readonly ArtColor Banner = new ArtColor(0.96f, 0.96f, 0.92f);
        private static readonly ArtColor Ink = new ArtColor(0.10f, 0.12f, 0.18f);

        /// <summary>A gate pole: a thin pole with a pennant near its top, all in the gate's colour.</summary>
        public static ArtModel Pole(bool red)
        {
            var b = new ModelBuilder(red ? "SlalomPoleRed" : "SlalomPoleBlue");
            b.Paint("pole", red ? Red : Blue, 0.4f);
            b.Tube(new Vec3(0f, 0f, 0f), new Vec3(0f, PoleHeight, 0f), PoleRadius, PoleRadius * 0.8f, 6, false, true);

            // The pennant: a flat triangle off the pole, both faces drawn
            var a = new Vec3(0f, PoleHeight - 0.05f, 0f);
            var c = new Vec3(0f, PoleHeight - 0.55f, 0f);
            var tip = new Vec3(0.5f, PoleHeight - 0.3f, 0f);
            b.Triangle(a, c, tip, new Vec3(0f, 0f, -1f));
            b.Triangle(a, c, tip, new Vec3(0f, 0f, 1f));
            return b.Build();
        }

        /// <summary>An arch: two posts, a banner between their tops and text on the banner's uphill face.</summary>
        public static ArtModel Arch(string text)
        {
            var b = new ModelBuilder("SlalomArch");

            b.Paint("steel", Steel, 0.5f, 0.4f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(new Vec3(side * PostSpread, 0f, 0f), new Vec3(side * PostSpread, PostTop, 0f), PostRadius, PostTopRadius, 6, false, true);
            }

            b.Paint("banner", Banner, 0.2f);
            b.Push().Translate(0f, BannerY, 0f).Box(2f * PostSpread, BannerHeight, 0.08f).Pop();

            if (PropArt.CanWrite(text))
            {
                b.Paint("letters", Ink, 0.2f);
                b.Push().Translate(0f, BannerY, 0f);
                PropArt.BlockText(b, text, LetterCell, -0.04f - PropArt.DecalLift);
                b.Pop();
            }
            return b.Build();
        }
    }
}
