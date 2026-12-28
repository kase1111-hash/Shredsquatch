using System;
using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The line under the trick popup for what is no trick (RideNews): one at a time, each long enough to read, and
    /// sooner on to the next when one waits. What finds the queue full is not shown: by its turn it would be old.
    /// </summary>
    public sealed class RideNoteLine
    {
        public const int MostWaiting = 3;
        public const float Seconds = 2.2f, HurriedSeconds = 1.4f;
        private const float FadeIn = 0.1f, FadeOut = 0.3f;

        private readonly RideNote[] _waiting = new RideNote[MostWaiting];
        private readonly uint[] _colours = new uint[MostWaiting];
        private int _count;
        private float _age;

        public bool Visible { get; private set; }
        public RideNote Current { get; private set; }
        public uint CurrentColour { get; private set; }

        public float Alpha
        {
            get
            {
                if (!Visible) return 0f;
                float left = (_count > 0 ? HurriedSeconds : Seconds) - _age;
                return Math.Max(0f, Math.Min(1f, Math.Min((_age + 0.02f) / FadeIn, left / FadeOut)));
            }
        }

        /// <summary>One more. False when it is not going to be shown.</summary>
        public bool Add(in RideNote note) => Add(in note, Colour(note.Kind));

        /// <summary>A line of the HUD's own that is no news of the ride, in this colour: a rival gone by in a race.</summary>
        public bool Add(string text, uint colour) => Add(new RideNote(default, text), colour);

        private bool Add(in RideNote note, uint colour)
        {
            if (string.IsNullOrEmpty(note.Text) || _count >= MostWaiting) return false;
            _colours[_count] = colour;
            _waiting[_count++] = note;
            return true;
        }

        public void Clear()
        {
            _count = 0;
            Visible = false;
        }

        /// <summary>True when another line is up now, or none any more.</summary>
        public bool Update(float dt)
        {
            if (Visible)
            {
                _age += dt;
                if (_age < (_count > 0 ? HurriedSeconds : Seconds)) return false;
                Visible = false;
                if (_count == 0) return true;
            }
            if (_count == 0) return false;

            Current = _waiting[0];
            CurrentColour = _colours[0];
            for (int i = 1; i < _count; i++)
            {
                _waiting[i - 1] = _waiting[i];
                _colours[i - 1] = _colours[i];
            }
            _count--;
            _age = 0f;
            Visible = true;
            return true;
        }

        /// <summary>"ROOFTOP GAP  +400".</summary>
        public static string Text(in RideNote note)
        {
            return note.Points > 0 ? note.Text + "  +" + UiText.Number(note.Points) : note.Text;
        }

        /// <summary>A gap in gold, a moose missed in ice, an animal seen in white.</summary>
        public static uint Colour(RideNoteKind kind)
        {
            switch (kind)
            {
                case RideNoteKind.GapCleared: return UiColors.Gold;
                case RideNoteKind.MooseDodged: return UiColors.Ice;
                default: return UiColors.White;
            }
        }
    }
}
