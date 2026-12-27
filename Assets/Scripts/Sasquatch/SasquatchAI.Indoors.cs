using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The chase while the rider is in a building: the Sasquatch stands where it is, outside, until the
    /// rider has been out again for a moment, then comes on round the building (LodgeVisit).
    /// </summary>
    public partial class SasquatchAI
    {
        private LodgeVisit _lodge = new LodgeVisit();     // a new one for each run

        private const float RoundLookAhead = 40f;   // metres down the mountain it runs for beside the building

        /// <summary>The rider is in a building (or only just out): it waits, and no gap, catch or clock moves.</summary>
        public bool IsWaitingOutside => _lodge.Held;

        /// <summary>
        /// One frame of the rider being indoors or not. True while it waits: the caller does nothing else.
        /// Hunting, called by Update; while its object is switched off, by TickGone.
        /// </summary>
        private bool WaitsForTheLodge(float dt)
        {
            bool was = _lodge.Held;
            IndoorZone zone = IndoorZone.Current;
            float gap = _isActive && _player != null ? _player.position.z - transform.position.z : _gap;
            if (_lodge.Step(zone != null, gap, zone != null ? CourseOrigin.CourseZ(zone.WorldEndZ) : 0.0, dt))
            {
                if (_isActive) StandStill(dt);
                return true;
            }

            if (was && _isActive) ComeRoundTheLodge();
            return false;
        }

        /// <summary>It stands and gets its breath back: nothing of it carries through the walls.</summary>
        private void StandStill(float dt)
        {
            _velocity = Vector3.zero;
            _currentSpeed = 0f;
            if (_snowTrail != null)
            {
                var emission = _snowTrail.emission;
                emission.enabled = false;
            }
            if (_proximityAudio != null)
            {
                _proximityAudio.volume = Mathf.MoveTowards(_proximityAudio.volume, 0f, BreathFadeRate * dt);
                if (_proximityAudio.volume <= 0f && _proximityAudio.isPlaying) _proximityAudio.Pause();
            }
        }

        /// <summary>The rider is out: the hunt goes on straight up the course, at its pace, beside the building.</summary>
        private void ComeRoundTheLodge() => PutBehind(_lodge.ExitGap);

        /// <summary>
        /// The rider rides on after standing still for something (the curling): one that was nearer than this
        /// (metres up the course) comes on again from there. One farther off, or gone, is left alone.
        /// </summary>
        public void HoldAtLeast(float gap)
        {
            if (!_isActive || _player == null || IsGone || IsWaitingOutside) return;
            if (CourseOrigin.CourseZ(_player.position.z) - CourseZHere() < gap) PutBehind(gap);
        }

        private void PutBehind(float gap)
        {
            if (_player == null) return;

            Vector3 rider = _player.position;
            float z = rider.z - gap;
            float x = AppearAt(rider.x, z);
            PlaceAt(x, GroundY(x, z, rider.y), CourseOrigin.CourseZ(rider.z) - gap);
            _leap.Reset();
            LookAtPlayerHorizontally();

            _gap = gap;
            _stuck.Restart();
            _targetPace = ChaseRules.Pace(RunKm(), _cycle.Generation, _gap, RiderDown(), GradeHere(), _tuning);
            _currentSpeed = _targetPace;
            _currentDistance = Vector3.Distance(transform.position, rider);
        }

        /// <summary>x, moved outside the last building ridden through while z (world) is still beside it.</summary>
        private float RoundTheLodge(float x, float z)
        {
            return (float)_lodge.RoundX(x, CourseOrigin.CourseZ(z));
        }

        // Whether the mountain has the course's couloir, whose bends the chase follows
        private bool FollowsGullies => _terrain != null && _terrain.Features != null && _terrain.Features.Enabled && _terrain.Features.Sections;

        /// <summary>Where it runs to from a position: the rider, round a crag or a cabin in between, or down the rider's gully (GullyChase), or down past the side of the building it is beside.</summary>
        private Vector3 RunTo(Vector3 from)
        {
            if (!_lodge.Beside(CourseOrigin.CourseZ(from.z)))
            {
                Vector3 rider = _player.position;
                if (TryFollowTheLevels(from, rider, out Vector3 way)) return way;
                double toX = 0, toZ = 0;
                bool steered = FollowsGullies && GullyChase.TrySteer(_terrain.Seed, _terrain.Features, from.x, CourseOrigin.CourseZ(from.z), IndoorZone.InTunnel(from), rider.x,
                    CourseOrigin.CourseZ(rider.z), IndoorZone.InTunnel(rider), out toX, out toZ);
                if (!steered && (_terrain == null || !GullyChase.TrySteerCanyon(_terrain.Seed, _terrain.Features, from.x, CourseOrigin.CourseZ(from.z), rider.x,
                    CourseOrigin.CourseZ(rider.z), out toX, out toZ))) return RoundWhatStands(from, rider);

                // Down the middle of the gully stand the landings of its jump gaps
                if (steered && JumpGapLips.TryWayRound(_terrain.Seed, _terrain.Features, from.x, CourseOrigin.CourseZ(from.z), toX, toZ, out double pastX, out double pastZ))
                {
                    toX = pastX;
                    toZ = pastZ;
                }
                return new Vector3((float)toX, from.y, CourseOrigin.WorldZ(toZ));
            }
            return new Vector3(RoundTheLodge(from.x, from.z), from.y, from.z + RoundLookAhead);
        }

        /// <summary>The rider, or beside the crag, the mine shaft, the A-frame cabin, the snow tunnel (or in at its mouth or up on it, after them), the fishing shack, the trick park's stump or whatever else a section built that stands between (TryWayRound of each layout): it does not run through rock or walls.</summary>
        private Vector3 RoundWhatStands(Vector3 from, Vector3 rider)
        {
            if (_terrain == null) return rider;
            double fromZ = CourseOrigin.CourseZ(from.z), riderZ = CourseOrigin.CourseZ(rider.z);
            if (!CragLayout.TryWayRound(_terrain.Seed, _terrain.Features, from.x, fromZ, rider.x, riderZ, out double x, out double z)
                && !BigRideLayout.TryWayRound(_terrain.Seed, _terrain.Features, from.x, fromZ, rider.x, riderZ, false, out x, out z)
                && !AFrameLayout.TryWayRound(_terrain.Seed, _terrain.Features, from.x, fromZ, rider.x, riderZ, out x, out z)
                && !SnowTunnelLayout.TryWayRound(_terrain.Seed, _terrain.Features, from.x, fromZ, IndoorZone.InTunnel(from), rider.x, riderZ, IndoorZone.InTunnel(rider), out x, out z)
                && !LakeLayout.TryWayRound(_terrain.Seed, _terrain.Features, from.x, fromZ, rider.x, riderZ, out x, out z)
                && !LightShowLayout.TryWayRound(_terrain.Seed, _terrain.Features, from.x, fromZ, rider.x, riderZ, out x, out z)
                && !ResortLayout.TryWayRound(_terrain.Seed, _terrain.Features, from.x, fromZ, rider.x, riderZ, out x, out z)
                && !TrickParkLayout.TryWayRound(_terrain.Seed, _terrain.Features, from.x, fromZ, rider.x, riderZ, out x, out z)
                && !JumpGapLips.TryWayRound(_terrain.Seed, _terrain.Features, from.x, fromZ, rider.x, riderZ, out x, out z)) return rider;
            return new Vector3((float)x, from.y, CourseOrigin.WorldZ(z));
        }
    }
}
