using System;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    public enum SkiJumpState
    {
        /// <summary>Nobody has jumped yet, or the jump before is long gone.</summary>
        Idle = 0,
        /// <summary>Over the edge of a table and not down yet: the metres count.</summary>
        Flying = 1,
        Landed = 2,
        Bailed = 3
    }

    /// <summary>
    /// The rider's jumps off the ski jumps: Step is told every frame where they are and sees them cross the edge of a table;
    /// Land hears of every trick that was scored and takes the first landing after that. Keeps the best of the run. A lip of
    /// the lane beside, a rail on the way or a jump somewhere else is none of its business. No engine.
    /// </summary>
    public sealed class SkiJumpLog
    {
        // A step longer than this is no riding (a rescue, a new run); standing on the snow this long after the edge without a word of a landing
        // ends the jump: they rolled over it
        private const double MaxStep = 25;
        private const float Rolled = 0.6f;

        // Beside the table by this much still counts (m): the board is wider than its middle
        private const double Beside = 0.8;

        private double _x, _z;
        private bool _known;
        private float _grounded;

        public SkiJumpState State { get; private set; }

        /// <summary>The jump that was flown last, or is being flown. Its LipZ is 0 before there was one.</summary>
        public SkiJumpPlace Place { get; private set; }

        /// <summary>Whole metres from the edge: of now while flying, of the landing after it.</summary>
        public int Metres { get; private set; }

        /// <summary>What was landed, points and all.</summary>
        public LastTrick Trick { get; private set; }
        public int Points => State == SkiJumpState.Landed ? Trick.Points : 0;

        /// <summary>The best points and the most metres (landed, not bailed) of the run, and how many jumps were landed.</summary>
        public int BestPoints { get; private set; }
        public int BestMetres { get; private set; }
        public int Jumps { get; private set; }

        /// <summary>The jump that State tells of is the best (or the longest) of the run.</summary>
        public bool IsBest { get; private set; }
        public bool IsLongest { get; private set; }

        /// <summary>One more whenever the board has something new to say; the metres in the air do not count here.</summary>
        public int Changes { get; private set; }

        /// <summary>A new run: nothing has been jumped.</summary>
        public void Reset()
        {
            State = SkiJumpState.Idle;
            Place = default;
            Trick = default;
            Metres = BestPoints = BestMetres = Jumps = 0;
            IsBest = IsLongest = _known = false;
            _grounded = 0f;
            Changes++;
        }

        /// <summary>Not near a ski jump: the next step starts afresh. A flight that ended nowhere is forgotten.</summary>
        public void Away()
        {
            _known = false;
            if (State == SkiJumpState.Flying) Set(SkiJumpState.Idle);
        }

        /// <summary>Where the rider is now (course metres) and the jump of the lane they are in.</summary>
        public void Step(in SkiJumpPlace place, double x, double z, bool grounded, float seconds)
        {
            double fromX = _x, fromZ = _z;
            bool rode = _known && Math.Abs(z - fromZ) < MaxStep && Math.Abs(x - fromX) < MaxStep;
            _x = x;
            _z = z;
            _known = true;
            if (!rode)
            {
                if (State == SkiJumpState.Flying) Set(SkiJumpState.Idle);
                return;
            }

            if (fromZ < place.LipZ && z >= place.LipZ && Math.Abs(place.Across(x)) <= place.TableHalf + Beside)
            {
                Place = place;
                Trick = default;
                IsBest = IsLongest = false;
                _grounded = 0f;
                Metres = Whole(z);
                Set(SkiJumpState.Flying);
                return;
            }

            if (State != SkiJumpState.Flying) return;
            _grounded = grounded ? _grounded + seconds : 0f;
            if (_grounded > Rolled) Set(SkiJumpState.Idle);
            else if (!grounded) Metres = Whole(z);
        }

        /// <summary>A trick was scored, or a landing went wrong (TrickController.OnTrickScored), at a course z. True when it was a ski jump.</summary>
        public bool Land(double z, in LastTrick trick)
        {
            if (State != SkiJumpState.Flying) return false;
            bool bail = trick.Kind == LastTrickKind.Bail;
            if (!bail && trick.Kind != LastTrickKind.Air && trick.Kind != LastTrickKind.PlainAir) return false;
            // The hop that was landed on the table itself, a moment ago
            if (z < Place.LipZ) return false;

            Trick = trick;
            Metres = Whole(z);
            if (!bail)
            {
                Jumps++;
                IsBest = trick.Points > BestPoints;
                IsLongest = Metres > BestMetres;
                if (IsBest) BestPoints = trick.Points;
                if (IsLongest) BestMetres = Metres;
            }
            Set(bail ? SkiJumpState.Bailed : SkiJumpState.Landed);
            return true;
        }

        private int Whole(double z) => (int)Math.Max(0, Math.Floor(Place.Metres(z)));

        private void Set(SkiJumpState state)
        {
            State = state;
            Changes++;
        }
    }
}
