using System;
using Shredsquatch.Art;

namespace Shredsquatch.Wildlife
{
    /// <summary>One bird's way out of its tree, planned the moment its flock bursts.</summary>
    public struct BirdFlightPlan
    {
        /// <summary>Seconds after the burst before it leaves its perch (they go in a ripple, not all at once).</summary>
        public float Delay;

        /// <summary>The way it flies across the snow (unit, world x and z).</summary>
        public float HeadingX, HeadingZ;

        /// <summary>How fast it climbs as it leaves, metres a second straight up.</summary>
        public float Climb;

        /// <summary>How fast it flies once away, metres a second across the snow.</summary>
        public float Cruise;

        /// <summary>Wing beats a second once away.</summary>
        public float BeatHz;

        /// <summary>Seconds from one glide to the next, and how long a glide lasts.</summary>
        public float GlideEvery, GlideFor;

        /// <summary>How far it weaves to either side of its heading (metres), how slowly (seconds), from where.</summary>
        public float Weave, WeavePeriod, WeavePhase;
    }

    /// <summary>Where a bird is and how it holds itself at one moment of its flight.</summary>
    public struct BirdFlightPose
    {
        /// <summary>False: it has not left its perch yet (nothing else is filled in).</summary>
        public bool Flying;

        /// <summary>Metres from where it sat.</summary>
        public float X, Y, Z;

        /// <summary>The way it faces: radians about +Y from +Z.</summary>
        public float Yaw;

        /// <summary>Nose up, radians.</summary>
        public float Pitch;

        /// <summary>Roll, radians: + dips the right wing.</summary>
        public float Bank;

        /// <summary>Both wings, radians above level.</summary>
        public float Wing;
    }

    /// <summary>
    /// How a flushed bird flies: a burst of hard, fast wing beats nose-up as it leaves the tree,
    /// climbing 6-10 m/s, then easing into a steady flight away, a few metres a second higher
    /// and higher, beating more slowly with short glides on held wings, weaving a little. Every
    /// bird of a flock has its own heading in a fan away from what startled it. Closed form: the
    /// pose at any moment comes straight from the plan, so a skipped frame changes nothing.
    /// </summary>
    public static class BirdFlight
    {
        /// <summary>The take-off burst: this long, this many beats a second, this far up and down.</summary>
        public const float TakeOffSeconds = 0.45f;
        public const float TakeOffHz = 7f;
        public const float TakeOffBeat = 70f * Deg;

        /// <summary>The beat once away, and the wings held in a glide.</summary>
        public const float CruiseBeat = 55f * Deg;
        public const float GlideWing = 10f * Deg;

        /// <summary>Speed across the snow as it leaves, and how quickly it gets up to its cruise (seconds).</summary>
        public const float StartSpeed = 3f;
        public const float SpeedEase = 0.7f;

        /// <summary>How quickly the climb eases (seconds), and the climb it keeps once away, metres a second.</summary>
        public const float ClimbEase = 0.9f;
        public const float ClimbEnd = 0.8f;

        /// <summary>The steepest the nose comes up, and the furthest it dips.</summary>
        public const float MaxPitch = 50f * Deg;
        public const float MinPitch = -10f * Deg;

        /// <summary>No glide before this; a glide eases in and out over this long.</summary>
        public const float FirstGlide = 1.2f;
        public const float GlideBlend = 0.08f;

        /// <summary>The ripple: the last bird leaves this long after the first.</summary>
        public const float MaxDelay = 0.25f;

        /// <summary>The fan: headings spread this far either side of straight away, radians, plus a little each.</summary>
        public const float Spread = 1.0f;
        public const float HeadingJitter = 0.2f;

        private const float Deg = MathF.PI / 180f;
        private const float WeaveEase = 0.6f;
        private const float MaxBank = 0.5f;

        /// <summary>
        /// Plan bird index of count, flying away along (awayX, awayZ) (any length; none: +Z).
        /// The same seed, index and count give the same plan.
        /// </summary>
        public static BirdFlightPlan Plan(int seed, int index, int count, float awayX, float awayZ)
        {
            var random = new ArtRandom(unchecked(seed * 31 + index * 977 + 7));

            float length = MathF.Sqrt(awayX * awayX + awayZ * awayZ);
            float away = length > 1e-4f ? MathF.Atan2(awayX, awayZ) : 0f;
            float slot = count > 1 ? (index + 0.5f) / count - 0.5f : 0f;
            float heading = away + slot * 2f * Spread + random.Range(-HeadingJitter, HeadingJitter);

            var plan = new BirdFlightPlan
            {
                HeadingX = MathF.Sin(heading),
                HeadingZ = MathF.Cos(heading),
                Delay = random.Range(0f, MaxDelay),
                Climb = random.Range(6f, 10f),
                Cruise = random.Range(9f, 12f),
                BeatHz = random.Range(5f, 6f),
                GlideEvery = random.Range(1.2f, 1.8f),
                GlideFor = random.Range(0.3f, 0.6f),
                Weave = random.Range(0.3f, 0.8f),
                WeavePeriod = random.Range(1.6f, 2.4f),
                WeavePhase = random.Range(0f, 2f * MathF.PI)
            };
            return plan;
        }

