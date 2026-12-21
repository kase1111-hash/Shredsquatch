using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Dresses a RiderBody in one of the outfits of RiderGearArt: colours and finishes every body
    /// slot, thickens baggy or fluffy limbs, hangs the gear models on the sockets, and switches
    /// what shows: head and torso pieces only cast shadows in first person, the toy rifle moves
    /// between the back and the hands, the snowball shows while one is held up. Wears the gold
    /// skis crossed on the back while the run holds them (ShowGoldSkis).
    /// </summary>
    /// <remarks>
    /// Meshes and materials come from ArtMeshFactory, which builds each once and shares it (by
    /// colour and finish) with every rider that wears it, so changing outfits creates nothing
    /// that needs destroying except the gear objects themselves.
    /// </remarks>
    public sealed class RiderOutfit
    {
        private readonly RiderBody _body;
        private readonly Material _template;
        private readonly List<GameObject> _gear = new List<GameObject>();
        private readonly List<Renderer> _headAndTorso = new List<Renderer>();
        private readonly List<GameObject> _stowed = new List<GameObject>();
        private readonly List<GameObject> _drawn = new List<GameObject>();
        private readonly List<GameObject> _snowball = new List<GameObject>();
        private readonly List<Renderer> _scratch = new List<Renderer>();
        private readonly List<Renderer> _goldSkiRenderers = new List<Renderer>();

        /// <summary>The name of the gold skis' root, under the torso socket.</summary>
        public const string GoldSkisName = "GoldSkis";

        private bool _worn;
        private RiderOutfitArt _art;
        private RiderLook _look;
        private ArtColor _plastic;
        private ArtColor _shade;
        private bool _firstPerson;
        private bool _showDrawn;
        private bool _showSnowball;
        private GameObject _goldSkis;
        private bool _wantGoldSkis;
        private bool _goldSkisFailed;

        /// <param name="template">A lit material in the build whose shader the outfit's materials copy (null: URP Lit).</param>
        /// <param name="firstPerson">Whether the camera starts at the rider's eyes.</param>
        public RiderOutfit(RiderBody body, Material template, bool firstPerson)
        {
            _body = body;
            _template = template;
            _firstPerson = firstPerson;
        }

        public RiderLook Look => _look;

        /// <summary>True when the outfit has a rifle to draw (the toy soldier).</summary>
        public bool HasRifle => _drawn.Count > 0;

        /// <summary>The look a saved skin choice is worn as.</summary>
        public static RiderLook LookOf(RiderSkinType skin)
        {
            return (RiderLook)(int)skin;
        }

        public static ArtColor ToArt(CosmeticColor color)
        {
            return new ArtColor(color.R, color.G, color.B);
        }

        /// <summary>
        /// Put on an outfit. Cheap when it is already worn; the toy soldier's colours count as part
        /// of its look, so a new colour rebuilds it. Returns true when anything changed.
        /// </summary>
        public bool Wear(RiderLook look, ArtColor plastic, ArtColor shade)
        {
            bool sameColour = look != RiderLook.ToySoldier || (Same(plastic, _plastic) && Same(shade, _shade));
            if (_worn && look == _look && sameColour) return false;

            RiderOutfitArt art = RiderGearArt.Outfit(look, plastic, shade);
            RemoveGear();

            // Every slot from the outfit's own finishes, the classic board included (its matte
            // dark blue is the colour the scene's board had)
            for (int i = 0; i < RiderGearArt.SlotCount; i++)
            {
                var slot = (RiderSlot)i;
                _body.SetMaterial(slot, MaterialFor(art.Surface(slot)));
                _body.SetGirth(slot, art.Girth(slot));
            }
            _body.SetBootsVisible(!art.ModelledBoots);
            _body.SetBoardVisible(!art.CoveredBoard);

            for (int i = 0; i < art.Gear.Count; i++)
            {
                RiderGear gear = art.Gear[i];
                Transform root = ArtMeshFactory.AttachModel(gear.Key, gear.Build, _body.Socket(gear.Socket), _template);
                _gear.Add(root.gameObject);

                if (RiderGearArt.HiddenInFirstPerson(gear.Socket))
                {
                    root.GetComponentsInChildren(true, _scratch);
                    _headAndTorso.AddRange(_scratch);
                }

                switch (gear.Show)
                {
                    case RiderGearShow.Stowed: _stowed.Add(root.gameObject); break;
                    case RiderGearShow.Drawn: _drawn.Add(root.gameObject); break;
                    case RiderGearShow.Snowball: _snowball.Add(root.gameObject); break;
                }
            }
            _scratch.Clear();

            _art = art;
            _look = look;
            _plastic = plastic;
            _shade = shade;
            _worn = true;

            // Skis still held go back on, laid over this outfit's back
            _goldSkisFailed = false;
            if (_wantGoldSkis) AttachGoldSkis();

            ApplyView();
            ApplyGearState();
            return true;
        }

        /// <summary>
        /// Wear the gold skis crossed on the back (true) or take them off (false). The wish outlasts
        /// a change of outfit: the next outfit put on wears them too, laid over its own back gear.
        /// Torso gear, so in first person they only cast their shadow. Cheap when unchanged; with
        /// no outfit worn yet the wish is kept for the first one.
        /// </summary>
        public void ShowGoldSkis(bool show)
        {
            _wantGoldSkis = show;
            if (show)
            {
                if (_goldSkis != null) return;
                AttachGoldSkis();
                ApplyView();
            }
            else
            {
                DetachGoldSkis();
            }
        }

        /// <summary>True while the gold skis are on the rider's back.</summary>
        public bool GoldSkisShown => _goldSkis != null;

        /// <summary>
        /// First person hides the head, the torso and everything worn on them from the camera
        /// (they still cast shadows); the chase view shows them.
        /// </summary>
        public void SetFirstPerson(bool firstPerson)
        {
            if (_firstPerson == firstPerson) return;
            _firstPerson = firstPerson;
            ApplyView();
        }

        /// <summary>Rifle in the hands (else on the back), and the held snowball. Cheap when unchanged.</summary>
        public void SetGearState(bool drawn, bool snowball)
        {
            if (drawn == _showDrawn && snowball == _showSnowball) return;
            _showDrawn = drawn;
            _showSnowball = snowball;
            ApplyGearState();
        }

        /// <summary>
        /// Where the rifle's muzzle is (or comes up to: a shot from the hip draws the rifle as it
        /// fires), in the world. False for an outfit with no rifle.
        /// </summary>
        public bool TryGetMuzzle(out Vector3 muzzle)
        {
            muzzle = Vector3.zero;
            if (_drawn.Count == 0) return false;

            Transform weapon = _body.Socket(RiderSocket.Weapon);
            if (weapon == null) return false;
            Vec3 local = RiderGearArt.Muzzle;
            muzzle = weapon.TransformPoint(new Vector3(local.X, local.Y, local.Z));
            return true;
        }

        /// <summary>Take the gear off (the body keeps its last colours).</summary>
        public void RemoveGear()
        {
            for (int i = 0; i < _gear.Count; i++)
            {
                GameObject gear = _gear[i];
                if (gear == null) continue;

                // Destroy waits for the end of the frame: hide it now so old and new never show together
                gear.SetActive(false);
                Object.Destroy(gear);
            }
            _gear.Clear();
            _headAndTorso.Clear();
            _stowed.Clear();
            _drawn.Clear();
            _snowball.Clear();
            DetachGoldSkis();
            _worn = false;
        }

        // Under the torso socket as RiderRig/Socket_Torso/GoldSkis, with the parts "Gold" and
        // "Binding" under it. An error only loses the look: the run keeps the skis' speed and tag.
        private void AttachGoldSkis()
        {
            if (_goldSkis != null || !_worn || _art == null || _goldSkisFailed) return;

            RiderOutfitArt art = _art;
            try
            {
                Transform root = ArtMeshFactory.AttachModel(RiderGearArt.GoldSkisKey(_look),
                    () => RiderGearArt.GoldSkis(art), _body.Socket(RiderSocket.Torso), _template);
                root.name = GoldSkisName;
                _goldSkis = root.gameObject;
                root.GetComponentsInChildren(true, _goldSkiRenderers);
            }
            catch (System.Exception ex)
            {
                _goldSkisFailed = true;
                _goldSkiRenderers.Clear();
                Debug.LogWarning("[RiderOutfit] Could not build the gold skis for " + _look + ": " + ex.Message);
            }
        }

        private void DetachGoldSkis()
        {
            _goldSkiRenderers.Clear();
            if (_goldSkis == null) return;

            // Destroy waits for the end of the frame: hide them now
            _goldSkis.SetActive(false);
            Object.Destroy(_goldSkis);
            _goldSkis = null;
        }

        private void ApplyView()
        {
            _body.SetTorsoAndHeadShadowOnly(_firstPerson);
            ShadowCastingMode mode = _firstPerson ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            for (int i = 0; i < _headAndTorso.Count; i++)
            {
                if (_headAndTorso[i] != null) _headAndTorso[i].shadowCastingMode = mode;
            }
            for (int i = 0; i < _goldSkiRenderers.Count; i++)
            {
                if (_goldSkiRenderers[i] != null) _goldSkiRenderers[i].shadowCastingMode = mode;
            }
        }

        private void ApplyGearState()
        {
            SetActive(_stowed, !_showDrawn);
            SetActive(_drawn, _showDrawn);
            SetActive(_snowball, _showSnowball);
        }

        private Material MaterialFor(RiderSurface surface)
        {
            var part = new ArtPart
            {
                Name = "Rider",
                Color = surface.Color,
                Emission = surface.Emission,
                Smoothness = surface.Smoothness,
                Metallic = surface.Metallic
            };
            return ArtMeshFactory.GetMaterial(part, _template);
        }

        private static void SetActive(List<GameObject> objects, bool active)
        {
            for (int i = 0; i < objects.Count; i++)
            {
                if (objects[i] != null && objects[i].activeSelf != active) objects[i].SetActive(active);
            }
        }

        private static bool Same(ArtColor a, ArtColor b)
        {
            return Mathf.Abs(a.R - b.R) < 0.0005f && Mathf.Abs(a.G - b.G) < 0.0005f && Mathf.Abs(a.B - b.B) < 0.0005f;
        }
    }
}
