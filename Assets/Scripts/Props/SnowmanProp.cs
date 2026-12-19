using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Toys;

namespace Shredsquatch.Props
{
    /// <summary>
    /// A snowman. Hit it with a snowball or a pellet, or ride into it, and it topples away from
    /// the hit: the body tips over the edge of its base and skids a little, the head and the hat
    /// fly off and bounce across the snow. It stays down, and later hits pass it by. Pays once.
    /// It is drawn as one model while it stands; the pieces are made when it goes over.
    /// </summary>
    public class SnowmanProp : PropBehaviour
    {
        private const float BaseEdge = 0.42f;       // how far out the bottom ball's rim is (what it tips over)
        private const float Gravity = 14f;
        private const float GiveUpTime = 4f;        // the pieces are left where they are after this
        private const float RestSpeed = 0.15f;

        private struct Piece
        {
            public Transform Transform;
            public Vector3 Velocity;
            public Vector3 SpinAxis;
            public float Spin;          // degrees a second in the air
            public float Radius;        // its centre's height above the snow when it lies there
            public float Restitution;
            public int Bounces;
            public bool Resting;
            public Quaternion RestRotation;
            public bool Rolls;          // a head rolls; a hat slides and settles
        }

        private int _look;
        private Material _template;
        private Collider _trigger;
        private Transform _lookRoot;
        private Transform _standing;
        private Material _snow;
        private bool _down;

        private Transform _body;
        private Vector3 _bodyStart;
        private Vector3 _pushLocal;
        private Vector3 _axis;
        private float _end;
        private float _time;
        private bool _landed;
        private Piece _head;
        private Piece _hat;

        internal void Init(int look, Material template, Collider trigger, Transform lookRoot, Transform standing)
        {
            _look = look;
            _template = template;
            _trigger = trigger;
            _lookRoot = lookRoot;
            _standing = standing;

            MeshRenderer snow = PartRenderer(standing, PropArt.SnowPart);
            _snow = snow != null ? snow.sharedMaterial : null;
            SetLook(lookRoot);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_down || !CanReact || !IsRider(other, out Vector3 velocity)) return;
            Topple(PushDirection(velocity, other.transform.position), velocity.magnitude);
        }

        public override bool OnShot(ShotInfo shot)
        {
            if (_down || !CanReact) return false;

            float strength = shot.Ammo == AmmoKind.Pellet ? 4f : 8f;
            Topple(PushDirection(shot.Direction, shot.ShooterPosition), strength);
            return true;
        }

        private void Topple(Vector3 push, float strength)
        {
            _down = true;
            if (_trigger != null) _trigger.enabled = false;

            Vector3 basePosition = transform.position;
            strength = Mathf.Clamp(strength, 0f, 30f);

            // Tip far enough to lie on the snow: past 90 degrees where it falls away downhill
            float here = GroundY(basePosition);
            float ahead = GroundY(basePosition + push * 1.4f);
            float slope = Mathf.Atan2(here - ahead, 1.4f) * Mathf.Rad2Deg;
            _end = 90f + Mathf.Clamp(slope, -20f, 25f);

            if (_lookRoot != null && _standing != null)
            {
                BuildPieces(push, strength);
                SetBusy(true);
            }

            ToyAudio.PlayAt(ToyCue.SnowmanTopple, basePosition);
            PropDirector.Burst(basePosition + Vector3.up * 0.9f + push * 0.3f, push * 1.5f, _snow, 10, 2.2f, 0.12f, here, 0.8f);
            PayOnce(ScoreTargetKind.Snowman, Constants.Targets.Snowman,
                basePosition + Vector3.up * (PropArt.SnowmanHeight(_look) + 0.3f), "TIMBER!");
        }

