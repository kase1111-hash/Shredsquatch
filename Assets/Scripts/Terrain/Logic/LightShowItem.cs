using System;

namespace Shredsquatch.Terrain
{
    /// <summary>What stands in the light show.</summary>
    public enum LightShowKind
    {
        // ---- Over the drive, to ride through ----
        Gate, Hoop, SnowflakeArch, PoleArch, LastArch,

        // ---- Hedges clipped into shapes and wrapped in lights ----
        Reindeer, Bear, Snowman, Moose, Train, Gifts, Yeti, Penguins, Mug, Snowflake,

        // ---- Along the drive and round it ----
        EdgeBulb, CandyCane, Icicles, Arrow, WoundTree,

        // ---- The North Pole ----
        Workshop, StripedPole, GiantTree, Sleigh, Stable, Mailbox, Nutcracker, GiftPile, CaneFence,

        // ---- Out to the sides, to fill them (LightShowArt.Edges) ----
        LitFigure, LitLeap, LitTrain, BigWheel, LightTree, GlowTree, SideArch, LightString, StarPoles, NetBushes, CandyPatch, GingerHouse, SnowFamily, SnowGlobe, Baubles
    }

    /// <summary>One thing of the light show, in course metres. Pure data, made by LightShowLayout.ItemsInRect and built by LightShowArt.</summary>
    public struct LightShowItem
    {
        public LightShowKind Kind;
        public double X, Z;

        /// <summary>Which way its front looks (radians from +z, down the hill, toward +x).</summary>
        public double Yaw;
        public float Size;

        /// <summary>Which of the kind's looks it has.</summary>
        public int Variant;

        /// <summary>How many turns after the first its chasing lights come (LightShowPalette.Later), so that light runs on from one thing to the next.</summary>
        public int Turn;

        /// <summary>One to leave out where the picture has to be light. Never something solid.</summary>
        public bool Extra;

        /// <summary>
        /// True for what bursts into snow and sparkles when a rider or a snowball hits it: the hedges, and the toys of the
        /// North Pole, a gingerbread house, snow people. It is there no more after that, and nobody was hurt.
        /// </summary>
        public bool Bursts => Kind >= LightShowKind.Reindeer && Kind <= LightShowKind.Snowflake
            || Kind == LightShowKind.Mailbox || Kind == LightShowKind.Nutcracker || Kind == LightShowKind.GiftPile || Kind >= LightShowKind.GingerHouse && Kind <= LightShowKind.Baubles;

        /// <summary>How far its art and what is solid of it reach from its middle at the most, on the flat (m).</summary>
        public double Reach => Size * ReachOf(Kind);

