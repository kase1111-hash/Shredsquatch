using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Npc;
using Shredsquatch.Toys;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Somebody at a ski rescue who does not ride: the patient on the sled or the patroller beside it, and those who
    /// dig a rider out of an avalanche (RescueFigure.Shovel.cs). A body
    /// from NpcBodyCache on NpcRig's bones, posed by NpcPose, with nothing to run into. One is made and
    /// dressed as whoever is needed.
    /// </summary>
    public sealed partial class RescueFigure
    {
        private const float EaseIn = 6f;            // 1/s: a gesture coming on and going
        private const float BubbleSeconds = 2.6f;

        private readonly NpcPose _pose = new NpcPose();
        private readonly Transform[] _bones = new Transform[NpcRig.BoneCount];
        private readonly Transform _rig;
        private readonly SkinnedMeshRenderer _skin;

        private NpcArchetypeInfo _info;
        private NpcPoseInput _input;
        private NpcGesture _next;
        private float _until;
        private bool _lying;

        public Transform Root { get; }

        /// <summary>Who it is now.</summary>
        public NpcArchetype Kind => _info != null ? _info.Kind : NpcArchetype.PatrolSkier;

        public RescueFigure(string name, Transform parent)
        {
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            _rig = new GameObject("Rig").transform;
            _rig.SetParent(Root, false);
            for (int i = 0; i < _bones.Length; i++)
            {
                _bones[i] = new GameObject(((NpcBone)i).ToString()).transform;
                _bones[i].SetParent(_rig, false);
            }

            var body = new GameObject("Body");
            body.transform.SetParent(Root, false);
            _skin = body.AddComponent<SkinnedMeshRenderer>();
            _skin.bones = _bones;
            _skin.rootBone = _rig;
            _skin.updateWhenOffscreen = false;
            _skin.quality = SkinQuality.Bone1;
            _skin.skinnedMotionVectors = false;
            _skin.shadowCastingMode = ShadowCastingMode.On;
            _skin.receiveShadows = true;
            Root.gameObject.SetActive(false);
        }

        /// <summary>Become somebody: flat on the back in their boots, or standing in the snow on their own skis.</summary>
        public bool Dress(NpcBodyCache bodies, NpcArchetype kind, bool lying, Material template)
        {
            Mesh mesh;
            Material[] materials;
            bool made = lying
                ? bodies.TryGetOnFoot(kind, template, out mesh, out materials)
                : bodies.TryGet(kind, template, out mesh, out materials);
            if (!made) return false;

            _info = NpcArchetypes.Get(kind);
            _lying = lying;
            _skin.sharedMesh = mesh;
            _skin.sharedMaterials = materials;
            _skin.localBounds = NpcRider.BodyBounds;
            _rig.localScale = Vector3.one * _info.Size;
            _input = new NpcPoseInput
            {
                Style = lying ? NpcStyle.OnFoot : _info.Style,
                Lie = lying ? 1f : 0f,
                Stand = 1f,
                GestureSide = 1f
            };
            _next = NpcGesture.None;
            _until = 0f;
            return true;
        }

        /// <summary>...or on their own feet, in their boots.</summary>
        public bool DressOnFoot(NpcBodyCache bodies, NpcArchetype kind, Material template)
        {
            if (!Dress(bodies, kind, true, template)) return false;
            _lying = false;
            _input.Lie = 0f;
            return true;
        }

        /// <summary>Make a gesture for some seconds, with the arm on one side (-1 left, +1 right) if it takes only one.</summary>
        public void Gesture(NpcGesture gesture, float seconds, float side = 1f)
        {
            _next = gesture;
            _until = Time.time + seconds;
            if (_input.Gesture != gesture) _input.GestureWeight = 0f;
            _input.Gesture = gesture;
            _input.GestureSide = side < 0f ? -1f : 1f;
        }

        /// <summary>A frame: the head turned to look (radians, + toward its own right).</summary>
        public void Tick(float look, float dt)
        {
            bool on = _next != NpcGesture.None && Time.time < _until;
            _input.GestureWeight = Mathf.MoveTowards(_input.GestureWeight, on ? 1f : 0f, EaseIn * dt);
            _input.LookYaw = Mathf.MoveTowards(_input.LookYaw, Mathf.Clamp(look, -1.1f, 1.1f), 3f * dt);
            _input.Time = Time.time;
            _pose.Solve(_input);
            for (int i = 0; i < _bones.Length; i++)
            {
                Vec3 p = _pose.Position[i], a = _pose.Axis[i], f = _pose.Front[i];
                _bones[i].localPosition = new Vector3(p.X, p.Y, p.Z);
                _bones[i].localRotation = Quaternion.LookRotation(new Vector3(f.X, f.Y, f.Z), new Vector3(a.X, a.Y, a.Z));
            }
            PlaceShovel();
        }

        /// <summary>Say a line, in a bubble and in their own voice.</summary>
        public void Say(string line, ShoutMood mood)
        {
            if (_info == null || !IsVisible) return;
            ToyEvents.Shout(new ShoutInfo(Root, line, mood, new Color(_info.R, _info.G, _info.B), _lying ? 1.35f : 2.35f * _info.Size, BubbleSeconds));
            ToyAudio.Shout(Root.position + Vector3.up * (_lying ? 0.4f : 1.6f), _info.Voice, mood);
        }

        public bool IsVisible => Root.gameObject.activeInHierarchy;

        public void SetVisible(bool visible)
        {
            if (Root.gameObject.activeSelf != visible) Root.gameObject.SetActive(visible);
        }
    }
}
