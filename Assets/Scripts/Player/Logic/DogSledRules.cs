using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// How a dogsled rides: the team pulls it, so it gets away from a stand and keeps going on the flat and up a small rise, settles at a
    /// pace of its own on every steepness, and is quicker for a rider who crouches and steers cleanly. Its brake is a claw between the
    /// runners. It turns in wide, eased bends, the back of it swinging out a little. Speeds in m/s unless they say km/h; a grade is metres
    /// down for a metre along, below 0 up. No UnityEngine.
    /// </summary>
    public static class DogSledRules
    {
        #region Speed

        // What it settles at on snow that falls away like this (km/h): with the rider standing, and what a crouch adds
        private static readonly float[] Grades = { -0.4f, -0.15f, -0.05f, 0f, 0.04f, 0.1f, 0.16f, 0.23f, 0.35f, 0.5f };
        private static readonly float[] Standing = { 13f, 24f, 34f, 42f, 48f, 56f, 61f, 63f, 65f, 67f };
        private static readonly float[] Crouched = { 0f, 3f, 5f, 7f, 9f, 11.5f, 12f, 12f, 13.5f, 15f };

        /// <summary>Whatever pushes it, a sled goes no faster than this (km/h).</summary>
        public const float LimitKmh = 83f;

        /// <summary>The most the team pulls (m/s per second), and for how much of the speed that is missing.</summary>
        public const float MostPull = 4.2f, PullRate = 0.42f;

        /// <summary>The rider's own foot helps it away from a stand: so much more, up to this speed (km/h).</summary>
        public const float KickPull = 1.3f, KickKmh = 16f;

        /// <summary>The claw (m/s per second) on level snow, less for a slope that pulls, and its share on bare ice.</summary>
        public const float Brake = 5f, BrakeLessPerGrade = 3f, BrakeOnIce = 0.55f;

        /// <summary>Faster than it settles at, it slows at this share of what is over a second, and never harder than this (m/s per second).</summary>
        public const float CoastRate = 0.32f, MostCoast = 2.4f;

        /// <summary>A bend taken as hard as it goes costs this share of the pace, deep snow this one.</summary>
        public const float BendCosts = 0.12f, PowderCosts = 0.1f;

        /// <summary>The pace (km/h) it settles at. bend: 0 straight ahead to 1 as hard as it turns, either way.</summary>
        public static float PaceKmh(float grade, bool crouched, float bend = 0f, bool powder = false)
        {
            if (float.IsNaN(grade)) grade = 0f;
            float share = Math.Min(1f, Math.Abs(bend));
            float pace = At(Standing, grade) + (crouched ? At(Crouched, grade) : 0f);
            return pace * (1f - BendCosts * share * share) * (powder ? 1f - PowderCosts : 1f);
        }

        /// <summary>
        /// One frame of the sled's speed (m/s). slope: degrees the snow falls away along it, below 0 up; bend as for PaceKmh; grip: 1 on snow,
        /// less on ice (IceGrip.Grip); scale: what makes it quicker or slower for a while (a nitro can, water), 1 for none.
        /// </summary>
        public static float Step(float speed, float slope, bool crouched, bool braking, float bend, bool powder, float grip, float scale, float dt)
        {
            if (!(dt > 0f)) return speed;
            float grade = MathF.Tan(Math.Max(-60f, Math.Min(60f, float.IsNaN(slope) ? 0f : slope)) * (MathF.PI / 180f));
            if (!(scale > 0f) || float.IsInfinity(scale)) scale = 1f;

            if (braking)
            {
                float claw = Math.Max(1.5f, Brake - BrakeLessPerGrade * grade);
                speed -= claw * (1f - (1f - BrakeOnIce) * IceGrip.Slip(grip)) * dt;
            }
            else
            {
                float missing = PaceKmh(grade, crouched, bend, powder) * scale / 3.6f - speed;
                if (missing > 0f)
                {
                    float pull = Math.Min(MostPull, missing * PullRate + 0.15f) + (speed * 3.6f < KickKmh ? KickPull : 0f);
                    speed += Math.Min(missing, pull * dt);
                }
                else
                {
                    speed -= Math.Min(-missing, Math.Min(MostCoast, -missing * CoastRate + 0.1f) * dt);
                }
            }
            return Math.Max(0f, Math.Min(Limit(scale), speed));
        }

        /// <summary>The most it does (m/s) with a scale as for Step.</summary>
        public static float Limit(float scale) => LimitKmh / 3.6f * Math.Max(0.5f, Math.Min(1.25f, scale));

        /// <summary>
        /// 0 to 1: how much the rider kicks along with a foot: getting away, and wherever the team has to work. Nobody kicks while braking,
        /// crouched or fast.
        /// </summary>
        public static float Kick(float speedKmh, float grade, bool crouched, bool braking)
        {
            if (crouched || braking || !(speedKmh > 0.5f)) return 0f;
            float slow = Clamp01((24f - speedKmh) / 8f), up = Clamp01((-0.03f - grade) / 0.05f) * Clamp01((45f - speedKmh) / 10f);
            return Math.Max(slow, up);
        }

        private static float At(float[] of, float grade)
        {
            if (grade <= Grades[0]) return of[0];
            for (int i = 1; i < Grades.Length; i++)
            {
                if (grade <= Grades[i]) return of[i - 1] + (of[i] - of[i - 1]) * (grade - Grades[i - 1]) / (Grades[i] - Grades[i - 1]);
            }
            return of[of.Length - 1];
        }

        #endregion

        #region Turning

        /// <summary>Slow, it comes round at this rate at the most (degrees a second); fast, the runners hold so much to the side (m/s per second).</summary>
        public const float MostTurn = 66f, SideHold = 11.5f;

        /// <summary>Standing, it can still be pulled round at this share of MostTurn.</summary>
        public const float TurnStanding = 0.45f;

        /// <summary>Degrees a second it turns with the stick right over, at a speed (m/s).</summary>
        public static float TurnRate(float speed, float grip)
        {
            float hold = SideHold / Math.Max(1f, speed) * (180f / MathF.PI);
            float slow = TurnStanding + (1f - TurnStanding) * Clamp01(speed / 5f);
            return IceGrip.Turn(Math.Min(MostTurn * slow, hold), grip);
        }

        /// <summary>Degrees it turns in a frame: steer as the sled follows it (RideProfile.Steer), and never further round than most from straight downhill.</summary>
        public static float Turn(float steer, float speed, float grip, float heading, float most, float dt)
        {
            float turn = Math.Max(-1f, Math.Min(1f, steer)) * TurnRate(speed, grip) * Math.Max(0f, dt);
            if (turn > 0f) return Math.Max(0f, Math.Min(turn, most - heading));
            return Math.Min(0f, Math.Max(turn, -most - heading));
        }

        /// <summary>Degrees the rider leans into a bend (+ to the right), from how fast it turns (degrees a second).</summary>
        public static float Lean(float turnRate, float speed)
        {
            float lean = MathF.Atan(turnRate * (MathF.PI / 180f) * speed / 20f) * (180f / MathF.PI);
            return Math.Max(-24f, Math.Min(24f, lean));
        }

        /// <summary>Degrees the back of the sled swings out in a bend: the way it faces is so much further round than the way it goes.</summary>
        public static float Swing(float lean, float grip) => lean * (0.36f + 0.3f * IceGrip.Slip(grip));

        #endregion

        /// <summary>Metres a hop lifts it: over a lip or a log, no more.</summary>
        public const float HopHeight = 0.8f;

        private static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;
    }
}
