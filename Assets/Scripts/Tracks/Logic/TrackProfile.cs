using System;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Npc;

namespace Shredsquatch.Tracks
{
    /// <summary>
    /// How one stretch of a mark looks: its kind (which palette rows and cross-section), its
    /// width, how deep and dark it is, the snow it throws up beside it, and how long it lasts.
    /// </summary>
    public struct TrackLook
    {
        public TrackKind Kind;

        /// <summary>Metres across.</summary>
        public float Width;

        /// <summary>0..1: how deep and dark.</summary>
        public float Strength;

        /// <summary>0..1 of a berm of thrown-up snow on the right of travel, or on the left when negative (carves).</summary>
        public float Berm;

        /// <summary>Seconds until it has faded away.</summary>
        public float Life;

        /// <summary>
        /// 0..1: how deep a carve is set on the snow (the deep carve on a bumper): a deeper cut with
        /// steeper walls and a bigger berm thrown further out. 0 for every other mark.
        /// </summary>
        public float Deep;

        public TrackLook(TrackKind kind, float width, float strength, float berm, float life)
        {
            Kind = kind;
            Width = width;
            Strength = strength;
            Berm = berm;
            Life = life;
            Deep = 0f;
        }
    }

    /// <summary>
    /// The shapes of the marks. Every cross-section has five points across; each gets an offset
    /// (metres, + = right of travel), a palette V (which row of the palette, so how dark and how
    /// opaque) and a tilt (degrees the normal leans toward the right of travel, so the groove's
    /// walls catch or lose the light). Also the rules that pick a mark for a board, a pair of
    /// skis or a body, from lean, braking, ice and the snow underneath.
    /// </summary>
    public static class TrackProfile
    {
        /// <summary>Points across every cross-section.</summary>
        public const int Across = 5;

        public const float BoardWidth = RiderProportions.BoardWidth;
        public const float BoardLength = RiderProportions.BoardLength;

        /// <summary>Degrees the board is turned across the fall line while braking (RiderPose's skid).</summary>
        public const float SkidDegrees = 32f;

        /// <summary>A line ramps up from nothing over this many metres (the start of a run, a landing).</summary>
        public const float RampInDistance = 2.5f;

        /// <summary>Metres of thrown-up snow beyond a carve's outer lip.</summary>
        public const float BermReach = 0.12f;

        /// <summary>A deep carve (TrackLook.Deep 1) throws its berm this many times BermReach further out.</summary>
        public const float DeepBermReach = 1f;

        /// <summary>A deep carve's walls, lips and berm crest lean this share more (so it reads deeper).</summary>
        public const float DeepWall = 0.35f;

        /// <summary>The snow bike's track: one ski behind the other in one narrow groove, the back one stepped out while braking.</summary>
        public const float BikeWidth = 0.14f;
        public const float BikeSkidWidth = 0.8f;

        /// <summary>The little ski under a boot set down inside a turn: its groove, how far beside the bike's, and the lean (degrees) that puts it down.</summary>
        public const float FootSkiWidth = 0.09f;
        public const float FootSkiOut = 0.27f;
        public const float FootSkiLean = 16f;

        /// <summary>How far a ski's groove reaches out past its centre line.</summary>
        public const float SkiGroove = 0.06f;

        /// <summary>
        /// Half the groove under one runner of a sled or a sleigh. A Runners look's Width is over all: twice
        /// (half the runners' spread + this).
        /// </summary>
        public const float RunnerGroove = 0.055f;

        /// <summary>A snowmobile's belt against the width over its skis.</summary>
        private const float SledBelt = 0.38f;

        /// <summary>The rider's board and skid (seconds).</summary>
        public const float BoardLife = 24f;

        /// <summary>Other riders' skis and boards.</summary>
        public const float NpcLife = 16f;

        /// <summary>A scratch on the glacier's ice.</summary>
        public const float ScratchLife = 14f;

        /// <summary>Feet and paws.</summary>
        public const float PrintLife = 40f;

        /// <summary>A body's slide, a sitzmark, a bed.</summary>
        public const float SlideLife = 40f;

        /// <summary>
        /// How far above the drawn snow every mark lies (metres). A straight segment between two
        /// sections sags toward the snow where it crosses a convex fold, by about the fold's angle
        /// times a quarter of the segment's length; whatever sinks below the snow is hidden by it.
        /// </summary>
        public const float SurfaceLift = 0.02f;

