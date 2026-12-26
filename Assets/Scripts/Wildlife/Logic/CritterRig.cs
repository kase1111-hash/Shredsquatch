using System;
using Shredsquatch.Art;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The bones of the shared quadruped rig, the same for the elk, the bear and the fox (each
    /// leaves the bones it has no use for empty). Every bone's own +Y runs along it from its
    /// joint and +Z is its front: Hips and Chest sit together at the middle of the spine with +Y
    /// up the back and +Z toward the head (the hips' half of the trunk reaches back, the chest's
    /// forward); the neck's +Z is its throat; the head's +Z is its snout; a leg's +Y runs down
    /// to the next joint, the lower leg's to the sole of the foot; a paw (or hoof) has its
    /// joint on the sole with +Y down through the sole and +Z toward the toes, so a foot that
    /// bears weight stands flat on the snow; a tail bone's +Y runs away from the body. A kind with
    /// ears of their own (CritterShape.EarLength) moves them on the two outer tail bones, +Y along
    /// the ear from its root and +Z its open side.
    /// </summary>
    public enum CritterBone
    {
        Hips,
        Chest,
        Neck,
        Head,
        TailBase,
        TailMid,
        TailTip,
        FrontUpperL,
        FrontUpperR,
        FrontLowerL,
        FrontLowerR,
        HindUpperL,
        HindUpperR,
        HindLowerL,
        HindLowerR,
        FrontPawL,
        FrontPawR,
        HindPawL,
        HindPawR
    }

    /// <summary>
    /// One kind of animal's proportions (metres, degrees) and the numbers its gaits run on. The
    /// art and the pose solver both build on these. The animal's own space has +Z the way it
    /// faces, +Y up from the snow and the snow at y = 0 under its feet. Legs are numbered
    /// front left, front right, hind left, hind right.
    /// </summary>
    public sealed class CritterShape
    {
        public CritterKind Kind { get; private set; }

        /// <summary>The model's size against the species' base build (an elk cow is a smaller bull without antlers).</summary>
        public float Scale { get; private set; }

        /// <summary>The middle of the spine (where Hips and Chest meet) above the snow, standing.</summary>
        public float SpineHeight { get; private set; }

        /// <summary>How far the belly hangs below the spine joint (what touches the snow when it lies or slides).</summary>
        public float Belly { get; private set; }

        /// <summary>Where the neck leaves the chest, in the Chest bone's space.</summary>
        public Vec3 NeckBase { get; private set; }
        public float NeckLength { get; private set; }

        /// <summary>The neck's rise above the level, standing at ease.</summary>
        public float NeckPitch { get; private set; }

        /// <summary>The snout's angle below the level, standing at ease.</summary>
        public float HeadDown { get; private set; }

        /// <summary>The head joint to the top of the head (antlers or ears), head level.</summary>
        public float HeadTop { get; private set; }

        /// <summary>How far the neck and then the head may turn to look, each way.</summary>
        public float NeckYaw { get; private set; }
        public float HeadYaw { get; private set; }

        /// <summary>Head down at the snow: the neck's angle (below the level) and the snout's.</summary>
        public float GrazeNeck { get; private set; }
        public float GrazeHead { get; private set; }

        /// <summary>Where the tail leaves the rump, in the Hips bone's space.</summary>
        public Vec3 TailSocket { get; private set; }

        /// <summary>Each tail bone's length (TailBase, TailMid, TailTip); 0 = not used.</summary>
        public float TailBase { get; private set; }
        public float TailMid { get; private set; }
        public float TailTip { get; private set; }

        /// <summary>How far the tail hangs below straight back, at ease.</summary>
        public float TailHang { get; private set; }

        /// <summary>How thick the tail is (its radius): how far above the snow it rests when it would droop into it.</summary>
        public float TailRadius { get; private set; }

        /// <summary>
        /// Ears that turn by themselves (the moose's, big enough to tell its mood by): the right one's root in the
        /// Head bone's space and an ear's length. 0 = the ears are part of the head. They move on the two tail bones
        /// such a kind has no use for (CritterRig.Ear), so nobody else carries a bone for them.
        /// </summary>
        public Vec3 EarSocket { get; private set; }
        public float EarLength { get; private set; }

        /// <summary>The right shoulder in Chest space and the right hip in Hips space (the left ones mirror x).</summary>
        public Vec3 FrontSocket { get; private set; }
        public Vec3 HindSocket { get; private set; }

        public float FrontUpper { get; private set; }
        public float FrontLower { get; private set; }
        public float HindUpper { get; private set; }
        public float HindLower { get; private set; }

        /// <summary>How far a paw (or hoof) reaches ahead of its sole joint to the tip of the toes or claws, behind it to the heel, and how wide it is.</summary>
        public float PawToe { get; private set; }
        public float PawHeel { get; private set; }
        public float PawWidth { get; private set; }

        /// <summary>Which way the middle joint of each leg bends: +1 forward (+Z), -1 back.</summary>
        public float FrontKnee { get; private set; }
        public float HindKnee { get; private set; }

        /// <summary>Gait bands, metres a second: walk up to WalkTop, trot from TrotFrom to TrotTop, gallop from GallopFrom.</summary>
        public float WalkTop { get; private set; }
        public float TrotFrom { get; private set; }
        public float TrotTop { get; private set; }
        public float GallopFrom { get; private set; }

        /// <summary>Per gait (walk, trot, gallop): share of the stride a foot is down, its longest sweep under the body, the slowest stride rate (Hz), how high a foot lifts and how much the body bobs.</summary>
        public readonly float[] Duty = new float[3];
        public readonly float[] Sweep = new float[3];
        public readonly float[] Rate = new float[3];
        public readonly float[] Lift = new float[3];
        public readonly float[] Bob = new float[3];

        /// <summary>The fastest stride rate, Hz (faster would flicker at 60 frames a second; the feet slide beyond it).</summary>
        public float MaxRate { get; private set; }

        /// <summary>Galloping: the spine's flex each way, and how much lower the body runs.</summary>
        public float Flex { get; private set; }
        public float GallopDrop { get; private set; }

        /// <summary>Galloping: where in the stride each foot comes down (front left, front right, hind left, hind right).</summary>
        public readonly float[] GallopOffset = new float[4];

        public float FrontLeg => FrontUpper + FrontLower;
        public float HindLeg => HindUpper + HindLower;

        public float TailLength(int index)
        {
            return index == 0 ? TailBase : index == 1 ? TailMid : index == 2 ? TailTip : 0f;
        }

        /// <summary>A leg's socket (shoulder or hip) in its trunk bone's space: Chest for the front legs, Hips for the hind.</summary>
        public Vec3 Socket(int leg)
        {
            Vec3 socket = leg < 2 ? FrontSocket : HindSocket;
            return new Vec3(socket.X * CritterRig.Side(leg), socket.Y, socket.Z);
        }

        public float Upper(int leg) => leg < 2 ? FrontUpper : HindUpper;

        public float Lower(int leg) => leg < 2 ? FrontLower : HindLower;

        public float Knee(int leg) => leg < 2 ? FrontKnee : HindKnee;

        private CritterShape()
        {
        }

        /// <summary>This shape at another size (gait speeds scale with it too), its head topped at headTop before scaling (no antlers, say).</summary>
        internal CritterShape Scaled(CritterKind kind, float k, float headTop)
        {
            CritterShape s = CopyShape();
            s.Kind = kind;
            s.Scale = Scale * k;
            s.SpineHeight *= k;
            s.Belly *= k;
            s.NeckBase = NeckBase * k;
            s.NeckLength *= k;
            s.HeadTop = headTop * k;
            s.TailSocket = TailSocket * k;
            s.TailBase *= k;
            s.TailMid *= k;
            s.TailTip *= k;
            s.TailRadius *= k;
            s.EarSocket = EarSocket * k;
            s.EarLength *= k;
            s.FrontSocket = FrontSocket * k;
            s.HindSocket = HindSocket * k;
            s.FrontUpper *= k;
            s.FrontLower *= k;
            s.HindUpper *= k;
            s.HindLower *= k;
            s.PawToe *= k;
            s.PawHeel *= k;
            s.PawWidth *= k;
            s.WalkTop *= k;
            s.TrotFrom *= k;
            s.TrotTop *= k;
            s.GallopFrom *= k;
            for (int g = 0; g < 3; g++)
            {
                s.Sweep[g] *= k;
                s.Lift[g] *= k;
                s.Bob[g] *= k;
            }
            s.GallopDrop *= k;
            return s;
        }

        private CritterShape CopyShape()
        {
            var s = new CritterShape();
            s.Kind = Kind;
            s.Scale = Scale;
            s.SpineHeight = SpineHeight;
            s.Belly = Belly;
            s.NeckBase = NeckBase;
            s.NeckLength = NeckLength;
            s.NeckPitch = NeckPitch;
            s.HeadDown = HeadDown;
            s.HeadTop = HeadTop;
            s.NeckYaw = NeckYaw;
            s.HeadYaw = HeadYaw;
            s.GrazeNeck = GrazeNeck;
            s.GrazeHead = GrazeHead;
            s.TailSocket = TailSocket;
            s.TailBase = TailBase;
            s.TailMid = TailMid;
            s.TailTip = TailTip;
            s.TailHang = TailHang;
            s.TailRadius = TailRadius;
            s.EarSocket = EarSocket;
            s.EarLength = EarLength;
            s.FrontSocket = FrontSocket;
            s.HindSocket = HindSocket;
            s.FrontUpper = FrontUpper;
            s.FrontLower = FrontLower;
            s.HindUpper = HindUpper;
            s.HindLower = HindLower;
            s.PawToe = PawToe;
            s.PawHeel = PawHeel;
            s.PawWidth = PawWidth;
            s.FrontKnee = FrontKnee;
            s.HindKnee = HindKnee;
            s.WalkTop = WalkTop;
            s.TrotFrom = TrotFrom;
            s.TrotTop = TrotTop;
            s.GallopFrom = GallopFrom;
            Array.Copy(Duty, s.Duty, 3);
            Array.Copy(Sweep, s.Sweep, 3);
            Array.Copy(Rate, s.Rate, 3);
            Array.Copy(Lift, s.Lift, 3);
            Array.Copy(Bob, s.Bob, 3);
            s.MaxRate = MaxRate;
            s.Flex = Flex;
            s.GallopDrop = GallopDrop;
            Array.Copy(GallopOffset, s.GallopOffset, 4);
            return s;
        }

        private static void Gaits(CritterShape s, float[] duty, float[] sweep, float[] rate, float[] lift, float[] bob)
        {
            Array.Copy(duty, s.Duty, 3);
            Array.Copy(sweep, s.Sweep, 3);
            Array.Copy(rate, s.Rate, 3);
            Array.Copy(lift, s.Lift, 3);
            Array.Copy(bob, s.Bob, 3);
        }

        /// <summary>A bull elk: long legs, a long neck held high, antlers.</summary>
        internal static CritterShape Elk()
        {
            var s = new CritterShape
            {
                Kind = CritterKind.ElkBull,
                Scale = 1f,
                SpineHeight = 1.13f,
                Belly = 0.36f,
                NeckBase = new Vec3(0f, 0.22f, 0.8f),
                NeckLength = 0.62f,
                NeckPitch = 40f,
                HeadDown = 35f,
                HeadTop = 0.95f,
                NeckYaw = 45f,
                HeadYaw = 60f,
                GrazeNeck = 62f,
                GrazeHead = 80f,
                TailSocket = new Vec3(0f, 0.2f, -0.98f),
                TailBase = 0.14f,
                TailHang = 55f,
                TailRadius = 0.055f,
                FrontSocket = new Vec3(0.18f, -0.12f, 0.62f),
                HindSocket = new Vec3(0.18f, -0.06f, -0.62f),
                FrontUpper = 0.5f,
                FrontLower = 0.55f,
                HindUpper = 0.52f,
                HindLower = 0.6f,
                PawToe = 0.085f,
                PawHeel = 0.045f,
                PawWidth = 0.1f,
                FrontKnee = 1f,
                HindKnee = -1f,
                WalkTop = 1.4f,
                TrotFrom = 2.2f,
                TrotTop = 5f,
                GallopFrom = 6.5f,
                MaxRate = 3.2f,
                Flex = 8f,
                GallopDrop = 0.08f
            };
            Gaits(s,
                new[] { 0.66f, 0.5f, 0.38f },
                new[] { 0.62f, 0.85f, 1.15f },
                new[] { 0.75f, 1.45f, 1.7f },
                new[] { 0.12f, 0.2f, 0.32f },
                new[] { 0.015f, 0.035f, 0.07f });
            SetGallop(s, 0.5f, 0.6f, 0f, 0.1f);
            return s;
        }

        /// <summary>
        /// A reindeer: the elk at a smaller size, its head carried low and forward over a thick neck, on wide hooves.
        /// It is a trotter: before a sleigh it only breaks into a gallop where an elk of its size would long have.
        /// </summary>
        internal static CritterShape Reindeer(CritterShape elk, float size, float headTop)
        {
            CritterShape s = elk.Scaled(CritterKind.Reindeer, size, headTop);
            s.NeckPitch = 24f;
            s.HeadDown = 26f;
            s.PawToe = 0.085f;
            s.PawHeel = 0.045f;
            s.PawWidth = 0.12f;
            s.WalkTop = 1.4f;
            s.TrotFrom = 2f;
            s.TrotTop = 6.2f;
            s.GallopFrom = 7.2f;
            Gaits(s,
                new[] { 0.66f, 0.46f, 0.36f },
                new[] { 0.55f, 0.92f, 1.1f },
                new[] { 0.75f, 1.5f, 1.8f },
                new[] { 0.12f, 0.22f, 0.3f },
                new[] { 0.013f, 0.035f, 0.07f });
            return s;
        }

        /// <summary>
        /// The moose: a head taller than an elk, on stilts of legs, deep in the chest and high over the shoulders, its
        /// short neck carried low with the long head out in front. In metres as it stands, not a scaled elk.
        /// Its trot is long and high; it breaks into a gallop late.
        /// </summary>
        internal static CritterShape Moose()
        {
            var s = new CritterShape
            {
                Kind = CritterKind.Moose,
                Scale = 1.25f,
                SpineHeight = 1.53f,
                Belly = 0.47f,
                NeckBase = new Vec3(0f, 0.2f, 0.98f),
                NeckLength = 0.6f,
                NeckPitch = 12f,
                HeadDown = 24f,
                HeadTop = 0.92f,
                NeckYaw = 45f,
                HeadYaw = 60f,
                GrazeNeck = 60f,
                GrazeHead = 66f,
                TailSocket = new Vec3(0f, 0.18f, -1.16f),
                TailBase = 0.12f,
                TailHang = 62f,
                TailRadius = 0.05f,
                EarSocket = new Vec3(0.14f, 0.15f, -0.08f),
                EarLength = 0.31f,
                FrontSocket = new Vec3(0.23f, -0.16f, 0.74f),
                HindSocket = new Vec3(0.22f, -0.08f, -0.76f),
                FrontUpper = 0.68f,
                FrontLower = 0.74f,
                HindUpper = 0.7f,
                HindLower = 0.8f,
                PawToe = 0.115f,
                PawHeel = 0.06f,
                PawWidth = 0.14f,
                FrontKnee = 1f,
                HindKnee = -1f,
                WalkTop = 1.7f,
                TrotFrom = 2.7f,
                TrotTop = 7f,
                GallopFrom = 8.5f,
                MaxRate = 3f,
                Flex = 6f,
                GallopDrop = 0.09f
            };
            Gaits(s,
                new[] { 0.66f, 0.48f, 0.38f },
                new[] { 0.8f, 1.25f, 1.55f },
                new[] { 0.7f, 1.3f, 1.55f },
                new[] { 0.18f, 0.3f, 0.4f },
                new[] { 0.018f, 0.045f, 0.08f });
            SetGallop(s, 0.5f, 0.6f, 0f, 0.1f);
            return s;
        }

        /// <summary>The bear: round and low, short strong legs, a short neck.</summary>
        internal static CritterShape Bear()
        {
            var s = new CritterShape
            {
                Kind = CritterKind.Bear,
                Scale = 1f,
                SpineHeight = 0.66f,
                Belly = 0.41f,
                NeckBase = new Vec3(0f, 0.12f, 0.7f),
                NeckLength = 0.22f,
                NeckPitch = 25f,
                HeadDown = 10f,
                HeadTop = 0.33f,
                NeckYaw = 40f,
                HeadYaw = 60f,
                GrazeNeck = 45f,
                GrazeHead = 60f,
                TailSocket = new Vec3(0f, 0.18f, -0.72f),
                TailBase = 0.1f,
                TailHang = 40f,
                TailRadius = 0.08f,
                FrontSocket = new Vec3(0.24f, -0.1f, 0.44f),
                HindSocket = new Vec3(0.24f, -0.08f, -0.46f),
                FrontUpper = 0.3f,
                FrontLower = 0.3f,
                HindUpper = 0.33f,
                HindLower = 0.3f,
                PawToe = 0.25f,
                PawHeel = 0.09f,
                PawWidth = 0.22f,
                FrontKnee = -1f,
                HindKnee = 1f,
                WalkTop = 1.3f,
                TrotFrom = 2.2f,
                TrotTop = 3.6f,
                GallopFrom = 5f,
                MaxRate = 4f,
                Flex = 15f,
                GallopDrop = 0.03f
            };
            Gaits(s,
                new[] { 0.66f, 0.5f, 0.36f },
                new[] { 0.4f, 0.5f, 0.6f },
                new[] { 0.85f, 1.7f, 2.2f },
                new[] { 0.09f, 0.13f, 0.2f },
                new[] { 0.012f, 0.03f, 0.07f });
            SetGallop(s, 0.5f, 0.58f, 0f, 0.08f);
            return s;
        }

        /// <summary>The snow fox: small and light, a long brush of a tail in three bones.</summary>
        internal static CritterShape Fox()
        {
            var s = new CritterShape
            {
                Kind = CritterKind.Fox,
                Scale = 1f,
                SpineHeight = 0.33f,
                Belly = 0.14f,
                NeckBase = new Vec3(0f, 0.06f, 0.32f),
                NeckLength = 0.13f,
                NeckPitch = 50f,
                HeadDown = 10f,
                HeadTop = 0.17f,
                NeckYaw = 50f,
                HeadYaw = 60f,
                GrazeNeck = 50f,
                GrazeHead = 70f,
                TailSocket = new Vec3(0f, 0.06f, -0.32f),
                TailBase = 0.16f,
                TailMid = 0.16f,
                TailTip = 0.16f,
                TailHang = 30f,
                TailRadius = 0.095f,
                FrontSocket = new Vec3(0.08f, -0.08f, 0.26f),
                HindSocket = new Vec3(0.08f, -0.05f, -0.25f),
                FrontUpper = 0.15f,
                FrontLower = 0.13f,
                HindUpper = 0.17f,
                HindLower = 0.15f,
                PawToe = 0.06f,
                PawHeel = 0.02f,
                PawWidth = 0.06f,
                FrontKnee = 1f,
                HindKnee = -1f,
                WalkTop = 0.7f,
                TrotFrom = 1.1f,
                TrotTop = 5.5f,
                GallopFrom = 7.5f,
                MaxRate = 5.5f,
                Flex = 10f,
                GallopDrop = 0.025f
            };
            Gaits(s,
                new[] { 0.66f, 0.48f, 0.36f },
                new[] { 0.18f, 0.26f, 0.38f },
                new[] { 1.2f, 2.6f, 3f },
                new[] { 0.04f, 0.07f, 0.1f },
                new[] { 0.006f, 0.014f, 0.03f });
            SetGallop(s, 0.5f, 0.6f, 0f, 0.1f);
            return s;
        }

        /// <summary>
        /// The dog: the fox's frame at a sturdier size, its head carried high on a longer neck, and a shorter tail that
        /// stands up and wags (CritterPose).
        /// </summary>
        internal static CritterShape Dog(CritterShape fox, float size, float headTop)
        {
            CritterShape s = fox.Scaled(CritterKind.Dog, size, headTop);
            s.NeckLength = 0.21f;
            s.NeckPitch = 62f;
            s.HeadDown = 4f;
            s.TailBase = 0.14f;
            s.TailMid = 0.13f;
            s.TailTip = 0.12f;
            s.TailRadius = 0.05f;
            s.TailHang = -14f;
            return s;
        }

        private static void SetGallop(CritterShape s, float frontL, float frontR, float hindL, float hindR)
        {
            s.GallopOffset[0] = frontL;
            s.GallopOffset[1] = frontR;
            s.GallopOffset[2] = hindL;
            s.GallopOffset[3] = hindR;
        }
    }

    /// <summary>The shared quadruped rig: its bones, its legs and each kind's shape.</summary>
    public static class CritterRig
    {
        public const int BoneCount = 19;
        public const int LegCount = 4;
        public const int TailBones = 3;

        /// <summary>An elk cow is a bull at this size, without antlers (her head tops out at her ears).</summary>
        public const float CowScale = 0.92f;
        private const float CowHeadTop = 0.25f;

        private static readonly CritterShape ElkBullShape = CritterShape.Elk();
        private static readonly CritterShape ElkCowShape = ElkBullShape.Scaled(CritterKind.ElkCow, CowScale, CowHeadTop);

        /// <summary>A reindeer's size against a bull elk's.</summary>
        public const float ReindeerScale = 0.86f;
        private const float ReindeerHeadTop = 0.98f;

        private static readonly CritterShape BearShape = CritterShape.Bear();
        private static readonly CritterShape FoxShape = CritterShape.Fox();
        private static readonly CritterShape ReindeerShape = CritterShape.Reindeer(ElkBullShape, ReindeerScale, ReindeerHeadTop);
        private static readonly CritterShape MooseShape = CritterShape.Moose();

        /// <summary>The dog's size against the fox's.</summary>
        public const float DogScale = 1.45f;
        private const float DogHeadTop = 0.24f;
        private static readonly CritterShape DogShape = CritterShape.Dog(FoxShape, DogScale, DogHeadTop);

        public static CritterShape Shape(CritterKind kind)
        {
            switch (kind)
            {
                case CritterKind.ElkBull: return ElkBullShape;
                case CritterKind.ElkCow: return ElkCowShape;
                case CritterKind.Bear: return BearShape;
                case CritterKind.Reindeer: return ReindeerShape;
                case CritterKind.Moose: return MooseShape;
                case CritterKind.Dog: return DogShape;
                default: return FoxShape;
            }
        }

        /// <summary>-1 for a left leg, +1 for a right one.</summary>
        public static float Side(int leg)
        {
            return (leg & 1) == 0 ? -1f : 1f;
        }

        public static bool IsFront(int leg)
        {
            return leg < 2;
        }

        public static CritterBone Upper(int leg)
        {
            switch (leg)
            {
                case 0: return CritterBone.FrontUpperL;
                case 1: return CritterBone.FrontUpperR;
                case 2: return CritterBone.HindUpperL;
                default: return CritterBone.HindUpperR;
            }
        }

        public static CritterBone Lower(int leg)
        {
            switch (leg)
            {
                case 0: return CritterBone.FrontLowerL;
                case 1: return CritterBone.FrontLowerR;
                case 2: return CritterBone.HindLowerL;
                default: return CritterBone.HindLowerR;
            }
        }

        public static CritterBone Paw(int leg)
        {
            switch (leg)
            {
                case 0: return CritterBone.FrontPawL;
                case 1: return CritterBone.FrontPawR;
                case 2: return CritterBone.HindPawL;
                default: return CritterBone.HindPawR;
            }
        }

        public static CritterBone Tail(int index)
        {
            return index <= 0 ? CritterBone.TailBase : index == 1 ? CritterBone.TailMid : CritterBone.TailTip;
        }

        /// <summary>The bone an ear turns on, for a kind with EarLength (side -1 left, +1 right): the outer tail bones, which only a fox's brush uses.</summary>
        public static CritterBone Ear(int side)
        {
            return side < 0 ? CritterBone.TailMid : CritterBone.TailTip;
        }
    }
}
