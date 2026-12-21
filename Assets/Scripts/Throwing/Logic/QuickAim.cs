using System;

namespace Shredsquatch.Throwing
{
    /// <summary>
    /// Where a quick throw (thrown without holding aim) goes: along the way the rider travels across
    /// the snow, or the way the view looks when the rider has turned it well away from that line;
    /// onto the snow a little way out (further the faster the rider goes); or onto a target near that
    /// line (the cone). Also where a throw starts in first person so the ball is seen leaving.
    /// Engine-free: metres, metres a second, degrees, +Y up, the world's axes.
    /// </summary>
    public static class QuickAim
    {
        /// <summary>Slower than this across the ground (m/s), the rider's facing sets the travel line, not its motion (as the chase view's MinChaseSpeed).</summary>
        public const float MinTravelSpeed = 3f;

        /// <summary>
        /// A look turned this far (degrees, either way) from straight ahead is a deliberate look away:
        /// the quick throw follows it. At 60 degrees the travel line is off a 16:9 screen (half the view
        /// across is 54-57 degrees from 0 to 180 km/h), off a 4:3 one (46-50) and well off a phone held
        /// upright (25-29).
        /// </summary>
        public const float LookAwayDegrees = 60f;

        /// <summary>The view's forward must keep at least this much across the ground (within about 75 degrees of level) to give a direction; else the travel line turned by the look stands in.</summary>
        public const float MinViewAcross = 0.25f;

        /// <summary>The mark: MarkBase metres out at rest, MarkPerSpeed metres more for each m/s along the line, between MarkMin and MarkMax.</summary>
        public const float MarkBase = 26f;
        public const float MarkPerSpeed = 0.3f;     // metres per (m/s)
        public const float MarkMin = 18f;
        public const float MarkMax = 38f;

        /// <summary>A snowball's mark is its own radius over the snow: it comes down on it there.</summary>
        public const float MarkAboveSnow = ThrowTuning.SnowballRadius;

        /// <summary>Pellets fly flat along the snow at chest height: twice as far out, a metre over it.</summary>
        public const float PelletMarkScale = 2f;
        public const float PelletAboveSnow = 1f;

        /// <summary>The mark rises at most this much (metres per metre out) above the rider's feet, and drops at most MarkMaxDrop below them.</summary>
        public const float MarkMaxRise = 0.35f;
        public const float MarkMaxDrop = 0.6f;

        /// <summary>Where no mark within those bounds can be reached, it is brought in by this share, at most MarkTries times in all.</summary>
        public const float MarkShorten = 0.8f;
        public const int MarkTries = 4;

        /// <summary>
        /// The arc onto the mark is checked over the snow every MarkClearStep metres across the ground
        /// (further apart on a long throw: at most MarkClearSamples looks) up to MarkClearShort metres
        /// short of the mark (on even snow the last metres of any arc are this close to it); where it
        /// would not clear, the mark is lifted by halving MarkRaiseHalvings times.
        /// </summary>
        public const float MarkClearStep = 1f;
        public const int MarkClearSamples = 40;
        public const float MarkClearShort = 3f;
        public const int MarkRaiseHalvings = 8;

        /// <summary>The cone: ConeDegrees either side of the line, no narrower than ConeNearWidth and no wider than ConeMaxWidth metres either side.</summary>
        public const float ConeDegrees = 10f;
        public const float ConeNearWidth = 1.5f;
        public const float ConeMaxWidth = 8f;

        /// <summary>How far along the line the cone reaches: ConeMinRange to ConeRange metres; the Sasquatch is looked for out to SasquatchConeRange.</summary>
        public const float ConeMinRange = 2f;
        public const float ConeRange = 70f;
        public const float SasquatchConeRange = 120f;

        /// <summary>Above or below the line: within ConeVerticalDegrees, no less than ConeNearHeight and no more than ConeMaxHeight metres.</summary>
        public const float ConeVerticalDegrees = 20f;
        public const float ConeNearHeight = 3f;
        public const float ConeMaxHeight = 15f;

