using UnityEngine;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>The settings' second page, DISPLAY: the view, how much the camera moves, the frame rate limit, smooth edges,
    /// the FPS counter, the weather and the fog.</summary>
    public partial class GameFlowUI
    {
        private void RefreshDisplay()
        {
            // At the title it says what the next run would start with
            if (_settingsReturn == Page.Title) ReadyView();

            UiView view = _views[Page.Display];
            view.SetText(MenuLayout.DispView + MenuLayout.ValueSuffix, DisplayText.View(GameSettings.ThirdPerson));
            view.SetText(MenuLayout.DispMotion + MenuLayout.ValueSuffix, DisplayText.Motion(GameSettings.CalmCamera));
            view.SetText(MenuLayout.DispLimit + MenuLayout.ValueSuffix, DisplayText.Limit(GameSettings.FrameRateLimit));
            view.SetText(MenuLayout.DispEdges + MenuLayout.ValueSuffix, DisplayText.OnOff(GameSettings.SmoothEdges));
            view.SetText(MenuLayout.DispFps + MenuLayout.ValueSuffix, DisplayText.Counter(GameSettings.ShowFps));
            view.SetText(MenuLayout.DispWeather + MenuLayout.ValueSuffix, DisplayText.Weather(GameSettings.Weather));
            view.SetText(MenuLayout.DispFog + MenuLayout.ValueSuffix, DisplayText.Fog(GameSettings.Fog));
            RefreshDisplayHint();
        }

        /// <summary>Under the rows: what the row under the cursor does, and what this screen can show of it.</summary>
        private void RefreshDisplayHint()
        {
            string hint = string.Empty;
            switch (CurrentItem())
            {
                case MenuLayout.DispView:
                    hint = DisplayText.ViewHint(ControlScheme.Touch);
                    break;
                case MenuLayout.DispMotion:
                    hint = DisplayText.MotionHint(GameSettings.CalmCamera);
                    break;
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
                case MenuLayout.DispWeather:
                    GameManager gm = GameManager.Instance;
                    hint = DisplayText.WeatherHint(GameSettings.Weather,
                        gm != null && gm.CurrentState != GameState.MainMenu && gm.CurrentMode == GameMode.Storm);
                    break;
                case MenuLayout.DispFog:
                    hint = DisplayText.FogHint;
                    break;
            }
            _views[Page.Display].SetText(MenuLayout.DispHint, hint);
        }

        /// <summary>Step a row of the display page: the limit, the weather and the fog go round theirs, the others are on or off.</summary>
        private void AdjustDisplay(string id, int direction)
        {
            if (id == MenuLayout.DispView)
            {
                GameSettings.ThirdPerson = !GameSettings.ThirdPerson;
            }
            else if (id == MenuLayout.DispMotion)
            {
                GameSettings.CalmCamera = !GameSettings.CalmCamera;
            }
            else if (id == MenuLayout.DispLimit)
            {
                GameSettings.FrameRateLimit = FrameRateRules.Next(GameSettings.FrameRateLimit, direction);
            }
            else if (id == MenuLayout.DispEdges)
            {
                GameSettings.SmoothEdges = !GameSettings.SmoothEdges;
            }
            else if (id == MenuLayout.DispWeather)
            {
                GameSettings.Weather = WeatherChoices.Next(GameSettings.Weather, direction);
            }
            else if (id == MenuLayout.DispFog)
            {
                GameSettings.Fog = WeatherChoices.Next(GameSettings.Fog, direction);
            }
            else
            {
                GameSettings.ShowFps = !GameSettings.ShowFps;
            }
            AfterSettingChanged();
        }

        // Set for the run ridden now, so that turning the phone in the middle of it changes nothing
        private int _viewReadyFor = -1;

        /// <summary>
        /// An upright phone shows little of the slope through the rider's own eyes, so a run on it starts behind the
        /// rider, until the player has picked a view. Called as a run starts, before the camera is set down for it.
        /// </summary>
        private void ReadyView()
        {
            GameSettings.DefaultThirdPerson = ControlScheme.Touch && Screen.height > Screen.width;
        }

        private void ReadyViewForRun()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing || gm.RunNumber == _viewReadyFor) return;
            _viewReadyFor = gm.RunNumber;
            ReadyView();
        }

        /// <summary>Back to the settings page, with the cursor on its DISPLAY button.</summary>
        private void LeaveDisplay()
        {
            PlayUi(SoundId.UiBack);
            Show(Page.Settings, MenuLayout.SetDisplay);
        }
    }
}
