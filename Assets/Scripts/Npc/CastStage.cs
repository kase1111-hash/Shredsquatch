using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Sasquatch;
using Shredsquatch.UI;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// Takes the snapshots of the credits' cast (CreditsCast): one figure at a time on a small stage far
    /// under the world, with a camera of its own that draws into that card's texture while the figure
    /// rides in and once more as it freezes. The pages show the textures (PictureOf); one is let go when
    /// its card has left the screen and taken up again by a later one, so there are never more than fit
    /// the screen. The game's own riders are not touched: the bodies are the stage's, and go with it.
    /// </summary>
    public sealed class CastStage : MonoBehaviour
    {
        private const int TextureSize = 384;

        // Beside the settings page's stage, where no terrain is ever made
        private static readonly Vector3 StagePosition = new Vector3(200f, -5000f, -5000f);
        private static readonly Vector3 LightTarget = new Vector3(0f, 0.97f, 0f);

        // Clear, for the card's own sky to show behind them; light, so their soft edges are not drawn dark
        private static readonly Color Backdrop = new Color(0.78f, 0.84f, 0.92f, 0f);

        private const float FieldOfView = 24f;
        private const float CameraHeight = 1.25f;
        private const float SnowShare = 0.13f;          // how far up the picture their feet are

        private const float RideSpeed = 3.4f;
        private const float SasquatchSpeed = 6f;
        private const float RoarFrom = -0.55f;          // it rears up as it comes, and is roaring in the picture
        private const float SasquatchStep = 1f / 30f;

        private RenderTexture[] _pictures;
        private readonly Stack<RenderTexture> _spare = new Stack<RenderTexture>();
        private readonly NpcBodyCache _bodies = new NpcBodyCache();
        private readonly NpcPose _pose = new NpcPose();

        private Transform _stage;
        private Camera _camera;
        private StageLighting _lighting;
        private Transform _figure;
        private Transform _rig;
        private Transform[] _bones;
        private SkinnedMeshRenderer _skin;
        private SasquatchAnimator _sasquatch;
        private SasquatchGait _gait;
        private int _shown = -1;

        /// <summary>A card's picture, or null when it has none (yet, or any more).</summary>
        public Texture PictureOf(int index)
        {
            return _pictures != null && index >= 0 && index < _pictures.Length ? _pictures[index] : null;
        }

        /// <summary>The camera is drawing one of them this frame.</summary>
        public bool IsDrawing => _camera != null && _camera.enabled;

        /// <summary>Pose somebody as they are this long before (below zero) or at the freeze, and draw them this frame.</summary>
        public void Draw(int index, float seconds)
        {
            if (_stage == null) Build();

            CastMember member = CreditsCast.Get(index);
            if (index != _shown) Dress(index, member);

            float t = Mathf.Clamp(seconds, -CreditsCast.EnterSeconds, 0f);
            bool mirrored = CreditsCast.IsMirrored(index);

            // The camera looks along -Z, so the right of the picture is -X. Off a card at the left they ride
            // to the right, off a mirrored one to the left: always toward the words
            _figure.localRotation = Quaternion.Euler(0f, mirrored ? member.Turn : -member.Turn, 0f);
            _figure.localPosition = _figure.localRotation * new Vector3(0f, 0f, t * (member.IsSasquatch ? SasquatchSpeed : RideSpeed));
            if (member.IsSasquatch) PoseSasquatch(t);
            else PoseRider(CreditsCast.PoseAt(member, t, mirrored));

            _camera.targetTexture = Picture(index);
            _camera.enabled = true;
        }

        /// <summary>Nothing to draw this frame.</summary>
        public void Rest()
        {
            if (_camera != null) _camera.enabled = false;
        }

        /// <summary>A card has left the screen: its texture is free for another.</summary>
        public void LetGo(int index)
        {
            RenderTexture picture = _pictures != null ? _pictures[index] : null;
            if (picture == null) return;

            if (_camera != null && _camera.targetTexture == picture) _camera.enabled = false;
            _pictures[index] = null;
            _spare.Push(picture);
        }

        private void LateUpdate()
        {
            // The stage's lights are only ever on inside its own draw, never into a frame
            if (_lighting != null) _lighting.Off();
        }

        private void OnDestroy()
        {
            if (_lighting != null) _lighting.Hook(false);
            if (_camera != null) _camera.targetTexture = null;
            if (_pictures != null)
            {
                for (int i = 0; i < _pictures.Length; i++) Free(_pictures[i]);
            }
            while (_spare.Count > 0) Free(_spare.Pop());
            _bodies.Clear();
        }

        private static void Free(RenderTexture picture)
        {
            if (picture == null) return;
            picture.Release();
            Destroy(picture);
        }

        private RenderTexture Picture(int index)
        {
            if (_pictures == null) _pictures = new RenderTexture[CreditsCast.Count];
            if (_pictures[index] != null) return _pictures[index];

            RenderTexture picture = _spare.Count > 0 ? _spare.Pop() : null;
            if (picture == null)
            {
                picture = new RenderTexture(TextureSize, TextureSize, 16, RenderTextureFormat.ARGB32)
                {
                    name = "CastPicture",
                    antiAliasing = 4,
                    useMipMap = false,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                picture.Create();
            }

            // Shown before its first draw: nothing yet, not what the last one left in it
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = picture;
            GL.Clear(true, true, Backdrop);
            RenderTexture.active = previous;

            _pictures[index] = picture;
            return picture;
        }

        private void Build()
        {
            _stage = NewChild("CastStage", transform);
            _stage.SetPositionAndRotation(StagePosition, Quaternion.identity);

            _camera = NewChild("CastCamera", _stage).gameObject.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Backdrop;
            _camera.fieldOfView = FieldOfView;
            _camera.nearClipPlane = 0.5f;
            _camera.farClipPlane = 25f;
            _camera.allowHDR = false;
            _camera.allowMSAA = true;
            _camera.useOcclusionCulling = false;
            _camera.depth = -10f;

            _lighting = new StageLighting(_stage, _camera, LightTarget);
            _lighting.FindWorldLights();
            _lighting.Hook(true);

            // Put together as NpcRider does it
            _figure = NewChild("Figure", _stage);
            _rig = NewChild("Rig", _figure);
            _bones = new Transform[NpcRig.BoneCount];
            for (int i = 0; i < _bones.Length; i++) _bones[i] = NewChild(((NpcBone)i).ToString(), _rig);

            _skin = NewChild("Body", _figure).gameObject.AddComponent<SkinnedMeshRenderer>();
            _skin.bones = _bones;
            _skin.rootBone = _rig;
            _skin.updateWhenOffscreen = false;
            _skin.quality = SkinQuality.Bone1;
            _skin.skinnedMotionVectors = false;
            NoShadows(_skin);
        }

        private Transform NewChild(string childName, Transform parent)
        {
            var child = new GameObject(childName);
            child.layer = gameObject.layer;
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        // Nothing on the stage casts or takes shadows: no shadow map is drawn for it
        private static void NoShadows(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void Dress(int index, CastMember member)
        {
            if (member.IsSasquatch)
            {
                if (_sasquatch == null) BuildSasquatch();
            }
            else if (_bodies.TryGet(member.Kind, RiderAnimator.OutfitTemplate, out Mesh mesh, out Material[] materials))
            {
                _skin.sharedMesh = mesh;
                _skin.sharedMaterials = materials;
                _skin.localBounds = NpcRider.BodyBounds;
                float size = NpcArchetypes.Get(member.Kind).Size;
                _rig.localScale = new Vector3(size, size, size);
            }
            _skin.enabled = !member.IsSasquatch;
            if (_sasquatch != null) _sasquatch.gameObject.SetActive(member.IsSasquatch);

            // As far off as shows View metres, their feet at the same height in every picture
            float distance = member.View * 0.5f / Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
            var target = new Vector3(0f, member.View * (0.5f - SnowShare), 0f);
            var from = new Vector3(0f, CameraHeight, distance);
            _camera.transform.localPosition = from;
            _camera.transform.localRotation = Quaternion.LookRotation(target - from, Vector3.up);
            _shown = index;
        }

        private void PoseRider(in NpcPoseInput input)
        {
            _pose.Solve(input);
            for (int i = 0; i < _bones.Length; i++)
            {
                Vec3 p = _pose.Position[i];
                Vec3 a = _pose.Axis[i];
                Vec3 f = _pose.Front[i];
                _bones[i].localPosition = new Vector3(p.X, p.Y, p.Z);
                _bones[i].localRotation = Quaternion.LookRotation(new Vector3(f.X, f.Y, f.Z), new Vector3(a.X, a.Y, a.Z));
            }
        }

        private void BuildSasquatch()
        {
            // Its body and nothing of its mind: the animator has no AI to follow and is switched off
            _sasquatch = NewChild("Sasquatch", _figure).gameObject.AddComponent<SasquatchAnimator>();
            _sasquatch.enabled = false;
            _gait = new SasquatchGait();
            _sasquatch.Hold(_gait.Pose);
            foreach (Renderer piece in _sasquatch.GetComponentsInChildren<Renderer>(true)) NoShadows(piece);
        }

        /// <summary>Its gait goes by steps, so it is run from the start to here: the picture is the same however it got there.</summary>
        private void PoseSasquatch(float seconds)
        {
            _gait.Reset();
            bool roaring = false;
            for (float t = -CreditsCast.EnterSeconds; t < seconds; t += SasquatchStep)
            {
                if (!roaring && t >= RoarFrom)
                {
                    roaring = true;
                    _gait.Roar();
                }
                _gait.Step(roaring ? 0f : SasquatchGait.FullBoundSpeed, false, SasquatchStep);
            }
            _sasquatch.Hold(_gait.Pose);
        }
    }
}
