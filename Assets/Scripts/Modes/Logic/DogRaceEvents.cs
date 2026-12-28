using System;

namespace Shredsquatch.Modes
{
    /// <summary>How far a dogsled race has come.</summary>
    public enum DogRaceState
    {
        /// <summary>No race: another mode, or the title.</summary>
        Off = 0,
        /// <summary>The sleds stand at the gate and the way down is still being worked out (DogRaceDirector.ReadyShare).</summary>
        GettingReady = 1,
        /// <summary>READY, SET (DogRaceDirector.CountLeft).</summary>
        Counting = 2,
        Racing = 3
    }

    /// <summary>
    /// What happens in a dogsled race, for whoever shows it or makes a sound of it (HUD, audio). Subscribe in OnEnable, unsubscribe in OnDisable. A
    /// listener that throws is skipped, so the race goes on. Engine-free but for the report.
    /// </summary>
    public static class DogRaceEvents
    {
        /// <summary>A split or a lap was crossed. The coins of a lap are the rider's already.</summary>
        public static event Action<DogRaceNews> OnNews;

        /// <summary>The race's state changed.</summary>
        public static event Action<DogRaceState> OnState;

        /// <summary>The rider went by a rival (true), or a rival (0 to 2) by the rider.</summary>
        public static event Action<int, bool> OnPassed;

#if UNITY_5_3_OR_NEWER
        // With domain reload off in the editor, statics outlive the objects that subscribed
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnNews = null;
            OnState = null;
            OnPassed = null;
        }
#endif

        public static void Raise(DogRaceNews news) => Tell(OnNews, d => ((Action<DogRaceNews>)d)(news));

        public static void Raise(DogRaceState state) => Tell(OnState, d => ((Action<DogRaceState>)d)(state));

        public static void RaisePassed(int rival, bool byRider) => Tell(OnPassed, d => ((Action<int, bool>)d)(rival, byRider));

        // A few times a minute at most, so the list may be made anew
        private static void Tell(Delegate handlers, Action<Delegate> call)
        {
            if (handlers == null) return;
            foreach (Delegate listener in handlers.GetInvocationList())
            {
                try
                {
                    call(listener);
                }
#if UNITY_5_3_OR_NEWER
                catch (Exception e)
                {
                    UnityEngine.Debug.LogWarning("[DogRaceEvents] a listener failed: " + e.Message);
                }
#else
                catch (Exception)
                {
                    // Off the engine (the logic tests) there is nowhere to report it
                }
#endif
            }
        }
    }
}