        /// <summary>
        /// Metres between another rider's sections at bends and on a straight. At a bend no closer
        /// than 1 m: their lines are long, fast and seen from afar. On a straight no further apart
        /// than the board's, because the crease rule cannot see the drawn snow's folds over the
        /// rollers, and a longer segment sags into the snow there.
        /// </summary>
        public const float NpcMinSpacing = 1f;
        public const float NpcMaxSpacing = TrackPen.MaxSpacing;

        /// <summary>The rider sliding on their side after an edge catch: metres across.</summary>
        public const float BodyWidth = 0.7f;

        /// <summary>Where the rider stopped dead in a fall: length and width.</summary>
        public const float SitzmarkLength = 1.2f;
        public const float SitzmarkWidth = 0.8f;

        private const float Gravity = 9.81f;
        private const float DegreesPerRadian = 57.29578f;
        private const float RadiansPerDegree = 0.017453292f;

        // Wall tilts (degrees): lips lean in toward the groove's middle, a berm's crest leans out
        private const float LipTilt = 38f;
        private const float WallTilt = 22f;
        private const float CarveWallTilt = 30f;
        private const float BermTilt = 25f;

        /// <summary>
        /// Width the board sweeps with its long axis turned angleDeg off the way it travels:
        /// 0.30 m running straight, about 1.05 m turned 32 degrees across.
        /// </summary>
        public static float SweptWidth(float angleDeg)
        {
            float a = Math.Abs(angleDeg) * RadiansPerDegree;
            return BoardWidth * MathF.Cos(a) + BoardLength * MathF.Sin(a);
        }

        /// <summary>0 for an ordinary turn, rising to 1 at the hardest carve (by the board's lean).</summary>
        public static float CarveFactor(float leanDeg)
        {
            const float from = Constants.Carving.NormalMaxAngle;
            const float to = Constants.Carving.CarveMaxAngle;
            return Clamp01((Math.Abs(leanDeg) - from) / (to - from));
        }

        /// <summary>A new line's share of its full depth, metres along it.</summary>
        public static float RampIn(float distance)
        {
            return Clamp01(distance / RampInDistance);
        }

        /// <summary>
        /// The rider's board: a groove riding flat, a narrower and deeper carve with a berm on the
        /// outside of the turn when leaning hard (lean + = turning right, so the berm is on the
        /// left), a wide shallow skid while braking across, a thin faint scratch on ice.
        /// </summary>
        public static TrackLook Board(float leanDeg, bool braking, bool ice)
        {
            return Board(leanDeg, braking, ice, 0f);
        }

        /// <summary>
        /// The rider's board, with deep 0..1 how far a deep carve has it (SnowboardPhysics.CarveDepth):
        /// a carve then cuts darker, its berm grows to full and is thrown further out (TrackLook.Deep).
        /// Ice and braking ignore it; deep 0 is exactly Board(leanDeg, braking, ice).
        /// </summary>
        public static TrackLook Board(float leanDeg, bool braking, bool ice, float deep)
        {
            float c = CarveFactor(leanDeg);
            if (ice)
            {
                return new TrackLook(TrackKind.Scratch, Lerp(0.06f, 0.10f, c), Lerp(0.35f, 0.5f, c), 0f, ScratchLife);
            }

            if (braking)
            {
                return new TrackLook(TrackKind.Skid, SweptWidth(SkidDegrees), 0.5f, 0f, BoardLife);
            }

            float strength = Lerp(0.55f, 0.85f, c);
            if (Math.Abs(leanDeg) >= Constants.Carving.CarveMinAngle)
            {
                float side = leanDeg > 0f ? -1f : 1f;
                float d = Clamp01(deep);
                if (!(d > 0f))
                {
                    return new TrackLook(TrackKind.Carve, BoardWidth * Lerp(1f, 0.6f, c), strength, side * 0.8f * c, BoardLife);
                }
                var look = new TrackLook(TrackKind.Carve, BoardWidth * Lerp(1f, 0.6f, c), Lerp(strength, 1f, d),
                    side * Lerp(0.8f * c, 1f, d), BoardLife);
                look.Deep = d;
                return look;
            }

            return new TrackLook(TrackKind.Groove, BoardWidth, strength, 0f, BoardLife);
        }

