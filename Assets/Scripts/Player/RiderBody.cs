using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The rider's body: primitive torso, head, limbs, gloves and boot blocks under the rig, and a
    /// unit-scale socket for every place gear is worn (see RiderSocket), all placed from a
    /// RiderPose. There are no bones, and the capsules are stretched unevenly, so gear always hangs
    /// off a socket. Shared by the rider (RiderAnimator) and the settings-page stand-in
    /// (RiderPreview); RiderOutfit dresses it.
    /// </summary>
    public sealed class RiderBody
    {
        public readonly Transform Rig;
        public readonly Transform Board;

        private readonly Transform _torso;
        private readonly Transform _head;
        private readonly Transform _upperArmLeft, _forearmLeft, _gloveLeft;
        private readonly Transform _upperArmRight, _forearmRight, _gloveRight;
        private readonly Transform _thighLeft, _shinLeft, _bootLeft;
        private readonly Transform _thighRight, _shinRight, _bootRight;
        private readonly Renderer _boardRenderer;
        private readonly Transform[] _sockets = new Transform[RiderGearArt.SocketCount];
        private readonly float[] _girth = new float[RiderGearArt.SlotCount];

        /// <param name="rig">Parent of the body: origin at the hips, +Z forward (pose rig space).</param>
        /// <param name="board">The board block, already under the rig and posed with it.</param>
        /// <param name="material">What the body wears until an outfit is put on.</param>
        public RiderBody(Transform rig, Transform board, Material material)
        {
            Rig = rig;
            Board = board;
            _boardRenderer = board != null ? board.GetComponent<Renderer>() : null;
            for (int i = 0; i < _girth.Length; i++) _girth[i] = 1f;

            // The camera sits inside the head and just above the chest, so these two start out
            // casting only their shadows (RiderOutfit shows them in the chase view)
            _torso = ProceduralRig.CreatePart("Torso", PrimitiveType.Capsule, rig, material, false);
            _head = ProceduralRig.CreatePart("Head", PrimitiveType.Sphere, rig, material, false);
            _head.localScale = Vector3.one * (RiderProportions.HeadRadius * 2f);

            _upperArmLeft = ProceduralRig.CreatePart("UpperArm_L", PrimitiveType.Capsule, rig, material);
            _forearmLeft = ProceduralRig.CreatePart("Forearm_L", PrimitiveType.Capsule, rig, material);
            _gloveLeft = ProceduralRig.CreatePart("Glove_L", PrimitiveType.Sphere, rig, material);
            _upperArmRight = ProceduralRig.CreatePart("UpperArm_R", PrimitiveType.Capsule, rig, material);
            _forearmRight = ProceduralRig.CreatePart("Forearm_R", PrimitiveType.Capsule, rig, material);
            _gloveRight = ProceduralRig.CreatePart("Glove_R", PrimitiveType.Sphere, rig, material);

            _thighLeft = ProceduralRig.CreatePart("Thigh_L", PrimitiveType.Capsule, rig, material);
            _shinLeft = ProceduralRig.CreatePart("Shin_L", PrimitiveType.Capsule, rig, material);
            _bootLeft = ProceduralRig.CreatePart("Boot_L", PrimitiveType.Cube, rig, material);
            _thighRight = ProceduralRig.CreatePart("Thigh_R", PrimitiveType.Capsule, rig, material);
            _shinRight = ProceduralRig.CreatePart("Shin_R", PrimitiveType.Capsule, rig, material);
            _bootRight = ProceduralRig.CreatePart("Boot_R", PrimitiveType.Cube, rig, material);
            _bootLeft.localScale = _bootRight.localScale = new Vector3(
                RiderProportions.BootWidth, RiderProportions.BootHeight, RiderProportions.BootLength);
            SetGirth(RiderSlot.Hand, 1f);

            for (int i = 0; i < _sockets.Length; i++)
            {
                var socket = (RiderSocket)i;
                var go = new GameObject("Socket_" + socket);
                go.layer = rig.gameObject.layer;
                go.transform.SetParent(socket == RiderSocket.Board && board != null ? board : rig, false);
                _sockets[i] = go.transform;
            }
            FitBoardSocket();
        }

        /// <summary>The right glove: where snowballs leave the hand.</summary>
        public Transform GloveRight => _gloveRight;

        public Transform Socket(RiderSocket socket)
        {
            return _sockets[(int)socket];
        }

        /// <summary>Put every piece and socket where the pose says (all in rig space).</summary>
        public void Place(in RiderPose pose)
        {
            ProceduralRig.PlaceCapsule(_torso, pose.Pelvis, pose.Neck, RiderProportions.TorsoThickness * _girth[(int)RiderSlot.Torso]);
            _head.localPosition = pose.Head;
            _head.localRotation = pose.HeadRotation;

            float upperArm = RiderProportions.UpperArmThickness * _girth[(int)RiderSlot.UpperArm];
            float forearm = RiderProportions.ForearmThickness * _girth[(int)RiderSlot.Forearm];
            ProceduralRig.PlaceCapsule(_upperArmLeft, pose.ShoulderLeft, pose.ElbowLeft, upperArm);
            ProceduralRig.PlaceCapsule(_forearmLeft, pose.ElbowLeft, pose.HandLeft, forearm);
            _gloveLeft.localPosition = pose.HandLeft;
            ProceduralRig.PlaceCapsule(_upperArmRight, pose.ShoulderRight, pose.ElbowRight, upperArm);
            ProceduralRig.PlaceCapsule(_forearmRight, pose.ElbowRight, pose.HandRight, forearm);
            _gloveRight.localPosition = pose.HandRight;

            float thigh = RiderProportions.ThighThickness * _girth[(int)RiderSlot.Thigh];
            float shin = RiderProportions.ShinThickness * _girth[(int)RiderSlot.Shin];
            ProceduralRig.PlaceCapsule(_thighLeft, pose.HipLeft, pose.KneeLeft, thigh);
            ProceduralRig.PlaceCapsule(_shinLeft, pose.KneeLeft, pose.AnkleLeft, shin);
            PlaceBoot(_bootLeft, pose.AnkleLeft, pose.BoardRotation);
            ProceduralRig.PlaceCapsule(_thighRight, pose.HipRight, pose.KneeRight, thigh);
            ProceduralRig.PlaceCapsule(_shinRight, pose.KneeRight, pose.AnkleRight, shin);
            PlaceBoot(_bootRight, pose.AnkleRight, pose.BoardRotation);

            // Sockets. Limb frames come from the bend hints, which stay put relative to the body,
            // so gear keeps its facing however the limb swings.
            SetSocket(RiderSocket.Head, pose.Head, pose.HeadRotation);
            SetSocket(RiderSocket.Torso, pose.Pelvis, pose.UpperBody);

            Vector3 elbowLeft = pose.UpperBody * RiderPoseSolver.ElbowHintLeft;
            Vector3 elbowRight = pose.UpperBody * RiderPoseSolver.ElbowHintRight;
            Quaternion forearmLeftFrame = LimbFrame(pose.ElbowLeft, pose.HandLeft, elbowLeft);
            Quaternion forearmRightFrame = LimbFrame(pose.ElbowRight, pose.HandRight, elbowRight);
            SetSocket(RiderSocket.UpperArmLeft, pose.ShoulderLeft, LimbFrame(pose.ShoulderLeft, pose.ElbowLeft, elbowLeft));
            SetSocket(RiderSocket.UpperArmRight, pose.ShoulderRight, LimbFrame(pose.ShoulderRight, pose.ElbowRight, elbowRight));
            SetSocket(RiderSocket.ForearmLeft, pose.ElbowLeft, forearmLeftFrame);
            SetSocket(RiderSocket.ForearmRight, pose.ElbowRight, forearmRightFrame);
            SetSocket(RiderSocket.HandLeft, pose.HandLeft, forearmLeftFrame);
            SetSocket(RiderSocket.HandRight, pose.HandRight, forearmRightFrame);

            Vector3 kneeLeft = pose.Hips * RiderPoseSolver.KneeHintLeft;
            Vector3 kneeRight = pose.Hips * RiderPoseSolver.KneeHintRight;
            SetSocket(RiderSocket.ThighLeft, pose.HipLeft, LimbFrame(pose.HipLeft, pose.KneeLeft, kneeLeft));
            SetSocket(RiderSocket.ThighRight, pose.HipRight, LimbFrame(pose.HipRight, pose.KneeRight, kneeRight));
            SetSocket(RiderSocket.ShinLeft, pose.KneeLeft, LimbFrame(pose.KneeLeft, pose.AnkleLeft, kneeLeft));
            SetSocket(RiderSocket.ShinRight, pose.KneeRight, LimbFrame(pose.KneeRight, pose.AnkleRight, kneeRight));
            SetSocket(RiderSocket.FootLeft, pose.AnkleLeft, pose.BoardRotation);
            SetSocket(RiderSocket.FootRight, pose.AnkleRight, pose.BoardRotation);

            SetSocket(RiderSocket.Weapon, pose.HandRight, pose.WeaponRotation);
        }

        /// <summary>Colour one slot (both pieces of a pair). The material is shared: never edit it.</summary>
        public void SetMaterial(RiderSlot slot, Material material)
        {
            switch (slot)
            {
                case RiderSlot.Torso: Wear(_torso, material); break;
                case RiderSlot.Head: Wear(_head, material); break;
                case RiderSlot.UpperArm: Wear(_upperArmLeft, material); Wear(_upperArmRight, material); break;
                case RiderSlot.Forearm: Wear(_forearmLeft, material); Wear(_forearmRight, material); break;
                case RiderSlot.Hand: Wear(_gloveLeft, material); Wear(_gloveRight, material); break;
                case RiderSlot.Thigh: Wear(_thighLeft, material); Wear(_thighRight, material); break;
                case RiderSlot.Shin: Wear(_shinLeft, material); Wear(_shinRight, material); break;
                case RiderSlot.Foot: Wear(_bootLeft, material); Wear(_bootRight, material); break;
                case RiderSlot.Board:
                    if (_boardRenderer != null && material != null) _boardRenderer.sharedMaterial = material;
                    break;
            }
        }

        /// <summary>How much thicker a slot's limbs are than the plain body (1 = unchanged).</summary>
        public void SetGirth(RiderSlot slot, float girth)
        {
            _girth[(int)slot] = Mathf.Clamp(girth, 0.5f, 2f);
            if (slot == RiderSlot.Hand)
            {
                _gloveLeft.localScale = _gloveRight.localScale = Vector3.one * (RiderProportions.GloveSize * _girth[(int)slot]);
            }
        }

        /// <summary>Show or hide the boot blocks (hidden when the outfit models its own boots).</summary>
        public void SetBootsVisible(bool visible)
        {
            SetVisible(_bootLeft, visible);
            SetVisible(_bootRight, visible);
        }

        /// <summary>Show or hide the board block (hidden under the toy soldier's base).</summary>
        public void SetBoardVisible(bool visible)
        {
            if (_boardRenderer != null) _boardRenderer.enabled = visible;
        }

        /// <summary>
        /// First person: the torso and head only cast shadows, so they never fill the view.
        /// </summary>
        public void SetTorsoAndHeadShadowOnly(bool shadowOnly)
        {
            ShadowCastingMode mode = shadowOnly ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            SetShadows(_torso, mode);
            SetShadows(_head, mode);
        }

        private void SetSocket(RiderSocket socket, Vector3 position, Quaternion rotation)
        {
            Transform t = _sockets[(int)socket];
            t.localPosition = position;
            t.localRotation = rotation;
        }

        // The board socket is the board's centre in metres, stretched to the board's real size so
        // a model built for the standard board fits whatever board the scene has
        private void FitBoardSocket()
        {
            Transform deck = _sockets[(int)RiderSocket.Board];
            if (Board == null) return;

            Vector3 extents = new Vector3(0.5f, 0.5f, 0.5f);
            var filter = Board.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null) extents = filter.sharedMesh.bounds.extents;

            float height = Mathf.Max(Mathf.Abs(Board.localScale.y), 0.0001f);
            deck.localPosition = Vector3.zero;
            deck.localRotation = Quaternion.identity;
            deck.localScale = new Vector3(
                extents.x * 2f / RiderProportions.BoardWidth,
                1f / height,
                extents.z * 2f / RiderProportions.BoardLength);
        }

        // Y down the limb from one joint to the next, Z towards where the joint bends
        private static Quaternion LimbFrame(Vector3 from, Vector3 to, Vector3 bendHint)
        {
            Vector3 axis = to - from;
            if (axis.sqrMagnitude < 0.00000001f) return Quaternion.identity;
            axis.Normalize();

            Vector3 side = bendHint - axis * Vector3.Dot(bendHint, axis);
            if (side.sqrMagnitude < 0.000001f)
            {
                side = Vector3.Cross(axis, Vector3.right);
                if (side.sqrMagnitude < 0.000001f) side = Vector3.Cross(axis, Vector3.forward);
            }
            return Quaternion.LookRotation(side, axis);
        }

        private static void PlaceBoot(Transform boot, Vector3 ankle, Quaternion boardRotation)
        {
            // Strapped flat to the board, sole on its top surface, toes a little ahead of the ankle
            boot.localRotation = boardRotation;
            boot.localPosition = ankle + boardRotation * new Vector3(0f, -0.04f, 0.03f);
        }

        private static void Wear(Transform part, Material material)
        {
            if (part == null || material == null) return;
            var renderer = part.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }

        private static void SetVisible(Transform part, bool visible)
        {
            if (part == null) return;
            var renderer = part.GetComponent<Renderer>();
            if (renderer != null) renderer.enabled = visible;
        }

        private static void SetShadows(Transform part, ShadowCastingMode mode)
        {
            if (part == null) return;
            var renderer = part.GetComponent<Renderer>();
            if (renderer != null) renderer.shadowCastingMode = mode;
        }
    }
}
