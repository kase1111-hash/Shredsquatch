using System;
using System.Globalization;
using Shredsquatch.Slalom;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The HUD's slalom row, apart from the HUD: it takes the bear meter's place while the rider
    /// is on a slalom course. "GATE 4/10" over a bar of the gates judged so far, gold while the run
    /// is clean, with the course clock at the right; a missed gate flashes "MISSED  4/10" in red.
    /// It counts the gates itself from the news (SlalomNews carries a streak, not the counts), and
    /// follows one course at a time: news from another course is ignored until this one ends.
    /// </summary>
    public sealed class SlalomMeter
    {
        /// <summary>How long "MISSED" flashes, seconds.</summary>
        public const float MissedSeconds = 1f;

        /// <summary>How long the row stays up after the finish line, seconds.</summary>
        public const float DoneSeconds = 1.5f;

        /// <summary>The course clock is held to this many tenths (99.9 s).</summary>
        public const int MaxTenths = 999;

        private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;
        private static readonly string[] TimeCache = new string[MaxTenths + 1];

        private int _course = -1;
        private int _gate;
        private int _gates;
        private float _seconds;
        private bool _clockRunning;
        private float _missedTimer;
        private float _doneTimer;

        /// <summary>The row is up.</summary>
        public bool Visible { get; private set; }

        /// <summary>"GATE 4/10", or "MISSED  4/10" while a miss flashes.</summary>
        public string Caption { get; private set; }

        /// <summary>The MISSED flash is up (the caption is red).</summary>
        public bool Missing { get; private set; }

        /// <summary>No gate missed yet on this course (the bar is gold, else ice).</summary>
        public bool Clean { get; private set; }

        /// <summary>The share of the course's gates judged so far, 0 to 1.</summary>
        public float Fill { get; private set; }

        /// <summary>Seconds on the course since the first gate, in tenths (the right-hand "12.3 s").</summary>
        public int Tenths { get; private set; }

        /// <summary>Gates passed on this course.</summary>
        public int PassedGates { get; private set; }

        /// <summary>Gates missed on this course.</summary>
        public int MissedGates { get; private set; }

        /// <summary>Take in one moment of slalom news.</summary>
        public void Heard(in SlalomNews news)
        {
            if (news.Moment == SlalomMoment.Entered)
            {
                Begin(news.CourseIndex, news.Gates);
                return;
            }

            // News about a course the row is not showing: a new one takes over only on its entry
            if (!Visible || _doneTimer > 0f || news.CourseIndex != _course) return;

            switch (news.Moment)
            {
                case SlalomMoment.GatePassed:
                    PassedGates++;
                    Judged(news);
                    Missing = false;
                    _missedTimer = 0f;
                    Caption = Gate(_gate, _gates);
                    break;
                case SlalomMoment.GateMissed:
                    MissedGates++;
                    Clean = false;
                    Judged(news);
                    Missing = true;
                    _missedTimer = MissedSeconds;
                    Caption = Missed(_gate, _gates);
                    break;
                case SlalomMoment.Finished:
                    Clean = news.Clean;
                    SetSeconds(news.Seconds);
                    _clockRunning = false;
                    Fill = 1f;
                    Missing = false;
                    _missedTimer = 0f;
                    if (news.Gate > 0) _gate = news.Gate;
                    Caption = Gate(_gate, _gates);
                    _doneTimer = DoneSeconds;
                    break;
                case SlalomMoment.Abandoned:
                    Reset();
                    break;
            }
        }

        /// <summary>Run the course clock and the MISSED and done timers for a frame.</summary>
        public void Tick(float dt)
        {
            if (!Visible) return;
            if (!(dt > 0f)) return;

            if (_doneTimer > 0f)
            {
                _doneTimer -= dt;
                if (_doneTimer <= 0f) Reset();
                return;
            }

            if (_clockRunning) SetSeconds(_seconds + dt);

            if (_missedTimer > 0f)
            {
                _missedTimer -= dt;
                if (_missedTimer <= 0f)
                {
                    _missedTimer = 0f;
                    Missing = false;
                    Caption = Gate(_gate, _gates);
                }
            }
        }

        /// <summary>A new run, or the title: nothing up.</summary>
        public void Reset()
        {
            _course = -1;
            _gate = 0;
            _gates = 0;
            _seconds = 0f;
            _clockRunning = false;
            _missedTimer = 0f;
            _doneTimer = 0f;
            Visible = false;
            Caption = null;
            Missing = false;
            Clean = true;
            Fill = 0f;
            Tenths = 0;
            PassedGates = 0;
            MissedGates = 0;
        }

        private void Begin(int course, int gates)
        {
            Reset();
            _course = course;
            _gates = gates > 0 ? gates : 1;
            Visible = true;
            Caption = Gate(0, _gates);
        }

        private void Judged(in SlalomNews news)
        {
            _gate = news.Gate > 0 ? news.Gate : PassedGates + MissedGates;
            if (news.Gates > 0) _gates = news.Gates;
            int judged = PassedGates + MissedGates;
            Fill = judged >= _gates ? 1f : (float)judged / _gates;
            SetSeconds(news.Seconds);
            _clockRunning = true;
        }

        private void SetSeconds(float seconds)
        {
            if (float.IsNaN(seconds) || seconds < 0f) seconds = 0f;
            _seconds = seconds;
            double tenths = TenthsOf(seconds);
            Tenths = tenths >= MaxTenths ? MaxTenths : (int)tenths;
        }

        // Whole tenths, rounded down; the nudge keeps a stored 21.4 (really 21.399999) from reading as 21.3
        private static double TenthsOf(float seconds)
        {
            return Math.Floor(seconds * 10.0 + 1e-4);
        }

        /// <summary>"GATE 4/10".</summary>
        public static string Gate(int gate, int gates)
        {
            return "GATE " + Math.Max(0, gate).ToString(Culture) + "/" + Math.Max(0, gates).ToString(Culture);
        }

        /// <summary>"MISSED  4/10".</summary>
        public static string Missed(int gate, int gates)
        {
            return "MISSED  " + Math.Max(0, gate).ToString(Culture) + "/" + Math.Max(0, gates).ToString(Culture);
        }

        /// <summary>"12.3 s" from tenths of a second (held to 0..99.9). Each text is made once and reused.</summary>
        public static string Time(int tenths)
        {
            if (tenths < 0) tenths = 0;
            if (tenths > MaxTenths) tenths = MaxTenths;
            string text = TimeCache[tenths];
            if (text == null)
            {
                text = (tenths / 10).ToString(Culture) + "." + (tenths % 10).ToString(Culture) + " s";
                TimeCache[tenths] = text;
            }
            return text;
        }

        /// <summary>The finish announcement's title.</summary>
        public static string FinishTitle(bool clean)
        {
            return clean ? "SLALOM CLEAN!" : "SLALOM DONE";
        }

        /// <summary>"+1,950  10/10 gates in 21.4 s" ("10/10 gates in 21.4 s" when it paid nothing).</summary>
        public static string FinishSubtitle(int points, int passed, int gates, float seconds)
        {
            if (float.IsNaN(seconds) || seconds < 0f) seconds = 0f;
            double tenths = TenthsOf(seconds);
            string line = Math.Max(0, passed).ToString(Culture) + "/" + Math.Max(0, gates).ToString(Culture)
                + " gates in " + Time(tenths >= MaxTenths ? MaxTenths : (int)tenths);
            return points > 0 ? "+" + UiText.Number(points) + "  " + line : line;
        }

        /// <summary>
        /// The results' line for the slaloms a run finished: "Rode a clean slalom!", "Rode a slalom!",
        /// "Rode 3 clean slaloms!", "Rode 3 slaloms!", "Rode 3 slaloms, 2 clean!", or null for none.
        /// </summary>
        public static string News(int courses, int clean)
        {
            if (courses <= 0) return null;
            if (clean < 0) clean = 0;
            if (clean > courses) clean = courses;
            if (courses == 1) return clean == 1 ? "Rode a clean slalom!" : "Rode a slalom!";
            string n = UiText.Number(courses);
            if (clean == courses) return "Rode " + n + " clean slaloms!";
            if (clean == 0) return "Rode " + n + " slaloms!";
            return "Rode " + n + " slaloms, " + UiText.Number(clean) + " clean!";
        }
    }
}