        /// <summary>Metres flown along the heading t seconds after leaving the perch.</summary>
        public static float Distance(in BirdFlightPlan plan, float t)
        {
            if (t <= 0f) return 0f;
            return plan.Cruise * t - (plan.Cruise - StartSpeed) * SpeedEase * (1f - MathF.Exp(-t / SpeedEase));
        }

        /// <summary>Speed along the heading t seconds after leaving the perch.</summary>
        public static float Speed(in BirdFlightPlan plan, float t)
        {
            if (t < 0f) t = 0f;
            return plan.Cruise - (plan.Cruise - StartSpeed) * MathF.Exp(-t / SpeedEase);
        }

        /// <summary>Metres climbed t seconds after leaving the perch.</summary>
        public static float Height(in BirdFlightPlan plan, float t)
        {
            if (t <= 0f) return 0f;
            return ClimbEnd * t + (plan.Climb - ClimbEnd) * ClimbEase * (1f - MathF.Exp(-t / ClimbEase));
        }

        /// <summary>How fast it is climbing t seconds after leaving the perch, metres a second.</summary>
        public static float ClimbRate(in BirdFlightPlan plan, float t)
        {
            if (t < 0f) t = 0f;
            return ClimbEnd + (plan.Climb - ClimbEnd) * MathF.Exp(-t / ClimbEase);
        }

        /// <summary>The wings, radians above level, t seconds after leaving the perch.</summary>
        public static float Wing(in BirdFlightPlan plan, float t)
        {
            if (t <= 0f) return 0f;

            float beat;
            if (t < TakeOffSeconds)
            {
                beat = TakeOffBeat * MathF.Sin(2f * MathF.PI * TakeOffHz * t);
            }
            else
            {
                // The beat slows and narrows without a jump: the phase carries on from the burst
                float after = t - TakeOffSeconds;
                float phase = 2f * MathF.PI * (TakeOffHz * TakeOffSeconds + plan.BeatHz * after);
                float amplitude = CruiseBeat + (TakeOffBeat - CruiseBeat) * MathF.Exp(-after / 0.25f);
                beat = amplitude * MathF.Sin(phase);
            }

            float glide = GlideWeight(plan, t);
            return beat + (GlideWing - beat) * glide;
        }

        /// <summary>0 beating, 1 gliding on held wings, eased between.</summary>
        public static float GlideWeight(in BirdFlightPlan plan, float t)
        {
            if (t < FirstGlide || plan.GlideEvery <= 0f || plan.GlideFor <= 0f) return 0f;

            float local = (t - FirstGlide) % plan.GlideEvery;
            float start = plan.GlideEvery - plan.GlideFor;
            if (local < start) return 0f;

            return Ease((local - start) / GlideBlend) * Ease((plan.GlideEvery - local) / GlideBlend);
        }

        /// <summary>Where the bird is and how it holds itself, sinceBurst seconds after its flock burst.</summary>
        public static void Sample(in BirdFlightPlan plan, float sinceBurst, out BirdFlightPose pose)
        {
            pose = default;
            float t = sinceBurst - plan.Delay;
            if (t < 0f) return;

            pose.Flying = true;

            float along = Distance(plan, t);
            float speed = Speed(plan, t);
            float climb = ClimbRate(plan, t);

            // The weave starts from nothing, so the bird leaves straight from its perch
            float omega = 2f * MathF.PI / (plan.WeavePeriod > 0.1f ? plan.WeavePeriod : 0.1f);
            float wave = omega * t + plan.WeavePhase;
            float ease = 1f - MathF.Exp(-t / WeaveEase);
            float side = plan.Weave * MathF.Sin(wave) * ease;
            float sideSpeed = plan.Weave * (omega * MathF.Cos(wave) * ease + MathF.Sin(wave) * MathF.Exp(-t / WeaveEase) / WeaveEase);

            // Its right, seen from above, is (hz, -hx)
            float hx = plan.HeadingX;
            float hz = plan.HeadingZ;
            pose.X = hx * along + hz * side;
            pose.Z = hz * along - hx * side;
            pose.Y = Height(plan, t);

            float vx = hx * speed + hz * sideSpeed;
            float vz = hz * speed - hx * sideSpeed;
            pose.Yaw = MathF.Atan2(vx, vz);

            float flat = MathF.Sqrt(speed * speed + sideSpeed * sideSpeed);
            pose.Pitch = Clamp(MathF.Atan2(climb, flat), MinPitch, MaxPitch);
            pose.Bank = Clamp(2f * MathF.Atan2(sideSpeed, speed), -MaxBank, MaxBank);
            pose.Wing = Wing(plan, t);
        }

        private static float Ease(float x)
        {
            if (x <= 0f) return 0f;
            if (x >= 1f) return 1f;
            return x * x * (3f - 2f * x);
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : (value > max ? max : value);
        }
    }
}
