using System;

namespace Shredsquatch.Core
{
    /// <summary>Something a rider did that is worth an achievement and has no counter of its own.</summary>
    public enum RideFeat
    {
        /// <summary>The ice river's tunnel ridden under the ice from its head to its foot.</summary>
        UnderTheIce = 0,
        /// <summary>Off one rail of a mine shaft and caught by the other.</summary>
        SecondRail = 1
    }

    /// <summary>
    /// Tells the achievements of such a thing: whoever sees it done raises it, each time. Static: subscribers must
    /// unsubscribe in OnDestroy. Engine-free, so the logic tests compile it.
    /// </summary>
    public static class RideFeats
    {
        private static Action<RideFeat> _onDone;

        // The listeners one by one, rebuilt only when one subscribes or unsubscribes, so raising allocates nothing
        private static Delegate[] _listeners = Array.Empty<Delegate>();

        public static event Action<RideFeat> OnDone
        {
            add
            {
                _onDone += value;
                _listeners = Listeners(_onDone);
            }
            remove
            {
                _onDone -= value;
                _listeners = Listeners(_onDone);
            }
        }

#if UNITY_5_3_OR_NEWER
        // With domain reload off in the editor, statics outlive the objects that subscribed
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _onDone = null;
            _listeners = Array.Empty<Delegate>();
        }
#endif

        /// <summary>Tell every listener; one that throws is reported and skipped.</summary>
        public static void Raise(RideFeat feat)
        {
            Delegate[] listeners = _listeners;
            for (int i = 0; i < listeners.Length; i++)
            {
                try
                {
                    ((Action<RideFeat>)listeners[i]).Invoke(feat);
                }
#if UNITY_5_3_OR_NEWER
                catch (Exception e)
                {
                    UnityEngine.Debug.LogWarning("[RideFeats] a listener failed: " + e.Message);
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
