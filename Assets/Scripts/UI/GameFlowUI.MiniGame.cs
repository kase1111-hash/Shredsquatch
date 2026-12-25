using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The page of the lodge's games and the ice fishing: comes up in place of the pause page when the rider stops on
    /// a game's mat. The games are MiniGameDirector's; this shows what its session says and hands on what the player holds.
    /// Every one is played with a direction (keys, stick, or a drag anywhere) and one button, held and let go: SPACE, the pad's A or the
    /// big one on the screen, which can be dragged too, so that one thumb is enough. Esc, the pad's B and RIDE ON
    /// always lead out.
    /// </summary>
    public partial class GameFlowUI
    {
        // The rider arrives braking, and may be tapping the jump
        private const float MiniGameInputDelay = 0.5f;

        private enum MiniLayer
        {
            None,
            Card,
            Game,
            Ask,
            End,
            Wait,
            Count
        }

        private readonly List<string> _miniCardItems = new List<string>(MenuLayout.MiniCardItems);
        private readonly List<string> _miniAskItems = new List<string>(MenuLayout.MiniAskItems);
        private readonly List<string> _miniEndItems = new List<string>(MenuLayout.MiniEndItems);
        private readonly List<string> _miniLastItems = new List<string>(MenuLayout.MiniLastItems);

        // Their ids, put together once
        private static readonly string[] MiniYouIds = MiniSideIds(MenuLayout.MiniYou), MiniOtherIds = MiniSideIds(MenuLayout.MiniOther);

        private MiniLayer _miniLayer;
        private bool _miniPressed;              // a finger or the mouse is on the big button
        private Vector2 _miniDrag;              // pixels since the last frame
        private int _miniArrow;                 // ...or on an arrow beside the bar: -1 the left one, 1 the right one
        private MiniGameKind _miniShown;        // the game on the card, and of how many
        private int _miniOffered;

        private static readonly string[] MiniPipIds = MiniRowIds(MenuLayout.MiniPip, MenuLayout.MiniPips);

        private static string[] MiniRowIds(string id, int count)
        {
            var ids = new string[count];
            for (int i = 0; i < count; i++) ids[i] = id + i;
            return ids;
        }

        private static string[] MiniSideIds(string side)
        {
            var ids = new string[2 + MenuLayout.MiniMarks];
            ids[0] = side + MenuLayout.MiniSideName;
            ids[1] = side + MenuLayout.MiniSideValue;
            for (int i = 0; i < MenuLayout.MiniMarks; i++) ids[2 + i] = side + MenuLayout.MiniSideLeft + i;
            return ids;
        }

        private static MiniGameSession MiniGameNow
        {
            get
            {
                MiniGameDirector director = MiniGameDirector.Instance;
                return director != null && director.IsPlaying ? director.Session : null;
            }
        }

        /// <summary>What the page has beyond its layout: the button that is held, the screen that is dragged, and a wait a tap ends.</summary>
        private void BuildMiniGamePage()
        {
            UiView view = _views[Page.MiniGame];

            var hold = view.Rect(MenuLayout.MiniHold).gameObject.AddComponent<UiDraggable>();
            hold.Begun = at => _miniPressed = true;
            hold.Dragged = (at, was) => _miniDrag += at - was;
            hold.Ended = () => _miniPressed = false;

            view.Graphic(MenuLayout.MiniPad).raycastTarget = true;
            var pad = view.Rect(MenuLayout.MiniPad).gameObject.AddComponent<UiDraggable>();
            pad.Dragged = (at, was) => _miniDrag += at - was;

            // The arrows only point; but who puts a finger on one means that way
            MiniArrow(view, MenuLayout.MiniArrowLow, -1);
            MiniArrow(view, MenuLayout.MiniArrowHigh, 1);

            view.Graphic(MenuLayout.MiniAsk).raycastTarget = true;
            view.Graphic(MenuLayout.MiniWait).raycastTarget = true;
            var wait = view.Rect(MenuLayout.MiniWait).gameObject.AddComponent<UiDraggable>();
            wait.Begun = at =>
            {
                MiniGameNow?.Wait(false);
                return false;
            };

            // In the game no key goes from button to button, nor to the tabs: these are clicked and never selected
            view.Clickable(MenuLayout.MiniLeave).Clicked = LeaveMiniGame;
            for (int i = 0; i < MenuLayout.MiniTabs; i++)
            {
                int tab = i;
                view.Clickable(MenuLayout.MiniTabItems[i]).Clicked = () => PickMiniGame(tab);
            }
        }

        private void MiniArrow(UiView view, string id, int way)
        {
            // The picture points to the right
            view.Rect(id).localScale = new Vector3(way, 1f, 1f);
            view.Graphic(id).raycastTarget = true;
            var arrow = view.Rect(id).gameObject.AddComponent<UiDraggable>();
            arrow.Begun = at =>
            {
                _miniArrow = way;
                return true;
            };
            arrow.Ended = () => _miniArrow = 0;
        }

        private void RefreshMiniGame()
        {
            _miniPressed = false;
            _miniArrow = 0;
            _miniDrag = Vector2.zero;
            _miniLayer = MiniLayer.None;
            ShowMiniLayer(MiniGameNow != null ? MiniLayerOf(MiniGameNow) : MiniLayer.None);
            PlayUi(SoundId.UiSelect);
        }

        private void UpdateMiniGame(GameManager gm, Keyboard keyboard, Gamepad gamepad, bool pausePressed, float now)
        {
            MiniGameDirector director = MiniGameDirector.Instance;
            MiniGameSession session = MiniGameNow;
            if (session == null)
            {
                // Nobody to play with: never leave a run paused behind an empty page
                gm.ResumeGame();
                return;
            }

            bool locked = now < _inputLockedUntil;
            bool confirm = !locked && ((keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame));
            bool back = !locked && (pausePressed || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame));

            // Said on every page: the press that chose PLAY, or answered a question, is held on into the game and is no throw till it was let go
            var input = new MiniGameInput
            {
                Button = _miniPressed || (keyboard != null && keyboard.spaceKey.isPressed) || (gamepad != null && gamepad.buttonSouth.isPressed)
            };
            if (session.Waiting)
            {
                if (confirm || back) session.Wait(false);
            }
            else if (back)
            {
                LeaveMiniGame();
            }
            else if (_miniLayer == MiniLayer.Game)
            {
                Vector2 held = MiniDirectionHeld(keyboard, gamepad);
                input.X = Mathf.Clamp(held.x + _miniArrow, -1f, 1f);
                input.Y = held.y;
                float height = Mathf.Max(1, Screen.height);
                input.DragX = _miniDrag.x / height;
                input.DragY = _miniDrag.y / height;
            }
            else
            {
                if (!locked) StepMiniGame(session, keyboard, gamepad);
                if (confirm) Activate(CurrentItem());
            }
            _miniDrag = Vector2.zero;

            director.Hold(input);
            ShowMiniGame(director, session);
        }

        // On a card with a choice left and right go through the games, up and down from PLAY to RIDE ON; everywhere else any
        // direction goes from the one button to the other
        private void StepMiniGame(MiniGameSession session, Keyboard keyboard, Gamepad gamepad)
        {
            if (_miniLayer == MiniLayer.Card && session.Offered.Count > 1)
            {
                int across = AcrossPressed(keyboard, gamepad);
                if (across != 0)
                {
                    int count = session.Offered.Count;
                    PickMiniGame((session.Picked + across + count) % count);
                    return;
                }
            }
            if (_items[Page.MiniGame].Count > 1 && StepPressed(keyboard, gamepad)) MoveSelection(1);
        }

        private static int AcrossPressed(Keyboard keyboard, Gamepad gamepad)
        {
            int across = 0;
            if (keyboard != null)
            {
                if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame) across--;
                if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame) across++;
            }
            if (gamepad != null)
            {
                if (gamepad.dpad.left.wasPressedThisFrame || gamepad.leftStick.left.wasPressedThisFrame || gamepad.leftShoulder.wasPressedThisFrame) across--;
                if (gamepad.dpad.right.wasPressedThisFrame || gamepad.leftStick.right.wasPressedThisFrame || gamepad.rightShoulder.wasPressedThisFrame) across++;
            }
            return Mathf.Clamp(across, -1, 1);
        }

        private static Vector2 MiniDirectionHeld(Keyboard keyboard, Gamepad gamepad)
        {
            Vector2 held = Vector2.zero;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) held.x -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) held.x += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) held.y -= 1f;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) held.y += 1f;
            }
            if (gamepad != null) held += gamepad.dpad.ReadValue() + gamepad.leftStick.ReadValue();
            return new Vector2(Mathf.Clamp(held.x, -1f, 1f), Mathf.Clamp(held.y, -1f, 1f));
        }

        private void PickMiniGame(int index)
        {
            MiniGameSession session = MiniGameNow;
            if (session == null || session.Phase != MiniGamePhase.Card || index >= session.Offered.Count || index == session.Picked) return;
            MiniGameDirector.Instance.Pick(index);
            PlayUi(SoundId.UiMove);
            // PLAY is what they want of the one they picked
            _selected = 0;
            RefreshSelection();
        }

        /// <summary>RIDE ON, Esc or B: out of the card and the score at once; in the middle of a game it is asked first.</summary>
        private void LeaveMiniGame()
        {
            MiniGameSession session = MiniGameNow;
            if (session == null || session.Phase == MiniGamePhase.Countdown) return;
            PlayUi(SoundId.UiBack);
            MiniGameDirector.Instance.Leave();
        }

        /// <summary>One of the page's buttons, clicked or confirmed. False for any other page's.</summary>
        private bool ActivateMiniGame(string id)
        {
            MiniGameDirector director = MiniGameDirector.Instance;
            MiniGameSession session = MiniGameNow;
            switch (id)
            {
                case MenuLayout.MiniPlay:
                    PlayUi(SoundId.UiSelect);
                    if (session != null) director.Play();
                    return true;
                case MenuLayout.MiniAnother:
                    PlayUi(SoundId.UiSelect);
                    if (session != null) director.Another();
                    return true;
                case MenuLayout.MiniRide:
                case MenuLayout.MiniDone:
                    LeaveMiniGame();
                    return true;
                case MenuLayout.MiniStay:
                    PlayUi(SoundId.UiSelect);
                    session?.Answer(false);
                    return true;
                case MenuLayout.MiniGo:
                    PlayUi(SoundId.UiBack);
                    session?.Answer(true);
                    return true;
                default:
                    return false;
            }
        }

        #region Showing the mini games

        private static MiniLayer MiniLayerOf(MiniGameSession session)
        {
            if (session.Waiting) return MiniLayer.Wait;
            if (session.Asking) return MiniLayer.Ask;
            switch (session.Phase)
            {
                case MiniGamePhase.Card: return MiniLayer.Card;
                case MiniGamePhase.Play: return MiniLayer.Game;
                case MiniGamePhase.Result: return MiniLayer.End;
                case MiniGamePhase.Countdown: return MiniLayer.Count;
                default: return MiniLayer.None;
            }
        }

        private void ShowMiniLayer(MiniLayer layer)
        {
            _miniLayer = layer;
            _miniPressed = false;
            _miniArrow = 0;
            _miniShown = MiniGameKind.None;

            UiView view = _views[Page.MiniGame];
            view.SetActive(MenuLayout.MiniCard, layer == MiniLayer.Card);
            // The question lies over the game, which waits behind it
            view.SetActive(MenuLayout.MiniGame, layer == MiniLayer.Game || layer == MiniLayer.Ask);
            view.SetActive(MenuLayout.MiniAsk, layer == MiniLayer.Ask);
            view.SetActive(MenuLayout.MiniEnd, layer == MiniLayer.End);
            view.SetActive(MenuLayout.MiniWait, layer == MiniLayer.Wait);
            view.SetActive(MenuLayout.MiniCount, layer == MiniLayer.Count);

            MiniGameSession session = MiniGameNow;
            _items[Page.MiniGame] = layer == MiniLayer.Card ? _miniCardItems : layer == MiniLayer.Ask ? _miniAskItems
                : layer != MiniLayer.End ? NoItems : session != null && session.MayGoOn ? _miniEndItems : _miniLastItems;
            _selected = 0;
            if (layer == MiniLayer.End && session != null) ShowMiniEnd(view, session);
            if (_screen == Page.MiniGame) RefreshSelection();
        }

        private void ShowMiniEnd(UiView view, MiniGameSession session)
        {
            MiniGameResult result = session.Game.Result;
            view.SetText(MenuLayout.MiniEndTitle, MiniGameText.ScoreLine(result));
            view.SetText(MenuLayout.MiniEndText, MiniGameText.PayLine(result.Outcome));
            view.SetActive(MenuLayout.MiniEndBest, MiniGameDirector.Instance.NewBest);
            view.SetActive(MenuLayout.MiniAnother, session.MayGoOn);
            PlaceMiniEnd(view, session);
        }

        // Side by side, or RIDE ON alone in the middle
        private static void PlaceMiniEnd(UiView view, MiniGameSession session)
        {
            RectTransform done = view.Rect(MenuLayout.MiniDone);
            float x = session.MayGoOn ? 0.5f * (done.sizeDelta.x + MenuLayout.MiniEndGap) : 0f;
            done.anchoredPosition = new Vector2(x, done.anchoredPosition.y);
        }

        // The screen took another shape, and everything on the page is back where its layout has it
        private void PlaceMiniGamePage()
        {
            _miniShown = MiniGameKind.None;
            MiniGameSession session = MiniGameNow;
            if (_miniLayer == MiniLayer.End && session != null) PlaceMiniEnd(_views[Page.MiniGame], session);
        }

        private void ShowMiniGame(MiniGameDirector director, MiniGameSession session)
        {
            UiView view = _views[Page.MiniGame];
            MiniLayer layer = MiniLayerOf(session);
            if (layer != _miniLayer) ShowMiniLayer(layer);

            if (layer == MiniLayer.Card) ShowMiniCard(view, session);
            else if (layer == MiniLayer.Game) ShowMiniPlay(view, session);
            else if (layer == MiniLayer.Count) view.SetText(MenuLayout.MiniCount, MiniGameText.Count(session.CountShown));
            // One who left the pause after the last throw is here a frame before the director has counted the score
            else if (layer == MiniLayer.End) view.SetActive(MenuLayout.MiniEndBest, director.NewBest);
            else if (layer == MiniLayer.Wait) view.SetText(MenuLayout.MiniWaitText, ControlScheme.Touch ? MiniGameText.LookedAway : MiniGameText.LookedAwayKeys);
        }

        private void ShowMiniCard(UiView view, MiniGameSession session)
        {
            int count = session.Offered.Count;
            if (session.Kind == _miniShown && count == _miniOffered) return;
            _miniShown = session.Kind;
            _miniOffered = count;

            view.SetText(MenuLayout.MiniTitle, MiniGameText.Name(session.Kind));
            view.SetText(MenuLayout.MiniCardText, MiniGameText.Card(session.Kind));
            view.SetText(MenuLayout.MiniNote, MiniGameText.Note(session.Kind));
            view.SetActive(MenuLayout.MiniNote, count < 2);
            for (int i = 0; i < MenuLayout.MiniTabs; i++)
            {
                string tab = MenuLayout.MiniTabItems[i];
                bool shown = count > 1 && i < count;
                view.SetActive(tab, shown);
                if (!shown) continue;
                view.SetText(tab, MiniGameText.Name(session.Offered[i].Kind));
                view.SetColor(tab, UiFactory.ToColor(i == session.Picked ? UiColors.Accent : UiColors.Button));
                RectTransform rect = view.Rect(tab);
                rect.anchoredPosition = new Vector2((i - 0.5f * (count - 1)) * (rect.sizeDelta.x + MenuLayout.MiniTabGap), rect.anchoredPosition.y);
            }
        }

        private void ShowMiniPlay(UiView view, MiniGameSession session)
        {
            session.Tell(out MiniGameView shown);
            view.SetText(MenuLayout.MiniHeadline, (ControlScheme.Touch ? shown.Headline : shown.HeadlineKeys ?? shown.Headline) ?? string.Empty);
            view.SetActive(MenuLayout.MiniHintPanel, !string.IsNullOrEmpty(shown.Hint));
            if (!string.IsNullOrEmpty(shown.Hint)) view.SetText(MenuLayout.MiniHint, shown.Hint);
            ShowMiniSide(view, MenuLayout.MiniYou, MiniYouIds, shown.Player);
            ShowMiniSide(view, MenuLayout.MiniOther, MiniOtherIds, shown.Other);

            view.SetActive(MenuLayout.MiniBar, shown.HasBar);
            if (shown.HasBar)
            {
                float bar = Mathf.Clamp01(shown.Bar);
                RectTransform needle = view.Rect(MenuLayout.MiniNeedle), green = view.Rect(MenuLayout.MiniGreen);
                needle.anchorMin = new Vector2(bar, 0f);
                needle.anchorMax = new Vector2(bar, 1f);
                green.anchorMin = new Vector2(Mathf.Clamp01(shown.GreenFrom), 0f);
                green.anchorMax = new Vector2(Mathf.Clamp01(shown.GreenTo), 1f);
            }

            ShowMiniScale(view, shown);

            view.SetActive(MenuLayout.MiniHold, shown.Button != null);
            if (shown.Button == null)
            {
                _miniPressed = false;
                return;
            }
            view.SetText(MenuLayout.MiniHold, shown.Button);
            bool good = shown.HasBar && shown.Bar >= shown.GreenFrom && shown.Bar <= shown.GreenTo && shown.GreenTo > shown.GreenFrom;
            view.SetColor(MenuLayout.MiniHold, UiFactory.ToColor(MiniHoldColour(shown.ButtonLit, good)));
        }

        private static uint MiniHoldColour(MiniGameButton lit, bool good)
        {
            switch (lit)
            {
                case MiniGameButton.Wanted: return UiColors.ButtonSelected;
                case MiniGameButton.Held: return good ? MenuLayout.CurlGreenColour : UiColors.Button;
                case MiniGameButton.Idle: return UiColors.Button;
                default: return good ? MenuLayout.CurlGreenColour : UiColors.ButtonSelected;
            }
        }

        // Over and beside the bar: what its ends are, which way to go, and the row of marks
        private void ShowMiniScale(UiView view, in MiniGameView shown)
        {
            bool there = shown.HasBar && shown.LowLabel != null;
            view.SetActive(MenuLayout.MiniScale, there);
            view.SetActive(MenuLayout.MiniArrowLow, there);
            view.SetActive(MenuLayout.MiniArrowHigh, there);
            if (!there)
            {
                _miniArrow = 0;
                return;
            }
            view.SetText(MenuLayout.MiniLow, shown.LowLabel);
            view.SetText(MenuLayout.MiniHigh, shown.HighLabel ?? string.Empty);
            view.SetColor(MenuLayout.MiniArrowLow, UiFactory.ToColor(shown.Lean < 0 ? MenuLayout.MiniArrowLit : MenuLayout.MiniArrowIdle));
            view.SetColor(MenuLayout.MiniArrowHigh, UiFactory.ToColor(shown.Lean > 0 ? MenuLayout.MiniArrowLit : MenuLayout.MiniArrowIdle));
            for (int i = 0; i < MenuLayout.MiniPips; i++)
            {
                MiniGamePip pip = shown.Pip(i);
                view.SetActive(MiniPipIds[i], pip != MiniGamePip.None);
                if (pip == MiniGamePip.None) continue;
                view.SetColor(MiniPipIds[i], UiFactory.ToColor(MenuLayout.MiniPipColours[(int)pip]));
                float size = i == shown.PipNow ? MenuLayout.MiniPipSwell : 1f;
                RectTransform rect = view.Rect(MiniPipIds[i]);
                if (rect.localScale.x != size) rect.localScale = new Vector3(size, size, 1f);
            }
        }

        private static void ShowMiniSide(UiView view, string side, string[] ids, in MiniGameTally tally)
        {
            view.SetActive(side, tally.Name != null);
            if (tally.Name == null) return;
            view.SetText(ids[0], tally.Name);
            view.SetText(ids[1], tally.Value ?? string.Empty);
            int of = Mathf.Min(tally.Of, MenuLayout.MiniMarks);
            for (int i = 0; i < MenuLayout.MiniMarks; i++)
            {
                bool there = i < of && i < tally.Left;
                view.SetActive(ids[2 + i], there);
                if (!there) continue;
                RectTransform mark = view.Rect(ids[2 + i]);
                mark.anchoredPosition = new Vector2(MenuLayout.MiniMarkX(i, of), mark.anchoredPosition.y);
            }
        }

        #endregion
    }
}
