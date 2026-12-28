using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.UI.Layout;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using ETouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Shredsquatch.UI
{
    /// <summary>
    /// A catch is seen before its results: for a moment (CatchScene) there is nothing over the picture but the
    /// headline, while the view goes to the Sasquatch and the rider (FirstPersonCamera.BeginCatch). A press
    /// brings the results sooner. The run is over and recorded already: only its page waits. Under the avalanche it is
    /// the rider in the snow that is seen (AvalancheBurial), for longer, until the patrol digs. Every other ending has
    /// its page at once.
    /// </summary>
    public partial class GameFlowUI
    {
        // With the Sasquatch further from the rider than this (m) there is nothing to look at
        private const float CatchReach = 30f;

        // The Input System's keys are numbered from 1 to this (Key.OEM5)
        private const int LastKey = 110;

        private readonly CatchScene _catch = new CatchScene();
        private FirstPersonCamera _catchView;
        private bool _catchTitleStays;      // until the results have faded in over it

        /// <summary>The Sasquatch, or the avalanche, has just caught the rider: show it. False when the results are to come at once.</summary>
        private bool BeginCatch()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return false;
            RunEndReason reason = gm.LastEndReason;
            bool buried = reason == RunEndReason.Buried;
            if (!buried && reason != RunEndReason.Caught) return false;

            try
            {
                FirstPersonCamera view = FindAnyObjectByType<FirstPersonCamera>();
                if (view == null) return false;
                if (buried)
                {
                    Transform mound = AvalancheDirector.Burial != null ? AvalancheDirector.Burial.Focus : null;
                    if (mound == null || !view.BeginCatch(mound, AvalancheBurial.SeenTall, AvalancheBurial.SeenWide)) return false;
                }
                else
                {
                    SasquatchAI beast = FindAnyObjectByType<SasquatchAI>();
                    if (beast == null) return false;
                    if ((beast.transform.position - view.transform.position).sqrMagnitude > CatchReach * CatchReach) return false;
                    if (!view.BeginCatch(beast.transform)) return false;
                }
                _catchView = view;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[GameFlowUI] The catch could not be shown: " + e.Message);
                return false;
            }

            if (buried) _catch.Begin(BurialScene.Seconds, BurialScene.SkipAfter);
            else _catch.Begin();
            Show(Page.Catch);
            _views[Page.Catch].SetText(MenuLayout.CatchTitle, RunEndText.Title(reason));
            _views[Page.Catch].SetTextColor(MenuLayout.CatchTitle, UiFactory.ToColor(RunEndText.TitleColor(reason)));
            return true;
        }

        private void UpdateCatch(Keyboard keyboard, Gamepad gamepad, float dt)
        {
            if (!_catch.Step(dt, FreshPress(keyboard, gamepad))) return;

            Show(EndPage());
            if (_catchView != null) _catchView.MakeRoomForResults();

            // The headline stands where it stood while the page comes up under it
            _groups[Page.Catch].alpha = 1f;
            _views[Page.Catch].Root.gameObject.SetActive(true);
            _catchTitleStays = true;
        }

        private void UpdateCatchTitle()
        {
            if (_screen != Page.Catch) _catch.Stop();
            if (!_catchTitleStays) return;
            if (_screen == Page.GameOver && _groups[Page.GameOver].alpha < 1f) return;
            _catchTitleStays = false;
            if (_screen != Page.Catch) _views[Page.Catch].Root.gameObject.SetActive(false);
        }

        /// <summary>
        /// Any key, button or finger that went down in this frame. One by one: the keyboard's own "any key" says
        /// nothing while the rider still holds another.
        /// </summary>
        private bool FreshPress(Keyboard keyboard, Gamepad gamepad)
        {
            if (keyboard != null)
            {
                for (int key = 1; key <= LastKey; key++)
                {
                    if (Down(keyboard[(Key)key])) return true;
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && (Down(mouse.leftButton) || Down(mouse.rightButton) || Down(mouse.middleButton))) return true;

            // Not the sticks: they are still being let go of
            if (gamepad != null && (Down(gamepad.buttonSouth) || Down(gamepad.buttonEast) || Down(gamepad.buttonWest) || Down(gamepad.buttonNorth)
                || Down(gamepad.startButton) || Down(gamepad.selectButton) || Down(gamepad.leftShoulder) || Down(gamepad.rightShoulder)
                || Down(gamepad.leftTrigger) || Down(gamepad.rightTrigger)
                || Down(gamepad.dpad.up) || Down(gamepad.dpad.down) || Down(gamepad.dpad.left) || Down(gamepad.dpad.right))) return true;

            if (Touchscreen.current != null)
            {
                HoldTouch();
                var touches = ETouch.activeTouches;
                for (int i = 0; i < touches.Count; i++)
                {
                    if (touches[i].phase == ETouchPhase.Began) return true;
                }
                return false;
            }

#if ENABLE_LEGACY_INPUT_MANAGER
            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
            {
                if (UnityEngine.Input.GetTouch(i).phase == UnityEngine.TouchPhase.Began) return true;
            }
#endif
            return false;
        }

        private static bool Down(ButtonControl button) => button != null && button.wasPressedThisFrame;
    }
}
