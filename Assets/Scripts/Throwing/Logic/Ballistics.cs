using System;

namespace Shredsquatch.Throwing
{
    /// <summary>
    /// Where a throw goes under gravity, and how to launch one so it lands where the rider aimed.
    /// Gravity is a strength in m/s² pulling down -Y. Everything here is exact for constant gravity,
    /// so a throw stepped frame by frame follows the arc it was solved on, whatever the frame rate.
    /// </summary>
    public static class Ballistics
    {
        /// <summary>The launch angle that carries furthest over level ground (radians).</summary>
        public const float MaxRangeAngle = MathF.PI / 4f;

        // The first moment a throw could arrive is found by stepping through the flight in small
        // slices and then halving the slice it falls in
        private const float ScanStep = 0.02f;
        private const int ScanSteps = 600;          // 12 s: longer than any throw stays in the air
        private const int RefineSteps = 30;

        // The steepest snow RidingVelocity follows: a normal at least this far up (about 78 degrees)
        private const float SteepestNormalY = 0.2f;

        /// <summary>
        /// LeadOverSnow follows the snow only for a point no more than this far above the snow
        /// under it (the top of the tallest thing that runs on the snow, the Sasquatch) and no
        /// more than SnowFollowBelow under it (the snow as drawn and as found differ a little).
        /// </summary>
        public const float SnowFollowHeight = 4f;
        public const float SnowFollowBelow = 0.5f;

        /// <summary>
        /// LeadOverSnow looks at the snow every this many metres along a running target's way to
        /// where the throw will meet it, at most SnowFollowMaxSteps times (further apart on a
        /// longer way).
        /// </summary>
        public const float SnowFollowStep = 2f;
        public const int SnowFollowMaxSteps = 64;

        /// <summary>
        /// The most the snow's grade (its rise per metre) may change from one SnowFollowStep to
        /// the next along a target's way for LeadOverSnow to follow it there. The terrain's rollers
        /// change it by under a tenth of that and a drop's knuckle and landing by under half, so on
        /// the mountain the way is always followed; a sharper break would be a ledge, which a runner
        /// leaves the snow at, so there it is led along its line instead.
        /// </summary>
        public const float SnowFollowBreak = 0.5f;

        /// <summary>How many times LeadOverSnow solves the throw again for the lead it has found.</summary>
        public const int SnowFollowPasses = 3;

        /// <summary>
        /// How far above the snow LeadOverSnow keeps a throw's middle on its way: its radius and
        /// SnowClearanceMargin more (SnowClearance, for a snowball), looked at every
        /// SnowClearanceStep of the way across the ground (at most SnowClearanceMaxSteps times) up
        /// to a metre short of the target, which stands on the snow there.
        /// </summary>
        public const float SnowClearanceMargin = 0.08f;
        public const float SnowClearance = ThrowTuning.SnowballRadius + SnowClearanceMargin;
        public const float SnowClearanceStep = 0.5f;
        public const int SnowClearanceMaxSteps = 160;

        // How many times LeadOverSnow halves the way back toward a target's line to find the lead
        // whose throw just clears the snow
        private const int ClearanceHalvings = 12;

        // Something that goes like a board finds the slope under it from the snow this far either
        // side of it, as the wildlife does (WildlifeDirector.TryGetGround); where a slope leaves less
        // than MinBoardShare of its speed across the ground, it is not followed
        private const float BoardSlopeStep = 1.5f;
        private const float MinBoardShare = 0.1f;

        /// <summary>The height of the snow at (x, z); false where there is none to be found.</summary>
        public delegate bool SnowHeight(float x, float z, out float height);

        /// <summary>How far a throw at this speed carries over level ground at best (at 45 degrees).</summary>
        public static float MaxRange(float speed, float gravity)
        {
            if (gravity <= 0f) return float.PositiveInfinity;
            return speed * speed / gravity;
        }

