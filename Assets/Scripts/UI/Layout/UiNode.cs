using System;
using System.Collections.Generic;

namespace Shredsquatch.UI.Layout
{
    public enum UiKind
    {
        Group,      // layout only
        Panel,      // solid rectangle
        Text,
        Bar,        // track with a fill that grows from the left
        Button,     // panel with a label, selectable in menus
        Image       // rectangle drawn with a generated sprite (see UiNode.Sprite)
    }

    public enum UiAlign
    {
        TopLeft,
        Top,
        TopRight,
        Left,
        Center,
        Right,
        BottomLeft,
        Bottom,
        BottomRight
    }

    /// <summary>
    /// One element of a screen, placed the way a Unity RectTransform is: anchors and pivot as
    /// fractions of the parent, an anchored position and a size delta in reference pixels.
    /// Engine-free, so layouts can be solved, tested and previewed outside Unity.
    /// </summary>
    public sealed class UiNode
    {
        public string Id;
        public string Parent;       // id of the parent node; null hangs it off the screen root
        public UiKind Kind;

        public float AnchorMinX, AnchorMinY, AnchorMaxX, AnchorMaxY;
        public float PivotX = 0.5f, PivotY = 0.5f;
        public float X, Y;          // anchored position
        public float W, H;          // size delta

        public uint Color = 0xFFFFFFFF;     // 0xRRGGBBAA
        public uint FillColor = 0xFFFFFFFF; // Bar fill
        public string Text;                 // default text (Text, Button)
        public int FontSize = 24;
        public bool Bold;
        public UiAlign Align = UiAlign.Center;
        public string Sprite;               // Image: name of a generated sprite
        public bool Hidden;                 // starts inactive
        public bool Shadow = true;          // Text: drop shadow
        public bool Outline;                // Text: dark outline, for text drawn straight over the snow
        public bool Wrap;                   // Text: breaks onto more lines at the box's width rather than running past it

        public UiNode Hide()
        {
            Hidden = true;
            return this;
        }

        public UiNode Wrapped()
        {
            Wrap = true;
            return this;
        }

        public UiNode Sized(int fontSize)
        {
            FontSize = fontSize;
            return this;
        }

        public UiNode Aligned(UiAlign align)
        {
            Align = align;
            return this;
        }

        /// <summary>
        /// Put the node somewhere else: the layouts for a portrait screen start from the landscape
        /// ones and move what has to move, which keeps every id, parent and kind the same.
        /// </summary>
        public UiNode MoveTo(UiPlace place)
        {
            AnchorMinX = place.AnchorMinX;
            AnchorMinY = place.AnchorMinY;
            AnchorMaxX = place.AnchorMaxX;
            AnchorMaxY = place.AnchorMaxY;
            PivotX = place.PivotX;
            PivotY = place.PivotY;
            X = place.X;
            Y = place.Y;
            W = place.W;
            H = place.H;
            return this;
        }

        public UiNode NoShadow()
        {
            Shadow = false;
            return this;
        }

        public UiNode Outlined()
        {
            Outline = true;
            Shadow = false;
            return this;
        }

        public UiNode WithSprite(string sprite)
        {
            Sprite = sprite;
            return this;
        }
    }

    /// <summary>A rectangle in reference pixels, origin at the screen's bottom-left, Y up.</summary>
    public struct UiRect
    {
        public float X, Y, W, H;

        public UiRect(float x, float y, float w, float h)
        {
            X = x;
            Y = y;
            W = w;
            H = h;
        }

        public float Right => X + W;
        public float Top => Y + H;

        public bool Overlaps(UiRect other)
        {
            return X < other.Right && other.X < Right && Y < other.Top && other.Y < Top;
        }

        public bool Inside(UiRect outer, float tolerance = 0.01f)
        {
            return X >= outer.X - tolerance && Y >= outer.Y - tolerance
                && Right <= outer.Right + tolerance && Top <= outer.Top + tolerance;
        }
    }

    /// <summary>
    /// Where an element sits in its parent, as anchors + pivot + offset + size. The corner and
    /// edge helpers take insets measured from that corner or edge, positive pointing inward.
    /// </summary>
    public struct UiPlace
    {
        public float AnchorMinX, AnchorMinY, AnchorMaxX, AnchorMaxY, PivotX, PivotY, X, Y, W, H;

        private static UiPlace Point(float ax, float ay, float x, float y, float w, float h)
        {
            return new UiPlace
            {
                AnchorMinX = ax, AnchorMinY = ay, AnchorMaxX = ax, AnchorMaxY = ay,
                PivotX = ax, PivotY = ay, X = x, Y = y, W = w, H = h
            };
        }

