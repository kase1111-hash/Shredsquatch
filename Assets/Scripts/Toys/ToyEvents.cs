using System;
using UnityEngine;

namespace Shredsquatch.Toys
{
    /// <summary>How a line is shouted: it picks the speech bubble's style and the voice.</summary>
    public enum ShoutMood
    {
        Chatter,    // a corny line in passing
        Cheer,      // the player did something rad
        Angry,      // the player hit them
        Scared      // the Sasquatch is coming
    }

    /// <summary>Somebody on the slope shouts a line (an NPC rider, mostly).</summary>
    public readonly struct ShoutInfo
    {
        /// <summary>Who is shouting: the bubble follows this transform and drops when it is destroyed or deactivated.</summary>
        public readonly Transform Speaker;

        /// <summary>The line itself, short enough for one bubble (about 40 characters at most).</summary>
        public readonly string Text;

        public readonly ShoutMood Mood;

        /// <summary>The speaker's colour, for the bubble's edge and name.</summary>
        public readonly Color Tint;

        /// <summary>How high above the speaker's origin the bubble sits, metres.</summary>
        public readonly float Height;

        /// <summary>How long it stays up, seconds.</summary>
        public readonly float Seconds;

        public ShoutInfo(Transform speaker, string text, ShoutMood mood, Color tint, float height, float seconds)
        {
            Speaker = speaker;
            Text = text;
            Mood = mood;
            Tint = tint;
            Height = height;
            Seconds = seconds;
        }
    }

    /// <summary>A projectile landed: on a target, or on anything else.</summary>
    public readonly struct ShotLanded
    {
        public readonly AmmoKind Ammo;
        public readonly Vector3 Point;

        /// <summary>It hit something that reacted (an IShotTarget that returned true, or a stun).</summary>
        public readonly bool HitTarget;

        /// <summary>
        /// What it hit paid points for it: that target's GameManager.OnTargetScored was raised
        /// while the shot landed, so it is the last one raised before this report.
        /// </summary>
        public readonly bool Paid;

        public ShotLanded(AmmoKind ammo, Vector3 point, bool hitTarget, bool paid = false)
        {
            Ammo = ammo;
            Point = point;
            HitTarget = hitTarget;
            Paid = paid;
        }
    }

    /// <summary>
    /// The toy-box features talk to the HUD, the world labels and the sounds through these events,
    /// so none of them needs a reference to the others. Static: subscribers must unsubscribe in
    /// OnDestroy. Raise them only from the main thread, never from inside a handler of the same event.
    /// </summary>
    public static class ToyEvents
    {
        /// <summary>A line was shouted (the speech bubbles and the voices listen).</summary>
        public static event Action<ShoutInfo> Shouted;

        /// <summary>A projectile landed (the crosshair's hit marker listens).</summary>
        public static event Action<ShotLanded> ShotLandedAt;

        // With domain reload off in the editor, statics outlive the objects that subscribed
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Shouted = null;
            ShotLandedAt = null;
        }

        public static void Shout(ShoutInfo shout)
        {
            if (shout.Speaker == null || string.IsNullOrEmpty(shout.Text)) return;
            Raise(Shouted, shout, "ToyEvents.Shouted");
        }

        public static void ReportShot(ShotLanded shot)
        {
            Raise(ShotLandedAt, shot, "ToyEvents.ShotLandedAt");
        }

        // One bad listener must not stop the others, nor count toward error recovery as an error
        private static void Raise<T>(Action<T> handlers, T value, string context)
        {
            if (handlers == null) return;

            Delegate[] list = handlers.GetInvocationList();
            for (int i = 0; i < list.Length; i++)
            {
                try
                {
                    ((Action<T>)list[i]).Invoke(value);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[" + context + "] a listener failed: " + e.Message);
                }
            }
        }
    }
}
