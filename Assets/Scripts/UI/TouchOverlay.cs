using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The on-screen touch controls as drawn: their own canvas over the HUD, with the stick and
    /// the buttons placed by TouchLayout. TouchControls tells it every frame whether to show and
    /// what to show; it reads no input itself, and nothing on it is a raycast target.
    /// The controls are see-through so the slope shows through them: faint while idle, more solid
    /// under a finger. The stick's ring waits faintly at its home until a thumb lands, then it and
    /// the knob sit where TouchControls says the thumb is. THROW turns to AIM while a finger on it
    /// drags the view round, and a ring round JUMP fills as a jump charges.
    /// </summary>
    public sealed class TouchOverlay : MonoBehaviour
    {
        /// <summary>Above the HUD (10), under the crevasse fade (15) and the menus (20).</summary>
        public const int SortingOrder = 12;

        /// <summary>How solid a button is drawn while idle, and while a finger holds it.</summary>
        public const float IdleAlpha = 0.35f;
        public const float HeldAlpha = 0.65f;

        // The stick's rings are big, so fainter than a button: at home, and under a thumb
        private const float HomeAlpha = 0.25f;
        private const float BaseAlpha = 0.45f;

        // The labels stay readable on bright snow; the charge ring is a meter, so nearly solid
        private const float LabelIdleAlpha = 0.8f;
        private const float LabelHeldAlpha = 1f;
        private const float ChargeAlpha = 0.9f;

        // A finger on a control lights it up in ice; THROW aiming, and a jump charging, in the
        // orange of the menus' chosen row (gold once the charge is full, as on the HUD's meter)
        private static readonly Color HeldColor = UiFactory.ToColor(UiColors.Ice);
        private static readonly Color AimColor = UiFactory.ToColor(UiColors.Accent);
        private static readonly Color ChargeColor = UiFactory.ToColor(UiColors.Accent);
        private static readonly Color FullChargeColor = UiFactory.ToColor(UiColors.Gold);

        /// <summary>The buttons' labels, in TouchButton order (as TouchLayout.Buttons lists the buttons).</summary>
        private static readonly string[] ButtonLabels =
        {
            TouchLayout.JumpLabel, TouchLayout.GrabLabel, TouchLayout.ThrowLabel, TouchLayout.ViewLabel, TouchLayout.PauseLabel
        };

        private Canvas _canvas;
        private RectTransform _canvasRect;
        private UiView _view;
        private UiFormat _format;
        private bool _visible;
        private bool _enabled;
        private Image _charge;
        private string _throwText;

        // Each control's own colour as the layout drew it: the overlay keeps its hue and sets how
        // solid it is
        private readonly Dictionary<string, Color> _idleColors = new Dictionary<string, Color>();
        private readonly Dictionary<string, Color> _labelColors = new Dictionary<string, Color>();

        public static TouchOverlay Create(Transform parent = null)
        {
            var go = new GameObject("TouchOverlay");
            if (parent != null) go.transform.SetParent(parent, false);
            return go.AddComponent<TouchOverlay>();
        }

        private void Awake()
        {
            _canvas = UiFactory.CreateCanvas("Touch Canvas", SortingOrder);
            _canvasRect = (RectTransform)_canvas.transform;

            // Nothing here takes a tap: TouchControls reads the fingers itself, and a raycaster on
            // this canvas would only catch taps meant for the menus (their backdrops let taps through)
            GraphicRaycaster raycaster = _canvas.GetComponent<GraphicRaycaster>();
            if (raycaster != null)
            {
                raycaster.enabled = false;
                Destroy(raycaster);
            }

            _canvas.gameObject.SetActive(false);
            Build(UiFormats.ForScreen(Screen.width, Screen.height));
        }

        private void OnEnable()
        {
            _enabled = true;
            ApplyVisibility();
        }

        private void OnDisable()
        {
            _enabled = false;
            ApplyVisibility();
        }

        private void OnDestroy()
        {
            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        /// <summary>Shows or hides the whole overlay. Hidden, every control goes back to rest.</summary>
        public void Show(bool visible)
        {
            if (_visible && !visible) Rest();
            _visible = visible;
            ApplyVisibility();
        }

        /// <summary>Draws this frame's stick and buttons, laid out for the given format.</summary>
        public void Render(in TouchPadView view, UiFormat format)
        {
            if (_canvas == null) return;

            // A phone turned round: the controls are laid out afresh for its new shape
            if (_view == null || format != _format) Build(format);
            Draw(view);
        }

        private void ApplyVisibility()
        {
            if (_canvas == null) return;

            bool active = _visible && _enabled;
            if (_canvas.gameObject.activeSelf != active) _canvas.gameObject.SetActive(active);
        }

        #region Building

        private void Build(UiFormat format)
        {
            if (_view != null && _view.Root != null)
            {
                _view.Root.gameObject.SetActive(false);
                Destroy(_view.Root.gameObject);
            }

            _format = format;
            _view = UiFactory.Build(TouchLayout.Build(format), _canvas.transform);

            // Nothing on this canvas takes a tap, whatever the layout draws
            Graphic[] graphics = _view.Root.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                graphics[i].raycastTarget = false;
            }

            _idleColors.Clear();
            _labelColors.Clear();
            for (int i = 0; i < TouchLayout.Buttons.Length; i++)
            {
                KeepColor(TouchLayout.Buttons[i]);
                Text label = _view.Label(ButtonLabels[i]);
                if (label != null) _labelColors[ButtonLabels[i]] = label.color;
            }
            KeepColor(TouchLayout.StickHome);

            Text throwLabel = _view.Label(TouchLayout.ThrowLabel);
            _throwText = throwLabel != null ? throwLabel.text : null;

            // The charge fills round JUMP from the top, clockwise, as the HUD's reload arc does
            _charge = _view.Graphic(TouchLayout.JumpCharge);
            if (_charge != null)
            {
                _charge.type = Image.Type.Filled;
                _charge.fillMethod = Image.FillMethod.Radial360;
                _charge.fillOrigin = (int)Image.Origin360.Top;
                _charge.fillClockwise = true;
                _charge.fillAmount = 0f;
            }

            // The stick's rings never change colour: faint at home, lit under a thumb
            _view.SetColor(TouchLayout.StickHome, WithAlpha(IdleColor(TouchLayout.StickHome), HomeAlpha));
            _view.SetColor(TouchLayout.StickBase, WithAlpha(HeldColor, BaseAlpha));
            _view.SetColor(TouchLayout.StickKnob, WithAlpha(HeldColor, HeldAlpha));

            Rest();
        }

        private void KeepColor(string id)
        {
            Image image = _view.Graphic(id);
            if (image != null) _idleColors[id] = WithAlpha(image.color, 1f);
        }

        #endregion

        #region Drawing

        /// <summary>Every control at rest: the stick's ring at home, the buttons idle, no charge.</summary>
        private void Rest()
        {
            if (_view != null) Draw(default);
        }

        private void Draw(in TouchPadView view)
        {
            DrawStick(view);

            for (int i = 0; i < TouchLayout.Buttons.Length && i < ButtonLabels.Length; i++)
            {
                var button = (TouchButton)i;
                bool aiming = button == TouchButton.Throw && view.Aiming;
                DrawButton(TouchLayout.Buttons[i], ButtonLabels[i], view.IsDown(button) || aiming, aiming);
            }

            if (_throwText != null) _view.SetText(TouchLayout.ThrowLabel, view.Aiming ? TouchText.AimLabel : _throwText);
            DrawCharge(view.JumpCharge);
        }

        private void DrawStick(in TouchPadView view)
        {
            bool active = view.StickActive;
            _view.SetActive(TouchLayout.StickHome, !active);
            _view.SetActive(TouchLayout.StickBase, active);
            _view.SetActive(TouchLayout.StickKnob, active);
            if (!active) return;

            PlaceCentre(TouchLayout.StickBase, view.BaseX, view.BaseY);
            PlaceCentre(TouchLayout.StickKnob, view.KnobX, view.KnobY);
        }

        private void DrawButton(string id, string labelId, bool held, bool aiming)
        {
            Color color = aiming ? AimColor : (held ? HeldColor : IdleColor(id));
            _view.SetColor(id, WithAlpha(color, held ? HeldAlpha : IdleAlpha));

            if (_labelColors.TryGetValue(labelId, out Color label))
            {
                _view.SetTextColor(labelId, WithAlpha(label, label.a * (held ? LabelHeldAlpha : LabelIdleAlpha)));
            }
        }

        private void DrawCharge(float charge)
        {
            bool charging = _charge != null && charge > 0.001f;
            _view.SetActive(TouchLayout.JumpCharge, charging);
            if (!charging) return;

            float fill = Mathf.Clamp01(charge);
            if (!Mathf.Approximately(_charge.fillAmount, fill)) _charge.fillAmount = fill;
            _view.SetColor(TouchLayout.JumpCharge, WithAlpha(fill >= 1f ? FullChargeColor : ChargeColor, ChargeAlpha));
        }

        /// <summary>
        /// Puts a node's centre on a point given in canvas units from the canvas's bottom-left
        /// corner (as TouchPadView gives it), wherever the layout anchors the node and whatever
        /// node it hangs from.
        /// </summary>
        private void PlaceCentre(string id, float x, float y)
        {
            RectTransform rect = _view.Rect(id);
            RectTransform parent = rect != null ? rect.parent as RectTransform : null;
            if (parent == null) return;

            // Canvas units, to the parent's own space (the canvas is scaled to the screen), to
            // the node's pivot, which sits off its centre by however its pivot is set
            Rect canvas = _canvasRect.rect;
            Vector3 world = _canvasRect.TransformPoint(new Vector3(canvas.xMin + x, canvas.yMin + y, 0f));
            Vector3 inParent = parent.InverseTransformPoint(world);
            Vector2 centre = rect.rect.center;
            var position = new Vector3(inParent.x - centre.x, inParent.y - centre.y, rect.localPosition.z);
            if (rect.localPosition != position) rect.localPosition = position;
        }

        private Color IdleColor(string id)
        {
            return _idleColors.TryGetValue(id, out Color color) ? color : Color.black;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        #endregion
    }
}
