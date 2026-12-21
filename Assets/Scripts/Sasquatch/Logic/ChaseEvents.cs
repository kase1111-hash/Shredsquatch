using System;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The chase tells the rest of the game what happens through this one event: SasquatchAI
    /// raises it (Escaped and GaveUp after the points are paid and before the Sasquatch is switched
    /// off; Spawned and Respawned after SasquatchAI.OnSpawn); the HUD, the sounds and the
    /// achievements listen. Static: subscribers must unsubscribe in OnDestroy. Raise it only from
    /// the main thread, never from inside a handler. Engine-free, so the logic tests compile it.
    /// </summary>
    public static class ChaseEvents
    {
        private static Action<ChaseNews> _happened;

        // The listeners one by one, rebuilt only when one subscribes or unsubscribes, so raising
        // allocates nothing
        private static Delegate[] _listeners = Array.Empty<Delegate>();

        /// <summary>Something happened in the chase (ChaseNews.Moment says what).</summary>
        public static event Action<ChaseNews> Happened
        {
            add
            {
                _happened += value;
                _listeners = Listeners(_happened);
            }
            remove
            {
                _happened -= value;
                _listeners = Listeners(_happened);
            }
        }

#if UNITY_5_3_OR_NEWER
        // With domain reload off in the editor, statics outlive the objects that subscribed
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _happened = null;
            _listeners = Array.Empty<Delegate>();
        }
#endif

        /// <summary>Tell every listener; a listener that throws is reported and skipped. Allocates nothing.</summary>
        public static void Raise(in ChaseNews news)
        {
            Delegate[] listeners = _listeners;
            for (int i = 0; i < listeners.Length; i++)
            {
                // One bad listener must not stop the others, nor count toward error recovery
                try
                {
                    ((Action<ChaseNews>)listeners[i]).Invoke(news);
                }
#if UNITY_5_3_OR_NEWER
                catch (Exception e)
                {
                    UnityEngine.Debug.LogWarning("[ChaseEvents] a listener failed: " + e.Message);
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