        /// <summary>
        /// The low launch angle (radians above the horizontal) that carries a throw distance metres
        /// across and rise metres up at speed. False when it cannot get there; the angle is then the
        /// 45-degree throw that carries furthest.
        /// </summary>
        public static bool SolveAngle(float distance, float rise, float speed, float gravity, out float angle)
        {
            angle = MaxRangeAngle;
            if (!(speed > 0f) || float.IsNaN(distance) || float.IsNaN(rise)) return false;

            if (gravity <= 0f)
            {
                // Nothing pulls it down: straight at it
                angle = MathF.Atan2(rise, MathF.Max(distance, 0f));
                return true;
            }

            if (distance < 1e-4f)
            {
                // Straight up (if it can climb that high) or straight down
                if (rise > 0f)
                {
                    if (speed * speed < 2f * gravity * rise) return false;
                    angle = MathF.PI / 2f;
                    return true;
                }
                angle = -MathF.PI / 2f;
                return true;
            }

            float v2 = speed * speed;
            float discriminant = v2 * v2 - gravity * (gravity * distance * distance + 2f * rise * v2);
            if (discriminant < 0f) return false;

            angle = MathF.Atan((v2 - MathF.Sqrt(discriminant)) / (gravity * distance));
            return true;
        }

        /// <summary>
        /// The velocity to launch a throw with so that it lands on target, by the lowest arc that
        /// gets there. speed is how hard the rider throws; carry is the velocity the throw keeps
        /// from the moving rider, added on top (it cannot help it); targetVelocity is how the target
        /// moves while the throw is on its way (zero for something standing still). False when the
        /// target is out of reach: the throw then goes at 45 degrees towards it, as far as it can.
        /// Scripted throws (ProjectileThrower.ThrowAt) and quick throws onto their mark use this; an
        /// aimed throw uses SolveAimed, which goes along the aim line rather than at 45 degrees when
        /// it cannot reach.
        /// </summary>
        public static bool SolveLaunch(Float3 origin, Float3 target, Float3 targetVelocity, float speed, float gravity,
            Float3 carry, out Float3 velocity)
        {
            velocity = carry;
            Float3 offset = target - origin;
            Float3 drift = targetVelocity - carry;   // how the target moves as the throw sees it
            if (!(speed > 0f) || !IsFinite(offset) || !IsFinite(drift)) return false;

            float g = gravity > 0f ? gravity : 0f;
            if (FirstArrival(offset, drift, speed, g, out float time))
            {
                // Thrown at where the target will be, lifted by as much as it falls on the way
                float inverse = 1f / time;
                velocity = new Float3(
                    (offset.X + drift.X * time) * inverse,
                    (offset.Y + drift.Y * time + 0.5f * g * time * time) * inverse,
                    (offset.Z + drift.Z * time) * inverse) + carry;
                return true;
            }

            // Out of reach: the throw that carries furthest, towards where the target is now
            float distance = offset.FlatLength;
            SolveAngle(distance, offset.Y, speed, g, out float angle);
            Float3 heading = distance > 1e-4f ? new Float3(offset.X / distance, 0f, offset.Z / distance) : Float3.Zero;
            velocity = heading * (speed * MathF.Cos(angle)) + new Float3(0f, speed * MathF.Sin(angle), 0f) + carry;
            return false;
        }

        /// <summary>
        /// A throw launched straight along direction at full strength (speed m/s), keeping carry on
        /// top: the aimed throw into empty sky, which goes where the middle of the screen points and
        /// falls away under gravity from there. Only carry when direction has no length or speed
        /// none (nothing to throw along).
        /// </summary>
        public static Float3 LaunchAlong(Float3 direction, float speed, Float3 carry)
        {
            float length = direction.Length;
            if (!(length > 1e-5f) || float.IsInfinity(length) || !(speed > 0f) || float.IsInfinity(speed)) return carry;
            return direction * (speed / length) + carry;
        }

        /// <summary>
        /// An aimed throw at a point the view met: the lowest arc onto it (SolveLaunch, leading
        /// targetVelocity) when it is in reach; when it is not, straight along the line to it
        /// (LaunchAlong), not the 45 degree lob. False when it was out of reach.
        /// </summary>
        public static bool SolveAimed(Float3 origin, Float3 target, Float3 targetVelocity, float speed, float gravity,
            Float3 carry, out Float3 velocity)
        {
            if (SolveLaunch(origin, target, targetVelocity, speed, gravity, carry, out velocity)) return true;
            velocity = LaunchAlong(target - origin, speed, carry);
            return false;
        }

