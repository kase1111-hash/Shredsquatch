using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// One sleigh as it is seen: the sleigh, its team in one skin, the people on its benches, and its lamps' glow
    /// (LightShowLamps draws it). SleighDirector says where along its line it is; this stands every piece on the snow. The
    /// object itself is only moved, never turned. Its colliders are triggers that snowballs find: running into it is the
    /// director's to judge. Nothing allocated a frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SleighOutfit : MonoBehaviour, IShotTarget, IMovingTarget
    {
        private const float SnortSeconds = 1.4f;

        private readonly SleighRider[] _riders = new SleighRider[SleighRig.Seats];

        private SleighDirector _director;
        private SleighBodies.Set _set;
        private Transform _sleigh;
        private MeshRenderer _drawn;
        private SkinnedMeshRenderer _skin;
        private Transform[] _bones;
        private BoxCollider _box;
        private BoxCollider[] _pairBoxes;
        private LightShowGlowSource _glow;
        private SleighTeamPose _pose;
        private SleighFrame _frame;
        private SleighFrame[] _deer, _pairs;
        private float _yaw, _turn, _alertUntil;
        private bool _snap;

        public bool IsShown { get; private set; }
        public int Pairs => _pose != null ? _pose.Pairs : 0;
        public Vector3 Velocity { get; private set; }
        public bool GoesLikeABoard => false;

        /// <summary>The way it faces (radians about up from +z), and how fast that turns.</summary>
        public float Yaw => _yaw;
        public float TurnRate => _turn;

        internal int RiderCount => _riders.Length;
        internal SleighRider RiderAt(int i) => _riders[i];
        internal SleighTeamPose Team => _pose;

        /// <summary>In this object's space: the sleigh's own frame, and a pair's.</summary>
        internal SleighFrame Frame => _frame;
        internal SleighFrame PairFrame(int pair) => _pairs[pair];
        internal SleighFrame DeerFrame(int deer) => _deer[deer];

        internal void Build(SleighDirector director, SleighBodies.Set set, Material material, bool shadows)
        {
            _director = director;
            _set = set;
            gameObject.layer = 0;

            var sleigh = new GameObject("Sleigh");
            _sleigh = sleigh.transform;
            _sleigh.SetParent(transform, false);
            sleigh.AddComponent<MeshFilter>().sharedMesh = set.Sleigh;
            _drawn = sleigh.AddComponent<MeshRenderer>();
            _drawn.sharedMaterial = material;
            _drawn.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            _drawn.receiveShadows = shadows;
            _box = sleigh.AddComponent<BoxCollider>();
            _box.isTrigger = true;
            _box.center = new Vector3(0f, 1.05f, 0f);
            _box.size = new Vector3(2f * SleighRules.SleighHalfWidth, 2.1f, 2f * SleighRules.SleighHalfLength);

            _pose = new SleighTeamPose(set.Pairs);
            var names = new string[SleighRig.BoneCount(set.Pairs)];
            for (int i = 0; i < names.Length; i++) names[i] = "Bone " + i;
            _skin = SkinnedBodyBuilder.CreateRenderer(transform, names, shadows, out _, out _bones);
            _skin.sharedMesh = set.Team;
            _skin.sharedMaterial = material;
            _skin.localBounds = SleighBodies.TeamBounds(set.Pairs);

            _deer = new SleighFrame[_pose.Deer];
            _pairs = new SleighFrame[set.Pairs];
            _pairBoxes = new BoxCollider[set.Pairs];
            for (int i = 0; i < _pairBoxes.Length; i++)
            {
                var pair = new GameObject("Pair " + i);
                pair.transform.SetParent(transform, false);
                _pairBoxes[i] = pair.AddComponent<BoxCollider>();
                _pairBoxes[i].isTrigger = true;
                _pairBoxes[i].center = new Vector3(0f, 0.85f, 0.1f);
                _pairBoxes[i].size = new Vector3(2f * SleighRules.PairHalfWidth, 1.7f, 2f * SleighRules.PairHalfLength);
            }
            for (int i = 0; i < _riders.Length; i++) _riders[i] = new SleighRider(_sleigh, i);

            ShowLamp[] lamps = set.Model.Lamps;
            if (lamps.Length > 0) _glow = LightShowGlowSource.Add(gameObject, lamps.Length, 4f);
            Show(false);
        }

        /// <summary>A new ride: everybody has a seat already. Drawn from the first Stand on.</summary>
        internal void Begin()
        {
            _pose.Reset();
            _snap = true;
            _turn = _alertUntil = 0f;
            gameObject.SetActive(true);
            Show(false);
        }

        internal void Leave()
        {
            for (int i = 0; i < _riders.Length; i++) _riders[i].Leave();
            Show(false);
            gameObject.SetActive(false);
        }

        internal void Shift(Vector3 delta) => transform.position += delta;

        private void Show(bool shown)
        {
            IsShown = shown;
            _drawn.enabled = _skin.enabled = _box.enabled = shown;
            for (int i = 0; i < _pairBoxes.Length; i++) _pairBoxes[i].enabled = shown;
            if (_glow != null) _glow.enabled = shown;
            for (int i = 0; i < _riders.Length; i++) _riders[i].Body.gameObject.SetActive(shown && _riders[i].IsIn);
        }

        /// <summary>
        /// One frame: every piece on the snow where the ride has it by now. False, and nothing seen, while the snow under
        /// any of it is not built.
        /// </summary>
        internal bool Stand(TerrainGenerator terrain, SleighDrive drive, float dt, float now)
        {
            SleighPath path = drive.Path;
            double z = drive.Z;
            bool stands = On(terrain, path, z, 0f, Vector3.zero, out Vector3 origin);
            if (stands)
            {
                stands = Footing(terrain, path, path.Along(z, SleighRig.RunnerBack * 0.8), path.Along(z, SleighRig.RunnerFront * 0.8), 0f, origin, 0.55f, out _frame);
                for (int p = 0; p < _pairs.Length && stands; p++)
                {
                    double at = path.Along(z, SleighRig.PairAt(p)), back = path.Along(at, -SleighRig.DeerReach), front = path.Along(at, SleighRig.DeerReach);
                    stands = Footing(terrain, path, back, front, -SleighRig.DeerSide, origin, 0.5f, out _deer[2 * p])
                        && Footing(terrain, path, back, front, SleighRig.DeerSide, origin, 0.5f, out _deer[2 * p + 1]);
                    if (stands) _pairs[p] = Between(_deer[2 * p], _deer[2 * p + 1]);
                }
            }
            if (stands != IsShown) Show(stands);
            if (!stands) return false;

            float yaw = _frame.Yaw;
            if (!_snap && dt > 0f) _turn = Mathf.Lerp(_turn, Lake.SkaterRules.Wrap(yaw - _yaw) / dt, 1f - Mathf.Exp(-5f * dt));
            _snap = false;
            _yaw = yaw;
            Velocity = ToUnity(_frame.Forward) * drive.Speed;

            transform.position = origin;
            Place(_sleigh, _frame);
            for (int p = 0; p < _pairs.Length; p++) Place(_pairBoxes[p].transform, _pairs[p]);

            // They look round at a rider beside them
            Vector3 to = _director.RiderPosition - (origin + ToUnity(_pairs[0].At));
            float toward = Lake.SkaterRules.Wrap(Mathf.Atan2(to.x, to.z) - yaw);
            float look = to.sqrMagnitude < 30f * 30f && Mathf.Abs(toward) < 2.2f ? Mathf.Clamp(toward, -0.7f, 0.7f) : 0f;
            float alert = now < _alertUntil ? 1f : drive.Stage == SleighStage.Waiting ? 0.25f : 0f;
            _pose.Step(dt, drive.Speed, _turn, look, alert);
            _pose.Solve(_frame, _deer, _pairs);
            for (int i = 0; i < _bones.Length; i++)
            {
                _bones[i].localPosition = ToUnity(_pose.Position[i]);
                _bones[i].localRotation = Quaternion.LookRotation(ToUnity(_pose.Front[i]), ToUnity(_pose.Axis[i]));
            }
            // Only the lines are ever drawn out
            for (int i = _pose.Link(0); i < _bones.Length; i++) _bones[i].localScale = new Vector3(1f, _pose.Stretch[i], 1f);

            for (int i = 0; i < _riders.Length; i++) if (_riders[i].IsIn) _riders[i].Pose(_director.RiderPosition, yaw, dt, now);
            Glow();
            return true;
        }

        private void Glow()
        {
            if (_glow == null) return;
            ShowLamp[] lamps = _set.Model.Lamps;
            for (int i = 0; i < lamps.Length; i++)
            {
                ShowLamp lamp = lamps[i];
                lamp.At = _frame.Point(lamp.At);
                if (lamp.OnSnow)
                {
                    // The snow under it leans as the sleigh does
                    Vec3 up = _frame.Up;
                    lamp.SlopeX = -up.X / up.Y;
                    lamp.SlopeZ = -up.Z / up.Y;
                }
                _glow.Turn(i, lamp);
            }
        }

        #region On the snow

        // The snow at a place on the line, aside metres to the right of it going down it
        private static bool On(TerrainGenerator terrain, SleighPath path, double z, float aside, Vector3 origin, out Vector3 at)
        {
            double x = path.X(z), across = path.X(z + 0.5) - path.X(z - 0.5), length = Math.Sqrt(1 + across * across);
            at = new Vector3((float)(x + aside / length), 0f, CourseOrigin.WorldZ(z - aside * across / length));
            bool there = terrain.TryGetSurfaceHeight(at.x, at.z, out float height);
            at.y = height;
            at -= origin;
            return there;
        }

        private static bool Footing(TerrainGenerator terrain, SleighPath path, double back, double front, float aside, Vector3 origin, float middle, out SleighFrame frame)
        {
            frame = default;
            if (!On(terrain, path, back, aside, origin, out Vector3 a) || !On(terrain, path, front, aside, origin, out Vector3 b)) return false;
            frame = SleighFrame.Along(new Vec3(a.x, a.y, a.z), new Vec3(b.x, b.y, b.z), middle);
            return true;
        }

        private static SleighFrame Between(in SleighFrame a, in SleighFrame b)
        {
            Vec3 at = (a.At + b.At) * 0.5f, half = (a.Forward + b.Forward) * 0.25f;
            return SleighFrame.Along(at - half, at + half, 0.5f);
        }

        private static void Place(Transform piece, in SleighFrame frame)
        {
            piece.localPosition = ToUnity(frame.At);
            piece.localRotation = Quaternion.LookRotation(ToUnity(frame.Forward), ToUnity(frame.Up));
        }

        internal static Vector3 ToUnity(Vec3 v) => new Vector3(v.X, v.Y, v.Z);

        #endregion

        /// <summary>A throw found the sleigh or its team: nobody is hurt, cross or worth any points.</summary>
        public bool OnShot(ShotInfo shot)
        {
            if (!IsShown || _director == null) return false;
            Vector3 own = shot.Point - transform.position;
            bool team = Vector3.Dot(own - ToUnity(_frame.At), ToUnity(_frame.Forward)) > SleighRig.FirstPair - SleighRules.PairHalfLength - 0.3f;
            if (team) _alertUntil = Time.time + SnortSeconds;
            _director.HitBy(shot, team);
            return true;
        }

        internal void Startle(float now) => _alertUntil = now + SnortSeconds;
    }
}
