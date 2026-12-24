using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The top of a rock that is ridden: a ledge, a slab (CragStyle), or a great rock's decks (GreatRock.DeckOn). No
    /// ramp climbs onto one. It begins level with the snow, as wide as the rock's blunt upper end, and falls more gently than
    /// the hill does, so the hill drops away on both sides of it until it ends in a hop. A slab bends up to a lip
    /// instead. How high it stands therefore follows from the snow it is really given.
    ///
    /// In the rock's own space: a metres across from its middle, u metres down from its point; heights are snow's. Engine-free.
    /// </summary>
    public sealed class CragDeck
    {
        /// <summary>A deck falls by at least this much a metre, or a slow rider would stand still on it.</summary>
        public const double LeastFall = 0.06;

        /// <summary>The first metres of a deck come out of the snow little by little, whatever way the snow slopes across it.</summary>
        public const double Blend = 9;

        /// <summary>The highest hop off a ledge (m).</summary>
        public const double MostHop = 6.5;

        /// <summary>How steeply a slab's lip climbs (m a metre).</summary>
        public const double LipRise = 0.10;

        /// <summary>The coins on a deck stand this far apart (m).</summary>
        public const double CoinSpacing = 7;

        // At its upper end the deck lies this far under the snow (m), so that there is no edge to meet
        private const double Under = 0.06;

        /// <summary>One stretch of a deck: from here to there down the rock, how high it starts, how much it falls a metre and how it bends.</summary>
        public struct Flight
        {
            public double From, To, Y, Fall, Bend;

            public double At(double u) => Y - Fall * (u - From) + Bend * (u - From) * (u - From);

            /// <summary>Its height's change a metre at u, up counted as more.</summary>
            public double Slope(double u) => -Fall + 2 * Bend * (u - From);
        }

        private readonly Crag _rock;
        private readonly Func<double, double, double> _snow;
        private readonly Func<double, double> _left, _right;
        private readonly Flight[] _flights;

        /// <summary>
        /// snow: the drawn snow's height at a course (x, z). left and right: how far across the deck reaches at u metres down, where it
        /// is not as wide as the rock.
        /// </summary>
        public CragDeck(in Crag rock, Func<double, double, double> snow, Flight[] flights, Func<double, double> left = null, Func<double, double> right = null)
        {
            _rock = rock;
            _snow = snow;
            _flights = flights;
            _left = left;
            _right = right;
        }

        /// <summary>A ledge's or a slab's deck.</summary>
        public static CragDeck For(in Crag rock, Func<double, double, double> snow)
        {
            double top = snow(rock.X, rock.Z), fall = top - snow(rock.X, rock.Z + rock.Length), length = rock.Length;
            Flight only = rock.Style == CragStyle.Slab
                ? new Flight { To = length, Y = top, Fall = Math.Max(LeastFall, fall / length), Bend = (Math.Max(LeastFall, fall / length) + LipRise) / (2 * length) }
                : new Flight { To = length, Y = top, Fall = (fall - EndHeight(in rock, fall)) / length };
            return new CragDeck(in rock, snow, new[] { only });
        }

        /// <summary>How high over the snow a ledge ends, or a slab's lip stands, where the snow falls by this much from the rock's point to its foot (m).</summary>
        public static double EndHeight(in Crag rock, double fall)
        {
            if (rock.Style == CragStyle.Slab) return 0.5 * (Math.Max(LeastFall * rock.Length, fall) + LipRise * rock.Length);
            return Math.Max(0, Math.Min(MostHop, fall - LeastFall * rock.Length));
        }

        public IReadOnlyList<Flight> Flights => _flights;

        /// <summary>How far down from the point the deck ends (m).</summary>
        public double End => _flights[_flights.Length - 1].To;

        /// <summary>How far across it reaches at u metres down: from Left to Right.</summary>
        public double Left(double u) => _left != null ? _left(u) : -_rock.HalfWidthAt(u);
        public double Right(double u) => _right != null ? _right(u) : _rock.HalfWidthAt(u);

        /// <summary>The snow under it.</summary>
        public double Snow(double a, double u) => _snow(_rock.X + a, _rock.Z + u);

        /// <summary>The height of stretch k at (a, u). Near the rock's point it still lies in the snow, as that slopes across.</summary>
        public double At(int k, double a, double u)
        {
            double y = _flights[k].At(u);
            if (k > 0 || u >= Blend) return y;
            double t = Math.Max(0, u / Blend), snow = Snow(a, u) - Under;
            return snow + (y - snow) * t * t * (3 - 2 * t);
        }

        /// <summary>The deck's height at (a, u); false off it.</summary>
        public bool TryAt(double a, double u, out double y)
        {
            y = 0;
            if (!(u >= 0) || !(u <= End) || a < Left(u) || a > Right(u)) return false;
            int k = 0;
            while (k + 1 < _flights.Length && u >= _flights[k].To) k++;
            y = At(k, a, u);
            return true;
        }

        /// <summary>What a rider stands on at (a, u): the deck, or the snow where that is higher or there is none.</summary>
        public double Ridden(double a, double u) => TryAt(a, u, out double y) ? Math.Max(y, Snow(a, u)) : Snow(a, u);
    }
}
