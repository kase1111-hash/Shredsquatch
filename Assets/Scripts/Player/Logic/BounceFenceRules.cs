using System;
using Shredsquatch.Core;

namespace Shredsquatch.Player
{
    /// <summary>What a fence or a rail is made of, for the sound a knock on it makes.</summary>
    public enum FenceMaterial
    {
        Wood = 0,
        Metal = 1,
        /// <summary>Orange slope netting, rope or snow: soft.</summary>
        Net = 2
    }

    /// <summary>What comes of meeting a fence.</summary>
    public enum FenceHit
    {
        /// <summary>Hardly touched: the nose runs along it, with no sound and no cost.</summary>
        Slide,
        /// <summary>Bounced off it, turned to run along it and a little away.</summary>
        Bounce,
        /// <summary>Met from above: clipped, and carried on over.</summary>
        Clip,
        /// <summary>Too hard: a wipeout.</summary>
        Wreck
    }

    /// <summary>One meeting with a fence (BounceFenceRules.Meet).</summary>
    public struct FenceMeeting
    {
        public FenceHit Hit;
        /// <summary>km/h straight into it.</summary>
        public float IntoKmh;
        /// <summary>The heading to leave on (degrees from straight downhill, + toward +x); for a bounce.</summary>
        public float Heading;
        /// <summary>The way pushed or carried, flat and one long: away from the fence, or over it for a clip.</summary>
        public float AwayX, AwayZ;
        /// <summary>m/s of push that way (dies over PushSeconds on the snow); for a clip, the least it is crossed at.</summary>
        public float Push;
        /// <summary>The board's speed after it (km/h).</summary>
        public float SpeedKmh;
    }

    /// <summary>
    /// What a solid fence or the side of a rail does to a rider, engine-free. Only the speed INTO it
    /// counts, as at any wall: over the difficulty's limit it is a wipeout, under it a bounce, which turns
    /// the board to run along the fence and a little away, pushes it off and costs a little speed. Met
    /// from above it is clipped and crossed: a fence is never a floor. Met end on it is a post, and the
    /// rider goes past on the nearer side. Headings are degrees from straight downhill (+z), + toward +x.
    /// </summary>
    public static class BounceFenceRules
    {
        /// <summary>km/h into it that wrecks on Easy, on Normal (a wall's own number, WallRules.CrashKmh), on Hard and on Extreme.</summary>
        public const float EasyWreckKmh = 55f, NormalWreckKmh = WallRules.CrashKmh, HardWreckKmh = 35f, ExtremeWreckKmh = 28f;
        /// <summary>km/h into it under which it is only leant on.</summary>
        public const float SlideKmh = 4f;
        /// <summary>The bounce leaves at this share of the angle it came in at, within these limits (degrees).</summary>
        public const float OutShare = 0.5f, OutLeast = 6f, OutMost = 15f;
        /// <summary>Degrees off its line a rider leaves the end of a fence at.</summary>
        public const float EndOut = 20f;
        /// <summary>The push off it: this share of the speed into it, within these limits (m/s).</summary>
        public const float PushShare = 0.35f, PushLeast = 1.5f, PushMost = 4f;
        /// <summary>Seconds the push takes to die away.</summary>
        public const float PushSeconds = 0.25f;
        /// <summary>Degrees a second the nose swings to its new heading: quick, but no jump for the camera.</summary>
        public const float SwingRate = 480f;
        /// <summary>In the air this share of the speed into it comes back out, and at least this much (m/s).</summary>
        public const float AirShare = 0.3f, AirLeast = 1.5f;
        /// <summary>A contact whose normal points up more than this is with the top.</summary>
        public const float TopUp = 0.6f;
        /// <summary>Clipping the top: up at this (m/s), across at least at this (m/s), and this much slower (km/h).</summary>
        public const float ClipRise = 2.5f, ClipAcross = 1.5f, ClipCostKmh = 10f;
        /// <summary>A snow bike is heavier: it is pushed off this much less.</summary>
        public const float BikePush = 0.7f;

        // A normal nearer the fence's own line than this (cosine of 30 degrees) is off its end
        private const float EndOn = 0.866f;

        // A hop that would still rise over the top by this much (m) is not a hit
        private const float RisesOver = 0.05f;

        /// <summary>km/h into a fence over which it is a wipeout.</summary>
        public static float WreckKmh(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return EasyWreckKmh;
                case Difficulty.Hard: return HardWreckKmh;
                case Difficulty.Extreme: return ExtremeWreckKmh;
                default: return NormalWreckKmh;
            }
        }

        /// <summary>Degrees off a fence's line at which a board at this speed wrecks on it; 90 when no angle does.</summary>
        public static float WreckAngle(Difficulty difficulty, float kmh)
        {
            float limit = WreckKmh(difficulty);
            return kmh <= limit ? 90f : (float)(Math.Asin(limit / kmh) * 180.0 / Math.PI);
        }

