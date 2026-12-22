using Shredsquatch.Art;
using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Swings a hat's pom-pom and braids as the head moves: the ball leans out of a carve, squashes into
    /// the hat on a landing and springs up again; the braids hang down whichever way the head is held and
    /// stream back with speed. A plain object, owned and stepped by whoever wears the hat.
    /// </summary>
    public sealed class HatBounce
    {
        // The ball: quick and lively. The braids: slower, and long enough to swing further.
        private const float PomHertz = 2.5f, PomDamping = 0.18f, PomCoupling = 0.9f, PomMaxSpeed = 1.6f, PomReach = 0.06f;
        private const float TiesHertz = 1.7f, TiesDamping = 0.2f, TiesCoupling = 0.8f, TiesMaxSpeed = 1.8f, TiesReach = 0.12f;

        private const float TiesLength = 0.14f;         // how long a braid is, about
        private const float WindSettle = 5f;            // how fast the braids take to a new speed, a second
        private const float FlutterRate = 7f;           // radians a second in still air
        private const float FlutterMost = 5f;           // degrees at full speed
        private const float FullSpeed = 30f;            // metres a second

        private readonly Transform _pom;
        private readonly Transform _ties;
        private readonly Vector3 _pomRest, _pomScale, _tiesRest;
        private readonly Quaternion _pomTurn, _tiesTurn;

        private HatSpring _pomSpring = new HatSpring(PomHertz, PomDamping, PomCoupling, PomMaxSpeed, PomReach);
        private HatSpring _tiesSpring = new HatSpring(TiesHertz, TiesDamping, TiesCoupling, TiesMaxSpeed, TiesReach);
        private Vector3 _wind;
        private float _flutter;

        /// <summary>
        /// Either may be null: not every hat has both. Where they are now is where they rest; both are
        /// children of the head (or of something that lies on it unmoved).
        /// </summary>
        public HatBounce(Transform pom, Transform ties)
        {
            _pom = pom;
            _ties = ties;
            if (pom != null)
            {
                _pomRest = pom.localPosition;
                _pomTurn = pom.localRotation;
                _pomScale = pom.localScale;
            }
            if (ties != null)
            {
                _tiesRest = ties.localPosition;
                _tiesTurn = ties.localRotation;
            }
        }

        /// <summary>Whether there is anything to swing.</summary>
        public bool Any => _pom != null || _ties != null;

        /// <summary>One frame, once the head is where it will be drawn. No time (a paused game) moves nothing.</summary>
        public void Step(Transform head, float dt)
        {
            if (head == null || !(dt > 0f)) return;

            Quaternion toHead = Quaternion.Inverse(head.rotation);
            if (_pom != null)
            {
                _pomSpring.Step(ToVec3(head.TransformPoint(_pomRest)), dt);
                HatSwing.Pom(ToVec3(toHead * ToVector3(_pomSpring.Swing)), out Vec3 move, out float pitch, out float roll, out float tall);
                float wide = 1f / Mathf.Sqrt(tall);
                _pom.localPosition = _pomRest + ToVector3(move);
                _pom.localRotation = Quaternion.Euler(pitch, 0f, roll) * _pomTurn;
                _pom.localScale = Vector3.Scale(_pomScale, new Vector3(wide, tall, wide));
            }

            if (_ties != null)
            {
                _tiesSpring.Step(ToVec3(head.TransformPoint(_tiesRest)), dt);
                Vector3 speed = ToVector3(_tiesSpring.AnchorSpeed);
                _wind = Vector3.Lerp(_wind, speed, 1f - Mathf.Exp(-WindSettle * dt));

                Vector3 along = ToVector3(HatSwing.Hang(ToVec3(_wind))) + ToVector3(_tiesSpring.Swing) / TiesLength;
                HatSwing.Ties(ToVec3(toHead * along), out float pitch, out float roll);

                float fast = Mathf.Clamp01(_wind.magnitude / FullSpeed);
                _flutter = Mathf.Repeat(_flutter + dt * FlutterRate * (1f + 3f * fast), Mathf.PI * 20f);
                pitch += Mathf.Sin(_flutter) * FlutterMost * fast;
                roll += Mathf.Sin(_flutter * 0.7f) * FlutterMost * 0.4f * fast;
                _ties.localRotation = Quaternion.Euler(pitch, 0f, roll) * _tiesTurn;
            }
        }

        /// <summary>A knock, in metres a second: a landing, a hat just put on in the menu.</summary>
        public void Kick(float speed)
        {
            // Down, and a little to one side, as nothing that hangs loose moves in a straight line
            var knock = new Vec3(speed * 0.45f, -speed, speed * 0.3f);
            _pomSpring.Knock(knock);
            _tiesSpring.Knock(knock);
        }

        /// <summary>At rest again, and what the head does next is no movement (a new run, a respawn).</summary>
        public void Reset()
        {
            _pomSpring.Reset();
            _tiesSpring.Reset();
            _wind = Vector3.zero;
            _flutter = 0f;
            if (_pom != null)
            {
                _pom.localPosition = _pomRest;
                _pom.localRotation = _pomTurn;
                _pom.localScale = _pomScale;
            }
            if (_ties != null) _ties.localRotation = _tiesTurn;
        }

        private static Vec3 ToVec3(Vector3 v) => new Vec3(v.x, v.y, v.z);

        private static Vector3 ToVector3(Vec3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
