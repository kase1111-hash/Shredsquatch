using System;

namespace Shredsquatch.Town
{
    /// <summary>What happened between the rider and the town's traffic.</summary>
    public enum TrafficMoment
    {
        /// <summary>A vehicle sounded its horn: at most once per vehicle, as it comes within about 30 m of the rider and is closing.</summary>
        Horn = 0,
        /// <summary>A plow's blade scraping the road: about every 1.5 s per plow within 80 m of the rider.</summary>
        PlowScrape = 1,
        /// <summary>The rider jumped over a car (Points: paid already through GameManager.AddBonusScore).</summary>
        CarHop = 2,
        /// <summary>The rider jumped over a snow plow (Points paid already).</summary>
        PlowHop = 3,
        /// <summary>A vehicle passed the rider very close without a hit (Points paid already).</summary>
        CloseCall = 4,
        /// <summary>A vehicle knocked the rider down (raised as CrashHandler.Knockdown puts them down).</summary>
        Knockdown = 5,
        /// <summary>The rider rode into a town's streets (for the town's music and sounds).</summary>
        TownEntered = 6,
        /// <summary>The rider left a town's streets.</summary>
        TownLeft = 7
    }

    /// <summary>One moment of traffic news. Engine-free: the position is three floats.</summary>
    public readonly struct TrafficNews
    {
        /// <summary>What happened.</summary>
        public readonly TrafficMoment Moment;

        /// <summary>CarHop, PlowHop and CloseCall: the points already added (GameManager.AddBonusScore); else 0.</summary>
        public readonly int Points;

        /// <summary>Where it happened (world m): the vehicle's position; the rider's for TownEntered and TownLeft.</summary>
        public readonly float X, Y, Z;

        /// <summary>The vehicle was a snow plow (a deeper horn, the scrape); false for a car or van and for TownEntered/TownLeft.</summary>
        public readonly bool IsPlow;

        /// <summary>News of one moment.</summary>
        public TrafficNews(TrafficMoment moment, int points, float x, float y, float z, bool isPlow = false)
        {
            Moment = moment;
            Points = points;
            X = x;
            Y = y;
            Z = z;
            IsPlow = isPlow;
        }
    }

    /// <summary>
    /// The town's traffic tells the rest of the game what happens through this one event: the town
    /// (TownTraffic) raises it and adds any score itself through GameManager; the HUD, the sounds
    /// and the achievements listen. Raisers never call the HUD or the audio themselves. Static:
    /// subscribers must unsubscribe in OnDestroy. Raise it only from the main thread, never from
    /// inside a handler. Engine-free, so the logic tests compile it.
    /// </summary>
    public static class TrafficEvents
    {
        private static Action<TrafficNews> _onNews;

        // The listeners one by one, rebuilt only when one subscribes or unsubscribes, so raising
        // allocates nothing
        private static Delegate[] _listeners = Array.Empty<Delegate>();

        /// <summary>Something happened in the traffic (TrafficNews.Moment says what).</summary>
        public static event Action<TrafficNews> OnNews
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
        public static void Raise(in TrafficNews news)
        {
            Delegate[] listeners = _listeners;
            for (int i = 0; i < listeners.Length; i++)
            {
                // One bad listener must not stop the others, nor count toward error recovery
                try
                {
                    ((Action<TrafficNews>)listeners[i]).Invoke(news);
                }
#if UNITY_5_3_OR_NEWER
                catch (Exception e)
                {
                    UnityEngine.Debug.LogWarning("[TrafficEvents] a listener failed: " + e.Message);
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