        /// <summary>Two targets this close in angle (degrees) off the line are as near it as each other: the nearer one is taken.</summary>
        public const float ConeTieDegrees = 0.5f;

        /// <summary>In first person a throw starts at least this far ahead of the eye along its way, at most this far to either side of it and this far below it (metres).</summary>
        public const float FirstPersonAhead = 0.6f;
        public const float FirstPersonMaxSide = 0.3f;
        public const float FirstPersonMaxDrop = 0.4f;

        /// <summary>Which targets the cone takes first: the lower the sooner.</summary>
        public enum Rank
        {
            Sasquatch = 0,   // the chaser: the "look back and hit it" hint depends on it
            Target = 1,      // anything else that can be hit, nearest the line first
            JustHit = 2      // landed on a moment ago (or the Sasquatch already dazed): taken last
        }

        private const float Deg = 180f / MathF.PI;

        /// <summary>
        /// The way the rider travels across the snow, flat and unit length: its velocity across the
        /// ground when faster than MinTravelSpeed, else the way it faces, else +Z. A spin turns the
        /// facing, not the velocity, so at riding speed it does not turn this.
        /// </summary>
        public static Float3 TravelHeading(Float3 velocity, Float3 facing)
        {
            float flat = velocity.FlatLength;
            if (flat > MinTravelSpeed && !float.IsInfinity(flat)) return new Float3(velocity.X / flat, 0f, velocity.Z / flat);
            float across = facing.FlatLength;
            if (across > 1e-4f && !float.IsInfinity(across)) return new Float3(facing.X / across, 0f, facing.Z / across);
            return new Float3(0f, 0f, 1f);
        }

        /// <summary>An angle in degrees brought into (-180, 180]; 0 for NaN or infinity.</summary>
        public static float Wrap(float degrees)
        {
            if (float.IsNaN(degrees) || float.IsInfinity(degrees)) return 0f;
            float d = degrees % 360f;
            if (d > 180f) d -= 360f;
            else if (d <= -180f) d += 360f;
            return d;
        }

        /// <summary>True when a look turned lookYaw degrees from straight ahead is turned well away (LookAwayDegrees or more, either way).</summary>
        public static bool LooksAway(float lookYaw) => MathF.Abs(Wrap(lookYaw)) >= LookAwayDegrees;

        /// <summary>A flat heading turned yawDegrees to the right (clockwise seen from above, as Unity's yaw).</summary>
        public static Float3 Turned(Float3 heading, float yawDegrees)
        {
            float r = yawDegrees / Deg;
            float c = MathF.Cos(r), s = MathF.Sin(r);
            return new Float3(heading.X * c + heading.Z * s, 0f, -heading.X * s + heading.Z * c);
        }

        /// <summary>
        /// The quick throw's line across the ground: the travel line, unless the look is turned well
        /// away; then the view's own forward across the ground (viewForward as the camera is drawn
        /// this frame, viewUp the y of its up), or, with the view upside down or looking almost
        /// straight up or down (mid-flip), the travel line turned by the look.
        /// </summary>
        public static Float3 Heading(Float3 travel, float lookYaw, Float3 viewForward, float viewUp)
        {
            if (!LooksAway(lookYaw)) return travel;
            float across = viewForward.FlatLength;
            if (across >= MinViewAcross && viewUp > 0f && !float.IsInfinity(across))
                return new Float3(viewForward.X / across, 0f, viewForward.Z / across);
            return Turned(travel, Wrap(lookYaw));
        }

        /// <summary>How far out the mark is (metres across the ground) for a rider moving speedAlong m/s along the line (negative when the line points back); twice that for pellets.</summary>
        public static float MarkDistance(float speedAlong, bool pellets)
        {
            float along = float.IsNaN(speedAlong) || float.IsInfinity(speedAlong) ? 0f : speedAlong;
            float d = Math.Clamp(MarkBase + MarkPerSpeed * along, MarkMin, MarkMax);
            return pellets ? d * PelletMarkScale : d;
        }

