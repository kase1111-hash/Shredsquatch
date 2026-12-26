using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The built form of a UiScreen: its objects by node id, with null-safe setters that only
    /// touch a component when the value actually changes.
    /// </summary>
    public sealed class UiView
    {
        public RectTransform Root { get; internal set; }

        internal readonly Dictionary<string, RectTransform> Rects = new Dictionary<string, RectTransform>();
        internal readonly Dictionary<string, Text> Texts = new Dictionary<string, Text>();
        internal readonly Dictionary<string, Image> Images = new Dictionary<string, Image>();
        internal readonly Dictionary<string, RectTransform> Fills = new Dictionary<string, RectTransform>();
        internal readonly Dictionary<string, Image> FillImages = new Dictionary<string, Image>();
        internal readonly Dictionary<string, UiClickable> Clickables = new Dictionary<string, UiClickable>();
        internal readonly Dictionary<string, UiDress> Dresses = new Dictionary<string, UiDress>();

        // The line round a HUD panel, and how much of it shows when the panel's own colour is all there
        internal readonly Dictionary<string, PlateLine> Lines = new Dictionary<string, PlateLine>();

        internal struct PlateLine
        {
            public Image Image;
            public float Alpha, PanelAlpha;
        }

        public RectTransform Rect(string id)
        {
            return Rects.TryGetValue(id, out RectTransform rect) ? rect : null;
        }

        /// <summary>The Text of a text node, or the label of a button.</summary>
        public Text Label(string id)
        {
            return Texts.TryGetValue(id, out Text text) ? text : null;
        }

        /// <summary>The Image of a panel, image, button or bar track.</summary>
        public Image Graphic(string id)
        {
            return Images.TryGetValue(id, out Image image) ? image : null;
        }

        public UiClickable Clickable(string id)
        {
            return Clickables.TryGetValue(id, out UiClickable clickable) ? clickable : null;
        }

        public void SetText(string id, string value)
        {
            if (Texts.TryGetValue(id, out Text text) && text != null && text.text != value)
            {
                text.text = value;
            }
        }

        public void SetActive(string id, bool active)
        {
            if (Rects.TryGetValue(id, out RectTransform rect) && rect != null && rect.gameObject.activeSelf != active)
            {
                rect.gameObject.SetActive(active);
            }
        }

        public bool IsActive(string id)
        {
            return Rects.TryGetValue(id, out RectTransform rect) && rect != null && rect.gameObject.activeSelf;
        }

        /// <summary>Set how full a bar is, 0 to 1.</summary>
        public void SetFill(string id, float fill)
        {
            if (!Fills.TryGetValue(id, out RectTransform rect) || rect == null) return;

            fill = Mathf.Clamp01(fill);
            if (!Mathf.Approximately(rect.anchorMax.x, fill))
            {
                rect.anchorMax = new Vector2(fill, 1f);
            }
        }

        public void SetFillColor(string id, Color color)
        {
            if (FillImages.TryGetValue(id, out Image image) && image != null && image.color != color)
            {
                image.color = color;
            }
        }

        /// <summary>What a button or a panel of a menu wears over its colour, or null.</summary>
        public UiDress Dress(string id)
        {
            return Dresses.TryGetValue(id, out UiDress dress) ? dress : null;
        }

        /// <summary>
        /// Tint a panel, image, button background or bar track. A button given ButtonSelected is the lit row, and
        /// wears what goes with that until it is given another colour.
        /// </summary>
        public void SetColor(string id, Color color)
        {
            if (Images.TryGetValue(id, out Image image) && image != null && image.color != color)
            {
                image.color = color;
                if (Lines.TryGetValue(id, out PlateLine line)) FadeLine(line, color.a);
                if (Clickables.ContainsKey(id) && Dresses.TryGetValue(id, out UiDress dress) && dress != null)
                {
                    dress.SetLit(color == UiFactory.ToColor(UiColors.ButtonSelected));
                }
            }
        }

        /// <summary>A panel that fades takes the line round it along.</summary>
        private static void FadeLine(PlateLine line, float panelAlpha)
        {
            if (line.Image == null || line.PanelAlpha <= 0f) return;

            Color color = line.Image.color;
            color.a = line.Alpha * Mathf.Clamp01(panelAlpha / line.PanelAlpha);
            if (line.Image.color != color) line.Image.color = color;
        }

        public void SetTextColor(string id, Color color)
        {
            if (Texts.TryGetValue(id, out Text text) && text != null && text.color != color)
            {
                text.color = color;
            }
        }
    }

    /// <summary>
    /// Builds uGUI objects from the engine-free layouts in Shredsquatch.UI.Layout, so the HUD and
    /// menus need nothing wired in the scene.
    /// </summary>
    public static class UiFactory
    {
        private const float ButtonLabelPadding = 24f;

        private static Font _font;
        private static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();

        // With domain reload off in the editor, statics outlive a play session
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _font = null;
            _sprites.Clear();
        }

        public static Color ToColor(uint rgba)
        {
            return new Color32((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);
        }

        /// <summary>A cosmetic's colour (0-1 channels), opaque.</summary>
        public static Color ToColor(CosmeticColor color)
        {
            return new Color(color.R, color.G, color.B, 1f);
        }

        /// <summary>
        /// The font for runtime-built text: a preferred font (e.g. one a scene Text already uses),
        /// then the engine's built-in one.
        /// </summary>
        public static Font ResolveFont(Font preferred = null)
        {
            if (preferred != null) return preferred;
            if (_font != null) return _font;

            // The built-in font was renamed in 2022.2, and asking for the wrong name logs an error
#if UNITY_2022_2_OR_NEWER
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
            _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            if (_font == null)
            {
                _font = Font.CreateDynamicFontFromOSFont("Arial", 32);
            }
            return _font;
        }

        /// <summary>
        /// A screen-space overlay canvas at the size the layout solver assumes: UiCanvasFit keeps
        /// its scaler at UiLayoutSolver.CanvasSize's scale as the screen changes.
        /// </summary>
        public static Canvas CreateCanvas(string name, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UiLayer;
            if (parent != null) go.transform.SetParent(parent, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            // The scale is set rather than worked out by the scaler, whose own screen matching
            // has no floor for a very wide or very narrow screen
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            go.AddComponent<UiCanvasFit>();

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>
        /// Clicks need an EventSystem; make one if the scene has none.
        /// </summary>
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        private static int UiLayer
        {
            get
            {
                int layer = LayerMask.NameToLayer("UI");
                return layer >= 0 ? layer : 5;
            }
        }

        /// <summary>
        /// Build every node of a screen under parent. Nodes flagged Hidden start inactive.
        /// </summary>
        public static UiView Build(UiScreen screen, Transform parent, Font font = null)
        {
            font = ResolveFont(font);

            var view = new UiView();
            view.Root = CreateRect(screen.Name, parent);
            Stretch(view.Root);

            for (int i = 0; i < screen.Nodes.Count; i++)
            {
                UiNode node = screen.Nodes[i];
                Transform nodeParent = view.Root;
                if (node.Parent != null && view.Rects.TryGetValue(node.Parent, out RectTransform parentRect))
                {
                    nodeParent = parentRect;
                }

                RectTransform rect = CreateRect(node.Id, nodeParent);
                Place(rect, node);
                view.Rects[node.Id] = rect;

                switch (node.Kind)
                {
                    case UiKind.Panel:
                        view.Images[node.Id] = AddImage(rect, ToColor(node.Color), null);
                        if (node.Sprite != null) DressPlain(view, node, rect);
                        if (!screen.Plain && RowDress.WearsIt(node)) view.Dresses[node.Id] = Dress(rect, view.Images[node.Id], true);
                        break;

                    case UiKind.Image:
                    {
                        Sprite sprite = GetSprite(node.Sprite);
                        Image image = AddImage(rect, ToColor(node.Color), sprite);

                        // A sprite with a border is nine-sliced: its corners keep their size at any size
                        if (sprite != null && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
                        view.Images[node.Id] = image;
                        break;
                    }

                    case UiKind.Text:
                        view.Texts[node.Id] = AddText(rect, node, font, ToColor(node.Color));
                        break;

                    case UiKind.Bar:
                        BuildBar(view, node, rect);
                        break;

                    case UiKind.Button:
                        BuildButton(view, node, rect, font);
                        break;
                }

                if (node.Hidden) rect.gameObject.SetActive(false);
            }

            return view;
        }

        /// <summary>
        /// Re-place a built view from another version of its screen, one with the same ids (as
        /// HudLayout.Build and MenuLayout's pages give for each UiFormat): the anchors, pivot,
        /// position and size of every node the view has, and the size, alignment and wrapping of
        /// its texts and button labels. What the game has set since (texts, colours, what shows)
        /// stays as it is; ids the view does not have are skipped.
        /// </summary>
        public static void Relayout(UiView view, UiScreen screen)
        {
            if (view == null || screen == null) return;

            for (int i = 0; i < screen.Nodes.Count; i++)
            {
                UiNode node = screen.Nodes[i];
                if (!view.Rects.TryGetValue(node.Id, out RectTransform rect) || rect == null) continue;
                Place(rect, node);
                if (view.Dresses.TryGetValue(node.Id, out UiDress dress) && dress != null) dress.Fit();
                RoundBar(view, node, rect);

                if (node.Kind != UiKind.Text && node.Kind != UiKind.Button) continue;
                if (!view.Texts.TryGetValue(node.Id, out Text text) || text == null) continue;

                text.fontSize = node.FontSize;
                text.alignment = ToAnchor(node.Align);
                text.horizontalOverflow = WrapMode(node);
                if (node.Kind == UiKind.Button) PadLabel(text.rectTransform, node.Align);
            }
        }

        private static void Place(RectTransform rect, UiNode node)
        {
            rect.anchorMin = new Vector2(node.AnchorMinX, node.AnchorMinY);
            rect.anchorMax = new Vector2(node.AnchorMaxX, node.AnchorMaxY);
            rect.pivot = new Vector2(node.PivotX, node.PivotY);
            rect.anchoredPosition = new Vector2(node.X, node.Y);
            rect.sizeDelta = new Vector2(node.W, node.H);
        }

        private static void BuildBar(UiView view, UiNode node, RectTransform rect)
        {
            view.Images[node.Id] = AddImage(rect, ToColor(node.Color), null);

            // The fill grows by moving its right anchor, which needs no sprite (Image.fillAmount does)
            RectTransform fill = CreateRect("Fill", rect);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            view.Fills[node.Id] = fill;
            view.FillImages[node.Id] = AddImage(fill, ToColor(node.FillColor), null);

            if (node.Sprite == null) return;
            Slice(view.Images[node.Id], GetSprite(node.Sprite));
            Slice(view.FillImages[node.Id], GetSprite(node.Sprite));
            RoundBar(view, node, rect);
        }

        /// <summary>
        /// A panel laid out with a sprite of its own, as the HUD's are: that shape, and round a plate a line in the
        /// node's fill colour, under everything that is put on the panel after.
        /// </summary>
        private static void DressPlain(UiView view, UiNode node, RectTransform rect)
        {
            Image plate = view.Images[node.Id];
            Slice(plate, GetSprite(node.Sprite));
            RoundBar(view, node, rect);
            if (node.Sprite != ToySprites.HudPlate) return;

            RectTransform line = CreateRect("Rim", rect);
            Stretch(line);
            Image rim = AddImage(line, ToColor(node.FillColor), null);
            Slice(rim, GetSprite(ToySprites.HudRim));
            view.Lines[node.Id] = new UiView.PlateLine { Image = rim, Alpha = rim.color.a, PanelAlpha = plate.color.a };
        }

        private static void Slice(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
        }

        /// <summary>
        /// Scale a round-ended bar's corners to half its height as it is now, so that they are half circles: the
        /// versions of a screen have bars of different heights.
        /// </summary>
        private static void RoundBar(UiView view, UiNode node, RectTransform rect)
        {
            if (node.Sprite != ToySprites.Pill && node.Sprite != ToySprites.PillLeft && node.Sprite != ToySprites.PillRight) return;

            float half = Mathf.Min(rect.rect.width, rect.rect.height) * 0.5f;
            if (half <= 0f) return;
            float scale = ToySprites.PillBorder / half;
            if (view.Images.TryGetValue(node.Id, out Image track) && track != null) track.pixelsPerUnitMultiplier = scale;
            if (view.FillImages.TryGetValue(node.Id, out Image fill) && fill != null) fill.pixelsPerUnitMultiplier = scale;
        }

        private static void BuildButton(UiView view, UiNode node, RectTransform rect, Font font)
        {
            Image background = AddImage(rect, ToColor(node.Color), null);
            background.raycastTarget = true;
            view.Images[node.Id] = background;
            view.Clickables[node.Id] = rect.gameObject.AddComponent<UiClickable>();
            UiDress dress = Dress(rect, background, false);
            view.Dresses[node.Id] = dress;

            RectTransform label = CreateRect("Label", rect);
            Stretch(label);
            PadLabel(label, node.Align);
            view.Texts[node.Id] = AddText(label, node, font, ToColor(node.FillColor));

            var edge = label.gameObject.AddComponent<Outline>();
            edge.effectColor = ToColor(RowDress.LitLabelEdge);
            edge.effectDistance = new Vector2(1.6f, -1.6f);
            dress.Label(edge);
            dress.SetLit(node.Color == UiColors.ButtonSelected);
        }

        /// <summary>
        /// The slab, line, snow and hair of a row, or of a panel, which grows no hair (RowDress). They are under
        /// everything that is put on the node after.
        /// </summary>
        private static UiDress Dress(RectTransform rect, Image slab, bool panel)
        {
            slab.sprite = GetSprite(ToySprites.Slab);
            slab.type = Image.Type.Sliced;

            RectTransform line = CreateRect("Rim", rect);
            Stretch(line);
            Image rim = AddImage(line, ToColor(RowDress.RimIdle), GetSprite(ToySprites.SlabRim));
            rim.type = Image.Type.Sliced;
            Image hair = panel ? null : AddImage(CreateRect("Hair", rect), ToColor(RowDress.HairTint), GetSprite(ToySprites.HairStrip));
            if (hair != null) hair.type = Image.Type.Tiled;
            RectTransform top = CreateRect("Snow", rect);
            Image snow = AddImage(top, ToColor(RowDress.SnowTint), GetSprite(ToySprites.SnowStrip));
            snow.type = Image.Type.Tiled;

            // Every other one the other way round, so that a page of rows is not one row many times
            if ((rect.GetSiblingIndex() & 1) == 1) top.localScale = new Vector3(-1f, 1f, 1f);

            var dress = rect.gameObject.AddComponent<UiDress>();
            dress.Wear(slab, rim, snow, hair, panel);
            dress.SetLit(false);
            return dress;
        }

        /// <summary>A label set to one side keeps off the button's edge; a centred one spans it.</summary>
        private static void PadLabel(RectTransform label, UiAlign align)
        {
            float padding = align == UiAlign.Left || align == UiAlign.Right ? ButtonLabelPadding : 0f;
            label.offsetMin = new Vector2(padding, 0f);
            label.offsetMax = new Vector2(-padding, 0f);
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UiLayer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Image AddImage(RectTransform rect, Color color, Sprite sprite)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text AddText(RectTransform rect, UiNode node, Font font, Color color)
        {
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = node.FontSize;
            text.fontStyle = node.Bold ? FontStyle.Bold : FontStyle.Normal;
            text.alignment = ToAnchor(node.Align);
            text.color = color;
            text.text = node.Text ?? string.Empty;
            text.supportRichText = false;
            text.raycastTarget = false;

            // Never clip: a value a little wider than planned should still be readable
            text.horizontalOverflow = WrapMode(node);
            text.verticalOverflow = VerticalWrapMode.Overflow;

            if (node.Outline)
            {
                var outline = rect.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
                outline.effectDistance = new Vector2(2f, -2f);
            }
            else if (node.Shadow)
            {
                var shadow = rect.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
                shadow.effectDistance = new Vector2(2f, -2f);
            }

            return text;
        }

        /// <summary>
        /// Runs past the box's sides, or, for a text laid out to wrap (a footer on a narrow
        /// canvas), breaks onto the next line at its width.
        /// </summary>
        private static HorizontalWrapMode WrapMode(UiNode node)
        {
            return node.Wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        }

        private static TextAnchor ToAnchor(UiAlign align)
        {
            return align switch
            {
                UiAlign.TopLeft => TextAnchor.UpperLeft,
                UiAlign.Top => TextAnchor.UpperCenter,
                UiAlign.TopRight => TextAnchor.UpperRight,
                UiAlign.Left => TextAnchor.MiddleLeft,
                UiAlign.Right => TextAnchor.MiddleRight,
                UiAlign.BottomLeft => TextAnchor.LowerLeft,
                UiAlign.Bottom => TextAnchor.LowerCenter,
                UiAlign.BottomRight => TextAnchor.LowerRight,
                _ => TextAnchor.MiddleCenter
            };
        }

        /// <summary>Generated sprites by name; unknown names give a plain rectangle.</summary>
        internal static Sprite GetSprite(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_sprites.TryGetValue(name, out Sprite sprite) && sprite != null) return sprite;

            sprite = name == "vignette" ? CreateVignette() : CreateToySprite(name);
            _sprites[name] = sprite;
            return sprite;
        }

        /// <summary>One of the shapes ToySprites draws (crosshair, bubble, chip...), as a sprite.</summary>
        private static Sprite CreateToySprite(string name)
        {
            SpriteImage image = ToySprites.Render(name);
            if (image == null) return null;

            var texture = new Texture2D(image.Width, image.Height, TextureFormat.RGBA32, image.Mipmaps)
            {
                name = "Ui_" + name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            // The top level only; Apply makes the smaller ones from it
            texture.SetPixelData(image.Pixels, 0);
            texture.Apply(image.Mipmaps, true);

            // Full-rect, like the vignette: the pixels are released once uploaded
            float border = image.Border, borderY = image.BorderY;
            return Sprite.Create(texture, new Rect(0f, 0f, image.Width, image.Height), new Vector2(0.5f, 0.5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(border, borderY, border, borderY));
        }

        /// <summary>
        /// White, clear in the middle and opaque toward the corners; tinted and faded by its Image.
        /// </summary>
        private static Sprite CreateVignette()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "HudVignette",
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float edge = Mathf.InverseLerp(0.55f, 1.25f, Mathf.Sqrt(dx * dx + dy * dy));
                    edge = edge * edge * (3f - 2f * edge);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(edge * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            // A full-rect mesh: the default tight mesh is cut from the pixels, which Apply just
            // released, and failing to read them logs an error
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f,
                0, SpriteMeshType.FullRect);
        }
    }
}
