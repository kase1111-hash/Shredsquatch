using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The chase where the mountain has two floors: on the ice river and under it (RiverChase), and through a tunnel of snow and
    /// over what is heaped on it. Its feet are on the floor of the way it has taken, and it goes over to the rider's where one can.
    /// </summary>
    public partial class SasquatchAI
    {
        // So near a tunnel there may be snow heaped up under one's feet (m)
        private const float MoundBeside = 24f;

        // From the line down a snow tunnel, how far off one counts as the rider's (m)
        private const float TunnelReach = 60f, TunnelRoom = 3f;

        private RiverLevel _own, _want;     // the way it is on, and the one it wants to be on: settled while it is in the air
        private float _mound = float.NaN;   // from how far over its feet a heap over a tunnel is looked for this frame; NaN: not at all

        private bool HasLevels => _terrain != null && IceRiverLayout.On(_terrain.Features);

        /// <summary>Which way it is on and wants to be on, once a frame before it moves.</summary>
        private void LookAtTheLevels()
        {
            Vector3 at = transform.position;
            _own = RideLevels.WayAt(_terrain, at.x, at.y, at.z);
            if (!_leap.InAir) _want = RiverChase.Wanted(_own, RiderWay());
            _mound = MoundReach(at);
        }

        // The rider's own way, looked up afresh: they may have been put somewhere this very frame
        private RiverLevel RiderWay()
        {
            if (_player == null) return RiverLevel.None;
            Vector3 rider = _player.position;
            return RideLevels.WayAt(_terrain, rider.x, rider.y, rider.z);
        }

        // Up on a tunnel's back after a rider who is up there (SasquatchLeap.MoundReach)
        private float MoundReach(Vector3 at)
        {
            if (_terrain == null || _own != RiverLevel.None || !IndoorZone.NearTunnel(at, MoundBeside) || IndoorZone.InTunnel(at)) return float.NaN;
            float riderOver = 0f;
            bool riderUnder = false;
            if (_player != null)
            {
                Vector3 rider = _player.position;
                if (IndoorZone.NearTunnel(rider, MoundBeside)) riderOver = rider.y - _terrain.GroundHeightAt(rider.x, rider.z);
                riderUnder = IndoorZone.InTunnel(rider);
            }
            return SasquatchLeap.MoundReach(at.y - _terrain.GroundHeightAt(at.x, at.z), riderOver, riderUnder);
        }

        /// <summary>The floor of its way at (x, z): the snow, the river's ice, or what is heaped over a tunnel.</summary>
        private float FloorOnTheTerrain(float x, float z, float feet)
        {
            float snow = _terrain.GroundHeightAt(x, z);
            if (_own != RiverLevel.None || _want != RiverLevel.None)
                return snow + RiverChase.Rise(_terrain.Seed, _terrain.Features, _own, _want, x, CourseOrigin.CourseZ(z));
            if (!float.IsNaN(_mound) && RideLevels.TryMound(x, feet + SasquatchLeap.Climb, z, _mound, out float top) && top > snow) return top;
            return snow;
        }

        /// <summary>Where it appears at z, behind a rider at riderX: on the rider's own level of the river (it is on that level from then on), in their gully or their canyon, or straight up the course from them.</summary>
        private float AppearAt(float riderX, float z)
        {
            _own = _want = RiverLevel.None;
            _mound = float.NaN;
            float x = RoundTheLodge(riderX, z);
            if (_terrain == null) return x;

            double courseZ = CourseOrigin.CourseZ(z), riderZ = CourseOrigin.CourseZ(_player.position.z);
            if (FollowsGullies) x = (float)GullyChase.SpawnX(_terrain.Seed, x, riderZ, courseZ);
            x = (float)GullyChase.SpawnXInCanyon(_terrain.Seed, _terrain.Features, x, riderZ, courseZ);

            // In a snow tunnel only behind somebody who is in it, and nobody's sides
            x = (float)SnowTunnelLayout.NearestOpenX(_terrain.Seed, _terrain.Features, x, courseZ, IndoorZone.InTunnel(_player.position));
            if (!HasLevels || !IceRiverLayout.TryGetPlace(courseZ, out _, out _)) return x;
            _own = _want = RiderWay();
            return (float)RiverChase.SpawnX(_terrain.Seed, _terrain.Features, _own, x, courseZ);
        }

        /// <summary>Down the river on its way after the rider, or down the snow tunnel the rider is in, round its bends. False anywhere else.</summary>
        private bool TryFollowTheLevels(Vector3 from, Vector3 rider, out Vector3 to)
        {
            to = rider;
            if (!HasLevels) return false;
            if (RiverChase.TrySteer(_terrain.Seed, _terrain.Features, from.x, CourseOrigin.CourseZ(from.z), _own, _want, rider.x, CourseOrigin.CourseZ(rider.z), RiderSpeed() < RiverChase.SlowRider,
                out double x, out double z))
            {
                to = new Vector3((float)x, from.y, CourseOrigin.WorldZ(z));
                return true;
            }

            // Down the tunnel's own line, whose walls would be in the straight way. Close to them it goes for the rider, and from beside the tunnel not in
            // through its wall
            if (rider.z - from.z < GullyChase.Close || IndoorZone.Tunnel != UnderKind.SnowTunnel) return false;
            if (from.y - _terrain.GroundHeightAt(from.x, from.z) <= SasquatchLeap.Step && SnowTunnelLayout.IsBeside(_terrain.Seed, _terrain.Features, from.x, CourseOrigin.CourseZ(from.z))) return false;
            float ahead = from.z + (float)GullyChase.Ahead;
            if (!IndoorZone.TryTunnelLine(from.x, ahead, TunnelReach, out float line)) return false;
            to = new Vector3(line + Mathf.Clamp(rider.x - line, -TunnelRoom, TunnelRoom), from.y, ahead);
            return true;
        }

        // How long the rider has been in a gully it has no way over to any more, and how long that may last (s)
        private float _cutOff;
        private const float CutOffFor = 1.2f;

        /// <summary>
        /// The rider has gone over to the next gully by a tunnel that it has missed, and there is no other (GullyChase.IsCutOff): it is time to put it back behind them, which the
        /// ridge between the two hides.
        /// </summary>
        private bool CutOffByTheRidge(float dt)
        {
            Vector3 at = transform.position, rider = _player.position;
            bool off = FollowsGullies && GullyChase.IsCutOff(_terrain.Seed, _terrain.Features, at.x, CourseZHere(), IndoorZone.InTunnel(at), rider.x, CourseOrigin.CourseZ(rider.z), IndoorZone.InTunnel(rider));
            _cutOff = off ? _cutOff + dt : 0f;
            if (_cutOff < CutOffFor) return false;
            _cutOff = 0f;
            return true;
        }

        /// <summary>Its next step, held under the ice between the walls and inside a hole's rim while it goes through (RiverChase.Hold).</summary>
        private void HoldTheStep(Vector3 from, ref Vector3 next, ref double courseZ)
        {
            if (_own == RiverLevel.None && _want == RiverLevel.None) return;
            float over = RideLevels.TryIce(_terrain, from.x, from.z, out float rise) ? from.y - _terrain.GroundHeightAt(from.x, from.z) - rise : 0f;
            float x = next.x;
            if (!RiverChase.Hold(_terrain.Seed, _terrain.Features, _own, _want, from.x, CourseZHere(), over, _leap.InAir, ref x, ref courseZ)) return;
            next.x = x;
            next.z = CourseOrigin.WorldZ(courseZ);
        }

        /// <summary>Its pace while the rider is on the river's other level (RiverChase.Pace).</summary>
        private float HeldBack(float pace)
        {
            return _own == _want ? pace : RiverChase.Pace(pace, _own, _want, _gap, RiderSpeed());
        }

        // What StuckWatch is told it has gone (m): on the river back up to a hole is headway too, for the way to the rider may lead there
        private float Headway(float down) => _own != RiverLevel.None ? Mathf.Abs(down) : down;

        private float RiderSpeed() => _playerController != null ? _playerController.GetCurrentSpeed() : 0f;
    }
}
