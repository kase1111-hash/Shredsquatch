using System;

namespace Shredsquatch.Core
{
    /// <summary>One press as the sequence sees it. A press may be good for two of them: the A key steers left too.</summary>
    [Flags]
    public enum SequencePress
    {
        None = 0,
        Up = 1,
        Down = 2,
        Left = 4,
        Right = 8,
        B = 16,
        A = 32,

        /// <summary>The keyboard's A, which steers left: it is whichever of the two is wanted.</summary>
        LetterA = 64
    }

    /// <summary>What a frame's presses came to.</summary>
    public enum SequenceStep
    {
        Nothing,
        /// <summary>One short of the end: a menu should let this press go by.</summary>
        NextToLast,
        /// <summary>The whole sequence is in.</summary>
        Done
    }

    /// <summary>
    /// Watches for the old button sequence that turns SecretCode on and off. It looks back over the last few
    /// presses rather than counting up from the first, so a wrong one costs no more than it must: one up too
    /// many at the start still leaves the last two good. Standing still for Patience seconds forgets it all.
    /// </summary>
    public sealed class ButtonSequence
    {
        /// <summary>The longest wait between two presses, seconds.</summary>
        public const float Patience = 2f;

        private static readonly SequencePress[] s_steps =
        {
            SequencePress.Up, SequencePress.Up, SequencePress.Down, SequencePress.Down,
            SequencePress.Left, SequencePress.Right, SequencePress.Left, SequencePress.Right,
            SequencePress.B, SequencePress.A
        };

        /// <summary>Presses in the whole sequence.</summary>
        public static int Length => s_steps.Length;

        /// <summary>The most presses one frame can hold: one of each.</summary>
        public const int MostAtOnce = 7;

        private readonly SequencePress[] _last = new SequencePress[s_steps.Length];
        private int _kept;
        private float _at;

        /// <summary>How many of the last presses are the sequence's own beginning.</summary>
        public int Progress { get; private set; }

        /// <summary>Every press there has been: the sequence's first one was Length presses before the last.</summary>
        public int Presses { get; private set; }

        /// <summary>Forget what has been pressed.</summary>
        public void Forget()
        {
            _kept = 0;
            Progress = 0;
        }

        /// <summary>
        /// A frame's presses at now, in seconds that do not stop with the game. With more than one at once the
        /// wanted one is taken first: nobody presses two buttons in quite the same frame on purpose.
        /// </summary>
        public SequenceStep Press(SequencePress pressed, float now)
        {
            if (pressed == SequencePress.None) return SequenceStep.Nothing;
            if (now - _at > Patience || now < _at) Forget();
            _at = now;

            while (pressed != SequencePress.None)
            {
                SequencePress one = Pick(pressed);
                pressed &= ~one;
                Take(one);
                if (Progress < s_steps.Length) continue;
                Forget();
                return SequenceStep.Done;
            }
            return Progress == s_steps.Length - 1 ? SequenceStep.NextToLast : SequenceStep.Nothing;
        }

        private SequencePress Pick(SequencePress pressed)
        {
            SequencePress first = SequencePress.None;
            for (int bit = 1; bit <= (int)SequencePress.LetterA; bit <<= 1)
            {
                var one = (SequencePress)bit;
                if ((pressed & one) == 0) continue;
                if (Fits(one, s_steps[Progress])) return one;
                if (first == SequencePress.None) first = one;
            }
            return first;
        }

        private void Take(SequencePress one)
        {
            Presses++;
            if (_kept == _last.Length)
            {
                Array.Copy(_last, 1, _last, 0, _last.Length - 1);
                _kept--;
            }
            _last[_kept++] = one;

            // The longest run of presses up to now that the sequence begins with
            for (int length = _kept; length > 0; length--)
            {
                if (!Begins(length)) continue;
                Progress = length;
                return;
            }
            Progress = 0;
        }

        private bool Begins(int length)
        {
            for (int i = 0; i < length; i++)
            {
                if (!Fits(_last[_kept - length + i], s_steps[i])) return false;
            }
            return true;
        }

        private static bool Fits(SequencePress press, SequencePress step)
        {
            if (press == SequencePress.LetterA) return step == SequencePress.Left || step == SequencePress.A;
            return press == step;
        }

        /// <summary>
        /// What a finger did, from where it came down to where it was lifted, y upward: a swipe is the way it
        /// went; a tap, where a swipe is not wanted, is the button that is. In units of the page, so that it takes
        /// the same swipe on a phone as on a big screen.
        /// </summary>
        public SequencePress Finger(float fromX, float fromY, float toX, float toY)
        {
            float x = toX - fromX, y = toY - fromY;
            float ax = MathF.Abs(x), ay = MathF.Abs(y);
            float far = MathF.Max(ax, ay);
            if (far < SwipeLength) return Progress == s_steps.Length - 1 ? SequencePress.A : SequencePress.B;

            // Slantwise is nobody's direction
            if (MathF.Min(ax, ay) > far * MostSlant) return SequencePress.None;
            if (ax > ay) return x > 0f ? SequencePress.Right : SequencePress.Left;
            return y > 0f ? SequencePress.Up : SequencePress.Down;
        }

        /// <summary>A finger that went less far than this tapped. Canvas units: the page is about 1080 high.</summary>
        public const float SwipeLength = 34f;

        private const float MostSlant = 0.75f;
    }
}
