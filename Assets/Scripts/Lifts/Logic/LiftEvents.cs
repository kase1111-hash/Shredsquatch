using System;

namespace Shredsquatch.Lifts
{
    /// <summary>What happened between the rider and a lift's chairs or cabins.</summary>
    public enum LiftMoment
    {
        /// <summary>The rider hopped a chair while grinding its cable (Points: paid already through GameManager.AddBonusScore).</summary>
        ChairHop = 0,
        /// <summary>The rider hopped a gondola cabin while grinding its cable (Points paid already).</summary>
        CabinHop = 1,
        /// <summary>A chair or cabin knocked the rider off the cable (the knockdown has been asked of CrashHandler).</summary>
        KnockOff = 2
    }

    /// <summary>One moment of lift news. Engine-free: the position is three floats.</summary>
    public readonly struct LiftNews
    {
        /// <summary>What happened.</summary>
        public readonly LiftMoment Moment;

        /// <summary>ChairHop and CabinHop: the points already added; else 0.</summary>
        public readonly int Points;

        /// <summary>Where it happened (world m): the chair's or cabin's grip.</summary>
        public readonly float X, Y, Z;

        /// <summary>News of one moment.</summary>
        public LiftNews(LiftMoment moment, int points, float x, float y, float z)
        {
            Moment = moment;
            Points = points;
            X = x;
            Y = y;
            Z = z;
        }
    }

    /// <summary>
    /// The lifts tell the rest of the game what happens through this one event: the director
    /// (LiftDirector) raises it after paying any points itself through GameManager.AddBonusScore;
    /// the HUD, the sounds and the achievements listen. Raisers never call the HUD or the audio
    /// themselves. Static: subscribers must unsubscribe in OnDestroy. Raise it only from the main
    /// thread, never from inside a handler. Engine-free, so the logic tests compile it.
    /// </summary>
    public static class LiftEvents
    {
        private static Action<LiftNews> _onNews;

        // The listeners one by one, rebuilt only when one subscribes or unsubscribes, so raising
        // allocates nothing
        private static Delegate[] _listeners = Array.Empty<Delegate>();

        /// <summary>Something happened on a lift (LiftNews.Moment says what).</summary>
        public static event Action<LiftNews> OnNews
        {
            add
            {
                _onNews += value;
                _listeners = Listeners(_onNews);
            }
            remove
            {
                _onNews -= value;
                _listeners = Listeners(_onNews);
            }
        }

#if UNITY_5_3_OR_NEWER
        // With domain reload off in the editor, statics outlive the objects that subscribed
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _onNews = null;
            _listeners = Array.Empty<Delegate>();
        }
#endif

        /// <summary>Tell every listener; a listener that throws is reported and skipped. Allocates nothing.</summary>
        public static void Raise(in LiftNews news)
        {
            Delegate[] listeners = _listeners;
            for (int i = 0; i < listeners.Length; i++)
            {
                // One bad listener must not stop the others, nor count toward error recovery
                try
                {
                    ((Action<LiftNews>)listeners[i]).Invoke(news);
                }
#if UNITY_5_3_OR_NEWER
                catch (Exception e)
                {
                    UnityEngine.Debug.LogWarning("[LiftEvents] a listener failed: " + e.Message);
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
