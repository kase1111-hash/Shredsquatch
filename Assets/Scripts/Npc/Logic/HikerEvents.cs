using System;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// The one thing the hiker has to tell the rest of the game: he has been found (a snowball, a pellet or the
    /// rider got him). Raised once for each place he hides in during a run. Static: subscribers must unsubscribe in
    /// OnDestroy. Engine-free, so the logic tests compile it.
    /// </summary>
    public static class HikerEvents
    {
        private static Action _onTagged;

        // The listeners one by one, rebuilt only when one subscribes or unsubscribes, so raising allocates nothing
        private static Delegate[] _listeners = Array.Empty<Delegate>();

        /// <summary>The hiker was found.</summary>
        public static event Action OnTagged
        {
            add
            {
                _onTagged += value;
                _listeners = Listeners(_onTagged);
            }
            remove
            {
                _onTagged -= value;
                _listeners = Listeners(_onTagged);
            }
        }

#if UNITY_5_3_OR_NEWER
        // With domain reload off in the editor, statics outlive the objects that subscribed
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _onTagged = null;
            _listeners = Array.Empty<Delegate>();
        }
#endif

        /// <summary>Tell every listener; one that throws is reported and skipped.</summary>
        public static void RaiseTagged()
        {
            Delegate[] listeners = _listeners;
            for (int i = 0; i < listeners.Length; i++)
            {
                try
                {
                    ((Action)listeners[i]).Invoke();
                }
#if UNITY_5_3_OR_NEWER
                catch (Exception e)
                {
                    UnityEngine.Debug.LogWarning("[HikerEvents] a listener failed: " + e.Message);
                }
#else
                catch (Exception)
                {
                    // Off the engine (the logic tests) there is nowhere to report it
                }
#endif
            }
        }

        private static Delegate[] Listeners(Delegate handlers)
        {
            return handlers != null ? handlers.GetInvocationList() : Array.Empty<Delegate>();
        }
    }
}