        /// <summary>
        /// How fast something riding over the snow moves, for a throw to lead it: speed metres a
        /// second across the ground along heading (only its direction across the ground counts),
        /// and down or up the slope under it, whose normal is normal, as it goes. Zero when it
        /// has no speed or no direction across the ground.
        /// </summary>
        public static Float3 RidingVelocity(Float3 heading, float speed, Float3 normal)
        {
            float flat = heading.FlatLength;
            if (!(speed > 0f) || !(flat > 1e-5f) || float.IsInfinity(speed) || float.IsInfinity(flat)) return Float3.Zero;

            float x = heading.X / flat * speed;
            float z = heading.Z / flat * speed;

            // Along the snow, never into it or off it; a wall-steep or broken normal is held to
            // a steep slope rather than sending the lead off the scale
            float y = 0f;
            if (IsFinite(normal) && normal.Length > 1e-5f)
            {
                float up = MathF.Max(normal.Y, SteepestNormalY * normal.Length);
                y = -(normal.X * x + normal.Z * z) / up;
            }
            return new Float3(x, y, z);
        }

        /// <summary>
        /// The lead for a target running on the snow (an animal, a rider, the Sasquatch). Over the
        /// time a throw takes to reach it, such a target rises and dips with the snow rather than
        /// going on along the line it is on now: over a roller, where the slope steepens or where
        /// it runs out, it is metres off that line by the time the throw gets there, and a throw
        /// led along the line passes over its back or in under it. So its way across the ground
        /// stays lead's, and its rise or fall is the snow's, from under the target point now to
        /// under where it will be when the throw gets there, keeping the point as high above the
        /// snow as it is now. The throw is solved again for the lead found, SnowFollowPasses times
        /// (it settles at once). This is for something that keeps its pace across the ground (a
        /// rider, an elk, a fox); the overload below also leads one that goes like a board.
        ///
        /// Running at the brow of a steeper slope (a drop's knuckle, a break in the slope), it may
        /// be out of sight of the hand by the time the throw gets there, and the throw to where it
        /// will be would go into the snow on its way. It is then led back toward its line only as
        /// far as it takes for the throw to clear the snow by SnowClearance (a snowball's; the
        /// overload below takes the throw's radius): just over the brow, which meets it if it has
        /// not dropped too far past the brow and passes over it if it has, rather than burying the
        /// throw in the snow in front of the rider. (Where a throw along its line would go into the
        /// snow too, it is led to where it will be all the same.)
        ///
        /// lead comes back as it is for a target that is not on the snow now (more than
        /// SnowFollowHeight above it or SnowFollowBelow under it), one standing still, one out of
        /// reach (now or once led), and where its way cannot be followed: no snow found along it,
        /// or a break in the snow (SnowFollowBreak) where it would leave it.
        /// </summary>
        public static Float3 LeadOverSnow(Float3 origin, Float3 target, Float3 lead, float speed, float gravity,
            Float3 carry, SnowHeight snow)
        {
            return LeadOverSnow(origin, target, target, lead, speed, gravity, carry, snow, false);
        }

