using System;
using Shredsquatch.Art;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// Somebody sitting with a leg in a cast: on a seat as others sit, one boot on the snow, the other leg straight out before them with its heel
    /// up on something (the musher of the sled camp). They look round, wave and talk with their arms as anybody does.
    /// </summary>
    public sealed partial class NpcPose
    {
        /// <summary>The seat they sit on, and how high the ankle of the leg in the cast lies (m over the snow, at size 1).</summary>
        public const float CastSeat = 0.44f, CastAnkle = 0.40f;

        /// <summary>The middle of the box under that heel, this far behind the ankle.</summary>
        public const float CastBoxBack = 0.12f;

        // The leg points this far out to its side, and is not quite straight
        private const float CastAside = 0.10f, CastStraight = 0.992f;

        /// <summary>
        /// The leg in the cast, the left one: hip, knee and ankle in the pose's own space. It never moves, so the cast is one thing that stands
        /// there and not a part of the body.
        /// </summary>
        public static void CastLeg(out Vec3 hip, out Vec3 knee, out Vec3 ankle)
        {
            hip = new Vec3(-NpcRig.HipHalfWidth, CastSeat + BenchPelvis, 0f);
            float reach = CastStraight * (NpcRig.ThighLength + NpcRig.ShinLength), drop = CastAnkle - hip.Y, flat = MathF.Sqrt(reach * reach - drop * drop);
            float aside = CastAside * flat;
            ankle = new Vec3(hip.X - aside, CastAnkle, MathF.Sqrt(flat * flat - aside * aside));
            NpcMath.TwoBone(hip, ankle, NpcRig.ThighLength, NpcRig.ShinLength, Up, out knee, out ankle);
        }

        /// <summary>Solve for somebody on foot who sits like that.</summary>
        public void SolveCast(NpcPoseInput input)
        {
            input.Style = NpcStyle.OnFoot;
            input.Sit = 1f;
            input.SeatHeight = CastSeat;
            input.Lie = input.Down = input.Walk = 0f;
            Solve(input);

            CastLeg(out Vec3 hip, out Vec3 knee, out Vec3 ankle);
            SetLimb(NpcBone.ThighL, hip, knee, Up);
            SetLimb(NpcBone.ShinL, knee, ankle, Up);

            // No boot goes on over it: that one stands in the box her heel lies on, where nobody sees it
            Set(NpcBone.FootL, new Vec3(ankle.X, 0.06f, ankle.Z - CastBoxBack), Up, Fwd);
        }
    }
}
