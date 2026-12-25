using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Npc;
using Shredsquatch.Procedural;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// Granny in the world: one of the mountain's own bodies (PersonLooks) in the shuffleboard's own poses (ShufflePose), standing
    /// where ShuffleRival says in the table's space. Nothing solid, and nothing allocated a frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShuffleRivalBody : MonoBehaviour
    {
        /// <summary>Which of the mountain's people: white hair and a purple coat.</summary>
        public const int Look = 10;

        private static readonly string[] BoneNames = Enum.GetNames(typeof(NpcBone));

        private readonly ShufflePose _pose = new ShufflePose();
        private readonly PersonBodyCache _bodies = new PersonBodyCache();
        private Transform[] _bones;
        private float _size = 1f;

        public ShuffleRival Rival { get; } = new ShuffleRival();

        /// <summary>The voice this look speaks with, and where it comes from: the head, in the world.</summary>
        public int Voice { get; private set; }
        public Vector3 Mouth => transform.TransformPoint(0f, 1.6f, 0f);

        public void Build(Material template)
        {
            PersonLooks.Look look = PersonLooks.Get(Look);
            Voice = look.Voice;
            _size = look.Size;
            transform.localScale = new Vector3(_size, _size, _size);

            SkinnedMeshRenderer skin = SkinnedBodyBuilder.CreateRenderer(transform, BoneNames, false, out _, out _bones);
            if (_bodies.TryGet(Look, template, out Mesh mesh, out Material material))
            {
                skin.sharedMesh = mesh;
                skin.sharedMaterial = material;
            }
            skin.localBounds = NpcRider.BodyBounds;
            skin.shadowCastingMode = ShadowCastingMode.On;
        }

        /// <summary>As the game has it, seconds on from the last time.</summary>
        public void Pose(ShuffleGame game, float seconds)
        {
            Rival.Step(game, seconds);
            transform.localPosition = new Vector3(Rival.X, 0f, Rival.Z);
            transform.localRotation = Quaternion.Euler(0f, Rival.Yaw * Mathf.Rad2Deg, 0f);

            _pose.Solve(Rival.Stance, Rival.Puck(_size), Rival.Time);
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
