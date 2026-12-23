using System;
using System.Collections.Generic;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A rider in Storm Mode's wind, for WindFightTests: the board turns by the game's own CarveRules and
    /// IceGrip, the wind is WindModel's and is applied as SnowboardPhysics and StormDirector apply it,
    /// and the hands are a person's. They see where the board is and feel how it turns a quarter of a
    /// second late, and steer to hold a line down the slope. The speed is held.
    /// </summary>
    public sealed class WindRide
    {
        public enum Hands
        {
            Off,
            Stick,      // a gamepad's: any amount
            Keys,       // all or nothing, tapped four times a second at most
            Touch,      // a thumb on the touch stick, through TouchPad, never at the rim
            Thumb       // the same thumb, but thrown out to the rim whenever much is wanted
        }

        public const float Dt = 1f / 60f;
        private const float TurnSpeed = 100f;       // SnowboardPhysics._turnSpeed
        private const float MaxHeading = 80f;       // and _maxHeadingAngle
        private const int Late = 15;                // frames
        private const int TapEvery = 15;

        private readonly WindModel _wind;
        private readonly Hands _hands;
        private readonly float _speed;
        private readonly float _km;
        private readonly bool _tuck;
        private readonly float _grip;
        private readonly TouchPad _pad;
        private readonly List<float> _xs = new List<float>(), _headings = new List<float>(), _steers = new List<float>();
        private CarveState _carve;
        private float _travelX, _travelZ = 1f;
        private int _tapLeft, _tapSide, _frame;

        /// <summary>m across the slope the rider wants to be; from here on Line is steered for.</summary>
        public float Line { get; set; }

        public float X { get; private set; }
        public float Z { get; private set; }
        public float Heading { get; private set; }
        public float Steer { get; private set; }
        public WindModel Wind => _wind;
        public bool Carving => _carve.Side != 0;

        /// <summary>When set, the stick is simply held here.</summary>
        public float? Held { get; set; }

        /// <summary>Wind off: the same rider on a calm day.</summary>
        public bool Calm { get; set; }

        public WindRide(int seed, Difficulty difficulty, float kmh, Hands hands, bool tuck = true, float km = 8f, float grip = 1f)
        {
            _wind = new WindModel(seed, WindTuning.For(difficulty));
            _speed = kmh / 3.6f;
            _hands = hands;
            _tuck = tuck;
            _km = km;
            _grip = grip;
            if (hands != Hands.Touch && hands != Hands.Thumb) return;

            _pad = new TouchPad();
            _pad.SetLayout(new UiRect(0f, 0f, 800f, 800f), new UiRect(300f, 300f, 200f, 200f), new UiRect[0], 100f);
            _pad.SetContext(true, false, false);
            _pad.FingerDown(1, 400f, 400f);
        }

        /// <summary>Rides until the next gust starts. False if none does within a minute.</summary>
        public bool ToTheNextGust()
        {
            for (int i = 0; i < 3600; i++)
            {
                Step();
                if (_wind.GustStarted) return true;
            }
            return false;
        }

        public void Ride(float seconds, Action each = null)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                Step();
                each?.Invoke();
            }
        }

        public void Step()
        {
            var rider = new WindRider
            {
                SpeedMs = _speed,
                HeadingDeg = Heading,
                Tucking = _tuck,
                Carve = CarveRules.Share(in _carve, _grip)
            };
            _wind.Step(Dt, _km, rider);

            Steer = Hand(out int press, out int hold);
            var frame = new CarveInput
            {
                Steer = Steer, Press = press, Hold = hold, SpeedKmh = _speed * 3.6f, Grip = _grip,
                Heading = Heading, MaxHeading = MaxHeading, TurnSpeed = TurnSpeed, Dt = Dt
            };
            CarveStep step = CarveRules.Step(ref _carve, in frame);
            float turn = step.Yaw + (Calm ? 0f : _wind.Turn() * IceGrip.Turn(TurnSpeed, _grip) * Dt);
            Heading = Math.Clamp(Heading + turn, -MaxHeading, MaxHeading);

            float fx = MathF.Sin(Heading * MathF.PI / 180f), fz = MathF.Cos(Heading * MathF.PI / 180f);
            IceGrip.Swing(ref _travelX, ref _travelZ, fx, fz, _grip, Dt);
            X += (_travelX * _speed + (Calm ? 0f : _wind.Push())) * Dt;
            Z += _travelZ * _speed * Dt;

            _xs.Add(X);
            _headings.Add(Heading);
            _steers.Add(Steer);
            _frame++;
        }

        private float Hand(out int press, out int hold)
        {
            press = hold = 0;
            if (Held.HasValue) return Held.Value;
            int seen = _xs.Count - 1 - Late;
            if (_hands == Hands.Off || seen < 1) return 0f;

            // Where the nose has to point for the board to come back on to the line, sideways wind and all
            float aside = (_xs[seen] - _xs[seen - 1]) / Dt;
            float want = _headings[seen] - Degrees((aside + 0.5f * (_xs[seen] - Line)) / _speed);
            want = Math.Clamp(want, -65f, 65f);
            float off = want - _headings[seen];

            // And the wind on the stick: the turn that was not the rider's own
            float rate = IceGrip.Turn(TurnSpeed, _grip);
            float felt = (_headings[seen] - _headings[seen - 1]) / Dt / rate - _steers[seen];
            if (_carve.Side != 0) felt = 0f;
            float steer = Math.Clamp(off / 45f - felt, -1f, 1f);

            switch (_hands)
            {
                case Hands.Stick:
                    return steer;

                case Hands.Keys:
                    if (_frame % TapEvery == 0)
                    {
                        _tapSide = Math.Sign(steer);
                        _tapLeft = (int)MathF.Round(Math.Abs(steer) * TapEvery);
                    }
                    return _tapLeft-- > 0 ? _tapSide : 0f;

                default:
                    // A thumb is not that exact: a twentieth of the stick's reach
                    float push = steer == 0f ? 0f : TouchPad.DeadZone + Math.Abs(steer) * (TouchPad.FullLock - TouchPad.DeadZone);
                    if (_hands == Hands.Thumb && Math.Abs(steer) > 0.5f) push = 0.95f;
                    push = MathF.Round(push * 20f) / 20f;
                    _pad.FingerMove(1, 400f + Math.Sign(steer) * push * 100f, 400f);
                    TouchCommands touch = _pad.Step(Dt, _carve.Side != 0);
                    press = touch.CarvePressed;
                    hold = touch.CarveHeld;
                    return touch.Steer;
            }
        }

        private static float Degrees(float sine) => MathF.Asin(Math.Clamp(sine, -0.8f, 0.8f)) * 180f / MathF.PI;
    }
}
