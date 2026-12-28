using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Lake;
using Shredsquatch.Npc;
using Shredsquatch.Sleighs;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Tracks;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// What is seen, heard and run into of a dogsled race: the three rivals' teams, the wands along the way and the gate. Built the first time a race is
    /// wanted, a piece a frame, and kept. A fault here leaves the race without them: the clock and the places go on.
    /// </summary>
    public partial class DogRaceDirector
    {
        // Further off than this a rival is not drawn (m)
        private const double SeenAhead = 330, SeenBehind = 90;

        // How long a touch is one touch (s), how much of its speed a rival keeps, and how near one has to be to look
        private const float AgainSeconds = 0.8f, MeetRange = 26f;
        private const double KeepsOfBump = 0.7;

        // Half as wide as a row of the rider's own dogs (m)
        private const float OwnRowHalf = 0.42f;

        private const float SayRange = 45f, LineSeconds = 2.5f, BubbleHeight = 1.75f;
        private const float BarkReach = 80f, BarkVolume = 0.55f, MarkLife = 24f;

        private readonly DogTeamBodies _bodies = new DogTeamBodies();
        private readonly DogRaceTeamBody[] _teams = new DogRaceTeamBody[DogRaceRules.Rivals];
        private readonly DogTeamMarkers[] _wands = new DogTeamMarkers[3];
        private readonly DogRaceSlip[] _slips = new DogRaceSlip[DogRaceRules.Rivals];
        private readonly float[] _nextBark = new float[DogRaceRules.Rivals];
        private readonly Vector3[] _last = new Vector3[DogRaceRules.Rivals * DogRaceTeamBody.MostBoxes * (1 + DogTeamRig.MostRows)];
        private readonly bool[] _hasLast = new bool[DogRaceRules.Rivals];
        private readonly NpcLineGate _ownGate = new NpcLineGate();

        private DogRaceGate _gate;
        private Transform _world;
        private bool _light, _bare, _muted, _marked;
        private float _again, _nextGate, _spokeAt = NpcLineGate.Never;
        private int _turn;
        private uint _rng = 0x2F6E2B1u;

        #region Made and put away

        // One piece of it a call; true when there is nothing left to make
        private bool MakeBodies()
        {
            if (_bare) return true;
            try
            {
                return MakeNext();
            }
            catch (Exception e)
            {
                GoBare(e);
                return true;
            }
        }

        private bool MakeNext()
        {
            Material material = LightShowBodies.MaterialOf(_terrain.PlainMaterial);
            if (_world == null)
            {
                _light = TerrainGenerator.LightTreeLine;
                _world = new GameObject("Dogsled race").transform;
                _world.SetParent(transform, false);
                if (AudioManager.Instance != null) AudioManager.Instance.PrepareSleighClips();
                return false;
            }
            if (_gate == null)
            {
                _gate = new DogRaceGate(_world, material, _light, Shadows);
                return false;
            }
            for (int i = 0; i < _wands.Length; i++)
            {
                if (_wands[i] != null) continue;
                _wands[i] = DogTeamMarkers.Create(_world, material, _light);
                return false;
            }
            for (int i = 0; i < _teams.Length; i++)
            {
                if (_teams[i] == null)
                {
                    int rival = i;
                    _teams[i] = new DogRaceTeamBody(i, _terrain, z => LineOf(rival, z), _light);
                }
                if (!_teams[i].Make(_world, _bodies, material, Shadows, Template)) return false;
            }
            return true;
        }

        // Course x of the line a rival's team runs along: its own way beside the middle. In the row at the gate it is straight down, known way or not
        private double LineOf(int rival, double z)
        {
            if (State == DogRaceState.GettingReady || !DogRaceLine.IsReady(_terrain.Seed, _terrain.Features, _lane, z)) return _rowX[rival];
            return DogRaceLine.XAt(_terrain.Seed, _terrain.Features, _lane, z) + _lineOff[rival];
        }

        private readonly double[] _rowX = new double[DogRaceRules.Rivals], _lineOff = new double[DogRaceRules.Rivals];

        private void BeginBodies()
        {
            DogRacePlace gate = DogRaceStart.At(_terrain.Seed, 0, 0);
            for (int i = 0; i < _teams.Length; i++)
            {
                _rowX[i] = gate.RivalX(i);
                _slips[i] = DogRaceSlip.None;
                _hasLast[i] = false;
                _teams[i]?.Begin();
            }
            _again = _nextGate = 0f;
            _spokeAt = NpcLineGate.Never;
            _marked = false;
        }

        private void HideBodies()
        {
            for (int i = 0; i < _teams.Length; i++) _teams[i]?.Hide();
            for (int i = 0; i < _wands.Length; i++) if (_wands[i] != null) _wands[i].Clear();
            _gate?.Hide();
        }

        private void ShiftBodies(Vector3 delta)
        {
            for (int i = 0; i < _teams.Length; i++)
            {
                _teams[i]?.Shift(delta);
                _hasLast[i] = false;
            }
            _gate?.Shift(delta);
        }

        private void ClearBodies()
        {
            for (int i = 0; i < _teams.Length; i++) _teams[i]?.LiftRunners();
            _gate?.Clear();
            _bodies.Clear();
        }

        private void GoBare(Exception e)
        {
            _bare = true;
            Debug.LogWarning("[DogRaceDirector] The rivals cannot be shown; the race goes on without them: " + e.Message);
            HideBodies();
        }

        #endregion

        private void ShowBodies(Vector3 rider, double z, float dt, float now)
        {
            if (_bare) return;
            try
            {
                Show(rider, z, dt, now);
            }
            catch (Exception e)
            {
                GoBare(e);
            }
        }

        private void Show(Vector3 rider, double z, float dt, float now)
        {
            bool waiting = State != DogRaceState.Racing;
            for (int i = 0; i < _teams.Length; i++)
            {
                DogRaceTeamBody team = _teams[i];
                if (team == null || !team.Made) continue;
                DogRaceRival rival = Now(i);
                if (waiting)
                {
                    // Gone on with, they stand where they were until it counts down to nothing
                    rival.Kmh = 0;
                    rival.Riding = false;
                }
                if (rival.Z - z > SeenAhead || z - rival.Z > SeenBehind || (waiting && _kept != null) || !team.Step(rival, waiting, rider, dt, now))
                {
                    team.Hide();
                    _hasLast[i] = false;
                    continue;
                }
                if (!waiting) team.LeaveMarks(SnowTrackSystem.Instance, MarkLife);
                Bark(i, waiting, rider, now);
                if (rival.Slip != _slips[i])
                {
                    _slips[i] = rival.Slip;
                    if (rival.Slip != DogRaceSlip.None) Say(i, DogRaceText.Slipped(rival.Slip, _turn++), ShoutMood.Scared, now);
                }
                if (waiting) _hasLast[i] = false;
                else Meet(i, rider, dt, now);
            }
            for (int i = 0; i < _wands.Length; i++) if (_marked && _wands[i] != null) _wands[i].Step(_terrain, z, now);
            StandGate(z, now);
        }

        // In the row while the way is worked out, else where the race has it
        private DogRaceRival Now(int i)
        {
            if (State == DogRaceState.GettingReady) return new DogRaceRival { X = _rowX[i], Z = RowZ, Column = DogRaceRivals.HomeColumn(i) };
            DogRaceRival rival = _rivals[i];
            _lineOff[i] = rival.X - DogRaceLine.XAt(_terrain.Seed, _terrain.Features, _lane, rival.Z);
            return rival;
        }

        private static double RowZ => IceRiverLayout.Start(0) + DogRaceStart.RowV;

        // At the river ahead, or the one just left behind
        private void StandGate(double z, float now)
        {
            if (_gate == null || now < _nextGate) return;
            _nextGate = now + 0.4f;
            if (!DogRaceStart.TryNear(_terrain.Seed, _terrain.Features, _lane * IceRiverLayout.LanePitch, z, SeenAhead, out DogRacePlace place))
            {
                if (_gate.Stands) _gate.Hide();
                return;
            }
            if (_gate.Stands && _gate.Cycle == place.Cycle) return;
            _gate.Hide();
            if (DogRaceStart.GateAt(_terrain.Seed, _terrain.Features, place, place.Cycle == _firstCycle && _clock.Laps == 0, out double x, out double courseZ)) _gate.Stand(_terrain, place, x, courseZ);
        }

        #region The wands

        // Off the middle of the way: where everybody runs one behind the other, where they are drawn in, and where all four have their columns (m)
        private static readonly float[] WandHalf = { 2.7f, 4.7f, 7.7f };

        // As wide as the columns are there for each of those (m, from the first to the last)
        private const double Narrow = 1.6, Wide = 6.4;

        // A wand needs so much room, and stands no higher or lower than this beside the way (m)
        private const float WandRoom = 0.3f, WandStep = 2.2f;

        private void MarkWay()
        {
            if (_bare) return;
            _marked = true;
            double from = Math.Max(DogRaceLine.FirstZ, DogRaceStart.At(_terrain.Seed, _firstCycle, _lane).GateZ + 12);
            for (int i = 0; i < _wands.Length; i++)
            {
                if (_wands[i] == null) continue;
                int width = i;
                _wands[i].Follow(MiddleOf, from, double.MaxValue, half: WandHalf[i], free: (x, z) => MayStand(width, x, z));
            }
        }

        private double MiddleOf(double z)
        {
            int seed = _terrain.Seed;
            TerrainFeatureSettings s = _terrain.Features;
            if (!DogRaceLine.IsReady(seed, s, _lane, z)) return _lane * IceRiverLayout.LanePitch;
            return 0.5 * (DogRaceLine.XAt(seed, s, _lane, z, DogRaceWay.FirstColumn) + DogRaceLine.XAt(seed, s, _lane, z, DogRaceWay.LastColumn));
        }

        // Of the three pairs there could be at a place the one stands that is as wide as the way is, and not in anything nor in the lodge
        private bool MayStand(int width, double x, double z)
        {
            int seed = _terrain.Seed;
            TerrainFeatureSettings s = _terrain.Features;
            if (!DogRaceLine.IsReady(seed, s, _lane, z)) return false;
            double wide = DogRaceLine.XAt(seed, s, _lane, z, DogRaceWay.LastColumn) - DogRaceLine.XAt(seed, s, _lane, z, DogRaceWay.FirstColumn);
            if (width != (wide < Narrow ? 0 : wide < Wide ? 1 : 2)) return false;
            if (CourseMap.SectionAt(z) == CourseSection.Lodge && LodgeLayout.IsReserved(seed, s, x, z)) return false;

            float worldZ = CourseOrigin.WorldZ(z);
            if (!_terrain.TryGetSurfaceHeight((float)x, worldZ, out float own)) return true;    // looked at again when it is there
            if (_terrain.TryGetSurfaceHeight((float)MiddleOf(z), worldZ, out float way) && Mathf.Abs(own - way) > WandStep) return false;
            return !Physics.CheckSphere(new Vector3((float)x, own + 0.9f, worldZ), WandRoom, NpcRider.ObstacleMask, QueryTriggerInteraction.Ignore);
        }

        #endregion

        #region Running into each other

        // The rider's sled and each row of the rider's dogs against a rival's: whatever touches slows both down, and nobody falls
        private void Meet(int i, Vector3 rider, float dt, float now)
        {
            DogRaceTeamBody team = _teams[i];
            Vector3 own = rider - team.At;
            if (dt <= 0f || own.sqrMagnitude > MeetRange * MeetRange || _crash == null || _crash.IsDown || _physics == null)
            {
                _hasLast[i] = false;
                return;
            }

            Vector3 up = _physics.IsGrounded ? _physics.GroundNormal : Vector3.up, ahead = Vector3.ProjectOnPlane(_rider.forward, up).normalized;
            SleighShape shape = SleighShape.Of(SleighKind.Dogs);
            int points = 1 + DogTeamRig.Rows(DogTeamRig.Dogs(_light));
            bool had = _hasLast[i], hit = false;
            Vector3 middle = default;
            for (int b = 0; b < team.Boxes; b++)
            {
                SleighFrame frame = team.Box(b);
                float halfWidth = b == 0 ? shape.HalfWidth : shape.PairHalfWidth, halfLength = b == 0 ? shape.HalfLength : shape.PairHalfLength;
                float high = b == 0 ? shape.Height : shape.PairHeight;
                for (int p = 0; p < points; p++)
                {
                    Vector3 to = own + (p == 0 ? Vector3.zero : ahead * DogTeamRig.RowAt(p - 1)) - SleighOutfit.ToUnity(frame.At);
                    var at = new Vector3(Vector3.Dot(to, SleighOutfit.ToUnity(frame.Right)), Vector3.Dot(to, SleighOutfit.ToUnity(frame.Up)), Vector3.Dot(to, SleighOutfit.ToUnity(frame.Forward)));
                    int slot = (i * DogRaceTeamBody.MostBoxes + b) * (1 + DogTeamRig.MostRows) + p;
                    Vector3 last = _last[slot];
                    _last[slot] = at;
                    if (!had || hit) continue;
                    SleighTouch touch = SleighRules.Meet(last.x, last.y, last.z, at.x, at.y, at.z, halfWidth + (p == 0 ? 0f : OwnRowHalf), halfLength, high, dt);
                    if (touch.Meeting != SleighMeeting.Hit) continue;
                    hit = true;
                    middle = team.At + SleighOutfit.ToUnity(frame.Point(new Vec3(0f, 0.6f, Mathf.Clamp(at.z, -halfLength, halfLength))));
                }
            }
            _hasLast[i] = true;
            if (!hit) return;

            // As long as they touch, the sled's nose is pushed out to the side it is on
            _physics.SwingPast(new Vector3(rider.x - middle.x, 0f, rider.z - middle.z));
            if (now < _again) return;
            _again = now + AgainSeconds;
            _rivals.Bumped(i, KeepsOfBump);
            team.Team.Startle();
            if (team.Sled.HasMusher) team.Sled.Musher.Do(NpcGesture.Flinch, 0.6f, now);
            OwnTeamStartle();
            _crash.Bump(middle, SkaterRules.BumpCostKmh, SkaterRules.BumpKeepsKmh);
            if (NpcDirector.Instance != null) NpcDirector.Instance.Splat(new ShotInfo(AmmoKind.Snowball, middle, Vector3.up, Vector3.up, 0f, Color.white, middle - Vector3.up), Vector3.zero);
            Sound(middle);
            _nextBark[i] = now;
            Say(i, DogRaceText.Slipped(DogRaceSlip.Tangle, _turn++), ShoutMood.Chatter, now);
        }

        private void Sound(Vector3 at)
        {
            if (_muted) return;
            try
            {
                ToyAudio.PlayAt(ToyCue.SnowballHit, at, 0.5f);
            }
            catch (Exception e)
            {
                Mute(e);
            }
        }

        #endregion

        #region Said and barked

        private void SayPassing(int rival, bool byRider, float now)
        {
            DogRaceTeamBody team = _teams[rival];
            if (team == null || !team.IsShown) return;
            if (team.Sled.HasMusher) team.Sled.Musher.Do(byRider ? NpcGesture.Cheer : NpcGesture.Wave, 1.6f, now);
            Say(rival, byRider ? DogRaceText.BeingPassed(_turn++) : DogRaceText.Passing(_turn++), byRider ? ShoutMood.Cheer : ShoutMood.Chatter, now);
        }

        private NpcLineGate LineGate => NpcDirector.Instance != null ? NpcDirector.Instance.Gate : _ownGate;

        private void Say(int rival, string line, ShoutMood mood, float now)
        {
            DogRaceTeamBody team = _teams[rival];
            if (team == null || !team.IsShown || !team.Sled.HasMusher || !LineGate.IsOpen(now, _spokeAt)) return;
            if (_rider == null || (team.At - _rider.position).sqrMagnitude > SayRange * SayRange) return;
            _spokeAt = now;
            Speak(team.Sled.Musher, line, mood, now);
        }

        private void Speak(SleighRider who, string line, ShoutMood mood, float now)
        {
            if (string.IsNullOrEmpty(line)) return;
            LineGate.Spoke(now);
            if (_muted) return;
            try
            {
                ToyEvents.Shout(new ShoutInfo(who.Body, line, mood, who.Tint, BubbleHeight * who.Size, LineSeconds));
                ToyAudio.Shout(who.Body.position + Vector3.up * who.Size, who.Voice, mood);
            }
            catch (Exception e)
            {
                Mute(e);
            }
        }

        // Wild to be off at the gate, now and then on the way
        private void Bark(int i, bool waiting, Vector3 rider, float now)
        {
            if (now < _nextBark[i]) return;
            _nextBark[i] = now + (waiting ? 1.2f + 1.8f * Next01() : 5f + 7f * Next01());
            Vector3 at = _teams[i].At + SleighOutfit.ToUnity(_teams[i].Box(1).At) + Vector3.up;
            if (_muted || AudioManager.Instance == null || (at - rider).sqrMagnitude > BarkReach * BarkReach) return;
            try
            {
                AudioManager.Instance.Follow(AudioManager.Instance.PlayAt(SoundId.DogBark, at, BarkVolume, 0.85f + 0.5f * Next01(), 7f, BarkReach), _teams[i].Team.transform);
            }
            catch (Exception e)
            {
                Mute(e);
            }
        }

        private void Mute(Exception e)
        {
            _muted = true;
            Debug.LogWarning("[DogRaceDirector] The mushers' voices and the barking switched off after an error: " + e.Message);
        }

        private float Next01()
        {
            _rng ^= _rng << 13;
            _rng ^= _rng >> 17;
            _rng ^= _rng << 5;
            return (_rng >> 8) * (1f / 16777216f);
        }

        #endregion
    }
}