        /// <summary>
        /// The snow bike: as Board, from the same lean, brake, ice and deep carve, but narrow. Its carve
        /// hardly narrows further, as its skis are all edge already.
        /// </summary>
        public static TrackLook Bike(float leanDeg, bool braking, bool ice, float deep)
        {
            TrackLook look = Board(leanDeg, braking, ice, deep);
            switch (look.Kind)
            {
                case TrackKind.Groove: look.Width = BikeWidth; break;
                case TrackKind.Carve: look.Width = Lerp(BikeWidth, 0.12f, CarveFactor(leanDeg)); break;
                case TrackKind.Skid: look.Width = BikeSkidWidth; break;
            }
            return look;
        }

        /// <summary>
        /// Which side a boot's little ski is down on the snow: the inside of the turn (+1 right), or
        /// 0 with both up on their pegs. Braking keeps down the one the lean favours.
        /// </summary>
        public static int FootSkiSide(float leanDeg, bool braking)
        {
            if (!braking && !(Math.Abs(leanDeg) > FootSkiLean)) return 0;
            return leanDeg < 0f ? -1 : 1;
        }

        /// <summary>The little ski's mark: a shallow groove, deeper the harder the turn; a scratch on ice.</summary>
        public static TrackLook FootSki(float leanDeg, bool ice)
        {
            float c = CarveFactor(leanDeg);
            if (ice) return new TrackLook(TrackKind.Scratch, 0.05f, Lerp(0.25f, 0.4f, c), 0f, ScratchLife);
            return new TrackLook(TrackKind.Groove, FootSkiWidth, Lerp(0.4f, 0.65f, c), 0f, BoardLife);
        }

        /// <summary>The rider sliding along on their side after catching an edge.</summary>
        public static TrackLook BodySlide()
        {
            return new TrackLook(TrackKind.Slide, BodyWidth, 0.8f, 0f, SlideLife);
        }

        /// <summary>
        /// Another rider's board, from how fast it turns (radians a second, + = turning right) at
        /// speed m/s: it leans into the turn as the rider's board does.
        /// </summary>
        public static TrackLook NpcBoard(float turnRate, float speed)
        {
            float lean = MathF.Atan(turnRate * speed / Gravity) * DegreesPerRadian;
            TrackLook look = Board(lean, false, false);
            look.Width *= NpcRig.BoardWidth / BoardWidth;
            look.Life = NpcLife;
            return look;
        }

        /// <summary>Another rider's skis: two lines, deeper the harder they turn.</summary>
        public static TrackLook NpcSkis(float turnRate, float speed)
        {
            float grip = Clamp01(Math.Abs(turnRate * speed) / NpcSteering.LateralGrip);
            float width = 2f * (NpcRig.SkiSpread + SkiGroove);
            return new TrackLook(TrackKind.Skis, width, Lerp(0.5f, 0.8f, grip), 0f, NpcLife);
        }

        /// <summary>The patrol's snowmobile: a belt pressed flat, as wide as its skis stand, deeper the harder it turns.</summary>
        public static TrackLook NpcSnowmobile(float turnRate, float speed)
        {
            float grip = Clamp01(Math.Abs(turnRate * speed) / NpcSteering.LateralGrip);
            return new TrackLook(TrackKind.Snowmobile, 2f * NpcRig.SledHalfWidth, Lerp(0.65f, 0.85f, grip), 0f, NpcLife);
        }

        /// <summary>
        /// Someone sledding by, from how fast they turn (radians a second) at speed m/s: a sled's two runners, or
        /// the broad, smooth trough of a tube or a toboggan, which has no edges to cut with. size is the archetype's.
        /// </summary>
        public static TrackLook NpcSledder(NpcStyle style, float size, float turnRate, float speed)
        {
            float grip = Clamp01(Math.Abs(turnRate * speed) / NpcSteering.LateralGrip);
            if (style == NpcStyle.Sled)
            {
                return new TrackLook(TrackKind.Runners, 2f * (NpcRig.SledRunnerX * size + RunnerGroove), Lerp(0.6f, 0.85f, grip), 0f, NpcLife);
            }
            float width = 2f * size * (style == NpcStyle.Tube ? NpcRig.TubeRest : NpcRig.TobogganHalfWidth);
            return new TrackLook(TrackKind.Slide, width, Lerp(0.5f, 0.7f, grip), 0f, NpcLife);
        }

