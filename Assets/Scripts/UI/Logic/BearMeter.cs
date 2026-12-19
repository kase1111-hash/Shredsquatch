using System;
using Shredsquatch.UI.Layout;
using Shredsquatch.Wildlife;

namespace Shredsquatch.UI
{
    /// <summary>What the bear meter's caption says.</summary>
    public enum BearCaption
    {
        Bear,       // the chase is on
        Stumbled,   // a throw has it down for a moment
        GotAway     // the chase ended without a tag
    }

    /// <summary>
    /// The HUD's bear meter, apart from the HUD: up while a bear chase is on
    /// (WildlifeDirector.Bear), fuller the closer the rider gets, with the gap in metres. A chase
    /// that ends without a tag leaves it up a moment longer, saying so, its bar draining; a tag
    /// takes it down at once, for the announcement. The chase's status decides, every frame, and
    /// the news adds the ending: the order the two arrive in within a frame does not matter, and
    /// once the news has ended a chase, a status still reporting it does not bring it back.
    /// </summary>
    public sealed class BearMeter
    {
        /// <summary>How long "BEAR  GOT AWAY" stays up after a chase ends without a tag, seconds.</summary>
        public const float GotAwaySeconds = 1.5f;

        /// <summary>The gap shown is held to this, metres.</summary>
        public const int MaxMetres = 9999;

        private float _gotAwayTimer;
        private float _lastFill;
        private bool _ended;    // the news ended the chase; the status has not caught up yet

        /// <summary>The meter is up.</summary>
        public bool Visible { get; private set; }

        /// <summary>What its caption says.</summary>
        public BearCaption Caption { get; private set; }

        /// <summary>How full its bar is, 0 to 1: fuller is closer to the tag.</summary>
        public float Fill { get; private set; }

        /// <summary>The gap from the rider to the bear, whole metres.</summary>
        public int Metres { get; private set; }

        /// <summary>Follow the chase for a frame.</summary>
        public void Update(in BearStatus status, float dt)
        {
            if (!status.Active) _ended = false;

            if (status.Active && !_ended)
            {
                // A chase is on (a new one ends whatever the last one left up)
                _gotAwayTimer = 0f;
                Visible = true;
                Caption = status.Stumbling ? BearCaption.Stumbled : BearCaption.Bear;
                Fill = status.Closeness;
                _lastFill = Fill;
                Metres = MetresOf(status.Gap);
                return;
            }

            if (_gotAwayTimer > 0f)
            {
                _gotAwayTimer -= dt;
                if (_gotAwayTimer > 0f)
                {
                    Fill = _lastFill * (_gotAwayTimer / GotAwaySeconds);
                    return;
                }
                _gotAwayTimer = 0f;
            }

            Visible = false;
            Fill = 0f;
        }

        /// <summary>The chase ended without a tag: say so for a moment, then go.</summary>
        public void GotAway()
        {
            _ended = true;
            _gotAwayTimer = GotAwaySeconds;
            Visible = true;
            Caption = BearCaption.GotAway;
        }

        /// <summary>The rider tagged it: the meter goes at once.</summary>
        public void Tagged()
        {
            _ended = true;
            _gotAwayTimer = 0f;
            Visible = false;
            Caption = BearCaption.Bear;
            Fill = 0f;
        }

        /// <summary>A new run, or the title: nothing up.</summary>
        public void Reset()
        {
            _ended = false;
            _gotAwayTimer = 0f;
            _lastFill = 0f;
            Visible = false;
            Caption = BearCaption.Bear;
            Fill = 0f;
            Metres = 0;
        }

        /// <summary>The caption's words.</summary>
        public static string Text(BearCaption caption)
        {
            switch (caption)
            {
                case BearCaption.Stumbled: return HudLayout.BearStumbled;
                case BearCaption.GotAway: return HudLayout.BearGotAway;
                default: return HudLayout.BearName;
            }
        }

        /// <summary>
        /// The gap as whole metres. Once the rider is past the bear the gap runs negative; the
        /// meter shows how far away it is all the same.
        /// </summary>
        public static int MetresOf(float gap)
        {
            if (float.IsNaN(gap)) return 0;
            double metres = Math.Round(Math.Abs((double)gap), MidpointRounding.AwayFromZero);
            return metres >= MaxMetres ? MaxMetres : (int)metres;
        }
    }
}
