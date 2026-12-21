using System.Collections.Generic;
using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// A box inside a building: the camera, the chase, the crashes and the weather ask Current what
    /// the rider is in. Zones register themselves while they are enabled; there are no trigger
    /// events, so an unloaded chunk or a relocated rider can never leave a stale one behind. The box
    /// is in the object's own space, so it turns and moves with it.
    /// </summary>
    public class IndoorZone : MonoBehaviour
    {
        /// <summary>What is overhead in this box.</summary>
        public IndoorKind Kind = IndoorKind.OpenAir;

        /// <summary>The box, in the object's own space (m).</summary>
        public Vector3 Center;
        public Vector3 Size = Vector3.one;

        /// <summary>The underside of the roof, in the object's own space (m). Means nothing in the open air.</summary>
        public float CeilingY;

        private static readonly List<IndoorZone> s_zones = new List<IndoorZone>();

        /// <summary>The zone the rider was in when Refresh last looked, or null.</summary>
        public static IndoorZone Current { get; private set; }

        /// <summary>The underside of the roof in world space.</summary>
        public float WorldCeilingY => transform.TransformPoint(new Vector3(Center.x, CeilingY, Center.z)).y;

        private void OnEnable()
        {
            if (!s_zones.Contains(this)) s_zones.Add(this);
        }

        private void OnDisable()
        {
            s_zones.Remove(this);
            if (Current == this) Current = null;
        }

        /// <summary>True when a world position is inside the box.</summary>
        public bool Contains(Vector3 world)
        {
            Vector3 local = transform.InverseTransformPoint(world) - Center;
            return Mathf.Abs(local.x) <= Size.x * 0.5f
                && Mathf.Abs(local.y) <= Size.y * 0.5f
                && Mathf.Abs(local.z) <= Size.z * 0.5f;
        }

        /// <summary>The strictest zone round a world position, or null.</summary>
        public static IndoorZone At(Vector3 world)
        {
            IndoorZone best = null;
            for (int i = 0; i < s_zones.Count; i++)
            {
                IndoorZone zone = s_zones[i];
                if (best != null && zone.Kind <= best.Kind) continue;
                if (zone.Contains(world)) best = zone;
            }
            return best;
        }

        /// <summary>Look again for the zone the rider is in. Once a frame, before the camera and the chase.</summary>
        public static void Refresh(Vector3 rider)
        {
            Current = At(rider);
        }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_zones.Clear();
            Current = null;
        }
    }
}
