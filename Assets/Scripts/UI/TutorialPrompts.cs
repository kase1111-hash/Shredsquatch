using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Throwing;
using Shredsquatch.Tricks;
using Shredsquatch.Wildlife;

namespace Shredsquatch.UI
{
    /// <summary>
    /// How-to prompts for a rider's first few runs, shown on the HUD's prompt panel. Each one
    /// waits for its moment (and for the previous prompt to clear) and is skipped once the rider
    /// has already done what it teaches. The throwing toys get two hints of their own that every
    /// rider sees once, new or not: the keys, on the first run that gets going, and dazing the
    /// Sasquatch, the first time it is as close behind as a held throw reaches. The bear chase gets one too: how to
    /// catch a bear, a moment after one breaks into a run, and only while that chase is on. So does the
    /// bonus for a smooth trick, after the first landing that could have had it and did not.
    /// A rider on the on-screen touch controls is told about those instead of keys (TouchText),
    /// and a prompt still up when the rider switches between them is reworded for the new ones.
    /// </summary>
    public class TutorialPrompts : MonoBehaviour
    {
        [Tooltip("Runs that get prompts; after this many finished runs the rider is left alone.")]
        [SerializeField] private int _runsWithPrompts = 3;
        [SerializeField] private float _promptSeconds = 5f;
        [SerializeField] private float _gapSeconds = 1.5f;

        // In the order of TutorialText.StepsFromKm
        private enum Step
        {
            Steer,
            Jump,
            Tricks,
            Obstacles,
            Boxes,
            Done
        }

        private GameManager _gameManager;
        private PlayerInput _input;
        private JumpController _jump;
        private TrickController _tricks;
        private RailGrindController _rails;
        private FirstPersonCamera _camera;

        private bool _active;
        private Step _step;
        private float _runTime;
        private float _quietUntil;
        private bool _hasSteered;
        private bool _hasTucked;
        private bool _hasJumped;
        private bool _hasTricked;
        private bool _shownBalance;

        // The throwing toys: what the rider has found by themselves this session, and which of
        // the two hints they have seen (ever: kept in PlayerPrefs)
        private bool _throwHintSeen;
        private bool _stunHintSeen;
        private bool _hasThrown;
        private bool _hasAimed;
        private bool _hasToggledCrosshair;
        private bool _hasToggledView;
        private bool _watchingToys;     // the first look each run is the baseline for the toggles
        private bool _lastCrosshairOn;
        private bool _lastThirdPerson;

        // The Sasquatch and the rider's falls, for its hint; when that hint went up (below 0: it is not up)
        private SasquatchAI _sasquatch;
        private CrashHandler _crash;
        private float _stunHintAt = -1f;

        // A line somebody else has for the rider (Tell), and until when it is worth saying
        private string _told;
        private float _toldUntil;

        // The bear chase: whether its hint has been seen (ever), when the bear being chased broke
        // into a run (below 0: no chase on), and whether the prompt last put up is the hint
        private bool _bearHintSeen;
        private float _bearSeenAt = -1f;
        private bool _bearHintUp;

        // The snow belts: whether their hint has been seen (ever), and when to look for one again
        private bool _beltHintSeen;
        private float _nextBeltLook;
        private SnowboardPhysics _physics;

        // Smooth tricks: whether their hint has been seen (ever), and when a landing missed the bonus (below 0: none has)
        private bool _smoothHintSeen;
        private float _smoothMissedAt = -1f;
        private TerrainGenerator _terrain;

        // A dogsled race: whether how to drive a team has been told (ever), and which of its two prompts is next
        private bool _sledHintSeen;
        private int _sledHint;

        // The prompt last put up, as the keys and gamepad say it and as touch does; both null
        // when it reads the same either way. A null touch wording means touch has nothing to say.
        private string _promptKeys;
        private string _promptTouch;

