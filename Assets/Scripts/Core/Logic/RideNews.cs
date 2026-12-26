using System;

namespace Shredsquatch.Core
{
    /// <summary>What a short line on the HUD is about.</summary>
    public enum RideNoteKind
    {
        /// <summary>A marked gap cleared: its name and its points.</summary>
        GapCleared = 0,
        /// <summary>A moose charged and missed.</summary>
        MooseDodged = 1,
        /// <summary>The first look at a kind of animal: its name, and how many kinds of how many.</summary>
        AnimalSpotted = 2
    }

    /// <summary>One line of a few words, beside the trick's own words and never in their place.</summary>
    public readonly struct RideNote
    {
        public readonly RideNoteKind Kind;
        /// <summary>In capitals, ready to show ("ROOFTOP GAP"); at most RideNews.LongestText letters.</summary>
        public readonly string Text;
        /// <summary>Points it paid; 0 when it pays nothing.</summary>
        public readonly int Points;

        public RideNote(RideNoteKind kind, string text, int points = 0)
        {
            Kind = kind;
            Text = text;
            Points = points;
        }
    }

    /// <summary>
    /// Whoever has such a line to show raises it here, and the HUD alone shows it. Static: subscribers must
    /// unsubscribe in OnDestroy. Engine-free, so the logic tests compile it.
    /// </summary>
    public static class RideNews
    {
        /// <summary>The most letters a line may have, points apart.</summary>
        public const int LongestText = 28;

        private static Action<RideNote> _onNote;

        // The listeners one by one, rebuilt only when one subscribes or unsubscribes, so raising allocates nothing
        private static Delegate[] _listeners = Array.Empty<Delegate>();

        public static event Action<RideNote> OnNote
        {
            add
            {
                _onNote += value;
                _listeners = Listeners(_onNote);
            }
            remove
            {
                _onNote -= value;
                _listeners = Listeners(_onNote);
            }
        }

#if UNITY_5_3_OR_NEWER
        // With domain reload off in the editor, statics outlive the objects that subscribed
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _onNote = null;
            _listeners = Array.Empty<Delegate>();
        }
#endif

        /// <summary>Tell every listener; one that throws is reported and skipped.</summary>
        public static void Raise(in RideNote note)
        {
            Delegate[] listeners = _listeners;
            for (int i = 0; i < listeners.Length; i++)
            {
                try
                {
                    ((Action<RideNote>)listeners[i]).Invoke(note);
                }
#if UNITY_5_3_OR_NEWER
                catch (Exception e)
                {
                    UnityEngine.Debug.LogWarning("[RideNews] a listener failed: " + e.Message);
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