        /// <summary>
        /// The snow underneath: a groomed run is firm, so boards and skis cut shallower and
        /// narrower there; off the runs it is powder, deeper and wider. Other marks are unchanged.
        /// </summary>
        public static TrackLook OnSurface(TrackLook look, bool groomed)
        {
            float wide = look.Width;
            switch (look.Kind)
            {
                case TrackKind.Groove:
                case TrackKind.Carve:
                case TrackKind.Skid:
                case TrackKind.Skis:
                case TrackKind.Snowmobile:
                case TrackKind.Runners:
                    if (groomed)
                    {
                        look.Strength *= 0.85f;
                        look.Width *= 0.9f;
                    }
                    else
                    {
                        look.Strength = Math.Min(1f, look.Strength * 1.1f);
                        look.Width *= 1.15f;
                    }
                    break;
            }

            // These are as wide as what made them, whatever the snow
            if (look.Kind == TrackKind.Runners) look.Width = wide;
            if (look.Kind == TrackKind.Skis) look.Width = 2f * (NpcRig.SkiSpread + SkiGroove);
            if (look.Kind == TrackKind.Snowmobile) look.Width = 2f * NpcRig.SledHalfWidth;
            return look;
        }

        /// <summary>How much a kind's walls shade (a skid or a scratch is shallow).</summary>
        public static float Depth(TrackKind kind)
        {
            switch (kind)
            {
                case TrackKind.Skid: return 0.45f;
                case TrackKind.Scratch: return 0.25f;
                case TrackKind.Slide: return 0.6f;
                case TrackKind.Skis: return 0.8f;
                case TrackKind.Runners: return 0.9f;
                case TrackKind.Snowmobile: return 0.7f;
                default: return 1f;
            }
        }

        /// <summary>
        /// One cross-section of a line: five offsets (metres, increasing from left to right of
        /// travel), palette V values and normal tilts (degrees toward the right), at strength
        /// 0..1 (its look's strength after any ramp-in). The arrays hold at least Across values.
        /// </summary>
        public static void Section(in TrackLook look, float strength, float[] offsets, float[] rows, float[] tilts)
        {
            float s = Clamp01(strength);
            int clear = TrackPalette.ClearRow(look.Kind);
            float half = look.Width * 0.5f;
            float depth = Depth(look.Kind) * s;

            switch (look.Kind)
            {
                case TrackKind.Carve:
                    Carve(look, s, clear, half, depth, offsets, rows, tilts);
                    return;

                case TrackKind.Skis:
                {
                    float spread = NpcRig.SkiSpread;
                    float outer = spread + SkiGroove;
                    Set(offsets, -outer, -spread, 0f, spread, outer);
                    Set(rows, TrackPalette.V(clear, 0f), TrackPalette.V(clear, s), TrackPalette.V(clear, 0f),
                        TrackPalette.V(clear, s), TrackPalette.V(clear, 0f));
                    Set(tilts, LipTilt * depth, 0f, 0f, 0f, -LipTilt * depth);
                    return;
                }

                case TrackKind.Runners:
                {
                    // Both at once, for whoever asks for one section of it: SnowTrackSystem lays each runner with Runner
                    float spread = Math.Max(RunnerGroove, half - RunnerGroove);
                    Set(offsets, -half, -spread, 0f, spread, half);
                    Set(rows, TrackPalette.V(clear, 0f), TrackPalette.V(clear, s), TrackPalette.V(clear, 0f),
                        TrackPalette.V(clear, s), TrackPalette.V(clear, 0f));
                    Set(tilts, LipTilt * depth, 0f, 0f, 0f, -LipTilt * depth);
                    return;
                }

                case TrackKind.Snowmobile:
                {
                    // Clear outside its skis, darkest at the two edges of the belt, paler down the middle of it
                    float belt = half * SledBelt;
                    Set(offsets, -half, -belt, 0f, belt, half);
                    Set(rows, TrackPalette.V(clear, 0f), TrackPalette.V(clear, s), TrackPalette.V(clear, 0.55f * s),
                        TrackPalette.V(clear, s), TrackPalette.V(clear, 0f));
                    Set(tilts, LipTilt * depth, -WallTilt * 0.5f * depth, 0f, WallTilt * 0.5f * depth, -LipTilt * depth);
                    return;
                }

                default:
                    Flat(half, s, 1f, clear, depth, offsets, rows, tilts);
                    return;
            }
        }

