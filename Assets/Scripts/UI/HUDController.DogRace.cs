using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The HUD in a dogsled race. With nothing on the rider's heels the chase panel at the top is the race's: the place,
    /// the lap, its clock and how much of it is ridden. Under the distance stand the lap to beat and the nearest rival, and
    /// in the score's place the last lap and how the last split was against the best. DogRaceDirector says how things are.
    /// </summary>
    public partial class HUDController
    {
        private bool _inRace;
        private readonly DogRacePassing _passing = new DogRacePassing();
        private DogRaceState _raceShown;
        private string _raceCount;              // READY or SET, while it is counted
        private int _racePlace, _raceLap, _raceSecond, _raceShare, _raceRival, _raceGap;
        private float _raceRivalIn;
        private int _raceRecord;                // the quickest lap of the difficulty (hundredths), this run's own among them

        private const float RaceRivalSeconds = 0.25f;
        private const float RaceShareSteps = 200f;

        private void HearDogRace(bool on)
        {
            DogRaceEvents.OnNews -= HandleDogRaceNews;
            DogRaceEvents.OnPassed -= HandleDogRacePassed;
            if (!on) return;
            DogRaceEvents.OnNews += HandleDogRaceNews;
            DogRaceEvents.OnPassed += HandleDogRacePassed;
        }

        /// <summary>A run begins, in this mode or another: the race's places are the race's, or go back to whose they were.</summary>
        private void StartDogRace(GameManager gm, GameMode mode, Difficulty difficulty)
        {
            bool was = _inRace;
            _inRace = mode == GameMode.DogSled;
            _raceShown = DogRaceState.Off;
            _raceCount = null;
            _raceSecond = _raceShare = _raceGap = -1;
            _racePlace = _raceLap = 0;
            _raceRival = -1;
            _passing.Reset();
            if (!_inRace && !was) return;

            _view.SetActive(HudLayout.ChaseRun, !_inRace);
            _view.SetActive(HudLayout.LastIcon, !_inRace);
            _view.SetTextColor(HudLayout.ScoreLabel, DimColor);
            _view.SetTextColor(HudLayout.LastLabel, DimColor);
            SetScale(_lastTrickRect, 1f);
            if (!_inRace)
            {
                _view.SetText(HudLayout.ScoreLabel, HudLayout.ScoreCaption);
                _view.SetText(HudLayout.LastLabel, HudLayout.LastTrickCaption);
                return;
            }

            _raceRecord = gm != null ? gm.Progress.BestDogLapOn(difficulty) : 0;
            _view.SetText(HudLayout.Best, DogRaceText.Best(_raceRecord));
            _view.SetText(HudLayout.ScoreLabel, DogRaceText.LastLap);
            _view.SetText(HudLayout.Score, DogRaceText.NoTime);
            _view.SetText(HudLayout.LastLabel, DogRaceText.Split);
            _view.SetText(HudLayout.LastTrick, HudLayout.NoTrick);
            _view.SetTextColor(HudLayout.LastTrick, DimColor);
        }

        // A relayout shows and hides nothing of the race's, but the chase's marks come back with the panel's own places
        private void KeepRacePlaces()
        {
            if (!_inRace) return;
            _view.SetActive(HudLayout.ChaseRun, false);
            _view.SetActive(HudLayout.LastIcon, false);
        }

        private void UpdateDogRace(GameManager gm, float dt)
        {
            if (!_inRace) return;
            DogRaceDirector race = DogRaceDirector.Instance;
            DogRaceState state = race != null ? race.State : DogRaceState.Off;
            if (state != _raceShown) ShowRaceState(state);

            switch (state)
            {
                case DogRaceState.GettingReady:
                    ShowRaceShare(race.ReadyShare, AccentColor);
                    break;

                case DogRaceState.Counting:
                    string word = DogRaceText.Count(race.CountLeft);
                    if (word == _raceCount) break;
                    _raceCount = word;
                    Announce(word, DogRaceText.StartLine, DogRaceText.BeatSeconds, word == DogRaceText.Ready ? WarningColor : AccentColor);
                    break;

                case DogRaceState.Racing:
                    UpdateRaceStanding(race, dt);
                    break;
            }
        }

        private void ShowRaceState(DogRaceState state)
        {
            DogRaceState before = _raceShown;
            _raceShown = state;
            _raceCount = null;
            _view.SetActive(HudLayout.ChasePanel, state != DogRaceState.Off);
            _view.SetColor(HudLayout.ChasePanel, UiFactory.ToColor(UiColors.Panel));
            _view.SetTextColor(HudLayout.ChaseLabel, WhiteColor);
            _raceSecond = _raceShare = -1;
            _racePlace = 0;

            switch (state)
            {
                case DogRaceState.GettingReady:
                    _view.SetText(HudLayout.ChaseLabel, DogRaceText.Harnessing);
                    _view.SetText(HudLayout.ChaseDistance, string.Empty);
                    AnnounceAs(AnnounceSource.Course, DogRaceText.StartTitle, DogRaceText.StartLine, DogRaceText.StartSeconds, WhiteColor);
                    break;

                case DogRaceState.Counting:
                    _view.SetText(HudLayout.ChaseLabel, DogRaceText.StartTitle);
                    _view.SetText(HudLayout.ChaseDistance, UiText.Clock(0f));
                    ShowRaceShare(0f, IceColor);
                    break;

                case DogRaceState.Racing:
                    // Not for a race that was cut off and goes on in the middle of a lap
                    if (before == DogRaceState.Counting) Announce(DogRaceText.Go, null, DogRaceText.GoSeconds, SafeColor);
                    _raceRivalIn = 0f;
                    ShowLapsBefore(DogRaceDirector.Instance.Clock);
                    break;
            }
        }

        // The laps a race that goes on had already: the last one's time, and the quickest is the one to beat
        private void ShowLapsBefore(DogRaceClock clock)
        {
            if (clock.LastLap > 0) _view.SetText(HudLayout.Score, DogRaceText.Time(clock.LastLap));
            int best = _gameManager != null ? _gameManager.CurrentRun.BestDogLap : 0;
            if (best <= 0 || (_raceRecord > 0 && best >= _raceRecord)) return;
            _raceRecord = best;
            _view.SetText(HudLayout.Best, DogRaceText.Best(best));
            _view.SetTextColor(HudLayout.Best, RewardColor);
        }

        private void UpdateRaceStanding(DogRaceDirector race, float dt)
        {
            DogRaceClock clock = race.Clock;
            if (race.Place != _racePlace || clock.Lap != _raceLap)
            {
                _racePlace = race.Place;
                _raceLap = clock.Lap;
                _view.SetText(HudLayout.ChaseLabel, DogRaceText.Standing(_racePlace) + "   " + DogRaceText.Lap(_raceLap));
                _view.SetTextColor(HudLayout.ChaseLabel, _racePlace == 1 ? RewardColor : WhiteColor);
            }

            int second = (int)clock.LapSeconds;
            if (second != _raceSecond)
            {
                _raceSecond = second;
                _view.SetText(HudLayout.ChaseDistance, UiText.Clock(second));
            }
            ShowRaceShare((float)clock.Share, IceColor);

            // The nearest rival, a few times a second so that it can be read
            _raceRivalIn -= dt;
            if (_raceRivalIn > 0f) return;
            _raceRivalIn = RaceRivalSeconds;
            int rival = DogRaceText.Nearest(race.RiderZ, race.Rivals);
            int gap = DogRaceText.Gap(race.Rivals[rival].Z - race.RiderZ);
            if (rival == _raceRival && gap == _raceGap) return;
            _raceRival = rival;
            _raceGap = gap;
            _view.SetText(HudLayout.ModeLabel, DogRaceText.Rival(rival, gap));
            _view.SetTextColor(HudLayout.ModeLabel, gap > 0 ? WarningColor : SafeColor);
        }

        private void ShowRaceShare(float share, Color color)
        {
            int step = Mathf.RoundToInt(Mathf.Clamp01(share) * RaceShareSteps);
            if (step == _raceShare) return;
            _raceShare = step;
            _view.SetFill(HudLayout.ChaseBar, step / RaceShareSteps);
            _view.SetFillColor(HudLayout.ChaseBar, color);
        }

        /// <summary>A split or a lap: its banner, and the numbers that stay.</summary>
        private void HandleDogRaceNews(DogRaceNews news)
        {
            if (_view == null || !_inRace || _gameManager == null || _gameManager.CurrentState != GameState.Playing) return;
            string line = DogRaceText.Line(in news);
            if (line.Length == 0) return;

            if (news.Compared)
            {
                _view.SetText(HudLayout.LastTrick, DogRaceText.Behind(news.Behind));
                _view.SetTextColor(HudLayout.LastTrick, news.Behind <= 0 ? SafeColor : WarningColor);
            }

            if (news.Moment == DogRaceMoment.Split)
            {
                AnnounceAs(AnnounceSource.Course, DogRaceText.Title(in news), line, DogRaceText.SplitSeconds,
                    !news.Compared ? WhiteColor : news.Behind <= 0 ? SafeColor : WarningColor);
                return;
            }

            bool record = _raceRecord > 0 && news.Hundredths < _raceRecord;
            if (record || _raceRecord == 0)
            {
                _raceRecord = news.Hundredths;
                _view.SetText(HudLayout.Best, DogRaceText.Best(_raceRecord));
                _view.SetTextColor(HudLayout.Best, RewardColor);
            }
            _view.SetText(HudLayout.Score, DogRaceText.Time(news.Hundredths));
            AnnounceAs(AnnounceSource.Course, DogRaceText.Title(in news, record), line, DogRaceText.LapSeconds,
                record || news.Best ? RewardColor : WhiteColor);
        }

        private void HandleDogRacePassed(int rival, bool byRider)
        {
            if (!_inRace || _gameManager == null || _gameManager.CurrentState != GameState.Playing || !_passing.Tell(rival, Time.time)) return;
            _rideNote.Add(DogRaceText.Passed(rival, byRider), byRider ? UiColors.Gold : UiColors.Ice);
        }
    }
}
