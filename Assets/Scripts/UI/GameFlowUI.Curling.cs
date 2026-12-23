using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Lake.Curling;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The curling's page: comes up in place of the pause page when the rider stops on the lake's mat. The game
    /// itself is CurlingDirector's; this shows what it says and hands on what the player holds. Everything is done with
    /// one button, held and let go: SPACE, the pad's A or the big one on the screen. Pointing is a direction held
    /// or a drag anywhere on the ice. Esc, the pad's B and RIDE ON always lead out.
    /// </summary>
    public partial class GameFlowUI
    {
        // The rider arrives braking, and may be tapping the jump
        private const float CurlingInputDelay = 0.5f;

        // A drag right across the screen turns the stone this far (radians)
        private const float CurlDragTurn = 0.42f;

        // HOLD IT A LITTLE LONGER stays up this long
        private const float CurlToldSeconds = 2f;

        private enum CurlLayer
        {
            None,
            Card,
            Game,
            Ask,
            End,
            Wait,
            Count
        }

        private static readonly List<string> NoItems = new List<string>();
        private readonly List<string> _curlCardItems = new List<string>(MenuLayout.CurlCardItems);
        private readonly List<string> _curlAskItems = new List<string>(MenuLayout.CurlAskItems);
        private readonly List<string> _curlEndItems = new List<string>(MenuLayout.CurlEndItems);

        // Their ids, put together once
        private static readonly string[] CurlStones = Numbered(MenuLayout.CurlStone, CurlingRink.Stones);
        private static readonly string[] CurlYours = Numbered(MenuLayout.CurlYours, CurlingRink.StonesEach);
        private static readonly string[] CurlKeepers = Numbered(MenuLayout.CurlKeepers, CurlingRink.StonesEach);

        private CurlLayer _curlLayer;
        private bool _curlPressed;          // a finger or the mouse is on the big button
        private CurlingPhase _curlPhase;    // as last shown
        private float _curlToldUntil;

        private static string[] Numbered(string id, int count)
        {
            var ids = new string[count];
            for (int i = 0; i < count; i++) ids[i] = id + i;
            return ids;
        }

        private static CurlingGame CurlingNow
        {
            get
            {
                CurlingDirector director = CurlingDirector.Instance;
                return director != null && director.IsPlaying ? director.Game : null;
            }
        }

        /// <summary>What the page has beyond its layout: the button that is held, the ice that is dragged, and a wait a tap ends.</summary>
        private void BuildCurlingPage()
        {
            UiView view = _views[Page.Curling];

            var hold = view.Rect(MenuLayout.CurlHold).gameObject.AddComponent<UiDraggable>();
            hold.Begun = at => _curlPressed = true;
            hold.Ended = () => _curlPressed = false;

            view.Graphic(MenuLayout.CurlPad).raycastTarget = true;
            var pad = view.Rect(MenuLayout.CurlPad).gameObject.AddComponent<UiDraggable>();
            pad.Dragged = (at, was) => CurlingNow?.PointBy((at.x - was.x) / Mathf.Max(1, Screen.width) * CurlDragTurn);

            view.Graphic(MenuLayout.CurlAsk).raycastTarget = true;
            view.Graphic(MenuLayout.CurlWait).raycastTarget = true;
            var wait = view.Rect(MenuLayout.CurlWait).gameObject.AddComponent<UiDraggable>();
            wait.Begun = at =>
            {
                CurlingNow?.Wait(false);
                return false;
            };

            // In the game no key goes from button to button, so these two are clicked and never selected
            view.Clickable(MenuLayout.CurlTurn).Clicked = SwapCurl;
            view.Clickable(MenuLayout.CurlLeave).Clicked = LeaveCurling;
        }

        private void RefreshCurling()
        {
            _curlPressed = false;
            _curlToldUntil = 0f;
            _curlLayer = CurlLayer.None;
            _curlPhase = CurlingPhase.Card;
            ShowCurlLayer(CurlingNow != null ? CurlLayer.Card : CurlLayer.None);
            PlayUi(SoundId.UiSelect);
        }

        private void UpdateCurling(GameManager gm, Keyboard keyboard, Gamepad gamepad, bool pausePressed, float now)
        {
            CurlingDirector director = CurlingDirector.Instance;
            CurlingGame game = CurlingNow;
            if (game == null)
            {
                // Nobody to play with: never leave a run paused behind an empty page
                gm.ResumeGame();
                return;
            }

            bool locked = now < _inputLockedUntil;
            bool confirm = !locked && ((keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame));
            bool back = !locked && (pausePressed || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame));

            float turn = 0f;
            bool held = false;
            if (game.Waiting)
            {
                if (confirm || back) game.Wait(false);
            }
            else if (back)
            {
                LeaveCurling();
            }
            else if (_curlLayer == CurlLayer.Game)
            {
                if (CurlKeyPressed(keyboard, gamepad, game)) PlayUi(SoundId.UiMove);
                turn = CurlTurnHeld(keyboard, gamepad);
                held = _curlPressed || (keyboard != null && keyboard.spaceKey.isPressed) || (gamepad != null && gamepad.buttonSouth.isPressed);
            }
            else
            {
                if (!locked && _items[Page.Curling].Count > 1 && StepPressed(keyboard, gamepad)) MoveSelection(1);
                if (confirm) Activate(CurrentItem());
            }

            director.Hold(turn, held);
            ShowCurling(game, now);
        }

        /// <summary>RIDE ON, Esc or B: out of the card and the score at once; in the middle of a game it is asked first.</summary>
        private void LeaveCurling()
        {
            CurlingGame game = CurlingNow;
            if (game == null || game.Phase == CurlingPhase.Countdown) return;
            PlayUi(SoundId.UiBack);
            game.Leave();
        }

        private void SwapCurl()
        {
            CurlingGame game = CurlingNow;
            if (game == null || game.Phase != CurlingPhase.Aim) return;
            game.SwapCurl();
            PlayUi(SoundId.UiMove);
        }

        /// <summary>One of the curling's buttons, clicked or confirmed. False for any other page's.</summary>
        private bool ActivateCurling(string id)
        {
            CurlingGame game = CurlingNow;
            switch (id)
            {
                case MenuLayout.CurlPlay:
                    PlayUi(SoundId.UiSelect);
                    game?.Play();
                    return true;
                case MenuLayout.CurlRide:
                case MenuLayout.CurlDone:
                    LeaveCurling();
                    return true;
                case MenuLayout.CurlStay:
                    PlayUi(SoundId.UiSelect);
                    game?.Answer(false);
                    return true;
                case MenuLayout.CurlGo:
                    PlayUi(SoundId.UiBack);
                    game?.Answer(true);
                    return true;
                default:
                    return false;
            }
        }

        // Up and down change the curl, and a bumper curls its own way
        private static bool CurlKeyPressed(Keyboard keyboard, Gamepad gamepad, CurlingGame game)
        {
            int was = game.Curl;
            if (keyboard != null && (keyboard.wKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame
                || keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)) game.SwapCurl();
            if (gamepad != null)
            {
                if (gamepad.buttonWest.wasPressedThisFrame) game.SwapCurl();
                if (gamepad.leftShoulder.wasPressedThisFrame) game.SetCurl(-1);
                if (gamepad.rightShoulder.wasPressedThisFrame) game.SetCurl(1);
            }
            return game.Curl != was;
        }

        private static float CurlTurnHeld(Keyboard keyboard, Gamepad gamepad)
        {
            float turn = 0f;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) turn -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) turn += 1f;
            }
            if (gamepad != null)
            {
                if (gamepad.dpad.left.isPressed) turn -= 1f;
                if (gamepad.dpad.right.isPressed) turn += 1f;
                turn += gamepad.leftStick.x.ReadValue();
            }
            return Mathf.Clamp(turn, -1f, 1f);
        }

        // Two buttons side by side: any direction goes from the one to the other
        private static bool StepPressed(Keyboard keyboard, Gamepad gamepad)
        {
            return (keyboard != null && (keyboard.aKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame
                    || keyboard.wKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame
                    || keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame
                    || keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame))
                || (gamepad != null && (gamepad.dpad.left.wasPressedThisFrame || gamepad.dpad.right.wasPressedThisFrame
                    || gamepad.dpad.up.wasPressedThisFrame || gamepad.dpad.down.wasPressedThisFrame
                    || gamepad.leftStick.left.wasPressedThisFrame || gamepad.leftStick.right.wasPressedThisFrame));
        }

        #region Showing it

        private static CurlLayer LayerOf(CurlingGame game)
        {
            if (game.Waiting) return CurlLayer.Wait;
            if (game.Asking) return CurlLayer.Ask;
            switch (game.Phase)
            {
                case CurlingPhase.Card: return CurlLayer.Card;
                case CurlingPhase.Result: return game.InPhase >= CurlingGame.ResultDelay ? CurlLayer.End : CurlLayer.None;
                case CurlingPhase.Countdown: return CurlLayer.Count;
                case CurlingPhase.Done: return CurlLayer.None;
                default: return CurlLayer.Game;
            }
        }

        private void ShowCurlLayer(CurlLayer layer)
        {
            _curlLayer = layer;
            _curlPressed = false;

            UiView view = _views[Page.Curling];
            view.SetActive(MenuLayout.CurlCard, layer == CurlLayer.Card);
            // The question lies over the game, which goes on behind it
            view.SetActive(MenuLayout.CurlGame, layer == CurlLayer.Game || layer == CurlLayer.Ask);
            view.SetActive(MenuLayout.CurlAsk, layer == CurlLayer.Ask);
            view.SetActive(MenuLayout.CurlEnd, layer == CurlLayer.End);
            view.SetActive(MenuLayout.CurlWait, layer == CurlLayer.Wait);
            view.SetActive(MenuLayout.CurlCount, layer == CurlLayer.Count);

            _items[Page.Curling] = layer == CurlLayer.Card ? _curlCardItems : layer == CurlLayer.Ask ? _curlAskItems
                : layer == CurlLayer.End ? _curlEndItems : NoItems;
            _selected = 0;
            if (_screen == Page.Curling) RefreshSelection();
        }

        private void ShowCurling(CurlingGame game, float now)
        {
            UiView view = _views[Page.Curling];
            CurlLayer layer = LayerOf(game);
            if (layer != _curlLayer)
            {
                ShowCurlLayer(layer);
                if (layer == CurlLayer.End)
                {
                    view.SetText(MenuLayout.CurlEndTitle, CurlingText.ScoreLine(game.Score));
                    view.SetText(MenuLayout.CurlEndText, CurlingText.PayLine(game.Score.Result));
                }
            }

            if (layer == CurlLayer.Game) ShowCurlGame(view, game, now);
            else if (layer == CurlLayer.Count) view.SetText(MenuLayout.CurlCount, CurlingText.Count(game.CountShown));
            else if (layer == CurlLayer.Wait) view.SetText(MenuLayout.CurlWaitText, ControlScheme.Touch ? CurlingText.LookedAway : CurlingText.LookedAwayKeys);
            _curlPhase = game.Phase;
        }

        private void ShowCurlGame(UiView view, CurlingGame game, float now)
        {
            // Back at pointing with the stone still there: it was let go too soon
            if (game.Phase == CurlingPhase.Aim && _curlPhase == CurlingPhase.Weight) _curlToldUntil = now + CurlToldSeconds;
            else if (game.Phase != CurlingPhase.Aim) _curlToldUntil = 0f;

            view.SetText(MenuLayout.CurlHeadline, CurlingText.Headline(game, now < _curlToldUntil));
            ShowRings(view, game);
            for (int i = 0; i < CurlingRink.StonesEach; i++)
            {
                view.SetActive(CurlYours[i], i < game.PlayerLeft);
                view.SetActive(CurlKeepers[i], i < game.KeeperLeft);
            }

            bool weighing = game.Phase == CurlingPhase.Weight;
            view.SetActive(MenuLayout.CurlBar, weighing || game.Phase == CurlingPhase.Aim);
            RectTransform needle = view.Rect(MenuLayout.CurlNeedle);
            needle.anchorMin = new Vector2(game.Bar, 0f);
            needle.anchorMax = new Vector2(game.Bar, 1f);

            string button = CurlingText.Button(game);
            view.SetActive(MenuLayout.CurlHold, button != null);
            if (button == null)
            {
                _curlPressed = false;
            }
            else
            {
                view.SetText(MenuLayout.CurlHold, button);
                view.SetColor(MenuLayout.CurlHold, UiFactory.ToColor(weighing && CurlingBar.IsGreen(game.Bar) ? MenuLayout.CurlGreenColour
                    : game.Sweeping || game.Hurrying ? UiColors.Accent : UiColors.ButtonSelected));
            }

            view.SetActive(MenuLayout.CurlTurn, game.Phase == CurlingPhase.Aim);
            view.SetText(MenuLayout.CurlTurn, CurlingText.Curl(game.Curl));
        }

        /// <summary>The rings from above: every stone on them, and where the one being thrown would stop.</summary>
        private static void ShowRings(UiView view, CurlingGame game)
        {
            const float scale = MenuLayout.CurlMapSize / MenuLayout.CurlMapMetres, half = 0.5f * MenuLayout.CurlMapMetres;
            for (int i = 0; i < CurlStones.Length; i++)
            {
                CurlingStone stone = game.Sim.Stones[i];
                float z = stone.Z - CurlingRink.TeeZ;
                bool shown = i < game.Sim.Thrown && stone.InPlay && Mathf.Abs(z) < half && Mathf.Abs(stone.X) < half;
                view.SetActive(CurlStones[i], shown);
                if (shown) view.Rect(CurlStones[i]).anchoredPosition = new Vector2(stone.X * scale, z * scale);
            }

            bool marked = game.TryMark(out float x, out float at);
            view.SetActive(MenuLayout.CurlMark, marked);
            if (!marked) return;
            // One that stops short of the picture, or goes past it, is marked at its edge
            view.Rect(MenuLayout.CurlMark).anchoredPosition = new Vector2(Mathf.Clamp(x, -half, half) * scale, Mathf.Clamp(at - CurlingRink.TeeZ, -half, half) * scale);
        }

        #endregion
    }
}
