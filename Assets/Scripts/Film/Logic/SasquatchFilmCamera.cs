using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Film
{
    /// <summary>
    /// Where the watcher looks from: anywhere round the two of them, near or far, or out of the Sasquatch's
    /// own eyes. Left alone it drifts round by itself, from a different side in every reel; a hand on it stops
    /// that at once and for a good while. Angles only: what is in the way is the director's to know.
    /// Degrees and metres, yaw 0 looking straight down the hill from behind them, pitch + looking down.
    /// </summary>
    public sealed class SasquatchFilmCamera
    {
        public const int SaltSide = 657;

        public const double Nearest = 4, Farthest = 16, StartDistance = 8;
        public const double LowestPitch = -10, HighestPitch = 60, StartPitch = 14;
        public const double EyeYaw = 110, EyePitch = 50;

        /// <summary>Seconds after the last touch before it drifts again, and before a cut may pick a new side.</summary>
        public const double LeftAlone = 20;

        /// <summary>Seconds from one view to the other.</summary>
        public const double SwapSeconds = 0.35;

        private const double DriftDegrees = 7;      // a second
        private const double FollowRate = 11;       // the picture catches up with the hand

        // Where a reel is seen from first: over the shoulder, beside, or from the front, never from dead behind
        private static readonly double[] Sides = { 28, -118, 152, -32, 98, -160, 62, -78 };

        private readonly int _seed;
        private double _yaw, _pitch = StartPitch, _distance = StartDistance;
        private double _eyeYaw, _eyePitch;
        private double _toYaw, _toPitch = StartPitch, _toDistance = StartDistance, _toEyeYaw, _toEyePitch;
        private double _idle = LeftAlone, _drift, _swap;
        private int _reels;

        public SasquatchFilmCamera(int seed)
        {
            _seed = seed;
        }

        /// <summary>Out of the Sasquatch's eyes.</summary>
        public bool FirstPerson { get; private set; }

        /// <summary>0 round about them, 1 in its eyes, eased between.</summary>
        public double Glide => SasquatchFilmEase.Smooth(0, 1, _swap);

        public double Yaw => _yaw;
        public double Pitch => _pitch;
        public double Distance => _distance;
        public double LookYaw => _eyeYaw;
        public double LookPitch => _eyePitch;

        /// <summary>Seconds since anybody touched it.</summary>
        public double Idle => _idle;

        /// <summary>Turn the view: + right and + up, in degrees.</summary>
        public void Turn(double right, double up)
        {
            if (right == 0 && up == 0) return;
            Touch();
            if (FirstPerson)
            {
                _toEyeYaw = Clamp(_toEyeYaw + right, -EyeYaw, EyeYaw);
                _toEyePitch = Clamp(_toEyePitch - up, -EyePitch, EyePitch);
                return;
            }
            _toYaw += right;
            _toPitch = Clamp(_toPitch - up, LowestPitch, HighestPitch);
        }

        /// <summary>Nearer (+) or farther (-): 1 is one notch of a wheel.</summary>
        public void Zoom(double notches)
        {
            if (notches == 0) return;
            Touch();
            if (!FirstPerson) _toDistance = Clamp(_toDistance * Math.Pow(0.88, notches), Nearest, Farthest);
        }

        public void SwapView()
        {
            Touch();
            FirstPerson = !FirstPerson;
            if (!FirstPerson) return;
            _toEyeYaw = _toEyePitch = _eyeYaw = _eyePitch = 0;
        }

        /// <summary>Another reel begins: from another side, unless the watcher has chosen one.</summary>
        public void NewReel()
        {
            int n = _reels++;
            _drift = TerrainFeatures.U01(_seed, n, 1, SaltSide) < 0.5 ? DriftDegrees : -DriftDegrees;
            if (_idle < LeftAlone) return;
            int from = (int)(TerrainFeatures.Hash(_seed, 0, 0, SaltSide) % (uint)Sides.Length);
            _yaw = _toYaw = Sides[(from + n) % Sides.Length];
            _pitch = _toPitch = 8 + 14 * TerrainFeatures.U01(_seed, n, 2, SaltSide);
            _distance = _toDistance = 6.5 + 4.5 * TerrainFeatures.U01(_seed, n, 3, SaltSide);
        }

        public void Step(double dt)
        {
            if (!(dt > 0)) return;
            _idle += dt;

            // It sets off gently
            if (_idle > LeftAlone) _toYaw += _drift * SasquatchFilmEase.Smooth(LeftAlone, LeftAlone + 4, _idle) * dt;

            _yaw = SasquatchFilmEase.Toward(_yaw, _toYaw, FollowRate, dt);
            _pitch = SasquatchFilmEase.Toward(_pitch, _toPitch, FollowRate, dt);
            _distance = SasquatchFilmEase.Toward(_distance, _toDistance, FollowRate * 0.6, dt);
            _eyeYaw = SasquatchFilmEase.Toward(_eyeYaw, _toEyeYaw, FollowRate, dt);
            _eyePitch = SasquatchFilmEase.Toward(_eyePitch, _toEyePitch, FollowRate, dt);
            double to = FirstPerson ? 1 : 0;
            _swap += Math.Sign(to - _swap) * Math.Min(Math.Abs(to - _swap), dt / SwapSeconds);

            // Round and round for hours: the numbers stay small
            if (Math.Abs(_yaw) > 360)
            {
                double turn = 360 * Math.Sign(_yaw);
                _yaw -= turn;
                _toYaw -= turn;
            }
        }

        private void Touch() => _idle = 0;

        private static double Clamp(double v, double lo, double hi) => Math.Max(lo, Math.Min(hi, v));
    }
}