        /// <summary>The ground it takes: half its width and its length along its own axes, and how high it is, at size 1 (m). LightShowArtTests holds the art to it.</summary>
        public static void Footprint(LightShowKind kind, out float halfWide, out float halfLong, out float high)
        {
            switch (kind)
            {
                case LightShowKind.Gate: halfWide = 14.3f; halfLong = 2.3f; high = 11.8f; break;
                case LightShowKind.Hoop: halfWide = 8.9f; halfLong = 0.7f; high = 7.7f; break;
                case LightShowKind.SnowflakeArch: halfWide = 9.9f; halfLong = 1.2f; high = 16f; break;
                case LightShowKind.PoleArch:
                case LightShowKind.LastArch: halfWide = 10.8f; halfLong = 1.4f; high = 11.6f; break;
                case LightShowKind.Reindeer: halfWide = 1.7f; halfLong = 3.9f; high = 8.3f; break;
                case LightShowKind.Bear: halfWide = 3.2f; halfLong = 2.6f; high = 6f; break;
                case LightShowKind.Snowman: halfWide = 3.4f; halfLong = 2.1f; high = 7.4f; break;
                case LightShowKind.Moose: halfWide = 2.9f; halfLong = 4.6f; high = 7.2f; break;
                case LightShowKind.Train: halfWide = 1.7f; halfLong = 7.8f; high = 8.4f; break;
                case LightShowKind.Gifts: halfWide = 3.4f; halfLong = 2.3f; high = 8f; break;
                case LightShowKind.Yeti: halfWide = 2.2f; halfLong = 4f; high = 8f; break;
                case LightShowKind.Penguins: halfWide = 3.9f; halfLong = 2.2f; high = 7.4f; break;
                case LightShowKind.Mug: halfWide = 3.4f; halfLong = 2.4f; high = 7.8f; break;
                case LightShowKind.Snowflake: halfWide = 2.9f; halfLong = 1.4f; high = 7.5f; break;
                case LightShowKind.EdgeBulb: halfWide = 0.3f; halfLong = 0.3f; high = 1.1f; break;
                case LightShowKind.CandyCane: halfWide = 2.6f; halfLong = 0.8f; high = 5f; break;
                case LightShowKind.Icicles: halfWide = 0.3f; halfLong = 5.3f; high = 5.6f; break;
                case LightShowKind.Arrow: halfWide = 2.1f; halfLong = 0.5f; high = 3.7f; break;
                case LightShowKind.WoundTree: halfWide = 2.4f; halfLong = 2.4f; high = 8.6f; break;
                case LightShowKind.Workshop: halfWide = 22.4f; halfLong = 8.8f; high = 18.6f; break;
                case LightShowKind.StripedPole: halfWide = 2.6f; halfLong = 2.6f; high = 15.8f; break;
                case LightShowKind.GiantTree: halfWide = 9.1f; halfLong = 9.1f; high = 29.5f; break;
                case LightShowKind.Sleigh: halfWide = 1.6f; halfLong = 9.4f; high = 4f; break;
                case LightShowKind.Stable: halfWide = 6.3f; halfLong = 3.3f; high = 5.3f; break;
                case LightShowKind.Mailbox: halfWide = 1.9f; halfLong = 2.2f; high = 5.2f; break;
                case LightShowKind.Nutcracker: halfWide = 3.2f; halfLong = 1.5f; high = 8.8f; break;
                case LightShowKind.GiftPile: halfWide = 2.6f; halfLong = 2.6f; high = 2.5f; break;
                case LightShowKind.CaneFence: halfWide = 0.3f; halfLong = 4.2f; high = 2f; break;
                case LightShowKind.LitFigure: halfWide = 3.7f; halfLong = 0.6f; high = 7f; break;
                case LightShowKind.LitLeap: halfWide = 8.2f; halfLong = 0.6f; high = 8.6f; break;
                case LightShowKind.LitTrain: halfWide = 8.2f; halfLong = 0.6f; high = 7.3f; break;
                case LightShowKind.BigWheel: halfWide = 8.4f; halfLong = 2.6f; high = 17.4f; break;
                case LightShowKind.LightTree: halfWide = 3.1f; halfLong = 3.1f; high = 10.7f; break;
                case LightShowKind.GlowTree: halfWide = 3f; halfLong = 3f; high = 7.6f; break;
                case LightShowKind.SideArch: halfWide = 3.8f; halfLong = 4.7f; high = 6.8f; break;
                case LightShowKind.LightString: halfWide = 0.4f; halfLong = 6.3f; high = 5.9f; break;
                case LightShowKind.StarPoles: halfWide = 4f; halfLong = 0.8f; high = 10.1f; break;
                case LightShowKind.NetBushes: halfWide = 2.6f; halfLong = 1.5f; high = 1.7f; break;
                case LightShowKind.CandyPatch: halfWide = 2.4f; halfLong = 1.3f; high = 4.7f; break;
                case LightShowKind.GingerHouse: halfWide = 3.4f; halfLong = 2.9f; high = 5.9f; break;
                case LightShowKind.SnowFamily: halfWide = 4.2f; halfLong = 1.7f; high = 4.4f; break;
                case LightShowKind.SnowGlobe: halfWide = 3f; halfLong = 3f; high = 7.5f; break;
                case LightShowKind.Baubles: halfWide = 3.3f; halfLong = 1.9f; high = 3.5f; break;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        private static double ReachOf(LightShowKind kind)
        {
            Footprint(kind, out float wide, out float deep, out _);
            return Math.Sqrt(wide * wide + deep * deep);
        }
    }

    /// <summary>Something of the light show a rider rides into: a box, or something round. Course metres; its foot is on the snow.</summary>
    public struct LightShowSolid
    {
        public double X, Z, Yaw;
        public float HalfWide, HalfLong, High;

        /// <summary>A trunk or a pole, HalfWide thick.</summary>
        public bool Round;

        /// <summary>How far it reaches from its middle (m).</summary>
        public double Reach => Round ? HalfWide : Math.Sqrt(HalfWide * HalfWide + HalfLong * HalfLong);

        /// <summary>How far (x, z) is from it, 0 inside it (m).</summary>
        public double Distance(double x, double z)
        {
            double dx = x - X, dz = z - Z;
            if (Round) return Math.Max(0, Math.Sqrt(dx * dx + dz * dz) - HalfWide);
            double sin = Math.Sin(Yaw), cos = Math.Cos(Yaw);
            double across = Math.Max(0, Math.Abs(dx * cos - dz * sin) - HalfWide), along = Math.Max(0, Math.Abs(dx * sin + dz * cos) - HalfLong);
            return Math.Sqrt(across * across + along * along);
        }
    }
}