        private void Start()
        {
            ReadHintsSeen();
            Subscribe();
            WildlifeEvents.Happened += HandleWildlife;
            ControlScheme.Changed += HandleSchemeChanged;
        }

        private void ReadHintsSeen()
        {
            _throwHintSeen = PlayerPrefs.GetInt(ToyHints.ThrowSeenKey, 0) != 0;
            _stunHintSeen = PlayerPrefs.GetInt(ToyHints.StunSeenKey, 0) != 0;
            _bearHintSeen = PlayerPrefs.GetInt(ToyHints.BearSeenKey, 0) != 0;
            _beltHintSeen = PlayerPrefs.GetInt(ToyHints.BeltSeenKey, 0) != 0;
            _smoothHintSeen = PlayerPrefs.GetInt(ToyHints.SmoothSeenKey, 0) != 0;
            _sledHintSeen = PlayerPrefs.GetInt(ToyHints.SledSeenKey, 0) != 0;
        }

        private void OnDestroy()
        {
            WildlifeEvents.Happened -= HandleWildlife;
            ControlScheme.Changed -= HandleSchemeChanged;

            if (_gameManager != null)
            {
                _gameManager.OnRunStarted -= HandleRunStarted;
                _gameManager.OnRunContinued -= HandleRunContinued;
                _gameManager.OnReturnedToMenu -= HandleReturnedToMenu;
                _gameManager.OnTargetScored -= HandleTargetScored;
                _gameManager.OnDogStory -= HandleDogStory;
                _gameManager = null;
            }

            SetPlayer(null);
        }

        private void Subscribe()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm == _gameManager) return;