        public static UiPlace TopLeft(float insetX, float insetY, float w, float h) => Point(0f, 1f, insetX, -insetY, w, h);
        public static UiPlace TopRight(float insetX, float insetY, float w, float h) => Point(1f, 1f, -insetX, -insetY, w, h);
        public static UiPlace BottomLeft(float insetX, float insetY, float w, float h) => Point(0f, 0f, insetX, insetY, w, h);
        public static UiPlace BottomRight(float insetX, float insetY, float w, float h) => Point(1f, 0f, -insetX, insetY, w, h);
        public static UiPlace TopCenter(float offsetX, float insetY, float w, float h) => Point(0.5f, 1f, offsetX, -insetY, w, h);
        public static UiPlace BottomCenter(float offsetX, float insetY, float w, float h) => Point(0.5f, 0f, offsetX, insetY, w, h);
        public static UiPlace LeftCenter(float insetX, float offsetY, float w, float h) => Point(0f, 0.5f, insetX, offsetY, w, h);
        public static UiPlace RightCenter(float insetX, float offsetY, float w, float h) => Point(1f, 0.5f, -insetX, offsetY, w, h);

        /// <summary>Centred on the parent's centre, offset by (x, y) with Y up.</summary>
        public static UiPlace Center(float x, float y, float w, float h) => Point(0.5f, 0.5f, x, y, w, h);

        /// <summary>Stretched to the parent, inset from each edge.</summary>
        public static UiPlace Stretch(float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            return new UiPlace
            {
                AnchorMinX = 0f, AnchorMinY = 0f, AnchorMaxX = 1f, AnchorMaxY = 1f,
                PivotX = 0.5f, PivotY = 0.5f,
                X = (left - right) * 0.5f, Y = (bottom - top) * 0.5f,
                W = -(left + right), H = -(bottom + top)
            };
        }

        /// <summary>
        /// Spans a fraction of the parent on each axis (0..1 from the bottom-left), no offsets.
        /// </summary>
        public static UiPlace Span(float minX, float minY, float maxX, float maxY)
        {
            return new UiPlace
            {
                AnchorMinX = minX, AnchorMinY = minY, AnchorMaxX = maxX, AnchorMaxY = maxY,
                PivotX = 0.5f, PivotY = 0.5f
            };
        }

        /// <summary>Full parent width with side insets, a fixed height, hung from the parent's top.</summary>
        public static UiPlace TopStretch(float insetX, float insetY, float h)
        {
            return new UiPlace
            {
                AnchorMinX = 0f, AnchorMinY = 1f, AnchorMaxX = 1f, AnchorMaxY = 1f,
                PivotX = 0.5f, PivotY = 1f, X = 0f, Y = -insetY, W = -2f * insetX, H = h
            };
        }

        /// <summary>Full parent width with side insets, a fixed height, standing on the parent's bottom.</summary>
        public static UiPlace BottomStretch(float insetX, float insetY, float h)
        {
            return new UiPlace
            {
                AnchorMinX = 0f, AnchorMinY = 0f, AnchorMaxX = 1f, AnchorMaxY = 0f,
                PivotX = 0.5f, PivotY = 0f, X = 0f, Y = insetY, W = -2f * insetX, H = h
            };
        }
    }

    /// <summary>A named set of nodes making up one screen (the HUD, a menu page).</summary>
    public sealed class UiScreen
    {
        public readonly string Name;
        public readonly List<UiNode> Nodes = new List<UiNode>();

        /// <summary>Its panels stay the flat boxes they are laid out as: the HUD's, which is read at a glance (RowDress).</summary>
        public bool Plain;

        public UiScreen(string name)
        {
            Name = name;
        }

        private UiNode Add(string id, string parent, UiKind kind, UiPlace place)
        {
            var node = new UiNode
            {
                Id = id,
                Parent = parent,
                Kind = kind,
                AnchorMinX = place.AnchorMinX,
                AnchorMinY = place.AnchorMinY,
                AnchorMaxX = place.AnchorMaxX,
                AnchorMaxY = place.AnchorMaxY,
                PivotX = place.PivotX,
                PivotY = place.PivotY,
                X = place.X,
                Y = place.Y,
                W = place.W,
                H = place.H
            };
            Nodes.Add(node);
            return node;
        }

        public UiNode Group(string id, string parent, UiPlace place)
        {
            return Add(id, parent, UiKind.Group, place);
        }

        public UiNode Panel(string id, string parent, UiPlace place, uint color)
        {
            UiNode node = Add(id, parent, UiKind.Panel, place);
            node.Color = color;
            return node;
        }

        public UiNode Text(string id, string parent, UiPlace place, string text, int fontSize, uint color,
            UiAlign align = UiAlign.Center, bool bold = false)
        {
            UiNode node = Add(id, parent, UiKind.Text, place);
            node.Text = text;
            node.FontSize = fontSize;
            node.Color = color;
            node.Align = align;
            node.Bold = bold;
            return node;
        }

        public UiNode Bar(string id, string parent, UiPlace place, uint trackColor, uint fillColor)
        {
            UiNode node = Add(id, parent, UiKind.Bar, place);
            node.Color = trackColor;
            node.FillColor = fillColor;
            return node;
        }

        public UiNode Button(string id, string parent, UiPlace place, string label, int fontSize, uint color, uint textColor)
        {
            UiNode node = Add(id, parent, UiKind.Button, place);
            node.Text = label;
            node.FontSize = fontSize;
            node.Color = color;
            node.FillColor = textColor;
            node.Bold = true;
            return node;
        }

