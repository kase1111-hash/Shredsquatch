using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Tracks;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// One of the slope's sleighs as it is seen: behind reindeer (ReindeerOutfit) or huskies (DogSledOutfit). SleighDirector says where along
    /// its line it is; this stands every piece on the snow. The object itself is only moved, never turned. Its colliders are triggers
    /// that snowballs find: running into it is the director's to judge.
    /// </summary>
    [DisallowMultipleComponent]
    public abstract class SleighOutfit : MonoBehaviour, IShotTarget, IMovingTarget
    {
        protected SleighDirector Director { get; private set; }

        public bool IsShown { get; protected set; }
        public abstract int Pairs { get; }
        public Vector3 Velocity { get; protected set; }
        public bool GoesLikeABoard => false;

        /// <summary>The way it faces (radians about up from +z), and how fast that turns.</summary>
        public float Yaw { get; protected set; }
        public float TurnRate { get; protected set; }

        /// <summary>How much room it takes.</summary>
        internal abstract SleighShape Shape { get; }

        internal abstract int RiderCount { get; }
        internal abstract SleighRider RiderAt(int i);

        /// <summary>In this object's space: the sleigh's own frame, and a pair's.</summary>
        internal abstract SleighFrame Frame { get; }
        internal abstract SleighFrame PairFrame(int pair);

        /// <summary>A new ride: everybody has a seat already. Drawn from the first Stand on.</summary>
        internal abstract void Begin();

        internal abstract void Leave();

        /// <summary>
        /// One frame: every piece on the snow where the ride has it by now. False, and nothing seen, while the snow under
        /// any of it is not built.
        /// </summary>
        internal abstract bool Stand(TerrainGenerator terrain, SleighDrive drive, float dt, float now);

        /// <summary>The feet that came down this frame.</summary>
        internal abstract void LeavePrints(SnowTrackSystem tracks, float life);

        /// <summary>Somebody ran into the team, or threw at it.</summary>
        internal abstract void Startle(float now);

        internal void Shift(Vector3 delta) => transform.position += delta;

        /// <summary>Whose it is, before anything is built.</summary>
        protected void Take(SleighDirector director)
        {
            Director = director;
            gameObject.layer = 0;
        }

        /// <summary>A box that throws find, and nobody stands against: round a piece's own middle, y high and z ahead, half as wide and long as given.</summary>
        protected static BoxCollider Box(GameObject piece, float y, float z, float halfWidth, float height, float halfLength)
        {
            BoxCollider box = piece.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, y, z);
            box.size = new Vector3(2f * halfWidth, height, 2f * halfLength);
            return box;
        }

        /// <summary>A throw found the sleigh or its team: nobody is hurt, cross or worth any points.</summary>
        public bool OnShot(ShotInfo shot)
        {
            if (!IsShown || Director == null) return false;
            Vector3 own = shot.Point - transform.position;
            // The team begins half a pair before the first pair's middle
            bool team = Vector3.Dot(own - ToUnity(Frame.At), ToUnity(Frame.Forward)) > Shape.TeamFrom - 0.3f;
            if (team) Startle(Time.time);
            Director.HitBy(shot, team);
            return true;
        }

        internal static void Place(Transform piece, in SleighFrame frame)
        {
            piece.localPosition = ToUnity(frame.At);
            piece.localRotation = Quaternion.LookRotation(ToUnity(frame.Forward), ToUnity(frame.Up));
        }

        internal static Vector3 ToUnity(Vec3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
