using UnityEngine;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// RESUME: a rider at speed gets 3, 2, 1 (CountIn) over the stopped slope before the ride goes on. The run stays
    /// GameState.Paused till then, with the HUD and the on-screen controls up so that eyes and thumbs find their
    /// places. The pause key, a page that is left and a browser that lets go of the mouse lead back to the pause page.
    /// </summary>
    public partial class GameFlowUI
    {
        private readonly CountIn _countIn = new CountIn();
        private SnowboardPhysics _countedRider;
        private int _countShown;

        /// <summary>3, 2, 1 is being counted: no page is up, and the ride has not gone on yet.</summary>
        public bool IsCountingIn => _screen == Page.CountIn;

        /// <summary>The paused run goes on: after 3, 2, 1, or at once for a rider who is as good as standing.</summary>
        private void RideOn(GameManager gm)
        {
            if (gm.CurrentState != GameState.Paused || !CountIn.Needed(RiderKmh()))
            {
                gm.ResumeGame();
                return;
            }

            _countIn.Start();
            _countShown = 0;
            Show(Page.CountIn);
            ShowCount();
            if (HUDController.Instance != null) HUDController.Instance.ShowForCountIn(true);

            // Asked for now and not as the ride goes on: a browser gives the mouse away only on a press. Whether it
            // comes at once, during the count or not at all, the count goes on; the next click asks again
            HoldPointer(!ControlScheme.Touch);
        }

        /// <summary>A run that was cut off is taken up in full ride: it stops at once for the same count.</summary>
        private void CountInContinuedRun(GameManager gm)
        {
            if (gm.CurrentState != GameState.Playing || !CountIn.Needed(RiderKmh())) return;
            gm.PauseGame();
            RideOn(gm);
        }

        private void UpdateCountIn(GameManager gm, bool pausePressed, float dt)
        {
            if (pausePressed) StopCountIn();
            else if (_countIn.Step(dt)) gm.ResumeGame();
            else ShowCount();
        }

        private void ShowCount()
        {
            if (_countIn.Shown == _countShown) return;
            _countShown = _countIn.Shown;
            _views[Page.CountIn].SetText(MenuLayout.CountInNumber, _countIn.Word);
            PlayUi(SoundId.UiMove);
        }

        /// <summary>Back to the pause page. The run never went on, so nobody else hears of it.</summary>
        private void StopCountIn()
        {
            if (!IsCountingIn) return;
            HoldPointer(false);
            if (HUDController.Instance != null) HUDController.Instance.ShowForCountIn(false);
            Show(Page.Pause);
            PlayUi(SoundId.UiPause);
        }

        // As the camera does on a change of state, which there is none of here
        private static void HoldPointer(bool hold)
        {
            Cursor.lockState = hold ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !hold;
        }

        private float RiderKmh()
        {
            if (_countedRider == null) _countedRider = FindObjectOfType<SnowboardPhysics>();
            return _countedRider != null ? _countedRider.CurrentSpeedKmh : 0f;
        }
    }
}
