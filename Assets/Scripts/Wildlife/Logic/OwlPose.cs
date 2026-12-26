using System;
using Shredsquatch.Art;

namespace Shredsquatch.Wildlife
{
    /// <summary>What the owl is doing this frame, as its pose needs it (angles in radians).</summary>
    public struct OwlMotion
    {
        /// <summary>Its head turned this far from its body's front, + to its right, and cocked this far over.</summary>
        public float LookYaw;
        public float LookTilt;

        /// <summary>How far up (+) or down it looks.</summary>
        public float LookPitch;

        /// <summary>0 eyes open to 1 shut.</summary>
        public float Blink;

        /// <summary>0 sitting with its wings folded to 1 in the air.</summary>
        public float Fly;

        /// <summary>The wings this far above level (in the air).</summary>
        public float Wing;

        /// <summary>In the air: climbing (+) or sinking, and leaning over to its right (+).</summary>
        public float Climb;
        public float Bank;

        /// <summary>0 to 1: feathers fluffed up and shoulders down (settling after a shuffle, or about to go).</summary>
        public float Crouch;
    }

    /// <summary>
    /// The owl's pose from what it is doing: where each bone is in the owl's own space (origin
    /// under its feet, +Z its front, metres before OwlRig.SizeOf) and the way it points. A pure
    /// function of the motion, as everything that takes time is in OwlBrain and OwlFlight.
    /// </summary>
    public sealed class OwlPose
    {
        /// <summary>In the air the body lies this far over from upright.</summary>
        public const float FlyPitch = 1.4f;

        /// <summary>Sitting it leans back a little.</summary>
        private const float SitPitch = -0.1f;

        public readonly Vec3[] Position = new Vec3[OwlRig.BoneCount];

        /// <summary>Each bone's own +Y and +Z in the owl's space.</summary>
        public readonly Vec3[] Axis = new Vec3[OwlRig.BoneCount];
        public readonly Vec3[] Front = new Vec3[OwlRig.BoneCount];

        /// <summary>How long the wings are drawn, along their span (folded they show less).</summary>
        public float WingStretch { get; private set; } = 1f;

        public OwlPose()
        {
            Set(default);
        }

        public void Set(in OwlMotion motion)
        {
            float fly = Clamp01(motion.Fly);
            float open = Smooth(fly);
            float crouch = Clamp01(motion.Crouch);

            // The body: upright on its seat, lying along the way it goes in the air
            float pitch = SitPitch + 0.3f * crouch + (FlyPitch - motion.Climb - SitPitch) * open;
            Vec3 axis = new Vec3(0f, MathF.Cos(pitch), MathF.Sin(pitch));
            Vec3 front = new Vec3(0f, -MathF.Sin(pitch), MathF.Cos(pitch));
            float bank = motion.Bank * open;
            axis = Roll(axis, bank);
            front = Roll(front, bank);
            Vec3 right = Vec3.Cross(axis, front);

            var middle = new Vec3(0f, OwlRig.SitHeight - 0.035f * crouch * (1f - open), 0f);
            Put(OwlBone.Body, middle, axis, front);

            // The head: always level, whatever the body does; its eyes on the rider or on where it flies
            float turn = motion.LookYaw * (1f - open);
            float look = motion.LookPitch * (1f - open) + 0.6f * motion.Climb * open;
            var face = new Vec3(MathF.Sin(turn) * MathF.Cos(look), MathF.Sin(look), MathF.Cos(turn) * MathF.Cos(look));
            Vec3 up = OwlRig.Square(Vec3.Up, face);
            up = Turn(up, face, motion.LookTilt * (1f - open) + 0.4f * bank);
            Vec3 neck = middle + axis * OwlRig.Neck;
            Vec3 reach = Vec3.Lerp(axis * 0.35f + up * 0.65f, axis * 0.75f + up * 0.25f, open).Normalized();
            Vec3 head = neck + reach * (OwlRig.HeadUp * (1f - 0.1f * crouch));
            Put(OwlBone.Head, head, up, face);
            Put(OwlBone.Lids, head + face * (OwlRig.LidsOut * Clamp01(motion.Blink)), up, face);

            WingStretch = OwlRig.FoldedLength / OwlRig.WingLength * (1f - open) + open;
            for (int side = -1; side <= 1; side += 2)
            {
                bool left = side < 0;
                OwlRig.Wing(left, open, motion.Wing, out Vec3 span, out Vec3 edge);
                Vec3 shoulder = middle + right * (side * OwlRig.ShoulderX) + axis * OwlRig.ShoulderY + front * OwlRig.ShoulderZ;
                Put(left ? OwlBone.WingLeft : OwlBone.WingRight, shoulder,
                    right * span.X + axis * span.Y + front * span.Z, right * edge.X + axis * edge.Y + front * edge.Z);
            }
        }

        private void Put(OwlBone bone, Vec3 at, Vec3 axis, Vec3 front)
        {
            Position[(int)bone] = at;
            Axis[(int)bone] = axis;
            Front[(int)bone] = front;
        }

        // About +Z, leaning toward +X
        private static Vec3 Roll(Vec3 v, float angle)
        {
            float c = MathF.Cos(angle);
            float s = MathF.Sin(angle);
            return new Vec3(c * v.X + s * v.Y, c * v.Y - s * v.X, v.Z);
        }

        // v, square to the unit vector about, turned round it
        private static Vec3 Turn(Vec3 v, Vec3 about, float angle)
        {
            return v * MathF.Cos(angle) - Vec3.Cross(about, v) * MathF.Sin(angle);
        }

        private static float Clamp01(float value)
        {
            return value > 0f ? (value < 1f ? value : 1f) : 0f;
        }

        private static float Smooth(float t)
        {
            return t * t * (3f - 2f * t);
        }
    }
}