            _gameManager = gm;
            gm.OnRunStarted += HandleRunStarted;
            gm.OnRunContinued += HandleRunContinued;
            gm.OnReturnedToMenu += HandleReturnedToMenu;
            gm.OnTargetScored += HandleTargetScored;
            gm.OnDogStory += HandleDogStory;
        }

        // The dog is found: at once, whatever was up, and then what that opens
        private void HandleDogStory(int step)
        {
            if (step != DogStorySteps.Found) return;
            Show(DogStory.Found, DogStory.FoundSeconds);
            _quietUntil = _runTime + DogStory.FoundSeconds + 0.4f;
            Tell(DogStory.Opened, 12f);
        }

        public void SetPlayer(GameObject player)
        {
            if (_jump != null) _jump.OnJump -= HandleJump;
            if (_rails != null) _rails.OnGrindStart -= HandleGrindStart;
            if (_tricks != null) _tricks.OnTrickScored -= HandleTrick;

            _input = player != null ? player.GetComponent<PlayerInput>() : null;
            _jump = player != null ? player.GetComponent<JumpController>() : null;
            _rails = player != null ? player.GetComponent<RailGrindController>() : null;
            _tricks = player != null ? player.GetComponent<TrickController>() : null;
            _camera = player != null ? player.GetComponentInChildren<FirstPersonCamera>(true) : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;

            if (_jump != null) _jump.OnJump += HandleJump;
            if (_rails != null) _rails.OnGrindStart += HandleGrindStart;
            if (_tricks != null) _tricks.OnTrickScored += HandleTrick;
        }

        /// <summary>The Sasquatch whose nearness brings its hint (none is fine).</summary>
        public void SetSasquatch(SasquatchAI sasquatch) { _sasquatch = sasquatch; }

        /// <summary>
        /// One line for the rider, put up as soon as no other prompt is (the tutorial's next step waits for it),
        /// and dropped where that takes more than waitSeconds.
        /// </summary>
        public void Tell(string line, float waitSeconds)
        {
            _told = line;
            _toldUntil = _runTime + waitSeconds;
        }

        private void HandleRunStarted()
        {
            // Another device's can have come in at the title (AccountSave)
            ReadHintsSeen();
            GameManager gm = GameManager.Instance;
            ResetRun(gm != null && gm.Progress.TotalRuns < _runsWithPrompts && gm.CurrentMode != GameMode.DogSled);
        }

        /// <summary>Ridden on from far down: the steps it has passed are not shown again, one after another.</summary>
        private void HandleRunContinued(KeptRun run)
        {
            _step = (Step)TutorialText.FirstStepAhead(_gameManager.CurrentRun.Distance);
        }

        private void HandleReturnedToMenu()
        {
            ResetRun(false);
        }

        private void ResetRun(bool active)
        {
            _active = active;
            _step = Step.Steer;
            _runTime = 0f;
            _quietUntil = 1.5f;
            _hasSteered = _hasTucked = _hasJumped = _hasTricked = false;
            _shownBalance = false;

            _watchingToys = false;
            _stunHintAt = -1f;
            _told = null;
            _bearSeenAt = -1f;
            _bearHintUp = false;
            _nextBeltLook = 0f;
            _smoothMissedAt = -1f;
            _promptKeys = _promptTouch = null;
            _sledHint = 0;
        }

        private void HandleJump(float estimatedAirtime)
        {
            _hasJumped = true;
        }

        private void HandleGrindStart(string railName)
        {
            if (!_active || _shownBalance) return;
            _shownBalance = true;

            // Worth interrupting for: without it the first box always ends in a fall
            Show(TutorialText.Balance, TouchText.TutorialBalance);
        }

        private void HandleTargetScored(TargetScore score)
        {
            // Other targets also pay for being ridden into; only a throw dazes the Sasquatch, and
            // a rider who has done it needs no hint about it
            if (score.Kind != ScoreTargetKind.Sasquatch) return;
            _hasThrown = true;
            MarkSeen(ref _stunHintSeen, ToyHints.StunSeenKey);
        }

        /// <summary>
        /// The bear chase: a bear breaking into a run starts the hint's clock and the chase's end
        /// stops it, and a rider who has tagged one needs no hint about it.
        /// </summary>
        private void HandleWildlife(WildlifeNews news)
        {
            _bearSeenAt = ToyHints.BearAppearedAt(news.Moment, _bearSeenAt, _runTime);
            if (!ToyHints.EndsBearChase(news.Moment)) return;

            if (news.Moment == WildlifeMoment.BearTagged) MarkSeen(ref _bearHintSeen, ToyHints.BearSeenKey);
            TakeDownBearHint();
        }

        /// <summary>A bear hint still up comes down with its chase; a prompt shown after it keeps its time.</summary>
        private void TakeDownBearHint()
        {
            HUDController hud = HUDController.Instance;
            if (_bearHintUp && hud != null && hud.IsPromptVisible) hud.ShowPrompt(null);
            _bearHintUp = false;
        }

        /// <summary>Whether the game has a bear chase on (the status the HUD's bear meter reads).</summary>
        private static bool IsBearChased()
        {
            WildlifeDirector wildlife = WildlifeDirector.Instance;
            return wildlife != null && wildlife.Bear.Active;
        }

        private void Update()
        {
            // A GameManager made after this object is still heard
            if (_gameManager == null) Subscribe();

            GameManager gm = _gameManager;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            HUDController hud = HUDController.Instance;
            if (hud == null) return;

            _runTime += Time.deltaTime;
            TrackInput();
            TrackToys();

            // A chase can also end with no news (a scripted bear put in the chased one's place):
            // the bear hint's clock, and the hint, follow the game's own view of the chase too
            if (_bearSeenAt >= 0f && !IsBearChased())
            {
                _bearSeenAt = -1f;
                TakeDownBearHint();
            }

            WatchStunHint(hud);

            if (hud.IsPromptVisible) return;

            // The one hint whose moment is short: it does not wait out the pause between two prompts
            if (StunHint() || _runTime < _quietUntil) return;
            if (TellNow()) return;

            // Tricks, boxes and what is on a rider's heels are nothing to somebody behind a team
            if (gm.CurrentMode == GameMode.DogSled)
            {
                SledHint();
                return;
            }

            // The first-runs tutorial goes first; the toys' hints fill the gaps between its steps
            float distance = gm.CurrentRun.Distance;
            if (_active && _step != Step.Done && TutorialStep(distance)) return;
            if (BearHint()) return;
            if (BeltHint()) return;
            if (SmoothHint()) return;
            ToyHint(distance);
        }

        /// <summary>How to drive a team, once ever: steering while the sleds stand at the gate, braking when the race is under way.</summary>
        private void SledHint()
        {
            DogRaceDirector race = DogRaceDirector.Instance;
            if (_sledHintSeen || race == null || !race.IsOn) return;

            if (_sledHint == 0)
            {
                _sledHint = 1;
                Show(DogRaceText.DriveKeys, DogRaceText.DriveTouch);
            }
            else if (race.State == DogRaceState.Racing)
            {
                MarkSeen(ref _sledHintSeen, ToyHints.SledSeenKey);
                Show(DogRaceText.BrakeKeys, DogRaceText.BrakeTouch);
            }
        }

        /// <summary>
        /// The bear hint, once ever, a moment after a bear breaks into a run (once "BEAR!" has
        /// cleared) while its chase is on: true when it took this moment.
        /// </summary>
        private bool BearHint()
        {
            if (!ToyHints.BearHintDue(_bearHintSeen, _bearSeenAt, _runTime)) return false;

            MarkSeen(ref _bearHintSeen, ToyHints.BearSeenKey);
            Show(ToyHints.Bear);
            return true;
        }

        /// <summary>The snow belts' hint, once ever, when one lies close ahead: true when it took this moment.</summary>
        private bool BeltHint()
        {
            if (_beltHintSeen || _physics == null || _runTime < _nextBeltLook) return false;
            _nextBeltLook = _runTime + 0.3f;

            Vector3 at = _physics.transform.position;
            double courseZ = CourseOrigin.CourseZ(at.z);
            if (courseZ < ToyHints.BeltHintFromZ) return false;
            if (_terrain == null) _terrain = FindAnyObjectByType<TerrainGenerator>();
            if (_terrain == null) return false;

            // Who rides on one already needs no hint about it
            if (_physics.OnBelt)
            {
                MarkSeen(ref _beltHintSeen, ToyHints.BeltSeenKey);
                return false;
            }
            if (!SnowBeltLayout.TryNear(_terrain.Seed, _terrain.Features, at.x, courseZ, ToyHints.BeltHintAside, ToyHints.BeltHintAhead, 0, out _)) return false;

            MarkSeen(ref _beltHintSeen, ToyHints.BeltSeenKey);
            Show(ToyHints.Belt);
            return true;
        }

        /// <summary>A landing: one that missed the smooth bonus starts its hint's clock, and who has had it needs no hint.</summary>
        private void HandleTrick(LastTrick trick)
        {
            if (trick.Smooth) MarkSeen(ref _smoothHintSeen, ToyHints.SmoothSeenKey);
            else _smoothMissedAt = ToyHints.SmoothMissedAt(in trick, _smoothMissedAt, _runTime);
        }

        /// <summary>The smooth tricks' hint, once ever, as the popup of a trick that missed it has cleared: true when it took this moment.</summary>
        private bool SmoothHint()
        {
            if (!ToyHints.SmoothHintDue(_smoothHintSeen, _smoothMissedAt, _runTime)) return false;

            MarkSeen(ref _smoothHintSeen, ToyHints.SmoothSeenKey);
            Show(ToyHints.Smooth);
            return true;
        }

        /// <summary>The next tutorial step when its moment has come: true when it took this moment.</summary>
        private bool TutorialStep(float distance)
        {
            switch (_step)
            {
                case Step.Steer:
                    if (!(_hasSteered && _hasTucked))
                    {
                        Show(TutorialText.Steer, TouchText.TutorialSteer);
                    }
                    _step = Step.Jump;
                    return true;

                case Step.Jump:
                    if (distance < TutorialText.StepsFromKm[(int)Step.Jump]) return false;
                    if (!_hasJumped)
                    {
                        Show(TutorialText.Jump, TouchText.TutorialJump);
                    }
                    _step = Step.Tricks;
                    return true;

                case Step.Tricks:
                    if (distance < TutorialText.StepsFromKm[(int)Step.Tricks]) return false;
                    if (!_hasTricked)
                    {
                        Show(TutorialText.Air, TouchText.TutorialAir);
                    }
                    _step = Step.Obstacles;
                    return true;

                case Step.Obstacles:
                    if (distance < TutorialText.StepsFromKm[(int)Step.Obstacles]) return false;
                    Show(TutorialText.Trees, TouchText.TutorialTrees);
                    _step = Step.Boxes;
                    return true;

                case Step.Boxes:
                    if (distance < TutorialText.StepsFromKm[(int)Step.Boxes]) return false;
                    if (!_shownBalance)
                    {
                        Show(TutorialText.Boxes);
                    }
                    _step = Step.Done;
                    return true;
            }
            return false;
        }

        /// <summary>
        /// The throwing toys' hint, once ever: the keys the rider has not found yet when the run gets going.
        /// </summary>
        private void ToyHint(float distance)
        {
            // Nothing to teach without something to throw
            if (ProjectileThrower.Local == null) return;

            if (!_throwHintSeen && distance >= ToyHints.ThrowHintKm)
            {
                string keys = ToyHints.ThrowHint(_hasThrown, _hasAimed, _hasToggledCrosshair, _hasToggledView, false);
                string touch = ToyHints.ThrowHint(_hasThrown, _hasAimed, _hasToggledCrosshair, _hasToggledView, true);
                string hint = TouchText.Pick(ControlScheme.Touch, keys, touch);

                // Seen once shown, or once there is nothing left to find in either wording: the
                // on-screen controls have no crosshair button, so a rider on them who has found
                // the rest keeps the keys' crosshair line for a run on keys
                if (hint != null || keys == null) MarkSeen(ref _throwHintSeen, ToyHints.ThrowSeenKey);
                if (hint != null)
                {
                    Show(keys, touch);
                    return;
                }
            }

        }

        /// <summary>Dazing the Sasquatch, when it is close enough behind a rider who is up and riding: true when it took this moment.</summary>
        private bool StunHint()
        {
            if (_stunHintSeen || _sasquatch == null || ProjectileThrower.Local == null || IndoorZone.Current != null) return false;

            bool hunted = _sasquatch.IsActive && !_sasquatch.IsStunned;
            bool up = _crash == null || !_crash.IsDown;
            float pace = _physics != null && !_physics.InCrevasse ? _physics.Velocity.magnitude : 0f;
            if (!ToyHints.StunHintDue(_stunHintSeen, hunted, _sasquatch.ChaseGap, up, pace)) return false;

            Show(ToyHints.StunHint(false), ToyHints.StunHint(true), ToyHints.StunHintSeconds);
            _stunHintAt = _runTime;
            return true;
        }

        /// <summary>
        /// The hint about the Sasquatch is seen once it has been up long enough to read. One that came down before that,
        /// for another prompt or the end of the run, comes again.
        /// </summary>
        private void WatchStunHint(HUDController hud)
        {
            if (_stunHintAt < 0f) return;
            if (!hud.IsPromptVisible || hud.PromptWords != ToyHints.StunHint(ControlScheme.Touch)) _stunHintAt = -1f;
            else if (_runTime >= _stunHintAt + ToyHints.StunHintRead)
            {
                MarkSeen(ref _stunHintSeen, ToyHints.StunSeenKey);
                _stunHintAt = -1f;
            }
        }

        /// <summary>The line somebody has for the rider (Tell): true when it took this moment.</summary>
        private bool TellNow()
        {
            if (_told == null) return false;
            string line = _told;
            _told = null;
            if (_runTime > _toldUntil) return false;
            Show(line);
            return true;
        }

        private void TrackInput()
        {
            if (_input == null) return;

            if (Mathf.Abs(_input.SteerInput) > 0.3f) _hasSteered = true;
            // Holding jump to charge is not finding out about tucking: any other source is
            if ((_input.TuckSources & ~TuckSource.Jump) != TuckSource.None) _hasTucked = true;

            // A steer spin, a flip or a rodeo (TrickController), a grab, or a mouse or touch spin.
            // A short pop only steers at the carve rate, so its SpinRate is not a spin
            bool spinning = _tricks != null && _tricks.FullSpinAir && Mathf.Abs(_tricks.SpinRate) > 0.1f;
            bool flipping = _tricks != null && (_tricks.IsFlipping || _tricks.IsRodeo);
            if (spinning || flipping || _input.GrabInput != 0 || Mathf.Abs(_input.SpinInput) > 0.1f) _hasTricked = true;
        }

        /// <summary>What the rider has found out about throwing by themselves: no hint needed for that.</summary>
        private void TrackToys()
        {
            ProjectileThrower thrower = ProjectileThrower.Local;
            if (thrower == null) return;

            if (thrower.ReadyFraction < 0.999f) _hasThrown = true;
            if (thrower.IsAiming) _hasAimed = true;

            // A toggle is a change from what the run started with
            bool crosshair = thrower.CrosshairOn;
            bool thirdPerson = _camera != null && _camera.ThirdPerson;
            if (_watchingToys)
            {
                if (crosshair != _lastCrosshairOn) _hasToggledCrosshair = true;
                if (thirdPerson != _lastThirdPerson) _hasToggledView = true;
            }
            _watchingToys = true;
            _lastCrosshairOn = crosshair;
            _lastThirdPerson = thirdPerson;
        }

        /// <summary>Remember a hint for good (written to disk with the run's progress).</summary>
        private static void MarkSeen(ref bool seen, string key)
        {
            if (seen) return;
            seen = true;
            PlayerPrefs.SetInt(key, 1);
        }

        /// <summary>A prompt that reads the same on the keys and on the on-screen controls.</summary>
        private void Show(string message) { Show(message, _promptSeconds); }

        private void Show(string message, float seconds)
        {
            HUDController hud = HUDController.Instance;
            if (hud == null) return;

            hud.ShowPrompt(message, seconds);
            _quietUntil = _runTime + seconds + _gapSeconds;
            _bearHintUp = message == ToyHints.Bear;
            _promptKeys = _promptTouch = null;
        }

        /// <summary>
        /// A prompt in the words of the controls the rider is using: the keys and gamepad, or the
        /// on-screen touch controls. Both are kept, so a switch while it is up rewords it.
        /// </summary>
        private void Show(string keys, string touch) { Show(keys, touch, _promptSeconds); }

        private void Show(string keys, string touch, float seconds)
        {
            Show(TouchText.Pick(ControlScheme.Touch, keys, touch), seconds);
            _promptKeys = keys;
            _promptTouch = touch;
        }

        /// <summary>
        /// The rider switched between the keys and the on-screen controls: a prompt still up that
        /// reads differently on each takes the new controls' words for the time it has left, or
        /// comes down when the new controls have nothing to say.
        /// </summary>
        private void HandleSchemeChanged()
        {
            if (_promptKeys == null && _promptTouch == null) return;

            HUDController hud = HUDController.Instance;
            if (hud == null || !hud.IsPromptVisible) return;

            hud.RewordPrompt(TouchText.Pick(ControlScheme.Touch, _promptKeys, _promptTouch));
        }
    }
}
