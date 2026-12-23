using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Where the hurt are brought: a line of flags across the hill, and the patrol's hut beside it where there
    /// is no Alpine Lodge. The hut is solid, and its roof can be ridden. One set, moved from drop to drop.
    /// </summary>
    public sealed class RescueHut
    {
        /// <summary>Flags on the line, and the metres from one to the next.</summary>
        public const int Flags = 7;
        public const float FlagGap = 11f;

        private readonly Transform _hut;
        private readonly Transform[] _flags = new Transform[Flags];

        public RescueHut(Transform parent, Material template)
        {
            _hut = new GameObject("RescueHut").transform;
            _hut.SetParent(parent, false);

            // The walls are run into, from the foundation up to the eaves; the roof is ridden
            Solid("RescueHutWalls", new Vector3(0f, (RescueArt.HutWall - RescueArt.HutFoundation) * 0.5f, 0f),
                new Vector3(RescueArt.HutHalfX * 2f, RescueArt.HutWall + RescueArt.HutFoundation, RescueArt.HutHalfZ * 2f)).AddComponent<RidableTop>();

            var roofs = new List<CliffArt.RockCollider>(2);
            RescueArt.HutRoofs(roofs);
            for (int i = 0; i < roofs.Count; i++)
            {
                CliffArt.RockCollider roof = roofs[i];
                var deck = new GameObject("RescueHutRoof") { layer = ParkFeatureBuilder.GroundLayer };
                deck.transform.SetParent(_hut, false);
                deck.transform.localPosition = new Vector3(roof.Centre.X, roof.Centre.Y, roof.Centre.Z);
                deck.transform.localRotation = Quaternion.LookRotation(
                    new Vector3(roof.Forward.X, roof.Forward.Y, roof.Forward.Z), new Vector3(roof.Up.X, roof.Up.Y, roof.Up.Z));
                deck.AddComponent<BoxCollider>().size = new Vector3(roof.HalfSize.X * 2f, roof.HalfSize.Y * 2f, roof.HalfSize.Z * 2f);
                RoofDeck.Mark(deck, 0f);
            }
            ParkFeatureBuilder.DrawAsProp(ArtMeshFactory.AttachModel("Rescue/Hut", RescueArt.Hut, _hut, template), true);
            _hut.gameObject.SetActive(false);

            for (int i = 0; i < Flags; i++)
            {
                _flags[i] = new GameObject("RescueFlag").transform;
                _flags[i].SetParent(parent, false);
                ParkFeatureBuilder.DrawAsProp(ArtMeshFactory.AttachModel("Rescue/Flag", RescueArt.LineFlag, _flags[i], template), false);
                _flags[i].gameObject.SetActive(false);
            }
        }

        private GameObject Solid(string name, Vector3 centre, Vector3 size)
        {
            var solid = new GameObject(name) { layer = StructureBuilder.ObstaclesLayer, tag = "Rock" };
            solid.transform.SetParent(_hut, false);
            solid.transform.localPosition = centre;
            solid.AddComponent<BoxCollider>().size = size;
            return solid;
        }

        /// <summary>The hut stands on the mountain.</summary>
        public bool HutShown => _hut.gameObject.activeSelf;

        /// <summary>The middle of the hut's floor.</summary>
        public Vector3 Position => _hut.position;

        /// <summary>Stand the hut with its floor here, its front up the hill.</summary>
        public void PlaceHut(Vector3 floor)
        {
            _hut.position = floor;
            _hut.gameObject.SetActive(true);
        }

        /// <summary>Plant one of the line's flags.</summary>
        public void PlaceFlag(int i, Vector3 at)
        {
            _flags[i].position = at;
            _flags[i].gameObject.SetActive(true);
        }

        public bool AnyFlag
        {
            get
            {
                for (int i = 0; i < Flags; i++)
                {
                    if (_flags[i].gameObject.activeSelf) return true;
                }
                return false;
            }
        }

        public void Hide()
        {
            if (_hut.gameObject.activeSelf) _hut.gameObject.SetActive(false);
            for (int i = 0; i < Flags; i++)
            {
                if (_flags[i].gameObject.activeSelf) _flags[i].gameObject.SetActive(false);
            }
        }

        /// <summary>The world moved.</summary>
        public void Shift(Vector3 delta)
        {
            _hut.position += delta;
            for (int i = 0; i < Flags; i++) _flags[i].position += delta;
        }
    }
}
