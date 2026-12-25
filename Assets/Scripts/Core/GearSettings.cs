using System;
using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>
    /// The gear the player picked, persisted with PlayerPrefs: the board's two faces, the hat, the hair, the
    /// goggles, the gloves, the jacket, the pants, the skin tone, and the colours. Nothing here is unlocked by anything. It has an event of its own, because a
    /// dragged colour raises it every frame, and GameSettings.Changed reaches half the game.
    /// </summary>
    public static class GearSettings
    {
        private const string TopKey = "GearTop";
        private const string BaseKey = "GearBase";
        private const string HatKey = "GearHat";
        private const string JacketKey = "GearJacket";
        private const string PantsKey = "GearPants";
        private const string RideKey = "GearRide";
        private const string GogglesKey = "GearGoggles";
        private const string GlovesKey = "GearGloves";
        private const string HairKey = "GearHair";
        private const string TopFitKey = "GearTopFit";
        private const string BaseFitKey = "GearBaseFit";

        // By GearSlot. A slot with no key has not been picked
        private static readonly string[] ColorKeys =
        {
            "GearBoots", "GearBindings", "GearStraps", "GearHatColor", "GearHatTrim",
            "GearJacketColor", "GearJacketTrim", "GearPantsColor", "GearPantsTrim",
            "GearBikeFrame", "GearBikeSkis", "GearBikeSeat",
            "GearGoggleFrame", "GearGoggleLens", "GearGloveColor", "GearGloveTrim", "GearHairColor",
            "GearSkin"
        };

        private static bool _loaded;
        private static BoardTop _top;
        private static BoardBase _base;
        private static HatStyle _hat;
        private static JacketStyle _jacket;
        private static PantsStyle _pants;
        private static RideKind _ride;
        private static GoggleStyle _goggles;
        private static GloveStyle _gloves;
        private static HairStyle _hair;
        private static string _topFit = string.Empty;
        private static string _baseFit = string.Empty;
        private static readonly bool[] _picked = new bool[ColorKeys.Length];
        private static readonly uint[] _colors = new uint[ColorKeys.Length];

        /// <summary>Raised after any choice changes, every frame while a colour is being dragged.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _loaded = false;
            Changed = null;
        }

        /// <summary>
        /// The design on the board's top; Picture for the player's own. As chosen: until the picture is
        /// there GearLook shows the default, and the choice stays.
        /// </summary>
        public static BoardTop Top
        {
            get { EnsureLoaded(); return _top; }
            set
            {
                EnsureLoaded();
                value = Gear.Resolve(value);
                if (_top == value) return;
                _top = value;
                PlayerPrefs.SetInt(TopKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>The design on the board's base; Picture for the player's own.</summary>
        public static BoardBase Base
        {
            get { EnsureLoaded(); return _base; }
            set
            {
                EnsureLoaded();
                value = Gear.Resolve(value);
                if (_base == value) return;
                _base = value;
                PlayerPrefs.SetInt(BaseKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>The hat as chosen. An outfit whose headgear is part of it keeps that on, and the choice waits.</summary>
        public static HatStyle Hat
        {
            get { EnsureLoaded(); return _hat; }
            set
            {
                EnsureLoaded();
                value = Gear.Resolve(value);
                if (_hat == value) return;
                _hat = value;
                PlayerPrefs.SetInt(HatKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>The jacket as chosen. Only the Classic outfit wears it: the others are costumes, and the choice waits.</summary>
        public static JacketStyle Jacket
        {
            get { EnsureLoaded(); return _jacket; }
            set
            {
                EnsureLoaded();
                value = Gear.Resolve(value);
                if (_jacket == value) return;
                _jacket = value;
                PlayerPrefs.SetInt(JacketKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>The snow pants as chosen; as with the jacket, for the Classic outfit.</summary>
        public static PantsStyle Pants
        {
            get { EnsureLoaded(); return _pants; }
            set
            {
                EnsureLoaded();
                value = Gear.Resolve(value);
                if (_pants == value) return;
                _pants = value;
                PlayerPrefs.SetInt(PantsKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>The goggles as chosen. They wait, as the hat does, while an outfit keeps its own.</summary>
        public static GoggleStyle Goggles
        {
            get { EnsureLoaded(); return _goggles; }
            set
            {
                EnsureLoaded();
                value = Gear.Resolve(value);
                if (_goggles == value) return;
                _goggles = value;
                PlayerPrefs.SetInt(GogglesKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>The gloves as chosen; they wait as the goggles do.</summary>
        public static GloveStyle Gloves
        {
            get { EnsureLoaded(); return _gloves; }
            set
            {
                EnsureLoaded();
                value = Gear.Resolve(value);
                if (_gloves == value) return;
                _gloves = value;
                PlayerPrefs.SetInt(GlovesKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>The hair as chosen; it waits as the goggles do.</summary>
        public static HairStyle Hair
        {
            get { EnsureLoaded(); return _hair; }
            set
            {
                EnsureLoaded();
                value = Gear.Resolve(value);
                if (_hair == value) return;
                _hair = value;
                PlayerPrefs.SetInt(HairKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// What the player wants to ride. Only a wish: Gear.ResolveRide says what is ridden, which is the
        /// board until the bike is owned. Reset leaves it alone, as it is not a look.
        /// </summary>
        public static RideKind Ride
        {
            get { EnsureLoaded(); return _ride; }
            set
            {
                EnsureLoaded();
                value = Gear.ResolveRide(value, true);
                if (_ride == value) return;
                _ride = value;
                PlayerPrefs.SetInt(RideKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// How the player's picture lies on the top (zoom, place, turn), in BoardFit's own words; empty
        /// when it lies as it comes. Kept here, not read here, and it raises nothing: the picture itself
        /// is what changes the look.
        /// </summary>
        public static string TopFit
        {
            get { EnsureLoaded(); return _topFit; }
            set { EnsureLoaded(); _topFit = SetText(TopFitKey, value); }
        }

        /// <summary>The same for the picture on the base.</summary>
        public static string BaseFit
        {
            get { EnsureLoaded(); return _baseFit; }
            set { EnsureLoaded(); _baseFit = SetText(BaseFitKey, value); }
        }

        /// <summary>Whether the player has picked a colour for the piece.</summary>
        public static bool HasColor(GearSlot slot)
        {
            EnsureLoaded();
            return IsSlot(slot) && _picked[(int)slot];
        }

        /// <summary>The colour picked for the piece as 0xRRGGBB, or fallback when none has been.</summary>
        public static uint GetColor(GearSlot slot, uint fallback)
        {
            return HasColor(slot) ? _colors[(int)slot] : fallback;
        }

        /// <summary>The colour picked for the piece, or the one it has until then (Gear.DefaultColor).</summary>
        public static uint GetColor(GearSlot slot)
        {
            return GetColor(slot, Gear.DefaultColor(slot));
        }

        /// <summary>Pick a colour, 0xRRGGBB.</summary>
        public static void SetColor(GearSlot slot, uint rgb)
        {
            if (!IsSlot(slot)) return;
            EnsureLoaded();
            rgb &= 0xFFFFFF;
            int i = (int)slot;
            if (_picked[i] && _colors[i] == rgb) return;
            Pick(i, rgb);
            Changed?.Invoke();
        }

        /// <summary>Pick a hat's two colours at once (one of Gear.HatColors), raising Changed once.</summary>
        public static void SetHatColors(uint main, uint trim)
        {
            EnsureLoaded();
            main &= 0xFFFFFF;
            trim &= 0xFFFFFF;
            const int HatAt = (int)GearSlot.Hat, TrimAt = (int)GearSlot.HatTrim;
            if (_picked[HatAt] && _picked[TrimAt] && _colors[HatAt] == main && _colors[TrimAt] == trim) return;
            Pick(HatAt, main);
            Pick(TrimAt, trim);
            Changed?.Invoke();
        }

        /// <summary>Back to the colour the piece had before one was picked.</summary>
        public static void ClearColor(GearSlot slot)
        {
            if (!HasColor(slot)) return;
            _picked[(int)slot] = false;
            PlayerPrefs.DeleteKey(ColorKeys[(int)slot]);
            Changed?.Invoke();
        }

        /// <summary>
        /// Every choice as it was at first. The fits stay: they belong to the player's pictures, which
        /// are still there to be chosen again.
        /// </summary>
        public static void Reset()
        {
            EnsureLoaded();
            bool same = _top == Gear.DefaultTop && _base == Gear.DefaultBase && _hat == HatStyle.OutfitsOwn
                && _jacket == JacketStyle.Classic && _pants == PantsStyle.Classic
                && _goggles == GoggleStyle.OutfitsOwn && _gloves == GloveStyle.OutfitsOwn && _hair == HairStyle.OutfitsOwn;
            for (int i = 0; i < _picked.Length; i++) same &= !_picked[i];
            if (same) return;

            _top = Gear.DefaultTop;
            _base = Gear.DefaultBase;
            _hat = HatStyle.OutfitsOwn;
            _jacket = JacketStyle.Classic;
            _pants = PantsStyle.Classic;
            _goggles = GoggleStyle.OutfitsOwn;
            _gloves = GloveStyle.OutfitsOwn;
            _hair = HairStyle.OutfitsOwn;
            PlayerPrefs.DeleteKey(TopKey);
            PlayerPrefs.DeleteKey(BaseKey);
            PlayerPrefs.DeleteKey(HatKey);
            PlayerPrefs.DeleteKey(JacketKey);
            PlayerPrefs.DeleteKey(PantsKey);
            PlayerPrefs.DeleteKey(GogglesKey);
            PlayerPrefs.DeleteKey(GlovesKey);
            PlayerPrefs.DeleteKey(HairKey);
            for (int i = 0; i < _picked.Length; i++)
            {
                _picked[i] = false;
                PlayerPrefs.DeleteKey(ColorKeys[i]);
            }
            Changed?.Invoke();
        }

        /// <summary>Write pending changes to disk (on leaving the page: a drag changes them every frame).</summary>
        public static void Save()
        {
            PlayerPrefs.Save();
        }

        /// <summary>The next reader reads PlayerPrefs again. Nobody is told (Reload does that).</summary>
        internal static void Forget()
        {
            _loaded = false;
        }

        /// <summary>Read everything again from PlayerPrefs, for whoever changed it there behind this class (AccountSave, tests).</summary>
        public static void Reload()
        {
            _loaded = false;
            EnsureLoaded();
            Changed?.Invoke();
        }

        private static void Pick(int i, uint rgb)
        {
            _picked[i] = true;
            _colors[i] = rgb;
            PlayerPrefs.SetInt(ColorKeys[i], (int)rgb);
        }

        private static string SetText(string key, string value)
        {
            value = value ?? string.Empty;
            PlayerPrefs.SetString(key, value);
            return value;
        }

        private static bool IsSlot(GearSlot slot) => (int)slot >= 0 && (int)slot < ColorKeys.Length;

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            _top = Gear.Resolve((BoardTop)PlayerPrefs.GetInt(TopKey, (int)Gear.DefaultTop));
            _base = Gear.Resolve((BoardBase)PlayerPrefs.GetInt(BaseKey, (int)Gear.DefaultBase));
            _hat = Gear.Resolve((HatStyle)PlayerPrefs.GetInt(HatKey, (int)HatStyle.OutfitsOwn));
            _jacket = Gear.Resolve((JacketStyle)PlayerPrefs.GetInt(JacketKey, (int)JacketStyle.Classic));
            _pants = Gear.Resolve((PantsStyle)PlayerPrefs.GetInt(PantsKey, (int)PantsStyle.Classic));
            _goggles = Gear.Resolve((GoggleStyle)PlayerPrefs.GetInt(GogglesKey, (int)GoggleStyle.OutfitsOwn));
            _gloves = Gear.Resolve((GloveStyle)PlayerPrefs.GetInt(GlovesKey, (int)GloveStyle.OutfitsOwn));
            _hair = Gear.Resolve((HairStyle)PlayerPrefs.GetInt(HairKey, (int)HairStyle.OutfitsOwn));
            _ride = Gear.ResolveRide((RideKind)PlayerPrefs.GetInt(RideKey, (int)RideKind.Snowboard), true);
            _topFit = PlayerPrefs.GetString(TopFitKey, string.Empty);
            _baseFit = PlayerPrefs.GetString(BaseFitKey, string.Empty);
            for (int i = 0; i < ColorKeys.Length; i++)
            {
                _picked[i] = PlayerPrefs.HasKey(ColorKeys[i]);
                _colors[i] = _picked[i] ? (uint)PlayerPrefs.GetInt(ColorKeys[i]) & 0xFFFFFF : 0;
            }
        }
    }
}