        /// <summary>
        /// The mark for a throw of this strength (0 the lightest pull of the right trigger, 1 full):
        /// MarkDistance brought in by the throw's speed share (ThrowTuning.SpeedShare), so a light
        /// pull lobs short. At strength 1 it is MarkDistance exactly.
        /// </summary>
        public static float MarkDistance(float speedAlong, bool pellets, float strength)
        {
            return MarkDistance(speedAlong, pellets) * ThrowTuning.SpeedShare(strength);
        }

        /// <summary>
        /// Where a first-person throw starts: the hand, moved forward along heading until it is at
        /// least FirstPersonAhead in front of the eye, in to at most FirstPersonMaxSide either side
        /// of it, and up to no more than FirstPersonMaxDrop below it. So the ball is on screen in
        /// the frame it leaves (34 degrees below the middle at most) instead of behind the view.
        /// The hand unchanged when heading has no direction across the ground.
        /// </summary>
        public static Float3 FirstPersonOrigin(Float3 hand, Float3 eye, Float3 heading)
        {
            float across = heading.FlatLength;
            if (!(across > 1e-4f) || float.IsInfinity(across)) return hand;
            float hx = heading.X / across, hz = heading.Z / across;
            float ox = hand.X - eye.X, oz = hand.Z - eye.Z;
            float ahead = MathF.Max(ox * hx + oz * hz, FirstPersonAhead);
            float side = Math.Clamp(ox * hz - oz * hx, -FirstPersonMaxSide, FirstPersonMaxSide);   // + is to the right
            float y = MathF.Max(hand.Y, eye.Y - FirstPersonMaxDrop);
            return new Float3(eye.X + hx * ahead + hz * side, y, eye.Z + hz * ahead - hx * side);
        }

        /// <summary>The rise per metre across the ground from origin to mark (the line the cone is built round); 0.1 m across at least.</summary>
        public static float LineRise(Float3 origin, Float3 mark)
        {
            float across = new Float3(mark.X - origin.X, 0f, mark.Z - origin.Z).FlatLength;
            return (mark.Y - origin.Y) / MathF.Max(across, 0.1f);
        }