        public UiNode Image(string id, string parent, UiPlace place, string sprite, uint color)
        {
            UiNode node = Add(id, parent, UiKind.Image, place);
            node.Sprite = sprite;
            node.Color = color;
            return node;
        }

        public UiNode Find(string id)
        {
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].Id == id) return Nodes[i];
            }
            return null;
        }

        /// <summary>
        /// Re-place a node this screen already has (UiNode.MoveTo). Only a mistake in a layout
        /// names one it lacks, so that throws rather than handing back null.
        /// </summary>
        public UiNode Move(string id, UiPlace place)
        {
            UiNode node = Find(id);
            if (node == null) throw new ArgumentException($"Screen {Name} has no node '{id}'", nameof(id));
            return node.MoveTo(place);
        }
    }

    /// <summary>
    /// Solves node rectangles the way Unity's RectTransform does, on the canvas size the game's
    /// canvases are scaled to (UiCanvasFit applies CanvasSize's scale), so a layout can be
    /// checked for overlaps and clipping at any aspect ratio.
    /// </summary>
    public static class UiLayoutSolver
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;
        public const float MatchWidthOrHeight = 0.5f;

        /// <summary>
        /// The least a landscape (UiFormat.Wide) canvas is tall. Matching width and height half
        /// and half keeps the canvas's area, so a phone wider than about 2.37:1 would get a
        /// canvas too short for the HUD: its top and bottom rows are proven clear of each other
        /// down to 935, the 2560x1080 canvas. Past that the scale shrinks and the canvas widens.
        /// </summary>
        public const float WideMinHeight = 935f;

        /// <summary>
        /// The least a portrait (UiFormat.Tall) canvas is wide: room for a menu row, and for the
        /// HUD's corner panels side by side. A screen narrower than about 1:2.56 gets a taller
        /// canvas instead of a thinner one.
        /// </summary>
        public const float TallMinWidth = 900f;

        /// <summary>
        /// The canvas size in reference pixels for a screen of the given pixel size, and the
        /// scale (screen pixels per reference pixel) that gives it. The canvas always has the
        /// screen's shape, so the format follows from the screen alone.
        /// </summary>
        public static void CanvasSize(float screenWidth, float screenHeight, out float width, out float height, out float scale)
        {
            // A window that has no size yet (minimised, or a page still laying out) gets the
            // reference canvas rather than an infinite or NaN one
            if (!(screenWidth > 0f) || !(screenHeight > 0f))
            {
                width = ReferenceWidth;
                height = ReferenceHeight;
                scale = 1f;
                return;
            }

            double logWidth = Math.Log(screenWidth / ReferenceWidth, 2);
            double logHeight = Math.Log(screenHeight / ReferenceHeight, 2);
            scale = (float)Math.Pow(2, logWidth + (logHeight - logWidth) * MatchWidthOrHeight);

            if (UiFormats.For(screenWidth, screenHeight) == UiFormat.Tall)
            {
                if (screenWidth / scale < TallMinWidth) scale = screenWidth / TallMinWidth;
            }
            else if (screenHeight / scale < WideMinHeight)
            {
                scale = screenHeight / WideMinHeight;
            }

            width = screenWidth / scale;
            height = screenHeight / scale;
        }

        /// <summary>
        /// Absolute rectangles for every node of a screen on a canvas of the given size.
        /// Throws when a node names a parent that is missing or declared after it.
        /// </summary>
        public static Dictionary<string, UiRect> Solve(UiScreen screen, float canvasWidth, float canvasHeight)
        {
            var rects = new Dictionary<string, UiRect>(screen.Nodes.Count);
            var root = new UiRect(0f, 0f, canvasWidth, canvasHeight);

            for (int i = 0; i < screen.Nodes.Count; i++)
            {
                UiNode node = screen.Nodes[i];
                if (rects.ContainsKey(node.Id))
                {
                    throw new InvalidOperationException($"{screen.Name}: duplicate node id '{node.Id}'");
                }

                UiRect parent = root;
                if (node.Parent != null && !rects.TryGetValue(node.Parent, out parent))
                {
                    throw new InvalidOperationException($"{screen.Name}: node '{node.Id}' names parent '{node.Parent}' before it is declared");
                }

                rects[node.Id] = Place(node, parent);
            }

            return rects;
        }

        public static UiRect Place(UiNode node, UiRect parent)
        {
            float w = (node.AnchorMaxX - node.AnchorMinX) * parent.W + node.W;
            float h = (node.AnchorMaxY - node.AnchorMinY) * parent.H + node.H;

            // The pivot sits at the anchored position from the point of the anchor rectangle
            // that corresponds to the pivot
            float pivotX = parent.X + (node.AnchorMinX + (node.AnchorMaxX - node.AnchorMinX) * node.PivotX) * parent.W + node.X;
            float pivotY = parent.Y + (node.AnchorMinY + (node.AnchorMaxY - node.AnchorMinY) * node.PivotY) * parent.H + node.Y;

            return new UiRect(pivotX - node.PivotX * w, pivotY - node.PivotY * h, w, h);
        }
    }
}
