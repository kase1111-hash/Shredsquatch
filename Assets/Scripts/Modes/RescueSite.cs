using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>What marks a hurt skier in the snow: a pair of skis crossed uphill of them and a flare burning beside it (RescueSmoke draws its smoke).</summary>
    public sealed class RescueSite
    {
        /// <summary>From the sled (m): the skis stand uphill, the flare beside them.</summary>
        public const float SkisUphill = 2.9f, FlareUphill = 2.4f, FlareAside = 1.5f;

        /// <summary>From the sled to the patroller, across the hill and on the far side from the rider (m).</summary>
        public const float PatrollerAside = 1.55f;

        private readonly Transform _skis;
        private readonly Transform _flare;

        public Transform Root { get; }

        public RescueSite(Transform parent, Material template)
        {
            Root = new GameObject("RescueSite").transform;
            Root.SetParent(parent, false);
            _skis = Prop("CrossedSkis", "Rescue/Skis", RescueArt.CrossedSkis, template);
            _flare = Prop("Flare", "Rescue/Flare", RescueArt.Flare, template);
            SetVisible(false);
        }

        private Transform Prop(string name, string key, System.Func<ArtModel> build, Material template)
        {
            Transform prop = new GameObject(name).transform;
            prop.SetParent(Root, false);
            ParkFeatureBuilder.DrawAsProp(ArtMeshFactory.AttachModel(key, build, prop, template), true);
            return prop;
        }

        public bool IsVisible => Root.gameObject.activeSelf;

        /// <summary>Where the flare burns.</summary>
        public Vector3 FlareTip => _flare.position + Vector3.up * RescueArt.FlareHeight;

        /// <summary>Plant both in the snow, each at its own place on it.</summary>
        public void Place(Vector3 skis, Vector3 flare)
        {
            Root.position = Vector3.zero;
            _skis.position = skis;
            _flare.position = flare;
            SetVisible(true);
        }

        public void SetVisible(bool visible)
        {
            if (Root.gameObject.activeSelf != visible) Root.gameObject.SetActive(visible);
        }

        /// <summary>The world moved.</summary>
        public void Shift(Vector3 delta)
        {
            Root.position += delta;
        }
    }
}