        /// <summary>
        /// LeadOverSnow for a target point on something whose middle is at middle: the way over
        /// the snow that is followed is the middle's (the point lead was measured at), and the
        /// target point goes along with it, so a throw at the back of an animal is led as the
        /// animal goes rather than as a point a metre behind it would.
        ///
        /// likeABoard is for something that goes as a board does (the bear, which BearPath.OnSnow
        /// lays onto the snow as a board is): it keeps its speed along the snow and its heading,
        /// and the slope under it takes a share of that speed and turns its way across the ground,
        /// the more the steeper it is. So it crosses the ground more slowly down a steep pitch than
        /// on the flat, and at an angle across a slope its way bends where the slope changes. It is
        /// followed so: its heading is the one the slope under the middle turns onto lead's way
        /// across the ground, its speed along the snow is lead's pace over the share that slope
        /// leaves it, and each SnowFollowStep of its way (or further apart, on a long way) goes as
        /// the slope halfway along the step lays that heading onto the snow. Left false, it keeps
        /// lead's way and pace across the ground. Going like a board, lead also comes back as it is
        /// where a slope leaves it almost no way across the ground (a wall).
        ///
        /// radius is the throw's (a snowball's unless given): over a brow, it is kept that and
        /// SnowClearanceMargin above the snow, so a pellet goes as close over it as it can.
        /// </summary>
        public static Float3 LeadOverSnow(Float3 origin, Float3 target, Float3 middle, Float3 lead, float speed,
            float gravity, Float3 carry, SnowHeight snow, bool likeABoard, float radius = ThrowTuning.SnowballRadius)
        {
            if (snow == null || !IsFinite(origin) || !IsFinite(target) || !IsFinite(middle) || !IsFinite(lead)
                || !IsFinite(carry)) return lead;
            if (!(lead.FlatLength > 0.1f)) return lead;
            if (!SnowAt(snow, middle.X, middle.Z, out float here)) return lead;

            float above = middle.Y - here;
            if (above > SnowFollowHeight || above < -SnowFollowBelow) return lead;

            float g = gravity > 0f ? gravity : 0f;
            Float3 offset = target - origin;
            Float3 followed = lead;
            for (int pass = 0; pass < SnowFollowPasses; pass++)
            {
                if (!FirstArrival(offset, followed - carry, speed, g, out float time) || !(time > 1e-3f)) return lead;

                if (likeABoard)
                {
                    if (!BoardAhead(middle, lead, time, here, snow, out float x, out float z, out float there)) return lead;
                    followed = new Float3((x - middle.X) / time, (there - here) / time, (z - middle.Z) / time);
                }
                else
                {
                    if (!SnowAhead(middle, lead, time, here, snow, out float there)) return lead;
                    followed = new Float3(lead.X, (there - here) / time, lead.Z);
                }
            }

            // Still in reach, led as found
            if (!FirstArrival(offset, followed - carry, speed, g, out float meet) || !(meet > 1e-3f)) return lead;

            // Over the brow of a steeper slope: back toward its line as far as clears the snow
            float clearance = (radius > 0f ? radius : 0f) + SnowClearanceMargin;
            if (ClearsTheSnow(origin, offset, followed, carry, speed, g, snow, clearance)) return followed;
            if (!ClearsTheSnow(origin, offset, lead, carry, speed, g, snow, clearance)) return followed;

            float stillUnder = 0f, clear = 1f;
            for (int i = 0; i < ClearanceHalvings; i++)
            {
                float back = 0.5f * (stillUnder + clear);
                if (ClearsTheSnow(origin, offset, followed + (lead - followed) * back, carry, speed, g, snow, clearance)) clear = back;
                else stillUnder = back;
            }
            return followed + (lead - followed) * clear;
        }

        // Whether the throw led by lead (from origin, at speed, with the hand's carry, at a target
        // offset from it) stays clearance above the snow, where there is snow to be found, every
        // SnowClearanceStep of its way across the ground up to a metre short of the target: false
        // also where it cannot reach it
        private static bool ClearsTheSnow(Float3 origin, Float3 offset, Float3 lead, Float3 carry, float speed,
            float gravity, SnowHeight snow, float clearance)
        {
            Float3 drift = lead - carry;
            if (!FirstArrival(offset, drift, speed, gravity, out float time) || !(time > 1e-3f)) return false;

            float inverse = 1f / time;
            Float3 launch = new Float3(
                (offset.X + drift.X * time) * inverse,
                (offset.Y + drift.Y * time + 0.5f * gravity * time * time) * inverse,
                (offset.Z + drift.Z * time) * inverse) + carry;

            int steps = (int)MathF.Ceiling(launch.FlatLength * time / SnowClearanceStep);
            if (steps > SnowClearanceMaxSteps) steps = SnowClearanceMaxSteps;
            float shortOf = 1f / MathF.Max(launch.Length, 1e-3f);   // the time its last metre takes
            for (int i = 1; i < steps; i++)
            {
                float t = time * i / steps;
                if (time - t < shortOf) break;

                float y = origin.Y + launch.Y * t - 0.5f * gravity * t * t;
                if (SnowAt(snow, origin.X + launch.X * t, origin.Z + launch.Z * t, out float height)
                    && y < height + clearance)
                {
                    return false;
                }
            }

            return true;
        }

