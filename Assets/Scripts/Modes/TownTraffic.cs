using UnityEngine;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The traffic in Hollypine's streets: cars, vans and snow plows driving the lanes, the horn
    /// warnings, the hits, and the points for hopping a car or a plow or for a close call (paid
    /// through GameManager.AddBonusScore and reported on TrafficEvents). On "GameModes", in every
    /// mode. Workstream G owns this file: until it lands no vehicle drives.
    /// </summary>
    public sealed class TownTraffic : MonoBehaviour
    {
        /// <summary>Points for hopping a parked or moving car.</summary>
        public const int CarHopPoints = 750;
        /// <summary>Points for hopping a snow plow.</summary>
        public const int PlowHopPoints = 1500;
        /// <summary>Points for a close call with a moving vehicle.</summary>
        public const int CloseCallPoints = 250;
        /// <summary>Seconds between two close calls that pay.</summary>
        public const float CloseCallCooldown = 1.5f;

        private GameObject _player;
        private TerrainGenerator _terrain;

        /// <summary>True while the rider is in a town's built span. Stub: false.</summary>
        public static bool RiderInTown => false;

        /// <summary>Metres from the rider to the nearest vehicle's footprint (+Infinity when none). Stub: +Infinity.</summary>
        public float NearestVehicleDistance => float.PositiveInfinity;

        /// <summary>Wired by SceneInitializer.WirePlayerInstance.</summary>
        public void SetPlayer(GameObject player)
        {
            _player = player;
        }

        /// <summary>Wired by SceneInitializer.WirePlayerInstance (reads Seed and Features each run).</summary>
        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }
    }
}
