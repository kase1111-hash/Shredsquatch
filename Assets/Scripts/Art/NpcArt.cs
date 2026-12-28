using System;
using Shredsquatch.Npc;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The riders on the slope as chunky, flat-shaded toys: one model per bone (NpcBone order),
    /// each built in that bone's own space (see NpcBone and NpcRig), so the game can skin them
    /// into one mesh per rider. A part name is one surface: the same name always has the same
    /// finish across a rider's bones, and a rider uses at most eight of them. Outfits are
    /// original designs in the spirit of 80s and 90s ski films.
    /// </summary>
    public static partial class NpcArt
    {
        public const int MaxParts = 8;

        private sealed class Finish
        {
            public string Name;
            public ArtColor Color;
            public ArtColor Emission;
            public float Smoothness;
            public float Metallic;
        }

        private enum Hat { None, Headband, Beanie, Helmet, FurHat, BobbleCap, Earmuffs, DinoHood, FlatCap, BakerCap, HockeyHelmet, StripedCap, SteamHat, SantaHat, ElfHat }

        private enum Hair { None, Mullet, Tufts, Ponytail, SideTufts, Slicked, Bun, Curls, LowTail }

        private enum Eyewear { None, Aviators, Shades, Goggles, Round, Clear }

        private enum Detail { Flash, Plaid, ChestStripe, FurCollar, Chevron, FairIsle, Fluffy, SuitAndTie, Bib, DuckRing, SpeedSuit, Dinosaur, Patrol, Scarf, Puffy, Apron, Towel, SkateDress, Jersey, GoaliePads, Stripes, Santa, Elf }

        private sealed class Outfit
        {
            public NpcStyle Style;
            public Finish Top, Bottom, Accent, Skin, HairColour, Gear, Dark;
            public Finish Gloves, Boots, Cuffs, Poles, Grips, Lens, Stripe;
            public Hat Hat;
            public Hair Hair;
            public Eyewear Eyewear;
            public Detail Detail;
            public bool Moustache, Beard, GogglesUp, Socks, Smile;

            /// <summary>A briefcase hangs from the left glove by its handle.</summary>
            public bool Briefcase;

            /// <summary>The helmet's own colour (null: the top's), or the bobble cap's (null: the accent's).</summary>
            public Finish HatColour;

            /// <summary>The bobble cap's band and bobble; null: the top's.</summary>
            public Finish HatBand;

            /// <summary>How oversized the helmet is.</summary>
            public float HatSize = 1f;

            /// <summary>The number on a bib or a speed suit.</summary>
            public string Number;

            /// <summary>The snowmobile's lamps: its turning beacon and its headlight.</summary>
            public Finish Beacon, Lamp;

            /// <summary>Baggy clothes: wider torso and limbs.</summary>
            public float Bulk = 1f;
        }

        /// <summary>The rider's body: one model per bone, in NpcBone order (bones a style does not use are empty).</summary>
        public static ArtModel[] BuildBody(NpcArchetype archetype)
        {
            return BuildBody(archetype, NpcKit.Riding);
        }

        /// <summary>
        /// The body with all it rides with, without its skis, or on foot in its boots alone: any archetype can be
        /// built on foot, to stand, walk, sit or lie (NpcStyle.OnFoot).
        /// </summary>
        public static ArtModel[] BuildBody(NpcArchetype archetype, NpcKit kit)
        {
            Outfit outfit = OutfitFor(archetype);
            var models = new ArtModel[NpcRig.BoneCount];
            for (int i = 0; i < models.Length; i++)
            {
                models[i] = BuildBone(archetype, outfit, (NpcBone)i, kit);
            }
            return models;
        }

        /// <summary>
        /// The business mogul's gold (his skis, poles and clasps) as a bare surface with no
        /// triangles: the material the gold flecks of a mug are drawn with, the same as his skis'.
        /// </summary>
        public static ArtPart GoldFinish()
        {
            Finish f = OutfitFor(NpcArchetype.BusinessMogul).Gear;
            return new ArtPart { Name = f.Name, Color = f.Color, Emission = f.Emission, Smoothness = f.Smoothness, Metallic = f.Metallic };
        }

        public static ArtModel BuildBone(NpcArchetype archetype, NpcBone bone)
        {
            return BuildBone(archetype, OutfitFor(archetype), bone, NpcKit.Riding);
        }

        /// <summary>
        /// May this archetype be laid flat on its back (NpcPoseInput.Lie)? Not with a tail, an inflatable ring or a
        /// ponytail behind it: they would go through the bed.
        /// </summary>
        public static bool LiesFlat(NpcArchetype archetype)
        {
            return archetype != NpcArchetype.Dinosaur && archetype != NpcArchetype.Beginner && archetype != NpcArchetype.SkiBunny;
        }

        /// <summary>One bone's model with one of the kits (see BuildBody).</summary>
        public static ArtModel BuildBone(NpcArchetype archetype, NpcBone bone, NpcKit kit)
        {
            return BuildBone(archetype, OutfitFor(archetype), bone, kit);
        }

        private static ArtModel BuildBone(NpcArchetype archetype, Outfit o, NpcBone bone, NpcKit kit)
        {
            bool gear = kit != NpcKit.OnFoot && kit != NpcKit.Skates, sled = o.Style == NpcStyle.Snowmobile;
            var b = new ModelBuilder("Npc/" + archetype + "/" + bone + (kit == NpcKit.Riding ? "" : "/" + kit));
            switch (bone)
            {
                case NpcBone.Torso: Torso(b, o); break;
                case NpcBone.Head: Head(b, o); break;
                case NpcBone.UpperArmL:
                case NpcBone.UpperArmR: UpperArm(b, o); break;
                case NpcBone.ForearmL: Forearm(b, o, true); break;
                case NpcBone.ForearmR: Forearm(b, o, false); break;
                case NpcBone.ThighL:
                case NpcBone.ThighR: Thigh(b, o); break;
                case NpcBone.ShinL:
                case NpcBone.ShinR: Shin(b, o); break;
                case NpcBone.FootL:
                case NpcBone.FootR: Foot(b, o, kit); break;
                case NpcBone.PoleL:
                    if (gear && o.Style == NpcStyle.Skier) Pole(b, o);
                    else if (gear && sled) Flag(b, o);
                    break;
                case NpcBone.PoleR:
                    if (gear && o.Style == NpcStyle.Skier) Pole(b, o);
                    else if (gear && sled) Beacon(b, o);
                    break;
                case NpcBone.Board:
                    if (gear && o.Style == NpcStyle.Boarder) Board(b, o);
                    else if (gear && sled) Snowmobile(b, o);
                    else if (gear && o.Style == NpcStyle.Sled) WoodenSled(b, o);
                    else if (gear && o.Style == NpcStyle.Tube) InflatableTube(b, o);
                    else if (gear && o.Style == NpcStyle.Toboggan) Toboggan(b, o);
                    break;
            }
            return b.Build();
        }

        #region Outfits

        private static Finish F(string name, float r, float g, float b, float smoothness, float metallic = 0f, float glow = 0f)
        {
            var color = new ArtColor(r, g, b);
            return new Finish
            {
                Name = name,
                Color = color,
                Emission = glow > 0f ? color.Scaled(glow) : ArtColor.Black,
                Smoothness = smoothness,
                Metallic = metallic
            };
        }

        private static Outfit OutfitFor(NpcArchetype archetype)
        {
            switch (archetype)
            {
                case NpcArchetype.PowderBro: return PowderBro();
                case NpcArchetype.Instructor: return Instructor();
                case NpcArchetype.LodgeSnob: return LodgeSnob();
                case NpcArchetype.Rival: return Rival();
                case NpcArchetype.OldTimer: return OldTimer();
                case NpcArchetype.SkiBunny: return SkiBunny();
                case NpcArchetype.SchoolKid: return SchoolKid();
                case NpcArchetype.Beginner: return Beginner();
                case NpcArchetype.RetroRacer: return RetroRacer();
                case NpcArchetype.Dinosaur: return Dinosaur();
                case NpcArchetype.SledKid: return SledKid();
                case NpcArchetype.TubeRider: return TubeRider();
                case NpcArchetype.TobogganPair: return TobogganPair();
                case NpcArchetype.BusinessMogul: return BusinessMogul();
                case NpcArchetype.PatrolSkier: return Patroller(NpcStyle.Skier);
                case NpcArchetype.PatrolSled: return Patroller(NpcStyle.Snowmobile);
                default: return HotDogger();
            }
        }

        // Teal one-piece with a hot pink flash, pink headband, blond mullet, red skis
        private static Outfit HotDogger()
        {
            Finish suit = F("Suit", 0.10f, 0.76f, 0.71f, 0.25f);
            Finish flash = F("Flash", 1.00f, 0.25f, 0.64f, 0.25f, 0f, 0.22f);
            Finish white = F("White", 0.95f, 0.96f, 1.00f, 0.25f);
            Finish dark = F("Dark", 0.12f, 0.12f, 0.15f, 0.25f);
            return new Outfit
            {
                Style = NpcStyle.Skier,
                Top = suit, Bottom = suit, Accent = flash,
                Skin = F("Skin", 1.00f, 0.80f, 0.66f, 0.25f),
                HairColour = F("Hair", 1.00f, 0.86f, 0.35f, 0.30f),
                Gear = F("Skis", 0.90f, 0.12f, 0.14f, 0.50f),
                Dark = dark, Gloves = white, Boots = white, Cuffs = flash, Poles = dark, Grips = flash,
                Stripe = flash, Lens = dark,
                Hat = Hat.Headband, Hair = Hair.Mullet, Eyewear = Eyewear.None, Detail = Detail.Flash
            };
        }

        // Baggy red flannel, olive pants, orange beanie with lime goggles up, lime board
        private static Outfit PowderBro()
        {
            Finish dark = F("Dark", 0.13f, 0.13f, 0.16f, 0.25f);
            Finish beanie = F("Beanie", 1.00f, 0.52f, 0.08f, 0.10f, 0f, 0.10f);
            Finish board = F("Board", 0.55f, 0.90f, 0.15f, 0.50f, 0f, 0.08f);
            return new Outfit
            {
                Style = NpcStyle.Boarder,
                Top = F("Flannel", 0.85f, 0.16f, 0.14f, 0.12f),
                Bottom = F("Pants", 0.42f, 0.48f, 0.22f, 0.12f),
                Accent = beanie,
                Skin = F("Skin", 0.86f, 0.62f, 0.44f, 0.25f),
                HairColour = F("Hair", 0.42f, 0.26f, 0.12f, 0.25f),
                Gear = board, Dark = dark, Gloves = beanie, Boots = dark, Cuffs = dark,
                Poles = dark, Grips = dark, Stripe = dark, Lens = board,
                Hat = Hat.Beanie, Hair = Hair.Tufts, Eyewear = Eyewear.None, Detail = Detail.Plaid,
                GogglesUp = true, Bulk = 1.12f
            };
        }

        // Red jacket with a white stripe, white trousers, aviators, mullet and moustache, navy skis
        private static Outfit Instructor()
        {
            Finish white = F("White", 0.95f, 0.96f, 1.00f, 0.25f);
            Finish dark = F("Dark", 0.10f, 0.10f, 0.12f, 0.25f);
            Finish skis = F("Skis", 0.12f, 0.18f, 0.48f, 0.50f);
            return new Outfit
            {
                Style = NpcStyle.Skier,
                Top = F("Jacket", 0.88f, 0.12f, 0.12f, 0.25f),
                Bottom = white, Accent = white,
                Skin = F("Skin", 0.96f, 0.74f, 0.58f, 0.25f),
                HairColour = F("Hair", 0.45f, 0.27f, 0.12f, 0.30f),
                Gear = skis, Dark = dark, Gloves = dark, Boots = dark, Cuffs = white, Poles = skis, Grips = dark,
                Stripe = white, Lens = F("Lens", 0.15f, 0.55f, 0.65f, 0.90f, 0.35f, 0.15f),
                Hat = Hat.None, Hair = Hair.Mullet, Eyewear = Eyewear.Aviators, Detail = Detail.ChestStripe,
                Moustache = true
            };
        }

        // Gold jacket, fur hat, collar and cuffs, black stretch pants, shades, white skis, gold poles
        private static Outfit LodgeSnob()
        {
            Finish gold = F("Gold", 0.98f, 0.74f, 0.18f, 0.30f, 0f, 0.06f);
            Finish fur = F("Fur", 0.96f, 0.92f, 0.82f, 0.06f);
            Finish black = F("Pants", 0.10f, 0.10f, 0.12f, 0.30f);
            Finish skis = F("Skis", 0.95f, 0.95f, 0.98f, 0.50f);
            return new Outfit
            {
                Style = NpcStyle.Skier,
                Top = gold, Bottom = black, Accent = fur,
                Skin = F("Skin", 1.00f, 0.84f, 0.74f, 0.25f),
                HairColour = fur,
                Gear = skis, Dark = black, Gloves = black, Boots = skis, Cuffs = fur, Poles = gold, Grips = black,
                Stripe = gold, Lens = F("Shades", 0.06f, 0.06f, 0.08f, 0.90f, 0.30f),
                Hat = Hat.FurHat, Hair = Hair.None, Eyewear = Eyewear.Shades, Detail = Detail.FurCollar
            };
        }

        // Blue team suit with a yellow chevron, navy pants, helmet, orange mirrored goggles, white board
        private static Outfit Rival()
        {
            Finish team = F("Team", 0.12f, 0.36f, 0.95f, 0.30f);
            Finish stripe = F("Stripe", 1.00f, 0.85f, 0.10f, 0.25f, 0f, 0.14f);
            Finish dark = F("Dark", 0.10f, 0.10f, 0.12f, 0.25f);
            return new Outfit
            {
                Style = NpcStyle.Boarder,
                Top = team, Bottom = F("Pants", 0.08f, 0.12f, 0.35f, 0.25f), Accent = stripe,
                Skin = F("Skin", 0.55f, 0.36f, 0.24f, 0.25f),
                HairColour = dark,
                Gear = F("Board", 0.95f, 0.95f, 0.98f, 0.50f), Dark = dark, Gloves = dark, Boots = dark,
                Cuffs = stripe, Poles = dark, Grips = dark, Stripe = stripe,
                Lens = F("Mirror", 1.00f, 0.55f, 0.15f, 0.90f, 0.40f, 0.15f),
                Hat = Hat.Helmet, Hair = Hair.None, Eyewear = Eyewear.Goggles, Detail = Detail.Chevron
            };
        }

        // Cream jumper with red bands, red bobble cap and socks, tweed breeches, white beard, wooden skis
        private static Outfit OldTimer()
        {
            Finish wool = F("Wool", 0.93f, 0.88f, 0.76f, 0.08f);
            Finish knit = F("Knit", 0.80f, 0.16f, 0.16f, 0.10f, 0f, 0.08f);
            Finish tweed = F("Tweed", 0.48f, 0.33f, 0.20f, 0.12f);
            Finish wood = F("Wood", 0.72f, 0.47f, 0.24f, 0.45f);
            Finish dark = F("Dark", 0.14f, 0.11f, 0.10f, 0.25f);
            return new Outfit
            {
                Style = NpcStyle.Skier,
                Top = wool, Bottom = tweed, Accent = knit,
                Skin = F("Skin", 0.98f, 0.72f, 0.60f, 0.25f),
                HairColour = F("Beard", 0.92f, 0.92f, 0.94f, 0.15f),
                Gear = wood, Dark = dark, Gloves = knit, Boots = tweed, Cuffs = knit, Poles = wood, Grips = dark,
                Stripe = knit, Lens = dark,
                Hat = Hat.BobbleCap, Hair = Hair.SideTufts, Eyewear = Eyewear.None, Detail = Detail.FairIsle,
                Beard = true, Socks = true
            };
        }

        // Pastel pink one-piece, white fluffy trim and earmuffs, mint belt, ponytail, lilac board
        private static Outfit SkiBunny()
        {
            Finish pastel = F("Pastel", 1.00f, 0.72f, 0.86f, 0.25f);
            Finish mint = F("Mint", 0.55f, 0.95f, 0.80f, 0.25f, 0f, 0.14f);
            Finish fluff = F("Fluff", 0.98f, 0.98f, 1.00f, 0.08f);
            Finish dark = F("Dark", 0.12f, 0.10f, 0.12f, 0.25f);
            return new Outfit
            {
                Style = NpcStyle.Boarder,
                Top = pastel, Bottom = pastel, Accent = mint,
                Skin = F("Skin", 0.66f, 0.45f, 0.30f, 0.25f),
                HairColour = F("Hair", 0.24f, 0.14f, 0.08f, 0.30f),
                Gear = F("Board", 0.74f, 0.58f, 1.00f, 0.50f), Dark = dark, Gloves = fluff, Boots = fluff,
                Cuffs = fluff, Poles = dark, Grips = dark, Stripe = mint, Lens = dark,
                Hat = Hat.Earmuffs, Hair = Hair.Ponytail, Eyewear = Eyewear.None, Detail = Detail.Fluffy
            };
        }

        // Sky-blue snowsuit, an orange ski-school bib with a number, a helmet and goggles a size too big,
        // short red skis (the whole kid is drawn smaller: NpcArchetypeInfo.Size)
        private static Outfit SchoolKid()
        {
            Finish suit = F("Suit", 0.25f, 0.66f, 1.00f, 0.20f);
            Finish bib = F("Bib", 1.00f, 0.50f, 0.10f, 0.20f, 0f, 0.14f);
            Finish white = F("White", 0.96f, 0.96f, 1.00f, 0.20f);
            Finish dark = F("Dark", 0.10f, 0.10f, 0.14f, 0.25f);
            Finish helmet = F("Helmet", 0.55f, 0.88f, 0.16f, 0.30f, 0f, 0.08f);
            return new Outfit
            {
                Style = NpcStyle.Skier,
                Top = suit, Bottom = suit, Accent = bib,
                Skin = F("Skin", 0.98f, 0.77f, 0.62f, 0.25f),
                HairColour = dark,
                Gear = F("Skis", 0.95f, 0.18f, 0.20f, 0.50f), Dark = dark, Gloves = helmet, Boots = dark, Cuffs = white,
                Poles = dark, Grips = helmet, Stripe = white, Lens = F("Mirror", 1.00f, 0.42f, 0.70f, 0.90f, 0.30f, 0.15f),
                Hat = Hat.Helmet, HatColour = helmet, HatSize = 1.22f, Hair = Hair.None, Eyewear = Eyewear.Goggles, Detail = Detail.Bib,
                Number = "3", Bulk = 1.08f
            };
        }

        // Puffy raspberry coat and purple trousers, a yellow bobble cap, and an inflatable duck round the waist
        private static Outfit Beginner()
        {
            Finish coat = F("Coat", 0.88f, 0.18f, 0.45f, 0.20f);
            Finish duck = F("Duck", 1.00f, 0.86f, 0.12f, 0.30f, 0f, 0.12f);
            Finish beak = F("Beak", 1.00f, 0.48f, 0.08f, 0.25f);
            Finish dark = F("Dark", 0.12f, 0.10f, 0.14f, 0.25f);
            return new Outfit
            {
                Style = NpcStyle.Skier,
                Top = coat, Bottom = F("Pants", 0.36f, 0.24f, 0.62f, 0.20f), Accent = duck,
                Skin = F("Skin", 0.74f, 0.52f, 0.36f, 0.25f),
                HairColour = dark,
                Gear = F("Skis", 0.20f, 0.72f, 0.86f, 0.50f), Dark = dark, Gloves = beak, Boots = dark, Cuffs = duck,
                Poles = dark, Grips = beak, Stripe = beak, Lens = dark,
                Hat = Hat.BobbleCap, Hair = Hair.None, Eyewear = Eyewear.None, Detail = Detail.DuckRing,
                Bulk = 1.22f
            };
        }

        // Violet speed suit with white and yellow stripes and a start number front and back, yellow helmet, goggles
        private static Outfit RetroRacer()
        {
            Finish suit = F("Suit", 0.44f, 0.20f, 0.86f, 0.30f);
            Finish yellow = F("Stripe", 1.00f, 0.84f, 0.12f, 0.25f, 0f, 0.12f);
            Finish white = F("White", 0.96f, 0.96f, 1.00f, 0.25f);
            Finish dark = F("Dark", 0.10f, 0.10f, 0.12f, 0.25f);
            return new Outfit
            {
                Style = NpcStyle.Skier,
                Top = suit, Bottom = suit, Accent = yellow,
                Skin = F("Skin", 0.60f, 0.40f, 0.27f, 0.25f),
                HairColour = dark,
                Gear = F("Skis", 0.98f, 0.45f, 0.10f, 0.50f), Dark = dark, Gloves = white, Boots = white, Cuffs = yellow,
                Poles = white, Grips = dark, Stripe = white, Lens = F("Mirror", 0.20f, 0.70f, 0.95f, 0.90f, 0.40f, 0.15f),
                Hat = Hat.Helmet, HatColour = yellow, Hair = Hair.None, Eyewear = Eyewear.Goggles, Detail = Detail.SpeedSuit,
                Number = "7", Socks = false, Bulk = 0.92f
            };
        }

        // A dinosaur costume: green, a cream belly, orange spines from the hood down the tail, a face in its open mouth
        private static Outfit Dinosaur()
        {
            Finish green = F("Costume", 0.24f, 0.74f, 0.32f, 0.12f);
            Finish belly = F("Belly", 0.97f, 0.93f, 0.70f, 0.12f);
            Finish spine = F("Spines", 1.00f, 0.50f, 0.12f, 0.15f, 0f, 0.14f);
            Finish dark = F("Dark", 0.09f, 0.10f, 0.10f, 0.25f);
            return new Outfit
            {
                Style = NpcStyle.Boarder,
                Top = green, Bottom = green, Accent = spine,
                Skin = F("Skin", 1.00f, 0.80f, 0.68f, 0.25f),
                HairColour = dark,
                Gear = F("Board", 0.98f, 0.70f, 0.16f, 0.50f), Dark = dark, Gloves = green, Boots = green, Cuffs = belly,
                Poles = dark, Grips = dark, Stripe = belly, Lens = dark,
                Hat = Hat.DinoHood, Hair = Hair.None, Eyewear = Eyewear.None, Detail = Detail.Dinosaur,
                Bulk = 1.16f
            };
        }

        // Ski patrol: a plain orange jacket with PATROL across the back, black trousers, white helmet, a radio on
        // the shoulder; on black skis, or astride an orange snowmobile
        private static Outfit Patroller(NpcStyle style)
        {
            Finish jacket = F("Jacket", 1.00f, 0.36f, 0.06f, 0.25f, 0f, 0.12f);
            Finish white = F("White", 0.97f, 0.97f, 1.00f, 0.25f, 0f, 0.10f);
            Finish dark = F("Dark", 0.09f, 0.09f, 0.11f, 0.25f);
            bool sled = style == NpcStyle.Snowmobile;
            return new Outfit
            {
                Style = style,
                Top = jacket, Bottom = dark, Accent = white,
                Skin = sled ? F("Skin", 0.62f, 0.42f, 0.28f, 0.25f) : F("Skin", 0.96f, 0.75f, 0.60f, 0.25f),
                HairColour = F("Hair", 0.40f, 0.22f, 0.10f, 0.30f),
                Gear = sled ? F("Skis", 0.58f, 0.62f, 0.68f, 0.45f, 0.30f) : F("Skis", 0.16f, 0.17f, 0.20f, 0.50f),
                Dark = dark, Gloves = dark, Boots = dark, Cuffs = white, Poles = white, Grips = dark, Stripe = white,
                Lens = F("Mirror", 0.98f, 0.76f, 0.20f, 0.90f, 0.40f, 0.12f),
                Beacon = F("Beacon", 1.00f, 0.62f, 0.05f, 0.30f, 0f, 0.35f), Lamp = F("Lamp", 1.00f, 0.95f, 0.72f, 0.30f, 0f, 0.35f),
                Hat = Hat.Helmet, HatColour = white, Hair = Hair.None, Eyewear = Eyewear.Goggles, Detail = Detail.Patrol,
                Moustache = !sled, Bulk = 1.05f
            };
        }

        // Charcoal suit, white shirt and red tie, slicked-back black hair, dark shades, a black
        // briefcase, gold skis and gold poles
        private static Outfit BusinessMogul()
        {
            Finish suit = F("Suit", 0.16f, 0.17f, 0.22f, 0.25f);
            Finish shirt = F("Shirt", 0.96f, 0.96f, 0.98f, 0.25f);
            Finish dark = F("Dark", 0.07f, 0.07f, 0.08f, 0.30f);
            Finish gold = F("Skis", 1.00f, 0.80f, 0.22f, 0.55f, 0.40f, 0.30f);
            return new Outfit
            {
                Style = NpcStyle.Skier,
                Top = suit, Bottom = suit, Accent = F("Tie", 0.85f, 0.10f, 0.14f, 0.25f),
                Skin = F("Skin", 0.98f, 0.78f, 0.64f, 0.25f),
                HairColour = F("Hair", 0.10f, 0.08f, 0.07f, 0.50f),
                Gear = gold, Dark = dark, Gloves = dark, Boots = dark, Cuffs = shirt, Poles = gold, Grips = dark,
                Stripe = shirt, Lens = F("Shades", 0.05f, 0.05f, 0.07f, 0.85f),
                Hat = Hat.None, Hair = Hair.Slicked, Eyewear = Eyewear.Shades, Detail = Detail.SuitAndTie,
                Briefcase = true
            };
        }

        #endregion

        #region Bones

        private static void Paint(ModelBuilder b, Finish f)
        {
            b.Paint(f.Name, f.Color, f.Emission, f.Smoothness, f.Metallic);
        }

        private static Vec3 P(float x, float y, float z)
        {
            return new Vec3(x, y, z);
        }

        // Pelvis at the origin, the spine up +Y, the chest toward +Z
        private static void Torso(ModelBuilder b, Outfit o)
        {
            float k = o.Bulk;

            Paint(b, o.Bottom);
            b.Push().Translate(0f, -0.11f, -0.01f).TaperedBox(0.30f * k, 0.22f * k, 0.20f, 0.33f * k, 0.23f * k).Pop();

            Paint(b, o.Top);
            b.Push().Translate(0f, 0.06f, 0f).TaperedBox(0.33f * k, 0.235f * k, 0.34f, 0.42f * k, 0.26f * k).Pop();
            b.Push().Translate(0f, 0.445f, 0f).Box(0.47f * k, 0.11f, 0.25f * k).Pop();

            Paint(b, o.Skin);
            b.Tube(P(0f, 0.48f, 0f), P(0f, 0.57f, 0f), 0.062f, 0.058f, 6);

            float front = 0.13f * k;
            switch (o.Detail)
            {
                case Detail.Flash:
                    // A lightning flash across the chest and back, a zip and a neon collar
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, 0.25f, front + 0.005f).RotateZ(28f).Box(0.40f, 0.075f, 0.02f).Pop();
                    b.Push().Translate(0f, 0.25f, -front - 0.005f).RotateZ(-28f).Box(0.40f, 0.075f, 0.02f).Pop();
                    b.Tube(P(0f, 0.47f, 0f), P(0f, 0.52f, 0f), 0.085f, 0.08f, 8);
                    Paint(b, o.HairColour);
                    b.Push().Translate(0f, 0.27f, front + 0.008f).Box(0.022f, 0.30f, 0.012f).Pop();
                    break;

                case Detail.Plaid:
                    // Flannel checks: dark bands round the body and down the front
                    Paint(b, o.Dark);
                    b.Push().Translate(0f, 0.16f, 0f).Box(0.375f * k, 0.045f, 0.255f * k).Pop();
                    b.Push().Translate(0f, 0.31f, 0f).Box(0.41f * k, 0.045f, 0.265f * k).Pop();
                    b.Push().Translate(-0.08f, 0.24f, front + 0.004f).Box(0.035f, 0.34f, 0.012f).Pop();
                    b.Push().Translate(0.08f, 0.24f, front + 0.004f).Box(0.035f, 0.34f, 0.012f).Pop();
                    break;

                case Detail.ChestStripe:
                    // A white band across the chest and a white collar
                    Paint(b, o.Stripe);
                    b.Push().Translate(0f, 0.30f, 0f).Box(0.405f * k, 0.07f, 0.268f * k).Pop();
                    b.Tube(P(0f, 0.47f, 0f), P(0f, 0.53f, 0f), 0.085f, 0.08f, 8);
                    break;

                case Detail.FurCollar:
                    // A big fur collar and a row of black buttons
                    Paint(b, o.Accent);
                    b.Tube(P(0f, 0.43f, 0f), P(0f, 0.55f, 0f), 0.125f, 0.105f, 8);
                    Paint(b, o.Dark);
                    for (int i = 0; i < 3; i++)
                    {
                        b.Push().Translate(0f, 0.12f + 0.09f * i, front + 0.004f).Box(0.03f, 0.03f, 0.02f).Pop();
                    }
                    break;

                case Detail.Chevron:
                    // Team colours: a chevron on the chest and a band over the shoulders
                    Paint(b, o.Stripe);
                    b.Push().Translate(-0.075f, 0.26f, front + 0.005f).RotateZ(-35f).Box(0.21f, 0.055f, 0.02f).Pop();
                    b.Push().Translate(0.075f, 0.26f, front + 0.005f).RotateZ(35f).Box(0.21f, 0.055f, 0.02f).Pop();
                    b.Push().Translate(0f, 0.40f, 0f).Box(0.48f * k, 0.035f, 0.262f * k).Pop();
                    break;

                case Detail.FairIsle:
                    // Knitted bands and a roll neck
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, 0.18f, 0f).Box(0.38f * k, 0.05f, 0.256f * k).Pop();
                    b.Push().Translate(0f, 0.36f, 0f).Box(0.42f * k, 0.06f, 0.268f * k).Pop();
                    Paint(b, o.Top);
                    b.Tube(P(0f, 0.47f, 0f), P(0f, 0.56f, 0f), 0.078f, 0.072f, 8);
                    break;

                case Detail.Fluffy:
                    // A fluffy collar and a mint belt
                    Paint(b, o.Cuffs);
                    b.Tube(P(0f, 0.45f, 0f), P(0f, 0.54f, 0f), 0.1f, 0.09f, 6);
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, 0.085f, 0f).Box(0.345f * k, 0.05f, 0.245f * k).Pop();
                    break;

                case Detail.SuitAndTie:
                    // The shirt in the open front of the jacket and its collar, a tie down the middle
                    Paint(b, o.Stripe);
                    b.Push().Translate(0f, 0.33f, front + 0.004f).Box(0.13f, 0.20f, 0.012f).Pop();
                    b.Tube(P(0f, 0.46f, 0f), P(0f, 0.52f, 0f), 0.075f, 0.072f, 8);
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, 0.415f, front + 0.012f).Box(0.05f, 0.04f, 0.02f).Pop();
                    b.Push().Translate(0f, 0.30f, front + 0.012f).Box(0.045f, 0.20f, 0.012f).Pop();
                    b.Push().Translate(0f, 0.195f, front + 0.012f).RotateZ(45f).Box(0.032f, 0.032f, 0.012f).Pop();
                    break;

                case Detail.Bib:
                    // A ski-school bib over the snowsuit, its number front and back
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, 0.285f, 0f).Box(0.42f * k, 0.30f, 0.275f * k).Pop();
                    Paint(b, o.Stripe);
                    b.Push().Translate(0f, 0.115f, 0f).Box(0.40f * k, 0.035f, 0.28f * k).Pop();
                    Number(b, o, 0.29f, 0.139f * k, 0.042f);
                    break;

                case Detail.DuckRing:
                    // Quilted rolls of a puffy coat, and the duck: a ring round the waist, a head on its front
                    Paint(b, o.Bottom);
                    b.Push().Translate(0f, 0.19f, 0f).Box(0.385f * k, 0.022f, 0.262f * k).Pop();
                    b.Push().Translate(0f, 0.31f, 0f).Box(0.415f * k, 0.022f, 0.272f * k).Pop();
                    DuckRing(b, o);
                    break;

                case Detail.SpeedSuit:
                    // Stripes down both sides, a white collar, the start number front and back
                    Paint(b, o.Accent);
                    b.Push().Translate(-0.185f * k, 0.22f, 0f).RotateZ(6f).Box(0.045f, 0.44f, 0.275f * k).Pop();
                    b.Push().Translate(0.185f * k, 0.22f, 0f).RotateZ(-6f).Box(0.045f, 0.44f, 0.275f * k).Pop();
                    Paint(b, o.Stripe);
                    b.Tube(P(0f, 0.47f, 0f), P(0f, 0.525f, 0f), 0.082f, 0.076f, 8);
                    b.Push().Translate(0f, 0.27f, 0f).Box(0.24f * k, 0.24f, 0.285f * k).Pop();
                    Number(b, o, 0.27f, 0.144f * k, 0.04f);
                    break;

                case Detail.Dinosaur:
                    // A cream belly with seams across, spines down the back and out along a fat tail
                    Paint(b, o.Stripe);
                    b.Push().Translate(0f, 0.07f, front - 0.018f).TaperedBox(0.22f, 0.03f, 0.34f, 0.27f, 0.06f).Pop();
                    b.Push().Translate(0f, -0.10f, front - 0.036f).Box(0.20f, 0.13f, 0.06f).Pop();
                    Paint(b, o.Accent);
                    for (int i = 0; i < 3; i++)
                    {
                        b.Push().Translate(0f, 0.40f - 0.15f * i, -front - 0.035f).RotateX(-90f).Scale(0.45f, 1f, 1f).Cone(0.085f, 0f, 0.12f, 4).Pop();
                    }
                    Tail(b, o);
                    break;

                case Detail.Patrol:
                    // PATROL across the shoulders, white bands round the body, a radio on the chest
                    Paint(b, o.Stripe);
                    b.Push().Translate(0f, 0.115f, 0f).Box(0.375f * k, 0.045f, 0.258f * k).Pop();
                    b.Push().Translate(0f, 0.375f, -0.1345f * k);
                    PropArt.BlockText(b, "PATROL", 0.0165f, 0f);
                    b.Pop();
                    b.Push().Translate(0.085f, 0.30f, front + 0.004f).Box(0.11f, 0.035f, 0.012f).Pop();
                    Paint(b, o.Dark);
                    b.Push().Translate(-0.115f, 0.36f, front + 0.014f).Box(0.07f, 0.11f, 0.045f).Pop();
                    b.Push().Translate(-0.095f, 0.46f, front + 0.012f).Box(0.012f, 0.11f, 0.012f).Pop();
                    b.Push().Translate(0f, 0.24f, front + 0.002f).Box(0.02f, 0.40f, 0.012f).Pop();
                    b.Tube(P(0f, 0.47f, 0f), P(0f, 0.53f, 0f), 0.09f, 0.084f, 8);
                    break;

                default:
                    PersonDetail(b, o, front);
                    break;
            }
        }

        // The number on the chest and again on the back, each half deep metres from the middle
        private static void Number(ModelBuilder b, Outfit o, float y, float half, float cell)
        {
            Paint(b, o.Dark);
            b.Push().Translate(0f, y, -half);
            PropArt.BlockText(b, o.Number, cell, 0f);
            b.Pop();
            b.Push().Translate(0f, y, half).RotateY(180f);
            PropArt.BlockText(b, o.Number, cell, 0f);
            b.Pop();
        }

        // An inflatable ring at the waist with a duck's head looking ahead and a tail behind
        private static void DuckRing(ModelBuilder b, Outfit o)
        {
            const float ring = 0.30f, tube = 0.088f, y = 0.035f;
            const int around = 10, sides = 6;
            Paint(b, o.Accent);
            for (int i = 0; i < around; i++)
            {
                for (int s = 0; s < sides; s++)
                {
                    Vec3 p00 = OnRing(ring, tube, y, i, s, around, sides), p10 = OnRing(ring, tube, y, i + 1, s, around, sides);
                    Vec3 p01 = OnRing(ring, tube, y, i, s + 1, around, sides), p11 = OnRing(ring, tube, y, i + 1, s + 1, around, sides);
                    float a = 2f * MathF.PI * (i + 0.5f) / around;
                    Vec3 outward = (p00 + p11) * 0.5f - P(ring * MathF.Sin(a), y, ring * MathF.Cos(a));
                    b.Triangle(p00, p10, p11, outward);
                    b.Triangle(p00, p11, p01, outward);
                }
            }
            b.Tube(P(0f, y + 0.03f, ring + 0.03f), P(0f, y + 0.19f, ring + 0.09f), 0.062f, 0.055f, 6);
            b.Push().Translate(0f, y + 0.235f, ring + 0.10f).Ball(0.088f, 1).Pop();
            b.Push().Translate(0f, y + 0.09f, -ring - 0.07f).RotateX(-35f).Cone(0.06f, 0.015f, 0.12f, 5).Pop();

            Paint(b, o.Stripe);
            b.Push().Translate(0f, y + 0.22f, ring + 0.20f).Box(0.085f, 0.03f, 0.085f).Pop();

            Paint(b, o.Dark);
            b.Push().Translate(-0.06f, y + 0.26f, ring + 0.16f).Box(0.02f, 0.032f, 0.02f).Pop();
            b.Push().Translate(0.06f, y + 0.26f, ring + 0.16f).Box(0.02f, 0.032f, 0.02f).Pop();
        }

        private static Vec3 OnRing(float ring, float tube, float y, int i, int s, int around, int sides)
        {
            float a = 2f * MathF.PI * i / around, t = 2f * MathF.PI * s / sides, r = ring + tube * MathF.Cos(t);
            return P(r * MathF.Sin(a), y + tube * MathF.Sin(t), r * MathF.Cos(a));
        }

        // The dinosaur's tail: out behind the seat, down and up again to its tip, spines along the top
        private static void Tail(ModelBuilder b, Outfit o)
        {
            Vec3[] at = { P(0f, -0.08f, -0.08f), P(0f, -0.16f, -0.32f), P(0f, -0.14f, -0.54f), P(0f, -0.03f, -0.74f) };
            float[] thick = { 0.15f, 0.115f, 0.075f, 0.015f };
            Paint(b, o.Top);
            for (int i = 0; i + 1 < at.Length; i++)
            {
                b.Tube(at[i], at[i + 1], thick[i], thick[i + 1], 6, false, i + 2 == at.Length);
            }

            Paint(b, o.Accent);
            b.Push().Translate(0f, -0.02f, -0.28f).RotateX(-28f).Scale(0.45f, 1f, 1f).Cone(0.075f, 0f, 0.13f, 4).Pop();
            b.Push().Translate(0f, -0.065f, -0.47f).RotateX(-14f).Scale(0.45f, 1f, 1f).Cone(0.062f, 0f, 0.11f, 4).Pop();
            b.Push().Translate(0f, -0.03f, -0.63f).RotateX(-10f).Scale(0.45f, 1f, 1f).Cone(0.045f, 0f, 0.08f, 4).Pop();
        }

        // Neck at the origin, the head's centre HeadCentre above it, the face toward +Z
        private static void Head(ModelBuilder b, Outfit o)
        {
            const float c = NpcRig.HeadCentre;
            const float r = NpcRig.HeadRadius;

            Paint(b, o.Skin);
            b.Push().Translate(0f, c, 0f).Ball(r, 1).Pop();
            b.Push().Translate(0f, c - 0.01f, r - 0.005f).Box(0.045f, 0.05f, 0.05f).Pop();

            Paint(b, o.Dark);
            if (o.Eyewear == Eyewear.None)
            {
                b.Push().Translate(-0.055f, c + 0.025f, r - 0.01f).Box(0.032f, 0.048f, 0.02f).Pop();
                b.Push().Translate(0.055f, c + 0.025f, r - 0.01f).Box(0.032f, 0.048f, 0.02f).Pop();
            }
            // The hiker's mouth is under his beard
            if (o.Detail != Detail.Stripes) b.Push().Translate(0f, c - 0.065f, r - 0.022f).Box(0.06f, 0.016f, 0.02f).Pop();
            if (o.Smile)
            {
                b.Push().Translate(-0.036f, c - 0.055f, r - 0.024f).RotateZ(-35f).Box(0.024f, 0.016f, 0.02f).Pop();
                b.Push().Translate(0.036f, c - 0.055f, r - 0.024f).RotateZ(35f).Box(0.024f, 0.016f, 0.02f).Pop();
            }

            HeadHair(b, o, c);
            HeadWear(b, o, c, r);
            HeadEyewear(b, o, c, r);

            if (o.Moustache)
            {
                Paint(b, o.HairColour);
                b.Push().Translate(0f, c - 0.035f, r - 0.012f).Box(0.11f, 0.028f, 0.03f).Pop();
                b.Push().Translate(-0.056f, c - 0.055f, r - 0.02f).Box(0.026f, 0.045f, 0.026f).Pop();
                b.Push().Translate(0.056f, c - 0.055f, r - 0.02f).Box(0.026f, 0.045f, 0.026f).Pop();
            }

            if (o.Beard)
            {
                Paint(b, o.HairColour);
                b.Push().Translate(0f, c - 0.085f, 0.075f).Scale(1.15f, 1f, 0.85f).Ball(0.105f, 0).Pop();
            }
        }

        private static void HeadHair(ModelBuilder b, Outfit o, float c)
        {
            switch (o.Hair)
            {
                case Hair.Mullet:
                    // Big on top, business at the back
                    Paint(b, o.HairColour);
                    b.Push().Translate(0f, c + 0.07f, -0.005f).TaperedBox(0.33f, 0.33f, 0.11f, 0.25f, 0.26f).Pop();
                    b.Push().Translate(0f, c - 0.05f, -0.115f).Box(0.27f, 0.21f, 0.1f).Pop();
                    break;

                case Hair.Tufts:
                    // Scruff under a beanie
                    Paint(b, o.HairColour);
                    b.Push().Translate(-0.15f, c + 0.0f, -0.02f).Box(0.05f, 0.07f, 0.09f).Pop();
                    b.Push().Translate(0.15f, c + 0.0f, -0.02f).Box(0.05f, 0.07f, 0.09f).Pop();
                    b.Push().Translate(0f, c - 0.03f, -0.13f).Box(0.2f, 0.09f, 0.06f).Pop();
                    break;

                case Hair.Ponytail:
                    Paint(b, o.HairColour);
                    b.Push().Translate(0f, c + 0.07f, -0.005f).TaperedBox(0.33f, 0.33f, 0.11f, 0.25f, 0.26f).Pop();
                    b.Tube(P(0f, c + 0.1f, -0.15f), P(0f, c - 0.13f, -0.27f), 0.06f, 0.03f, 6);
                    Paint(b, o.Accent);
                    b.Tube(P(0f, c + 0.1f, -0.14f), P(0f, c + 0.065f, -0.16f), 0.066f, 0.064f, 6);
                    break;

                case Hair.SideTufts:
                    Paint(b, o.HairColour);
                    b.Push().Translate(-0.152f, c + 0.01f, -0.03f).Box(0.04f, 0.07f, 0.08f).Pop();
                    b.Push().Translate(0.152f, c + 0.01f, -0.03f).Box(0.04f, 0.07f, 0.08f).Pop();
                    break;

                case Hair.Slicked:
                    // Combed straight back, close to the head, with a neat edge at the nape
                    Paint(b, o.HairColour);
                    b.Push().Translate(0f, c + 0.035f, -0.02f).TaperedBox(0.322f, 0.31f, 0.135f, 0.25f, 0.25f).Pop();
                    b.Push().Translate(0f, c - 0.035f, -0.125f).Box(0.26f, 0.12f, 0.07f).Pop();
                    break;

                default:
                    PersonHair(b, o, c);
                    break;
            }
        }

        private static void HeadWear(ModelBuilder b, Outfit o, float c, float r)
        {
            switch (o.Hat)
            {
                case Hat.Headband:
                    Paint(b, o.Accent);
                    b.Tube(P(0f, c + 0.03f, 0f), P(0f, c + 0.072f, 0f), 0.168f, 0.166f, 10, false, false);
                    break;

                case Hat.Beanie:
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, c + 0.04f, -0.01f).RotateX(-12f).Cone(0.172f, 0.09f, 0.17f, 8).Pop();
                    b.Tube(P(0f, c + 0.03f, -0.005f), P(0f, c + 0.085f, -0.005f), 0.178f, 0.176f, 8, false, false);
                    if (o.GogglesUp)
                    {
                        Paint(b, o.Dark);
                        b.Tube(P(0f, c + 0.09f, -0.01f), P(0f, c + 0.12f, -0.01f), 0.172f, 0.165f, 8, false, false);
                        Paint(b, o.Lens);
                        b.Push().Translate(0f, c + 0.105f, 0.155f).RotateX(-15f).Box(0.2f, 0.065f, 0.045f).Pop();
                    }
                    break;

                case Hat.Helmet:
                    float h = o.HatSize;
                    Paint(b, o.HatColour ?? o.Top);
                    b.Push().Translate(0f, c + 0.06f * h, -0.005f).Scale(1.04f * h, 0.92f * h, 1.08f * h).Ball(0.172f, 1).Pop();
                    Paint(b, o.HatColour == null || o.HatColour != o.Stripe ? o.Stripe : o.Top);
                    b.Push().Translate(0f, c + 0.06f * h, -0.005f);
                    for (int i = -1; i <= 1; i++) b.Push().RotateX(38f * i).Translate(0f, 0.163f * h, 0f).Box(0.05f * h, 0.022f, 0.115f * h).Pop();
                    b.Pop();
                    break;

                case Hat.DinoHood:
                    DinoHood(b, o, c);
                    break;

                case Hat.FurHat:
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, c + 0.055f, 0f).Cone(0.185f, 0.2f, 0.21f, 10).Pop();
                    break;

                case Hat.BobbleCap:
                    Paint(b, o.HatColour ?? o.Accent);
                    b.Push().Translate(0f, c + 0.05f, 0f).Cone(0.168f, 0.1f, 0.13f, 8).Pop();
                    Paint(b, o.HatBand ?? o.Top);
                    b.Tube(P(0f, c + 0.045f, 0f), P(0f, c + 0.085f, 0f), 0.174f, 0.172f, 8, false, false);
                    b.Push().Translate(0f, c + 0.21f, 0f).Ball(0.06f, 0).Pop();
                    break;

                case Hat.Earmuffs:
                    Paint(b, o.Cuffs);
                    b.Push().Translate(-0.158f, c - 0.005f, 0f).Ball(0.068f, 0).Pop();
                    b.Push().Translate(0.158f, c - 0.005f, 0f).Ball(0.068f, 0).Pop();
                    Paint(b, o.Accent);
                    b.Tube(P(-0.15f, c + 0.04f, 0f), P(0f, c + 0.195f, 0f), 0.018f, 0.018f, 5);
                    b.Tube(P(0f, c + 0.195f, 0f), P(0.15f, c + 0.04f, 0f), 0.018f, 0.018f, 5);
                    break;

                default:
                    PersonHat(b, o, c);
                    break;
            }
        }

        // The hood is the dinosaur's head: the rider looks out of its open mouth, under the snout with its teeth
        private static void DinoHood(ModelBuilder b, Outfit o, float c)
        {
            Paint(b, o.Top);
            b.Push().Translate(0f, c + 0.045f, -0.045f).Scale(1.12f, 1.12f, 1f).Ball(0.186f, 1).Pop();
            b.Push().Translate(0f, c + 0.105f, 0.10f).TaperedBox(0.30f, 0.30f, 0.10f, 0.24f, 0.24f).Pop();
            b.Push().Translate(0f, c - 0.125f, 0.03f).Box(0.24f, 0.05f, 0.27f).Pop();
            b.Push().Translate(-0.095f, c + 0.235f, 0.02f).Ball(0.055f, 0).Pop();
            b.Push().Translate(0.095f, c + 0.235f, 0.02f).Ball(0.055f, 0).Pop();

            // Teeth hang along the snout's edge and stand along the jaw's; eyes with black slits
            Paint(b, o.Stripe);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.105f + 0.07f * i;
                b.Push().Translate(x, c + 0.107f, 0.235f).RotateX(180f).Cone(0.022f, 0f, 0.045f, 4).Pop();
            }
            for (int i = 0; i < 3; i++)
            {
                b.Push().Translate(-0.07f + 0.07f * i, c - 0.10f, 0.15f).Cone(0.02f, 0f, 0.035f, 4).Pop();
            }
            b.Push().Translate(-0.095f, c + 0.245f, 0.065f).Box(0.055f, 0.055f, 0.025f).Pop();
            b.Push().Translate(0.095f, c + 0.245f, 0.065f).Box(0.055f, 0.055f, 0.025f).Pop();
            Paint(b, o.Dark);
            b.Push().Translate(-0.095f, c + 0.243f, 0.08f).Box(0.02f, 0.045f, 0.012f).Pop();
            b.Push().Translate(0.095f, c + 0.243f, 0.08f).Box(0.02f, 0.045f, 0.012f).Pop();
            b.Push().Translate(-0.05f, c + 0.19f, 0.245f).Box(0.025f, 0.018f, 0.012f).Pop();
            b.Push().Translate(0.05f, c + 0.19f, 0.245f).Box(0.025f, 0.018f, 0.012f).Pop();

            Paint(b, o.Accent);
            b.Push().Translate(0f, c + 0.225f, -0.09f).RotateX(-25f).Scale(0.45f, 1f, 1f).Cone(0.08f, 0f, 0.13f, 4).Pop();
            b.Push().Translate(0f, c + 0.10f, -0.215f).RotateX(-70f).Scale(0.45f, 1f, 1f).Cone(0.08f, 0f, 0.12f, 4).Pop();
        }

        private static void HeadEyewear(ModelBuilder b, Outfit o, float c, float r)
        {
            switch (o.Eyewear)
            {
                case Eyewear.Aviators:
                    Paint(b, o.Lens);
                    b.Push().Translate(-0.052f, c + 0.022f, r).Box(0.075f, 0.058f, 0.02f).Pop();
                    b.Push().Translate(0.052f, c + 0.022f, r).Box(0.075f, 0.058f, 0.02f).Pop();
                    Paint(b, o.Dark);
                    b.Push().Translate(0f, c + 0.042f, r + 0.002f).Box(0.032f, 0.012f, 0.012f).Pop();
                    b.Push().Translate(-0.149f, c + 0.035f, 0.07f).Box(0.01f, 0.012f, 0.15f).Pop();
                    b.Push().Translate(0.149f, c + 0.035f, 0.07f).Box(0.01f, 0.012f, 0.15f).Pop();
                    break;

                case Eyewear.Shades:
                    Paint(b, o.Lens);
                    b.Push().Translate(0f, c + 0.024f, r - 0.002f).Box(0.21f, 0.05f, 0.022f).Pop();
                    b.Push().Translate(-0.149f, c + 0.03f, 0.07f).Box(0.01f, 0.014f, 0.15f).Pop();
                    b.Push().Translate(0.149f, c + 0.03f, 0.07f).Box(0.01f, 0.014f, 0.15f).Pop();
                    break;

                case Eyewear.Goggles:
                    // They go with the helmet, so a big one has big goggles
                    b.Push().Translate(0f, c + 0.025f, 0f).Scale(o.HatSize, o.HatSize, 0.5f + 0.5f * o.HatSize).Translate(0f, -c - 0.025f, 0f);
                    Paint(b, o.Dark);
                    b.Push().Translate(0f, c + 0.025f, 0.178f).Box(0.27f, 0.1f, 0.03f).Pop();
                    b.Push().Translate(-0.172f, c + 0.025f, 0.06f).Box(0.02f, 0.035f, 0.17f).Pop();
                    b.Push().Translate(0.172f, c + 0.025f, 0.06f).Box(0.02f, 0.035f, 0.17f).Pop();
                    Paint(b, o.Lens);
                    b.Push().Translate(0f, c + 0.025f, 0.19f).Box(0.24f, 0.078f, 0.03f).Pop();
                    b.Pop();
                    break;

                case Eyewear.Round:
                    RoundGlasses(b, o, c, r);
                    break;

                case Eyewear.Clear:
                    // His eyes are to be seen through them
                    RoundGlasses(b, o, c, r, 0.045f, 0.039f);
                    Paint(b, o.Dark);
                    for (int side = -1; side <= 1; side += 2) Panel(b, side * 0.056f, c + 0.022f, r + 0.015f, 0.013f, 0.021f, 4, 45f);
                    break;
            }
        }

        // Shoulder at the origin, the elbow UpperArmLength along +Y
        private static void UpperArm(ModelBuilder b, Outfit o)
        {
            float k = o.Bulk;
            const float length = NpcRig.UpperArmLength;

            Paint(b, o.Top);
            b.Push().Translate(0f, 0.02f, 0f).Ball(0.088f * k, 0).Pop();
            b.Tube(P(0f, 0f, 0f), P(0f, length, 0f), 0.078f * k, 0.068f * k, 6);
            b.Push().Translate(0f, length, 0f).Ball(0.066f * k, 0).Pop();

            switch (o.Detail)
            {
                case Detail.Plaid:
                    Paint(b, o.Dark);
                    b.Tube(P(0f, 0.12f, 0f), P(0f, 0.17f, 0f), 0.081f * k, 0.079f * k, 6);
                    break;
                case Detail.FairIsle:
                    Paint(b, o.Accent);
                    b.Tube(P(0f, 0.1f, 0f), P(0f, 0.15f, 0f), 0.081f * k, 0.079f * k, 6);
                    break;
                case Detail.Stripes:
                    SleeveStripe(b, o, 0.05f, 0.081f * k);
                    SleeveStripe(b, o, 0.18f, 0.0765f * k);
                    break;
                case Detail.SpeedSuit:
                case Detail.Patrol:
                case Detail.Chevron:
                case Detail.Flash:
                    Paint(b, o.Accent);
                    b.Tube(P(0f, 0.04f, 0f), P(0f, 0.08f, 0f), 0.084f * k, 0.082f * k, 6);
                    break;
            }
        }

        // Elbow at the origin, the middle of the hand ForearmLength along +Y
        private static void Forearm(ModelBuilder b, Outfit o, bool left)
        {
            float k = o.Bulk;
            const float length = NpcRig.ForearmLength;

            Paint(b, o.Top);
            b.Tube(P(0f, 0f, 0f), P(0f, 0.2f, 0f), 0.066f * k, 0.058f * k, 6);

            Paint(b, o.Cuffs);
            b.Tube(P(0f, 0.18f, 0f), P(0f, 0.226f, 0f), 0.072f * k, 0.07f * k, 6);

            Paint(b, o.Gloves);
            b.Push().Translate(0f, length, 0f).Scale(1f, 1.15f, 0.9f).Ball(0.068f, 0).Pop();
            b.Push().Translate(0f, length - 0.02f, 0.055f).Box(0.035f, 0.055f, 0.035f).Pop();

            if (o.Detail == Detail.Stripes) SleeveStripe(b, o, 0.075f, 0.0665f * k);
            if (left && o.Briefcase) Briefcase(b, o, length);
            if (o.Detail == Detail.GoaliePads) GoalieHand(b, o, left);
        }

        // A briefcase held by its handle in the left glove. The left forearm rides pointing
        // forward, down and in, so in the bone's own space the way down is about (0.61, 0.66,
        // -0.43) whether the rider leans, plants a pole or stands: the case hangs that way
        // (its +Y up toward the hand, its length along the way the rider goes).
        private static void Briefcase(ModelBuilder b, Outfit o, float length)
        {
            b.Push().Translate(0f, length, 0f).RotateX(-44f).RotateY(-14f).RotateZ(141f);

            Paint(b, o.Dark);
            b.Push().Translate(0f, -0.06f, 0f).Box(0.02f, 0.05f, 0.10f).Pop();
            b.Push().Translate(0f, -0.195f, 0f).Box(0.075f, 0.22f, 0.32f).Pop();

            // Gold clasps on the outer face
            Paint(b, o.Gear);
            b.Push().Translate(-0.0425f, -0.11f, -0.09f).Box(0.012f, 0.025f, 0.035f).Pop();
            b.Push().Translate(-0.0425f, -0.11f, 0.09f).Box(0.012f, 0.025f, 0.035f).Pop();

            b.Pop();
        }

        // Hip at the origin, the knee ThighLength along +Y
        private static void Thigh(ModelBuilder b, Outfit o)
        {
            float k = o.Bulk;
            Paint(b, o.Bottom);
            b.Push().Translate(0f, 0.02f, 0f).Ball(0.1f * k, 0).Pop();
            b.Tube(P(0f, 0f, 0f), P(0f, NpcRig.ThighLength, 0f), 0.098f * k, 0.088f * k, 6);
        }

        // Knee at the origin, the ankle ShinLength along +Y
        private static void Shin(ModelBuilder b, Outfit o)
        {
            float k = o.Bulk;
            Paint(b, o.Bottom);
            b.Ball(0.09f * k, 0);

            Paint(b, o.Socks ? o.Accent : o.Bottom);
            float flare = o.Style == NpcStyle.Boarder ? 1.12f : 1f;
            b.Tube(P(0f, 0f, 0f), P(0f, NpcRig.ShinLength, 0f), 0.085f * k, 0.075f * k * flare, 6);
            if (o.Detail == Detail.Jersey || o.Detail == Detail.GoaliePads) HockeyShin(b, o);
        }

        // Ankle at the origin, the deck (ski or board top) under the sole, the toe toward +Z
        private static void Foot(ModelBuilder b, Outfit o, NpcKit kit)
        {
            float sole = NpcRig.DeckHeight - NpcRig.AnkleHeight;     // -0.10

            Paint(b, o.Boots);
            b.Push().Translate(0f, sole + 0.07f, 0.035f).Box(0.13f, 0.14f, 0.28f).Pop();
            b.Push().Translate(0f, 0.06f, 0f).Box(0.15f, 0.12f, 0.16f).Pop();

            // Boarders' bindings are on the board; anyone on foot has a sole under the boot
            if (o.Style == NpcStyle.Boarder && kit != NpcKit.OnFoot) return;
            if (kit == NpcKit.Skates) SkateBlade(b);

            if (o.Style == NpcStyle.Skier && kit == NpcKit.Riding)
            {
                // A ski under the boot: flat on the snow, its tip turned up, a little kick at the tail
                float bottom = -NpcRig.AnkleHeight;
                float mid = bottom + NpcRig.DeckHeight * 0.5f;
                Paint(b, o.Gear);
                b.Push().Translate(0f, mid, 0.05f).Box(0.095f, NpcRig.DeckHeight, 1.36f).Pop();
                b.Push().Translate(0f, mid, 0.73f).RotateX(-24f).Translate(0f, 0f, 0.09f).Box(0.095f, NpcRig.DeckHeight, 0.18f).Pop();
                b.Push().Translate(0f, mid, -0.63f).RotateX(12f).Translate(0f, 0f, -0.05f).Box(0.095f, NpcRig.DeckHeight, 0.1f).Pop();
            }

            Paint(b, o.Dark);
            b.Push().Translate(0f, sole + 0.008f, 0.035f).Box(0.11f, 0.025f, 0.32f).Pop();
        }

        // Grip at the origin, the shaft down -Y to the tip
        private static void Pole(ModelBuilder b, Outfit o)
        {
            float tip = -NpcRig.PoleLength;

            Paint(b, o.Poles);
            b.Tube(P(0f, tip + 0.03f, 0f), P(0f, -0.1f, 0f), 0.011f, 0.014f, 5, false, false);
            b.Tube(P(0f, tip, 0f), P(0f, tip + 0.03f, 0f), 0f, 0.011f, 5, false, false);

            Paint(b, o.Grips);
            b.Tube(P(0f, -0.13f, 0f), P(0f, 0.06f, 0f), 0.026f, 0.023f, 6);
            b.Tube(P(0f, tip + 0.12f, 0f), P(0f, tip + 0.15f, 0f), 0.055f, 0.055f, 6);
        }

        // The rows of the board's outline ahead of its middle, and again behind it. It lies flat out to
        // where its rider rests it on the snow (NpcRig.GearReach).
        private static readonly float[] BoardRows = { 0f, 0.3f, 0.57f, 0.66f, 0.72f, 0.745f };

        // The board's middle on the snow at the origin, its nose toward +Z: the player's board
        // (BoardArt) in fewer faces
        private static void Board(ModelBuilder b, Outfit o)
        {
            const float deck = NpcRig.DeckHeight;
            const float stretch = NpcRig.BoardLength / RiderProportions.BoardLength;
            const float widen = NpcRig.BoardWidth / RiderProportions.BoardWidth;

            // Round the outline from the tail's left corner: up the right side, down the left
            int rows = 2 * BoardRows.Length - 1, count = 2 * rows;
            var foot = new Vec3[count];
            var top = new Vec3[count];
            for (int i = 0; i < rows; i++)
            {
                int row = i - (BoardRows.Length - 1);
                float z = MathF.Sign(row) * BoardRows[Math.Abs(row)], half = BoardArt.HalfWidth(z) * widen, up = BoardArt.Kick(z);
                foot[i] = P(half, up, z * stretch);
                foot[count - 1 - i] = P(-half, up, z * stretch);
                top[i] = P(half - 0.005f, up + deck, z * stretch);
                top[count - 1 - i] = P(-half + 0.005f, up + deck, z * stretch);
            }

            Paint(b, o.Gear);
            b.Soft(40f);
            ArtSheet.Strip(b, foot, top, true);
            for (int i = 0; i + 1 < rows; i++)
            {
                int left = count - 1 - i;
                ArtSheet.Quad(b, top[left], top[i], top[i + 1], top[left - 1]);
                ArtSheet.Quad(b, foot[i], foot[left], foot[left - 1], foot[i + 1]);
            }

            Vec3 right = P(1f, 0f, 0f), upwards = P(0f, 1f, 0f), ahead = P(0f, 0f, 1f);
            Paint(b, o.Stripe);
            ArtSheet.Block(b, P(0f, deck, 0f), right, upwards, ahead, 0.07f, 0.005f, 1.04f, 0.005f);

            Paint(b, o.Dark);
            for (int end = -1; end <= 1; end += 2)
            {
                ArtSheet.Block(b, P(0f, deck, end * NpcRig.StanceHalf), right, upwards, ahead, 0.24f, 0.03f, 0.15f, 0.012f);
            }
        }

        // The patrol's snowmobile, its middle on the snow at the origin, its nose toward +Z: a crawler track
        // under a long seat, an orange body with a hood and a windshield, two skis on struts and the bars
        private static void Snowmobile(ModelBuilder b, Outfit o)
        {
            const float seat = NpcRig.SledSeatHeight, tread = NpcRig.SledBoardHeight;

            // The track: a flat run on the snow with its ends turned up round the wheels, cleats across it
            Paint(b, o.Dark);
            b.Push().Translate(0f, 0.145f, -0.34f).Box(0.38f, 0.29f, 1.24f).Pop();
            b.Push().Translate(0f, 0.17f, 0.25f).RotateZ(90f).Translate(0f, -0.19f, 0f).Cone(0.165f, 0.165f, 0.38f, 7).Pop();
            b.Push().Translate(0f, 0.17f, -0.93f).RotateZ(90f).Translate(0f, -0.19f, 0f).Cone(0.165f, 0.165f, 0.38f, 7).Pop();

            // The tub over it, running boards either side, the nose sloping down ahead
            Paint(b, o.Top);
            b.Push().Translate(0f, 0.27f, -0.42f).TaperedBox(0.48f, 1.16f, 0.29f, 0.36f, 1.10f).Pop();
            b.Push().Translate(0f, 0.22f, 0.52f).TaperedBox(0.64f, 0.90f, 0.32f, 0.60f, 0.72f).Pop();
            b.Push().Translate(0f, 0.54f, 0.52f).TaperedBox(0.60f, 0.72f, 0.24f, 0.38f, 0.34f).Pop();
            b.Push().Translate(0f, 0.22f, 0.98f).TaperedBox(0.46f, 0.26f, 0.15f, 0.52f, 0.20f).Pop();

            // White: a stripe down the hood, a band along each side, PATROL on it
            Paint(b, o.Stripe);
            b.Push().Translate(0f, 0.66f, 0.787f).RotateX(51.6f).Box(0.10f, 0.014f, 0.30f).Pop();
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.30f, tread - 0.018f, -0.05f).Box(0.20f, 0.034f, 1.05f).Pop();
                b.Push().Translate(side * 0.2125f, 0.40f, -0.60f).RotateZ(side * 11.7f).Box(0.014f, 0.17f, 0.66f).Pop();
            }

            Paint(b, o.Dark);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.2215f, 0.40f, -0.60f).RotateZ(side * 11.7f).RotateY(side > 0 ? -90f : 90f);
                PropArt.BlockText(b, "PATROL", 0.024f, 0f);
                b.Pop();
            }

            // The seat, a rack behind it, the dash and the bars
            b.Push().Translate(0f, 0.54f, -0.30f).TaperedBox(0.34f, 0.90f, seat - 0.54f, 0.27f, 0.84f).Pop();
            b.Push().Translate(0f, seat + 0.03f, -0.76f).RotateX(-10f).Box(0.26f, 0.16f, 0.08f).Pop();
            b.Push().Translate(0f, 0.82f, 0.32f).RotateX(-18f).Box(0.20f, 0.28f, 0.09f).Pop();
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(P(0f, 0.95f, 0.31f), P(side * (NpcRig.SledGripX - 0.09f), NpcRig.SledGripY, NpcRig.SledGripZ), 0.02f, 0.02f, 5, false, false);
                b.Tube(P(side * (NpcRig.SledGripX - 0.10f), NpcRig.SledGripY, NpcRig.SledGripZ), P(side * (NpcRig.SledGripX + 0.075f), NpcRig.SledGripY, NpcRig.SledGripZ), 0.026f, 0.026f, 5);
            }

            // Metal: the skis with their tips turned up, a strut and a spring to each, bumper and rack
            Paint(b, o.Gear);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.43f;
                b.Push().Translate(x, 0.018f, 0.70f).Box(0.15f, 0.036f, 0.80f).Pop();
                b.Push().Translate(x, 0.018f, 1.09f).RotateX(-32f).Translate(0f, 0f, 0.10f).Box(0.15f, 0.036f, 0.21f).Pop();
                b.Tube(P(x, 0.03f, 0.72f), P(side * 0.27f, 0.34f, 0.66f), 0.032f, 0.026f, 4, false, false);
                b.Tube(P(x, 0.12f, 0.70f), P(side * 0.29f, 0.36f, 0.44f), 0.018f, 0.018f, 4, false, false);
            }
            b.Push().Translate(0f, NpcRig.SledMastY - 0.02f, -0.99f).Box(0.44f, 0.04f, 0.17f).Pop();
            b.Push().Translate(0f, 0.51f, -1.05f).Box(0.42f, 0.32f, 0.03f).Pop();

            // The windshield in the goggles' tint, the headlights
            Paint(b, o.Lens);
            b.Push().Translate(0f, 0.74f, 0.60f).RotateX(-30f).TaperedBox(0.44f, 0.025f, 0.33f, 0.32f, 0.02f).Pop();
            Paint(b, o.Lamp);
            b.Push().Translate(-0.15f, 0.61f, 0.79f).Box(0.13f, 0.085f, 0.12f).Pop();
            b.Push().Translate(0.15f, 0.61f, 0.79f).Box(0.13f, 0.085f, 0.12f).Pop();
        }

        // Its foot at the origin, up +Y, the cloth flying back (-Z): a whip with a pennant
        private static void Flag(ModelBuilder b, Outfit o)
        {
            Paint(b, o.Accent);
            b.Tube(P(0f, 0f, 0f), P(0f, 1.05f, 0f), 0.013f, 0.009f, 5, false, true);

            Paint(b, o.Top);
            Vec3 top = P(0f, 1.05f, -0.005f), low = P(0f, 0.80f, -0.005f), upper = P(0.02f, 1.0f, -0.21f), under = P(0.02f, 0.86f, -0.21f), end = P(-0.015f, 0.93f, -0.42f);
            for (int face = -1; face <= 1; face += 2)
            {
                Vec3 toward = P(face, 0f, 0f);
                b.Triangle(top, low, upper, toward);
                b.Triangle(low, under, upper, toward);
                b.Triangle(upper, under, end, toward);
            }
        }

        // Its foot at the origin, up +Y: a short mast with a lamp that has a bright lens to one side, so it is
        // seen to turn (the pose turns the bone)
        private static void Beacon(ModelBuilder b, Outfit o)
        {
            Paint(b, o.Dark);
            b.Tube(P(0f, 0f, 0f), P(0f, 0.30f, 0f), 0.022f, 0.022f, 5, false, false);
            b.Tube(P(0f, 0.29f, 0f), P(0f, 0.33f, 0f), 0.075f, 0.07f, 8);
            b.Push().Translate(0f, 0.395f, -0.045f).Box(0.095f, 0.13f, 0.03f).Pop();

            Paint(b, o.Beacon);
            b.Tube(P(0f, 0.33f, 0f), P(0f, 0.44f, 0f), 0.058f, 0.05f, 8);
            b.Push().Translate(0f, 0.44f, 0f).Ball(0.05f, 0).Pop();
            Paint(b, o.Lamp);
            b.Push().Translate(0f, 0.385f, 0.05f).Box(0.065f, 0.08f, 0.03f).Pop();
        }

        #endregion
    }
}
