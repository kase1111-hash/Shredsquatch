using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The rider's outfits, one per Shredsquatch.Core.RiderSkinType: same names in the same order
    /// (a test pins the two together). Kept here so the outfit models need nothing outside Art.
    /// </summary>
    public enum RiderLook
    {
        Classic,
        ToySoldier,
        SpikyMerc,
        SnowBunny,
        LostHiker,
        NeonRad
    }

    /// <summary>
    /// The body pieces an outfit colours (RiderBodyArt builds them), and the board. A left and
    /// right pair share a slot.
    /// </summary>
    public enum RiderSlot
    {
        Torso,
        Head,
        UpperArm,
        Forearm,
        Hand,
        Thigh,
        Shin,
        Foot,
        Board
    }

    /// <summary>
    /// Where gear is worn. Every socket is unit scale and in metres. Head: the middle of the head,
    /// facing where the rider looks. Torso: the hips, +Y up the spine, +Z out of the chest. A limb
    /// socket sits on the joint nearer the body with +Y running down the limb and +Z towards the
    /// point of the elbow or the kneecap; a hand socket sits on the hand turned like its forearm.
    /// Foot: the ankle, +Z from heel to toe across the board towards its toe edge, turned 12
    /// degrees towards the foot's own end of the board, the sole 8 cm down on the board's top.
    /// Board: the board's centre, its top 1 cm up and the
    /// nose along +Z. Weapon: the right hand, +Z along the aim.
    /// </summary>
    public enum RiderSocket
    {
        Head,
        Torso,
        UpperArmLeft,
        UpperArmRight,
        ForearmLeft,
        ForearmRight,
        HandLeft,
        HandRight,
        ThighLeft,
        ThighRight,
        ShinLeft,
        ShinRight,
        FootLeft,
        FootRight,
        Board,
        Weapon
    }

    /// <summary>When a piece of gear shows.</summary>
    public enum RiderGearShow
    {
        Always,
        Stowed,     // carried (the toy rifle on the back) except while it is in the hands
        Drawn,      // in the hands while aiming and shooting
        Snowball    // the snowball held up ready to throw
    }

    /// <summary>
    /// What a piece of gear dresses. Of what is worn on the head, the face stays whatever the rider
    /// puts on, and the hat comes off when the player has picked another.
    /// </summary>
    public enum RiderLayer
    {
        Body,
        Face,
        Hat
    }

    /// <summary>The colour and finish of one body slot.</summary>
    public readonly struct RiderSurface
    {
        public readonly ArtColor Color;
        public readonly ArtColor Emission;
        public readonly float Smoothness;
        public readonly float Metallic;

        public RiderSurface(ArtColor color, ArtColor emission, float smoothness, float metallic)
        {
            Color = color;
            Emission = emission;
            Smoothness = smoothness;
            Metallic = metallic;
        }
    }

    /// <summary>
    /// One model worn on one socket. Key names the model for the mesh cache: the same key always
    /// builds the same model, so pairs (both boots) share one key and one mesh.
    /// </summary>
    public sealed class RiderGear
    {
        public readonly string Key;
        public readonly RiderSocket Socket;
        public readonly RiderGearShow Show;
        public readonly RiderLayer Layer;
        private readonly Func<ArtModel> _build;

        public RiderGear(string key, RiderSocket socket, RiderGearShow show, RiderLayer layer, Func<ArtModel> build)
        {
            Key = key;
            Socket = socket;
            Show = show;
            Layer = layer;
            _build = build;
        }

        public ArtModel Build()
        {
            return _build();
        }
    }

    /// <summary>
    /// Everything that dresses the rider in one outfit: a surface and a girth for every body slot,
    /// the gear models and their sockets, and which primitive pieces the models replace.
    /// </summary>
    public sealed class RiderOutfitArt
    {
        public readonly RiderLook Look;
        public readonly List<RiderGear> Gear = new List<RiderGear>();

        /// <summary>The boots are gear models, so the primitive boot blocks are hidden.</summary>
        public bool ModelledBoots;

        /// <summary>A model covers the board (the toy soldier's base), so the board block is hidden.</summary>
        public bool CoveredBoard;

        /// <summary>
        /// The outfit's own headgear can come off for a hat the player picked. Where it is part of the
        /// costume it stays, and the player's hat waits for another outfit.
        /// </summary>
        public bool TakesHat;

        /// <summary>The outfit's own boot colour: what the boots are until the player picks one.</summary>
        public ArtColor BootColor => Surface(RiderSlot.Foot).Color;

        private readonly RiderSurface[] _surfaces = new RiderSurface[RiderGearArt.SlotCount];
        private readonly ArtTexture[] _fabrics = new ArtTexture[RiderGearArt.SlotCount];
        private readonly float[] _girth = new float[RiderGearArt.SlotCount];

        public RiderOutfitArt(RiderLook look)
        {
            Look = look;
            for (int i = 0; i < _girth.Length; i++) _girth[i] = 1f;
        }

        public RiderSurface Surface(RiderSlot slot)
        {
            return _surfaces[(int)slot];
        }

        /// <summary>How much thicker than the plain body the slot's limbs are (1 = unchanged).</summary>
        public float Girth(RiderSlot slot)
        {
            return _girth[(int)slot];
        }

        /// <summary>The cloth the slot's body piece is made of (it needs the piece's UVs: BodyMesh.Uvs); None is plain.</summary>
        public ArtTexture Fabric(RiderSlot slot)
        {
            return _fabrics[(int)slot];
        }

        public void Set(RiderSlot slot, RiderSurface surface, float girth = 1f, ArtTexture fabric = ArtTexture.None)
        {
            _surfaces[(int)slot] = surface;
            _girth[(int)slot] = girth;
            _fabrics[(int)slot] = fabric;
        }

        /// <summary>Gear on one socket. What is on the head is the face, unless the other overload says it is the hat.</summary>
        public void Add(string key, RiderSocket socket, RiderGearShow show, Func<ArtModel> build)
        {
            Add(key, socket, show, socket == RiderSocket.Head ? RiderLayer.Face : RiderLayer.Body, build);
        }

        public void Add(string key, RiderSocket socket, RiderGearShow show, RiderLayer layer, Func<ArtModel> build)
        {
            Gear.Add(new RiderGear(key, socket, show, layer, Fitted(socket, build)));
        }

        public void AddPair(string key, RiderSocket left, RiderSocket right, Func<ArtModel> build)
        {
            Gear.Add(new RiderGear(key, left, RiderGearShow.Always, RiderLayer.Body, Fitted(left, build)));
            Gear.Add(new RiderGear(key, right, RiderGearShow.Always, RiderLayer.Body, Fitted(right, build)));
        }

        // Gear is modelled round the old capsule body: what is worn on the torso and limbs is
        // refitted to the smooth body as it is built (with the girth the outfit has set by then)
        private Func<ArtModel> Fitted(RiderSocket socket, Func<ArtModel> build)
        {
            if (!RiderBodyArt.Conforms(socket)) return build;
            return () => RiderBodyArt.Conform(build(), socket, Girth(RiderBodyArt.SlotOf(socket)));
        }
    }

    /// <summary>
    /// The rider's body in metres, for a rider about 1.8 m tall. The pose solver moves the joints
    /// by these lengths and the outfit models are built to fit them.
    /// </summary>
    public static class RiderProportions
    {
        // Joints. Heights are above the player root (the feet) unless noted.
        public const float HipHeight = 0.9f;
        public const float HipHalfWidth = 0.1f;
        public const float ThighLength = 0.42f;
        public const float ShinLength = 0.42f;
        public const float AnkleHeight = 0.09f;         // above the board's centre
        public const float StanceHalfLength = 0.22f;    // feet either side of the board's centre
        public const float BindingHeelward = 0.035f;    // each ankle from the board's middle line towards the heel edge
        public const float BindingAngle = 12f;          // degrees each foot is turned towards its own end of the board
        public const float ShoulderHalfWidth = 0.19f;
        public const float ShoulderHeight = 0.48f;      // above the hips
        public const float NeckHeight = 0.56f;          // above the hips
        public const float UpperArmLength = 0.32f;
        public const float ForearmLength = 0.34f;       // elbow to the middle of the glove

        // The old primitive capsules' diameters: gear is still modelled round them, and
        // RiderBodyArt.Conform refits it to the smooth body. The head is a sphere this big.
        public const float TorsoThickness = 0.34f;
        public const float HeadRadius = 0.125f;
        public const float UpperArmThickness = 0.11f;
        public const float ForearmThickness = 0.09f;
        public const float ThighThickness = 0.16f;
        public const float ShinThickness = 0.13f;

        // The board the gear is built for (the scene's board block)
        public const float BoardWidth = 0.3f;
        public const float BoardThickness = 0.02f;
        public const float BoardLength = 1.5f;
    }

    /// <summary>
    /// The six rider outfits as plain data and toy-style models: chunky, saturated and readable
    /// from the chase camera. Every model is built in its socket's space (see RiderSocket).
    /// </summary>
    public static class RiderGearArt
    {
        public const int SlotCount = 9;
        public const int SocketCount = 16;

        /// <summary>Most triangles one outfit's gear may have, counting both of a pair.</summary>
        public const int TriangleBudget = 1500;

        /// <summary>Where a pellet leaves the toy rifle, in Weapon socket space.</summary>
        public static readonly Vec3 Muzzle = new Vec3(0f, 0.012f, 0.47f);

        private const float ToyPlasticSmoothness = 0.35f;

        /// <summary>How far the gold skis stand off whatever is furthest back on the torso.</summary>
        public const float GoldSkiGap = 0.025f;

        // The gold skis' reach in Torso socket space, for finding what they lie over
        private const float GoldSkiHalfWidth = 0.36f;
        private const float GoldSkiTail = -0.45f;
        private const float GoldSkiTip = 0.95f;

        // Shared colours
        private static readonly ArtColor SkinTone = new ArtColor(0.94f, 0.75f, 0.6f);
        private static readonly ArtColor EyeColor = new ArtColor(0.1f, 0.09f, 0.12f);
        private static readonly ArtColor SnowColor = new ArtColor(0.94f, 0.97f, 1f);

        /// <summary>
        /// Gear on the head or torso would fill the first-person view, so it only casts its shadow
        /// there; everything else (arms, legs, hands, feet, board) is always seen.
        /// </summary>
        public static bool HiddenInFirstPerson(RiderSocket socket)
        {
            return socket == RiderSocket.Head || socket == RiderSocket.Torso;
        }

        /// <summary>
        /// The outfit for a look. plastic and shade colour the toy soldier (its moulded plastic and
        /// the darker plastic of its recesses); the other looks ignore them.
        /// </summary>
        public static RiderOutfitArt Outfit(RiderLook look, ArtColor plastic, ArtColor shade)
        {
            switch (look)
            {
                case RiderLook.ToySoldier: return ToySoldier(plastic, shade);
                case RiderLook.SpikyMerc: return SpikyMerc();
                case RiderLook.SnowBunny: return SnowBunny();
                case RiderLook.LostHiker: return LostHiker();
                case RiderLook.NeonRad: return NeonRad();
                default: return Classic();
            }
        }

        #region Outfits

        private static RiderOutfitArt Classic()
        {
            // The orange-jacket rider: a white helmet and goggles, navy trims on the jacket,
            // everything matte but the lens and the helmet's shell
            var outfit = new RiderOutfitArt(RiderLook.Classic) { TakesHat = true };
            var jacket = new Finish("Jacket", new ArtColor(0.95f, 0.4f, 0.1f), 0.25f);
            var pants = new Finish("Pants", new ArtColor(0.12f, 0.15f, 0.25f), 0.2f);
            var trim = new Finish("Trim", new ArtColor(0.12f, 0.15f, 0.25f), 0.25f);
            outfit.Set(RiderSlot.Torso, jacket.Surface);
            outfit.Set(RiderSlot.Head, new Finish("Skin", SkinTone, 0.25f).Surface);
            outfit.Set(RiderSlot.UpperArm, jacket.Surface);
            outfit.Set(RiderSlot.Forearm, jacket.Surface);
            outfit.Set(RiderSlot.Hand, new Finish("Gloves", new ArtColor(0.08f, 0.08f, 0.1f), 0.25f).Surface);
            outfit.Set(RiderSlot.Thigh, pants.Surface);
            outfit.Set(RiderSlot.Shin, pants.Surface);
            outfit.Set(RiderSlot.Foot, new Finish("Boots", new ArtColor(0.2f, 0.16f, 0.12f), 0.3f).Surface);
            outfit.Set(RiderSlot.Board, new Finish("Board", new ArtColor(0.1f, 0.1f, 0.15f), 0.5f).Surface);

            outfit.Add("Rider/Classic/Head", RiderSocket.Head, RiderGearShow.Always, ClassicHead);
            outfit.Add("Rider/Classic/Jacket", RiderSocket.Torso, RiderGearShow.Always, () => ClassicJacket(trim));
            outfit.AddPair("Rider/Classic/Cuff", RiderSocket.ForearmLeft, RiderSocket.ForearmRight, () => ClassicCuff(trim));
            AddSnowball(outfit);
            return outfit;
        }

        private static RiderOutfitArt ToySoldier(ArtColor plastic, ArtColor shade)
        {
            // One moulded colour from helmet to base; the darker shade picks out the recesses
            var p = new Finish("Plastic", plastic, ToyPlasticSmoothness);
            var s = new Finish("Shade", shade, 0.25f);
            string colour = ColorKey(plastic) + "/" + ColorKey(shade);

            var outfit = new RiderOutfitArt(RiderLook.ToySoldier) { ModelledBoots = true, CoveredBoard = true };
            for (int i = 0; i < SlotCount; i++) outfit.Set((RiderSlot)i, p.Surface);

            outfit.Add("Rider/ToySoldier/Head/" + colour, RiderSocket.Head, RiderGearShow.Always, () => ToyHead(p, s));
            outfit.Add("Rider/ToySoldier/Webbing/" + colour, RiderSocket.Torso, RiderGearShow.Always, () => ToyWebbing(p, s));
            outfit.Add("Rider/ToySoldier/Slung/" + colour, RiderSocket.Torso, RiderGearShow.Stowed, () => ToyRifleSlung(p, s));
            outfit.Add("Rider/ToySoldier/Rifle/" + colour, RiderSocket.Weapon, RiderGearShow.Drawn, () => ToyRifle(p, s));
            outfit.AddPair("Rider/ToySoldier/Boot/" + colour, RiderSocket.FootLeft, RiderSocket.FootRight,
                () => LacedBoot("ToySoldierBoot", p, s, s, s, BootTrim.Laces));
            outfit.Add("Rider/ToySoldier/Base/" + colour, RiderSocket.Board, RiderGearShow.Always, () => ToyBase(p));
            return outfit;
        }

        private static RiderOutfitArt SpikyMerc()
        {
            var top = new Finish("Top", new ArtColor(0.2f, 0.19f, 0.34f), 0.3f);
            var skin = new Finish("Skin", SkinTone, 0.25f);
            var trousers = new Finish("Trousers", new ArtColor(0.17f, 0.17f, 0.24f), 0.25f);
            var boot = new Finish("Boot", new ArtColor(0.24f, 0.16f, 0.1f), 0.3f);
            var sole = new Finish("Sole", new ArtColor(0.12f, 0.09f, 0.07f), 0.3f);
            var leather = new Finish("Leather", new ArtColor(0.42f, 0.25f, 0.12f), 0.3f);
            var metal = new Finish("Metal", new ArtColor(0.72f, 0.76f, 0.82f), 0.7f, 0.5f);

            var outfit = new RiderOutfitArt(RiderLook.SpikyMerc) { ModelledBoots = true };
            outfit.Set(RiderSlot.Torso, top.Surface);
            outfit.Set(RiderSlot.Head, skin.Surface);
            outfit.Set(RiderSlot.UpperArm, skin.Surface);      // sleeveless
            outfit.Set(RiderSlot.Forearm, skin.Surface);
            outfit.Set(RiderSlot.Hand, new Finish("Gloves", new ArtColor(0.16f, 0.11f, 0.08f), 0.25f).Surface);
            outfit.Set(RiderSlot.Thigh, trousers.Surface, 1.22f);   // baggy
            outfit.Set(RiderSlot.Shin, trousers.Surface, 1.28f);
            outfit.Set(RiderSlot.Foot, boot.Surface);
            outfit.Set(RiderSlot.Board, new Finish("Steel", new ArtColor(0.56f, 0.6f, 0.66f), 0.5f, 0.4f).Surface);

            outfit.Add("Rider/SpikyMerc/Head", RiderSocket.Head, RiderGearShow.Always, MercHead);
            outfit.Add("Rider/SpikyMerc/Torso", RiderSocket.Torso, RiderGearShow.Always, () => MercTorso(leather, metal));
            outfit.Add("Rider/SpikyMerc/Pauldron", RiderSocket.UpperArmLeft, RiderGearShow.Always, () => MercPauldron(metal, leather));
            outfit.AddPair("Rider/SpikyMerc/Bracer", RiderSocket.ForearmLeft, RiderSocket.ForearmRight, () => MercBracer(leather, metal));
            outfit.AddPair("Rider/SpikyMerc/Hem", RiderSocket.ShinLeft, RiderSocket.ShinRight, () => MercHem(trousers));
            outfit.AddPair("Rider/SpikyMerc/Boot", RiderSocket.FootLeft, RiderSocket.FootRight,
                () => LacedBoot("SpikyMercBoot", boot, sole, leather, metal, BootTrim.Strap));
            AddSnowball(outfit);
            return outfit;
        }

        private static RiderOutfitArt SnowBunny()
        {
            var suit = new Finish("Suit", new ArtColor(1f, 0.55f, 0.76f), 0.15f);
            var fur = new Finish("Fur", new ArtColor(0.98f, 0.97f, 1f), 0.1f);
            var pink = new Finish("Pink", new ArtColor(0.96f, 0.36f, 0.56f), 0.3f);

            var outfit = new RiderOutfitArt(RiderLook.SnowBunny) { ModelledBoots = true };
            outfit.Set(RiderSlot.Torso, suit.Surface, 1.08f);   // fluffy
            outfit.Set(RiderSlot.Head, suit.Surface);           // the hood
            outfit.Set(RiderSlot.UpperArm, suit.Surface, 1.1f);
            outfit.Set(RiderSlot.Forearm, suit.Surface, 1.1f);
            outfit.Set(RiderSlot.Hand, fur.Surface, 1.25f);     // white mitts
            outfit.Set(RiderSlot.Thigh, suit.Surface, 1.1f);
            outfit.Set(RiderSlot.Shin, suit.Surface, 1.1f);
            outfit.Set(RiderSlot.Foot, fur.Surface);
            outfit.Set(RiderSlot.Board, new Finish("Deck", new ArtColor(1f, 0.62f, 0.8f), 0.5f).Surface);

            outfit.Add("Rider/SnowBunny/Head", RiderSocket.Head, RiderGearShow.Always, () => BunnyHead(suit, fur, pink));
            outfit.Add("Rider/SnowBunny/Torso", RiderSocket.Torso, RiderGearShow.Always, () => BunnyTorso(fur));
            outfit.AddPair("Rider/SnowBunny/Cuff", RiderSocket.ForearmLeft, RiderSocket.ForearmRight, () => BunnyWristCuff(fur));
            outfit.AddPair("Rider/SnowBunny/Anklet", RiderSocket.ShinLeft, RiderSocket.ShinRight, () => BunnyAnkleCuff(fur));
            outfit.AddPair("Rider/SnowBunny/Boot", RiderSocket.FootLeft, RiderSocket.FootRight,
                () => PuffyBoot("SnowBunnyBoot", fur, pink, fur, 0.1f, 3));
            outfit.Add("Rider/SnowBunny/Deck", RiderSocket.Board, RiderGearShow.Always, () => BunnyDeck(fur));
            AddSnowball(outfit);
            return outfit;
        }

        private static RiderOutfitArt LostHiker()
        {
            var wool = new Finish("Wool", new ArtColor(0.96f, 0.95f, 0.92f), 0.2f);
            var red = new Finish("Red", new ArtColor(0.86f, 0.1f, 0.14f), 0.25f);
            var skin = new Finish("Skin", SkinTone, 0.25f);
            var jeans = new Finish("Jeans", new ArtColor(0.22f, 0.34f, 0.68f), 0.2f);
            var boot = new Finish("Boot", new ArtColor(0.46f, 0.28f, 0.14f), 0.3f);
            var sole = new Finish("Sole", new ArtColor(0.18f, 0.12f, 0.08f), 0.3f);
            var cuff = new Finish("Cuff", new ArtColor(0.34f, 0.2f, 0.1f), 0.3f);

            var outfit = new RiderOutfitArt(RiderLook.LostHiker) { ModelledBoots = true, TakesHat = true };
            outfit.Set(RiderSlot.Torso, wool.Surface);
            outfit.Set(RiderSlot.Head, skin.Surface);
            outfit.Set(RiderSlot.UpperArm, wool.Surface);
            outfit.Set(RiderSlot.Forearm, wool.Surface);
            outfit.Set(RiderSlot.Hand, new Finish("Gloves", new ArtColor(0.42f, 0.27f, 0.16f), 0.3f).Surface);
            outfit.Set(RiderSlot.Thigh, jeans.Surface);
            outfit.Set(RiderSlot.Shin, jeans.Surface);
            outfit.Set(RiderSlot.Foot, boot.Surface);
            outfit.Set(RiderSlot.Board, new Finish("Wood", new ArtColor(0.72f, 0.5f, 0.3f), 0.45f).Surface);

            outfit.Add("Rider/LostHiker/Head", RiderSocket.Head, RiderGearShow.Always, () => HikerHead(red, wool));
            outfit.Add("Rider/LostHiker/Torso", RiderSocket.Torso, RiderGearShow.Always, () => HikerTorso(red));
            outfit.AddPair("Rider/LostHiker/Sleeve", RiderSocket.UpperArmLeft, RiderSocket.UpperArmRight, () => HikerUpperSleeve(red));
            outfit.AddPair("Rider/LostHiker/Cuff", RiderSocket.ForearmLeft, RiderSocket.ForearmRight, () => HikerLowerSleeve(red));
            outfit.AddPair("Rider/LostHiker/Boot", RiderSocket.FootLeft, RiderSocket.FootRight,
                () => LacedBoot("LostHikerBoot", boot, sole, cuff, red, BootTrim.Laces));
            AddSnowball(outfit);
            return outfit;
        }

        private static RiderOutfitArt NeonRad()
        {
            // Colour blocks that glow a little, so the suit still reads after dark
            var magenta = new Finish("Magenta", new ArtColor(1f, 0.12f, 0.62f), 0.3f, 0f, 0.22f);
            var cyan = new Finish("Cyan", new ArtColor(0.05f, 0.85f, 0.95f), 0.3f, 0f, 0.22f);
            var yellow = new Finish("Yellow", new ArtColor(1f, 0.9f, 0.08f), 0.3f, 0f, 0.2f);
            var white = new Finish("White", new ArtColor(0.97f, 0.97f, 0.97f), 0.3f);

            var outfit = new RiderOutfitArt(RiderLook.NeonRad) { ModelledBoots = true, TakesHat = true };
            outfit.Set(RiderSlot.Torso, magenta.Surface);
            outfit.Set(RiderSlot.Head, new Finish("Skin", SkinTone, 0.25f).Surface);
            outfit.Set(RiderSlot.UpperArm, cyan.Surface);
            outfit.Set(RiderSlot.Forearm, yellow.Surface);
            outfit.Set(RiderSlot.Hand, white.Surface);
            outfit.Set(RiderSlot.Thigh, cyan.Surface);
            outfit.Set(RiderSlot.Shin, magenta.Surface);
            outfit.Set(RiderSlot.Foot, white.Surface);
            outfit.Set(RiderSlot.Board, new Finish("Deck", new ArtColor(0.32f, 0.1f, 0.52f), 0.5f).Surface);

            outfit.Add("Rider/NeonRad/Head", RiderSocket.Head, RiderGearShow.Always, () => NeonHead(yellow));
            outfit.Add("Rider/NeonRad/Torso", RiderSocket.Torso, RiderGearShow.Always, () => NeonTorso(cyan, yellow));
            outfit.AddPair("Rider/NeonRad/Cuff", RiderSocket.ForearmLeft, RiderSocket.ForearmRight, () => NeonCuff(magenta));
            outfit.AddPair("Rider/NeonRad/Warmer", RiderSocket.ShinLeft, RiderSocket.ShinRight, () => NeonLegWarmer(yellow));
            outfit.AddPair("Rider/NeonRad/Boot", RiderSocket.FootLeft, RiderSocket.FootRight,
                () => PuffyBoot("NeonRadBoot", white, magenta, cyan, 0f, 0));
            outfit.Add("Rider/NeonRad/Deck", RiderSocket.Board, RiderGearShow.Always, () => NeonDeck(cyan, yellow));
            AddSnowball(outfit);
            return outfit;
        }

        private static void AddSnowball(RiderOutfitArt outfit)
        {
            outfit.Add("Rider/Snowball", RiderSocket.HandRight, RiderGearShow.Snowball, Snowball);
        }

        #endregion

        #region Gold skis

        /// <summary>The mesh cache key of the gold skis worn over one look.</summary>
        public static string GoldSkisKey(RiderLook look)
        {
            return "Rider/GoldSkis/" + look;
        }

        /// <summary>
        /// The gold skis, crossed on the back, in Torso socket space: tips up past the shoulders
        /// and turned up away from the back, tails below the seat, GoldSkiGap clear of the back
        /// and of whatever the outfit carries on it. Not one of the outfit's Gear: RiderOutfit
        /// wears them while the rider has them.
        /// </summary>
        public static ArtModel GoldSkis(RiderOutfitArt outfit)
        {
            // Lie over the furthest-back face the skis could reach: the back itself, a pack, a
            // slung rifle, a blade
            float back = RiderBodyArt.TorsoBackDepth * outfit.Girth(RiderSlot.Torso);
            foreach (RiderGear gear in outfit.Gear)
            {
                if (gear.Socket != RiderSocket.Torso) continue;
                foreach (ArtPart part in gear.Build().Parts)
                {
                    for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                    {
                        Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                        if (Math.Max(a.X, Math.Max(b.X, c.X)) < -GoldSkiHalfWidth) continue;
                        if (Math.Min(a.X, Math.Min(b.X, c.X)) > GoldSkiHalfWidth) continue;
                        if (Math.Max(a.Y, Math.Max(b.Y, c.Y)) < GoldSkiTail) continue;
                        if (Math.Min(a.Y, Math.Min(b.Y, c.Y)) > GoldSkiTip) continue;
                        back = Math.Max(back, -Math.Min(a.Z, Math.Min(b.Z, c.Z)));
                    }
                }
            }
            back += GoldSkiGap;

            var builder = new ModelBuilder("GoldSkis");
            var gold = new ArtColor(1f, 0.8f, 0.22f);
            for (int side = -1; side <= 1; side += 2)
            {
                // Crossed at the shoulder blades, the right ski over the left
                builder.Push().Translate(0f, 0.25f, -back - (side > 0 ? 0.012f : 0f)).RotateZ(side * 25f);
                builder.Paint("Gold", gold, gold.Scaled(0.3f), 0.55f, 0.4f);
                builder.Push().Translate(0f, -0.07f, 0f).Box(0.085f, 1.26f, 0.016f).Pop();
                builder.Push().Translate(0f, 0.56f, 0f).RotateX(-28f).Translate(0f, 0.07f, 0f).Box(0.085f, 0.14f, 0.016f).Pop();
                builder.Paint("Binding", new ArtColor(0.15f, 0.15f, 0.17f), 0.3f);
                builder.Push().Translate(0f, -0.1f, -0.02f).Box(0.07f, 0.24f, 0.026f).Pop();
                builder.Pop();
            }
            return builder.Build();
        }

        #endregion

        #region Shared pieces

        private static ArtModel Snowball()
        {
            var b = new ModelBuilder("RiderSnowball");
            b.Paint("Snow", SnowColor, 0.25f);
            // Held at the fingers, just past the middle of the glove
            b.Push().Translate(0f, 0.05f, -0.015f).Ball(0.068f, 1, 0.1f, 5).Pop();
            return b.Build();
        }

        private enum BootTrim
        {
            None,
            Laces,
            Strap
        }

        // A chunky laced boot: sole, foot, rounded toe cap, shaft and padded collar. The sole sits
        // on the board's top, 8 cm under the ankle.
        private static ArtModel LacedBoot(string name, Finish upper, Finish sole, Finish collar, Finish trim, BootTrim trimKind)
        {
            var b = new ModelBuilder(name);
            Paint(b, sole);
            b.Push().Translate(0f, -0.072f, 0.035f).Box(0.13f, 0.026f, 0.31f).Pop();

            Paint(b, upper);
            b.Push().Translate(0f, -0.059f, 0.03f).TaperedBox(0.12f, 0.27f, 0.056f, 0.104f, 0.2f).Pop();
            b.Push().Translate(0f, -0.045f, 0.12f).Scale(1f, 0.62f, 1.05f).Ball(0.06f, 0).Pop();
            b.Tube(V(0f, -0.03f, -0.012f), V(0f, 0.07f, -0.012f), 0.068f, 0.064f, 8, false, true);

            Paint(b, collar);
            b.Tube(V(0f, 0.052f, -0.012f), V(0f, 0.09f, -0.012f), 0.075f, 0.072f, 8);

            if (trimKind == BootTrim.Laces)
            {
                Paint(b, trim);
                for (int i = 0; i < 3; i++)
                {
                    b.Push().Translate(0f, -0.004f + i * 0.024f, 0.057f).Box(0.05f, 0.009f, 0.012f).Pop();
                }
            }
            else if (trimKind == BootTrim.Strap)
            {
                Paint(b, trim);
                b.Push().Translate(0f, 0f, -0.012f);
                Band(b, 0f, 0.024f, 0.071f, 0.07f, 8);
                b.Pop();
            }

            return b.Build();
        }

        // A round moon boot: a padded body on a thick sole with a soft collar
        private static ArtModel PuffyBoot(string name, Finish body, Finish sole, Finish collar, float roughness, int seed)
        {
            var b = new ModelBuilder(name);
            Paint(b, sole);
            b.Push().Translate(0f, -0.072f, 0.035f).Box(0.135f, 0.026f, 0.31f).Pop();

            Paint(b, body);
            b.Push().Translate(0f, -0.035f, 0.035f).Scale(0.92f, 0.78f, 1.45f).Ball(0.08f, 1, roughness, seed).Pop();

            Paint(b, collar);
            b.Tube(V(0f, 0f, -0.01f), V(0f, 0.085f, -0.01f), 0.078f, 0.074f, 8, false, true);
            return b.Build();
        }

        private static void Eyes(ModelBuilder b, float z, float y = 0.005f, float spread = 0.042f)
        {
            b.Paint("Eyes", EyeColor, 0.7f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * spread, y, z).Scale(1f, 1.25f, 0.5f).Ball(0.016f, 0).Pop();
            }
        }

        #endregion

        #region Classic

        // A white helmet over the head, goggles across the eyes with a strap round the back, and
        // a nose under the goggles, so there is a face
        private static ArtModel ClassicHead()
        {
            var b = new ModelBuilder("ClassicHead");

            // The shell, a little proud of the head and tipped back to clear the goggles
            b.Paint("Helmet", new ArtColor(0.92f, 0.92f, 0.96f), 0.45f);
            b.Push().Translate(0f, 0.018f, -0.004f).RotateX(-12f);
            Profile(b, 14, 0f, 0.139f, 0.04f, 0.134f, 0.075f, 0.119f, 0.104f, 0.093f, 0.126f, 0.058f, 0.139f, 0f);
            Band(b, -0.012f, 0f, 0.141f, 0.139f, 14);
            b.Pop();

            b.Paint("Frame", new ArtColor(0.12f, 0.12f, 0.14f), 0.35f);
            Arc(b, -78f, 78f, -0.012f, 0.05f, 0.146f, 0.012f, 10);
            b.Paint("Lens", new ArtColor(0.3f, 0.45f, 0.85f), 0.85f, 0.3f);
            Arc(b, -66f, 66f, -0.004f, 0.042f, 0.15f, 0.004f, 8);
            b.Paint("Strap", new ArtColor(0.08f, 0.08f, 0.1f), 0.25f);
            Arc(b, 78f, 282f, 0f, 0.032f, 0.147f, 0.006f, 10);

            b.Paint("Skin", SkinTone, 0.25f);
            b.Tube(V(0f, -0.03f, 0.108f), V(0f, -0.04f, 0.152f), 0.022f, 0.006f, 6, false, true);
            return b.Build();
        }

        // The old torso capsule's radius at height y (gear is modelled round it, then refitted)
        private static float OldTorso(float y)
        {
            return RiderBodyArt.OldRadius(RiderProportions.NeckHeight, RiderProportions.TorsoThickness, 1f, y);
        }

        // A stand-up collar, a hem band and a zip down the front
        private static ArtModel ClassicJacket(Finish trim)
        {
            var b = new ModelBuilder("ClassicJacket");
            Paint(b, trim);
            Band(b, 0.525f, 0.565f, OldTorso(0.525f) + 0.01f, OldTorso(0.565f) + 0.012f, 16);
            Band(b, 0.565f, 0.6f, OldTorso(0.565f) + 0.012f, OldTorso(0.6f) + 0.016f, 16);
            Band(b, 0f, 0.045f, OldTorso(0f) + 0.012f, OldTorso(0.045f) + 0.01f, 16);

            float[] heights = { 0.045f, 0.12f, 0.2f, 0.3f, 0.4f, 0.47f, 0.525f };
            for (int i = 0; i + 1 < heights.Length; i++)
            {
                float y0 = heights[i], y1 = heights[i + 1];
                float z0 = OldTorso(y0) + 0.006f, z1 = OldTorso(y1) + 0.006f;
                Vec3 a = V(-0.012f, y0, z0), c = V(0.012f, y0, z0), d = V(0.012f, y1, z1), e = V(-0.012f, y1, z1);
                Vec3 inner = V(0f, 0f, -0.008f);
                Quad(b, a, c, d, e, V(0f, 0f, 1f));
                Quad(b, a + inner, a, e, e + inner, V(-1f, 0f, 0f));
                Quad(b, c + inner, d + inner, d, c, V(1f, 0f, 0f));
            }
            return b.Build();
        }

        private static ArtModel ClassicCuff(Finish trim)
        {
            var b = new ModelBuilder("ClassicCuff");
            Paint(b, trim);
            Band(b, 0.255f, 0.3f, 0.051f, 0.05f, 12);
            return b.Build();
        }

        #endregion

        #region Toy soldier

        private static ArtModel ToyHead(Finish p, Finish s)
        {
            var b = new ModelBuilder("ToySoldierHead");

            // Round helmet, its rim just above the eyes at the front and lower at the back
            Paint(b, p);
            b.Push().RotateX(-8f);
            Profile(b, 12, 0.015f, 0.165f, 0.035f, 0.156f, 0.07f, 0.146f, 0.105f, 0.122f,
                0.135f, 0.085f, 0.155f, 0.04f, 0.162f, 0f);
            Ring(b, 0.015f, 0.118f, 0.165f, 12, false);
            b.Pop();

            // Chin strap: from under the brim on one side, round under the chin and up the other,
            // in short straight links that hug the head without sinking into it
            Paint(b, s);
            const int StrapLinks = 10;
            const float StrapRadius = 0.127f;
            const float StrapSweep = 190f;
            float link = 2f * StrapRadius * MathF.Sin(StrapSweep / StrapLinks * 0.5f * MathF.PI / 180f);
            for (int i = 0; i < StrapLinks; i++)
            {
                float angle = 5f - StrapSweep * (i + 0.5f) / StrapLinks;
                b.Push().Translate(0f, 0f, 0.03f).RotateZ(angle).Translate(StrapRadius, 0f, 0f)
                    .Box(0.012f, link + 0.004f, 0.022f).Pop();
            }
            return b.Build();
        }

        private static ArtModel ToyWebbing(Finish p, Finish s)
        {
            var b = new ModelBuilder("ToySoldierWebbing");
            Paint(b, s);

            // Belt with four ammo pouches round the front
            Band(b, 0.055f, 0.115f, 0.179f, 0.179f, 12);
            float[] pouches = { -28f, 28f, -62f, 62f };
            for (int i = 0; i < pouches.Length; i++)
            {
                b.Push().RotateY(pouches[i]).Translate(0f, 0.085f, 0.195f).Box(0.058f, 0.064f, 0.036f)
                    .Translate(0f, 0.034f, 0.002f).Box(0.064f, 0.016f, 0.042f).Pop();
            }

            // Braces up the chest and back
            float[] braces = { -26f, 26f, 154f, 206f };
            for (int i = 0; i < braces.Length; i++)
            {
                b.Push().RotateY(braces[i]).Translate(0f, 0.27f, 0.177f).Box(0.034f, 0.32f, 0.01f).Pop();
            }

            // Canteen on the right hip
            b.Push().RotateY(118f).Translate(0f, 0.045f, 0.207f);
            b.Tube(V(0f, -0.045f, 0f), V(0f, 0.045f, 0f), 0.042f, 0.042f, 8);
            b.Tube(V(0f, 0.045f, 0f), V(0f, 0.065f, 0f), 0.014f, 0.014f, 6);
            b.Pop();

            Paint(b, p);
            b.Push().Translate(0f, 0.085f, 0.183f).Box(0.054f, 0.044f, 0.012f).Pop();
            return b.Build();
        }

        // The rifle with its grip at the origin and the barrel along +Z
        private static void Rifle(ModelBuilder b, Finish p, Finish s)
        {
            Paint(b, p);
            b.Push().Translate(0f, -0.022f, -0.13f).Box(0.034f, 0.075f, 0.19f).Pop();     // stock
            b.Push().Translate(0f, 0.005f, 0.07f).Box(0.036f, 0.055f, 0.24f).Pop();       // body
            b.Push().Translate(0f, 0.005f, 0.25f).Box(0.04f, 0.042f, 0.16f).Pop();        // hand guard

            Paint(b, s);
            b.Tube(V(0f, 0.012f, 0.19f), V(Muzzle.X, Muzzle.Y, Muzzle.Z), 0.011f, 0.011f, 6);
            b.Push().Translate(0f, -0.045f, 0.005f).RotateX(15f).Box(0.03f, 0.07f, 0.034f).Pop();   // grip
            b.Push().Translate(0f, -0.05f, 0.11f).Box(0.026f, 0.075f, 0.036f).Pop();      // magazine
            b.Push().Translate(0f, 0.04f, 0.42f).Box(0.01f, 0.026f, 0.012f).Pop();        // sight
        }

        private static ArtModel ToyRifle(Finish p, Finish s)
        {
            var b = new ModelBuilder("ToySoldierRifle");
            Rifle(b, p, s);
            return b.Build();
        }

        private static ArtModel ToyRifleSlung(Finish p, Finish s)
        {
            // Across the back, muzzle up over the left shoulder, clear of the throwing arm
            var b = new ModelBuilder("ToySoldierRifleSlung");
            b.Push().Translate(0f, 0.26f, -0.235f).RotateZ(28f).RotateX(-90f);
            Rifle(b, p, s);
            b.Pop();
            return b.Build();
        }

        // The moulded base the soldier stands on, which is also the board: a lumpy-edged slab a
        // little wider and thicker than the board, with a few moulded bumps on top
        private static ArtModel ToyBase(Finish p)
        {
            const int Corners = 20;
            const float Top = 0.032f;
            const float Shoulder = 0.024f;
            const float Bottom = -0.013f;
            const float HalfWidth = 0.205f;
            const float HalfLength = 0.78f;

            var b = new ModelBuilder("ToySoldierBase");
            Paint(b, p);

            var random = new ArtRandom(41);
            var outer = new Vec3[Corners];
            var inner = new Vec3[Corners];
            for (int i = 0; i < Corners; i++)
            {
                float angle = MathF.PI * 2f * i / Corners;
                float cos = MathF.Cos(angle);
                float sin = MathF.Sin(angle);
                float lump = random.Range(0.9f, 1.06f);

                // A rounded rectangle (superellipse) with a lumpy edge, mostly along the sides
                float x = HalfWidth * MathF.Sign(cos) * MathF.Sqrt(MathF.Abs(cos)) * lump;
                float z = HalfLength * MathF.Sign(sin) * MathF.Sqrt(MathF.Abs(sin)) * (1f + (lump - 1f) * 0.25f);
                outer[i] = V(x, 0f, z);
                inner[i] = V(x * 0.93f, 0f, z * 0.985f);
            }

            Vec3 up = V(0f, 1f, 0f);
            Vec3 down = V(0f, -1f, 0f);
            for (int i = 0; i < Corners; i++)
            {
                int j = (i + 1) % Corners;
                Vec3 outward = V(outer[i].X + outer[j].X, 0f, outer[i].Z + outer[j].Z);

                b.Triangle(V(0f, Top, 0f), At(inner[i], Top), At(inner[j], Top), up);
                Quad(b, At(outer[i], Shoulder), At(outer[j], Shoulder), At(inner[j], Top), At(inner[i], Top), outward + up);
                Quad(b, At(outer[i], Bottom), At(outer[j], Bottom), At(outer[j], Shoulder), At(outer[i], Shoulder), outward);
                b.Triangle(V(0f, Bottom, 0f), At(outer[j], Bottom), At(outer[i], Bottom), down);
            }

            // Moulded bumps of ground, clear of the boots
            b.Push().Translate(0.07f, Top, 0.5f).Scale(1.3f, 0.35f, 1f).Ball(0.045f, 0).Pop();
            b.Push().Translate(-0.08f, Top, -0.52f).Scale(1f, 0.3f, 1.4f).Ball(0.045f, 0).Pop();
            b.Push().Translate(-0.1f, Top, 0.02f).Scale(0.8f, 0.3f, 1f).Ball(0.04f, 0).Pop();
            return b.Build();
        }

        #endregion

        #region Spiky merc

        private static ArtModel MercHead()
        {
            var b = new ModelBuilder("SpikyMercHead");
            b.Paint("Hair", new ArtColor(1f, 0.85f, 0.32f), 0.3f);

            // A cap of hair set back off the face, then tall spikes swept up and back
            b.Push().Translate(0f, 0.03f, -0.028f);
            b.Push().Scale(1f, 0.92f, 1f).Ball(0.138f, 1).Pop();

            // Azimuth (0 = forward, + = right), elevation and length of every spike
            float[] spikes =
            {
                0f, 70f, 0.17f,
                -38f, 55f, 0.17f, 38f, 55f, 0.17f,
                -85f, 38f, 0.15f, 85f, 38f, 0.15f,
                -130f, 30f, 0.18f, 130f, 30f, 0.18f,
                180f, 22f, 0.2f,
                -155f, 52f, 0.22f, 155f, 52f, 0.22f,
                -20f, 84f, 0.25f, 160f, 74f, 0.24f,
                -22f, 12f, 0.11f, 22f, 12f, 0.11f
            };
            for (int i = 0; i < spikes.Length; i += 3)
            {
                b.Push().RotateY(spikes[i]).RotateX(90f - spikes[i + 1]).Translate(0f, 0.085f, 0f)
                    .Cone(0.05f, 0f, spikes[i + 2], 5, false, false).Pop();
            }
            b.Pop();

            Eyes(b, 0.114f);
            return b.Build();
        }

        private static ArtModel MercTorso(Finish leather, Finish metal)
        {
            var b = new ModelBuilder("SpikyMercTorso");

            // Two belts slung at an angle and a strap across the chest holding the blade
            Paint(b, leather);
            b.Push().Translate(0f, 0.085f, 0f).RotateZ(8f);
            Band(b, -0.024f, 0.024f, 0.182f, 0.182f, 12);
            b.Pop();
            b.Push().Translate(0f, 0.045f, 0f).RotateZ(-10f);
            Band(b, -0.022f, 0.022f, 0.186f, 0.186f, 12);
            b.Pop();
            SlopedBand(b, 0.28f, 0.025f, 0.179f, MathF.Tan(38f * MathF.PI / 180f), 12);

            Paint(b, metal);
            b.Push().Translate(0f, 0.085f, 0.19f).Box(0.06f, 0.05f, 0.014f).Pop();

            // The huge blade, flat on the back, hilt over the right shoulder
            b.Push().Translate(0.06f, 0.37f, -0.215f).RotateZ(-24f);
            Blade(b, metal);
            b.Pop();
            return b.Build();
        }

        // A broad cleaver of a blade below a cross guard at the origin, the grip above it
        private static void Blade(ModelBuilder b, Finish metal)
        {
            const float Length = 0.72f;
            const float HalfWidth = 0.125f;
            const float HalfThick = 0.015f;

            b.Paint("Blade", new ArtColor(0.66f, 0.7f, 0.76f), 0.7f, 0.45f);
            b.Push().Translate(0f, -0.02f - Length * 0.5f, 0f).Box(HalfWidth * 2f, Length, HalfThick * 2f).Pop();

            // The tip slants from the edge back towards the spine
            float top = -0.02f - Length;
            Vec3 a = V(-HalfWidth, top, 0f), c = V(HalfWidth, top, 0f), tip = V(HalfWidth, top - 0.1f, 0f);
            Vec3 front = V(0f, 0f, HalfThick), back = V(0f, 0f, -HalfThick);
            b.Triangle(a + front, c + front, tip + front, V(0f, 0f, 1f));
            b.Triangle(a + back, c + back, tip + back, V(0f, 0f, -1f));
            Quad(b, a + front, tip + front, tip + back, a + back, V(-0.1f, -0.25f, 0f));
            Quad(b, c + front, c + back, tip + back, tip + front, V(1f, 0f, 0f));

            b.Paint("Edge", new ArtColor(0.88f, 0.92f, 0.96f), 0.85f, 0.5f);
            b.Push().Translate(HalfWidth - 0.013f, -0.02f - Length * 0.5f, 0f).Box(0.034f, Length, HalfThick * 2f + 0.004f).Pop();

            Paint(b, metal);
            b.Box(0.3f, 0.044f, 0.07f);
            b.Push().Translate(0f, 0.29f, 0f).Ball(0.032f, 0).Pop();

            b.Paint("Grip", new ArtColor(0.2f, 0.13f, 0.1f), 0.3f);
            b.Tube(V(0f, 0.022f, 0f), V(0f, 0.27f, 0f), 0.022f, 0.02f, 6, false, false);
        }

        private static ArtModel MercPauldron(Finish metal, Finish leather)
        {
            // One big rounded plate over the left shoulder, a leather lame below it
            var b = new ModelBuilder("SpikyMercPauldron");
            Paint(b, metal);
            b.Push().Translate(0f, 0f, 0.012f).Scale(1.12f, 0.75f, 1.12f).Ball(0.092f, 1).Pop();
            Paint(b, leather);
            Band(b, 0.045f, 0.085f, 0.075f, 0.068f, 8);
            return b.Build();
        }

        private static ArtModel MercBracer(Finish leather, Finish metal)
        {
            var b = new ModelBuilder("SpikyMercBracer");
            Paint(b, leather);
            Band(b, 0.17f, 0.29f, 0.053f, 0.052f, 8);
            Paint(b, metal);
            Band(b, 0.162f, 0.178f, 0.057f, 0.057f, 8);
            Band(b, 0.282f, 0.298f, 0.056f, 0.056f, 8);
            return b.Build();
        }

        private static ArtModel MercHem(Finish trousers)
        {
            // Baggy trouser legs flaring out over the boots
            var b = new ModelBuilder("SpikyMercHem");
            Paint(b, trousers);
            Band(b, 0.33f, 0.43f, 0.086f, 0.104f, 8);
            Ring(b, 0.43f, 0.07f, 0.104f, 8, true);
            return b.Build();
        }

        #endregion

        #region Snow bunny

        private static ArtModel BunnyHead(Finish suit, Finish fur, Finish pink)
        {
            var b = new ModelBuilder("SnowBunnyHead");

            // The face in the hood's opening, ringed with white fluff
            b.Paint("Skin", SkinTone, 0.25f);
            b.Push().Translate(0f, -0.01f, 0.098f).Scale(1f, 1.05f, 0.42f).Ball(0.083f, 1).Pop();

            Paint(b, fur);
            b.Push().Translate(0f, -0.01f, 0.1f).RotateX(90f);
            Band(b, -0.012f, 0.012f, 0.093f, 0.093f, 12);
            Ring(b, 0.012f, 0.08f, 0.096f, 12, true);
            b.Pop();

            Eyes(b, 0.127f, 0f, 0.032f);
            Paint(b, pink);
            b.Push().Translate(0f, -0.026f, 0.131f).Scale(1.3f, 0.9f, 0.7f).Ball(0.013f, 0).Pop();

            // Long upright ears: the hood's pink outside, white fluff inside
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.052f, 0.085f, -0.02f).RotateZ(-side * 9f).RotateX(-8f);
                Paint(b, suit);
                b.Push().Scale(1f, 1f, 0.42f);
                b.Tube(V(0f, 0f, 0f), V(0f, 0.25f, 0f), 0.048f, 0.04f, 8, false, false);
                b.Translate(0f, 0.25f, 0f).Scale(1f, 1.15f, 1f).Ball(0.04f, 0);
                b.Pop();
                Paint(b, fur);
                b.Push().Translate(0f, 0f, 0.014f).Scale(0.6f, 1f, 0.22f);
                b.Tube(V(0f, 0.03f, 0f), V(0f, 0.24f, 0f), 0.046f, 0.036f, 8, false, true);
                b.Pop();
                b.Pop();
            }
            return b.Build();
        }

        private static ArtModel BunnyTorso(Finish fur)
        {
            var b = new ModelBuilder("SnowBunnyTorso");
            Paint(b, fur);
            b.Push().Translate(0f, 0.24f, 0.135f).Scale(1f, 1.35f, 0.5f).Ball(0.12f, 1, 0.06f, 11).Pop();   // belly
            b.Push().Translate(0f, 0.03f, -0.188f).Ball(0.07f, 1, 0.14f, 7).Pop();                          // tail
            Band(b, 0.53f, 0.6f, 0.186f, 0.14f, 12);                                                         // collar
            return b.Build();
        }

        private static ArtModel BunnyWristCuff(Finish fur)
        {
            var b = new ModelBuilder("SnowBunnyCuff");
            Paint(b, fur);
            Band(b, 0.26f, 0.33f, 0.059f, 0.061f, 8);
            Ring(b, 0.26f, 0.046f, 0.059f, 8, false);
            return b.Build();
        }

        private static ArtModel BunnyAnkleCuff(Finish fur)
        {
            var b = new ModelBuilder("SnowBunnyAnklet");
            Paint(b, fur);
            Band(b, 0.34f, 0.41f, 0.083f, 0.085f, 8);
            Ring(b, 0.34f, 0.068f, 0.083f, 8, false);
            return b.Build();
        }

        private static ArtModel BunnyDeck(Finish fur)
        {
            // A white heart near the nose of the pink board
            var b = new ModelBuilder("SnowBunnyDeck");
            Paint(b, fur);
            const float Y = 0.012f;
            Disc(b, -0.045f, Y, 0.47f, 0.06f, 10);
            Disc(b, 0.045f, Y, 0.47f, 0.06f, 10);
            b.Triangle(V(-0.1f, Y, 0.455f), V(0.1f, Y, 0.455f), V(0f, Y, 0.31f), V(0f, 1f, 0f));
            return b.Build();
        }

        #endregion

        #region Lost hiker

        private static ArtModel HikerHead(Finish red, Finish wool)
        {
            var b = new ModelBuilder("LostHikerHead");

            // Bobble hat in red and white rings, pulled down at the back, clear of the glasses
            b.Push().Translate(0f, 0.055f, 0f).RotateX(-10f);
            Paint(b, wool);
            Band(b, -0.018f, 0.03f, 0.15f, 0.15f, 12);
            Ring(b, -0.018f, 0.116f, 0.15f, 12, false);
            Ring(b, 0.03f, 0.138f, 0.15f, 12, true);
            Band(b, 0.065f, 0.1f, 0.133f, 0.115f, 12);
            Band(b, 0.13f, 0.152f, 0.085f, 0.045f, 12);
            Paint(b, red);
            Band(b, 0.03f, 0.065f, 0.14f, 0.133f, 12);
            Band(b, 0.1f, 0.13f, 0.115f, 0.085f, 12);
            Band(b, 0.152f, 0.162f, 0.045f, 0f, 12);
            b.Push().Translate(0f, 0.19f, -0.005f).Ball(0.048f, 1, 0.14f, 21).Pop();
            b.Pop();

            // Round dark glasses
            var lens = new Finish("Lens", new ArtColor(0.06f, 0.06f, 0.08f), 0.92f);
            var frame = new Finish("Frame", new ArtColor(0.12f, 0.09f, 0.08f), 0.5f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.043f, 0.008f, 0.121f).RotateX(90f);
                Paint(b, lens);
                b.Tube(V(0f, -0.004f, 0f), V(0f, 0.004f, 0f), 0.031f, 0.031f, 8);
                Paint(b, frame);
                Band(b, -0.006f, 0.006f, 0.035f, 0.035f, 8);
                Ring(b, 0.006f, 0.031f, 0.035f, 8, true);
                b.Pop();
                b.Push().Translate(side * 0.122f, 0.012f, 0.065f).Box(0.006f, 0.008f, 0.11f).Pop();
            }
            b.Push().Translate(0f, 0.014f, 0.128f).Box(0.024f, 0.008f, 0.008f).Pop();
            return b.Build();
        }

        private static ArtModel HikerTorso(Finish red)
        {
            var b = new ModelBuilder("LostHikerTorso");

            // Red stripes on the white jumper, a ribbed hem and a roll neck
            Paint(b, red);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.115f + i * 0.09f;
                Band(b, y, y + 0.045f, 0.178f, 0.178f, 12);
            }
            Band(b, 0.04f, 0.075f, 0.17f, 0.178f, 12);
            Band(b, 0.585f, 0.63f, 0.136f, 0.112f, 12);

            // Rucksack with a walking stick strapped behind it, the knob above the left shoulder
            b.Paint("Pack", new ArtColor(0.47f, 0.38f, 0.22f), 0.3f);
            b.Push().Translate(0f, 0.3f, -0.225f).Box(0.24f, 0.27f, 0.11f).Pop();
            b.Paint("Straps", new ArtColor(0.3f, 0.23f, 0.14f), 0.3f);
            b.Push().Translate(0f, 0.41f, -0.226f).Box(0.25f, 0.06f, 0.12f).Pop();
            b.Push().RotateY(-26f).Translate(0f, 0.33f, 0.178f).Box(0.035f, 0.26f, 0.012f).Pop();
            b.Push().RotateY(26f).Translate(0f, 0.33f, 0.178f).Box(0.035f, 0.26f, 0.012f).Pop();

            b.Paint("Stick", new ArtColor(0.55f, 0.36f, 0.19f), 0.3f);
            b.Tube(V(0.2f, -0.28f, -0.3f), V(-0.19f, 0.98f, -0.3f), 0.017f, 0.015f, 6);
            b.Push().Translate(-0.195f, 1f, -0.3f).Ball(0.026f, 0).Pop();
            return b.Build();
        }

        private static ArtModel HikerUpperSleeve(Finish red)
        {
            var b = new ModelBuilder("LostHikerSleeve");
            Paint(b, red);
            Band(b, 0.09f, 0.135f, 0.0615f, 0.0615f, 8);
            Band(b, 0.18f, 0.225f, 0.0615f, 0.0615f, 8);
            return b.Build();
        }

        private static ArtModel HikerLowerSleeve(Finish red)
        {
            var b = new ModelBuilder("LostHikerCuff");
            Paint(b, red);
            Band(b, 0.09f, 0.135f, 0.0505f, 0.0505f, 8);
            Band(b, 0.18f, 0.225f, 0.0505f, 0.0505f, 8);
            Band(b, 0.265f, 0.305f, 0.05f, 0.0475f, 8);
            return b.Build();
        }

        #endregion

        #region Neon rad

        private static ArtModel NeonHead(Finish yellow)
        {
            var b = new ModelBuilder("NeonRadHead");

            // Big hair with a mullet, a glowing headband and mirrored wraparound shades
            b.Paint("Hair", new ArtColor(0.42f, 0.24f, 0.12f), 0.3f);
            b.Push().Translate(0f, 0.045f, -0.035f).Scale(1.08f, 0.92f, 1.04f).Ball(0.138f, 1, 0.08f, 17).Pop();
            b.Push().Translate(0f, -0.005f, -0.095f).Scale(1f, -1f, 1f).TaperedBox(0.17f, 0.07f, 0.12f, 0.13f, 0.05f).Pop();

            Paint(b, yellow);
            b.Push().Translate(0f, 0f, -0.028f).Scale(1.02f, 1f, 1f);
            Band(b, 0.035f, 0.07f, 0.154f, 0.151f, 12);
            b.Pop();

            b.Paint("Shades", new ArtColor(0.8f, 0.88f, 0.98f), new ArtColor(0.04f, 0.12f, 0.16f), 0.92f, 0.5f);
            b.Push().Translate(0f, 0.012f, 0.127f).Box(0.1f, 0.034f, 0.012f).Pop();
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.075f, 0.012f, 0.1f).RotateY(side * 40f).Box(0.07f, 0.032f, 0.012f).Pop();
            }
            return b.Build();
        }

        private static ArtModel NeonTorso(Finish cyan, Finish yellow)
        {
            var b = new ModelBuilder("NeonRadTorso");

            // A cyan yoke, a yellow flash across the body, the zip and a bum bag
            Paint(b, cyan);
            Band(b, 0.34f, 0.43f, 0.178f, 0.178f, 12);

            Paint(b, yellow);
            SlopedBand(b, 0.22f, 0.024f, 0.179f, -MathF.Tan(22f * MathF.PI / 180f), 12);
            for (int i = 0; i < 4; i++)
            {
                // In four lengths, so refitted to the body it follows the chest's curve
                b.Push().Translate(0f, 0.12f + 0.1f * i, 0.173f).Box(0.014f, 0.1f, 0.008f).Pop();
            }
            Band(b, 0.045f, 0.075f, 0.178f, 0.178f, 12);

            b.Paint("Bag", new ArtColor(0.1f, 0.1f, 0.12f), 0.3f);
            b.Push().Translate(0f, 0.06f, 0.2f).Box(0.16f, 0.075f, 0.06f).Pop();
            return b.Build();
        }

        private static ArtModel NeonCuff(Finish magenta)
        {
            var b = new ModelBuilder("NeonRadCuff");
            Paint(b, magenta);
            Band(b, 0.26f, 0.31f, 0.0505f, 0.049f, 8);
            return b.Build();
        }

        private static ArtModel NeonLegWarmer(Finish yellow)
        {
            var b = new ModelBuilder("NeonRadWarmer");
            Paint(b, yellow);
            Band(b, 0.2f, 0.4f, 0.0725f, 0.074f, 8);
            Band(b, 0.2f, 0.218f, 0.077f, 0.077f, 8);
            return b.Build();
        }

        private static ArtModel NeonDeck(Finish cyan, Finish yellow)
        {
            // Two glowing stripes down the length of the board
            var b = new ModelBuilder("NeonRadDeck");
            Paint(b, cyan);
            b.Push().Translate(-0.07f, 0.012f, 0f).Box(0.03f, 0.004f, 1.3f).Pop();
            Paint(b, yellow);
            b.Push().Translate(0.07f, 0.012f, 0f).Box(0.03f, 0.004f, 1.3f).Pop();
            return b.Build();
        }

        #endregion

        #region Helpers

        // One surface: its part name, colour and finish. glow makes the part emit its own colour
        // at that strength (0 = not at all).
        private readonly struct Finish
        {
            public readonly string Name;
            public readonly ArtColor Color;
            public readonly ArtColor Emission;
            public readonly float Smoothness;
            public readonly float Metallic;

            public Finish(string name, ArtColor color, float smoothness, float metallic = 0f, float glow = 0f)
            {
                Name = name;
                Color = color;
                Emission = color.Scaled(glow);
                Smoothness = smoothness;
                Metallic = metallic;
            }

            public RiderSurface Surface => new RiderSurface(Color, Emission, Smoothness, Metallic);
        }

        private static void Paint(ModelBuilder b, in Finish finish)
        {
            b.Paint(finish.Name, finish.Color, finish.Emission, finish.Smoothness, finish.Metallic);
        }

        private static string ColorKey(ArtColor color)
        {
            return color.R.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + ","
                + color.G.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + ","
                + color.B.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static Vec3 V(float x, float y, float z)
        {
            return new Vec3(x, y, z);
        }

        private static Vec3 At(Vec3 point, float y)
        {
            return new Vec3(point.X, y, point.Z);
        }

        private static void Quad(ModelBuilder b, Vec3 p0, Vec3 p1, Vec3 p2, Vec3 p3, Vec3 outward)
        {
            b.Triangle(p0, p1, p2, outward);
            b.Triangle(p0, p2, p3, outward);
        }

        // An open band round the Y axis: a stripe, a cuff, a belt
        private static void Band(ModelBuilder b, float y0, float y1, float r0, float r1, int sides)
        {
            b.Tube(V(0f, y0, 0f), V(0f, y1, 0f), r0, r1, sides, false, false);
        }

        // A band round the Y axis whose rings slope across the body, rising toward +X by slope per
        // metre, while its wall stays upright: a sash or strap worn across a capsule hugs it as
        // closely on the low side as on the high side, where a tilted band would lean into it
        private static void SlopedBand(ModelBuilder b, float y, float halfHeight, float radius, float slope, int sides)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = MathF.PI * 2f * i / sides;
                float a1 = MathF.PI * 2f * (i + 1) / sides;
                float x0 = MathF.Cos(a0) * radius, z0 = MathF.Sin(a0) * radius;
                float x1 = MathF.Cos(a1) * radius, z1 = MathF.Sin(a1) * radius;
                float y0 = y + slope * x0, y1 = y + slope * x1;
                float middle = (a0 + a1) * 0.5f;
                Vec3 normal = V(MathF.Cos(middle), 0f, MathF.Sin(middle));
                b.Triangle(V(x0, y0 - halfHeight, z0), V(x1, y1 - halfHeight, z1), V(x1, y1 + halfHeight, z1), normal);
                b.Triangle(V(x0, y0 - halfHeight, z0), V(x1, y1 + halfHeight, z1), V(x0, y0 + halfHeight, z0), normal);
            }
        }

        // A flat ring round the Y axis at height y, facing up or down (closes the open end of a band).
        // Its corners line up with a band's when sides is a multiple of four.
        private static void Ring(ModelBuilder b, float y, float inner, float outer, int sides, bool facingUp)
        {
            Vec3 normal = facingUp ? V(0f, 1f, 0f) : V(0f, -1f, 0f);
            for (int i = 0; i < sides; i++)
            {
                float a0 = MathF.PI * 2f * i / sides;
                float a1 = MathF.PI * 2f * (i + 1) / sides;
                Vec3 i0 = V(MathF.Cos(a0) * inner, y, MathF.Sin(a0) * inner);
                Vec3 i1 = V(MathF.Cos(a1) * inner, y, MathF.Sin(a1) * inner);
                Vec3 o0 = V(MathF.Cos(a0) * outer, y, MathF.Sin(a0) * outer);
                Vec3 o1 = V(MathF.Cos(a1) * outer, y, MathF.Sin(a1) * outer);
                b.Triangle(i0, o0, o1, normal);
                b.Triangle(i0, o1, i1, normal);
            }
        }

        // A flat disc facing up, centred on (x, y, z)
        private static void Disc(ModelBuilder b, float x, float y, float z, float radius, int sides)
        {
            Vec3 centre = V(x, y, z);
            for (int i = 0; i < sides; i++)
            {
                float a0 = MathF.PI * 2f * i / sides;
                float a1 = MathF.PI * 2f * (i + 1) / sides;
                b.Triangle(centre, V(x + MathF.Cos(a0) * radius, y, z + MathF.Sin(a0) * radius),
                    V(x + MathF.Cos(a1) * radius, y, z + MathF.Sin(a1) * radius), V(0f, 1f, 0f));
            }
        }

        // A solid of revolution round the Y axis through (height, radius) pairs, open at both ends;
        // a last radius of zero closes the top in a point
        private static void Profile(ModelBuilder b, int sides, params float[] heightRadius)
        {
            for (int i = 0; i + 3 < heightRadius.Length; i += 2)
            {
                b.Tube(V(0f, heightRadius[i], 0f), V(0f, heightRadius[i + 2], 0f),
                    heightRadius[i + 1], heightRadius[i + 3], sides, false, false);
            }
        }

        // Part of a solid ring round the Y axis, from angle a0 to a1 (degrees: 0 is +Z, 90 is
        // +X), between heights y0 and y1, its outside at radius r and depth d thick, with a top
        // and bottom but open ends: a goggle frame, a lens, a strap
        private static void Arc(ModelBuilder b, float a0, float a1, float y0, float y1, float r, float d, int steps)
        {
            Vec3 up = V(0f, 1f, 0f), down = V(0f, -1f, 0f), top = V(0f, y1, 0f), bottom = V(0f, y0, 0f);
            for (int i = 0; i < steps; i++)
            {
                float t0 = (a0 + (a1 - a0) * i / steps) * MathF.PI / 180f;
                float t1 = (a0 + (a1 - a0) * (i + 1) / steps) * MathF.PI / 180f;
                Vec3 o0 = V(MathF.Sin(t0) * r, 0f, MathF.Cos(t0) * r), o1 = V(MathF.Sin(t1) * r, 0f, MathF.Cos(t1) * r);
                Vec3 i0 = V(MathF.Sin(t0) * (r - d), 0f, MathF.Cos(t0) * (r - d)), i1 = V(MathF.Sin(t1) * (r - d), 0f, MathF.Cos(t1) * (r - d));
                Vec3 out0 = V(MathF.Sin((t0 + t1) * 0.5f), 0f, MathF.Cos((t0 + t1) * 0.5f));
                Quad(b, o0 + bottom, o1 + bottom, o1 + top, o0 + top, out0);
                Quad(b, o0 + top, o1 + top, i1 + top, i0 + top, up);
                Quad(b, o0 + bottom, i0 + bottom, i1 + bottom, o1 + bottom, down);
            }
        }

        #endregion
    }
}
