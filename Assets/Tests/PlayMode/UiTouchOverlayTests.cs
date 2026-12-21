using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The touch controls as drawn: on a canvas of their own that takes no taps, the stick's ring
    /// waiting at home until a thumb lands and then under the thumb, buttons lit while held, THROW
    /// turning to AIM, the charge filling round JUMP, and all of it gone while hidden.
    /// </summary>
    [TestFixture]
    public class UiTouchOverlayTests
    {
        private TouchOverlay _overlay;
        private Canvas _canvas;
        private UiFormat _format;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _overlay = TouchOverlay.Create();
            _overlay.Show(true);
            _format = UiFormats.ForScreen(Screen.width, Screen.height);
            yield return null;

            GameObject canvas = GameObject.Find("Touch Canvas");
            Assert.IsNotNull(canvas, "shown, the overlay's canvas is up");
            _canvas = canvas.GetComponent<Canvas>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            // The canvas goes with the overlay; taken here as well, so a failure cannot leave it
            // up for the next test to find
            if (_overlay != null) Object.Destroy(_overlay.gameObject);
            if (_canvas != null) Object.Destroy(_canvas.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Canvas_TakesNoTaps()
        {
            Assert.AreEqual(TouchOverlay.SortingOrder, _canvas.sortingOrder);
            GraphicRaycaster raycaster = _canvas.GetComponent<GraphicRaycaster>();
            Assert.IsTrue(raycaster == null || !raycaster.enabled, "nothing to catch the menus' taps");

            _overlay.Render(default, _format);
            foreach (Graphic graphic in _canvas.GetComponentsInChildren<Graphic>(true))
            {
                Assert.IsFalse(graphic.raycastTarget, graphic.name);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stick_WaitsAtHome_ThenSitsUnderTheThumb()
        {
            _overlay.Render(default, _format);
            Assert.IsTrue(Active(TouchLayout.StickHome));
            Assert.IsFalse(Active(TouchLayout.StickBase));
            Assert.IsFalse(Active(TouchLayout.StickKnob));

            var thumb = new TouchPadView
            {
                StickActive = true, BaseX = 400f, BaseY = 300f, KnobX = 470f, KnobY = 330f, StickRadius = TouchLayout.StickRadius
            };
            _overlay.Render(thumb, _format);
            Assert.IsFalse(Active(TouchLayout.StickHome), "the home ring makes way");
            Assert.IsTrue(Active(TouchLayout.StickBase));
            Assert.IsTrue(Active(TouchLayout.StickKnob));
            AssertCentredAt(TouchLayout.StickBase, 400f, 300f);
            AssertCentredAt(TouchLayout.StickKnob, 470f, 330f);

            // The thumb slides on, and the knob with it
            thumb.KnobX = 350f;
            thumb.KnobY = 260f;
            _overlay.Render(thumb, _format);
            AssertCentredAt(TouchLayout.StickKnob, 350f, 260f);

            // Lifted, the stick goes home
            _overlay.Render(default, _format);
            Assert.IsTrue(Active(TouchLayout.StickHome));
            Assert.IsFalse(Active(TouchLayout.StickBase));
            Assert.IsFalse(Active(TouchLayout.StickKnob));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Buttons_LightUpWhileHeld()
        {
            _overlay.Render(default, _format);
            Image jump = Picture(TouchLayout.Jump);
            Image grab = Picture(TouchLayout.Grab);
            Color idle = jump.color;
            Assert.AreEqual(TouchOverlay.IdleAlpha, idle.a, 1e-3f, "see-through while idle");

            _overlay.Render(new TouchPadView { Jump = true }, _format);
            Assert.AreEqual(TouchOverlay.HeldAlpha, jump.color.a, 1e-3f, "more solid under a finger");
            Assert.AreNotEqual((Vector3)(Vector4)idle, (Vector3)(Vector4)jump.color, "and lit");
            Assert.AreEqual(TouchOverlay.IdleAlpha, grab.color.a, 1e-3f, "only the button held");

            _overlay.Render(default, _format);
            Assert.AreEqual(idle, jump.color);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Throw_SaysAimWhileAiming()
        {
            _overlay.Render(default, _format);
            Text label = Words(TouchLayout.ThrowLabel);
            string throwText = label.text;
            Assert.AreNotEqual(TouchText.AimLabel, throwText);

            _overlay.Render(new TouchPadView { Throw = true, Aiming = true }, _format);
            Assert.AreEqual(TouchText.AimLabel, label.text);
            Assert.AreEqual(TouchOverlay.HeldAlpha, Picture(TouchLayout.Throw).color.a, 1e-3f);

            _overlay.Render(default, _format);
            Assert.AreEqual(throwText, label.text);
            Assert.AreEqual(TouchOverlay.IdleAlpha, Picture(TouchLayout.Throw).color.a, 1e-3f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Jump_ChargeFillsRoundIt()
        {
            _overlay.Render(default, _format);
            Image charge = Picture(TouchLayout.JumpCharge);
            Assert.IsFalse(charge.gameObject.activeSelf, "no charge, no ring");

            _overlay.Render(new TouchPadView { Jump = true, JumpCharge = 0.5f }, _format);
            Assert.IsTrue(charge.gameObject.activeSelf);
            Assert.AreEqual(Image.Type.Filled, charge.type);
            Assert.AreEqual(Image.FillMethod.Radial360, charge.fillMethod);
            Assert.AreEqual(0.5f, charge.fillAmount, 1e-3f);

            _overlay.Render(new TouchPadView { Jump = true, JumpCharge = 1f }, _format);
            Assert.AreEqual(1f, charge.fillAmount, 1e-3f);

            _overlay.Render(default, _format);
            Assert.IsFalse(charge.gameObject.activeSelf, "gone once the jump goes");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Hidden_ShowsNothing_AndComesBackAtRest()
        {
            _overlay.Render(new TouchPadView
            {
                StickActive = true, BaseX = 400f, BaseY = 300f, KnobX = 400f, KnobY = 300f, Jump = true, JumpCharge = 0.7f
            }, _format);

            _overlay.Show(false);
            Assert.IsFalse(_canvas.gameObject.activeSelf);

            _overlay.Show(true);
            Assert.IsTrue(_canvas.gameObject.activeSelf);
            Assert.IsTrue(Active(TouchLayout.StickHome), "the stick back home");
            Assert.IsFalse(Active(TouchLayout.StickBase));
            Assert.IsFalse(Active(TouchLayout.JumpCharge));
            Assert.AreEqual(TouchOverlay.IdleAlpha, Picture(TouchLayout.Jump).color.a, 1e-3f);

            // Switched off, it hides too, however it was last told to show
            _overlay.enabled = false;
            Assert.IsFalse(_canvas.gameObject.activeSelf);
            _overlay.enabled = true;
            Assert.IsTrue(_canvas.gameObject.activeSelf);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Render_LaysOutAfresh_WhenTheFormatChanges()
        {
            UiFormat other = _format == UiFormat.Wide ? UiFormat.Tall : UiFormat.Wide;
            _overlay.Render(default, other);
            yield return null;

            Assert.AreEqual(1, Count(TouchLayout.Jump), "the old layout is gone");
            UiNode planned = TouchLayout.Build(other).Find(TouchLayout.Jump);
            RectTransform jump = Node(TouchLayout.Jump);
            Assert.AreEqual(planned.X, jump.anchoredPosition.x, 1e-3f);
            Assert.AreEqual(planned.Y, jump.anchoredPosition.y, 1e-3f);

            // Drawn as before in the new layout
            _overlay.Render(new TouchPadView { StickActive = true, BaseX = 300f, BaseY = 260f, KnobX = 300f, KnobY = 260f }, other);
            Assert.IsTrue(Active(TouchLayout.StickBase));
            AssertCentredAt(TouchLayout.StickBase, 300f, 260f);
        }

        [UnityTest]
        public IEnumerator Overlay_TakesItsCanvasWithIt()
        {
            GameObject canvas = _canvas.gameObject;
            Object.Destroy(_overlay.gameObject);
            _overlay = null;
            yield return null;
            yield return null;

            Assert.IsTrue(canvas == null);
        }

        /// <summary>
        /// The node's centre sits at a point given in canvas units from the bottom-left corner: on
        /// a canvas over the screen, that many units times the canvas's scale in screen pixels.
        /// </summary>
        private void AssertCentredAt(string id, float x, float y)
        {
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, _canvas.renderMode);
            float scale = _canvas.scaleFactor;

            var corners = new Vector3[4];
            Node(id).GetWorldCorners(corners);
            Vector3 centre = (corners[0] + corners[2]) * 0.5f;
            Assert.AreEqual(x * scale, centre.x, 0.5f, id + " across");
            Assert.AreEqual(y * scale, centre.y, 0.5f, id + " up");
        }

        private bool Active(string id)
        {
            return Node(id).gameObject.activeSelf;
        }

        private Image Picture(string id)
        {
            Image image = Node(id).GetComponent<Image>();
            Assert.IsNotNull(image, id + " is a picture");
            return image;
        }

        private Text Words(string id)
        {
            Text text = Node(id).GetComponent<Text>();
            Assert.IsNotNull(text, id + " is a text");
            return text;
        }

        private RectTransform Node(string id)
        {
            foreach (RectTransform node in _canvas.GetComponentsInChildren<RectTransform>(true))
            {
                if (node.name == id) return node;
            }
            Assert.Fail("no touch node " + id);
            return null;
        }

        private int Count(string id)
        {
            int count = 0;
            foreach (RectTransform node in _canvas.GetComponentsInChildren<RectTransform>(true))
            {
                if (node.name == id) count++;
            }
            return count;
        }
    }
}
