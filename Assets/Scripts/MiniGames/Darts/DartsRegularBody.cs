using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Npc;
using Shredsquatch.Procedural;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The regular in the world: one of the mountain's own bodies (PersonLooks) in the darts' own poses (DartsPose), standing
    /// where DartsRegular says in the darts' space. Nothing solid, and nothing allocated a frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DartsRegularBody : MonoBehaviour
    {
        /// <summary>Which of the mountain's people: a green flannel shirt and silver hair. The darts are red.</summary>
        public const int Look = 16;

        private static readonly string[] BoneNames = Enum.GetNames(typeof(NpcBone));
        private static readonly Func<ArtModel> RedDart = () => DartsArt.Dart(false);

        private readonly DartsPose _pose = new DartsPose();
        private readonly PersonBodyCache _bodies = new PersonBodyCache();
        private Transform[] _bones;
        private Transform _dart;

        public DartsRegular Regular { get; } = new DartsRegular();

        /// <summary>The voice this look speaks with, and where it comes from: the head, in the world.</summary>
        public int Voice { get; private set; }
        public Vector3 Mouth => transform.TransformPoint(0f, 1.6f, 0f);

        public void Build(Material template)
        {
            PersonLooks.Look look = PersonLooks.Get(Look);
            Voice = look.Voice;
            transform.localScale = new Vector3(look.Size, look.Size, look.Size);

            SkinnedMeshRenderer skin = SkinnedBodyBuilder.CreateRenderer(transform, BoneNames, false, out _, out _bones);
            if (_bodies.TryGet(Look, template, out Mesh mesh, out Material material))
            {
                skin.sharedMesh = mesh;
                skin.sharedMaterial = material;
            }
            skin.localBounds = NpcRider.BodyBounds;
            skin.shadowCastingMode = ShadowCastingMode.On;

            _dart = MiniGameModels.Attach("DartRed", RedDart, _bones[(int)NpcBone.PoleR], template);
            // Held by the barrel
            _dart.localPosition = new Vector3(0f, 0.015f, 0.10f);
            Pose(null, 0f);
        }

        /// <summary>As the game has it, seconds on from the last time.</summary>
        public void Pose(DartsGame game, float seconds)
        {
            Regular.Step(game, seconds);
            transform.localPosition = new Vector3(Regular.X, 0f, Regular.Z);
            transform.localRotation = Quaternion.Euler(0f, Regular.Yaw * Mathf.Rad2Deg, 0f);

            _pose.Solve(Regular.Stance, Regular.Time);
            for (int i = 0; i < _bones.Length; i++)
            {
                Vec3 p = _pose.Position[i], a = _pose.Axis[i], f = _pose.Front[i];
                _bones[i].localPosition = new Vector3(p.X, p.Y, p.Z);
                _bones[i].localRotation = Quaternion.LookRotation(new Vector3(f.X, f.Y, f.Z), new Vector3(a.X, a.Y, a.Z));
            }
            if (_dart.gameObject.activeSelf != Regular.HasDart) _dart.gameObject.SetActive(Regular.HasDart);
        }

        private void OnDestroy()
        {
            _bodies.Clear();
        }
    }
}
