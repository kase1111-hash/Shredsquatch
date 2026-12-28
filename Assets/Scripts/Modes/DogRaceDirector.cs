using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Runs the dogsled race (GameMode.DogSled): the sleds at the gate, the rivals, the laps, and in every other mode the camp of the musher who
    /// cannot race, at the head of the ice river, where the sled is to be had.
    /// </summary>
    public class DogRaceDirector : MonoBehaviour
    {
        public static DogRaceDirector Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private readonly DogRaceClock _clock = new DogRaceClock();
        private readonly DogRaceRivals _rivals = new DogRaceRivals();
        private Transform _rider;
        private TerrainGenerator _terrain;

        /// <summary>How far the race has come: Off in every other mode.</summary>
        public DogRaceState State { get; private set; }

        /// <summary>There is a race.</summary>
        public bool IsOn => State != DogRaceState.Off;

        /// <summary>How much of the way down is worked out, 0 to 1, while GettingReady.</summary>
        public float ReadyShare { get; private set; }

        /// <summary>Seconds to the start, while Counting.</summary>
        public float CountLeft { get; private set; }

        /// <summary>The laps, their times and splits; the rivals and where they are. Only of use while IsOn.</summary>
        public DogRaceClock Clock => _clock;
        public DogRaceRivals Rivals => _rivals;

        /// <summary>The rider's place among the four (1 to 4), and course z of the sled.</summary>
        public int Place { get; private set; } = 1;
        public double RiderZ { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetPlayer(GameObject player)
        {
            _rider = player != null ? player.transform : null;
        }

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        /// <summary>A race may be picked soon (the title's mode, the camp): begin to work out the way, a little a frame. Costs nothing when it is ready.</summary>
        public void PrepareAhead()
        {
        }
    }
}
