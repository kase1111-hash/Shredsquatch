using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The snow bike as it stands in the scene: SnowBikeArt's frame under the rider's rig, and its front
    /// end on the steering axis, in GearLook's materials. BikePoseSolver says where it is. Built the first
    /// time it is shown, so whoever rides the board pays nothing for it; the meshes are shared.
    /// </summary>
    public sealed class BikeRig
    {
        public const string Name = "SnowBike";

        private static readonly Vector3 HeadPoint = new Vector3(0f, SnowBikeArt.HeadY, SnowBikeArt.HeadZ);
        private static readonly Vector3 SteerAxis = Quaternion.Euler(-SnowBikeArt.SteerRake, 0f, 0f) * Vector3.up;

        private readonly Transform _parent;
        private readonly Material _template;
        private Transform _frame;
        private Transform _front;

        public BikeRig(Transform rig, Material template)
        {
            _parent = rig;
            _template = template;
        }

        /// <summary>The bike's root, bike space; null until it has been shown.</summary>
        public Transform Frame => _frame;

        /// <summary>What the bars turn; null until the bike has been shown.</summary>
        public Transform Front => _front;

        public bool Shown => _frame != null && _frame.gameObject.activeSelf;

        /// <summary>Show the bike, building it the first time, or put it away. Throws if it cannot be built.</summary>
        public void Show(bool show)
        {
            if (show && _frame == null) Build();
            if (_frame != null && _frame.gameObject.activeSelf != show) _frame.gameObject.SetActive(show);
        }

        public void Place(in BikePlace place)
        {
            if (_frame == null) return;
            _frame.localPosition = place.Position;
            _frame.localRotation = place.Rotation;
            _front.localRotation = Quaternion.AngleAxis(place.Steer, SteerAxis);
        }

        private void Build()
        {
            Transform frame = NewChild(Name, _parent);
            try
            {
                Transform front = NewChild("Front", frame);
                front.localPosition = HeadPoint;
                Dress(ArtMeshFactory.AttachModel("Gear/Bike/Frame", SnowBikeArt.BuildFrame, frame, _template));
                Dress(ArtMeshFactory.AttachModel("Gear/Bike/Front", SnowBikeArt.BuildFront, front, _template));
                _front = front;
                _frame = frame;
            }
            catch (System.Exception)
            {
                if (Application.isPlaying) Object.Destroy(frame.gameObject);
                else Object.DestroyImmediate(frame.gameObject);
                throw;
            }
        }

        private static void Dress(Transform model)
        {
            var parts = new List<Renderer>();
            model.GetComponentsInChildren(true, parts);
            for (int i = 0; i < parts.Count; i++)
            {
                if (!GearLook.TryGetSurface(parts[i].name, out GearSurface surface)) continue;
                parts[i].sharedMaterial = GearLook.For(surface);
                // The frame, the seat and the skis make the shadow; the metal is too thin to be missed in it
                if (surface == GearSurface.Metal) parts[i].shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static Transform NewChild(string name, Transform parent)
        {
            var child = new GameObject(name);
            child.layer = parent.gameObject.layer;
            child.transform.SetParent(parent, false);
            return child.transform;
        }
    }
}
