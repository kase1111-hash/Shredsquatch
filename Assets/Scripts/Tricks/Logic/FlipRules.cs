using System;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// Flips and rodeos anywhere in the air (batch 8): a held push turns the rider at FlipRate after a
    /// short ease-in; on release the turn carries on at the same rate to the next upright and stops
    /// there; a new push carries on into another turn. A rodeo (a bumper held) is a back flip with yaw at
    /// RodeoYawShare of the flip rate, and on release it also comes round onto a whole half turn of yaw.
    /// Every completed turn is a flip. No engine, so the tests can pin it.
    /// </summary>
    public static class FlipRules
    {
        /// <summary>Degrees a second a flip turns at once eased in (Player.prefab's TrickController._flipSpeed).</summary>
        public const float FlipRate = 450f;
        /// <summary>Seconds a flip from rest takes to reach FlipRate (linear).</summary>
        public const float EaseIn = 0.1f;
        /// <summary>A rodeo's yaw, as a share of the flip rate: 540 of yaw to each flip.</summary>
        public const float RodeoYawShare = 1.5f;
        /// <summary>The flip axis past which it is a push (TouchPad.FlipPush).</summary>
        public const float Push = 0.5f;
        /// <summary>A direction held past this as the air begins waits to come back inside it (TouchPad.TakeOffRelease).</summary>
        public const float Release = 0.25f;
        /// <summary>A turn counts from 360 - CountSlack (SpinRules.TierSlack; LandingJudge.SketchyLimit).</summary>
        public const float CountSlack = 45f;
        /// <summary>A rodeo's finishing yaw never turns faster than this many times its own rate.</summary>
        public const float MaxYawFinishShare = 2f;

        /// <summary>Whole turns a pitch makes (either way): 0 under 315, 1 from 315, 2 from 675 ...</summary>
        public static int Flips(float pitch)
        {
            float a = MathF.Abs(pitch);
            if (float.IsNaN(a)) return 0;
            if (float.IsInfinity(a)) return 99;
            return (int)MathF.Floor((a + CountSlack) / 360f);
        }

        /// <summary>Half turns of yaw (either way), uncapped: 0 under 135, 1 from 135, 3 from 495 ...</summary>
        public static int HalfTurns(float yaw)
        {
            float a = MathF.Abs(yaw);
            if (float.IsNaN(a) || float.IsInfinity(a)) return 0;
            return (int)MathF.Floor((a + SpinRules.TierSlack) / SpinRules.TierStep);
        }

        /// <summary>The unsigned pitch a turn comes to rest at: the next whole turn past absPitch (360 from rest; absPitch itself when it is already whole).</summary>
        public static float NextUpright(float absPitch)
        {
            int n = (int)MathF.Ceiling(absPitch / 360f - 1e-4f);
            if (n < 1) n = 1;
            return n * 360f;
        }

        /// <summary>The ease-in's share of the rate t seconds into a turn from rest.</summary>
        public static float Ease(float t) => t >= EaseIn ? 1f : (t > 0f ? t / EaseIn : 0f);

        /// <summary>
        /// One frame of the air's flip. push: +1 front, -1 back, 0 none (already through the take-off
        /// guard); rodeo: +1 RB/E, -1 LB/Q, 0 none (likewise); totalYaw: the air's yaw so far
        /// (TrickController's Rotation) for a rodeo's finish; flipRate deg/s (FlipRate if 0 or less).
        /// The air's first push picks the direction; a push the other way does nothing for the rest of
        /// the air; a rodeo is a back flip, so it does nothing in a front-flip air; the first bumper picks
        /// the rodeo's side. Returns the yaw (degrees, + right) the rodeo turns the rider this frame.
        /// </summary>
        public static float Step(ref FlipState s, int push, int rodeo, float totalYaw, float dt, float flipRate = FlipRate)
        {
            if (!(dt > 0f)) return 0f;
            if (!(flipRate > 0f)) flipRate = FlipRate;
            push = Math.Sign(push);
            rodeo = Math.Sign(rodeo);

            bool rodeoPush = rodeo != 0 && s.Direction <= 0 && (s.RodeoSide == 0 || rodeo == s.RodeoSide);
            if (rodeoPush && s.Direction == 0) s.Direction = -1;
            bool pitchPush = push != 0 && (s.Direction == 0 || push == s.Direction);

            if (rodeoPush || pitchPush)
            {
                if (s.Direction == 0) s.Direction = push;
                if (rodeoPush && s.RodeoSide == 0) s.RodeoSide = rodeo;
                if (!s.Turning) s.EaseTime = 0f;      // from rest: ease in; from a finish: carry on at the rate
                s.Phase = FlipPhase.Driving;
                s.EaseTime += dt;
                float d = flipRate * Ease(s.EaseTime) * dt;
                s.Pitch += s.Direction * d;
                if (!rodeoPush) return 0f;
                float yaw = s.RodeoSide * RodeoYawShare * d;
                s.RodeoYaw += yaw;
                return yaw;
            }

            if (s.Phase == FlipPhase.Driving) BeginFinish(ref s, totalYaw, flipRate);
            if (s.Phase != FlipPhase.Finishing) return 0f;

            s.EaseTime += dt;
            float step = flipRate * Ease(s.EaseTime) * dt;
            float left = s.PitchTarget - s.Pitch;
            s.Pitch = MathF.Abs(left) <= step ? s.PitchTarget : s.Pitch + MathF.Sign(left) * step;

            float yawStep = 0f;
            if (s.YawLeft != 0f)
            {
                float y = s.YawFinishRate * dt;
                yawStep = MathF.Abs(s.YawLeft) <= y ? s.YawLeft : MathF.Sign(s.YawLeft) * y;
                s.YawLeft -= yawStep;
                if (MathF.Abs(s.YawLeft) < 1e-4f) { yawStep += s.YawLeft; s.YawLeft = 0f; }
                s.RodeoYaw += yawStep;
            }

            if (s.Pitch == s.PitchTarget && s.YawLeft == 0f) s.Phase = FlipPhase.Upright;
            return yawStep;
        }

        /// <summary>The push let go: aim for the next upright and, for a rodeo, the whole half turn of yaw nearest where its own yaw would take it.</summary>
        private static void BeginFinish(ref FlipState s, float totalYaw, float flipRate)
        {
            s.Phase = FlipPhase.Finishing;
            float a = MathF.Abs(s.Pitch);
            s.PitchTarget = s.Direction * NextUpright(a);
            s.YawLeft = 0f;
            s.YawFinishRate = 0f;
            if (!s.IsRodeo || float.IsNaN(totalYaw)) return;

            float remaining = MathF.Abs(s.PitchTarget - s.Pitch);
            float nominal = totalYaw + s.RodeoSide * RodeoYawShare * remaining;
            float target = SpinRules.TierStep * MathF.Round(nominal / SpinRules.TierStep);
            if (s.RodeoSide * (target - totalYaw) < 0f) target += s.RodeoSide * SpinRules.TierStep;   // never back
            s.YawLeft = target - totalYaw;
            float own = RodeoYawShare * flipRate;
            float seconds = remaining / flipRate;
            float need = seconds > 1e-4f ? MathF.Abs(s.YawLeft) / seconds : float.MaxValue;
            s.YawFinishRate = MathF.Min(MathF.Max(own, need), own * MaxYawFinishShare);
        }

        /// <summary>Seconds n turns take from a push held long enough (the ease-in costs half its length): 0.85 s for one, 1.65 s for two.</summary>
        public static float SecondsFor(int flips) => flips < 1 ? 0f : EaseIn * 0.5f + flips * 360f / FlipRate;

        /// <summary>"", "Double", "Triple", "Quad", then "5x" and up.</summary>
        public static string CountWord(int flips) => flips switch
        {
            <= 1 => "",
            2 => "Double",
            3 => "Triple",
            4 => "Quad",
            _ => flips + "x"
        };

        /// <summary>"Front Flip", "Double Back Flip" ...; "" under one flip.</summary>
        public static string FlipName(int flips, int direction)
        {
            if (flips < 1) return "";
            string kind = direction > 0 ? "Front Flip" : "Back Flip";
            return flips == 1 ? kind : CountWord(flips) + " " + kind;
        }

        /// <summary>"Backside Rodeo 540", "Double Frontside Rodeo 1080" ...; "" under one flip.</summary>
        public static string RodeoName(int flips, int side, int halfTurns)
        {
            if (flips < 1) return "";
            string kind = (side > 0 ? "Backside" : "Frontside") + " Rodeo " + (halfTurns * (int)SpinRules.TierStep);
            return flips == 1 ? kind : CountWord(flips) + " " + kind;
        }

        /// <summary>A flip's points: 2000, 5000, 9000, 14000 for 1-4 turns (2000 a turn and 500 a turn for each turn before it).</summary>
        public static int FlipPoints(int flips) => flips < 1 ? 0 : 2000 * flips + 500 * flips * (flips - 1);

        /// <summary>Points a half turn of a rodeo's yaw adds to its flips.</summary>
        public const int RodeoPointsPerHalfTurn = 500;

        /// <summary>A rodeo's points before the style multiplier (a rodeo is a flip with a spin: x2, x3 with a grab): its flips and 500 a half turn of yaw.</summary>
        public static int RodeoPoints(int flips, int halfTurns) => flips < 1 ? 0 : FlipPoints(flips) + RodeoPointsPerHalfTurn * Math.Max(0, halfTurns);
    }
}
