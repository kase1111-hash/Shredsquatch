using System;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>What the chase meter's caption says.</summary>
    public enum ChaseCaption
    {
        /// <summary>The Sasquatch is hunting.</summary>
        Hunting = 0,
        /// <summary>A throw has it dazed for a moment.</summary>
        Dazed = 1,
        /// <summary>It escaped from view or gave up: the bar drains, then the meter goes.</summary>
        Lost = 2
    }

    /// <summary>
    /// The HUD's chase meter, apart from the HUD (the BearMeter pattern): up while the Sasquatch
    /// hunts, fuller the closer it is along the course, with the gap in metres. When it escapes
    /// or gives up the meter says "SASQUATCH  LOST" for a few seconds, its bar draining, then goes.
    /// </summary>
    public sealed class ChaseMeter
    {
        /// <summary>The gaps it turns colour at: the run's difficulty's. A new run sets them; Reset leaves them.</summary>
        public ChaseGaps Gaps { get; set; } = ChaseGaps.Normal;

        /// <summary>How long "SASQUATCH  LOST" stays up, seconds.</summary>
        public const float LostSeconds = 4f;

        /// <summary>The gap shown is held to this, metres.</summary>
        public const int MaxMetres = 9999;

        private float _lostTimer;
        private float _lostFill;

        /// <summary>The meter is up.</summary>
        public bool Visible { get; private set; }

        /// <summary>What its caption says.</summary>
        public ChaseCaption Caption { get; private set; }

        /// <summary>How full its bar is, 0 to 1: 1 at no gap to 0 at Gaps.Bar.</summary>
        public float Fill { get; private set; }

        /// <summary>The course gap, whole metres, 0 to MaxMetres (frozen while Lost).</summary>
        public int Metres { get; private set; }

        /// <summary>Hunting, not dazed, and closer than Gaps.Pulse.</summary>
        public bool Pulsing { get; private set; }

        /// <summary>The danger vignette's strength, 0 at Gaps.Danger to 1 at Gaps.Nearest; 0 when not hunting.</summary>
        public float Danger { get; private set; }

        /// <summary>Follow the chase for a frame: hunting shows the meter and follows the gap.</summary>
        public void Update(bool hunting, float gap, bool dazed, float dt)
        {
            if (hunting)
            {
                _lostTimer = 0f;
                Visible = true;
                Caption = dazed ? ChaseCaption.Dazed : ChaseCaption.Hunting;
                Fill = Gaps.FillOf(gap);
                Metres = MetresOf(gap);
                Pulsing = !dazed && gap < Gaps.Pulse;
                Danger = Gaps.DangerOf(gap);
                return;
            }

            Pulsing = false;
            Danger = 0f;
            if (_lostTimer > 0f)
            {
                _lostTimer -= dt;
                if (_lostTimer > 0f)
                {
                    Fill = _lostFill * (_lostTimer / LostSeconds);
                    return;
                }
                _lostTimer = 0f;
            }

            Visible = false;
            Fill = 0f;
        }

        /// <summary>The Sasquatch escaped or gave up: say so, drain the bar over LostSeconds, then go.</summary>
        public void Lost()
        {
            _lostTimer = LostSeconds;
            _lostFill = Fill;
            Visible = true;
            Caption = ChaseCaption.Lost;
            Pulsing = false;
            Danger = 0f;
        }

        /// <summary>A new run, a new Sasquatch, or the title: nothing up.</summary>
        public void Reset()
        {
            _lostTimer = 0f;
            _lostFill = 0f;
            Visible = false;
            Caption = ChaseCaption.Hunting;
            Fill = 0f;
            Metres = 0;
            Pulsing = false;
            Danger = 0f;
        }

        /// <summary>The caption's words.</summary>
        public static string Text(ChaseCaption caption)
        {
            switch (caption)
            {
                case ChaseCaption.Dazed: return HudLayout.ChaseDazed;
                case ChaseCaption.Lost: return HudLayout.ChaseLost;
                default: return HudLayout.ChaseName;
            }
        }

        /// <summary>The course gap as whole metres, 0 to MaxMetres (a rider level with it or behind it reads 0).</summary>
        public static int MetresOf(float gap)
        {
            if (float.IsNaN(gap) || gap <= 0f) return 0;
            double metres = Math.Round((double)gap, MidpointRounding.AwayFromZero);
            return metres >= MaxMetres ? MaxMetres : (int)metres;
        }
    }
}
