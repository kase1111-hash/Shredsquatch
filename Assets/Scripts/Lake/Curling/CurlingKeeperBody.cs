using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Npc;
using Shredsquatch.Procedural;

namespace Shredsquatch.Lake.Curling
{
    /// <summary>
    /// The Keeper of the ice: one of the mountain's own bodies (PersonLooks) in the curling's own poses
    /// (CurlingKeeperPose), with a red broom in the left hand. Stands where CurlingStage says, in the sheet's
    /// space. Nothing solid, and nothing allocated a frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CurlingKeeperBody : MonoBehaviour
    {
        /// <summary>Which of the mountain's people: white hair and a red coat, like the red stones.</summary>
        public const int Look = 15;

        private static readonly string[] BoneNames = Enum.GetNames(typeof(NpcBone));
        private static readonly Func<ArtModel> RedBroom = () => CurlingArt.Broom(false, CurlingKeeperPose.BroomBelow);

        private readonly CurlingKeeperPose _pose = new CurlingKeeperPose();
        private readonly PersonBodyCache _bodies = new PersonBodyCache();
        private Transform[] _bones;
        private float _size = 1f;
        private float _time;

        /// <summary>The voice this look speaks with.</summary>
        public int Voice { get; private set; }

        /// <summary>Where the voice comes from: the head, in the world.</summary>
        public Vector3 Mouth => transform.TransformPoint(0f, 1.6f, 0f);

        public void Build(Material template)
        {
            PersonLooks.Look look = PersonLooks.Get(Look);
            _size = look.Size;
            Voice = look.Voice;
            transform.localScale = new Vector3(_size, _size, _size);

            SkinnedMeshRenderer skin = SkinnedBodyBuilder.CreateRenderer(transform, BoneNames, false, out _, out _bones);
            if (_bodies.TryGet(Look, template, out Mesh mesh, out Material material))
            {
                skin.sharedMesh = mesh;
                skin.sharedMaterial = material;
            }
            // Down in the lunge the body is as long as it is high
            Bounds bounds = NpcRider.BodyBounds;
            bounds.Expand(1f);
            skin.localBounds = bounds;
            skin.shadowCastingMode = ShadowCastingMode.On;

            ArtMeshFactory.AttachModel("CurlingBroom/red", RedBroom, _bones[(int)NpcBone.PoleL], template);
        }

        /// <summary>Stand, crouch, cheer or wave as the stage has it, seconds on from the last time.</summary>
        public void Pose(CurlingStage stage, float seconds)
        {
            _time += seconds;
            Vec3 at = stage.KeeperAt;
            transform.localPosition = new Vector3(at.X, at.Y, at.Z);
            transform.localRotation = Quaternion.Euler(0f, stage.KeeperYaw * Mathf.Rad2Deg, 0f);

            _pose.Solve(stage.KeeperLunge, stage.KeeperCheer, stage.KeeperWave, 0f, _time);
            for (int i = 0; i < _bones.Length; i++)
            {
                Vec3 p = _pose.Position[i], a = _pose.Axis[i], f = _pose.Front[i];
                _bones[i].localPosition = new Vector3(p.X, p.Y, p.Z);
                _bones[i].localRotation = Quaternion.LookRotation(new Vector3(f.X, f.Y, f.Z), new Vector3(a.X, a.Y, a.Z));
            }
        }

        private void OnDestroy()
        {
            _bodies.Clear();
        }
    }
}