        /// <summary>
        /// One runner's own groove (side -1 the left one, +1 the right) of a Runners look: five points across
        /// cannot leave the snow between two grooves alone, so each has a section of its own.
        /// </summary>
        public static void Runner(in TrackLook look, float strength, int side, float[] offsets, float[] rows, float[] tilts)
        {
            float s = Clamp01(strength);
            Flat(RunnerGroove, s, 1f, TrackPalette.ClearRow(look.Kind), Depth(look.Kind) * s, offsets, rows, tilts);
            float at = (side < 0 ? -1f : 1f) * Math.Max(RunnerGroove, look.Width * 0.5f - RunnerGroove);
            for (int i = 0; i < Across; i++) offsets[i] += at;
        }

        /// <summary>
        /// One of a stamp's three cross-sections (part 0 the heel, 1 the middle, 2 the toe), for a
        /// stamp width metres across at strength 0..1: narrower and fainter at the ends, so a
        /// print reads as an oval darkest in the middle.
        /// </summary>
        public static void StampSection(int part, TrackKind kind, float width, float strength, float[] offsets,
            float[] rows, float[] tilts)
        {
            bool middle = part == 1;
            float s = Clamp01(strength);
            float shade = middle ? 1f : 0.35f;
            float half = width * (middle ? 0.5f : 0.3f);
            if (kind == TrackKind.GiantPrint)
            {
                Hole(middle ? half : width * 0.36f, s, TrackPalette.ClearRow(kind), offsets, rows, tilts);
                return;
            }
            Flat(half, s, shade, TrackPalette.ClearRow(kind), Depth(kind) * s * shade, offsets, rows, tilts);
        }

        // A foot's hole: as dark at heel and toe as in the middle, with steep walls and a flat floor
        private static void Hole(float half, float s, int clear, float[] offsets, float[] rows, float[] tilts)
        {
            Set(offsets, -half, -half * 0.8f, 0f, half * 0.8f, half);
            Set(rows, TrackPalette.V(clear, 0f), TrackPalette.V(clear, s), TrackPalette.V(clear, s), TrackPalette.V(clear, s),
                TrackPalette.V(clear, 0f));
            Set(tilts, LipTilt * s, WallTilt * s, 0f, -WallTilt * s, -LipTilt * s);
        }

        // A plain V across: clear at the lips, darkest in the middle, walls leaning inward
        private static void Flat(float half, float s, float shade, int clear, float depth, float[] offsets, float[] rows,
            float[] tilts)
        {
            float core = s * shade;
            Set(offsets, -half, -half * 0.5f, 0f, half * 0.5f, half);
            Set(rows, TrackPalette.V(clear, 0f), TrackPalette.V(clear, 0.6f * core), TrackPalette.V(clear, core),
                TrackPalette.V(clear, 0.6f * core), TrackPalette.V(clear, 0f));
            Set(tilts, LipTilt * depth, WallTilt * depth, 0f, -WallTilt * depth, -LipTilt * depth);
        }

        // A board on its edge: a narrow, flat-bottomed cut and the snow it throws up on the outside
        private static void Carve(in TrackLook look, float s, int clear, float half, float depth, float[] offsets,
            float[] rows, float[] tilts)
        {
            float berm = Math.Min(1f, Math.Abs(look.Berm));
            float inner = half / 3f;
            float deep = Clamp01(look.Deep);
            float reach = BermReach * (1f + DeepBermReach * deep);
            float wall = 1f + DeepWall * deep;
            depth *= wall;
            float crest = BermTilt * berm * wall;

            if (look.Berm >= 0f)
            {
                // Berm on the right of travel
                Set(offsets, -half, -inner, inner, half, half + reach);
                Set(rows, TrackPalette.V(clear, 0f), TrackPalette.V(clear, s), TrackPalette.V(clear, s),
                    TrackPalette.V(clear, -berm), TrackPalette.V(clear, 0f));
                Set(tilts, LipTilt * depth, 0f, -CarveWallTilt * depth, crest, 0f);
            }
            else
            {
                // Berm on the left of travel: the same, mirrored
                Set(offsets, -half - reach, -half, -inner, inner, half);
                Set(rows, TrackPalette.V(clear, 0f), TrackPalette.V(clear, -berm), TrackPalette.V(clear, s),
                    TrackPalette.V(clear, s), TrackPalette.V(clear, 0f));
                Set(tilts, 0f, -crest, CarveWallTilt * depth, 0f, -LipTilt * depth);
            }
        }

        private static void Set(float[] values, float a, float b, float c, float d, float e)
        {
            values[0] = a;
            values[1] = b;
            values[2] = c;
            values[3] = d;
            values[4] = e;
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * Clamp01(t);
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            return value > 1f ? 1f : value;
        }
    }
}