        private void BuildPieces(Vector3 push, float strength)
        {
            int look = _look;
            _standing.gameObject.SetActive(false);

            _pushLocal = transform.InverseTransformDirection(push);
            _pushLocal.y = 0f;
            _pushLocal = _pushLocal.sqrMagnitude > 0.0001f ? _pushLocal.normalized : Vector3.forward;
            _axis = Vector3.Cross(Vector3.up, _pushLocal);

            // The body turns about the rim of its base on the side it is pushed toward
            _body = NewChild("Topple", _lookRoot, _pushLocal * BaseEdge);
            _bodyStart = _body.localPosition;
            Transform body = ArtMeshFactory.AttachModel("Prop/SnowmanBody/" + look, () => PropArt.SnowmanBody(look), _body, _template);
            body.localPosition = -_bodyStart;

            Vector3 side = Vector3.Cross(Vector3.up, push);
            float speed = 2.2f + strength * 0.08f;

            Transform head = NewChild("Head", _lookRoot, new Vector3(0f, PropArt.SnowmanHeadY, 0f));
            ArtMeshFactory.AttachModel("Prop/SnowmanHead", PropArt.SnowmanHead, head, _template);
            _head = new Piece
            {
                Transform = head,
                Velocity = push * speed + Vector3.up * 2.4f + side * ((_look - 1) * 0.35f),
                SpinAxis = side.sqrMagnitude > 0.0001f ? side.normalized : Vector3.right,
                Spin = 420f,
                Radius = PropArt.SnowmanHeadRadius,
                Restitution = 0.35f,
                Rolls = true
            };

            Transform hat = NewChild("Hat", _lookRoot, new Vector3(0f, PropArt.SnowmanHatY(look), 0f));
            ArtMeshFactory.AttachModel("Prop/SnowmanHat/" + look, () => PropArt.SnowmanHat(look), hat, _template);
            float tilt = 10f + 8f * look;
            _hat = new Piece
            {
                Transform = hat,
                Velocity = push * (speed * 0.7f) + Vector3.up * 3.4f - side * 0.5f,
                SpinAxis = (side + Vector3.up * 0.4f).sqrMagnitude > 0.0001f ? (side + Vector3.up * 0.4f).normalized : Vector3.up,
                Spin = 540f,
                Radius = 0f,
                Restitution = 0.3f,
                RestRotation = Quaternion.LookRotation(push) * Quaternion.Euler(tilt, 0f, look == 1 ? -tilt : tilt),
                Rolls = false
            };
        }

        private static Transform NewChild(string name, Transform parent, Vector3 localPosition)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = localPosition;
            return child;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _body == null) return;

            _time += dt;
            _body.localRotation = Quaternion.AngleAxis(PropMotion.Topple(_time, _end), _axis);
            _body.localPosition = _bodyStart + _pushLocal * PropMotion.SkidDistance(_time);

            if (!_landed && _time >= PropMotion.ToppleTime)
            {
                // The body thumps down: a puff of snow where it lands
                _landed = true;
                Vector3 landing = _body.position + transform.TransformDirection(_pushLocal) * 0.9f;
                PropDirector.Burst(landing, Vector3.zero, _snow, 8, 1.6f, 0.1f, GroundY(landing), 0.8f);
            }

            Fly(ref _head, dt);
            Fly(ref _hat, dt);

            bool settled = _time >= PropMotion.ToppleTime + PropMotion.ReboundTime && _head.Resting && _hat.Resting;
            if (settled || _time >= GiveUpTime) SetBusy(false);
        }

        // A piece flying off: it arcs, bounces a few times, then rolls or slides to a stop
        private void Fly(ref Piece piece, float dt)
        {
            if (piece.Resting || piece.Transform == null) return;

            Transform t = piece.Transform;
            piece.Velocity.y -= Gravity * dt;
            Vector3 position = t.position + piece.Velocity * dt;
            float floor = GroundY(position) + piece.Radius;
            bool onSnow = false;

            if (position.y <= floor)
            {
                position.y = floor;
                onSnow = true;

                float up = piece.Bounces < 3 ? PropMotion.Bounce(piece.Velocity.y, piece.Restitution, 0.5f) : 0f;
                if (piece.Velocity.y < 0f && up > 0f)
                {
                    piece.Bounces++;
                    piece.Velocity = new Vector3(piece.Velocity.x * 0.7f, up, piece.Velocity.z * 0.7f);
                    piece.Spin *= 0.6f;
                    PropDirector.Burst(position, Vector3.zero, _snow, 4, 1.2f, 0.07f, position.y - piece.Radius, 0.8f);
                }
                else
                {
                    piece.Velocity.y = 0f;
                    float keep = Mathf.Max(0f, 1f - (piece.Rolls ? 1.6f : 4f) * dt);
                    piece.Velocity.x *= keep;
                    piece.Velocity.z *= keep;
                }
            }
            t.position = position;

            Vector3 flat = new Vector3(piece.Velocity.x, 0f, piece.Velocity.z);
            float speed = flat.magnitude;

            if (onSnow && piece.Velocity.y <= 0f && speed < RestSpeed)
            {
                piece.Resting = true;
                if (!piece.Rolls) t.rotation = piece.RestRotation;
                return;
            }

            if (onSnow && piece.Rolls && speed > 0.01f)
            {
                // Rolling: as far round as the ground it covers
                Vector3 axis = Vector3.Cross(Vector3.up, flat / speed);
                t.rotation = Quaternion.AngleAxis(speed * dt / Mathf.Max(0.05f, piece.Radius) * Mathf.Rad2Deg, axis) * t.rotation;
            }
            else if (onSnow && !piece.Rolls)
            {
                // A hat slides and comes to rest the way it will lie
                t.rotation = Quaternion.Slerp(t.rotation, piece.RestRotation, Mathf.Min(1f, 10f * dt));
            }
            else
            {
                t.rotation = Quaternion.AngleAxis(piece.Spin * dt, piece.SpinAxis) * t.rotation;
            }
        }
    }
}
