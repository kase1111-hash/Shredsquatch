using System;

namespace Shredsquatch.Modes
{
    /// <summary>One moment of a ski rescue.</summary>
    public readonly struct RescueNews
    {
        /// <summary>What happened.</summary>
        public readonly RescueMoment Moment;

        /// <summary>Skiers brought in so far, this one included.</summary>
        public readonly int Delivered;

        /// <summary>Delivered: what it paid, already in the run's score. Else 0.</summary>
        public readonly int Points;

        /// <summary>PickedUp: the length of the tow. Hurt: how far short of the lodge. Else 0 (m).</summary>
        public readonly double Metres;

        /// <summary>The way leads, or led, to the real Alpine Lodge.</summary>
        public readonly bool AtAlpineLodge;

        /// <summary>Missed: the same skier waits further on.</summary>
        public readonly bool SameSkier;

        public RescueNews(RescueMoment moment, int delivered, int points, double metres, bool atAlpineLodge, bool sameSkier)
        {
            Moment = moment;
            Delivered = delivered;
            Points = points;
            Metres = metres;
            AtAlpineLodge = atAlpineLodge;
            SameSkier = sameSkier;
        }
    }

    /// <summary>
    /// A ski rescue tells the rest of the game what happens through this one event: the director raises it
    /// once the points are paid; the HUD, the sounds and the achievements listen. Static: subscribers must
    /// unsubscribe in OnDestroy. Engine-free, so the logic tests compile it.
    /// </summary>
    public static class RescueEvents
    {
        private static Action<RescueNews> _onNews;

        // The listeners one by one, rebuilt only when one subscribes or unsubscribes, so raising allocates nothing
        private static Delegate[] _listeners = Array.Empty<Delegate>();

        /// <summary>Something happened in a ski rescue (RescueNews.Moment says what).</summary>
        public static event Action<RescueNews> OnNews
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

        /// <summary>Tell every listener; one that throws is reported and skipped.</summary>
        public static void Raise(in RescueNews news)
        {
            Delegate[] listeners = _listeners;
            for (int i = 0; i < listeners.Length; i++)
            {
                try
                {
                    ((Action<RescueNews>)listeners[i]).Invoke(news);
                }
#if UNITY_5_3_OR_NEWER
                catch (Exception e)
                {
                    UnityEngine.Debug.LogWarning("[RescueEvents] a listener failed: " + e.Message);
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
