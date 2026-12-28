using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Lake;
using Shredsquatch.Npc;
using Shredsquatch.Sleighs;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// One rival as it is seen: its team, its sled in its own colour and its musher. DogRaceRivals says where it is; this puts it on the snow there,
    /// leaves its runners' marks and tells where a rider has run into it. Nothing allocated a frame.
    /// </summary>
    internal sealed class DogRaceTeamBody : IDogTrail
    {
        /// <summary>Boxes a rider can meet: the sled and each row of dogs.</summary>
        public const int MostBoxes = 1 + DogTeamRig.MostRows;

        // Harness, sled, and who drives it (MusherLooks): green, purple and blue, each with a coat to match. Red is the rider's
        private static readonly ShowPaint[] Colours = { ShowPaint.Green, ShowPaint.Purple, ShowPaint.Blue };
        private static readonly int[] Mushers = { 2, 4, 1 };

        // A sled on one runner leans so far (degrees), and goes over and back this often (rad/s)
        private const float TipDegrees = 21f, TipRate = 2.1f;

        // A floor of planks over the snow is looked for from so high over it (m)
        private const float FloorUp = 1.6f, FloorDown = 0.3f;

        private readonly int _rival;
        private readonly DogLineTrail _way = new DogLineTrail();
        private readonly TerrainGenerator _terrain;
        private readonly RaycastHit[] _floors = new RaycastHit[6];
        private readonly bool _light;

        private DogTeam _team;
        private DogSledBody _sled;
        private bool _indoors;
        private int _stroke = -1;
        private float _tip, _push, _brake = 1f;

        /// <summary>line: the course's x at a z, for this rival.</summary>
        public DogRaceTeamBody(int rival, TerrainGenerator terrain, Func<double, double> line, bool light)
        {
            _rival = rival;
            _terrain = terrain;
            _light = light;
            _way.Begin(terrain, line, 0);
        }

        public DogTeam Team => _team;
        public DogSledBody Sled => _sled;
        public bool Made { get; private set; }
        public bool IsShown => _team != null && _team.IsShown;
        public int Boxes => _team != null ? 1 + _team.Rows : 0;

        /// <summary>Where it stands, and the frame of the sled (0) or of a row of dogs, measured from there.</summary>
        public Vector3 At => _team.transform.position;
        public SleighFrame Box(int box) => box == 0 ? _team.SledFrame : _team.RowFrame(box - 1);

        /// <summary>One piece of it a call: true when it is all there.</summary>
        public bool Make(Transform parent, DogTeamBodies bodies, Material material, bool shadows, Func<Material> template)
        {
            if (Made) return true;
            // Always the simpler of the two shapes: there are three of them, and the rider's own besides
            var look = new DogTeamLook { Dogs = DogTeamRig.Dogs(_light), Roll = 3 + 5 * _rival, Colour = Colours[_rival], Light = true };
            if (_team == null)
            {
                if (bodies.Warm(look)) _team = DogTeam.Create(parent, bodies, look, material, shadows);
                return false;
            }
            if (_sled == null)
            {
                _sled = DogSledBody.Create(_team.transform, bodies, Colours[_rival], true, material, shadows, !_light);
                _sled.Show(false);
                return false;
            }
            _sled.StepOn(Mushers[_rival], template(), _rival % 2 == 0 ? 1f : -1f);
            Made = true;
            return true;
        }

        /// <summary>Somebody new at the start of a race.</summary>
        public void Begin()
        {
            LiftRunners();
            if (_team == null) return;
            _team.Begin();
            _tip = _push = 0f;
            _brake = 1f;
        }

        public void Hide()
        {
            LiftRunners();
            if (_team != null) _team.Hide();
            if (_sled != null) _sled.Show(false);
        }

        public void Shift(Vector3 delta)
        {
            if (_team != null) _team.Shift(delta);
        }

        /// <summary>
        /// One frame, where the race has it. waiting: at the gate, all but off already. False while it cannot be seen: the snow under it is not built.
        /// </summary>
        public bool Step(in DogRaceRival rival, bool waiting, Vector3 rider, float dt, float now)
        {
            if (!Made) return false;
            _way.Z = rival.Z;
            _indoors = CourseMap.SectionAt(rival.Z) == CourseSection.Lodge;
            float speed = (float)rival.Kmh / 3.6f;
            _team.Rest = DogRest.Stand;
            _team.Eager = Mathf.MoveTowards(_team.Eager, waiting ? 1f : 0.4f, dt);
            _team.Watched = rival.Slip == DogRaceSlip.Nosy ? At + new Vector3(_rival % 2 == 0 ? 6f : -6f, 0f, 2f) : waiting ? rider : (Vector3?)null;
            if (rival.Slip == DogRaceSlip.Tangle) _team.Startle();
            if (!_team.Step(dt, speed, this))
            {
                _sled.Show(false);
                LiftRunners();
                return false;
            }
            _sled.Show(true);

            _tip = Mathf.MoveTowards(_tip, rival.Slip == DogRaceSlip.Tip ? 1f : 0f, 1.5f * dt);
            SleighFrame frame = _team.SledFrame;
            if (_tip > 0f) frame = Tipped(frame, _tip * TipDegrees * Mathf.Deg2Rad * (0.75f + 0.25f * Mathf.Sin(TipRate * now)) * (_rival % 2 == 0 ? 1f : -1f));
            _sled.Stand(frame);

            // They run along and push to get going, and stand on the brake at the gate and in a tangle
            _push = rival.Riding && speed < 5f && rival.Slip == DogRaceSlip.None ? 1f : 0f;
            _brake = waiting || rival.Slip != DogRaceSlip.None || rival.Held ? 1f : 0f;
            _sled.StepMusher(frame, speed, _team.TurnRate, _push, _brake, Mathf.Clamp01((speed - 14f) / 8f) * 0.6f, rider, dt, now);
            return true;
        }

        // Up on one runner: turned about that runner, which stays on the snow
        private static SleighFrame Tipped(in SleighFrame frame, float angle)
        {
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle), runner = angle > 0f ? -DogTeamRig.RunnerHalf : DogTeamRig.RunnerHalf;
            Vec3 right = frame.Right * cos + frame.Up * sin, up = frame.Up * cos - frame.Right * sin;
            return new SleighFrame { At = frame.At + frame.Right * runner - right * runner, Forward = frame.Forward, Right = right, Up = up };
        }

        #region Its way

        void IDogTrail.Place(float ahead, out float x, out float z, out float heading) => _way.Place(ahead, out x, out z, out heading);

        // In the lodge there are planks over the snow
        bool IDogTrail.Snow(float x, float z, out float height)
        {
            if (!_way.Snow(x, z, out height)) return false;
            if (!_indoors) return true;
            int count = Physics.RaycastNonAlloc(new Vector3(x, height + FloorUp, z), Vector3.down, _floors, FloorUp + FloorDown, 1 << ParkFeatureBuilder.GroundLayer, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (_floors[i].normal.y > 0.7f) height = Mathf.Max(height, _floors[i].point.y);
            return true;
        }

        #endregion

        #region In the snow

        public void LeaveMarks(SnowTrackSystem tracks, float life)
        {
            if (tracks == null || !IsShown) return;
            if (_stroke < 0) _stroke = tracks.OpenStroke(TrackProfile.NpcMinSpacing, TrackProfile.NpcMaxSpacing);
            Vector3 at = At + SleighOutfit.ToUnity(_team.SledFrame.Point(new Vec3(0f, 0f, DogTeamRig.RunnerBack)));
            if (_stroke >= 0) tracks.Mark(_stroke, at, _team.Yaw, new TrackLook(TrackKind.Runners, 2f * (DogTeamRig.RunnerHalf + TrackProfile.SkiGroove), 0.7f, 0f, life), true);
        }

        public void LiftRunners()
        {
            if (_stroke >= 0 && SnowTrackSystem.Instance != null) SnowTrackSystem.Instance.CloseStroke(_stroke);
            _stroke = -1;
        }

        #endregion
    }
}