        /// <summary>
        /// What comes of a contact. vx, vz: the rider's velocity across the ground (m/s). kmh: the board's
        /// speed. nx, ny, nz: the contact's normal toward the rider. ax, az: the fence's line in plan (any
        /// length, either way). offX, offZ: from the box's middle to the rider. canWreck: false while the
        /// rider flashes after a fall, or when Easy forgives a trick. bike: on a snow bike.
        /// </summary>
        public static FenceMeeting Meet(Difficulty difficulty, bool canWreck, bool bike, float vx, float vz, float kmh,
            float nx, float ny, float nz, float ax, float az, float offX, float offZ)
        {
            var meeting = new FenceMeeting { Hit = FenceHit.Slide, SpeedKmh = kmh };
            float aLength = (float)Math.Sqrt(ax * ax + az * az);
            if (!(aLength > 1e-4f)) return meeting;
            ax /= aLength;
            az /= aLength;

            // Along the fence the way the rider is going; dead across it, downhill
            float along = vx * ax + vz * az;
            if (Math.Abs(along) < 0.05f ? az < 0f : along < 0f)
            {
                ax = -ax;
                az = -az;
            }

            // Square to it, to the side the rider's body is on
            float sx = az, sz = -ax;
            float side = offX * sx + offZ * sz;
            if (side < 0f)
            {
                sx = -sx;
                sz = -sz;
            }

            if (ny > TopUp)
            {
                float crossing = vx * sx + vz * sz;
                if (crossing < 0f)
                {
                    // Already on the way over to the other side
                    sx = -sx;
                    sz = -sz;
                }
                meeting.Hit = FenceHit.Clip;
                meeting.AwayX = sx;
                meeting.AwayZ = sz;
                meeting.Push = ClipAcross;
                meeting.SpeedKmh = Math.Max(kmh - ClipCostKmh, Math.Min(kmh, WallRules.KeepKmh));
                return meeting;
            }

            float into = WallRules.Into(vx, vz, nx, nz) * 3.6f;
            meeting.IntoKmh = into;
            if (canWreck && into > WreckKmh(difficulty))
            {
                meeting.Hit = FenceHit.Wreck;
                return meeting;
            }

            float nLength = (float)Math.Sqrt(nx * nx + nz * nz);
            bool end = nLength > 1e-4f && Math.Abs(nx * ax + nz * az) / nLength > EndOn;
            meeting.AwayX = sx;
            meeting.AwayZ = sz;
            if (into < SlideKmh) return meeting;

            meeting.Hit = FenceHit.Bounce;
            float speed = (float)Math.Sqrt(vx * vx + vz * vz) * 3.6f;
            float incidence = speed > 1e-3f ? (float)(Math.Asin(Math.Min(1f, into / speed)) * 180.0 / Math.PI) : 0f;
            float turned = end ? EndOut : Math.Max(OutLeast, Math.Min(OutMost, OutShare * incidence));
            double r = turned * Math.PI / 180.0;
            float cos = (float)Math.Cos(r), sin = (float)Math.Sin(r);
            float hx = ax * cos + sx * sin, hz = az * cos + sz * sin;
            float heading = (float)(Math.Atan2(hx, hz) * 180.0 / Math.PI);
            meeting.Heading = Math.Max(-WallRules.MaxHeading, Math.Min(WallRules.MaxHeading, heading));
            meeting.Push = Math.Max(PushLeast, Math.Min(PushMost, PushShare * into / 3.6f)) * (bike ? BikePush : 1f);
            meeting.SpeedKmh = WallRules.SpeedAfter(kmh, into);
            return meeting;
        }

        /// <summary>
        /// The flat velocity of a rider in the air off a fence: the share into it turned round, at AirShare of
        /// it and at least AirLeast. nx, nz: away from the fence, one long.
        /// </summary>
        public static void AirBounce(ref float vx, ref float vz, float nx, float nz)
        {
            float outward = vx * nx + vz * nz;
            if (outward >= AirLeast) return;
            float want = Math.Max(AirLeast, -outward * AirShare);
            vx += nx * (want - outward);
            vz += nz * (want - outward);
        }

        /// <summary>
        /// True when a hop met the side of a fence a moment early but will still rise over it: the rider is
        /// let up the side and over, not thrown back. feetUnderTop: metres from the feet up to the top.
        /// rise: m/s up, against the fence's own fall along the way ridden. gravity: m/s2.
        /// </summary>
        public static bool RisesPast(float feetUnderTop, float rise, float gravity)
        {
            if (!(rise > 0f) || !(gravity > 0f)) return false;
            return rise * rise / (2f * gravity) >= feetUnderTop + RisesOver;
        }

        /// <summary>The push left (0-1) this long after a bounce: it dies away evenly over PushSeconds.</summary>
        public static float PushLeft(float seconds)
        {
            if (!(seconds > 0f)) return 1f;
            return seconds >= PushSeconds ? 0f : 1f - seconds / PushSeconds;
        }
    }
}
