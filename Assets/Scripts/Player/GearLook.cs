using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Player
{
    /// <summary>
    /// How the gear in GearSettings looks: one material a surface, made once and changed in place. The
    /// ridden rider and the one in the menu's preview wear the same materials, so a colour being
    /// dragged shows on both at the cost of one property a frame, and nothing is dressed again.
    /// </summary>
    /// <remarks>
    /// A board face is a picture of FaceWidth x FaceHeight pixels: a design (BoardGraphics), painted
    /// when it is first needed and again only when another is chosen, or the player's own. While a
    /// picture is being fitted, ShowFace puts the attempt on the board in its place.
    /// The Classic jacket and pants are the body's own cloth in one colour. Every other has a pattern in two
    /// colours (ClothesPaint), which is worked out when the style is first worn and dyed again, into the
    /// same texture, whenever a colour changes.
    /// </remarks>
    public static class GearLook
    {
        /// <summary>A face's picture in pixels, across the board and along it.</summary>
        public const int FaceWidth = 256, FaceHeight = 1280;

        // A face being fitted may be drawn smaller, to keep up with the finger; never this small
        private const int MinFitWidth = 16;

        private const int SurfaceCount = (int)GearSurface.Lips + 1;

        // What is on a face's texture, where it is not the number of a design
        private const int Nothing = -1;

        private static readonly Color Steel = new Color(0.62f, 0.65f, 0.7f);
        private static readonly Color BareFace = new Color(0.1f, 0.1f, 0.15f);

        private sealed class Face
        {
            public readonly bool Top;
            public Texture2D Texture;       // the design or picture of the setting
            public int Drawn = Nothing;     // which: a design's number, or Picture's
            public byte[] Picture;          // the player's own, whether it is chosen or not
            public Texture2D Fit;           // readable, drawn over and over while a picture is fitted
            public bool Fitting;

            public Face(bool top)
            {
                Top = top;
            }

            public GearSurface Surface => Top ? GearSurface.BoardTop : GearSurface.BoardBase;
        }

        // A jacket or a pair of pants: the pattern of the style that is worn, and the texture it is dyed on
        private sealed class Garment
        {
            public readonly bool Jacket;
            public Texture2D Texture;
            public byte[] Mask;             // ClothesPaint.Paint's, for the style Style
            public byte[] Pixels;
            public int Style = Nothing;
            public uint Main, Trim;         // what it was dyed in last
            public bool Dyed;

            public Garment(bool jacket)
            {
                Jacket = jacket;
            }
        }

        private static readonly Material[] _materials = new Material[SurfaceCount];
        private static Face _top = new Face(true);
        private static Face _base = new Face(false);
        private static Garment _jacket = new Garment(true);
        private static Garment _pants = new Garment(false);
        private static readonly ArtTexture[] _cloths = new ArtTexture[SurfaceCount];    // of the surfaces SetCloth is for
        private static bool _plainClothes;
        private static bool _dyeFailed;
        private static bool _listening;
        private static bool _paintFailed;
        private static bool _warnedSize;
        private static Color _outfitBoots = Hex(Gear.DefaultColor(GearSlot.Boots));

        /// <summary>
        /// The material every surface is copied from, whose shader is known to be in the build.
        /// RiderAnimator sets it before the board is dressed; without it the lit shader is looked up.
        /// </summary>
        public static Material Template { get; set; }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            GearSettings.Changed -= Apply;
            Array.Clear(_materials, 0, _materials.Length);
            Array.Clear(_cloths, 0, _cloths.Length);
            _top = new Face(true);
            _base = new Face(false);
            _jacket = new Garment(true);
            _pants = new Garment(false);
            _plainClothes = false;
            _dyeFailed = false;
            _listening = false;
            _paintFailed = false;
            _warnedSize = false;
            _outfitBoots = Hex(Gear.DefaultColor(GearSlot.Boots));
            Template = null;
        }

        #region Materials

        /// <summary>The surface's one material, as the settings have it now and will have it from now on.</summary>
        public static Material For(GearSurface surface)
        {
            int i = (int)surface;
            if (i < 0 || i >= SurfaceCount) i = (int)GearSurface.Metal;
            if (_materials[i] != null) return _materials[i];

            if (!_listening)
            {
                _listening = true;
                GearSettings.Changed += Apply;
            }

            Material material = Make((GearSurface)i);
            _materials[i] = material;
            Update((GearSurface)i);
            return material;
        }

        /// <summary>
        /// Which surface a part of BoardArt, BindingArt, BootArt, HatArt, GoggleArt, GloveArt, HairArt or the player's
        /// clothes (RiderLayer.Clothes) is, by its name. False for the parts that keep their own colour. Only for those models: an outfit's own gear has parts called
        /// "Metal" and "Top" as well, which are no surface of these.
        /// </summary>
        public static bool TryGetSurface(string partName, out GearSurface surface)
        {
            switch (partName)
            {
                case BoardArt.TopPart: surface = GearSurface.BoardTop; return true;
                case BoardArt.BasePart: surface = GearSurface.BoardBase; return true;
                case BoardArt.EdgePart: surface = GearSurface.BoardEdge; return true;
                case BootArt.BootPart: surface = GearSurface.Boots; return true;
                case BootArt.TrimPart: surface = GearSurface.BootTrim; return true;
                case BindingArt.BindingPart: surface = GearSurface.Bindings; return true;
                case BindingArt.StrapPart: surface = GearSurface.Straps; return true;
                case BindingArt.MetalPart: surface = GearSurface.Metal; return true;
                case HatArt.HatPart: surface = GearSurface.Hat; return true;
                case HatArt.TrimPart: surface = GearSurface.HatTrim; return true;
                case HatArt.ShellPart: surface = GearSurface.HatShell; return true;
                case HatArt.PomPart: surface = GearSurface.HatPom; return true;
                case ClothesArt.JacketPart: surface = GearSurface.Jacket; return true;
                case ClothesArt.JacketTrimPart: surface = GearSurface.JacketTrim; return true;
                case ClothesArt.PantsPart: surface = GearSurface.Pants; return true;
                case SnowBikeArt.FramePart: surface = GearSurface.BikeFrame; return true;
                case SnowBikeArt.SkiPart: surface = GearSurface.BikeSkis; return true;
                case SnowBikeArt.SeatPart: surface = GearSurface.BikeSeat; return true;
                case SnowBikeArt.MetalPart: surface = GearSurface.Metal; return true;
                case GoggleArt.FramePart: surface = GearSurface.GoggleFrame; return true;
                case GoggleArt.LensPart: surface = GearSurface.GoggleLens; return true;
                case GloveArt.GlovePart: surface = GearSurface.Glove; return true;
                case GloveArt.CuffPart: surface = GearSurface.GloveTrim; return true;
                case HairArt.HairPart: surface = GearSurface.Hair; return true;
                case HairArt.TiePart: surface = GearSurface.HatTrim; return true;
                case GloveArt.SkinPart: surface = GearSurface.Skin; return true;    // only who takes these gloves takes a skin tone
                default: surface = GearSurface.Metal; return false;
            }
        }

        /// <summary>
        /// The same for the face of an outfit that takes the player's skin tone (RiderOutfitArt.TakesSkin), and
        /// for no other: a costume's face has parts of these names in a colour of its own.
        /// </summary>
        public static bool TryGetFaceSurface(string partName, out GearSurface surface)
        {
            surface = partName == RiderGearArt.LipsPart ? GearSurface.Lips : GearSurface.Skin;
            return partName == RiderGearArt.LipsPart || partName == RiderGearArt.SkinPart;
        }

        /// <summary>
        /// Bring every material up to date with GearSettings; it listens to them itself, so this is only
        /// for whoever cannot wait. A face is painted again only when its design has changed.
        /// </summary>
        public static void Apply()
        {
            for (int i = 0; i < SurfaceCount; i++)
            {
                if (_materials[i] != null) Update((GearSurface)i);
            }
        }

        /// <summary>
        /// The boot colour of the outfit being worn (RiderOutfitArt.BootColor), which the boots have
        /// until the player picks one of his own.
        /// </summary>
        public static void SetOutfitBoots(Color color)
        {
            if (_outfitBoots == color) return;
            _outfitBoots = color;
            if (_materials[(int)GearSurface.Boots] != null) Update(GearSurface.Boots);
            if (_materials[(int)GearSurface.BootTrim] != null) Update(GearSurface.BootTrim);
        }

        /// <summary>
        /// What the goggles, the gloves or the hair now worn are made of: one style is knit, another leather. A
        /// surface whose cloth is always the same is not for this, and is left as it is.
        /// </summary>
        public static void SetCloth(GearSurface surface, ArtTexture cloth)
        {
            int i = (int)surface;
            if (surface < GearSurface.GoggleFrame || i >= SurfaceCount || _cloths[i] == cloth) return;
            _cloths[i] = cloth;
            if (_materials[i] == null) return;
            ArtMeshFactory.SetTexture(_materials[i], ArtTextureCache.Get(cloth));
            Update(surface);
        }

        /// <summary>
        /// The jackets and pants cannot be sewn: everybody wears the Classic ones from now on, and these are
        /// their materials whatever is chosen.
        /// </summary>
        public static void WearPlainClothes()
        {
            if (_plainClothes) return;
            _plainClothes = true;
            if (_materials[(int)GearSurface.Jacket] != null) Update(GearSurface.Jacket);
            if (_materials[(int)GearSurface.Pants] != null) Update(GearSurface.Pants);
        }

        private static Material Make(GearSurface surface)
        {
            Material material = ProceduralRig.CreateMaterial(Template, Color.white);
            material.name = "Gear " + surface;

            float smoothness, metallic = 0f;
            switch (surface)
            {
                case GearSurface.BoardTop: smoothness = 0.45f; break;
                case GearSurface.BoardBase: smoothness = 0.35f; break;
                case GearSurface.BoardEdge:
                case GearSurface.Metal: smoothness = 0.55f; metallic = 0.4f; break;
                case GearSurface.Boots: smoothness = 0.3f; break;
                case GearSurface.BootTrim: smoothness = 0.25f; break;
                case GearSurface.Bindings: smoothness = 0.4f; break;
                case GearSurface.Straps: smoothness = 0.35f; break;
                case GearSurface.HatShell: smoothness = 0.6f; break;
                // As the Classic outfit's finishes have it
                case GearSurface.Jacket:
                case GearSurface.JacketTrim: smoothness = 0.25f; break;
                case GearSurface.Pants: smoothness = 0.2f; break;
                case GearSurface.BikeFrame: smoothness = 0.55f; break;
                case GearSurface.BikeSkis: smoothness = 0.45f; break;
                case GearSurface.BikeSeat: smoothness = 0.3f; break;
                case GearSurface.GoggleFrame: smoothness = 0.35f; break;
                case GearSurface.GoggleLens: smoothness = 0.9f; metallic = 0.3f; break;
                case GearSurface.Glove:
                case GearSurface.GloveTrim: smoothness = 0.2f; break;
                case GearSurface.Hair: smoothness = 0.3f; break;
                case GearSurface.Skin: smoothness = 0.25f; break;
                case GearSurface.Lips: smoothness = 0.2f; break;
                default: smoothness = 0.1f; break;
            }
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);

            // The template may glow; no gear does
            material.DisableKeyword("_EMISSION");
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", Color.black);

            Texture2D cloth = ArtTextureCache.Get(ClothOf(surface));
            if (cloth != null) ArtMeshFactory.SetTexture(material, cloth);
            return material;
        }

        private static ArtTexture ClothOf(GearSurface surface)
        {
            switch (surface)
            {
                case GearSurface.Hat: return ArtTexture.Knit;
                case GearSurface.HatTrim: return ArtTexture.Rib;
                case GearSurface.HatPom: return ArtTexture.Fleece;
                case GearSurface.Jacket: return ArtTexture.Knit;
                case GearSurface.JacketTrim: return ArtTexture.Rib;
                case GearSurface.Pants: return ArtTexture.Weave;
                default: return _cloths[(int)surface];
            }
        }

        private static void Update(GearSurface surface)
        {
            switch (surface)
            {
                case GearSurface.BoardTop: Dress(_top); return;
                case GearSurface.BoardBase: Dress(_base); return;
                case GearSurface.BoardEdge:
                case GearSurface.Metal: SetColor(surface, Steel); return;
                case GearSurface.Boots: SetColor(surface, Boots()); return;
                case GearSurface.BootTrim:
                    Color boots = Boots();
                    CosmeticColor trim = Gear.TrimOf(new CosmeticColor(boots.r, boots.g, boots.b));
                    SetColor(surface, new Color(trim.R, trim.G, trim.B));
                    return;
                case GearSurface.Bindings: SetColor(surface, Hex(GearSettings.GetColor(GearSlot.Bindings))); return;
                case GearSurface.Straps: SetColor(surface, Hex(GearSettings.GetColor(GearSlot.Straps))); return;
                case GearSurface.Hat:
                case GearSurface.HatShell: SetColor(surface, Hex(GearSettings.GetColor(GearSlot.Hat))); return;
                case GearSurface.HatTrim:
                case GearSurface.HatPom: SetColor(surface, Hex(GearSettings.GetColor(GearSlot.HatTrim))); return;
                case GearSurface.Jacket: Dress(_jacket); return;
                case GearSurface.JacketTrim: SetColor(surface, Hex(GearSettings.GetColor(GearSlot.JacketTrim))); return;
                case GearSurface.Pants: Dress(_pants); return;
                case GearSurface.BikeFrame: SetColor(surface, Hex(GearSettings.GetColor(GearSlot.BikeFrame))); return;
                case GearSurface.BikeSkis: SetColor(surface, Hex(GearSettings.GetColor(GearSlot.BikeSkis))); return;
                case GearSurface.BikeSeat: SetColor(surface, Hex(GearSettings.GetColor(GearSlot.BikeSeat))); return;
                case GearSurface.GoggleFrame: SetColor(surface, Hex(GearSettings.GetColor(GearSlot.GoggleFrame))); return;
                case GearSurface.GoggleLens: SetColor(surface, Hex(GearSettings.GetColor(GearSlot.GoggleLens))); return;
                case GearSurface.Glove: SetColor(surface, Hex(GearSettings.GetColor(GearSlot.Glove))); return;
                case GearSurface.GloveTrim: SetColor(surface, Hex(GearSettings.GetColor(GearSlot.GloveTrim))); return;
                case GearSurface.Hair: SetColor(surface, Hex(GearSettings.GetColor(GearSlot.Hair))); return;
                case GearSurface.Skin: SetColor(surface, Hex(GearSettings.GetColor(GearSlot.Skin))); return;
                case GearSurface.Lips:
                    CosmeticColor lips = Gear.LipsOf(CosmeticColor.FromHex(GearSettings.GetColor(GearSlot.Skin)));
                    SetColor(surface, new Color(lips.R, lips.G, lips.B));
                    return;
            }
        }

        private static Color Boots()
        {
            return GearSettings.HasColor(GearSlot.Boots) ? Hex(GearSettings.GetColor(GearSlot.Boots)) : _outfitBoots;
        }

        // The colour as it is to look; under a cloth it is lifted by as much as the cloth darkens it
        private static void SetColor(GearSurface surface, Color color)
        {
            ArtTexture cloth = ClothOf(surface);
            if (cloth != ArtTexture.None && ArtTextureCache.Get(cloth) != null)
            {
                ArtColor lifted = ArtTextureArt.Lift(new ArtColor(color.r, color.g, color.b), cloth);
                color = new Color(lifted.R, lifted.G, lifted.B);
            }
            _materials[(int)surface].color = color;
        }

        private static Color Hex(uint rgb)
        {
            CosmeticColor c = CosmeticColor.FromHex(rgb);
            return new Color(c.R, c.G, c.B);
        }

        #endregion

        #region Clothes

        // Put on the garment's material what it is to look like: the plain cloth in one colour, or the
        // style's pattern in two
        private static void Dress(Garment garment)
        {
            GearSurface surface = garment.Jacket ? GearSurface.Jacket : GearSurface.Pants;
            Material material = _materials[(int)surface];
            uint main = GearSettings.GetColor(garment.Jacket ? GearSlot.Jacket : GearSlot.Pants);
            uint trim = GearSettings.GetColor(garment.Jacket ? GearSlot.JacketTrim : GearSlot.PantsTrim);
            int style = _plainClothes ? 0 : garment.Jacket ? (int)GearSettings.Jacket : (int)GearSettings.Pants;
            if (style == 0)
            {
                Texture2D cloth = ArtTextureCache.Get(ClothOf(surface));
                if (cloth != null) ArtMeshFactory.SetTexture(material, cloth);
                SetColor(surface, Hex(main));
                return;
            }

            bool dyed = Dye(garment, style, main, trim);
            ArtMeshFactory.SetTexture(material, dyed ? garment.Texture : null);
            material.color = dyed ? Color.white : Hex(main);
        }

        // False when there is no pattern to be had: the garment is then all in its main colour. Makes nothing
        // new for another colour, which comes every frame while one is dragged
        private static bool Dye(Garment garment, int style, uint main, uint trim)
        {
            if (_dyeFailed) return false;
            if (garment.Dyed && garment.Texture != null && garment.Style == style && garment.Main == main && garment.Trim == trim) return true;
            try
            {
                if (garment.Mask == null || garment.Style != style)
                {
                    garment.Mask = garment.Jacket ? ClothesPaint.Paint((JacketStyle)style) : ClothesPaint.Paint((PantsStyle)style);
                    garment.Style = style;
                }
                if (garment.Pixels == null) garment.Pixels = new byte[ClothesPaint.Width * ClothesPaint.Height * 4];
                if (garment.Texture == null)
                {
                    garment.Texture = new Texture2D(ClothesPaint.Width, ClothesPaint.Height, TextureFormat.RGBA32, true, false)
                    {
                        name = garment.Jacket ? "Jacket" : "Pants",
                        wrapMode = TextureWrapMode.Clamp,
                        filterMode = FilterMode.Trilinear,
                        anisoLevel = 2,
                        ignoreMipmapLimit = true    // Low quality halves other textures
                    };
                }

                ClothesPaint.Dye(garment.Mask, main, trim, garment.Pixels);
                garment.Texture.SetPixelData(garment.Pixels, 0);
                garment.Texture.Apply(true, false);
                garment.Main = main;
                garment.Trim = trim;
                garment.Dyed = true;
                return true;
            }
            catch (Exception e)
            {
                _dyeFailed = true;
                Debug.LogWarning("[GearLook] The clothes could not be painted; they are in one colour: " + e.Message);
                return false;
            }
        }

        #endregion

        #region Faces

        /// <summary>Whether the player's own picture for the top (or the base) is there.</summary>
        public static bool HasPicture(bool top) => FaceOf(top).Picture != null;

        /// <summary>
        /// The player's own picture for a face: FaceWidth x FaceHeight pixels of R, G, B, A, the bottom row
        /// (the tail) first, laid out as BoardArt says. Kept, not copied. It shows while the setting is
        /// Picture; until there is one, that setting shows the default design.
        /// </summary>
        public static void SetPicture(bool top, byte[] rgba)
        {
            if (rgba == null || rgba.Length != FaceWidth * FaceHeight * 4)
            {
                WarnSize();
                return;
            }
            SetPicture(FaceOf(top), rgba);
        }

        /// <summary>Forget the picture of a face.</summary>
        public static void ClearPicture(bool top)
        {
            Face face = FaceOf(top);
            if (face.Picture != null) SetPicture(face, null);
        }

        /// <summary>
        /// Show these pixels on a face, whatever the setting says, until EndShowFace: for the page where a
        /// picture is fitted, which calls it again with every movement. As SetPicture, but a smaller picture
        /// of the same shape (128 x 640) will do.
        /// </summary>
        public static void ShowFace(bool top, byte[] rgba)
        {
            int width = rgba != null ? Mathf.RoundToInt(Mathf.Sqrt(rgba.Length * 0.25f * FaceWidth / FaceHeight)) : 0;
            int height = width * (FaceHeight / FaceWidth);
            if (width < MinFitWidth || width > FaceWidth || width * height * 4 != rgba.Length)
            {
                WarnSize();
                return;
            }

            Face face = FaceOf(top);
            if (face.Fit == null || face.Fit.width != width)
            {
                Discard(face.Fit);
                face.Fit = NewTexture(face, width, height);
            }
            face.Fit.SetPixelData(rgba, 0);
            face.Fit.Apply(true, false);
            face.Fitting = true;
            Dress(face);
        }

        /// <summary>Both faces back to what the settings say.</summary>
        public static void EndShowFace()
        {
            EndFit(_top);
            EndFit(_base);
        }

        private static Face FaceOf(bool top) => top ? _top : _base;

        private static void SetPicture(Face face, byte[] rgba)
        {
            face.Picture = rgba;
            // Whatever is drawn under the setting Picture is not this
            if (IsPicture(Chosen(face))) face.Drawn = Nothing;
            Dress(face);
        }

        private static void EndFit(Face face)
        {
            if (!face.Fitting) return;
            face.Fitting = false;
            Dress(face);
            Discard(face.Fit);
            face.Fit = null;
        }

        private static int Chosen(Face face) => face.Top ? (int)GearSettings.Top : (int)GearSettings.Base;

        private static bool IsPicture(int design) => design == (int)BoardTop.Picture;

        // Put on the face's material what it is to show; nothing until somebody wears it
        private static void Dress(Face face)
        {
            Material material = _materials[(int)face.Surface];
            if (material == null) return;

            Texture2D texture = face.Fitting ? face.Fit : Drawn(face);
            ArtMeshFactory.SetTexture(material, texture);
            material.color = texture != null ? Color.white : BareFace;
        }

        // The texture of the setting, painted now if it is not what is there
        private static Texture2D Drawn(Face face)
        {
            int design = Chosen(face);
            if (IsPicture(design) && face.Picture == null) design = face.Top ? (int)Gear.DefaultTop : (int)Gear.DefaultBase;
            if (face.Drawn == design && face.Texture != null) return face.Texture;
            if (_paintFailed) return face.Texture;

            Texture2D texture = null;
            try
            {
                byte[] pixels = IsPicture(design) ? face.Picture
                    : face.Top ? BoardGraphics.PaintTop((BoardTop)design, FaceWidth, FaceHeight)
                    : BoardGraphics.PaintBase((BoardBase)design, FaceWidth, FaceHeight);
                texture = NewTexture(face, FaceWidth, FaceHeight);
                texture.SetPixelData(pixels, 0);
                texture.Apply(true, true);
            }
            catch (Exception e)
            {
                _paintFailed = true;
                Discard(texture);
                Debug.LogWarning("[GearLook] The board could not be painted: " + e.Message);
                return face.Texture;
            }

            Discard(face.Texture);
            face.Texture = texture;
            face.Drawn = design;
            return texture;
        }

        private static Texture2D NewTexture(Face face, int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, true, false)
            {
                name = face.Top ? "Board Top" : "Board Base",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,             // the chase camera sees the top at a grazing angle
                ignoreMipmapLimit = true    // Low quality halves other textures
            };
        }

        private static void Discard(Texture2D texture)
        {
            if (texture == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(texture);
            else UnityEngine.Object.DestroyImmediate(texture);
        }

        private static void WarnSize()
        {
            if (_warnedSize) return;
            _warnedSize = true;
            Debug.LogWarning("[GearLook] A picture for the board must be " + FaceWidth + " x " + FaceHeight + " pixels of four bytes.");
        }

        #endregion
    }
}
