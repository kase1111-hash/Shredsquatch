using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Makes fences solid: the box colliders of FenceBoxes under a root marked BounceFence, on the
    /// Obstacles layer and untagged, so a rider bounces off them (CrashHandler) while pickups, get-up
    /// spots and the other riders keep clear of them. Every fence that is to be solid goes through here:
    /// Span for one straight stretch, Build for boxes planned beforehand.
    /// </summary>
    public static class FenceSolids
    {
        /// <summary>The root's name.</summary>
        public const string RootName = "FenceSolids";

        private static int s_layer = -1;

        /// <summary>
        /// One straight stretch of fence under parent, in the parent's own frame: from and to stand on the
        /// snow, height is the fence's top over it (m). Draws nothing.
        /// </summary>
        public static GameObject Span(Transform parent, Vector3 from, Vector3 to, float height, FenceMaterial material)
        {
            var runs = new FenceRuns();
            runs.Add(new Vec3(from.x, from.y, from.z), new Vec3(to.x, to.y, to.z), height);
            var boxes = new List<FenceBox>();
            runs.Boxes(FenceBoxes.ThinHalf, boxes);
            return Build(parent, boxes, material);
        }

        /// <summary>The boxes as colliders under a new root in the parent's own frame; null when there are none.</summary>
        public static GameObject Build(Transform parent, List<FenceBox> boxes, FenceMaterial material)
        {
            if (boxes == null || boxes.Count == 0) return null;
            GameObject root = Root(parent, material);
            for (int i = 0; i < boxes.Count; i++) AddBox(root.transform, boxes[i]);
            return root;
        }

        /// <summary>An empty root for AddBox, for a caller that spreads the boxes over frames.</summary>
        public static GameObject Root(Transform parent, FenceMaterial material)
        {
            var root = new GameObject(RootName) { layer = Layer };
            root.transform.SetParent(parent, false);
            root.AddComponent<BounceFence>().Material = material;
            return root;
        }

        /// <summary>One box under a root made by Root, in the root's own frame.</summary>
        public static BoxCollider AddBox(Transform root, in FenceBox box)
        {
            var go = new GameObject("Fence") { layer = Layer };
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(box.Centre.X, box.Centre.Y, box.Centre.Z);
            go.transform.localRotation = Quaternion.LookRotation(new Vector3(box.Forward.X, box.Forward.Y, box.Forward.Z), Vector3.up);
            BoxCollider solid = go.AddComponent<BoxCollider>();
            solid.size = new Vector3(2f * box.Half.X, 2f * box.Half.Y, 2f * box.Half.Z);
            return solid;
        }

        // A project without the layer (a bare test scene) uses its number
        private static int Layer
        {
            get
            {
                if (s_layer < 0)
                {
                    int layer = LayerMask.NameToLayer("Obstacles");
                    s_layer = layer >= 0 ? layer : 10;
                }
                return s_layer;
            }
        }
    }
}