        // The snow under where something running across the ground at lead from start will be
        // after time, looked at every SnowFollowStep of the way there: false where some of it is
        // not found, or where its grade breaks from one step to the next by more than SnowFollowBreak
        private static bool SnowAhead(Float3 start, Float3 lead, float time, float here, SnowHeight snow, out float there)
        {
            there = here;
            float distance = lead.FlatLength * time;
            int steps = (int)MathF.Ceiling(distance / SnowFollowStep);
            if (steps < 1) steps = 1;
            if (steps > SnowFollowMaxSteps) steps = SnowFollowMaxSteps;

            float length = distance / steps;
            float stepX = lead.X * time / steps;
            float stepZ = lead.Z * time / steps;
            float grade = 0f;
            for (int i = 1; i <= steps; i++)
            {
                if (!SnowAt(snow, start.X + stepX * i, start.Z + stepZ * i, out float height)) return false;

                float next = (height - there) / length;
                if (i > 1 && MathF.Abs(next - grade) > SnowFollowBreak) return false;
                grade = next;
                there = height;
            }

            return true;
        }

        // Where something going like a board from start will be after time, (x, z), and the snow
        // there. It holds its heading, the one the slope at start turns onto lead's way across the
        // ground (BearPath.OnSnow the other way round); its speed along the snow is lead's pace over
        // the share of it that slope leaves across the ground; and each step goes as BearPath.OnSnow
        // lays the heading onto the slope halfway along the step, taking as long as that speed and
        // that share make it. Where OnSnow also paces it by the slope (a board goes faster on steeper
        // snow), each step's pace follows OnSnow's there against its pace at start, which lead
        // already holds. False where some of the snow is not found, a slope leaves it almost no
        // way across the ground, or the grade breaks from one step to the next by more than
        // SnowFollowBreak
        private static bool BoardAhead(Float3 start, Float3 lead, float time, float here, SnowHeight snow,
            out float x, out float z, out float there)
        {
            x = start.X;
            z = start.Z;
            there = here;

            float pace = lead.FlatLength;
            float wayX = lead.X / pace;
            float wayZ = lead.Z / pace;
            if (!SlopeAt(snow, start.X, start.Z, out float nx, out float ny, out float nz)) return false;

            // The slope takes the heading's part into it off it (BearPath.OnSnow), which shortens
            // the way only along the fall line: put back what it took there. The share of the speed
            // that crosses the ground is then 1 / size
            float fall = (wayX * nx + wayZ * nz) / (ny * ny);
            float headingX = wayX + fall * nx;
            float headingZ = wayZ + fall * nz;
            float size = MathF.Sqrt(headingX * headingX + headingZ * headingZ);
            if (!(size * MinBoardShare <= 1f)) return false;
            headingX /= size;
            headingZ /= size;
            float heading = MathF.Atan2(headingX, headingZ);
            float paceAtStart = PaceOnSnow(heading, headingX, headingZ, nx, ny, nz);

            // As fast along the snow as it goes; it covers no more ground than that in the time
            float speed = pace * size;
            float length = MathF.Max(SnowFollowStep, speed * time / SnowFollowMaxSteps);
            float grade = 0f;
            float elapsed = 0f;
            for (int i = 0; i <= SnowFollowMaxSteps; i++)
            {
                // The slope halfway along the step (reached the way the last one went) lays the
                // heading onto the snow for all of it
                if (!SlopeAt(snow, x + wayX * length * 0.5f, z + wayZ * length * 0.5f, out nx, out ny, out nz)) return false;
                float into = headingX * nx + headingZ * nz;
                float acrossX = headingX - into * nx;
                float acrossZ = headingZ - into * nz;
                float share = MathF.Sqrt(acrossX * acrossX + acrossZ * acrossZ);
                if (!(share >= MinBoardShare)) return false;
                wayX = acrossX / share;
                wayZ = acrossZ / share;

                float stepX = wayX * length;
                float stepZ = wayZ * length;
                if (!SnowAt(snow, x + stepX, z + stepZ, out float height)) return false;

                float next = (height - there) / length;
                if (i > 0 && MathF.Abs(next - grade) > SnowFollowBreak) return false;

                float takes = length / (speed * share * PaceOnSnow(heading, headingX, headingZ, nx, ny, nz) / paceAtStart);
                if (elapsed + takes >= time)
                {
                    float part = (time - elapsed) / takes;
                    x += stepX * part;
                    z += stepZ * part;
                    return SnowAt(snow, x, z, out there);
                }

                grade = next;
                there = height;
                x += stepX;
                z += stepZ;
                elapsed += takes;
            }

            return false;
        }

