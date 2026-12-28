using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Toys;
using Shredsquatch.UI;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The camp at the head of every ice river: Hattie Burr, her leg in a cast, and her hurt dog. A rider who slows down on the mat hears how it came
    /// to that, or is asked whether they would like the sled (GameManager.VisitSledCamp). In a race it stands there too, and she waves.
    /// </summary>
    public partial class DogRaceDirector
    {
        // It is put up this far ahead, half as far on a phone, and is gone this far behind (m)
        private const double CampAhead = 320, CampAheadLight = 200;

        // How often a river's head is looked for (s)
        private const float CampLook = 0.5f;

        // Near enough to be waved at, to be told the story to its end, and to have the race's way begun (m)
        private const float WaveAt = 42f, StoryRange = 38f;

        /// <summary>Seconds from one line of the story to the next.</summary>
        public const float StorySeconds = 3f;

        private SledCampScene _camp;
        private DogRacePlace _campPlace;
        private bool _campNear, _greeted, _asked, _turnedAway, _telling;
        private float _nextCampLook, _nextLine;
        private int _line, _offers, _hurries;

        /// <summary>What the mat has answered the rider who is on it.</summary>
        public DogRaceWelcome Welcome { get; private set; }

        private void LeaveCamp()
        {
            _camp?.Hide();
            _campNear = _greeted = _telling = false;
            LeaveMat();
            _nextCampLook = 0f;
        }

        private void LeaveMat()
        {
            _asked = _turnedAway = false;
            Welcome = DogRaceWelcome.Nothing;
        }

        private void Camp(Vector3 rider, double z, float dt, float now)
        {
            if (now >= _nextCampLook)
            {
                _nextCampLook = now + CampLook;
                LookForCamp(rider.x, z);
            }
            if (!_campNear) return;

            if (!_camp.Stands)
            {
                // The gate's own things come first in a race
                if (IsOn && State == DogRaceState.GettingReady && !_bare && _gate == null) return;
                if (!_camp.Make(_terrain, Terrain.TerrainGenerator.LightTreeLine, Shadows, Template)) return;
                if (!_camp.Stand(_terrain, _campPlace)) return;
            }
            _camp.Step(rider, dt, now);
            if (_camp.Hattie == null) return;

            float away = (_camp.Hattie.Body.position - rider).magnitude;
            if (away < WaveAt && !_greeted)
            {
                _greeted = true;
                _camp.Hattie.Do(NpcGesture.Wave, 3f, now);
            }
            if (!IsOn && _manager.CurrentMode != GameMode.DogSled) Mat(rider, z, away, now);
        }

        private void LookForCamp(double x, double z)
        {
            double ahead = Terrain.TerrainGenerator.LightTreeLine ? CampAheadLight : CampAhead;
            if (!DogRaceStart.TryNear(_terrain.Seed, _terrain.Features, x, z, ahead, out DogRacePlace place))
            {
                if (_campNear) LeaveCamp();
                return;
            }
            if (_campNear && place.Cycle == _campPlace.Cycle && place.Lane == _campPlace.Lane) return;
            LeaveCamp();
            if (_camp == null) _camp = new SledCampScene(transform);
            _campPlace = place;
            _campNear = true;
        }

        #region The mat

        private void Mat(Vector3 rider, double z, float away, float now)
        {
            bool open = _manager.Progress.IsModeUnlocked(GameMode.DogSled);
            // Whoever may ride soon has the way worked out on the way there
            if (open && away < WaveAt) PrepareAhead();
            Tell(away, now);

            if (!_campPlace.OnTheMat(rider.x, z))
            {
                LeaveMat();
                return;
            }
            if (_asked) return;

            DogRaceWelcome welcome = DogRaceStart.Ask(_physics != null && _physics.IsGrounded, _crash != null && _crash.IsDown, _manager.CurrentRun.Towing, open,
                _physics != null ? _physics.CurrentSpeedKmh : 0f);
            if (welcome == DogRaceWelcome.Nothing) return;
            Welcome = welcome;
            switch (welcome)
            {
                case DogRaceWelcome.Ride:
                    // Asked once for each time they come on to it
                    _asked = true;
                    Answer(DogRaceText.Camp(true, _offers++), now);
                    _manager.VisitSledCamp();
                    break;
                case DogRaceWelcome.NoLeader:
                    _asked = true;
                    BeginStory(now);
                    break;
                case DogRaceWelcome.TooFast:
                    TurnAway(DogRaceText.TooFast(_hurries), now);
                    break;
                case DogRaceWelcome.Towing:
                    TurnAway(DogRaceText.Towing, now);
                    break;
            }
        }

        // Said once for each time they come on to it. Whoever slows down on it yet is still welcome
        private void TurnAway(string why, float now)
        {
            if (_turnedAway) return;
            _turnedAway = true;
            _hurries++;
            Answer(why, now);
            if (HUDController.Instance != null) HUDController.Instance.ShowPrompt(why, 2f);
        }

        private void Answer(string line, float now) => Speak(_camp.Hattie, line, ShoutMood.Chatter, now);

        // From the start; or, for who left in the middle of it, from there on, but never from the second half of what belongs together
        private void BeginStory(float now)
        {
            if (_telling) return;
            _line = _line >= DogRaceText.StoryLines ? 0 : _line & ~1;
            _telling = true;
            _nextLine = now;
            if (HUDController.Instance != null) HUDController.Instance.ShowPrompt(DogRaceText.NeedLeader, 4f);
        }

        private void Tell(float away, float now)
        {
            if (!_telling) return;
            if (away > StoryRange || _line >= DogRaceText.StoryLines)
            {
                _telling = false;
                return;
            }
            if (now < _nextLine) return;
            _nextLine = now + StorySeconds;
            _camp.Hattie.Do(NpcGesture.Talk, StorySeconds - 0.5f, now);
            Answer(DogRaceText.Camp(false, _line++), now);
        }

        #endregion
    }
}
