using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The lamps of one object of the light show, in its own space (which is moved, never turned): what LightShowLamps draws a glow
    /// round. Switch it off and they are dark.
    /// </summary>
    public sealed class LightShowGlowSource : MonoBehaviour
    {
        private static readonly List<LightShowGlowSource> _all = new List<LightShowGlowSource>();

        /// <summary>Every one that is lit.</summary>
        public static IReadOnlyList<LightShowGlowSource> All => _all;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _all.Clear();
        }

        private ShowLamp[] _lamps = System.Array.Empty<ShowLamp>();

        public ShowLamp[] Lamps => _lamps;

        /// <summary>A ball round all of them: its middle, in this object's space, and how large it is with the furthest of them seen (m).</summary>
        public Vector3 Centre { get; private set; }
        public float Radius { get; private set; }

        internal static void Add(GameObject to, List<ShowLamp> lamps)
        {
            if (lamps.Count == 0) return;
            to.AddComponent<LightShowGlowSource>().Set(lamps);
        }

        private void Set(List<ShowLamp> lamps)
        {
            _lamps = lamps.ToArray();
            var box = new Bounds(At(0), Vector3.zero);
            for (int i = 1; i < _lamps.Length; i++) box.Encapsulate(At(i));
            Centre = box.center;
            Radius = box.extents.magnitude;
        }

        private Vector3 At(int i) => new Vector3(_lamps[i].At.X, _lamps[i].At.Y, _lamps[i].At.Z);

        private void OnEnable()
        {
            _all.Add(this);
        }

        private void OnDisable()
        {
            _all.Remove(this);
        }
    }
}
