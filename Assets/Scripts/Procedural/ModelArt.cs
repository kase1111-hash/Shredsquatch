using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Procedural
{
    /// <summary>
    /// Dresses a prefab. The prefabs are built from Unity's primitives (a capsule on a cylinder
    /// for a pine); this swaps those stand-ins for the model the Art kit builds for the kind,
    /// picking a variant from where the object stands. Colliders, tags and scripts are left
    /// alone: only what is drawn changes. If the model cannot be built the stand-ins stay.
    /// </summary>
    public class ModelArt : MonoBehaviour
    {
        [SerializeField] private ArtKind _kind;

        private static bool _warned;
        private Transform _art;
        private int _variant = -1;

        public ArtKind Kind => _kind;

        /// <summary>Which variant of its kind it wears: from where it stands on the course, and kept from then on.</summary>
        public int Variant => _variant >= 0 ? _variant : VariantHere();

        private int VariantHere()
        {
            Vector3 position = transform.position;
            return ArtLibrary.VariantAt(_kind, position.x, (float)CourseOrigin.CourseZ(position.z));
        }

        // Start, not Awake: spawners position an object after instantiating it, and the variant
        // depends on where it ends up
        private void Start()
        {
            if (_art != null) return;

            try
            {
                MeshRenderer[] standIns = GetComponentsInChildren<MeshRenderer>(true);

                Material template = null;
                for (int i = 0; i < standIns.Length && template == null; i++)
                {
                    template = standIns[i].sharedMaterial;
                }

                _variant = VariantHere();
                _art = ArtMeshFactory.Attach(_kind, _variant, transform, template);

                for (int i = 0; i < standIns.Length; i++)
                {
                    standIns[i].enabled = false;
                }
            }
            catch (System.Exception ex)
            {
                // Once: there can be hundreds of these on the slope
                if (!_warned) Debug.LogWarning("[ModelArt] Could not build the " + _kind + " model, keeping the stand-in: " + ex.Message);
                _warned = true;
            }
        }
    }
}
