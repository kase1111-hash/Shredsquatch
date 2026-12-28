using UnityEngine;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Modes;

namespace Shredsquatch.Audio
{
    // A dogsled race, heard through its events: a beep for each word of the count, a horn and an eager team at MUSH!, a flag's
    // tick at every split, bells for a lap and a fanfare over them for the quickest one yet, and the rivals going by.
    public partial class GameAudioDirector
    {
        private readonly DogRacePassing _racePassing = new DogRacePassing();
        private string _raceBeat;       // the word of the count last beeped for

        private void HearDogRace(bool on)
        {
            DogRaceEvents.OnState -= HandleRaceState;
            DogRaceEvents.OnNews -= HandleRaceNews;
            DogRaceEvents.OnPassed -= HandleRacePassed;
            if (!on) return;
            DogRaceEvents.OnState += HandleRaceState;
            DogRaceEvents.OnNews += HandleRaceNews;
            DogRaceEvents.OnPassed += HandleRacePassed;
        }

        private void HandleRaceState(DogRaceState state)
        {
            bool counted = _raceBeat != null;
            _raceBeat = null;
            if (!IsRiding() || _falling) return;

            if (state == DogRaceState.GettingReady)
            {
                _racePassing.Reset();
                // The bells and the bark are made while the sleds stand at the gate
                if (AudioManager.Instance != null) AudioManager.Instance.PrepareSleighClips();
            }
            else if (state == DogRaceState.Racing && counted)
            {
                Play(SoundId.GoalHorn, 0.6f);
                Play(SoundId.DogBark, 0.9f);
            }
        }

        /// <summary>Every frame of a run: the count's beeps, with the words the HUD shows.</summary>
        private void UpdateDogRace(AudioManager audio)
        {
            DogRaceDirector race = DogRaceDirector.Instance;
            if (race == null || race.State != DogRaceState.Counting) return;

            string word = DogRaceText.Count(race.CountLeft);
            if (word == _raceBeat) return;
            _raceBeat = word;
            audio.PlayPitched(SoundId.UiMove, 0.8f);
        }

        private void HandleRaceNews(DogRaceNews news)
        {
            if (!IsRiding() || _falling) return;
            if (news.Moment == DogRaceMoment.Split) Play(SoundId.GatePass, 0.7f);
            if (news.Moment != DogRaceMoment.Lap) return;

            GameManager gm = GameManager.Instance;
            int record = gm != null ? gm.Progress.BestDogLapOn(gm.CurrentDifficulty) : 0;
            Play(SoundId.SleighBells, 0.9f);

            // The record of the save is only written when the race is over: of this race's laps, only its quickest can beat it
            bool quickest = news.Best || news.Lap <= 1;
            Play(quickest && (record > 0 ? news.Hundredths < record : news.Best) ? SoundId.NewBest : SoundId.TrickBig, 0.8f);
        }

        private void HandleRacePassed(int rival, bool byRider)
        {
            if (!IsRiding() || _falling || !_racePassing.Tell(rival, Time.time)) return;
            Play(byRider ? SoundId.TrickSmall : SoundId.NpcWhoosh, byRider ? 0.5f : 0.7f);
        }
    }
}
