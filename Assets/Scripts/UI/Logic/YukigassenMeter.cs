using System;
using Shredsquatch.Yukigassen;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The HUD's snow gauntlet row, apart from the HUD, in the bear meter's place while the game is on and for a moment after it: "YOU 5" on
    /// the left, "THEM 3" on the right, and between them a bar of how far down it the rider is, gold while they are winning, red while they
    /// are not. A side whose number has just gone up flashes. A text is made only when its number changes.
    /// </summary>
    public sealed class YukigassenMeter
    {
        /// <summary>How long the row stays once it is over, and how long a number flashes (s).</summary>
        public const float DoneSeconds = 3f, FlashSeconds = 0.6f;

        private float _left, _youFlash, _themFlash;
        private int _landed = -1, _taken = -1;

        public bool Visible { get; private set; }

        /// <summary>The two ends of the row.</summary>
        public string You { get; private set; }
        public string Them { get; private set; }

        /// <summary>The share of the gauntlet ridden, 0 to 1.</summary>
        public float Fill { get; private set; }

        /// <summary>Who is ahead.</summary>
        public YukigassenResult Standing { get; private set; }

        public bool YouFlash => _youFlash > 0f;
        public bool ThemFlash => _themFlash > 0f;

        /// <summary>One frame of the game: running, how it stands, and how far down it is.</summary>
        public void Update(YukigassenPhase phase, in YukigassenScore score, float progress, float dt)
        {
            if (phase == YukigassenPhase.Running) _left = DoneSeconds;
            else if (phase == YukigassenPhase.Done) _left = Math.Max(0f, _left - Math.Max(0f, dt));
            else _left = 0f;

            if (_left <= 0f)
            {
                if (Visible) Reset();
                return;
            }

            _youFlash = Math.Max(0f, _youFlash - dt);
            _themFlash = Math.Max(0f, _themFlash - dt);
            if (score.Landed != _landed)
            {
                if (_landed >= 0 && score.Landed > _landed) _youFlash = FlashSeconds;
                _landed = score.Landed;
                You = YukigassenText.You(_landed);
            }
            if (score.Taken != _taken)
            {
                if (_taken >= 0 && score.Taken > _taken) _themFlash = FlashSeconds;
                _taken = score.Taken;
                Them = YukigassenText.Them(_taken);
            }
            Visible = true;
            Fill = Math.Max(0f, Math.Min(1f, progress));
            Standing = score.Result;
        }

        /// <summary>A new run, or the title: nothing up.</summary>
        public void Reset()
        {
            Visible = false;
            You = Them = null;
            Fill = _left = _youFlash = _themFlash = 0f;
            _landed = _taken = -1;
            Standing = YukigassenResult.Even;
        }
    }
}
