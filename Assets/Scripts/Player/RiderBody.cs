using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The rider's body: a smooth torso, head, upper arms, forearms, mittens, thighs, shins and
    /// boots (RiderBodyArt) under the rig, and a unit-scale socket for every place gear is worn
    /// (see RiderSocket), all placed from a RiderPose. Every piece is modelled at the rider's
    /// real size in its socket's space, so each simply sits on its socket; there are no bones.
    /// Shared by the rider (RiderAnimator) and the settings-page stand-in (RiderPreview);
    /// RiderOutfit dresses it.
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

        // One mesh per piece, shared by both sides and by every body (the rider and the preview)
        private static readonly Mesh[] _meshes = new Mesh[(int)RiderBodyPiece.Foot + 1];

        // The right mitten round what it holds, made the first time it holds anything
        private static Mesh _closedMitten;

        // And one a garment, by its key: what is worn in place of a piece
        private static readonly Dictionary<string, Mesh> _garments = new Dictionary<string, Mesh>();

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            for (int i = 0; i < _meshes.Length; i++) _meshes[i] = null;
            _garments.Clear();
            _closedMitten = null;
        }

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
            _torso = Part("Torso", RiderBodyPiece.Torso, rig, material, false);
            _head = Part("Head", RiderBodyPiece.Head, rig, material, false);

            _upperArmLeft = Part("UpperArm_L", RiderBodyPiece.UpperArm, rig, material);
            _forearmLeft = Part("Forearm_L", RiderBodyPiece.Forearm, rig, material);
            _gloveLeft = Part("Glove_L", RiderBodyPiece.Hand, rig, material);
            _upperArmRight = Part("UpperArm_R", RiderBodyPiece.UpperArm, rig, material);
            _forearmRight = Part("Forearm_R", RiderBodyPiece.Forearm, rig, material);
            _gloveRight = Part("Glove_R", RiderBodyPiece.Hand, rig, material);

            _thighLeft = Part("Thigh_L", RiderBodyPiece.Thigh, rig, material);
            _shinLeft = Part("Shin_L", RiderBodyPiece.Shin, rig, material);
            _bootLeft = Part("Boot_L", RiderBodyPiece.Foot, rig, material);
            _thighRight = Part("Thigh_R", RiderBodyPiece.Thigh, rig, material);
            _shinRight = Part("Shin_R", RiderBodyPiece.Shin, rig, material);
            _bootRight = Part("Boot_R", RiderBodyPiece.Foot, rig, material);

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

        /// <summary>The right mitten: where snowballs leave the hand when there is no pose to go by.</summary>
        public Transform GloveRight => _gloveRight;

        public Transform Socket(RiderSocket socket)
        {
            return _sockets[(int)socket];
        }

        /// <summary>Put every socket where the pose says (all in rig space), and every piece on its socket.</summary>
        public void Place(in RiderPose pose)
        {
            // Limb frames come from the hints the joints were bent by, so gear keeps its facing
            // however the limb swings
            SetSocket(RiderSocket.Head, pose.Head, pose.HeadRotation);
            SetSocket(RiderSocket.Torso, pose.Pelvis, pose.UpperBody);

            Vector3 elbowLeft = pose.ElbowHintLeft, elbowRight = pose.ElbowHintRight;
            Quaternion forearmLeftFrame = LimbFrame(pose.ElbowLeft, pose.HandLeft, elbowLeft);
            Quaternion forearmRightFrame = LimbFrame(pose.ElbowRight, pose.HandRight, elbowRight);
            SetSocket(RiderSocket.UpperArmLeft, pose.ShoulderLeft, LimbFrame(pose.ShoulderLeft, pose.ElbowLeft, elbowLeft));
            SetSocket(RiderSocket.UpperArmRight, pose.ShoulderRight, LimbFrame(pose.ShoulderRight, pose.ElbowRight, elbowRight));
            SetSocket(RiderSocket.ForearmLeft, pose.ElbowLeft, forearmLeftFrame);
            SetSocket(RiderSocket.ForearmRight, pose.ElbowRight, forearmRightFrame);
            SetSocket(RiderSocket.HandLeft, pose.HandLeft, forearmLeftFrame);
            SetSocket(RiderSocket.HandRight, pose.HandRight, forearmRightFrame);

            SetSocket(RiderSocket.ThighLeft, pose.HipLeft, LimbFrame(pose.HipLeft, pose.KneeLeft, pose.KneeHintLeft));
            SetSocket(RiderSocket.ThighRight, pose.HipRight, LimbFrame(pose.HipRight, pose.KneeRight, pose.KneeHintRight));
            SetSocket(RiderSocket.ShinLeft, pose.KneeLeft, LimbFrame(pose.KneeLeft, pose.AnkleLeft, pose.KneeHintLeft));
            SetSocket(RiderSocket.ShinRight, pose.KneeRight, LimbFrame(pose.KneeRight, pose.AnkleRight, pose.KneeHintRight));
            SetSocket(RiderSocket.FootLeft, pose.AnkleLeft, pose.FootLeft);
            SetSocket(RiderSocket.FootRight, pose.AnkleRight, pose.FootRight);

            SetSocket(RiderSocket.Weapon, pose.HandRight, pose.WeaponRotation);

            OnSocket(_torso, RiderSocket.Torso);
            OnSocket(_head, RiderSocket.Head);
            OnSocket(_upperArmLeft, RiderSocket.UpperArmLeft);
            OnSocket(_forearmLeft, RiderSocket.ForearmLeft);
            OnSocket(_gloveLeft, RiderSocket.HandLeft);
            OnSocket(_upperArmRight, RiderSocket.UpperArmRight);
            OnSocket(_forearmRight, RiderSocket.ForearmRight);
            OnSocket(_gloveRight, RiderSocket.HandRight);
            OnSocket(_thighLeft, RiderSocket.ThighLeft);
            OnSocket(_shinLeft, RiderSocket.ShinLeft);
            OnSocket(_bootLeft, RiderSocket.FootLeft);
            OnSocket(_thighRight, RiderSocket.ThighRight);
            OnSocket(_shinRight, RiderSocket.ShinRight);
            OnSocket(_bootRight, RiderSocket.FootRight);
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

        /// <summary>
        /// Wear a garment in place of the body's own piece on a socket, or that piece again (null). Its mesh
        /// is made the first time it is worn, and shared by everybody who wears it.
        /// </summary>
        public void SetGarment(RiderSocket socket, RiderGarment garment)
        {
            Transform part;
            RiderBodyPiece piece;
            switch (socket)
            {
                case RiderSocket.Torso: part = _torso; piece = RiderBodyPiece.Torso; break;
                case RiderSocket.UpperArmLeft: part = _upperArmLeft; piece = RiderBodyPiece.UpperArm; break;
                case RiderSocket.UpperArmRight: part = _upperArmRight; piece = RiderBodyPiece.UpperArm; break;
                case RiderSocket.ForearmLeft: part = _forearmLeft; piece = RiderBodyPiece.Forearm; break;
                case RiderSocket.ForearmRight: part = _forearmRight; piece = RiderBodyPiece.Forearm; break;
                case RiderSocket.ThighLeft: part = _thighLeft; piece = RiderBodyPiece.Thigh; break;
                case RiderSocket.ThighRight: part = _thighRight; piece = RiderBodyPiece.Thigh; break;
                case RiderSocket.ShinLeft: part = _shinLeft; piece = RiderBodyPiece.Shin; break;
                case RiderSocket.ShinRight: part = _shinRight; piece = RiderBodyPiece.Shin; break;
                default: return;
            }

            Mesh mesh = garment != null ? GarmentMesh(garment) : PieceMesh(piece);
            var filter = part.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != mesh) filter.sharedMesh = mesh;
        }

        /// <summary>
        /// How much thicker a slot's pieces are than the plain body (1 = unchanged): the torso and
        /// limbs thicken across but keep their length, the mittens grow all over, and the head and
        /// boots keep their size.
        /// </summary>
        public void SetGirth(RiderSlot slot, float girth)
        {
            float g = Mathf.Clamp(girth, 0.5f, 2f);
            _girth[(int)slot] = g;
            var across = new Vector3(g, 1f, g);
            switch (slot)
            {
                case RiderSlot.Torso: _torso.localScale = across; break;
                case RiderSlot.UpperArm: _upperArmLeft.localScale = _upperArmRight.localScale = across; break;
                case RiderSlot.Forearm: _forearmLeft.localScale = _forearmRight.localScale = across; break;
                case RiderSlot.Hand: _gloveLeft.localScale = _gloveRight.localScale = Vector3.one * g; break;
                case RiderSlot.Thigh: _thighLeft.localScale = _thighRight.localScale = across; break;
                case RiderSlot.Shin: _shinLeft.localScale = _shinRight.localScale = across; break;
            }
        }

        /// <summary>
        /// Whether a slot's pieces have the UVs a cloth is laid by. On one without them a texture would
        /// be a single flat, darker shade.
        /// </summary>
        public bool TakesCloth(RiderSlot slot)
        {
            RiderBodyPiece piece;
            switch (slot)
            {
                case RiderSlot.Torso: piece = RiderBodyPiece.Torso; break;
                case RiderSlot.Head: piece = RiderBodyPiece.Head; break;
                case RiderSlot.UpperArm: piece = RiderBodyPiece.UpperArm; break;
                case RiderSlot.Forearm: piece = RiderBodyPiece.Forearm; break;
                case RiderSlot.Hand: piece = RiderBodyPiece.Hand; break;
                case RiderSlot.Thigh: piece = RiderBodyPiece.Thigh; break;
                case RiderSlot.Shin: piece = RiderBodyPiece.Shin; break;
                case RiderSlot.Foot: piece = RiderBodyPiece.Foot; break;
                default: return false;
            }
            return PieceMesh(piece).HasVertexAttribute(VertexAttribute.TexCoord0);
        }

        /// <summary>Show or hide the body's own boots (hidden under modelled ones).</summary>
        public void SetBootsVisible(bool visible)
        {
            SetVisible(_bootLeft, visible);
            SetVisible(_bootRight, visible);
        }

        /// <summary>Show or hide the body's own mittens (hidden where the player's gloves have the hands in them).</summary>
        public void SetHandsVisible(bool visible)
        {
            SetVisible(_gloveLeft, visible);
            SetVisible(_gloveRight, visible);
        }

        /// <summary>Close the body's own right mitten round something it holds (HandGrip), or open it again.</summary>
        public void CloseRightHand(bool closed)
        {
            if (closed && _closedMitten == null) _closedMitten = MeshOf("RiderBody_HandClosed", RiderBodyArt.ClosedMitten());
            Mesh mesh = closed ? _closedMitten : PieceMesh(RiderBodyPiece.Hand);
            var filter = _gloveRight.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != mesh) filter.sharedMesh = mesh;
        }

        /// <summary>Show or hide the board block (hidden when a modelled board or the toy soldier's base is there).</summary>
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

        private static Transform Part(string name, RiderBodyPiece piece, Transform rig, Material material, bool visibleToCamera = true)
        {
            return ProceduralRig.CreatePart(name, PieceMesh(piece), rig, material, visibleToCamera);
        }

        // A piece's shared mesh, built on first use (smooth shaded)
        private static Mesh PieceMesh(RiderBodyPiece piece)
        {
            Mesh mesh = _meshes[(int)piece];
            if (mesh != null) return mesh;

            mesh = MeshOf("RiderBody_" + piece, RiderBodyArt.Build(piece));
            _meshes[(int)piece] = mesh;
            return mesh;
        }

        private static Mesh GarmentMesh(RiderGarment garment)
        {
            if (_garments.TryGetValue(garment.Key, out Mesh mesh) && mesh != null) return mesh;

            mesh = MeshOf(garment.Key, garment.Build());
            _garments[garment.Key] = mesh;
            return mesh;
        }

        internal static Mesh MeshOf(string name, BodyMesh body)
        {
            var vertices = new List<Vector3>(body.Vertices.Count);
            var normals = new List<Vector3>(body.Normals.Count);
            for (int i = 0; i < body.Vertices.Count; i++)
            {
                Vec3 v = body.Vertices[i];
                Vec3 n = body.Normals[i];
                vertices.Add(new Vector3(v.X, v.Y, v.Z));
                normals.Add(new Vector3(n.X, n.Y, n.Z));
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            if (body.Uvs.Count > 0 && body.Uvs.Count == body.Vertices.Count)
            {
                var uvs = new List<Vector2>(body.Uvs.Count);
                for (int i = 0; i < body.Uvs.Count; i++) uvs.Add(new Vector2(body.Uvs[i].X, body.Uvs[i].Y));
                mesh.SetUVs(0, uvs);
            }
            mesh.SetTriangles(body.Triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private void SetSocket(RiderSocket socket, Vector3 position, Quaternion rotation)
        {
            Transform t = _sockets[(int)socket];
            t.localPosition = position;
            t.localRotation = rotation;
        }

        // A piece sits exactly on its socket (both are children of the rig)
        private void OnSocket(Transform part, RiderSocket socket)
        {
            Transform t = _sockets[(int)socket];
            part.localPosition = t.localPosition;
            part.localRotation = t.localRotation;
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
