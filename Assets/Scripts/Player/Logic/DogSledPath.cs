using System;
using Shredsquatch.Art;
using Shredsquatch.Sleighs;

namespace Shredsquatch.Player
{
    /// <summary>
    /// How high a sled and the team before it are, along the way they go: on the snow, and past a lip in the air above it, each as far on in
    /// its hop as it is ahead. The snow is asked for at so many places along the way, one Spacing apart from Back behind the sled's middle.
    /// No UnityEngine.
    /// </summary>
    public sealed class DogSledPath
    {
        public const float Spacing = 0.5f, Back = 1.5f, Ahead = 8.5f;
        public const int Places = (int)((Back + Ahead) / Spacing) + 1;

        /// <summary>Higher over the snow than this, a dog is in the air (m).</summary>
        public const float InTheAir = 0.18f;

        /// <summary>The snow there; fill it in, then Fly.</summary>
        public readonly float[] Snow = new float[Places];

        private readonly float[] _y = new float[Places];

        /// <summary>The place the rider stands at, on the boards behind the sled's middle.</summary>
        public const int Boards = 1;

        public static float At(int place) => place * Spacing - Back;

        /// <summary>
        /// Where everything is this frame. boards: the height at the Boards; climb: metres it rises for a metre along (its flight's, in
        /// the air); speed and gravity in the scene's own.
        /// </summary>
        public void Fly(float boards, float climb, float speed, float gravity, bool inAir)
        {
            float run = Math.Max(2f, speed), fall = gravity * Spacing / (run * run);
            _y[Boards] = boards;
            // The runners' ends behind them: on the snow, or tipped as the sled is
            for (int i = Boards - 1; i >= 0; i--) _y[i] = inAir ? Math.Max(Snow[i], boards - climb * Spacing * (Boards - i)) : Snow[i];

            float y = boards, rise = climb;
            for (int i = Boards + 1; i < Places; i++)
            {
                float flight = y + (rise - 0.5f * fall) * Spacing;
                if (Snow[i] >= flight - 0.02f)
                {
                    // Down on the snow, and along it from here
                    rise = Math.Max(-1.2f, Math.Min(1.2f, (Snow[i] - y) / Spacing));
                    y = Snow[i];
                }
                else
                {
                    rise = Math.Max(-3f, rise - fall);
                    y = flight;
                }
                _y[i] = y;
            }
        }

        /// <summary>The world moved up or down by so much.</summary>
        public void Shift(float by)
        {
            for (int i = 0; i < Places; i++)
            {
                Snow[i] += by;
                _y[i] += by;
            }
        }

        /// <summary>The height at a place along the way, and what is under it there.</summary>
        public float Height(float along) => Between(_y, along);
        public float SnowAt(float along) => Between(Snow, along);

        /// <summary>How far over the snow whatever is there is.</summary>
        public float Over(float along) => Math.Max(0f, Height(along) - SnowAt(along));

        private static float Between(float[] of, float along)
        {
            float at = Math.Max(0f, Math.Min(Places - 1.001f, (along + Back) / Spacing));
            int i = (int)at;
            return of[i] + (of[i + 1] - of[i]) * (at - i);
        }

        /// <summary>
        /// The way a team steps round what stands in its way: metres to the side (+ right) a dog so far ahead of the sled is, when its leaders
        /// have stepped so far.
        /// </summary>
        public static float Aside(float leaders, float ahead)
        {
            float t = Math.Max(0f, Math.Min(1f, (ahead - 1.2f) / 2.6f));
            return leaders * t * t * (3f - 2f * t);
        }

        /// <summary>
        /// How far the leaders step to pass a thing. off: how far to the right of their way its middle is; half: how thick it is, half; the
        /// open side when it is dead ahead is the one steered to (steer, + right).
        /// </summary>
        public static float StepAside(float off, float half, float steer)
        {
            const float Team = 0.62f, Most = 1.5f;
            float side = Math.Abs(off) > 0.08f ? -Math.Sign(off) : steer < 0f ? -1f : 1f;
            float needs = half + Team - Math.Abs(off);
            return needs > 0f ? side * Math.Min(Most, needs) : 0f;
        }

