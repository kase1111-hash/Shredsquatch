using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;

namespace Shredsquatch.Props
{
    /// <summary>
    /// A hedge of the light show, or one of the North Pole's toys: ride into it, or hit it with a snowball, and it bursts into snow and
    /// sparkles and its lights go out. It is soft: the rider goes on as if nothing had been there. The mesh is its own and goes with it.
    /// </summary>
    public sealed class LightShowHedge : PropBehaviour
    {
        private static readonly ArtColor[] Sparkles = { new ArtColor(1f, 0.16f, 0.12f), new ArtColor(1f, 0.75f, 0.2f), new ArtColor(0.2f, 0.9f, 0.35f), new ArtColor(0.3f, 0.6f, 1f) };

        private Mesh _mesh;
        private Collider _trigger;
        private Material _snow;
        private Material[] _sparkles;
        private float _high, _wide;
        private bool _gone;

        /// <summary>True once it has burst (for tests).</summary>
        public bool IsGone => _gone;

        /// <summary>
        /// Makes one out of its art and its lamps, both in its own space, whose origin is on the snow and whose axes are the world's. The object is
        /// turned as the item is. Null for nothing to show.
        /// </summary>
        internal static GameObject Build(LightShowItem item, ArtPart art, List<ShowLamp> lamps, Material material, Material template, int layer, bool shadows)
        {
            if (art.Vertices.Count == 0) return null;

            var root = new GameObject("LightShow" + item.Kind);
            var look = new GameObject("Look") { layer = layer };
            // The hit box is turned as the hedge is; what is drawn was built turned
            Quaternion turned = Quaternion.Euler(0f, (float)item.Yaw * Mathf.Rad2Deg, 0f);
            root.transform.localRotation = turned;
            look.transform.SetParent(root.transform, false);
            look.transform.localRotation = Quaternion.Inverse(turned);
            LightShowHedge hedge = root.AddComponent<LightShowHedge>();
            hedge._mesh = ArtMeshFactory.BuildMesh("LightShow_" + item.Kind, art);
            look.AddComponent<MeshFilter>().sharedMesh = hedge._mesh;
            MeshRenderer renderer = look.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (!shadows) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            LightShowGlowSource.Add(look, lamps);

            // Somewhat inside what is seen, so that it takes a hit and not a brush of the sleeve
            LightShowItem.Footprint(item.Kind, out float wide, out float deep, out float high);
            BoxCollider box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            hedge._high = high * item.Size;
            hedge._wide = Mathf.Min(wide, deep) * item.Size;
            box.center = new Vector3(0f, hedge._high * 0.45f, 0f);
            box.size = new Vector3(1.6f * wide * item.Size, hedge._high * 0.9f + 1f, 1.6f * deep * item.Size);
            hedge._trigger = box;
            hedge._snow = Bit(new ArtColor(0.95f, 0.97f, 1f), false, template);
            hedge._sparkles = new Material[Sparkles.Length];
            for (int i = 0; i < Sparkles.Length; i++) hedge._sparkles[i] = Bit(Sparkles[i], true, template);
            hedge.SetLook(look.transform);
            return root;
        }

        private static Material Bit(ArtColor color, bool shines, Material template)
        {
            return ArtMeshFactory.GetMaterial(new ArtPart { Color = color, Emission = shines ? color : ArtColor.Black, Smoothness = 0.2f }, template);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_gone || !CanReact || !IsRider(other, out Vector3 velocity)) return;
            Burst(PushDirection(velocity, other.transform.position), velocity.magnitude);
        }

        public override bool OnShot(ShotInfo shot)
        {
            if (_gone || !CanReact) return false;
            Burst(PushDirection(shot.Direction, shot.ShooterPosition), shot.Ammo == AmmoKind.Pellet ? 3f : 6f);
            return true;
        }

        private void Burst(Vector3 push, float speed)
        {
            _gone = true;
            if (_trigger != null) _trigger.enabled = false;

            Vector3 foot = transform.position;
            float floor = GroundY(foot), carry = Mathf.Clamp(speed, 0f, 25f) * 0.35f;
            Vector3 middle = foot + Vector3.up * (_high * 0.4f);
            PropDirector.Burst(middle, push * carry, _snow, 28, 5f + _wide, 0.42f, floor, 0.9f);
            for (int i = 0; i < _sparkles.Length; i++) PropDirector.Burst(middle + Vector3.up * (_high * 0.12f * i), push * carry, _sparkles[i], 9, 6.5f + _wide, 0.16f, floor, 0.6f);
            ToyAudio.PlayAt(ToyCue.SnowmanTopple, middle);
            ToyAudio.PlayAt(ToyCue.LightsOut, middle);

            // Its look and its lamps are one object. The mesh is never wanted again
            SetLook(null);
            Transform look = transform.Find("Look");
            if (look != null) Destroy(look.gameObject);
            DropMesh();
        }

        private void DropMesh()
        {
            if (_mesh != null) Destroy(_mesh);
            _mesh = null;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            DropMesh();
        }
    }
}