        /// <summary>
        /// Whether the lowest arc from origin onto mark (Ballistics.SolveLaunch, standing target)
        /// stays clearance over the snow every MarkClearStep of its way across the ground, up to
        /// MarkClearShort short of the mark. False also where the mark cannot be reached. True where
        /// there is no snow to look at.
        /// </summary>
        public static bool ArcClears(Float3 origin, Float3 mark, Float3 carry, float speed, float gravity,
            Ballistics.SnowHeight snow, float clearance)
        {
            if (!Ballistics.SolveLaunch(origin, mark, Float3.Zero, speed, gravity, carry, out Float3 v)) return false;
            if (snow == null) return true;
            float across = new Float3(mark.X - origin.X, 0f, mark.Z - origin.Z).FlatLength;
            float flatSpeed = v.FlatLength;
            if (!(flatSpeed > 1e-3f)) return true;
            float last = across - MarkClearShort;
            float step = MathF.Max(MarkClearStep, last / MarkClearSamples);
            float g = gravity > 0f ? gravity : 0f;
            for (float d = step; d <= last; d += step)
            {
                float t = d / flatSpeed;
                float y = origin.Y + v.Y * t - 0.5f * g * t * t;
                if (snow(origin.X + v.X * t, origin.Z + v.Z * t, out float s) && !float.IsNaN(s) && !float.IsInfinity(s)
                    && y < s + clearance)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// The quick throw's mark: distance metres from feet along heading, aboveSnow over the snow
        /// there (or over the feet's height where there is no snow to be found), held between
        /// MarkMaxDrop and MarkMaxRise per metre of the feet. Lifted just enough for the arc to
        /// clear what lies between (a lip, a brow, a mogul's crest: ArcClears with the throw's radius
        /// and Ballistics.SnowClearanceMargin); where even the highest mark allowed does not clear
        /// (a wall, a ridge) it is thrown at the snow there if it can get there, else brought in by
        /// MarkShorten and tried again, MarkTries times in all (the last try is returned as it is).
        /// </summary>
        public static Float3 Mark(Float3 origin, Float3 feet, Float3 heading, float distance, float aboveSnow,
            float radius, Ballistics.SnowHeight snow, float speed, float gravity, Float3 carry)
        {
            float clearance = (radius > 0f ? radius : 0f) + Ballistics.SnowClearanceMargin;
            Float3 mark = default;
            for (int attempt = 0; attempt < MarkTries; attempt++)
            {
                float x = feet.X + heading.X * distance;
                float z = feet.Z + heading.Z * distance;
                float y = feet.Y + aboveSnow;
                if (snow != null && snow(x, z, out float h) && !float.IsNaN(h) && !float.IsInfinity(h)) y = h + aboveSnow;
                float lowest = feet.Y + aboveSnow - MarkMaxDrop * distance;
                float highest = feet.Y + aboveSnow + MarkMaxRise * distance;
                y = Math.Clamp(y, lowest, highest);
                mark = new Float3(x, y, z);

                if (ArcClears(origin, mark, carry, speed, gravity, snow, clearance)) return mark;

                var top = new Float3(x, highest, z);
                if (ArcClears(origin, top, carry, speed, gravity, snow, clearance))
                {
                    // Lifted just enough to carry over whatever lies between (a brow, a lip, a mogul)
                    float under = y, over = highest;
                    for (int i = 0; i < MarkRaiseHalvings; i++)
                    {
                        float middle = 0.5f * (under + over);
                        if (ArcClears(origin, new Float3(x, middle, z), carry, speed, gravity, snow, clearance)) over = middle;
                        else under = middle;
                    }
                    return new Float3(x, over, z);
                }

                // Nothing within reason clears it (a wall, a ridge): thrown at the snow there, if it can get there
                if (Ballistics.SolveLaunch(origin, mark, Float3.Zero, speed, gravity, carry, out _)) return mark;
                distance *= MarkShorten;
            }
            return mark;
        }

        /// <summary>
        /// Whether point lies in the cone along a line from origin across the ground along heading
        /// (unit, flat), rising lineRise per metre: ConeMinRange to range metres along it, within
        /// the cone's width either side and its height above or below the line there. angle is
        /// how far off the line it is across the ground (degrees), along how far along it (metres).
        /// </summary>
        public static bool InCone(Float3 origin, Float3 heading, float lineRise, Float3 point, float range,
            out float angle, out float along)
        {
            angle = 180f;
            float dx = point.X - origin.X, dz = point.Z - origin.Z;
            along = dx * heading.X + dz * heading.Z;
            if (!(along >= ConeMinRange) || along > range) return false;
            float lateral = MathF.Abs(dx * heading.Z - dz * heading.X);
            float width = Math.Clamp(along * MathF.Tan(ConeDegrees / Deg), ConeNearWidth, ConeMaxWidth);
            if (lateral > width) return false;
            float rise = float.IsNaN(lineRise) || float.IsInfinity(lineRise) ? 0f : lineRise;
            float off = point.Y - (origin.Y + rise * along);
            float height = Math.Clamp(along * MathF.Tan(ConeVerticalDegrees / Deg), ConeNearHeight, ConeMaxHeight);
            if (MathF.Abs(off) > height) return false;
            angle = MathF.Atan2(lateral, along) * Deg;
            return true;
        }

        /// <summary>True when candidate a should be taken before b: the lower rank; then the one nearer the line (by more than ConeTieDegrees); then the nearer one.</summary>
        public static bool Prefer(Rank rankA, float angleA, float alongA, Rank rankB, float angleB, float alongB)
        {
            if (rankA != rankB) return rankA < rankB;
            if (MathF.Abs(angleA - angleB) > ConeTieDegrees) return angleA < angleB;
            return alongA < alongB;
        }
    }
}
