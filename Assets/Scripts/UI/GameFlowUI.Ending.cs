using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The pages of a coffee. The receipt comes up in place of the pause page when a coffee has
    /// just been sold, prints itself line by line and goes on with one CONTINUE: back to the ride,
    /// or, after the coffee that finishes the game, to the credits and then the results. Nothing
    /// on the receipt tells the two apart. Both pages run on unscaled time.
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

        private readonly ReceiptPrinter _printer = new ReceiptPrinter();
        private readonly List<string> _receiptLabels = new List<string>(ReceiptText.MaxLines);
        private readonly List<string> _receiptValues = new List<string>(ReceiptText.MaxLines);
        private float _paperY;
        private float _paperHeight;

        private readonly CreditRoll _roll = new CreditRoll();
        private int _creditLines;
        private float _creditLineHeight;

        private void HandleCoffeeSale(CoffeeSale sale)
        {
            _saleToPrint = sale == CoffeeSale.Sold || sale == CoffeeSale.SoldAndDone;
        }

        /// <summary>The page for a paused run: the receipt of the coffee just sold, or the pause menu.</summary>
        private Page PausedPage()
        {
            if (!_saleToPrint) return Page.Pause;
            _saleToPrint = false;
            return Page.Receipt;
        }

        /// <summary>The first page of a finished run: the credits before the results of a finished game.</summary>
        private static Page EndPage()
        {
            GameManager gm = GameManager.Instance;
            return gm != null && gm.LastEndReason == RunEndReason.Coffee ? Page.Credits : Page.GameOver;
        }

        /// <summary>What these two pages place over their layouts, after they are built or laid out anew.</summary>
        private void PlaceEndingPages()
        {
            RectTransform paper = _views[Page.Receipt].Rect(MenuLayout.ReceiptPaper);
            _paperY = paper.anchoredPosition.y;
            _paperHeight = paper.sizeDelta.y;
            if (_screen == Page.Receipt) CutPaper();

            _creditLineHeight = 0f;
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
            _printer.Start(_receiptLabels.Count + MenuLayout.ReceiptFootLines);
            _views[Page.Receipt].SetText(MenuLayout.ReceiptHead, ReceiptText.Head);
            ShowPrinted();
            CutPaper();
        }

        private void UpdateReceipt(float dt)
        {
            if (_printer.Done) return;

            if (_printer.Step(dt) > 0)
            {
                ShowPrinted();
                PlayUi(_printer.Done ? SoundId.TillRing : SoundId.TillPrint);
            }
            CutPaper();
        }

        /// <summary>The lines on the paper so far.</summary>
        private void ShowPrinted()
        {
            UiView view = _views[Page.Receipt];
            int lines = Mathf.Min(_printer.Printed, _receiptLabels.Count);

            _builder.Length = 0;
            for (int i = 0; i < lines; i++) _builder.Append(i > 0 ? "\n" : string.Empty).Append(_receiptLabels[i]);
            view.SetText(MenuLayout.ReceiptLabels, _builder.ToString());

            _builder.Length = 0;
            for (int i = 0; i < lines; i++) _builder.Append(i > 0 ? "\n" : string.Empty).Append(_receiptValues[i]);
            view.SetText(MenuLayout.ReceiptValues, _builder.ToString());

            _builder.Length = 0;
            if (_printer.Done) _builder.Append('\n', _receiptLabels.Count + MenuLayout.ReceiptFootLines - 1).Append(ReceiptText.Foot);
            view.SetText(MenuLayout.ReceiptFoot, _builder.ToString());
        }

        /// <summary>
        /// The paper is as long as what has come out of the till and stands on its slot, so the first
        /// lines rise as the next ones print.
        /// </summary>
        private void CutPaper()
        {
            UiView view = _views[Page.Receipt];
            RectTransform paper = view.Rect(MenuLayout.ReceiptPaper);
            Text lines = view.Label(MenuLayout.ReceiptLabels);
            if (paper == null || lines == null) return;

            float height = MenuLayout.ReceiptTop + _printer.Feed * lines.fontSize * MenuLayout.LineHeight + MenuLayout.ReceiptBottom;
            height = Mathf.Min(height, _paperHeight);

            Vector2 size = paper.sizeDelta;
            size.y = height;
            paper.sizeDelta = size;

            Vector2 at = paper.anchoredPosition;
            at.y = _paperY - paper.pivot.y * (_paperHeight - height);
            paper.anchoredPosition = at;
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
            else gm.ResumeGame();
        }

        #endregion

        #region Credits

        private void RefreshCredits()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            var credits = new CreditsText(gm.CurrentRun);
            UiView view = _views[Page.Credits];
            view.SetText(MenuLayout.CreditsCentre, credits.Centre);
            view.SetText(MenuLayout.CreditsLabels, credits.Labels);
            view.SetText(MenuLayout.CreditsCounts, credits.Counts);
            view.SetText(MenuLayout.CreditsValues, credits.Values);
            view.SetText(MenuLayout.CreditsSkip, MenuLayout.CreditsSkipLabel);

            _creditLines = credits.Lines;
            _creditLineHeight = 0f;
            _roll.Start(credits.Lines, credits.LastBlock);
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
        }

        /// <summary>SKIP goes to the thank-you at the end, and from there (CONTINUE) on to the results.</summary>
        private void SkipCredits()
        {
            PlayUi(SoundId.UiSelect);
            if (_roll.Done)
            {
                Show(Page.GameOver);
                return;
            }

            _roll.Finish();
            PlaceCredits();
            _views[Page.Credits].SetText(MenuLayout.CreditsSkip, MenuLayout.CreditsDoneLabel);
            _inputLockedUntil = Time.unscaledTime + HurriedInputDelay;
        }

        #endregion
    }
}