        // How much faster than its bare share of the slope BearPath.OnSnow moves something heading
        // (unit headingX, headingZ; heading the same as an angle) on snow with this unit normal: 1 when
        // OnSnow only lays the heading onto the slope, more when it also raises the pace on steep snow
        private static float PaceOnSnow(float heading, float headingX, float headingZ, float nx, float ny, float nz)
        {
            float into = headingX * nx + headingZ * nz;
            float acrossX = headingX - into * nx;
            float acrossZ = headingZ - into * nz;
            float share = MathF.Sqrt(acrossX * acrossX + acrossZ * acrossZ);
            Shredsquatch.Wildlife.BearPath.OnSnow(heading, nx, ny, nz, out float dx, out float dz);
            float moved = MathF.Sqrt(dx * dx + dz * dz);
            return share > 1e-6f && moved > 1e-6f ? moved / share : 1f;
        }

        // The snow's unit normal at (x, z), from the snow BoardSlopeStep either side of it as the
        // wildlife finds it: false where some of that snow is not found
        private static bool SlopeAt(SnowHeight snow, float x, float z, out float nx, out float ny, out float nz)
        {
            nx = 0f;
            ny = 1f;
            nz = 0f;
            if (!SnowAt(snow, x + BoardSlopeStep, z, out float east) || !SnowAt(snow, x - BoardSlopeStep, z, out float west)
                || !SnowAt(snow, x, z + BoardSlopeStep, out float south) || !SnowAt(snow, x, z - BoardSlopeStep, out float north))
            {
                return false;
            }

            nx = west - east;
            ny = 2f * BoardSlopeStep;
            nz = north - south;
            float size = MathF.Sqrt(nx * nx + ny * ny + nz * nz);
            nx /= size;
            ny /= size;
            nz /= size;
            return true;
        }

        private static bool SnowAt(SnowHeight snow, float x, float z, out float height)
        {
            return snow(x, z, out height) && !float.IsNaN(height) && !float.IsInfinity(height);
        }

        /// <summary>Move a throw on by dt seconds under gravity.</summary>
        public static void Step(ref Float3 position, ref Float3 velocity, float gravity, float dt)
        {
            position = new Float3(
                position.X + velocity.X * dt,
                position.Y + velocity.Y * dt - 0.5f * gravity * dt * dt,
                position.Z + velocity.Z * dt);
            velocity = new Float3(velocity.X, velocity.Y - gravity * dt, velocity.Z);
        }

        /// <summary>
        /// The first time a throw at speed could meet the target: the smallest t with
        /// |offset + drift t + (0, g t²/2, 0)| no more than speed t.
        /// </summary>
        private static bool FirstArrival(Float3 offset, Float3 drift, float speed, float gravity, out float time)
        {
            time = 0f;
            if (Shortfall(offset, drift, speed, gravity, 0f) <= 1e-8f) return false;   // nowhere to go

            float before = 0f;
            for (int i = 1; i <= ScanSteps; i++)
            {
                float after = i * ScanStep;
                if (Shortfall(offset, drift, speed, gravity, after) > 0f)
                {
                    before = after;
                    continue;
                }

                for (int k = 0; k < RefineSteps; k++)
                {
                    float middle = 0.5f * (before + after);
                    if (Shortfall(offset, drift, speed, gravity, middle) > 0f) before = middle;
                    else after = middle;
                }

                time = after;
                return true;
            }

            return false;
        }

        // Positive while a throw at speed cannot yet have reached the target by time t
        private static float Shortfall(Float3 offset, Float3 drift, float speed, float gravity, float t)
        {
            float x = offset.X + drift.X * t;
            float y = offset.Y + drift.Y * t + 0.5f * gravity * t * t;
            float z = offset.Z + drift.Z * t;
            return x * x + y * y + z * z - speed * speed * t * t;
        }

        private static bool IsFinite(Float3 v)
        {
            return !float.IsNaN(v.X) && !float.IsNaN(v.Y) && !float.IsNaN(v.Z)
                && !float.IsInfinity(v.X) && !float.IsInfinity(v.Y) && !float.IsInfinity(v.Z);
        }
    }
}
