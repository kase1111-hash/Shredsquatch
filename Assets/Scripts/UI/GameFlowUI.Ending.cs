using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The pages of a coffee. The receipt comes up in place of the pause page when a coffee has
    /// just been sold, prints itself line by line, slides back to its head if it is longer than the
    /// screen (then the keys, the stick, the wheel or a finger move it) and goes on with one
    /// CONTINUE: back to the ride, or, after the coffee that finishes the game, to the credits and
    /// then the results. Nothing on the receipt tells the two apart. Both pages run on unscaled time.
    /// </summary>
    public partial class GameFlowUI
    {
        // The rider arrives holding a direction or the jump, and may be tapping either
        private const float ReceiptInputDelay = 0.6f;

        // After the press that hurried a page to its end, so a double tap does not also leave it
        private const float HurriedInputDelay = 0.35f;

        // Longer than this in one frame is a hitch, not time to roll by
        private const float MaxRollStep = 0.1f;

        // A coffee was sold and its receipt has not been put up yet
        private bool _saleToPrint;

        // Canvas units a notch of the mouse wheel moves a long receipt. Some platforms call a
        // notch 1 and others 120, so a bigger number is counted in the latter
        private const float SlipPerNotch = 110f;
        private const float WheelNotch = 120f;

        private readonly ReceiptPrinter _printer = new ReceiptPrinter();
        private readonly ReceiptSlide _slide = new ReceiptSlide();
        private readonly List<string> _receiptLabels = new List<string>(ReceiptText.FixedLines);
        private readonly List<string> _receiptValues = new List<string>(ReceiptText.FixedLines);
        private readonly List<string> _countLabels = new List<string>(40);
        private readonly List<string> _countValues = new List<string>(40);
        private float _slipHeadroom;
        private bool _slipHeldSinceRide;    // a direction still held from the ride does not move the slip
        private bool _slipFingerSinceRide;  // ...nor does a finger still down from it
        private bool _slipPressed;
        private bool _slipDragged;
        private float _slipDragY;

        // A press has to move this far (canvas units) to pull the slip: a tap or a resting thumb does not
        private const float SlipDragStart = 14f;

        private readonly CreditRoll _roll = new CreditRoll();
        private int _creditLines;
        private float _creditLineHeight;

        private void HandleCoffeeSale(CoffeeSale sale)
        {
            _saleToPrint = sale == CoffeeSale.Sold || sale == CoffeeSale.SoldAndDone;
        }

        /// <summary>
        /// The page for a paused run: the curling or the mini game it stopped for, the receipt of the coffee just sold, the bike
        /// shop, the sled camp's card, or the pause menu.
        /// </summary>
        private Page PausedPage()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.AtCurling) return Page.Curling;
            if (gm != null && gm.AtGame != MiniGameKind.None) return Page.MiniGame;

            bool sold = _saleToPrint, shop = _shopToOpen, camp = _campToOpen;
            _saleToPrint = false;
            _shopToOpen = false;
            _campToOpen = false;
            return sold ? Page.Receipt : shop ? Page.Shop : camp ? Page.SledCamp : Page.Pause;
        }

        /// <summary>The first page of a finished run: the credits before the results of a finished game, unless they and the film have been.</summary>
        private static Page EndPage()
        {
            GameManager gm = GameManager.Instance;
            return gm != null && gm.LastEndReason == RunEndReason.Coffee && !gm.FilmSeen ? Page.Credits : Page.GameOver;
        }

        /// <summary>What these two pages place over their layouts, after they are built or laid out anew.</summary>
        private void PlaceEndingPages()
        {
            // What of a long receipt is past the window's ends is not drawn. The paper is held at its
            // foot only, so its size is its own length and not the window's less the layout's headroom
            UiView receipt = _views[Page.Receipt];
            RectTransform window = receipt.Rect(MenuLayout.ReceiptWindow);
            if (window.GetComponent<RectMask2D>() == null) window.gameObject.AddComponent<RectMask2D>();
            RectTransform paper = receipt.Rect(MenuLayout.ReceiptPaper);
            _slipHeadroom = -paper.sizeDelta.y;
            paper.anchorMax = new Vector2(paper.anchorMax.x, 0f);
            CutPaper();

            _creditLineHeight = 0f;
            LayOutCast();
            if (_screen == Page.Credits) PlaceCredits();
        }

        private void UpdateEndingPages(float dt)
        {
            if (_screen == Page.Receipt) UpdateReceipt(dt);
            else if (_screen == Page.Credits) UpdateCredits(dt);
        }

        #region Receipt

        private void RefreshReceipt()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            ReceiptText.Build(gm.CurrentRun, _receiptLabels, _receiptValues);
            ReceiptText.BuildCounts(gm.CurrentRun, _countLabels, _countValues, gm.CurrentDifficulty);
            _printer.Start(ReceiptText.Lines(_countLabels.Count) + MenuLayout.ReceiptFootLines);
            _slide.Start();
            _slipHeldSinceRide = true;
            _slipFingerSinceRide = true;
            _slipPressed = false;
            _views[Page.Receipt].SetText(MenuLayout.ReceiptHead, ReceiptText.Head);
            ShowPrinted();
            CutPaper();
        }

        private void UpdateReceipt(float dt)
        {
            if (!_printer.Done && _printer.Step(dt) > 0)
            {
                ShowPrinted();
                PlayUi(_printer.Done ? SoundId.TillRing : SoundId.TillPrint);
            }

            UiView view = _views[Page.Receipt];
            RectTransform window = view.Rect(MenuLayout.ReceiptWindow);
            float tooLong = window != null ? PaperLength(view) + _slipHeadroom - window.rect.height : 0f;
            _slide.Step(dt, tooLong, _printer.Done, SlipHeld(), SlipMoved());
            CutPaper();
        }

        /// <summary>The lines on the paper so far.</summary>
        private void ShowPrinted()
        {
            UiView view = _views[Page.Receipt];
            int printed = _printer.Printed;
            int counts = _countLabels.Count;
            int rows = ReceiptText.RowsPrinted(printed, counts);

            ReceiptText.Write(_builder, _receiptLabels, printed);
            view.SetText(MenuLayout.ReceiptLabels, _builder.ToString());
            ReceiptText.Write(_builder, _receiptValues, printed);
            view.SetText(MenuLayout.ReceiptValues, _builder.ToString());

            ReceiptText.WriteColumn(_builder, _countLabels, 0, rows);
            view.SetText(MenuLayout.ReceiptLeftLabels, _builder.ToString());
            ReceiptText.WriteColumn(_builder, _countValues, 0, rows);
            view.SetText(MenuLayout.ReceiptLeftValues, _builder.ToString());
            ReceiptText.WriteColumn(_builder, _countLabels, 1, rows);
            view.SetText(MenuLayout.ReceiptRightLabels, _builder.ToString());
            ReceiptText.WriteColumn(_builder, _countValues, 1, rows);
            view.SetText(MenuLayout.ReceiptRightValues, _builder.ToString());

            _builder.Length = 0;
            if (_printer.Done) _builder.Append('\n', ReceiptText.Lines(counts) + MenuLayout.ReceiptFootLines - 1).Append(ReceiptText.Foot);
            view.SetText(MenuLayout.ReceiptFoot, _builder.ToString());
        }

        /// <summary>How long the paper is by now (canvas units).</summary>
        private float PaperLength(UiView view)
        {
            Text lines = view.Label(MenuLayout.ReceiptLabels);
            float line = lines != null ? lines.fontSize * MenuLayout.LineHeight : 0f;
            return MenuLayout.ReceiptTop + _printer.Feed * line + MenuLayout.ReceiptBottom;
        }

        /// <summary>
        /// The paper is as long as what has come out of the till and stands on its slot, so the first
        /// lines rise as the next ones print; once it is printed it can be pulled down past the slot.
        /// </summary>
        private void CutPaper()
        {
            UiView view = _views[Page.Receipt];
            RectTransform paper = view.Rect(MenuLayout.ReceiptPaper);
            if (paper == null) return;

            paper.sizeDelta = new Vector2(paper.sizeDelta.x, PaperLength(view));
            paper.anchoredPosition = new Vector2(paper.anchoredPosition.x, -_slide.Down);
        }

        /// <summary>
        /// +1 while up is held on the keys, the pad or the stick, -1 for down. The rider arrives
        /// steering, tucking or braking: what has been held since then does nothing until let go.
        /// </summary>
        private float SlipHeld()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            bool up = (keyboard != null && (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed))
                || (gamepad != null && (gamepad.dpad.up.isPressed || gamepad.leftStick.up.isPressed));
            bool down = (keyboard != null && (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed))
                || (gamepad != null && (gamepad.dpad.down.isPressed || gamepad.leftStick.down.isPressed));
            if (!up && !down) _slipHeldSinceRide = false;
            return _slipHeldSinceRide || up == down ? 0f : up ? 1f : -1f;
        }

        /// <summary>
        /// How far a finger, or the mouse with its button held, dragged the slip down this frame, in
        /// canvas units, and the wheel: turned up, it shows what is higher on the slip.
        /// </summary>
        private float SlipMoved()
        {
            float moved = 0f;
            Pointer pointer = Pointer.current;
            bool pressed = pointer != null && pointer.press.isPressed;
            if (!pressed) _slipFingerSinceRide = false;
            if (pressed && !_slipFingerSinceRide)
            {
                float y = pointer.position.ReadValue().y;
                float scale = _canvas != null && _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
                if (!_slipPressed)
                {
                    _slipDragY = y;
                    _slipDragged = false;
                }
                float down = (_slipDragY - y) / scale;
                if (_slipDragged || Mathf.Abs(down) >= SlipDragStart)
                {
                    _slipDragged = true;
                    _slipDragY = y;
                    moved += down;
                }
            }
            _slipPressed = pressed;

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) >= WheelNotch * 0.1f) wheel /= WheelNotch;
                moved += Mathf.Clamp(wheel, -1f, 1f) * SlipPerNotch;
            }
            return moved;
        }

        /// <summary>CONTINUE, Esc or (B): the rest of the receipt first, if it is still printing; then on.</summary>
        private void ContinueFromReceipt(GameManager gm)
        {
            if (!_printer.Done)
            {
                _printer.Finish();
                ShowPrinted();
                CutPaper();
                _inputLockedUntil = Time.unscaledTime + HurriedInputDelay;
                PlayUi(SoundId.TillRing);
                return;
            }

            PlayUi(SoundId.UiPause);
            if (gm.LastSale == CoffeeSale.SoldAndDone) gm.EndRun(RunEndReason.Coffee);
            else RideOn(gm);     // the mat is ridden over at any speed
        }

        #endregion

        #region Credits

        private void RefreshCredits()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            var credits = new CreditsText(gm.CurrentRun, gm.CurrentDifficulty);
            UiView view = _views[Page.Credits];
            view.SetText(MenuLayout.CreditsCentre, credits.Centre);
            view.SetText(MenuLayout.CreditsLabels, credits.Labels);
            view.SetText(MenuLayout.CreditsCounts, credits.Counts);
            view.SetText(MenuLayout.CreditsValues, credits.Values);
            view.SetText(MenuLayout.CreditsSkip, MenuLayout.CreditsSkipLabel);

            _creditLines = credits.Lines;
            _creditLineHeight = 0f;
            _roll.Start(credits.Lines, credits.LastBlock);
            OpenCast(credits.CastLine);
            PlaceCredits();
        }

        private void UpdateCredits(float dt)
        {
            if (!_roll.Done)
            {
                _roll.Step(Mathf.Min(dt, MaxRollStep), HoldingOn());
                if (_roll.Done) _views[Page.Credits].SetText(MenuLayout.CreditsSkip, MenuLayout.CreditsDoneLabel);
            }

            // At rest too: the screen can still change shape under the last page
            PlaceCredits();
        }

        /// <summary>Down on the keys or the stick, or a finger or the mouse button held on the page: roll faster.</summary>
        private static bool HoldingOn()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)) return true;
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && (gamepad.dpad.down.isPressed || gamepad.leftStick.down.isPressed)) return true;
            Pointer pointer = Pointer.current;
            return pointer != null && pointer.press.isPressed;
        }

        /// <summary>
        /// The page where the roll has got to: its line now in the middle of the roll's own part of
        /// the screen, whatever its height and the text's size.
        /// </summary>
        private void PlaceCredits()
        {
            UiView view = _views[Page.Credits];
            RectTransform page = view.Rect(MenuLayout.CreditsPage);
            RectTransform roll = view.Rect(MenuLayout.CreditsRoll);
            Text labels = view.Label(MenuLayout.CreditsLabels);
            if (page == null || roll == null || labels == null) return;

            // As tall as the font really draws it, measured once per text and layout
            if (_creditLineHeight <= 0f)
            {
                float drawn = _creditLines > 0 ? labels.preferredHeight / _creditLines : 0f;
                float expected = labels.fontSize * MenuLayout.LineHeight;
                _creditLineHeight = drawn > expected * 0.8f && drawn < expected * 1.25f ? drawn : expected;
            }

            Vector2 at = page.anchoredPosition;
            at.y = (float)(_roll.Line * _creditLineHeight) - roll.rect.height * 0.5f;
            page.anchoredPosition = at;
            UpdateCast(roll.rect.height * 0.5f / _creditLineHeight);
        }

        /// <summary>SKIP goes to the thank-you at the end, and from there (CONTINUE) on to what follows the credits.</summary>
        private void SkipCredits()
        {
            PlayUi(SoundId.UiSelect);
            if (_roll.Done)
            {
                AfterCredits(GameManager.Instance);
                return;
            }

            _roll.Finish();
            PlaceCredits();
            _views[Page.Credits].SetText(MenuLayout.CreditsSkip, MenuLayout.CreditsDoneLabel);
            _inputLockedUntil = Time.unscaledTime + HurriedInputDelay;
        }

        /// <summary>
        /// The one way out of the credits, whether they were read to their end, skipped or left with Back: the
        /// film of a run it is the thank-you for, and otherwise the results.
        /// </summary>
        private void AfterCredits(GameManager gm)
        {
            bool film = gm != null && SasquatchFilmGate.Wanted(gm.CurrentDifficulty, gm.LastEndReason == RunEndReason.Coffee);
            if (film && OpenFilm(gm)) return;
            Show(Page.GameOver);
        }

        #endregion
    }
}