        /// <summary>
        /// A sled's frame turned as a rider makes it: swing degrees round about its bow, so that its back goes out, and roll degrees over
        /// (+ its right side down) about its middle on the snow.
        /// </summary>
        public static SleighFrame Swung(in SleighFrame frame, float swing, float roll)
        {
            float a = swing * (MathF.PI / 180f), sin = MathF.Sin(a), cos = MathF.Cos(a);
            var turned = new SleighFrame { Up = frame.Up, Forward = frame.Forward * cos + frame.Right * sin, Right = frame.Right * cos - frame.Forward * sin };
            Vec3 bow = frame.Point(DogTeamRig.Hitch);
            turned.At = bow - turned.Turn(DogTeamRig.Hitch);
            return Rolled(turned, roll, 0f);
        }

        /// <summary>Rolled over about a line along it, on the snow so far to the right of its middle (+ roll: the right side down).</summary>
        public static SleighFrame Rolled(in SleighFrame frame, float roll, float about)
        {
            float a = roll * (MathF.PI / 180f), sin = MathF.Sin(a), cos = MathF.Cos(a);
            Vec3 line = frame.At + frame.Right * about;
            var rolled = new SleighFrame { Forward = frame.Forward, Right = frame.Right * cos - frame.Up * sin, Up = frame.Up * cos + frame.Right * sin };
            rolled.At = line - rolled.Right * about;
            return rolled;
        }
    }

    /// <summary>
    /// The sled in a fall: over on its side with the rider thrown off it, where it slides to a stop, and up on its runners again as they get
    /// up. No UnityEngine.
    /// </summary>
    public static class DogSledTip
    {
        /// <summary>Degrees over on its side, on this edge of it (metres off its middle), and how far off to the side and ahead of the fallen rider it comes to lie (m).</summary>
        public const float OnItsSide = 84f, Edge = 0.4f, Aside = 1.15f, Before = 0.35f;

        private const float TipShare = 0.45f;

        /// <summary>
        /// How far over it is, 0 to 1. phase: the wipeout's (None for a rider who rides), progress: 0 to 1 through it.
        /// </summary>
        public static float Over(WipeoutPhase phase, float progress)
        {
            float t = Math.Max(0f, Math.Min(1f, float.IsNaN(progress) ? 0f : progress));
            switch (phase)
            {
                case WipeoutPhase.Tumble:
                {
                    // It goes over quicker and quicker, and rocks once as it lands on its side
                    float u = t / TipShare;
                    return u < 1f ? u * u : 1f - 0.09f * MathF.Sin(MathF.PI * Math.Min(1f, (u - 1f) / 0.6f));
                }
                case WipeoutPhase.Settle: return 1f;
                case WipeoutPhase.GetUp:
                {
                    // Righted while they come to their feet
                    float u = Math.Max(0f, Math.Min(1f, (t - 0.25f) / 0.45f));
                    return 1f - u * u * (3f - 2f * u);
                }
                default: return 0f;
            }
        }

        /// <summary>How far off the rider it is by now, 0 to 1: as it goes over, and back to them as it stands up.</summary>
        public static float Away(WipeoutPhase phase, float progress)
        {
            float t = Math.Max(0f, Math.Min(1f, float.IsNaN(progress) ? 0f : progress));
            switch (phase)
            {
                case WipeoutPhase.Tumble: return MathF.Sin(0.5f * MathF.PI * Math.Min(1f, t / 0.7f));
                case WipeoutPhase.Settle: return 1f;
                case WipeoutPhase.GetUp:
                {
                    float u = Math.Max(0f, Math.Min(1f, (t - 0.4f) / 0.5f));
                    return 1f - u * u * (3f - 2f * u);
                }
                default: return 0f;
            }
        }
    }
}
