using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Tricks;

namespace Shredsquatch.Film
{
    /// <summary>What the friend does this frame, in the world.</summary>
    public struct SasquatchFilmBuddyFrame
    {
        public Vector3 Feet;
        public Quaternion Turn;             // the slope, and any spin
        public SasquatchFilmRider Rider;
        public bool Grounded;
        public bool Switch;                 // right foot forward: so it faces its friend
        public Vector3 Look;                // a direction in the world; zero: down the hill
        public Vector3 Reach;               // the place in the world where hands meet...
        public float ReachWeight;           // ...0..1
        public bool Aiming;                 // a snowball in its hand
    }

    /// <summary>
    /// The Sasquatch's snowboard buddy is the player's own rider: their outfit, hat, clothes, colours and
    /// board as they have chosen them (RiderBody, RiderOutfit), ridden by the rider's own poses
    /// (RiderPoseSolver) with what friends do laid over them (SasquatchFilmBuddyPose).
    /// </summary>
    public sealed class SasquatchFilmBuddy
    {
        private const float HeldFrom = 0.5f;        // of the arm being up: the snowball is there to be seen
        private const float WipeoutKmh = 48f;

        private readonly GameObject _object;
        private readonly Transform _root, _rig, _board;
        private readonly RiderBody _body;
        private readonly RiderOutfit _outfit;
        private readonly RiderPoseSolver _solver = new RiderPoseSolver();
        private readonly SasquatchFilmBuddyPose _feelings = new SasquatchFilmBuddyPose();
        private readonly TumblePlan _tumble = WipeoutRules.PlanTumble(WipeoutKmh, 0, 1);
        private RiderPose _pose;

        public SasquatchFilmBuddy(Transform parent, Material template)
        {
            _object = new GameObject("Buddy");
            _object.layer = parent.gameObject.layer;
            _root = _object.transform;
            _root.SetParent(parent, false);
            _rig = NewChild("RiderRig", _root);

            var starter = new ArtPart { Name = "Rider", Color = new ArtColor(0.5f, 0.5f, 0.5f), Smoothness = 0.5f };
            Material material = ArtMeshFactory.GetMaterial(starter, template);
            _board = ProceduralRig.CreatePart("Snowboard", PrimitiveType.Cube, _rig, material);
            _board.localScale = new Vector3(RiderProportions.BoardWidth, RiderProportions.BoardThickness, RiderProportions.BoardLength);
            _body = new RiderBody(_rig, _board, material);
            _outfit = new RiderOutfit(_body, template, false) { Ride = RideKind.Snowboard };
            Dress();
            _pose = _solver.Pose;
            SetVisible(false);
        }

        public Transform Root => _root;

        /// <summary>What the player has picked, as the rider wears it. Cheap when nothing has changed.</summary>
        private void Dress()
        {
            GameManager game = GameManager.Instance;
            float best = game != null ? game.Progress.BestDistance : 0f;
            RiderSkinType skin = Cosmetics.Resolve(GameSettings.RiderSkin, best);
            ToyColorDefinition toy = Cosmetics.Toy(Cosmetics.Resolve(GameSettings.RiderColor));
            _outfit.Wear(RiderOutfit.LookOf(skin), RiderOutfit.ToArt(toy.Plastic), RiderOutfit.ToArt(toy.Shade));
        }

        public void SetVisible(bool visible)
        {
            if (_object.activeSelf != visible) _object.SetActive(visible);
        }

        public void Reset(bool ridingSwitch)
        {
            _solver.Reset(ridingSwitch);
            _feelings.Reset();
            _outfit.ResetHat();
        }

        /// <summary>Off the snow, and back on it after so long.</summary>
        public void Jump() => _solver.Jump();

        public void Land(float airTime)
        {
            _solver.Land(airTime);
            _outfit.KickHat(-2f);
        }

        /// <summary>Swing the arm: the ball leaves it RiderPoseSolver.ThrowDuration * ThrowReleaseShare later.</summary>
        public void Throw() => _solver.Throw();

        public static float ThrowDelay => RiderPoseSolver.ThrowDuration * RiderPoseSolver.ThrowReleaseShare;

