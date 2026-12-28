using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// The dogsled among the slope's sleighs: a team of huskies (DogTeam) and a sled with a musher on its runners (DogSledBody), taken down
    /// the ride's line. Waiting they can hardly be held; when the ride is over they lie down where they are. Nothing allocated a frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DogSledOutfit : SleighOutfit
    {
        // This long after pulling up they sit, and then lie (s)
        private const float SitAfter = 2.5f, LieAfter = 7f;

        private readonly DogLineTrail _trail = new DogLineTrail();

        private DogTeam _team;
        private DogSledBody _sled;
        private BoxCollider _box;
        private BoxCollider[] _pairBoxes;
        private float _stood, _lastSpeed;

        public DogTeam Team => _team;
        public DogSledBody Sled => _sled;

        public override int Pairs => _team != null ? _team.Rows : 0;
        internal override SleighShape Shape => SleighShape.Of(SleighKind.Dogs);
        internal override int RiderCount => 1;
        internal override SleighRider RiderAt(int i) => _sled.Musher;
        internal override SleighFrame Frame => _team.SledFrame;
        internal override SleighFrame PairFrame(int pair) => _team.RowFrame(pair);

        internal void Build(SleighDirector director, DogTeamBodies bodies, in DogTeamLook look, Material material, bool shadows)
        {
            Take(director);
            _team = DogTeam.Add(gameObject, bodies, look, material, shadows);
            _sled = DogSledBody.Create(transform, bodies, look.Colour, look.Light, material, shadows);
            SleighShape shape = Shape;
            _box = Box(_sled.gameObject, 0.9f, -0.15f, shape.HalfWidth, 1.8f, shape.HalfLength);
            _pairBoxes = new BoxCollider[_team.Rows];
            for (int i = 0; i < _pairBoxes.Length; i++)
            {
                var pair = new GameObject("Pair " + i);
                pair.transform.SetParent(transform, false);
                _pairBoxes[i] = Box(pair, 0.42f, 0.08f, shape.PairHalfWidth, 0.85f, shape.PairHalfLength);
            }
            Show(false);
        }

        internal override void Begin()
        {
            _team.Begin();
            _stood = _lastSpeed = 0f;
            gameObject.SetActive(true);
            Show(false);
        }

        internal override void Leave()
        {
            _sled.StepOff();
            _team.Hide();
            Show(false);
            gameObject.SetActive(false);
        }

        private void Show(bool shown)
        {
            IsShown = shown;
            _sled.Show(shown);
            _box.enabled = shown;
            for (int i = 0; i < _pairBoxes.Length; i++) _pairBoxes[i].enabled = shown;
        }

        internal override bool Stand(TerrainGenerator terrain, SleighDrive drive, float dt, float now)
        {
            if (_line == null) _line = drive.Path.X;
            _trail.Begin(terrain, _line, drive.Z);

            bool over = drive.Stage == SleighStage.Standing;
            _stood = over ? _stood + dt : 0f;
            _team.Rest = _stood > LieAfter ? DogRest.Lie : _stood > SitAfter ? DogRest.Sit : DogRest.Stand;
            _team.Eager = drive.Stage == SleighStage.Waiting ? 1f : 0f;
            _team.Watched = Director.RiderPosition;
            bool stands = _team.Step(dt, drive.Speed, _trail);
            if (stands != IsShown) Show(stands);
            if (!stands) return false;

            Yaw = _team.Yaw;
            TurnRate = _team.TurnRate;
            SleighFrame frame = _team.SledFrame;
            Velocity = ToUnity(frame.Forward) * drive.Speed;
            _sled.Stand(frame);
            for (int p = 0; p < _pairBoxes.Length; p++) Place(_pairBoxes[p].transform, _team.RowFrame(p));

            // A kick to help them off, a boot on the brake to stop them and to hold them
            bool slower = drive.Speed < _lastSpeed - 0.2f * dt, slow = drive.Speed < 0.85f * drive.Pace;
            _lastSpeed = drive.Speed;
            float brake = drive.Stage != SleighStage.Going || slower ? 1f : 0f;
            _sled.StepMusher(frame, drive.Speed, TurnRate, slow && brake <= 0f ? 1f : 0f, brake, 0f, Director.RiderPosition, dt, now);
            return true;
        }

        // The path is the drive's own from the first ride to the last
        private System.Func<double, double> _line;

        internal override void LeavePrints(SnowTrackSystem tracks, float life) => _team.LeavePrints(tracks, life);

        internal override void Startle(float now) => _team.Startle();
    }
}
