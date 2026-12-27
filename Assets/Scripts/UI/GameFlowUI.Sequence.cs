using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.UI.Layout;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using ETouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Shredsquatch.UI
{
    /// <summary>
    /// Listens for the old button sequence (ButtonSequence) on the title, on the pause page and in a run, and on
    /// the title for the same with a finger on the game's name. In a run the presses do what they always do; on
    /// a page the last two are kept from it, and when the sequence is through the page is as it was before.
    /// </summary>
    public partial class GameFlowUI
    {
        /// <summary>How a page stood before one of the last presses.</summary>
        private struct PageStand
        {
            public string Row;
            public GameMode Mode;
            public Difficulty Difficulty;
        }

        private const string LogoNode = "titleLogo";
        private const float LogoSlack = 0.12f;      // the finger may come down this much of its height outside it

        private readonly ButtonSequence _sequence = new ButtonSequence();
        private readonly PageStand[] _stands = new PageStand[ButtonSequence.Length + ButtonSequence.MostAtOnce];
        private readonly Vector3[] _logoCorners = new Vector3[4];
        private Page _sequencePage = Page.None;
        private bool _holdsTouch;

        /// <summary>
        /// Every frame, before the page or the pause key reads its own presses. True when this frame's are not
        /// for the page.
        /// </summary>
        private bool WatchSequence(GameManager gm, Keyboard keyboard, Gamepad gamepad, float now)
        {
            bool riding = _screen == Page.None && gm.CurrentState == GameState.Playing;
            if ((!riding && _screen != Page.Title && _screen != Page.Pause) || _screen != _sequencePage)
            {
                // Begun on one page it is not gone on with on another
                _sequence.Forget();
                _sequencePage = _screen;
            }
            if (!riding && _screen != Page.Title && _screen != Page.Pause) return false;

            SequencePress pressed = Pressed(keyboard, gamepad);
            if (_screen == Page.Title) pressed |= Fingers();
            if (pressed == SequencePress.None) return false;

            if (!riding)
            {
                var stand = new PageStand { Row = CurrentItem(), Mode = _mode, Difficulty = _difficulty };
                // Two at once are two presses, and the page stands as it does before both
                for (int i = 0; i < ButtonSequence.MostAtOnce; i++) _stands[(_sequence.Presses + i) % _stands.Length] = stand;
            }

            SequenceStep step = _sequence.Press(pressed, now);
            if (step == SequenceStep.Done) TurnSecret(riding);
            if (riding || step == SequenceStep.Nothing) return false;

            // The key is still down next frame, and A is a step to the left while it is held
            _repeatDirection = 0;
            _requireRelease = true;
            return true;
        }

        private void TurnSecret(bool riding)
        {
            if (!riding) StandAsBefore(_stands[(_sequence.Presses - ButtonSequence.Length) % _stands.Length]);

            SecretCode.Set(!SecretCode.On);
            PlayUi(SecretCode.On ? SoundId.SecretJingle : SoundId.PowerupExpire);
            if (!SecretCode.On) return;

            try
            {
                // From the middle of the page, or about where the rider is
                GlintBurst.Throw(transform, 0.5f, riding ? 0.42f : 0.62f, riding ? 0.45f : 0.75f);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[GameFlowUI] The glints could not be drawn: " + e.Message);
            }
        }

        private void StandAsBefore(in PageStand stand)
        {
            Disarm();
            int row = stand.Row != null ? _items[_screen].IndexOf(stand.Row) : -1;
            if (row >= 0) _selected = row;
            if (_screen == Page.Title)
            {
                _hintFlash = 0f;
                _mode = stand.Mode;
                _difficulty = stand.Difficulty;
                RefreshMode();
                RefreshBoard(_views[Page.Title]);
            }
            RefreshSelection();
        }

        private static SequencePress Pressed(Keyboard keyboard, Gamepad gamepad)
        {
            SequencePress pressed = SequencePress.None;
            if (keyboard != null)
            {
                if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame) pressed |= SequencePress.Up;
                if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame) pressed |= SequencePress.Down;
                if (keyboard.leftArrowKey.wasPressedThisFrame) pressed |= SequencePress.Left;
                if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame) pressed |= SequencePress.Right;
                if (keyboard[Key.B].wasPressedThisFrame) pressed |= SequencePress.B;
                if (keyboard.aKey.wasPressedThisFrame) pressed |= SequencePress.LetterA;
            }
            if (gamepad != null)
            {
                if (gamepad.dpad.up.wasPressedThisFrame || gamepad.leftStick.up.wasPressedThisFrame) pressed |= SequencePress.Up;
                if (gamepad.dpad.down.wasPressedThisFrame || gamepad.leftStick.down.wasPressedThisFrame) pressed |= SequencePress.Down;
                if (gamepad.dpad.left.wasPressedThisFrame || gamepad.leftStick.left.wasPressedThisFrame) pressed |= SequencePress.Left;
                if (gamepad.dpad.right.wasPressedThisFrame || gamepad.leftStick.right.wasPressedThisFrame) pressed |= SequencePress.Right;
                if (gamepad.buttonEast.wasPressedThisFrame) pressed |= SequencePress.B;
                if (gamepad.buttonSouth.wasPressedThisFrame) pressed |= SequencePress.A;
            }
            return pressed;
        }

        #region A finger on the name

        /// <summary>What a finger lifted this frame did, if it came down on the game's name. Nothing else there listens to one.</summary>
        private SequencePress Fingers()
        {
            if (Touchscreen.current != null)
            {
                HoldTouch();
                var touches = ETouch.activeTouches;
                for (int i = 0; i < touches.Count; i++)
                {
                    if (touches[i].phase == ETouchPhase.Ended) return Finger(touches[i].startScreenPosition, touches[i].screenPosition);
                }
                return SequencePress.None;
            }

#if ENABLE_LEGACY_INPUT_MANAGER
            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
            {
                UnityEngine.Touch touch = UnityEngine.Input.GetTouch(i);
                if (touch.phase == UnityEngine.TouchPhase.Ended) return Finger(touch.rawPosition, touch.position);
            }
#endif
            return SequencePress.None;
        }

        // Held on to while the menus are there: a test's fixture can switch it off behind us
        private void HoldTouch()
        {
            if (_holdsTouch && EnhancedTouchSupport.enabled) return;
            EnhancedTouchSupport.Enable();
            _holdsTouch = true;
        }

        private void LetTouchGo()
        {
            if (_holdsTouch && EnhancedTouchSupport.enabled) EnhancedTouchSupport.Disable();
            _holdsTouch = false;
        }

        private SequencePress Finger(Vector2 from, Vector2 to)
        {
            RectTransform logo = _views[Page.Title].Rect(LogoNode);
            if (logo == null) return SequencePress.None;

            // The canvas is laid over the screen, so its corners are the screen's own pixels
            logo.GetWorldCorners(_logoCorners);
            Vector2 low = _logoCorners[0], high = _logoCorners[2];
            float slack = (high.y - low.y) * LogoSlack;
            if (from.x < low.x || from.x > high.x || from.y < low.y - slack || from.y > high.y + slack) return SequencePress.None;

            float scale = _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
            return _sequence.Finger(from.x / scale, from.y / scale, to.x / scale, to.y / scale);
        }

        #endregion
    }
}
