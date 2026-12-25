using System;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Follows the rider over the ski jumps of the cliffs (SkiJumpLayout) and writes their board: the metres while they fly, then
    /// what the jump paid and what it was (SkiJumpLog, SkiJumpWords), as TrickController scored it. It gives no points itself.
    /// Their tracks are ice: it brings a board in them up to a jumper's speed (SkiJumpLayout.TracksPush), but not one that brakes, and it keeps to them.
    /// On "GameModes", in every mode, and on the title's slope, where the board invites. A fault costs the board, never the run.
    /// </summary>
    public sealed class SkiJumpDirector : MonoBehaviour
    {
        /// <summary>Seconds between two pictures of the metres that count.</summary>
        public const float CountEvery = 0.08f;

        // The points blink this often when they come up, this long on and as long off (s)
        private const int Blinks = 3;
        private const float BlinkFor = 0.18f;

        private readonly SkiJumpLog _log = new SkiJumpLog();
        private Transform _rider;
        private SnowboardPhysics _physics;
        private PlayerInput _input;
        private TrickController _tricks;
        private TerrainGenerator _terrain;
        private GameManager _manager;
        private bool _failed;

        // What is on the board: which pictures, which change of the log, which metres
        private int _made, _change, _metres, _blinks;
        private float _nextCount, _nextBlink, _lineFrom;
        private bool _dark;

        /// <summary>The jumps of this run (for tests).</summary>
        public SkiJumpLog Log => _log;

        /// <summary>Wired by SceneInitializer.</summary>
        public void SetPlayer(GameObject player)
        {
            if (_tricks != null) _tricks.OnTrickScored -= HandleTrick;
            _rider = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _input = player != null ? player.GetComponent<PlayerInput>() : null;
            _tricks = player != null ? player.GetComponent<TrickController>() : null;
            if (_tricks != null) _tricks.OnTrickScored += HandleTrick;
        }

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        private void OnDestroy()
        {
            if (_tricks != null) _tricks.OnTrickScored -= HandleTrick;
            if (_manager != null) _manager.OnRunStarted -= HandleRunStarted;
        }

        private void HandleRunStarted() => _log.Reset();

        private void HandleTrick(LastTrick trick)
        {
            if (_failed || _rider == null) return;
            _log.Land(CourseOrigin.CourseZ(_rider.position.z), in trick);
        }

        private void Update()
        {
            if (_failed) return;
            try
            {
                if (_manager == null && GameManager.Instance != null)
                {
                    _manager = GameManager.Instance;
                    _manager.OnRunStarted += HandleRunStarted;
                }
                Follow();
                if (SkiJumpBoard.Count > 0) Write();
            }
            catch (Exception e)
            {
                _failed = true;
                Debug.LogWarning("[SkiJumpDirector] The ski jump's board stands still for the rest of the session: " + e.Message);
            }
        }

        private void Follow()
        {
            if (_rider == null || _terrain == null || !(Time.deltaTime > 0f)) return;
            Vector3 at = _rider.position;
            double z = CourseOrigin.CourseZ(at.z);
            if (SkiJumpLayout.TryNear(_terrain.Seed, _terrain.Features, at.x, z, out SkiJumpPlace place))
            {
                bool grounded = _physics != null && _physics.IsGrounded;
                _log.Step(in place, at.x, z, grounded, Time.deltaTime);
                if (!grounded || !SkiJumpLayout.InTracks(in place, at.x, z)) return;
                _physics.HoldTrack();
                if (_input == null || _input.IsBraking || _physics.CurrentSpeed < 1f) return;
                double push = SkiJumpLayout.TracksPush(in place, at.x, z, _physics.CurrentSpeed, Time.deltaTime);
                if (push > 0) _physics.ApplyBoost((float)push);
            }
            else
            {
                _log.Away();
            }
        }

        private void Write()
        {
            float now = Time.time;
            bool fresh = _made != SkiJumpBoard.Made;
            if (fresh || _change != _log.Changes)
            {
                bool news = !fresh && (_log.State == SkiJumpState.Landed || _log.State == SkiJumpState.Bailed);
                _made = SkiJumpBoard.Made;
                _change = _log.Changes;
                _metres = _log.Metres;
                _nextCount = now + CountEvery;
                SkiJumpBoard.WriteTop(SkiJumpWords.Top(_log));
                SkiJumpBoard.WriteLine(SkiJumpWords.Line(_log));
                // The new line begins at the left edge: its first word can be read at once
                _lineFrom = now;
                _blinks = news ? Blinks : 0;
                _nextBlink = now + BlinkFor;
                SetDark(false);
            }
            else if (_log.State == SkiJumpState.Flying && _metres != _log.Metres && now >= _nextCount)
            {
                _metres = _log.Metres;
                _nextCount = now + CountEvery;
                SkiJumpBoard.WriteTop(SkiJumpWords.Top(_log));
            }

            if (_blinks > 0 && now >= _nextBlink)
            {
                _nextBlink = now + BlinkFor;
                SetDark(!_dark);
                if (!_dark) _blinks--;
            }
            SkiJumpBoard.Run(SkiJumpScreen.Shift(now - _lineFrom));
        }

        private void SetDark(bool dark)
        {
            _dark = dark;
            SkiJumpBoard.Light(!dark);
        }
    }
}
