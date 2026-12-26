using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The grey dot on a tunnel's wall (SnowTunnelDot): looks out for the rider's touch, and then lights the name further on, which
    /// stays lit for as long as its chunk is there. Goes with the chunk, and so is dark again on the next run.
    /// </summary>
    public class SnowTunnelDotSpot : MonoBehaviour
    {
        public const string DotName = "SnowTunnelDot", NameName = "SnowTunnelName";

        // Looked for by nobody further off than this
        private const float Near = 60f, Body = 0.8f, ShowsWithin = 1.2f;

        private Func<Transform> _rider;
        private Material _template, _glow;
        private Mesh _dotMesh, _nameMesh;
        private Vector3 _nameAt, _last;
        private bool _hasLast;
        private float _litFor;

        public bool Lit { get; private set; }

        /// <summary>Where the name hangs, from the dot.</summary>
        public Vector3 NameAt => _nameAt;

        /// <summary>The dot on a chunk. nameAt: the snow under the name, from the dot. rider: whoever may touch it, or null for nobody now.</summary>
        public static SnowTunnelDotSpot Build(Vector3 nameAt, Func<Transform> rider, Material template)
        {
            var root = new GameObject(DotName);
            var spot = root.AddComponent<SnowTunnelDotSpot>();
            spot._nameAt = nameAt;
            spot._rider = rider;
            spot._template = template;
            ArtPart grey = SnowTunnelNameArt.Dot().Parts[0];
            spot._dotMesh = ArtMeshFactory.BuildMesh(DotName, grey);
            root.AddComponent<MeshFilter>().sharedMesh = spot._dotMesh;
            var look = root.AddComponent<MeshRenderer>();
            look.sharedMaterial = ArtMeshFactory.GetMaterial(grey, template);
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return spot;
        }

        private void Update()
        {
            if (Lit)
            {
                _litFor += Time.deltaTime;
                Shine();
                return;
            }

            Transform rider = _rider?.Invoke();
            if (rider == null)
            {
                _hasLast = false;
                return;
            }

            // From the dot, so that a move of the world in between changes nothing
            Vector3 now = rider.position + Vector3.up * Body - transform.position;
            bool near = now.sqrMagnitude < Near * Near;
            if (near && _hasLast && SnowTunnelDot.Touches(_last.x, _last.y, _last.z, now.x, now.y, now.z, 0f, 0f, 0f)) Light();
            _last = now;
            _hasLast = near;
        }

        /// <summary>Touched: the name comes on. Once is enough.</summary>
        public void Light()
        {
            if (Lit) return;
            Lit = true;
            ArtPart letters = SnowTunnelNameArt.Name().Parts[0];
            _nameMesh = ArtMeshFactory.BuildMesh(NameName, letters);
            _glow = ProceduralRig.CreateMaterial(_template, new Color(0.1f, 0.1f, 0.1f));
            _glow.name = NameName;
            if (_glow.HasProperty("_Metallic")) _glow.SetFloat("_Metallic", 0f);

            var name = new GameObject(NameName) { layer = gameObject.layer };
            name.transform.SetParent(transform, false);
            name.transform.localPosition = _nameAt;
            name.AddComponent<MeshFilter>().sharedMesh = _nameMesh;
            var look = name.AddComponent<MeshRenderer>();
            look.sharedMaterial = _glow;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Shine();
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.SecretJingle, 0.7f);
        }

        private void Shine()
        {
            ArtColor glow = SnowTunnelNameArt.Glow(_litFor).Scaled(Mathf.Clamp01(_litFor / ShowsWithin));
            ProceduralRig.SetEmission(_glow, new Color(glow.R, glow.G, glow.B));
        }

        private void OnDestroy()
        {
            if (_dotMesh != null) Destroy(_dotMesh);
            if (_nameMesh != null) Destroy(_nameMesh);
            if (_glow != null) Destroy(_glow);
        }
    }
}
