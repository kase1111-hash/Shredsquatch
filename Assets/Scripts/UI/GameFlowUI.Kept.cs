using System;
using System.Collections.Generic;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The run that was cut off, on the title (a CONTINUE row over DROP IN while GameManager.CutOffRun has one),
    /// the results' news of a run that is ridden on, and the pages shown again when the saved progress was
    /// replaced under them.
    /// </summary>
    public partial class GameFlowUI
    {
        private bool _continueShown;    // the CONTINUE row is up, and the title laid out for five rows

        /// <summary>Written down with the run: what the results' page will tell of it that its stats do not.</summary>
        private void HandleRunKept(KeptRun run)
        {
            run.BearsTagged = _runBearsTagged;
            run.MogulsMugged = _runMogulsMugged;
            run.Escapes = _runEscapes;
            run.GiveUps = _runGiveUps;
            run.Achievements = _runAchievements.Count > 0 ? _runAchievements.ToArray() : Array.Empty<string>();
        }

        /// <summary>Ridden on: HandleRunStarted has just forgotten all of it.</summary>
        private void HandleRunContinued(KeptRun run)
        {
            _runBearsTagged = run.BearsTagged;
            _runMogulsMugged = run.MogulsMugged;
            _runEscapes = run.Escapes;
            _runGiveUps = run.GiveUps;
            if (run.Stats != null)
            {
                _runSlaloms = run.Stats.Slaloms;
                _runCleanSlaloms = run.Stats.CleanSlaloms;
            }
            _runAchievements.Clear();
            if (run.Achievements != null) _runAchievements.AddRange(run.Achievements);
        }

        /// <summary>
        /// The saved progress is another one now. The title says so at once, with the cursor on the row it was on;
        /// so do the pages off it that show what is unlocked or worn. Any other page is left alone, as a finger can
        /// be on one of its sliders: the title is written afresh whenever it comes up.
        /// </summary>
        private void HandleProgressReplaced()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null) _difficulty = Difficulties.ResolveListed((int)_difficulty, gm.Progress);
            if (gm != null && !GameModes.IsListed(_mode, gm.Progress)) _mode = GameMode.Standard;
            if (_screen == Page.Title) ShowTitleAgain();
            else if (_screen == Page.Settings) RefreshSettings();
            else if (IsGearPage(_screen) && _screen != Page.Tint && _screen != Page.Picture) RefreshGearPage();
        }

        private void ShowTitleAgain()
        {
            string at = CurrentItem();
            PlaceEncore();
            PlaceContinueRow();
            int index = _items[Page.Title].IndexOf(at);
            // Only CONTINUE can have gone from under the cursor, and DROP IN is what is left of it
            _selected = index >= 0 ? index : _items[Page.Title].IndexOf(MenuLayout.TitlePlay);
            RefreshTitle();
            RefreshSelection();
        }

        /// <summary>
        /// The CONTINUE row as things stand, in the order of the rows too, so call it before the cursor is put on
        /// one of them. The page is laid out again only when the row comes or goes.
        /// </summary>
        private void PlaceContinueRow()
        {
            GameManager gm = GameManager.Instance;
            KeptRun run = gm != null ? gm.CutOffRun : null;
            UiView view = _views[Page.Title];
            if (run != null) view.SetText(MenuLayout.TitleContinue, CutOffText.Row(run));

            bool show = run != null;
            if (show == _continueShown) return;
            _continueShown = show;

            List<string> items = _items[Page.Title];
            if (show) items.Insert(0, MenuLayout.TitleContinue);
            else items.Remove(MenuLayout.TitleContinue);
            view.SetActive(MenuLayout.TitleContinue, show);
            UiFactory.Relayout(view, PageLayout(Page.Title, _format, _phone));
        }

        /// <summary>
        /// What the line under the title's rows says about the cut-off run: on its row, and on DROP IN, which counts
        /// it first. Null anywhere else, and for a locked mode, which DROP IN does not start.
        /// </summary>
        private string CutOffHint(GameManager gm, bool unlocked)
        {
            if (!_continueShown) return null;
            string row = CurrentItem();
            if (row == MenuLayout.TitleContinue) return CutOffText.RowHint(gm.CutOffRun, gm.Progress);
            return row == MenuLayout.TitlePlay && unlocked ? CutOffText.DropInHint : null;
        }

        /// <summary>CONTINUE, in the run's own mode and difficulty whatever the rows under it say.</summary>
        private void ContinueCutOffRun(GameManager gm)
        {
            if (gm.ContinueRun())
            {
                CountInContinuedRun(gm);
                return;
            }

            // Nothing to ride on after all: the row goes
            PlayUi(SoundId.UiBack);
            if (_screen == Page.Title) ShowTitleAgain();
        }
    }
}
