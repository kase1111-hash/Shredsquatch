using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// Dogsled racing on the menus: the card that comes up in place of the pause page when the rider has stopped at the
    /// sled camp (GameManager.VisitSledCamp), and what the title and the results say of a race.
    /// </summary>
    public partial class GameFlowUI
    {
        // The camp has asked and its card has not been put up yet
        private bool _campToOpen;

        private void HandleSledCamp()
        {
            _campToOpen = true;
        }

        #region The card at the camp

        private void RefreshSledCamp()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            _views[Page.SledCamp].SetText(MenuLayout.CampBest, DogRaceText.AskBest(gm.Progress.BestDogLapOn(gm.CurrentDifficulty), gm.CurrentDifficulty));
            PrepareRace();
        }

        /// <summary>One of the card's two buttons. False for a row that is not on it.</summary>
        private bool ActivateSledCamp(GameManager gm, string id)
        {
            switch (id)
            {
                case MenuLayout.CampRace:
                    PlayUi(SoundId.UiSelect);
                    if (!gm.TakeDogsled()) RideOn(gm);
                    return true;
                case MenuLayout.CampRideOn:
                    LeaveSledCamp(gm);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>RIDE ON, Esc or (B).</summary>
        private void LeaveSledCamp(GameManager gm)
        {
            PlayUi(SoundId.UiPause);
            RideOn(gm);
        }

        #endregion

        /// <summary>A race may be next: its way down can be worked out while the player is still looking at the page.</summary>
        private static void PrepareRace()
        {
            if (DogRaceDirector.Instance != null) DogRaceDirector.Instance.PrepareAhead();
        }

        /// <summary>The title's board with the race picked: the quickest lap of every difficulty that has one.</summary>
        private void RefreshLaps(UiView view, PlayerProgress progress)
        {
            view.SetText(MenuLayout.TitleBoardTitle, DogRaceText.LapsTitle);
            view.SetText(MenuLayout.TitleBoardRuns, DogRaceText.LapTimes(progress));
            view.SetText(MenuLayout.TitleBoardModes, DogRaceText.LapNames(progress));
        }
    }
}
