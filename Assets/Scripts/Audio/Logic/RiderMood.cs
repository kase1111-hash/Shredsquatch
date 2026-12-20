using System;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// When the rider speaks, and what: a gasp at the Sasquatch's entrance roar and on its first
    /// close approach, panicked yelps when it is right behind, a cheer when a trick lands (and a
    /// big one for tagging a bear), an oof at a wipeout, a phew when it is dazed right behind, a
    /// scream down a crevasse.
    /// The rider has one mouth: a line cuts off only a line that matters less (Priority), and
    /// after the scream there is nothing more to say until the next run.
    /// Engine-free: GameAudioDirector feeds it the game and the time (Time.time, so nothing
    /// counts down under the pause menu) and says the lines it returns.
    /// </summary>
    public sealed class RiderMood
    {
        public const float GaspDistance = 150f;         // m: its first close approach
        public const float GaspRearmDistance = 300f;    // it must drop back this far before the next gasp
        public const float YelpDistance = 50f;          // m: right behind
        public const float YelpInterval = 4.5f;         // s between yelps while it stays there
        public const float RoarGaspDelay = 1f;          // the roar reaches the rider, then the gasp
        public const float CheerCooldown = 2.5f;
        public const float CheerDelay = 0.15f;          // lets the trick sting's attack through first
        public const int BigCheerPoints = 3000;
        public const int BigCheerCombo = 3;
        public const int GrindCheerPoints = 1000;       // a long grind is worth a cheer too
        public const float PhewDistance = 120f;
        public const float PhewDelay = 0.6f;            // after the bonk on its head
        public const string PlainAir = "Air";           // TrickController's name for a jump with no trick

        private bool _gaspArmed = true;
        private bool _falling;
        private float _nextYelp = float.NegativeInfinity;
        private float _lastCheer = float.NegativeInfinity;
        private RiderLine _pending = RiderLine.None;
        private float _pendingAt;
        private RiderLine _speaking = RiderLine.None;
        private float _speakingUntil = float.NegativeInfinity;

        /// <summary>True from the fall into a crevasse until Reset.</summary>
        public bool IsFalling => _falling;

        /// <summary>A new run, or back to the menu: forget everything.</summary>
        public void Reset()
        {
            _gaspArmed = true;
            _falling = false;
            _nextYelp = float.NegativeInfinity;
            _lastCheer = float.NegativeInfinity;
            _pending = RiderLine.None;
            _pendingAt = 0f;
            _speaking = RiderLine.None;
            _speakingUntil = float.NegativeInfinity;
        }

        /// <summary>How much a line matters. A line cuts off only lines that matter less.</summary>
        public static int Priority(RiderLine line)
        {
            switch (line)
            {
                case RiderLine.SmallCheer:
                case RiderLine.Phew:
                    return 1;
                case RiderLine.BigCheer:
                    return 2;
                case RiderLine.Oof:
                case RiderLine.Gasp:
                case RiderLine.Yelp:
                    return 3;
                case RiderLine.FallScream:
                    return 4;
                default:
                    return 0;
            }
        }

        /// <summary>The line still being said at a time, or None.</summary>
        public RiderLine SpeakingAt(float time)
        {
            return time < _speakingUntil ? _speaking : RiderLine.None;
        }

        /// <summary>Whether a line may start now: the mouth is free, or busy with a line that matters less.</summary>
        public bool CanSay(RiderLine line, float time)
        {
            if (line == RiderLine.None) return false;
            if (_falling && line != RiderLine.FallScream) return false;

            RiderLine current = SpeakingAt(time);
            return current == RiderLine.None || Priority(line) > Priority(current);
        }

        /// <summary>Record that a line started and how long it will be heard.</summary>
        public void Said(RiderLine line, float time, float seconds)
        {
            _speaking = line;
            _speakingUntil = time + Math.Max(0f, seconds);
        }

        /// <summary>A line that was waiting (a cheer after the trick sting, a gasp after the roar) and is due now, or None.</summary>
        public RiderLine Update(float time)
        {
            if (_pending == RiderLine.None || time < _pendingAt) return RiderLine.None;

            RiderLine line = _pending;
            _pending = RiderLine.None;
            return line;
        }

        /// <summary>
        /// The chase, every frame of a run: whether the Sasquatch is out, how far behind it is and
        /// whether it is dazed. Returns a fear line to say now, or None.
        /// </summary>
        public RiderLine UpdateChase(float time, bool active, float distance, bool stunned)
        {
            if (!active || distance > GaspRearmDistance)
            {
                _gaspArmed = true;
                return RiderLine.None;
            }

            // Not while it stands there seeing stars, and not on the way down a crevasse
            if (_falling || stunned) return RiderLine.None;

            if (distance < YelpDistance)
            {
                _gaspArmed = false;
                if (time < _nextYelp) return RiderLine.None;

                _nextYelp = time + YelpInterval;
                return RiderLine.Yelp;
            }

            if (distance < GaspDistance && _gaspArmed)
            {
                _gaspArmed = false;
                return RiderLine.Gasp;
            }
            return RiderLine.None;
        }

        /// <summary>A trick landed. Plain air is not worth a cheer; a big score or a long combo gets the big one.</summary>
        public void TrickLanded(float time, string trickName, int points, int combo)
        {
            if (points <= 0 || string.IsNullOrEmpty(trickName) || trickName == PlainAir) return;
            Cheer(time, points >= BigCheerPoints || combo >= BigCheerCombo);
        }

        /// <summary>A grind finished: a long one is cheered like a trick.</summary>
        public void GrindLanded(float time, int points)
        {
            if (points < GrindCheerPoints) return;
            Cheer(time, points >= BigCheerPoints);
        }

        /// <summary>A wipeout: an oof, and any cheer still waiting is dropped.</summary>
        public RiderLine Crashed()
        {
            if (_falling) return RiderLine.None;
            if (Priority(_pending) < Priority(RiderLine.Oof)) _pending = RiderLine.None;
            return RiderLine.Oof;
        }

        /// <summary>The Sasquatch's entrance roar: a gasp a moment later.</summary>
        public void SasquatchAppeared(float time)
        {
            Schedule(RiderLine.Gasp, time + RoarGaspDelay);
        }

        /// <summary>The Sasquatch dazed by a hit: a phew, if it was right behind.</summary>
        public void SasquatchDazed(float time, float distance)
        {
            if (distance > PhewDistance) return;
            Schedule(RiderLine.Phew, time + PhewDelay);
        }

        /// <summary>
        /// The rider tagged a bear: the big cheer. A tag is rarer than any trick, so it is cheered
        /// even straight after a trick's cheer; trick cheers then rest as after any other.
        /// </summary>
        public void BearTagged(float time)
        {
            if (_falling) return;

            _lastCheer = time;
            Schedule(RiderLine.BigCheer, time + CheerDelay);
        }

        /// <summary>Into a crevasse: the scream (once), and nothing else until Reset.</summary>
        public RiderLine Fell()
        {
            if (_falling) return RiderLine.None;

            _falling = true;
            _pending = RiderLine.None;
            return RiderLine.FallScream;
        }

        private void Cheer(float time, bool big)
        {
            if (time - _lastCheer < CheerCooldown) return;

            _lastCheer = time;
            Schedule(big ? RiderLine.BigCheer : RiderLine.SmallCheer, time + CheerDelay);
        }

        private void Schedule(RiderLine line, float at)
        {
            if (_falling) return;

            // One line waits at a time; a later one replaces it unless it matters less
            if (_pending != RiderLine.None && Priority(line) < Priority(_pending)) return;
            _pending = line;
            _pendingAt = at;
        }
    }
}
