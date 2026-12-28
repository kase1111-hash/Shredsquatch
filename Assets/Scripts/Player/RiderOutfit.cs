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
    /// between the back and the hands, a cane is in the right hand until that is wanted, the snowball
    /// shows while one is held up. Wears the gold
    /// skis crossed on the back while the run holds them (ShowGoldSkis). Every look but the toy
    /// soldier, who is moulded in one piece with his boots and base, rides the player's own gear
    /// (GearSettings, in GearLook's materials): the board, the bindings, the boots, and the hat, the
    /// goggles, the gloves and the hair where the outfit lets go of its own; there his skin has the tone the
    /// player picked too. The Classic outfit wears the player's jacket and pants as well.
    /// On the snow bike (Ride) the board and its bindings stay at home: every look, the toy soldier
    /// without his base, has a little ski under each boot instead. The bike itself is BikeRig's.
    /// Behind a dog team he stands in his boots alone, and leaves the golden skis off: the sled is PlayerDogSled's.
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
        private readonly List<GameObject> _inHand = new List<GameObject>();
        private readonly List<GameObject> _slung = new List<GameObject>();
        // The right hand's glove, and what the outfit has on that hand: open, and closed round what is held
        private readonly List<GameObject> _openHand = new List<GameObject>();
        private readonly List<GameObject> _closedHand = new List<GameObject>();
        private readonly List<Renderer> _scratch = new List<Renderer>();
        private readonly List<Renderer> _goldSkiRenderers = new List<Renderer>();

        /// <summary>The name of the gold skis' root, under the torso socket.</summary>
        public const string GoldSkisName = "GoldSkis";

        // What was slung on the back is taken in hand again once the hand has been free this long (s), so
        // that it does not come and go between two throws
        private const float TakeInHand = 0.3f;

        private bool _worn;
        private RiderOutfitArt _art;
        private RiderLook _look;
        private ArtColor _plastic;
        private ArtColor _shade;
        private bool _firstPerson;
        private bool _showDrawn;
        private bool _showSnowball;
        private bool _handFree = true;
        private float _freeFor = TakeInHand;
        private RiderCape _cape;
        private bool _capeFailed;
        private bool _showBanana;               // it is a banana that is held (SecretCode)
        private GameObject _banana;             // made the first time one is
        private bool _handClosed, _closedHandMade;
        private bool _handStaysOpen;            // a closed one could not be made
        private GameObject _goldSkis;
        private bool _wantGoldSkis;
        private bool _goldSkisFailed;
        private HatStyle _hat;                  // the player's hat that is on; OutfitsOwn: none
        private HatBounce _bounce;
        private RiderExtras _extras;            // the player's goggles, gloves and hair that are on
        private HairSwing _swing;
        private bool _playerGearFailed;
        private bool _hatFailed;
        private bool _gogglesFailed, _glovesFailed, _hairFailed;
        private RideKind _ride;                 // what this outfit was put on to ride
        private RiderClothes _clothes;          // the player's jacket and pants, as this outfit has them on
        private static bool _clothesFailed;     // for the preview as for the rider: they share the materials

        /// <param name="template">A lit material in the build whose shader the outfit's materials copy (null: URP Lit).</param>
        /// <param name="firstPerson">Whether the camera starts at the rider's eyes.</param>
        public RiderOutfit(RiderBody body, Material template, bool firstPerson)
        {
            _body = body;
            _template = template;
            _firstPerson = firstPerson;
        }

        public RiderLook Look => _look;

        /// <summary>What to dress for, from the next Wear on.</summary>
        public RideKind Ride { get; set; }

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
            if (_worn && look == _look && sameColour && Ride == _ride && !HatChanged && !ClothesChanged && !ExtrasChanged) return false;

            RiderOutfitArt art = RiderGearArt.Outfit(look, plastic, shade, ChosenClothes);
            RemoveGear();
            if (!WearGarments(art))
            {
                art = RiderGearArt.Outfit(look, plastic, shade);
                WearGarments(art);
            }

            // Every slot from the outfit's own finishes, the classic board included (its matte
            // dark blue is the colour the scene's board had)
            for (int i = 0; i < RiderGearArt.SlotCount; i++)
            {
                var slot = (RiderSlot)i;
                _body.SetMaterial(slot, MaterialFor(art, slot));
                _body.SetGirth(slot, art.Girth(slot));
            }

            // The player's gear takes the place of the boots and of whatever the outfit has on its own
            // board; his hat, goggles, gloves and hair that of the outfit's. If one cannot be built the
            // outfit's own stays.
            bool bike = Ride == RideKind.SnowBike, noBoard = Ride != RideKind.Snowboard;
            bool playerGear = !art.CoveredBoard && WearPlayerGear(art, noBoard);
            _hat = WearHat(art.HatWorn(GearSettings.Hat));
            _extras = WearExtras(art.ExtrasWorn(ChosenExtras));
            _body.SetHandsVisible(_extras.Gloves == GloveStyle.OutfitsOwn);
            _body.SetBootsVisible(!playerGear && !art.ModelledBoots);
            _body.SetBoardVisible(!playerGear && !art.CoveredBoard && !noBoard);
            if (bike) WearFootSkis();

            for (int i = 0; i < art.Gear.Count; i++)
            {
                RiderGear gear = art.Gear[i];
                if (playerGear && (gear.Socket == RiderSocket.Board || gear.Socket == RiderSocket.FootLeft || gear.Socket == RiderSocket.FootRight)) continue;
                if (noBoard && gear.Socket == RiderSocket.Board) continue;
                if (_hat != HatStyle.OutfitsOwn && gear.Layer == RiderLayer.Hat) continue;
                if (_extras.Replaces(gear.Layer)) continue;

                Transform root = ArtMeshFactory.AttachModel(gear.Key, gear.Build, _body.Socket(gear.Socket), _template);
                AddGear(root, gear.Socket);
                if (gear.Layer == RiderLayer.Clothes) WearSurfaces();
                if (gear.Layer == RiderLayer.Face && art.TakesSkin) WearSkin();
                if (playerGear && !gear.Fitted && (gear.Socket == RiderSocket.ShinLeft || gear.Socket == RiderSocket.ShinRight))
                {
                    // Down the shin is +Y
                    root.localPosition = new Vector3(0f, -BootArt.CuffLift, 0f);
                    root.localScale = new Vector3(BootArt.CuffWiden, 1f, BootArt.CuffWiden);
                }

                if (ClosesWithTheHand(gear)) _openHand.Add(root.gameObject);
                switch (gear.Show)
                {
                    case RiderGearShow.Stowed: _stowed.Add(root.gameObject); break;
                    case RiderGearShow.Drawn: _drawn.Add(root.gameObject); break;
                    case RiderGearShow.Snowball: _snowball.Add(root.gameObject); break;
                    case RiderGearShow.InHand: _inHand.Add(root.gameObject); break;
                    case RiderGearShow.Slung: _slung.Add(root.gameObject); break;
                }
            }
            if (art.HasCape) WearCape(bike);

            _art = art;
            if (_swing != null) _swing.OverTheBack(art, _wantGoldSkis);
            _clothes = art.Clothes;
            _look = look;
            _ride = Ride;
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

        #region The player's gear

        /// <summary>
        /// True when the hat now chosen is not the one that is on. Nothing else in GearSettings needs
        /// dressing again: a colour or a design changes the materials the gear already wears.
        /// </summary>
        public bool HatChanged => _worn && _art != null && !_hatFailed && _art.HatWorn(GearSettings.Hat) != _hat;

        /// <summary>
        /// The same of the jacket and the pants, by their cut. The outfits that are costumes take neither, so
        /// that to them nothing has changed.
        /// </summary>
        public bool ClothesChanged => _worn && _art != null && _art.TakesClothes && !ChosenClothes.Equals(_clothes);

        /// <summary>The same of the goggles, the gloves and the hair.</summary>
        public bool ExtrasChanged => _worn && _art != null && !_art.ExtrasWorn(ChosenExtras).Equals(_extras);

        /// <summary>Whether what is chosen now is another thing to put on than what is worn.</summary>
        public bool GearChanged => HatChanged || ClothesChanged || ExtrasChanged;

        // What could not be built once is not asked for again
        private RiderExtras ChosenExtras => new RiderExtras(
            _gogglesFailed ? GoggleStyle.OutfitsOwn : GearSettings.Goggles,
            _glovesFailed ? GloveStyle.OutfitsOwn : GearSettings.Gloves,
            _hairFailed ? HairStyle.OutfitsOwn : GearSettings.Hair);

        private static RiderClothes ChosenClothes => _clothesFailed ? default : new RiderClothes(GearSettings.Jacket, GearSettings.Pants);

        // With domain reload off in the editor, statics outlive the play they belong to
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _clothesFailed = false;
        }

        // The jacket and the pants in place of the body's own pieces, or those again. False when they cannot
        // be made: then the Classic ones have to do, which are nothing but the body
        private bool WearGarments(RiderOutfitArt art)
        {
            try
            {
                for (int i = 0; i < RiderGearArt.SocketCount; i++) _body.SetGarment((RiderSocket)i, art.Garment((RiderSocket)i));
                // Its model is made with the rest of the gear; made once here, it cannot fail there
                if (!art.Clothes.Equals(default)) ClothesArt.Seat(art.Clothes);
                return true;
            }
            catch (System.Exception ex)
            {
                if (!_clothesFailed) Debug.LogWarning("[RiderOutfit] Could not make the clothes " + art.Clothes + "; wearing the Classic ones: " + ex.Message);
                _clothesFailed = true;
                GearLook.WearPlainClothes();
                return false;
            }
        }

        /// <summary>
        /// Swing what hangs loose, the hat's pom-pom and braids, the hair and a cape, and take a cane in hand again:
        /// once a frame, when the body is where it will be drawn.
        /// </summary>
        public void StepHat(float dt)
        {
            if (_bounce != null) _bounce.Step(_body.Socket(RiderSocket.Head), dt);
            if (_swing != null) _swing.Step(_body.Socket(RiderSocket.Head), _body.Socket(RiderSocket.Torso), dt);
            if (_cape != null) _cape.Step(dt);
            if (!_handFree || _freeFor >= TakeInHand) return;
            _freeFor += dt;
            if (_freeFor >= TakeInHand) ApplyGearState();
        }

        /// <summary>Whether the hat that is worn would blow off (RiderPoseInput.HoldsHat).</summary>
        public bool HoldsHat => _worn && _art != null && _art.HoldsHat;

        /// <summary>How fast a rider who stands still is meant to be going, for a cape (the world's directions, m/s).</summary>
        public Vector3 Wind
        {
            set { if (_cape != null) _cape.Wind = value; }
        }

        /// <summary>Degrees the snow falls away ahead of the rider's feet, for a cape to stay out of it.</summary>
        public float SnowPitch
        {
            set { if (_cape != null) _cape.SnowPitch = value; }
        }

        // It hangs from the torso like its other gear, and comes off with it
        private void WearCape(bool bike)
        {
            if (_capeFailed) return;
            try
            {
                _cape = new RiderCape(_body, _template) { Seated = bike };
                AddGear(_cape.Root, RiderSocket.Torso);
            }
            catch (System.Exception ex)
            {
                _capeFailed = true;
                _cape = null;
                Debug.LogWarning("[RiderOutfit] Could not make the cape; riding without: " + ex.Message);
            }
        }

        /// <summary>Knock the pom-pom and the hair, in metres a second.</summary>
        public void KickHat(float speed)
        {
            if (_bounce != null) _bounce.Kick(speed);
            if (_swing != null) _swing.Kick(speed);
        }

        /// <summary>The rider has been put somewhere else: what hangs from his head or shoulders hangs still.</summary>
        public void ResetHat()
        {
            if (_bounce != null) _bounce.Reset();
            if (_swing != null) _swing.Reset();
            if (_cape != null) _cape.Reset();
            if (!_handFree || _freeFor >= TakeInHand) return;
            _freeFor = TakeInHand;
            ApplyGearState();
        }

        // The board, the bindings, the boots that never leave them, and the boots' shafts on the shins.
        // On the bike and the sled only the boots, one on each foot. False, with nothing of it left on, when it cannot
        // be built: he then rides the plain block.
        private bool WearPlayerGear(RiderOutfitArt art, bool noBoard)
        {
            if (_playerGearFailed) return false;

            int from = _gear.Count;
            try
            {
                ArtColor boots = art.BootColor;
                GearLook.SetOutfitBoots(new Color(boots.R, boots.G, boots.B));

                float girth = art.Girth(RiderSlot.Shin);
                string shaft = "Gear/BootShaft/" + girth.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
                if (noBoard)
                {
                    AttachPlayerGear("Gear/BootLeft", () => BootArt.Build(true), RiderSocket.FootLeft);
                    AttachPlayerGear("Gear/BootRight", () => BootArt.Build(false), RiderSocket.FootRight);
                }
                else
                {
                    AttachPlayerGear("Gear/Board", BoardArt.Build, RiderSocket.Board);
                    AttachPlayerGear("Gear/Bindings", BindingArt.Build, RiderSocket.Board);
                    AttachPlayerGear("Gear/Boots", BootArt.BuildPair, RiderSocket.Board);
                }
                AttachPlayerGear(shaft, () => BootArt.BuildShaft(girth), RiderSocket.ShinLeft);
                AttachPlayerGear(shaft, () => BootArt.BuildShaft(girth), RiderSocket.ShinRight);
                return true;
            }
            catch (System.Exception ex)
            {
                _playerGearFailed = true;
                TakeOff(from);
                Debug.LogWarning("[RiderOutfit] Could not build the board and boots; riding the plain ones: " + ex.Message);
                return false;
            }
        }

        // The little skis go under any boots, the toy soldier's own as well. Without them the bike rides on
        private void WearFootSkis()
        {
            int from = _gear.Count;
            try
            {
                AttachPlayerGear("Gear/Bike/FootSki", SnowBikeArt.BuildFootSki, RiderSocket.FootLeft);
                AttachPlayerGear("Gear/Bike/FootSki", SnowBikeArt.BuildFootSki, RiderSocket.FootRight);
            }
            catch (System.Exception ex)
            {
                TakeOff(from);
                Debug.LogWarning("[RiderOutfit] Could not build the skis under the boots; riding the bike without: " + ex.Message);
            }
        }

        // Puts the hat on and says which is on now
        private HatStyle WearHat(HatStyle style)
        {
            if (style == HatStyle.OutfitsOwn || _hatFailed) return HatStyle.OutfitsOwn;

            int from = _gear.Count;
            try
            {
                AttachPlayerGear("Gear/Hat/" + style, () => HatArt.Build(style), RiderSocket.Head);
                Transform pom = AttachSwinging("Gear/HatPom/" + style, HatArt.Pom(style), HatArt.PomAnchor(style));
                Transform ties = AttachSwinging("Gear/HatTies/" + style, HatArt.Ties(style), HatArt.TiesAnchor(style));
                if (pom != null || ties != null) _bounce = new HatBounce(pom, ties);
                return style;
            }
            catch (System.Exception ex)
            {
                _hatFailed = true;
                TakeOff(from);
                Debug.LogWarning("[RiderOutfit] Could not build the hat " + style + "; wearing the outfit's own: " + ex.Message);
                return HatStyle.OutfitsOwn;
            }
        }

        // Puts on the goggles, the gloves and the hair, and says which are on now: each fails by itself
        private RiderExtras WearExtras(RiderExtras chosen)
        {
            return new RiderExtras(WearGoggles(chosen.Goggles), WearGloves(chosen.Gloves), WearHair(chosen.Hair));
        }

        private GoggleStyle WearGoggles(GoggleStyle style)
        {
            // None is worn too: it is what takes the outfit's own off
            if (style == GoggleStyle.OutfitsOwn || style == GoggleStyle.None) return style;

            int from = _gear.Count;
            try
            {
                AttachExtra("Gear/Goggles/" + style, GoggleArt.Build(style), _body.Socket(RiderSocket.Head), RiderSocket.Head);
                return style;
            }
            catch (System.Exception ex)
            {
                _gogglesFailed = true;
                TakeOff(from);
                Debug.LogWarning("[RiderOutfit] Could not build the goggles " + style + "; wearing the outfit's own: " + ex.Message);
                return GoggleStyle.OutfitsOwn;
            }
        }

        private GloveStyle WearGloves(GloveStyle style)
        {
            if (style == GloveStyle.OutfitsOwn) return style;

            int from = _gear.Count;
            try
            {
                AttachExtra("Gear/GloveLeft/" + style, GloveArt.Build(style, true), _body.Socket(RiderSocket.HandLeft), RiderSocket.HandLeft);
                AttachExtra("Gear/GloveRight/" + style, GloveArt.Build(style, false), _body.Socket(RiderSocket.HandRight), RiderSocket.HandRight);
                _openHand.Add(_gear[_gear.Count - 1]);
                return style;
            }
            catch (System.Exception ex)
            {
                _glovesFailed = true;
                TakeOff(from);
                Debug.LogWarning("[RiderOutfit] Could not build the gloves " + style + "; wearing the outfit's own: " + ex.Message);
                return GloveStyle.OutfitsOwn;
            }
        }

        private HairStyle WearHair(HairStyle style)
        {
            if (style == HairStyle.OutfitsOwn) return style;

            int from = _gear.Count;
            try
            {
                Transform head = _body.Socket(RiderSocket.Head);
                AttachExtra("Gear/Hair/" + style, HairArt.Build(style), head, RiderSocket.Head);

                IReadOnlyList<HairStrand> strands = HairArt.Strands(style, _hat);
                var hung = new Transform[strands.Count];
                for (int i = 0; i < hung.Length; i++)
                {
                    HairStrand strand = strands[i];
                    Transform root = AttachExtra("Gear/Hair/" + style + "/" + i, strand.Model, strand.Parent < 0 ? head : hung[strand.Parent], RiderSocket.Head);
                    root.name = strand.Name;
                    root.localPosition = new Vector3(strand.Anchor.X, strand.Anchor.Y, strand.Anchor.Z);
                    hung[i] = root;
                }
                if (hung.Length > 0) _swing = new HairSwing(hung, strands);
                return style;
            }
            catch (System.Exception ex)
            {
                _hairFailed = true;
                _swing = null;
                TakeOff(from);
                Debug.LogWarning("[RiderOutfit] Could not build the hair " + style + "; wearing the outfit's own: " + ex.Message);
                return HairStyle.OutfitsOwn;
            }
        }

        // One of those models under parent, which is the socket itself or a strand that hangs from it. Its
        // materials are made of what the model says
        private Transform AttachExtra(string key, ArtModel model, Transform parent, RiderSocket socket)
        {
            for (int i = 0; i < model.Parts.Count; i++)
            {
                if (GearLook.TryGetSurface(model.Parts[i].Name, out GearSurface surface)) GearLook.SetCloth(surface, model.Parts[i].Texture);
            }
            return AttachPlayerGear(key, () => model, parent, socket);
        }

        private Transform AttachSwinging(string key, ArtModel model, Vec3 anchor)
        {
            if (model == null) return null;
            Transform root = AttachPlayerGear(key, () => model, RiderSocket.Head);
            root.localPosition = new Vector3(anchor.X, anchor.Y, anchor.Z);
            return root;
        }

        // A model whose parts wear GearLook's materials by their names
        private Transform AttachPlayerGear(string key, System.Func<ArtModel> build, RiderSocket socket)
        {
            return AttachPlayerGear(key, build, _body.Socket(socket), socket);
        }

        private Transform AttachPlayerGear(string key, System.Func<ArtModel> build, Transform parent, RiderSocket socket)
        {
            Transform root = ArtMeshFactory.AttachModel(key, build, parent, _template);
            AddGear(root, socket);
            WearSurfaces();
            return root;
        }

        // The parts of the model that was put on last, in GearLook's materials by their names
        private void WearSurfaces()
        {
            for (int i = 0; i < _scratch.Count; i++)
            {
                Renderer part = _scratch[i];
                if (!GearLook.TryGetSurface(part.name, out GearSurface surface)) continue;
                part.sharedMaterial = GearLook.For(surface);

                // Too small, or too close against the boot, to be missed in the shadow
                if (surface == GearSurface.Straps || surface == GearSurface.Metal || surface == GearSurface.BootTrim)
                {
                    part.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        // The same for the face of an outfit whose skin tone is the player's
        private void WearSkin()
        {
            for (int i = 0; i < _scratch.Count; i++)
            {
                if (GearLook.TryGetFaceSurface(_scratch[i].name, out GearSurface surface)) _scratch[i].sharedMaterial = GearLook.For(surface);
            }
        }

        #endregion

        /// <summary>
        /// Wear the gold skis crossed on the back (true) or take them off (false). The wish outlasts
        /// a change of outfit: the next outfit put on wears them too, laid over its own back gear.
        /// Torso gear, so in first person they only cast their shadow. Cheap when unchanged; with
        /// no outfit worn yet the wish is kept for the first one.
        /// </summary>
        public void ShowGoldSkis(bool show)
        {
            _wantGoldSkis = show;
            if (_swing != null && _art != null) _swing.OverTheBack(_art, show);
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

        /// <summary>
        /// Rifle in the hands (else on the back), the held snowball (a banana while SecretCode is on), and
        /// whether the right hand is free for a cane (RiderPose.RightHandFree; else that is on the back).
        /// Cheap when unchanged.
        /// </summary>
        public void SetGearState(bool drawn, bool snowball, bool handFree = true)
        {
            bool banana = snowball && SecretCode.On;
            if (drawn == _showDrawn && snowball == _showSnowball && banana == _showBanana && handFree == _handFree) return;
            _showDrawn = drawn;
            _showSnowball = snowball;
            _showBanana = banana;
            if (handFree != _handFree) _freeFor = 0f;
            _handFree = handFree;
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
            TakeOff(0);
            _bounce = null;
            _swing = null;
            _hat = HatStyle.OutfitsOwn;
            _extras = default;
            _headAndTorso.Clear();
            _stowed.Clear();
            _drawn.Clear();
            _snowball.Clear();
            _inHand.Clear();
            _slung.Clear();
            _cape = null;
            _banana = null;
            _openHand.Clear();
            _closedHand.Clear();
            _handClosed = _closedHandMade = false;
            _body.CloseRightHand(false);
            DetachGoldSkis();
            _worn = false;
        }

        // Keep a model that has been put on; its renderers are left in _scratch
        private void AddGear(Transform root, RiderSocket socket)
        {
            _gear.Add(root.gameObject);
            root.GetComponentsInChildren(true, _scratch);
            if (RiderGearArt.HiddenInFirstPerson(socket)) _headAndTorso.AddRange(_scratch);
        }

        // Take off everything that was put on after the first count models
        private void TakeOff(int count)
        {
            for (int i = _gear.Count - 1; i >= count; i--)
            {
                GameObject gear = _gear[i];
                _gear.RemoveAt(i);
                if (gear == null) continue;

                // Destroy waits for the end of the frame: hide it now so old and new never show together
                gear.SetActive(false);
                if (Application.isPlaying) Object.Destroy(gear);
                else Object.DestroyImmediate(gear);
            }
        }

        // Under the torso socket as RiderRig/Socket_Torso/GoldSkis, with the parts "Gold" and
        // "Binding" under it. An error only loses the look: the run keeps the skis' speed and tag.
        private void AttachGoldSkis()
        {
            if (_goldSkis != null || !_worn || _art == null || _goldSkisFailed || Ride == RideKind.DogSled) return;     // they do nothing for a sled

            RiderOutfitArt art = _art;
            try
            {
                Transform root = ArtMeshFactory.AttachModel(RiderGearArt.GoldSkisKey(art),
                    () => RiderGearArt.GoldSkis(art), _body.Socket(RiderSocket.Torso), _template);
                root.name = GoldSkisName;
                _goldSkis = root.gameObject;

                // There is no room under them for a cape: he folds it away while he carries them
                if (_cape != null) _cape.SetVisible(false);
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
            if (Application.isPlaying) Object.Destroy(_goldSkis);
            else Object.DestroyImmediate(_goldSkis);
            _goldSkis = null;
            if (_cape != null) _cape.SetVisible(true);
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
            SetActive(_snowball, _showSnowball && !_showBanana);

            if (_showBanana && _banana == null && _worn)
            {
                Transform root = ArtMeshFactory.AttachModel("Rider/HeldCrescent", ProjectileArt.HeldBanana, _body.Socket(RiderSocket.HandRight), _template);
                Throwing.BananaSkin.PutOn(root);
                AddGear(root, RiderSocket.HandRight);
                _banana = root.gameObject;
            }
            if (_banana != null) _banana.SetActive(_showBanana);

            bool inHand = _handFree && _freeFor >= TakeInHand;
            SetActive(_inHand, inHand);
            SetActive(_slung, !inHand);

            CloseHand(_worn && ((_showDrawn && _drawn.Count > 0) || (_showSnowball && (_showBanana || _snowball.Count > 0)) || (inHand && _inHand.Count > 0)));
        }

        // The right hand is closed round whatever is in it, and open with nothing there. The closed one is made
        // the first time this outfit holds something
        private void CloseHand(bool closed)
        {
            if (closed == _handClosed || (closed && _handStaysOpen)) return;
            if (closed && !_closedHandMade)
            {
                int from = _gear.Count;
                try
                {
                    MakeClosedHand();
                    _closedHandMade = true;
                }
                catch (System.Exception ex)
                {
                    _handStaysOpen = true;
                    _closedHand.Clear();
                    TakeOff(from);
                    _body.CloseRightHand(false);
                    Debug.LogWarning("[RiderOutfit] Could not close the hand; holding things in an open one: " + ex.Message);
                    return;
                }
            }

            _handClosed = closed;
            _body.CloseRightHand(closed && _extras.Gloves == GloveStyle.OutfitsOwn);
            SetActive(_openHand, !closed);
            SetActive(_closedHand, closed);
        }

        private void MakeClosedHand()
        {
            GloveStyle style = _extras.Gloves;
            if (style != GloveStyle.OutfitsOwn)
            {
                Transform hand = _body.Socket(RiderSocket.HandRight);
                _closedHand.Add(AttachExtra("Gear/GloveClosed/" + style, GloveArt.Build(style, false, true), hand, RiderSocket.HandRight).gameObject);
            }
            else _body.CloseRightHand(true);    // here, so that a mitten that cannot be made is known in time

            for (int i = 0; _art != null && i < _art.Gear.Count; i++)
            {
                RiderGear gear = _art.Gear[i];
                if (!ClosesWithTheHand(gear) || _extras.Replaces(gear.Layer)) continue;
                Transform root = ArtMeshFactory.AttachModel(gear.Key + "/Closed", () => HandGrip.Close(gear.Build()), _body.Socket(gear.Socket), _template);
                AddGear(root, gear.Socket);
                _closedHand.Add(root.gameObject);
            }
        }

        // What an outfit has on its right hand for good: fur, or bare fingers
        private static bool ClosesWithTheHand(RiderGear gear)
        {
            return gear.Socket == RiderSocket.HandRight && gear.Show == RiderGearShow.Always;
        }

        // The slot's own finish, in the cloth its outfit is made of where the piece can show it
        private Material MaterialFor(RiderOutfitArt art, RiderSlot slot)
        {
            // The jacket and the pants are the player's, like the boots
            if (art.TryGetCloth(slot, out GearSurface cloth)) return GearLook.For(cloth);
            if (slot == RiderSlot.Head && art.TakesSkin) return GearLook.For(GearSurface.Skin);

            RiderSurface surface = art.Surface(slot);
            var part = new ArtPart
            {
                Name = "Rider",
                Color = surface.Color,
                Emission = surface.Emission,
                Smoothness = surface.Smoothness,
                Metallic = surface.Metallic,
                Texture = _body.TakesCloth(slot) ? art.Fabric(slot) : ArtTexture.None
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
