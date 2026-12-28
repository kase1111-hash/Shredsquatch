using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Lake;
using Shredsquatch.Procedural;
using Shredsquatch.Tracks;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// A team of sled dogs as it is seen, in one skin, with their lines: it runs, stands, sits or lies wherever a trail has it, and says
    /// where the sled behind it stands. It knows of nobody else on the slope, so any sled can have one: call Step once a frame. Its object is
    /// only moved, never turned; everything it hands out is in that object's space. Nothing allocated a frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DogTeam : MonoBehaviour
    {
        // How long a fright lasts, and how near what they watch has to be (s, m)
        private const float FrightSeconds = 1.4f, WatchRange = 30f;

        private DogTeamLook _look;
        private DogTeamStance _stance;
        private DogTeamPose _pose;
        private SkinnedMeshRenderer _skin;
        private Transform[] _bones;
        private bool _snap;
        private float _fright;

        public DogTeamLook Look => _look;
        public int Dogs => _look.Dogs;
        public int Rows => _look.Rows;
        public bool IsShown { get; private set; }

        /// <summary>What they do while they stand, how impatient they are to be off (0 to 1), and what they turn their heads to.</summary>
        public DogRest Rest { get; set; }
        public float Eager { get; set; }
        public Vector3? Watched { get; set; }

        /// <summary>Over a lip: they stretch out and do not run on air.</summary>
        public bool Airborne { get; set; }

        /// <summary>The way the sled faces (radians about up from +z), how fast that turns, and how fast it all goes (m/s).</summary>
        public float Yaw { get; private set; }
        public float TurnRate { get; private set; }
        public float Speed { get; private set; }

        /// <summary>The sled's own frame, a row's middle, a dog's.</summary>
        public SleighFrame SledFrame => _stance.Sled;
        public SleighFrame RowFrame(int row) => _stance.Row[row];
        public SleighFrame DogFrame(int dog) => _stance.Dog[dog];

        /// <summary>The poses themselves (for tests).</summary>
        internal DogTeamPose Pose => _pose;

        /// <summary>A team of this look on an object of its own. material: LightShowBodies.MaterialOf(terrain.PlainMaterial).</summary>
        public static DogTeam Create(Transform parent, DogTeamBodies bodies, in DogTeamLook look, Material material, bool shadows)
        {
            var body = new GameObject("Dog team");
            body.transform.SetParent(parent, false);
            return Add(body, bodies, look, material, shadows);
        }

        /// <summary>The same on an object there is already: it is moved to where the sled stands from the first Step on.</summary>
        public static DogTeam Add(GameObject to, DogTeamBodies bodies, in DogTeamLook look, Material material, bool shadows)
        {
            DogTeam team = to.AddComponent<DogTeam>();
            team.Build(bodies, look, material, shadows);
            return team;
        }

        private void Build(DogTeamBodies bodies, in DogTeamLook look, Material material, bool shadows)
        {
            _look = look;
            _stance = new DogTeamStance(look.Dogs, look.Loose);
            _pose = new DogTeamPose(look);
            var names = new string[look.BoneCount];
            for (int i = 0; i < names.Length; i++) names[i] = "Bone " + i;
            _skin = SkinnedBodyBuilder.CreateRenderer(transform, names, shadows, out _, out _bones);
            _skin.sharedMesh = bodies.Team(look);
            _skin.sharedMaterial = material;
            _skin.localBounds = DogTeamBodies.TeamBounds(look);
            Begin();
        }

        /// <summary>At the start of something new: nobody seen until the first Step, and nothing left of the last one.</summary>
        public void Begin()
        {
            _pose.Reset();
            _snap = true;
            _fright = 0f;
            Rest = DogRest.Stand;
            Eager = TurnRate = Speed = 0f;
            Watched = null;
            Airborne = false;
            Hide();
        }

        public void Hide()
        {
            IsShown = false;
            _skin.enabled = false;
        }

        /// <summary>
        /// One frame: everybody where the trail has them by now, going at a speed (m/s). False, and nothing seen, while the snow under any of
        /// them is not built.
        /// </summary>
        public bool Step(float dt, float speed, IDogTrail trail)
        {
            if (!_stance.Stand(trail))
            {
                Hide();
                return false;
            }
            if (!IsShown)
            {
                IsShown = true;
                _skin.enabled = true;
            }
            transform.SetPositionAndRotation(new Vector3(_stance.X, _stance.Y, _stance.Z), Quaternion.identity);

            float yaw = _stance.Sled.Yaw;
            if (!_snap && dt > 0f) TurnRate = Mathf.Lerp(TurnRate, SkaterRules.Wrap(yaw - Yaw) / dt, 1f - Mathf.Exp(-5f * dt));
            _snap = false;
            Yaw = yaw;
            Speed = speed;
            _fright = Mathf.Max(0f, _fright - dt);

            for (int i = 0; i < _look.Dogs; i++)
            {
                _pose.Dog(i).Step(dt, new DogMotion
                {
                    Speed = speed, TurnRate = TurnRate, Eager = Mathf.Max(Eager, _fright > 0f ? 1f : 0f), Rest = _fright > 0f ? DogRest.Stand : Rest, Airborne = Airborne, LookYaw = LookOf(i)
                });
            }
            _pose.Solve(_stance);
            int lines = _look.Loose ? _bones.Length : _pose.Line(0);
            for (int i = 0; i < _bones.Length; i++)
            {
                _bones[i].SetLocalPositionAndRotation(SleighOutfit.ToUnity(_pose.Position[i]),
                    Quaternion.LookRotation(SleighOutfit.ToUnity(_pose.Front[i]), SleighOutfit.ToUnity(_pose.Axis[i])));
                // Only the lines are ever drawn out
                if (i >= lines) _bones[i].localScale = new Vector3(1f, _pose.Stretch[i], 1f);
            }
            return true;
        }

        private float LookOf(int dog)
        {
            if (!Watched.HasValue) return 0f;
            SleighFrame frame = _stance.Dog[dog];
            Vector3 to = Watched.Value - (transform.position + SleighOutfit.ToUnity(frame.At));
            float toward = SkaterRules.Wrap(Mathf.Atan2(to.x, to.z) - frame.Yaw);
            return to.sqrMagnitude < WatchRange * WatchRange && Mathf.Abs(toward) < 2.2f ? Mathf.Clamp(toward, -0.9f, 0.9f) * (0.75f + 0.05f * dog) : 0f;
        }

        /// <summary>Somebody ran into them, or threw at them: up on their feet and hopping, for a moment.</summary>
        public void Startle() => _fright = FrightSeconds;

        /// <summary>The world moved (CourseOrigin.Shifted); before the next Step only what is seen has to go with it.</summary>
        public void Shift(Vector3 delta) => transform.position += delta;

        /// <summary>The prints of the first pair's feet that came down this frame: whoever follows goes over them anyway.</summary>
        public void LeavePrints(SnowTrackSystem tracks, float life)
        {
            if (!IsShown || Airborne) return;
            CritterSize size = CritterSize.Of(CritterKind.Dog);
            for (int d = Mathf.Max(0, 2 * (Rows - 1)); d < _look.Dogs; d++)
            {
                DogPose pose = _pose.Dog(d);
                for (int i = 0; i < pose.FootfallCount; i++)
                {
                    tracks.Stamp(transform.position + SleighOutfit.ToUnity(_stance.Dog[d].Point(pose.Footfall(i))), _stance.Dog[d].Yaw, size.PrintLength, size.PrintWidth,
                        TrackKind.Print, 0.6f, life);
                }
            }
        }
    }
}
