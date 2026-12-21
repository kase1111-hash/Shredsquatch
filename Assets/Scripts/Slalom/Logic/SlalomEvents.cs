using System;

namespace Shredsquatch.Slalom
{
    /// <summary>What happened on a slalom course.</summary>
    public enum SlalomMoment
    {
        /// <summary>The rider crossed a course's start line.</summary>
        Entered = 0,
        /// <summary>A gate was ridden through (Points: paid already through GameManager.ScoreTarget(SlalomGate)).</summary>
        GatePassed = 1,
        /// <summary>A gate was missed: nothing paid; the HUD shows "MISSED".</summary>
        GateMissed = 2,
        /// <summary>The finish line was crossed (Points: the whole course's, the bonuses paid already).</summary>
        Finished = 3,
        /// <summary>The rider left the course unfinished (wide, back uphill or away). A crash is not leaving.</summary>
        Abandoned = 4
    }

    /// <summary>One moment of slalom news.</summary>
    public readonly struct SlalomNews
    {
        /// <summary>What happened.</summary>
        public readonly SlalomMoment Moment;

        /// <summary>Which course nearby it is about (the director's index for it), so a listener can tell two courses apart.</summary>
        public readonly int CourseIndex;

        /// <summary>The 1-based gate it is about (GatePassed, GateMissed); 0 for Entered; the last gate judged otherwise.</summary>
        public readonly int Gate;

        /// <summary>The course's gate count (10).</summary>
        public readonly int Gates;

        /// <summary>Gates passed in a row, this one included (0 after a miss).</summary>
        public readonly int Streak;

        /// <summary>GatePassed: that gate's points; Finished: the whole course's points (gates and bonuses); else 0. Paid already.</summary>
        public readonly int Points;

        /// <summary>Seconds since the first gate (Finished: the course time).</summary>
        public readonly float Seconds;

        /// <summary>No gate missed so far (at Finished: the course was ridden clean, every gate).</summary>
        public readonly bool Clean;

        /// <summary>News of one moment.</summary>
        public SlalomNews(SlalomMoment moment, int courseIndex, int gate, int gates, int streak, int points, float seconds, bool clean)
        {
            Moment = moment;
            CourseIndex = courseIndex;
            Gate = gate;
            Gates = gates;
            Streak = streak;
            Points = points;
            Seconds = seconds;
            Clean = clean;
        }
    }

    /// <summary>
    /// The slalom courses tell the rest of the game what happens through this one event: the
    /// director (SlalomDirector) raises it after paying any points itself (gates through
    /// GameManager.ScoreTarget, bonuses through AddBonusScore); the HUD, the sounds and the
    /// achievements listen. Raisers never call the HUD or the audio themselves. Static:
    /// subscribers must unsubscribe in OnDestroy. Raise it only from the main thread, never from
    /// inside a handler. Engine-free, so the logic tests compile it.
    /// </summary>
    public static class SlalomEvents
    {
        private static Action<SlalomNews> _onNews;

        // The listeners one by one, rebuilt only when one subscribes or unsubscribes, so raising
        // allocates nothing
        private static Delegate[] _listeners = Array.Empty<Delegate>();

        /// <summary>Something happened on a slalom course (SlalomNews.Moment says what).</summary>
        public static event Action<SlalomNews> OnNews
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
        public static void Raise(in SlalomNews news)
        {
            Delegate[] listeners = _listeners;
            for (int i = 0; i < listeners.Length; i++)
            {
                // One bad listener must not stop the others, nor count toward error recovery
                try
                {
                    ((Action<SlalomNews>)listeners[i]).Invoke(news);
                }
#if UNITY_5_3_OR_NEWER
                catch (Exception e)
                {
                    UnityEngine.Debug.LogWarning("[SlalomEvents] a listener failed: " + e.Message);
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
