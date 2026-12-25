using System;
using UnityEngine;

namespace Shredsquatch.Wildlife
{
    /// <summary>Something an animal did, for whoever reacts to it (sounds, the HUD, achievements).</summary>
    public readonly struct WildlifeNews
    {
        public readonly WildlifeMoment Moment;

        /// <summary>Where it happened: the animal, or the middle of the herd or the flock.</summary>
        public readonly Vector3 Position;

        /// <summary>
        /// The animal (or the herd's or flock's root) it happened to, for a sound that follows it.
        /// May be null. Pooled: it is deactivated, not destroyed, when the animal leaves.
        /// </summary>
        public readonly Transform Source;

        /// <summary>How many: birds in the flock, elk in the herd; 1 otherwise.</summary>
        public readonly int Count;

        /// <summary>BearTagged: the points paid (0 when nothing was paid, the run being over).</summary>
        public readonly int Points;

        /// <summary>BearTagged and BearGotAway: how the chase ended.</summary>
        public readonly BearEnd End;

        /// <summary>FoxBolted: it broke cover from hiding (the rider found it), rather than running before it hid.</summary>
        public readonly bool WasHidden;

        /// <summary>The owls' moments: which owl it was (AnimalKind.Bird where nobody said).</summary>
        public readonly AnimalKind Animal;

        public WildlifeNews(WildlifeMoment moment, Vector3 position, Transform source, int count = 1, int points = 0,
            BearEnd end = BearEnd.None, bool wasHidden = false, AnimalKind animal = AnimalKind.Bird)
        {
            Moment = moment;
            Position = position;
            Source = source;
            Count = count;
            Points = points;
            End = end;
            WasHidden = wasHidden;
            Animal = animal;
        }
    }

    /// <summary>
    /// The animals tell the rest of the game what they do through this one event, so none of them
    /// needs a reference to the sounds, the HUD or the achievements. Static: subscribers must
    /// unsubscribe in OnDestroy. Raise it only from the main thread, never from inside a handler.
    /// </summary>
    public static class WildlifeEvents
    {
        private static Action<WildlifeNews> _happened;

        // The listeners one by one, rebuilt only when one subscribes or unsubscribes, so raising
        // allocates nothing
        private static Delegate[] _listeners = Array.Empty<Delegate>();

        /// <summary>An animal did something (WildlifeNews.Moment says what).</summary>
        public static event Action<WildlifeNews> Happened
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

        // With domain reload off in the editor, statics outlive the objects that subscribed
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _happened = null;
            _listeners = Array.Empty<Delegate>();
        }

        public static void Raise(in WildlifeNews news)
        {
            Delegate[] listeners = _listeners;
            for (int i = 0; i < listeners.Length; i++)
            {
                // One bad listener must not stop the others, nor count toward error recovery
                try
                {
                    ((Action<WildlifeNews>)listeners[i]).Invoke(news);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[WildlifeEvents] a listener failed: " + e.Message);
                }
            }
        }

        private static Delegate[] Listeners(Delegate handlers)
        {
            return handlers != null ? handlers.GetInvocationList() : Array.Empty<Delegate>();
        }
    }
}
