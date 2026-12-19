namespace Shredsquatch.Npc
{
    /// <summary>
    /// Keeps the slope from becoming a chatterbox: a rider says at most one line every
    /// RiderCooldown seconds, and the whole slope at most one every GlobalGap seconds.
    /// </summary>
    public sealed class NpcLineGate
    {
        public const float RiderCooldown = 4.5f;
        public const float GlobalGap = 1.5f;

        /// <summary>How long a line that found the gate shut may wait for it to open.</summary>
        public const float WaitSeconds = 1.25f;

        public const float Never = -1000f;

        private float _lastLine = Never;

        public float LastLine => _lastLine;

        public void Reset()
        {
            _lastLine = Never;
        }

        /// <summary>May a rider whose last line was at riderLastLine speak at now?</summary>
        public bool IsOpen(float now, float riderLastLine)
        {
            return now - _lastLine >= GlobalGap && now - riderLastLine >= RiderCooldown;
        }

        public void Spoke(float now)
        {
            _lastLine = now;
        }

        /// <summary>Which line wins when two want to be said: being hit beats fright beats cheering beats small talk.</summary>
        public static int Priority(NpcMood mood)
        {
            switch (mood)
            {
                case NpcMood.Angry: return 3;
                case NpcMood.Scared: return 2;
                case NpcMood.Cheer: return 1;
                default: return 0;
            }
        }
    }

    /// <summary>A line a rider wants to say, waiting a moment for the gate to open.</summary>
    public struct NpcLineRequest
    {
        public bool Active;
        public NpcMood Mood;
        public float Expires;

        /// <summary>Ask to say a line in mood; a stronger mood replaces a weaker waiting one.</summary>
        public void Offer(NpcMood mood, float now)
        {
            if (Active && now <= Expires && NpcLineGate.Priority(mood) < NpcLineGate.Priority(Mood)) return;

            Active = true;
            Mood = mood;
            Expires = now + NpcLineGate.WaitSeconds;
        }

        /// <summary>True when a line is waiting and has not gone stale (a stale one is dropped).</summary>
        public bool IsWaiting(float now)
        {
            if (Active && now > Expires) Active = false;
            return Active;
        }

        public void Clear()
        {
            Active = false;
        }
    }
}
