using UnityEngine;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Throwing;
using Shredsquatch.Toys;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// Words in the world, on their own canvas just under the HUD: the points that pop up over a
    /// target the rider hits ("TIMBER!  +300"), and speech bubbles over riders who shout, which
    /// turn into a caption at the nearest side of the screen while the speaker is out of view.
    /// Every label is pooled and placed each frame by projecting its point in the world through
    /// the view camera, after the camera has moved. Shown only while riding.
    /// </summary>
    [DefaultExecutionOrder(1000)]   // after FirstPersonCamera places the camera in its LateUpdate
    public class WorldLabels : MonoBehaviour
    {
        public static WorldLabels Instance { get; private set; }

        private const int SortingOrder = 9;             // under the HUD (10)
        private const float CameraLookupInterval = 0.5f;
        private const float ModeBlendSeconds = 0.18f;   // a bubble gliding between its speaker and the screen edge
        private const float NumberExtrude = 5f;         // the popups' moulded look: how far the dark copy sits below
        private const float WordExtrude = 4f;

        private sealed class Popup
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public Text Number;
            public Text Word;
            public Shadow NumberDepth;
            public Shadow WordDepth;

            public Vector3 World;
            public ScoreTargetKind Kind;
            public string Label;
            public int Points;
            public int Count;
            public float Age;
            public float PunchAge;
            public float Lifetime;
        }

        private sealed class Bubble
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public Image Edge;
            public Image Fill;
            public Image TailEdge;
            public Image Tail;
            public Image Arrow;
            public RectTransform TailEdgeRect;
            public RectTransform TailRect;
            public RectTransform ArrowRect;
            public Text Text;

            public Transform Speaker;
            public float Height;
            public float Lifetime;
            public float Age;
            public BubbleMood Mood;
            public int Serial;              // shouted order: older captions sit lower

            public float Width;             // the box for the line, before any scaling
            public float BoxHeight;

            public bool ModeSet;
            public bool Caption;            // at the screen edge, not over the speaker
            public EdgeSide Side = EdgeSide.Right;
            public EdgeSide ArrowSide = EdgeSide.Right;

            public bool Placed;
            public Vector2 Shown;
            public Vector2 BlendFrom;
            public float Blend = 1f;

            // This frame
            public bool Visible;
            public float AnchorX;
            public float AnchorY;
            public float Scale = 1f;
        }

        private Canvas _canvas;
        private RectTransform _canvasRect;
        private Popup[] _popups;
        private Bubble[] _bubbles;
        private readonly LabelSlots _popupSlots = new LabelSlots(WorldLabelLayout.PopupCount);
        private readonly LabelSlots _bubbleSlots = new LabelSlots(WorldLabelLayout.BubbleCount);
        private int _bubbleSerial;

        // Per-frame scratch for placing the bubbles, so a frame allocates nothing
        private readonly float[] _boxX = new float[WorldLabelLayout.BubbleCount];
        private readonly float[] _boxY = new float[WorldLabelLayout.BubbleCount];
        private readonly float[] _boxW = new float[WorldLabelLayout.BubbleCount];
        private readonly float[] _boxH = new float[WorldLabelLayout.BubbleCount];
        private readonly bool[] _inView = new bool[WorldLabelLayout.BubbleCount];
        private readonly int[] _captionOrder = new int[WorldLabelLayout.BubbleCount];

        private GameManager _gameManager;
        private FirstPersonCamera _viewCamera;
        private float _nextCameraLookup;
        private bool _built;
        private bool _failed;

        // With domain reload off in the editor, statics outlive a play session
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            Build();
        }

        private void Start()
        {
            if (Instance != this) return;

            ToyEvents.Shouted += HandleShouted;
            CourseOrigin.Shifted += HandleShifted;
            Subscribe();
        }

        private void OnDestroy()
        {
            // A duplicate destroyed in Awake built and subscribed nothing
            if (Instance != this) return;
            Instance = null;

            ToyEvents.Shouted -= HandleShouted;
            CourseOrigin.Shifted -= HandleShifted;
            if (_gameManager != null)
            {
                _gameManager.OnStateChanged -= HandleStateChanged;
                _gameManager.OnRunStarted -= HandleRunStarted;
                _gameManager.OnReturnedToMenu -= HandleReturnedToMenu;
                _gameManager.OnTargetScored -= HandleTargetScored;
                _gameManager = null;
            }

            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        // The world moved: the points float on over the place they were won at
        private void HandleShifted(Vector3 delta)
        {
            if (!_built) return;
            for (int i = 0; i < _popups.Length; i++) _popups[i].World += delta;
        }

        private void Subscribe()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm == _gameManager) return;

            _gameManager = gm;
            gm.OnStateChanged += HandleStateChanged;
            gm.OnRunStarted += HandleRunStarted;
            gm.OnReturnedToMenu += HandleReturnedToMenu;
            gm.OnTargetScored += HandleTargetScored;
            HandleStateChanged(gm.CurrentState);
        }

        #region Building

        private void Build()
        {
            try
            {
                _canvas = UiFactory.CreateCanvas("World Labels Canvas", SortingOrder, transform);
                _canvasRect = (RectTransform)_canvas.transform;

                // Nothing here is clickable; don't let it swallow menu clicks
                var raycaster = _canvas.GetComponent<GraphicRaycaster>();
                if (raycaster != null) raycaster.enabled = false;

                UiView view = UiFactory.Build(WorldLabelLayout.Build(), _canvas.transform);

                _popups = new Popup[WorldLabelLayout.PopupCount];
                for (int i = 0; i < _popups.Length; i++) _popups[i] = MakePopup(view, i);

                _bubbles = new Bubble[WorldLabelLayout.BubbleCount];
                for (int i = 0; i < _bubbles.Length; i++) _bubbles[i] = MakeBubble(view, i);

                _built = System.Array.IndexOf(_popups, null) < 0 && System.Array.IndexOf(_bubbles, null) < 0;
                if (!_built) SwitchOff("the label layout is missing parts");
            }
            catch (System.Exception ex)
            {
                _built = false;
                SwitchOff(ex.Message);
            }

            // Shown when a run is on (HandleStateChanged)
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        private static Popup MakePopup(UiView view, int i)
        {
            var popup = new Popup
            {
                Root = view.Rect(WorldLabelLayout.PopupIds[i]),
                Number = view.Label(WorldLabelLayout.PopupNumberIds[i]),
                Word = view.Label(WorldLabelLayout.PopupWordIds[i])
            };
            if (popup.Root == null || popup.Number == null || popup.Word == null) return null;

            popup.Group = AddGroup(popup.Root);
            popup.NumberDepth = AddDepth(popup.Number, NumberExtrude);
            popup.WordDepth = AddDepth(popup.Word, WordExtrude);
            return popup;
        }

        private static Bubble MakeBubble(UiView view, int i)
        {
            var bubble = new Bubble
            {
                Root = view.Rect(WorldLabelLayout.BubbleIds[i]),
                Edge = view.Graphic(WorldLabelLayout.BubbleEdgeIds[i]),
                Fill = view.Graphic(WorldLabelLayout.BubbleFillIds[i]),
                TailEdge = view.Graphic(WorldLabelLayout.BubbleTailEdgeIds[i]),
                Tail = view.Graphic(WorldLabelLayout.BubbleTailIds[i]),
                Arrow = view.Graphic(WorldLabelLayout.BubbleArrowIds[i]),
                Text = view.Label(WorldLabelLayout.BubbleTextIds[i])
            };
            if (bubble.Root == null || bubble.Edge == null || bubble.Fill == null || bubble.TailEdge == null
                || bubble.Tail == null || bubble.Arrow == null || bubble.Text == null)
            {
                return null;
            }

            bubble.TailEdgeRect = bubble.TailEdge.rectTransform;
            bubble.TailRect = bubble.Tail.rectTransform;
            bubble.ArrowRect = bubble.Arrow.rectTransform;
            bubble.Group = AddGroup(bubble.Root);

            // The fill's corners are a little tighter than the edge's, so the edge is as wide
            // round the corners as along the sides
            bubble.Fill.pixelsPerUnitMultiplier =
                ToySprites.BubbleRadius / (ToySprites.BubbleRadius - WorldLabelLayout.BubbleEdge);

            // The arrow turns about its middle to point at either edge
            bubble.ArrowRect.pivot = new Vector2(0.5f, 0.5f);
            return bubble;
        }

        private static CanvasGroup AddGroup(RectTransform root)
        {
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }

        /// <summary>
        /// The popups look moulded rather than printed: a thicker outline, and a darker copy of
        /// the letters (outline and all) straight under them, like the side of a plastic toy.
        /// </summary>
        private static Shadow AddDepth(Text text, float depth)
        {
            var outline = text.GetComponent<Outline>();
            if (outline != null) outline.effectDistance = new Vector2(2.5f, -2.5f);

            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(0f, -depth);
            shadow.useGraphicAlpha = true;
            return shadow;
        }

        #endregion

        #region Run lifecycle

        private void HandleStateChanged(GameState state)
        {
            // Only during the run: under a menu they would hang over the wrong picture
            bool visible = Shows(_gameManager != null ? _gameManager : GameManager.Instance, state) && _built && !_failed;
            if (_canvas != null && _canvas.gameObject.activeSelf != visible)
            {
                _canvas.gameObject.SetActive(visible);
            }
        }

        private void HandleRunStarted()
        {
            ClearAll();
        }

        private void HandleReturnedToMenu()
        {
            ClearAll();
        }

        private void ClearAll()
        {
            if (!_built) return;

            for (int i = 0; i < _popups.Length; i++) ReleasePopup(i);
            for (int i = 0; i < _bubbles.Length; i++) ReleaseBubble(i);
            _popupSlots.Clear();
            _bubbleSlots.Clear();
        }

        private bool Ready()
        {
            if (!_built || _failed) return false;
            GameManager gm = GameManager.Instance;
            return gm != null && Shows(gm, gm.CurrentState);
        }

        // During the run, and after it for those who dig the rider out of the avalanche (AvalancheBurial)
        private static bool Shows(GameManager gm, GameState state) =>
            state == GameState.Playing || (state == GameState.GameOver && gm != null && gm.LastEndReason == RunEndReason.Buried);

        /// <summary>
        /// Something went wrong: say so once and switch the labels off for the session. They are
        /// a garnish; the run goes on without them.
        /// </summary>
        private void SwitchOff(string reason)
        {
            if (!_failed) Debug.LogWarning("[WorldLabels] Switched off: " + reason);
            _failed = true;
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        #endregion

        #region Frame

        private void LateUpdate()
        {
            if (!_built || _failed) return;

            // A GameManager made after this object still gets heard
            if (_gameManager == null) Subscribe();

            GameManager gm = _gameManager;
            if (gm == null || !Shows(gm, gm.CurrentState)) return;
            if (_popupSlots.LiveCount == 0 && _bubbleSlots.LiveCount == 0) return;

            try
            {
                Camera view = CurrentCamera();
                float dt = Time.deltaTime;
                float scale = CanvasScale();
                Rect canvas = _canvasRect.rect;

                // Drawn bigger on a phone, following the HUD's choice of version, so the words
                // are sized for the HUD on screen (this runs after HUDController's Update)
                bool phone = HUDController.Instance != null && HUDController.Instance.IsPhoneLayout;

                UpdatePopups(view, dt, scale, phone);
                UpdateBubbles(view, dt, scale, canvas.width, canvas.height, phone);
            }
            catch (System.Exception ex)
            {
                SwitchOff(ex.Message);
            }
        }

        /// <summary>The camera the rider sees through (first person or chase view), else the main camera.</summary>
        private Camera CurrentCamera()
        {
            if (_viewCamera == null && Time.unscaledTime >= _nextCameraLookup)
            {
                _nextCameraLookup = Time.unscaledTime + CameraLookupInterval;
                ProjectileThrower thrower = ProjectileThrower.Local;
                if (thrower != null) _viewCamera = thrower.GetComponentInChildren<FirstPersonCamera>(true);
            }

            Camera view = _viewCamera != null ? _viewCamera.ViewCamera : null;
            if (view == null || !view.isActiveAndEnabled) view = Camera.main;
            return view;
        }

        private float CanvasScale()
        {
            float scale = _canvas.scaleFactor;
            return scale > 0.0001f ? scale : 1f;
        }

        #endregion

        #region Points popups

        private void HandleTargetScored(TargetScore score)
        {
            if (!Ready()) return;

            try
            {
                ShowPoints(score);
            }
            catch (System.Exception ex)
            {
                SwitchOff(ex.Message);
            }
        }

        private void ShowPoints(TargetScore score)
        {
            if (score.Points <= 0 && string.IsNullOrEmpty(score.Label)) return;

            // A quick second hit on the same kind of thing close by (a cluster of balloons) adds
            // to the first popup instead of stacking another on it
            int slot = FindMergeable(score);
            Popup popup;
            if (slot >= 0)
            {
                popup = _popups[slot];
                popup.Points = SaturatingAdd(popup.Points, score.Points);
                popup.Count++;
                popup.PunchAge = 0f;
                popup.Lifetime = Mathf.Max(popup.Lifetime, popup.Age + PopupMotion.MergedSeconds);
                _popupSlots.Touch(slot);
            }
            else
            {
                slot = _popupSlots.Acquire(out _);
                popup = _popups[slot];
                popup.Kind = score.Kind;
                popup.Label = score.Label;
                popup.Points = Mathf.Max(0, score.Points);
                popup.Count = 1;
                popup.World = score.Position;
                popup.Age = 0f;
                popup.PunchAge = 0f;
                popup.Lifetime = PopupMotion.Seconds;
                StylePopup(popup);

                // Placed (and faded in) by the next LateUpdate
                popup.Group.alpha = 0f;
                popup.Root.gameObject.SetActive(true);
            }

            popup.Number.text = popup.Points > 0 ? "+" + UiText.Number(popup.Points) : string.Empty;
            string word = popup.Label ?? string.Empty;
            if (popup.Count > 1) word = word.Length > 0 ? word + " x" + popup.Count : "x" + popup.Count;
            popup.Word.text = word;
        }

        private int FindMergeable(TargetScore score)
        {
            for (int i = 0; i < _popups.Length; i++)
            {
                if (!_popupSlots.IsLive(i)) continue;
                Popup popup = _popups[i];
                bool same = popup.Kind == score.Kind && popup.Label == score.Label;
                if (PopupMotion.CanMerge(same, Vector3.Distance(popup.World, score.Position), popup.Age)) return i;
            }
            return -1;
        }

        private static void StylePopup(Popup popup)
        {
            uint color = LabelStyle.KindColor(popup.Kind);
            popup.Number.color = UiFactory.ToColor(color);
            popup.Word.color = UiFactory.ToColor(LabelStyle.WordColor);

            Color depth = UiFactory.ToColor(LabelStyle.Extrusion(color));
            if (popup.NumberDepth != null) popup.NumberDepth.effectColor = depth;
            if (popup.WordDepth != null) popup.WordDepth.effectColor = depth;
        }

        private void UpdatePopups(Camera view, float dt, float scale, bool phone)
        {
            for (int i = 0; i < _popups.Length; i++)
            {
                if (!_popupSlots.IsLive(i)) continue;

                Popup popup = _popups[i];
                popup.Age += dt;
                popup.PunchAge += dt;
                if (popup.Age >= popup.Lifetime)
                {
                    ReleasePopup(i);
                    continue;
                }

                if (view == null)
                {
                    popup.Group.alpha = 0f;
                    continue;
                }

                Vector3 world = popup.World;
                world.y += PopupMotion.Rise(popup.Age);
                Vector3 point = view.WorldToScreenPoint(world);

                // Behind the camera (or right in its face) it is not drawn
                if (!(point.z > PopupMotion.NearDepth) || !IsFinite(point.x) || !IsFinite(point.y))
                {
                    popup.Group.alpha = 0f;
                    continue;
                }

                popup.Root.anchoredPosition = new Vector2(point.x / scale, point.y / scale);
                float size = PopupMotion.Punch(popup.PunchAge) * PopupMotion.DistanceScale(point.z) * WorldLabelLayout.PopupScale(phone);
                popup.Root.localScale = new Vector3(size, size, 1f);
                popup.Group.alpha = PopupMotion.Alpha(popup.Age, popup.Lifetime);
            }
        }

        private void ReleasePopup(int slot)
        {
            _popupSlots.Release(slot);
            Popup popup = _popups[slot];
            if (popup.Root != null && popup.Root.gameObject.activeSelf) popup.Root.gameObject.SetActive(false);
        }

        private static int SaturatingAdd(int a, int b)
        {
            long sum = (long)a + b;
            return sum > int.MaxValue ? int.MaxValue : (sum < 0 ? 0 : (int)sum);
        }

        #endregion

        #region Speech bubbles

        private void HandleShouted(ShoutInfo shout)
        {
            if (!Ready() || shout.Speaker == null || string.IsNullOrEmpty(shout.Text)) return;

            try
            {
                ShowBubble(shout);
            }
            catch (System.Exception ex)
            {
                SwitchOff(ex.Message);
            }
        }

        private void ShowBubble(ShoutInfo shout)
        {
            // A speaker who shouts again gets their own bubble back with the new line; otherwise
            // a free bubble, or the oldest one
            int slot = FindBubble(shout.Speaker);
            if (slot >= 0) _bubbleSlots.Touch(slot);
            else slot = _bubbleSlots.Acquire(out _);

            Bubble bubble = _bubbles[slot];
            bubble.Speaker = shout.Speaker;
            bubble.Height = shout.Height > 0f ? shout.Height : 0f;
            bubble.Lifetime = BubbleMotion.Lifetime(shout.Seconds);
            bubble.Age = 0f;
            bubble.Mood = ToMood(shout.Mood);
            bubble.Serial = ++_bubbleSerial;
            bubble.ModeSet = false;
            bubble.Placed = false;
            bubble.Blend = 1f;
            bubble.Visible = false;

            // The speaker's colour round the edge (and on the caption's arrow), a pale fill for
            // the mood, dark words
            Color edge = EdgeColor(shout.Tint);
            bubble.Edge.color = edge;
            bubble.TailEdge.color = edge;
            bubble.Arrow.color = edge;
            Color fill = UiFactory.ToColor(LabelStyle.BubbleFill(bubble.Mood));
            bubble.Fill.color = fill;
            bubble.Tail.color = fill;
            bubble.Text.color = UiFactory.ToColor(LabelStyle.BubbleInk(bubble.Mood));

            bubble.Group.alpha = 0f;
            if (!bubble.Root.gameObject.activeSelf) bubble.Root.gameObject.SetActive(true);
            SizeToLine(bubble, shout.Text);
        }

        /// <summary>
        /// Fit the box to the line: one line when it is short, wrapped to the widest a bubble
        /// gets when it is not (two lines for the forty-odd characters a line runs to).
        /// </summary>
        private static void SizeToLine(Bubble bubble, string line)
        {
            Text text = bubble.Text;
            text.text = line;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;

            float width = text.preferredWidth;
            bool wrap = width > WorldLabelLayout.BubbleMaxTextWidth;
            float textWidth = wrap ? WorldLabelLayout.BubbleMaxTextWidth : width;

            // The width first: how tall a wrapped line is depends on where it wraps
            WorldLabelLayout.BubbleSize(textWidth, 0f, out float boxWidth, out float boxHeight);
            bubble.Root.sizeDelta = new Vector2(boxWidth, boxHeight);
            text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;

            WorldLabelLayout.BubbleSize(textWidth, text.preferredHeight, out boxWidth, out boxHeight);
            bubble.Root.sizeDelta = new Vector2(boxWidth, boxHeight);
            bubble.Width = boxWidth;
            bubble.BoxHeight = boxHeight;
        }

        private int FindBubble(Transform speaker)
        {
            for (int i = 0; i < _bubbles.Length; i++)
            {
                if (_bubbleSlots.IsLive(i) && _bubbles[i].Speaker == speaker) return i;
            }
            return -1;
        }

        private void UpdateBubbles(Camera view, float dt, float scale, float width, float height, bool phone)
        {
            int count = _bubbles.Length;

            // Age each bubble, drop the ones whose speaker or time has gone, and find where each wants to be
            for (int i = 0; i < count; i++)
            {
                _inView[i] = false;
                if (!_bubbleSlots.IsLive(i)) continue;

                Bubble bubble = _bubbles[i];
                bubble.Visible = false;

                // Gone with its speaker: destroyed, or put away by its pool
                if (bubble.Speaker == null || !bubble.Speaker.gameObject.activeInHierarchy)
                {
                    ReleaseBubble(i);
                    continue;
                }

                bubble.Age += dt;
                if (bubble.Age >= bubble.Lifetime)
                {
                    ReleaseBubble(i);
                    continue;
                }

                if (view == null) continue;
                bubble.Visible = true;

                Vector3 head = bubble.Speaker.position + Vector3.up * bubble.Height;
                Vector3 point = view.WorldToScreenPoint(head);
                bubble.AnchorX = point.x / scale;
                bubble.AnchorY = point.y / scale;

                if (IsFinite(bubble.AnchorX) && IsFinite(bubble.AnchorY)
                    && LabelPlacement.OnScreen(bubble.AnchorX, bubble.AnchorY, point.z, width, height))
                {
                    SetMode(bubble, false);
                    bubble.Scale = BubbleMotion.DistanceScale(point.z) * WorldLabelLayout.BubbleScale(phone);
                    float w = bubble.Width * bubble.Scale;
                    float h = bubble.BoxHeight * bubble.Scale;
                    LabelPlacement.Above(bubble.AnchorX, bubble.AnchorY, w, h, WorldLabelLayout.TailMaxLength * bubble.Scale,
                        width, height, out _boxX[i], out _boxY[i]);
                    _boxW[i] = w;
                    _boxH[i] = h;
                    _inView[i] = true;
                }
                else
                {
                    // Out of view: which side of the camera they are on picks the edge
                    Vector3 local = view.transform.InverseTransformPoint(head);
                    bubble.Side = LabelPlacement.Side(local.x, bubble.Side);
                    bubble.Scale = WorldLabelLayout.CaptionScaleFor(phone);
                    SetMode(bubble, true);
                }
            }

            // Bubbles over speakers keep clear of each other
            LabelPlacement.Separate(_boxX, _boxY, _boxW, _boxH, _inView, count, height);

            // Captions stack up their edge, the oldest at the bottom
            // On the touch controls the captions keep clear of the stick and the buttons
            bool touch = TouchControls.Instance != null && TouchControls.Instance.Active;
            UiFormat format = height > width ? UiFormat.Tall : UiFormat.Wide;
            StackCaptions(EdgeSide.Left, width, height, touch, format);
            StackCaptions(EdgeSide.Right, width, height, touch, format);

            for (int i = 0; i < count; i++)
            {
                if (!_bubbleSlots.IsLive(i)) continue;

                Bubble bubble = _bubbles[i];
                if (!bubble.Visible)
                {
                    bubble.Group.alpha = 0f;
                    continue;
                }
                Place(bubble, i, dt);
            }
        }

        private void StackCaptions(EdgeSide side, float width, float height, bool touch, UiFormat format)
        {
            // The side's captions in the order they were shouted (three at most: a small sort)
            int n = 0;
            for (int i = 0; i < _bubbles.Length; i++)
            {
                Bubble bubble = _bubbles[i];
                if (!_bubbleSlots.IsLive(i) || !bubble.Visible || !bubble.Caption || bubble.Side != side) continue;

                int at = n++;
                while (at > 0 && _bubbles[_captionOrder[at - 1]].Serial > bubble.Serial)
                {
                    _captionOrder[at] = _captionOrder[at - 1];
                    at--;
                }
                _captionOrder[at] = i;
            }

            float bottom = LabelPlacement.CaptionBottom;
            float inset = 0f;
            float ceiling = float.MaxValue;
            if (touch) TouchLayout.CaptionRoom(format, side == EdgeSide.Right, height, out bottom, out inset, out ceiling);

            // Where the side has less room, the newest captions keep it and the older wait unseen
            int first = n;
            float used = 0f;
            for (int k = n - 1; k >= 0; k--)
            {
                Bubble bubble = _bubbles[_captionOrder[k]];
                float need = used + bubble.BoxHeight * bubble.Scale + (k < n - 1 ? LabelPlacement.CaptionGap : 0f);
                if (bottom + need > ceiling) break;
                used = need;
                first = k;
            }
            for (int k = 0; k < first; k++) _bubbles[_captionOrder[k]].Visible = false;
            for (int k = first; k < n; k++)
            {
                int i = _captionOrder[k];
                Bubble bubble = _bubbles[i];
                float w = bubble.Width * bubble.Scale;
                float h = bubble.BoxHeight * bubble.Scale;
                LabelPlacement.Caption(side, bottom, inset, w, h, width, out _boxX[i], out _boxY[i]);
                _boxW[i] = w;
                _boxH[i] = h;
                bottom += h + LabelPlacement.CaptionGap;
            }
        }

        private void Place(Bubble bubble, int i, float dt)
        {
            var target = new Vector2(_boxX[i], _boxY[i]);
            if (!bubble.Placed)
            {
                bubble.Placed = true;
                bubble.Blend = 1f;
            }
            else if (bubble.Blend < 1f)
            {
                // Glide between the speaker and the screen edge rather than jump
                bubble.Blend = Mathf.Min(1f, bubble.Blend + dt / ModeBlendSeconds);
                float k = bubble.Blend * bubble.Blend * (3f - 2f * bubble.Blend);
                target = Vector2.Lerp(bubble.BlendFrom, target, k);
            }
            bubble.Shown = target;

            BubbleMotion.Offset(bubble.Mood, bubble.Age, out float offsetX, out float offsetY);
            var position = new Vector2(target.x + offsetX, target.y + offsetY);
            bubble.Root.anchoredPosition = position;

            float size = bubble.Scale * BubbleMotion.Scale(bubble.Age, bubble.Mood);
            bubble.Root.localScale = new Vector3(size, size, 1f);
            bubble.Group.alpha = BubbleMotion.Alpha(bubble.Age, bubble.Lifetime);

            if (!bubble.Caption) AimTail(bubble, position, size);
        }

        /// <summary>Point the tail from the box's bottom edge at the speaker's head.</summary>
        private static void AimTail(Bubble bubble, Vector2 centre, float size)
        {
            float scale = Mathf.Max(0.01f, size);
            float localX = (bubble.AnchorX - centre.x) / scale;
            float localY = (bubble.AnchorY - centre.y) / scale;
            LabelPlacement.Tail(localX, localY, bubble.Width, bubble.BoxHeight,
                WorldLabelLayout.TailMinLength, WorldLabelLayout.TailMaxLength, out float baseX, out float length, out float angle);

            // The edge and the fill are the same triangle at two sizes, sharing the top line,
            // so the edge runs evenly down both sides to the tip
            float edgeHeight = length + WorldLabelLayout.TailOverlap;
            float fillHeight = edgeHeight * (WorldLabelLayout.TailWidth / WorldLabelLayout.TailEdgeWidth);
            var top = new Vector2(baseX, WorldLabelLayout.TailOverlap);
            Quaternion turn = Quaternion.Euler(0f, 0f, angle);

            bubble.TailEdgeRect.anchoredPosition = top;
            bubble.TailEdgeRect.sizeDelta = new Vector2(WorldLabelLayout.TailEdgeWidth, edgeHeight);
            bubble.TailEdgeRect.localRotation = turn;
            bubble.TailRect.anchoredPosition = top;
            bubble.TailRect.sizeDelta = new Vector2(WorldLabelLayout.TailWidth, fillHeight);
            bubble.TailRect.localRotation = turn;
        }

        /// <summary>Over the speaker with a tail, or at the screen edge with an arrow.</summary>
        private static void SetMode(Bubble bubble, bool caption)
        {
            bool changed = !bubble.ModeSet || bubble.Caption != caption;
            bool turned = caption && bubble.ArrowSide != bubble.Side;
            if (!changed && !turned) return;

            // A bubble already on the screen glides to its new place
            if (bubble.ModeSet && bubble.Placed)
            {
                bubble.BlendFrom = bubble.Shown;
                bubble.Blend = 0f;
            }

            bubble.ModeSet = true;
            bubble.Caption = caption;
            SetActive(bubble.TailRect, !caption);
            SetActive(bubble.TailEdgeRect, !caption);
            SetActive(bubble.ArrowRect, caption);
            if (!caption) return;

            // The arrow sits outside the box on the edge's side, pointing off the screen
            bool left = bubble.Side == EdgeSide.Left;
            RectTransform arrow = bubble.ArrowRect;
            var anchor = new Vector2(left ? 0f : 1f, 0.5f);
            arrow.anchorMin = anchor;
            arrow.anchorMax = anchor;
            float offset = LabelPlacement.ArrowGap + LabelPlacement.ArrowWidth * 0.5f;
            arrow.anchoredPosition = new Vector2(left ? -offset : offset, 0f);
            arrow.localRotation = left ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;
            bubble.ArrowSide = bubble.Side;
        }

        private void ReleaseBubble(int slot)
        {
            _bubbleSlots.Release(slot);
            Bubble bubble = _bubbles[slot];
            bubble.Speaker = null;
            bubble.Visible = false;
            if (bubble.Root != null && bubble.Root.gameObject.activeSelf) bubble.Root.gameObject.SetActive(false);
        }

        private static void SetActive(RectTransform rect, bool active)
        {
            if (rect != null && rect.gameObject.activeSelf != active) rect.gameObject.SetActive(active);
        }

        private static BubbleMood ToMood(ShoutMood mood)
        {
            switch (mood)
            {
                case ShoutMood.Cheer:
                    return BubbleMood.Cheer;
                case ShoutMood.Angry:
                    return BubbleMood.Angry;
                case ShoutMood.Scared:
                    return BubbleMood.Scared;
                default:
                    return BubbleMood.Chatter;
            }
        }

        private static Color EdgeColor(Color tint)
        {
            LabelStyle.Edge(tint.r, tint.g, tint.b, out float r, out float g, out float b);
            return new Color(r, g, b, 1f);
        }

        #endregion

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