        public void Step(in SasquatchFilmBuddyFrame frame, float dt)
        {
            SasquatchFilmRider rider = frame.Rider;
            _root.SetPositionAndRotation(frame.Feet, frame.Turn);
            Quaternion back = Quaternion.Inverse(frame.Turn);

            float wiggle = rider.Act == SasquatchFilmAct.Wiggle ? Mathf.Sin((float)rider.ActTime * 7f) : 0f;
            float wobble = (float)rider.Wobble;
            var input = new RiderPoseInput
            {
                Grounded = frame.Grounded,
                SpeedKmh = (float)rider.Speed * 3.6f,
                Lean = (float)rider.Lean + 9f * wiggle,
                Steer = Mathf.Clamp((float)rider.Lean / 32f + 0.5f * wiggle, -1f, 1f),
                Tucking = rider.Tucking && frame.Grounded,
                Braking = rider.Braking && frame.Grounded,
                Charging = rider.Crouch > 0.02,
                Charge = (float)rider.Crouch,
                Grab = GrabOf(rider.Grab),
                Flipping = Mathf.Abs((float)rider.Flip) > 0.01f,
                FlipAngle = -(float)rider.Flip,
                Aiming = frame.Aiming,
                AimDirection = back * frame.Look,
                Switch = frame.Switch,
                SwayRoll = 22f * wobble * Mathf.Sin(Time.time * 13f),
                Tumble = _tumble,
                HoldsHat = _outfit.HoldsHat
            };
            switch (rider.Fall)
            {
                case SasquatchFilmFall.Tumble:
                    input.Crashed = true;
                    input.Wipeout = WipeoutPhase.Tumble;
                    input.SlideSpeed = (float)rider.Speed;
                    input.WipeoutProgress = (float)rider.FallProgress;
                    break;
                case SasquatchFilmFall.Sit:
                    input.Crashed = true;
                    input.Wipeout = WipeoutPhase.Settle;
                    input.WipeoutProgress = 1f;
                    break;
                case SasquatchFilmFall.GetUp:
                    input.Recovering = true;
                    input.Wipeout = WipeoutPhase.GetUp;
                    input.WipeoutProgress = (float)rider.FallProgress;
                    break;
            }

            RiderPose pose = _solver.Step(input, dt);
            Quaternion rig = Quaternion.Inverse(pose.RigRotation);
            var feels = new SasquatchFilmBuddyInput
            {
                Act = rider.Act == SasquatchFilmAct.Throw ? SasquatchFilmAct.None : rider.Act,
                ActTime = (float)rider.ActTime,
                Look = frame.Aiming ? Vector3.zero : rig * (back * frame.Look),
                Reach = rig * (back * (frame.Reach - frame.Feet) - pose.RigPosition),
                ReachWeight = frame.ReachWeight,
                Sitting = rider.Fall == SasquatchFilmFall.Sit
            };
            _feelings.Apply(ref pose, feels, dt);
            _pose = pose;

            _rig.localPosition = pose.RigPosition;
            _rig.localRotation = pose.RigRotation;
            _board.localPosition = pose.BoardPosition;
            _board.localRotation = pose.BoardRotation;
            _body.Place(pose);
            _outfit.SetGearState(false, frame.Aiming && pose.AimWeight > HeldFrom, pose.RightHandFree);
            _outfit.StepHat(dt);
        }

        // The rider's own grabs that come nearest to the big one's
        private static GrabType GrabOf(SasquatchFilmGrab grab)
        {
            switch (grab)
            {
                case SasquatchFilmGrab.Mute: return GrabType.Indy;
                case SasquatchFilmGrab.Tail: return GrabType.Stalefish;
                case SasquatchFilmGrab.Method: return GrabType.Melon;
                default: return GrabType.None;
            }
        }

        /// <summary>In the world: the hand it throws with, and its face.</summary>
        public Vector3 ThrowingHand => _rig.TransformPoint(_pose.HandRight);
        public Vector3 Head => _rig.TransformPoint(_pose.Head);

        private static Transform NewChild(string name, Transform parent)
        {
            var child = new GameObject(name);
            child.layer = parent.gameObject.layer;
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        public void Destroy()
        {
            _outfit.RemoveGear();
            if (_object != null) Object.Destroy(_object);
        }
    }
}
