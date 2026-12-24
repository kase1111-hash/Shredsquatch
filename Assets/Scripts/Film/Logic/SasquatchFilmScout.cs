using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Film
{
    /// <summary>
    /// Rides ahead: finds the next reel, a few rows of snow a frame while the last one plays. It does not go
    /// back to a kind of place it has just been to, a spot with no clear line down it is never tried again,
    /// and after dark it goes to see the lights.
    /// </summary>
    public sealed class SasquatchFilmScout
    {
        public const int SaltSpot = 654, SaltLine = 655, SaltStart = 656;

        /// <summary>A stretch shorter than this is no reel (m); one this long will do, and no reel is longer than the last.</summary>
        public const double Shortest = 330, LongEnough = 560, Longest = 940;

        // Snow kept clear before the first of it and after the last (m)
        private const double LeadIn = 16, RunOut = 36;

        private readonly SasquatchFilmGround _ground;
        private readonly bool[] _dead = new bool[SasquatchFilmSpots.Count];
        private readonly SasquatchFilmPlace[] _last = new SasquatchFilmPlace[2];
        private readonly int _seed;

        private int _taken, _spot = -1, _line, _tries;
        private bool _night, _found;
        private double _z, _from;
        private SasquatchFilmReel _trying, _best, _next, _fallback;

        public SasquatchFilmScout(int seed, SasquatchFilmGround ground)
        {
            _seed = seed;
            _ground = ground;
            _last[0] = _last[1] = SasquatchFilmPlace.Run;
        }

        /// <summary>The next reel is there to be taken.</summary>
        public bool IsReady => _found;

        /// <summary>Spots that have not turned out to be built over.</summary>
        public int Alive
        {
            get
            {
                int alive = 0;
                for (int i = 0; i < _dead.Length; i++) if (!_dead[i]) alive++;
                return alive;
            }
        }

        /// <summary>Look at this many more rows of snow. night: it will be, when the next reel begins.</summary>
        public void Step(int rows, bool night)
        {
            while (rows-- > 0 && !_found)
            {
                if (_spot < 0 && !PickSpot(night)) return;
                Row();
            }
        }

        /// <summary>The next reel, and off to look for the one after it.</summary>
        public SasquatchFilmReel Take()
        {
            _found = false;
            _spot = -1;
            _tries = 0;
            _taken++;
            _last[1] = _last[0];
            _last[0] = _next.Place;
            _fallback = _next;
            return _next;
        }

        /// <summary>Something stands on it that no layout knows of: do not go there again.</summary>
        public void Drop(int spot)
        {
            if (spot >= 0 && spot < _dead.Length) _dead[spot] = true;
        }

        private bool PickSpot(bool night)
        {
            _night = night;

            // By and by it stops minding where it has just been
            for (int fussy = _last.Length; fussy >= 0; fussy--)
            {
                int count = 0;
                for (int i = 0; i < _dead.Length; i++) if (Suits(i, fussy)) count++;
                if (count == 0) continue;

                int pick = (int)(TerrainFeatures.Hash(_seed, _taken, _tries, SaltSpot) % (uint)count);
                for (int i = 0; i < _dead.Length; i++)
                {
                    if (!Suits(i, fussy) || pick-- > 0) continue;
                    _spot = i;
                    break;
                }
                _tries++;
                _line = 0;
                _best = default;
                BeginLine();
                return true;
            }

            // The whole mountain is built over. Then the last one again
            _next = _fallback;
            _found = _fallback.Length > 0;
            return false;
        }

        private bool Suits(int spot, int fussy)
        {
            if (_dead[spot]) return false;
            SasquatchFilmPlace place = SasquatchFilmSpots.PlaceOf(spot);
            for (int i = 0; i < fussy; i++) if (_last[i] == place) return false;

            // The lights are for the dark; and in the dark, when there are any left to see, the lights
            if (fussy == 0) return true;
            bool lights = place == SasquatchFilmPlace.LightShow;
            return _night ? lights || !LightsLeft(fussy) : !lights;
        }

        private bool LightsLeft(int fussy)
        {
            for (int i = 0; i < fussy; i++) if (_last[i] == SasquatchFilmPlace.LightShow) return false;
            for (int i = 0; i < _dead.Length; i++) if (!_dead[i] && SasquatchFilmSpots.PlaceOf(i) == SasquatchFilmPlace.LightShow) return true;
            return false;
        }

        private void BeginLine()
        {
            _trying = SasquatchFilmSpots.Line(_spot, _line, TerrainFeatures.U01(_seed, _taken, _spot, SaltLine));
            _z = _trying.StartZ;
            _from = _z;
        }

        private void Row()
        {
            bool end = _z >= _trying.EndZ;
            if (!end && _ground.RowClear(_trying, _z))
            {
                _z += SasquatchFilmGround.RowStep;
                return;
            }

            double length = _z - _from - LeadIn - RunOut;
            if (length > _best.Length)
            {
                _best = _trying;
                _best.StartZ = _from + LeadIn;
                _best.EndZ = _z - RunOut;
            }
            _z += SasquatchFilmGround.RowStep;
            _from = _z;
            if (!end) return;

            if (_best.Length < LongEnough && ++_line < SasquatchFilmSpots.LinesOf(_spot))
            {
                BeginLine();
                return;
            }
            if (_best.Length < Shortest)
            {
                _dead[_spot] = true;
                _spot = -1;
                return;
            }

            _next = _best;
            double spare = _next.Length - Longest;
            if (spare > 0)
            {
                _next.StartZ += spare * TerrainFeatures.U01(_seed, _taken, _spot, SaltStart);
                _next.EndZ = _next.StartZ + Longest;
            }
            _found = true;
        }
    }
}
