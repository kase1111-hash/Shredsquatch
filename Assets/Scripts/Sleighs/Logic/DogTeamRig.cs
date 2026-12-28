using Shredsquatch.Art;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// The bones of a sled dog. As with the other animals every bone's own +Y runs along it from its joint and +Z is its front:
    /// hips and chest meet at the middle of the spine, +Y up the back and +Z toward the head; the neck's +Z is its throat, the head's
    /// its snout; a leg's +Y runs down to the next joint, the lower leg's to the sole, and its foot is part of it.
    /// </summary>
    public enum DogBone
    {
        Hips,
        Chest,
        Neck,
        Head,
        TailRoot,
        TailEnd,
        FrontUpperL,
        FrontUpperR,
        HindUpperL,
        HindUpperR,
        FrontLowerL,
        FrontLowerR,
        HindLowerL,
        HindLowerR
    }

    /// <summary>What a sled dog looks like.</summary>
    public enum DogCoat
    {
        Grey,
        Black,
        Copper,
        Pale,
        Sable,
        /// <summary>No husky: the sandy one with hanging ears and a red kerchief (WildlifeArt.Dog), for a team that is led by it.</summary>
        Sandy
    }

    /// <summary>
    /// A dogsled and its team as numbers (metres): what the art is built to (DogSledArt, HuskyArt), where the musher stands and holds on,
    /// where the dogs go and where their lines are tied. The sled's own space has the middle of its runners at the origin on the snow and
    /// its team before it (+Z).
    /// </summary>
    public static class DogTeamRig
    {
        public const int DogBones = (int)DogBone.HindLowerR + 1;

        /// <summary>A dog's proportions are those of the one dog there is on the mountain besides.</summary>
        public static CritterShape Dog => CritterRig.Shape(CritterKind.Dog);

        public static int Upper(int leg) => (int)DogBone.FrontUpperL + leg;
        public static int Lower(int leg) => (int)DogBone.FrontLowerL + leg;

        #region The sled

        /// <summary>The runners: how far apart, where they lie on the snow, and how wide they are.</summary>
        public const float RunnerHalf = 0.27f, RunnerBack = -1.3f, RunnerFront = 0.85f, RunnerWidth = 0.05f;

        /// <summary>From the middle to the very back, and to the front of its bow.</summary>
        public const float Back = 1.35f, Bow = 1.32f;

        /// <summary>Where the snow is asked for under it, behind and ahead of the middle.</summary>
        public const float Reach = 0.9f;

        /// <summary>The boards on the runners' ends that the musher stands on: their tops, and the middle of the boots along them.</summary>
        public const float BoardY = 0.085f, BoardZ = -0.98f;

        /// <summary>The handlebar: where a hand holds it (its x to the right).</summary>
        public const float GripX = 0.17f, GripY = 1.0f, GripZ = -0.52f;

        /// <summary>Where the gangline is hooked in, under the bow.</summary>
        public static readonly Vec3 Hitch = new Vec3(0f, 0.2f, 1.2f);

        #endregion

        #region The team

        /// <summary>The dogs: pairs this far either side of the line, the first this far before the sled, the next so far before that, and from there to its noses.</summary>
        public const float DogSide = 0.34f, FirstPair = 2.85f, PairPitch = 1.75f, Nose = 0.78f;

        /// <summary>From a dog's middle to its feet before and behind, where its height over the snow is asked for.</summary>
        public const float DogReach = 0.36f;

        /// <summary>The most dogs a team has, and so the most rows.</summary>
        public const int MostDogs = 8, MostRows = MostDogs / 2;

        /// <summary>The dogs of a team on the slope; two fewer on a phone.</summary>
        public static int Dogs(bool light) => light ? 4 : 6;

        /// <summary>Two to a row; one that is left over runs alone at the front.</summary>
        public static int Rows(int dogs) => (dogs + 1) / 2;

        public static int RowOf(int dog) => dog / 2;

        /// <summary>How far to the right of the line a dog runs.</summary>
        public static float SideOf(int dog, int dogs) => dog == dogs - 1 && (dogs & 1) != 0 ? 0f : (dog & 1) == 0 ? -DogSide : DogSide;

        /// <summary>The one that leads: at the front, on the left or alone.</summary>
        public static int Leader(int dogs) => (dogs & 1) != 0 ? dogs - 1 : dogs - 2;

        /// <summary>The middle of a row, before the sled's.</summary>
        public static float RowAt(int row) => FirstPair + row * PairPitch;

        #endregion

        #region Lines

        /// <summary>For each row: the gangline to behind it, and on to its necks (at the front, what couples the two leaders), a tug and a neck line for each dog.</summary>
        public const int LinesPerRow = 6;
        public const int LineToRow = 0, LineOn = 1, TugLeft = 2, NeckLeft = 4;

        public static int BoneCount(int dogs, bool loose) => dogs * DogBones + (loose ? 0 : Rows(dogs) * LinesPerRow);

        /// <summary>On a row's own middle: the gangline's rings behind the dogs and between their necks.</summary>
        public static readonly Vec3 RearRing = new Vec3(0f, 0.3f, -0.86f), NeckRing = new Vec3(0f, 0.34f, 0.26f);

        /// <summary>On a dog: its harness's ring over the tail (DogBone.Hips) and its collar's (DogBone.Neck).</summary>
        public static readonly Vec3 TugRing = new Vec3(0f, 0.15f, -0.4f), CollarRing = new Vec3(0f, 0.05f, 0.13f);

        #endregion
    }

    /// <summary>
    /// One team: how many dogs, which, and in what colour. Two with the same look share a mesh (DogTeamBodies).
    /// </summary>
    public struct DogTeamLook : System.IEquatable<DogTeamLook>
    {
        public int Dogs;

        /// <summary>A roll for the coats.</summary>
        public int Roll;

        /// <summary>What the harness and the boots are made of.</summary>
        public ShowPaint Colour;

        /// <summary>Simpler shapes, for phones.</summary>
        public bool Light;

        /// <summary>In no harness and on no line: at rest beside a sled.</summary>
        public bool Loose;

        /// <summary>A leader of a coat of its own (Leader); else it is dealt like the others'.</summary>
        public bool OwnLeader;
        public DogCoat Leader;

        /// <summary>The leader has a bandage round a foreleg.</summary>
        public bool Hurt;

        public int Rows => DogTeamRig.Rows(Dogs);
        public int BoneCount => DogTeamRig.BoneCount(Dogs, Loose);

        /// <summary>Huskies of every coat, no two in a row alike.</summary>
        public DogCoat Coat(int dog)
        {
            if (OwnLeader && dog == DogTeamRig.Leader(Dogs)) return Leader;
            return (DogCoat)(((Roll & 0x7FFF) + dog * 2 + dog / 5) % (int)DogCoat.Sandy);
        }

        public bool Equals(DogTeamLook other)
        {
            return Dogs == other.Dogs && Roll == other.Roll && Colour == other.Colour && Light == other.Light && Loose == other.Loose
                && OwnLeader == other.OwnLeader && Leader == other.Leader && Hurt == other.Hurt;
        }

        public override bool Equals(object other) => other is DogTeamLook look && Equals(look);

        public override int GetHashCode()
        {
            return Dogs + 16 * Roll + 7919 * (int)Colour + (Light ? 1 << 20 : 0) + (Loose ? 1 << 21 : 0) + (OwnLeader ? 1 << 22 : 0) + ((int)Leader << 23) + (Hurt ? 1 << 27 : 0);
        }
    }
}
