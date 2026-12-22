using UnityEngine;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>The settings' second page, DISPLAY: the frame rate limit, smooth edges and the FPS counter.</summary>
    public partial class GameFlowUI
    {
        private void RefreshDisplay()
        {
            UiView view = _views[Page.Display];
            view.SetText(MenuLayout.DispLimit + MenuLayout.ValueSuffix, DisplayText.Limit(GameSettings.FrameRateLimit));
            view.SetText(MenuLayout.DispEdges + MenuLayout.ValueSuffix, DisplayText.OnOff(GameSettings.SmoothEdges));
            view.SetText(MenuLayout.DispFps + MenuLayout.ValueSuffix, DisplayText.Counter(GameSettings.ShowFps));
            RefreshDisplayHint();
        }

        /// <summary>Under the rows: what the row under the cursor does, and what this screen can show of it.</summary>
        private void RefreshDisplayHint()
        {
            string hint = string.Empty;
            switch (CurrentItem())
            {
                case MenuLayout.DispLimit:
                    hint = DisplayText.LimitHint(GameSettings.FrameRateLimit, FrameRateLimiter.ScreenRate,
                        Application.platform == RuntimePlatform.WebGLPlayer);
                    break;
                case MenuLayout.DispEdges:
                    hint = DisplayText.EdgesHint(GameSettings.SmoothEdges);
                    break;
                case MenuLayout.DispFps:
                    hint = DisplayText.CounterHint;
                    break;
            }
            _views[Page.Display].SetText(MenuLayout.DispHint, hint);
        }

        /// <summary>Step a row of the display page: the limit goes round its three, the others are on or off.</summary>
        private void AdjustDisplay(string id, int direction)
        {
            if (id == MenuLayout.DispLimit)
            {
                GameSettings.FrameRateLimit = FrameRateRules.Next(GameSettings.FrameRateLimit, direction);
            }
            else if (id == MenuLayout.DispEdges)
            {
                GameSettings.SmoothEdges = !GameSettings.SmoothEdges;
            }
            else
            {
                GameSettings.ShowFps = !GameSettings.ShowFps;
            }
            AfterSettingChanged();
        }

        /// <summary>Back to the settings page, with the cursor on its DISPLAY button.</summary>
        private void LeaveDisplay()
        {
            PlayUi(SoundId.UiBack);
            Show(Page.Settings, MenuLayout.SetDisplay);
        }
    }
}
