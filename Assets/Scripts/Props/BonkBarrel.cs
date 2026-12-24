using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.UI;

namespace Shredsquatch.Props
{
    /// <summary>
    /// A padded barrel of the trick park (TrickParkBuilder puts them there). Tapped with the board in the air it
    /// thumps, rocks and pays once; ridden into on the snow, or hit by a snowball, it goes over and pays
    /// nothing. It is a trigger and stops nobody: there is nothing on it to crash into.
    /// </summary>
    public class BonkBarrel : PropBehaviour
    {
        /// <summary>What a tap pays, once a barrel.</summary>
        public const int Points = 200;
        public const string BonusName = "Barrel Bonk";

        private const float RockTime = 0.9f;        // how long a tapped one rocks
        private const float RockDegrees = 16f;

        private Transform _look;
        private Collider _trigger;
        private Material _foam;
        private Vector3 _push = Vector3.forward;
        private float _time;
        private float _end;
        private bool _tapped;
        private bool _over;

        /// <summary>A rider's board has tapped it.</summary>
        public bool Tapped => _tapped;

        /// <summary>It lies on its side.</summary>
        public bool Over => _over;

        /// <summary>A barrel to stand on the snow, not placed yet. template is a lit material its own are made from.</summary>
        internal static GameObject Build(string name, Material template)
        {
            var root = new GameObject(name);
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            float wide = 2f * (float)TrickParkShapes.BonkReach, high = (float)TrickParkShapes.BonkCeiling;
            trigger.size = new Vector3(wide, high, wide);
            trigger.center = new Vector3(0f, high * 0.5f, 0f);

            var look = new GameObject("Look");
            look.transform.SetParent(root.transform, false);
            Transform art = ArtMeshFactory.AttachModel("Prop/ParkBarrel", TrickParkArt.Barrel, look.transform, template);
            root.AddComponent<BonkBarrel>().Init(look.transform, art, trigger);
            return root;
        }

        private void Init(Transform look, Transform art, Collider trigger)
        {
            _look = look;
            _trigger = trigger;
            MeshRenderer foam = PartRenderer(art, "ParkWhite");
            _foam = foam != null ? foam.sharedMaterial : null;
            SetLook(look);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_over || !CanReact || !IsRider(other, out Vector3 velocity)) return;

            var physics = other.GetComponentInParent<SnowboardPhysics>();
            if (physics != null && !physics.IsGrounded) Tap(velocity, other.transform.position);
            else Topple(PushDirection(velocity, other.transform.position));
        }

        public override bool OnShot(ShotInfo shot)
        {
            if (_over || !CanReact) return false;
            Topple(PushDirection(shot.Direction, shot.ShooterPosition));
            return true;
        }

        private void Tap(Vector3 velocity, Vector3 from)
        {
            if (_tapped) return;
            _tapped = true;
            SetOff(PushDirection(velocity, from));

            ToyAudio.PlayAt(ToyCue.SignKnock, transform.position);
            if (GameFeedback.Instance != null) GameFeedback.Instance.TriggerRumble(0.4f, 0.2f, 0.12f);
            if (GameManager.Instance != null) GameManager.Instance.AddBonusScore(Points, ScoreSource.Trick);
            if (HUDController.Instance != null) HUDController.Instance.ShowBonus(BonusName, Points);
        }

        private void Topple(Vector3 push)
        {
            _over = true;
            if (_trigger != null) _trigger.enabled = false;
            SetOff(push);

            // Over until it lies on the snow, which falls away or rises where it lands
            Vector3 at = transform.position;
            float drop = Mathf.Atan2(GroundY(at) - GroundY(at + _push), 1f) * Mathf.Rad2Deg;
            _end = 90f + Mathf.Clamp(drop, -20f, 25f);
            ToyAudio.PlayAt(ToyCue.SnowmanTopple, at);
            PropDirector.Burst(at + Vector3.up * 0.5f, _push * 1.5f, _foam, 6, 1.8f, 0.09f, GroundY(at), 0.8f);
        }

        private void SetOff(Vector3 push)
        {
            _push = push;
            _time = 0f;
            SetBusy(true);
        }

        private void Update()
        {
            if (_look == null)
            {
                SetBusy(false);
                return;
            }

            _time += Time.deltaTime;
            float angle = _over ? PropMotion.Topple(_time, _end) : PropMotion.Rock(_time, RockTime, RockDegrees);
            Quaternion turn = Quaternion.AngleAxis(angle, Vector3.Cross(Vector3.up, _push));

            // About the edge of its foot on the side it leans to
            Vector3 edge = _push * ((float)TrickParkShapes.BonkRadius * (angle >= 0f ? 1f : -1f));
            _look.localRotation = turn;
            _look.localPosition = edge - turn * edge;

            float ends = _over ? PropMotion.ToppleTime + PropMotion.ReboundTime : RockTime;
            if (_time >= ends) SetBusy(false);
        }
    }
}
