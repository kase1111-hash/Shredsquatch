using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Player
{
    [RequireComponent(typeof(PlayerInput))]
    [RequireComponent(typeof(SnowboardPhysics))]
    [RequireComponent(typeof(JumpController))]
    [RequireComponent(typeof(CrashHandler))]
    public class PlayerController : MonoBehaviour, IRecoverable
    {
        [Header("Components")]
        [SerializeField] private PlayerInput _input;
        [SerializeField] private SnowboardPhysics _physics;
        [SerializeField] private JumpController _jumpController;
        [SerializeField] private CrashHandler _crashHandler;
        [SerializeField] private TrickController _trickController;
        [SerializeField] private RailGrindController _railController;

        [Header("Visual")]
        [SerializeField] private RiderAnimator _riderAnimator;
        [SerializeField] private GameObject _boardModel;

        [Header("Audio")]
        [SerializeField] private AudioSource _carveAudio;
        [SerializeField] private AudioSource _windAudio;

        // State
        private bool _isActive;

        private Vector3 _lastSafePosition;
        private Quaternion _lastSafeRotation;

        // Decision 6: the last open snow ridden over, and the watchdog for a rider held up by something that is not snow
        private Vector3 _lastOpenSnow;
        private bool _hasOpenSnow;
        private float _openSnowTimer;
        private float _heldUpTime;
        private Vector3 _heldUpFrom;
        private readonly Collider[] _overlap = new Collider[16];
        private readonly List<TreeLineTree> _trees = new List<TreeLineTree>();
        private CharacterController _controller;

        // A fallen rider who lies on a floor is not carried further than this for more room (m)
        private const float MostCarried = 6f;
        private const float AnyDistance = float.MaxValue;

        // Further down the mountain than this from the last open snow (m), a kept run is not taken back to it
        private const float LongWithoutOpenSnow = 100f;

        // Metres ahead at least, when the last rescue did not get the rider going
        private const float RescueFurther = 12f;

        // Held up in a building (IndoorRescue): grounded or not, unlike the watchdog above
        private readonly IndoorRescue _indoorRescue = new IndoorRescue();

        // Held on the mountain by anything at all, the board showing speed (OutdoorRescue)
        private readonly OutdoorRescue _outdoorRescue = new OutdoorRescue();

        // Where a run begins. Defaults to the scene placement; SceneInitializer moves it
        // onto the generated terrain surface. Every run starts with the course's origin at 0
        // (GameManager), so this one place does not move with the world.
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation = Quaternion.identity;

        public Vector3 SpawnPosition => _spawnPosition;
        public Quaternion SpawnRotation => _spawnRotation;

        private void Awake()
        {
            // Get components if not assigned
            if (_input == null) _input = GetComponent<PlayerInput>();
            if (_physics == null) _physics = GetComponent<SnowboardPhysics>();
            if (_jumpController == null) _jumpController = GetComponent<JumpController>();
            if (_crashHandler == null) _crashHandler = GetComponent<CrashHandler>();
            if (_trickController == null) _trickController = GetComponent<TrickController>();
            if (_railController == null) _railController = GetComponent<RailGrindController>();

            // Every rider is animated, including ones built in code or saved before the animator existed
            if (_riderAnimator == null) _riderAnimator = GetComponent<RiderAnimator>();
            if (_riderAnimator == null) _riderAnimator = gameObject.AddComponent<RiderAnimator>();

            // The one who looks up which building the rider is in
            if (GetComponent<IndoorWatcher>() == null) gameObject.AddComponent<IndoorWatcher>();

            _controller = GetComponent<CharacterController>();

            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;

            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            // Register with GameManager
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetPlayerReference(transform);
                GameManager.Instance.OnStateChanged += HandleGameStateChanged;
                GameManager.Instance.OnRunStarted += OnRunStarted;
                GameManager.Instance.OnReturnedToMenu += OnReturnedToMenu;
            }

            // Register with error recovery system
            if (ErrorRecoveryManager.Instance != null)
            {
                ErrorRecoveryManager.Instance.RegisterRecoverable(this);
            }

            // Subscribe to events
            if (_physics != null) _physics.OnCrash += OnCrash;
            // Note: TrickController subscribes directly to JumpController.OnLand

            // Store initial safe position
            _lastSafePosition = transform.position;
            _lastSafeRotation = transform.rotation;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleGameStateChanged;
                GameManager.Instance.OnRunStarted -= OnRunStarted;
                GameManager.Instance.OnReturnedToMenu -= OnReturnedToMenu;
            }

            if (ErrorRecoveryManager.Instance != null)
            {
                ErrorRecoveryManager.Instance.UnregisterRecoverable(this);
            }

            if (_physics != null) _physics.OnCrash -= OnCrash;
        }

        private void Update()
        {
            // Pause input must be read while paused too, otherwise the game can never resume
            HandlePause();

            if (!_isActive) return;

            UpdateAudio();
            UpdateSafePosition();
            CheckFellThroughWorld();
            UpdateOpenSnow();
            CheckHeldUp();
            CheckHeldIndoors();
            CheckHeldOutdoors();
        }

        private void CheckFellThroughWorld()
        {
            // Down a crevasse is meant to be under the slope (CrevasseWatcher ends the run)
            if (_physics != null && _physics.InCrevasse) return;
            Vector3 at = transform.position;
            if (at.y > _lastSafePosition.y - FallGuard.Depth) return;

            // Far down, but still over the snow: a long flight off a cliff, not a fall through the world
            TerrainGenerator terrain = _physics != null ? _physics.Terrain : null;
            if (!FallGuard.FellThrough(at.y, _lastSafePosition.y, terrain != null, terrain != null ? terrain.GroundHeightAt(at.x, at.z) : 0f)) return;

            // Put the rider back on the slope rather than letting them fall forever
            // (which would stall the run until the Sasquatch arrives)
            Debug.LogWarning("[PlayerController] Rider fell through the terrain; returning to last safe position");
            TeleportTo(_lastSafePosition, _lastSafeRotation);
            if (_physics != null)
            {
                _physics.SetSpeedAfterRecovery();
            }
        }

        private void UpdateSafePosition()
        {
            // Store last known good position when grounded and not in ragdoll
            if (_physics != null && _physics.IsGrounded &&
                _crashHandler != null && !_crashHandler.IsInRagdoll)
            {
                _lastSafePosition = transform.position;
                _lastSafeRotation = transform.rotation;
            }
        }

        private void HandlePause()
        {
            if (_input == null || GameManager.Instance == null) return;

            // The menu UI owns the key when present; this is the fallback for scenes without it
            if (GameManager.Instance.MenuOwnsPause) return;

            if (_input.PausePressed)
            {
                if (GameManager.Instance.CurrentState == GameState.Playing)
                {
                    GameManager.Instance.PauseGame();
                }
                else if (GameManager.Instance.CurrentState == GameState.Paused)
                {
                    GameManager.Instance.ResumeGame();
                }
            }
        }

        private void UpdateAudio()
        {
            // Carve sound based on lean angle
            if (_carveAudio != null)
            {
                float leanIntensity = Mathf.Abs(_physics.LeanAngle) / Constants.Carving.CarveMaxAngle;
                _carveAudio.volume = _physics.IsGrounded ? leanIntensity * 0.5f : 0f;
                _carveAudio.pitch = 0.8f + leanIntensity * 0.4f;
            }

            // Wind sound based on speed
            if (_windAudio != null)
            {
                float speedRatio = _physics.CurrentSpeedKmh / 120f;
                _windAudio.volume = Mathf.Lerp(0.1f, 1f, speedRatio);
                _windAudio.pitch = 0.9f + speedRatio * 0.3f;
            }
        }

        private void HandleGameStateChanged(GameState newState)
        {
            _isActive = newState == GameState.Playing;
        }

        private void OnRunStarted()
        {
            _isActive = true;
            ResetPlayer();
        }

        /// <summary>
        /// Back at the title: stand at the start line again, the way a run start would put the
        /// rider there, but stay inactive (the state change has already seen to that). The
        /// teleport also ends a wipeout, a jump or a grind left over from the run.
        /// </summary>
        private void OnReturnedToMenu()
        {
            ResetPlayer();
        }

        private void OnCrash()
        {
            // Notify trick system to end combo
            if (_trickController != null)
            {
                _trickController.EndCombo(false);
            }
        }

        private void ResetPlayer()
        {
            // Back to the spawn point (never the world origin, which may be under the terrain)
            TeleportTo(_spawnPosition, _spawnRotation);

            // The previous run's safe spot is far down the mountain; don't carry it over
            _lastSafePosition = _spawnPosition;
            _lastSafeRotation = _spawnRotation;
            _hasOpenSnow = false;
            _heldUpTime = 0f;
            _indoorRescue.Reset();
            _outdoorRescue.Reset();

            // Start standing, even if the last run ended mid-wipeout
            if (_riderAnimator != null)
            {
                _riderAnimator.ResetPose();
            }
        }

        /// <summary>
        /// Define where runs start. Also becomes the current "last safe" position.
        /// </summary>
        public void SetSpawnPoint(Vector3 position, Quaternion rotation)
        {
            _spawnPosition = position;
            _spawnRotation = rotation;
            _lastSafePosition = position;
            _lastSafeRotation = rotation;
        }

        /// <summary>
        /// Move the rider instantly. The CharacterController is toggled so the
        /// teleport is not swallowed by its internal position, and motion is cleared.
        /// </summary>
        public void TeleportTo(Vector3 position, Quaternion rotation)
        {
            var controller = GetComponent<CharacterController>();
            bool controllerWasEnabled = controller != null && controller.enabled;
            if (controllerWasEnabled) controller.enabled = false;

            transform.SetPositionAndRotation(position, rotation);

            if (controllerWasEnabled) controller.enabled = true;

            if (_physics != null)
            {
                _physics.ResetMotion();
            }
        }

        /// <summary>
        /// TeleportTo, and nowhere the rider was before counts as safe any more: the ride goes on from
        /// here as from a run's start.
        /// </summary>
        public void StartFrom(Vector3 position, Quaternion rotation)
        {
            TeleportTo(position, rotation);
            _lastSafePosition = position;
            _lastSafeRotation = rotation;
            _hasOpenSnow = false;
            _heldUpTime = 0f;
            _outdoorRescue.Reset();
        }

        // The world moved under the rider (CourseOrigin): the rider moves with it, and so does every
        // place remembered. Nothing about the ride changes, so motion is not reset. The controller is
        // toggled as for a teleport, or its own position would win.
        private void HandleShifted(Vector3 delta)
        {
            bool was = _controller != null && _controller.enabled;
            if (was) _controller.enabled = false;
            transform.position += delta;
            if (was) _controller.enabled = true;

            _lastSafePosition += delta;
            _lastOpenSnow += delta;
            _heldUpFrom += delta;
            _outdoorRescue.Shift(delta.x, delta.z);
        }

        /// <summary>
        /// Put the rider's feet at feet, facing yaw degrees (0: straight down the mountain), without a motion
        /// reset: no OnMotionReset, so a wipeout's get-up carries on (CrashHandler's clock keeps running).
        /// The physics forgets the ground, the air and the motion and settles onto the snow below
        /// (SnowboardPhysics.NotifyRelocated). Also the new last safe position.
        /// </summary>
        public void RelocateTo(Vector3 feet, float yaw)
        {
            bool was = _controller != null && _controller.enabled;
            if (was) _controller.enabled = false;
            transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
            if (was) _controller.enabled = true;
            if (_physics != null) _physics.NotifyRelocated();
            RideLevels.Follow(feet);
            _lastSafePosition = feet;
            _lastSafeRotation = transform.rotation;
        }

        /// <summary>
        /// As a wipeout ends, before the rider gets up (CrashHandler), and from the watchdog: if they are not
        /// on the mountain's own snow, a solid is within RiderRelocation.Reach, or they are on a couloir wall,
        /// move them to the nearest open snow downhill or beside them (OpenSnow.TryFind: the gully floor in
        /// the couloir, a clear line in the tree line), facing straight downhill. Failing that, to the last
        /// open snow ridden over, then the last safe position. In a building, or on a deck that pulls like snow
        /// (a roof, wherever it is), to that floor instead (StandIndoors), and in a tunnel to the tunnel's own floor
        /// (StandInTunnel). True when the rider was moved.
        /// </summary>
        public bool StandOnOpenSnow() => StandOnOpenSnow(false);

        // held: something holds the rider here, so what is ahead comes before snow they have already ridden
        private bool StandOnOpenSnow(bool held)
        {
            if (_physics == null || _physics.InCrevasse) return false;
            if (IndoorZone.Current != null) return StandIndoors();
            if (InTunnel && StandInTunnel(out bool moved)) return moved;
            if (OnSignedFloor) return StandIndoors();
            if (TryFindOnTheIce(transform.position, out Vector3 onIce))
            {
                RelocateTo(onIce, 0f);
                return true;
            }

            Vector3 at = transform.position;
            TerrainGenerator terrain = _physics.Terrain;

            if (_physics.IsGrounded && _physics.GroundIsTerrain && OpenSnow.IsOpen(terrain, at, transform, _overlap, _trees, false))
                return false;

            float radius = _controller != null ? _controller.radius : RiderRelocation.BodyRadius;
            float skin = _controller != null ? _controller.skinWidth : 0.08f;
            if (OpenSnow.TryFind(_physics, at, transform, _overlap, _trees, radius, skin, out Vector3 feet))
            {
                RelocateTo(feet, 0f);
                return true;
            }
            if (IndoorZone.Over(at + Vector3.up * IndoorWatcher.BodyMiddle) != null && StandInTunnel(out moved)) return moved;
            if (held && SnowAhead.TryFind(_physics, transform, _overlap, _trees, radius, skin, 0f, out feet))
            {
                RelocateTo(feet, 0f);
                return true;
            }
            if (_hasOpenSnow)
            {
                RelocateTo(_lastOpenSnow, 0f);
                return true;
            }
            if ((_lastSafePosition - at).sqrMagnitude > 0.25f)
            {
                RelocateTo(_lastSafePosition, 0f);
                return true;
            }
            Debug.LogWarning("[PlayerController] No open snow near the rider; getting up where they are");
            return false;
        }

        // Standing on a built deck that pulls like snow, level enough to get up on
        private bool OnSignedFloor => _physics.IsGrounded && _physics.GroundIsSigned
            && _physics.GroundNormal.y >= RiderRelocation.MinSnowUp;

        /// <summary>
        /// StandOnOpenSnow in a building: up where they are on a clear floor or roof deck (SignedDeck), else
        /// on the nearest floor beside or below that no wall stands in front of (IndoorFloor.TryFind), else
        /// where they are, or, when what they lie on is no floor at all, on the nearest floor ahead. Never
        /// back up the mountain.
        /// </summary>
        private bool StandIndoors()
        {
            bool onFloor = OnSignedFloor || (_physics.IsGrounded && _physics.GroundIsTerrain
                && _physics.GroundNormal.y >= RiderRelocation.MinSnowUp);
            if (onFloor && IndoorFloor.IsClear(transform.position, transform, _overlap)) return false;

            float radius = _controller != null ? _controller.radius : RiderRelocation.BodyRadius;
            float skin = _controller != null ? _controller.skinWidth : 0.08f;
            if (IndoorFloor.TryFind(_physics, transform.position, transform, _overlap, radius, skin, onFloor ? MostCarried : AnyDistance, false, out Vector3 feet)
                || (!onFloor && IndoorFloor.TryFindAhead(_physics, transform, _overlap, radius, skin, 0f, out feet)))
            {
                RelocateTo(feet, 0f);
                return true;
            }
            if (!onFloor) Debug.LogWarning("[PlayerController] No floor near the rider; getting up where they are");
            return false;
        }

        // In a tunnel just now (looked up afresh: the rider may have been put here this frame)
        private bool InTunnel => IndoorZone.InTunnel(transform.position);

        /// <summary>
        /// StandOnOpenSnow in a tunnel, or under the house whose passage they fell in: up where they are on its clear floor,
        /// else on the nearest clear bit of it, else on the next one ahead. False when there is none at all: then as
        /// out on the mountain.
        /// </summary>
        private bool StandInTunnel(out bool moved)
        {
            moved = false;
            bool onFloor = OnSignedFloor || (_physics.IsGrounded && _physics.GroundIsTerrain
                && _physics.GroundNormal.y >= RiderRelocation.MinSnowUp);
            if (onFloor && IndoorFloor.IsClear(transform.position, transform, _overlap)) return true;

            float radius = _controller != null ? _controller.radius : RiderRelocation.BodyRadius;
            float skin = _controller != null ? _controller.skinWidth : 0.08f;
            if (IndoorFloor.TryFind(_physics, transform.position, transform, _overlap, radius, skin, onFloor ? MostCarried : AnyDistance, false, out Vector3 feet, true)
                || (!onFloor && IndoorFloor.TryFindAhead(_physics, transform, _overlap, radius, skin, 0f, out feet, true)))
            {
                RelocateTo(feet, 0f);
                moved = true;
                return true;
            }
            return onFloor;
        }

        /// <summary>
        /// Feet on open snow near from: from itself when it is open, else the nearest open snow downhill
        /// or beside it (OpenSnow.TryFind: the couloir's floor, a clear line in the tree line, off the
        /// town's traffic lanes; never uphill). False when nothing within 20 m is open. A wipeout's slide
        /// is steered to end here (CrashHandler). In a building only its own floor counts, on this side of its
        /// walls (IndoorFloor); in a tunnel its own, or the snow past its end; and on a deck over one, the near side of
        /// any hole (IndoorFloor.SlideEnd).
        /// </summary>
        public bool TryFindOpenSnow(Vector3 from, out Vector3 feet)
        {
            feet = from;
            if (_physics == null) return false;

            float radius = _controller != null ? _controller.radius : RiderRelocation.BodyRadius;
            float skin = _controller != null ? _controller.skinWidth : 0.08f;
            if (IndoorZone.Current != null || IndoorZone.At(from + Vector3.up * IndoorWatcher.BodyMiddle) != null)
            {
                return IndoorFloor.TryFind(_physics, from, transform, _overlap, radius, skin, AnyDistance, false, out feet)
                    || IndoorFloor.TryFind(_physics, transform.position, transform, _overlap, radius, skin, AnyDistance, false, out feet);
            }
            Vector3 end = IndoorFloor.SlideEnd(transform.position, from, _physics.GroundMask, out bool cut);
            if ((InTunnel || IndoorZone.InTunnel(end)) && TryFindInTunnel(end, radius, skin, out feet)) return true;
            if (cut) from = end;
            if (OnSignedFloor && IndoorFloor.TryFind(_physics, from, transform, _overlap, radius, skin, MostCarried, false, out feet))
                return true;
            if (!cut && TryFindOnTheIce(from, out feet)) return true;
            if (cut)
            {
                feet = end + Vector3.up * RiderRelocation.Lift;
                return true;
            }
            if (OpenSnow.TrySnowAt(from.x, from.z, from.y, _physics.GroundMask, out RaycastHit hit)
                && OpenSnow.IsOpen(_physics.Terrain, hit.point, transform, _overlap, _trees, true))
            {
                feet = hit.point + Vector3.up * (CrestPop.RestGap(radius, skin, hit.normal.y) + RiderRelocation.Lift);
                return true;
            }
            return OpenSnow.TryFind(_physics, from, transform, _overlap, _trees, radius, skin, out feet);
        }

        // For a rider over the ice river's ice who does not stand on it (in the air, held up by something): the ice under from or beside
        // it, which is a deck and no snow of the mountain's. False off the ice, where the banks do as anywhere
        private bool TryFindOnTheIce(Vector3 from, out Vector3 feet)
        {
            feet = from;
            if (RideLevels.RiderLevel != RiverLevel.Top || !RideLevels.TryIce(_physics.Terrain, from.x, from.z, out _)
                || !RideLevels.TryOpen(_physics.Terrain, from.x, from.z, out float ice)) return false;

            float radius = _controller != null ? _controller.radius : RiderRelocation.BodyRadius;
            float skin = _controller != null ? _controller.skinWidth : 0.08f;
            return IndoorFloor.TryFind(_physics, new Vector3(from.x, ice, from.z), transform, _overlap, radius, skin, AnyDistance, false, out feet);
        }

        // The part of TryFindOpenSnow for a rider in a tunnel, or one who slides into it: from on the ground there. False when no
        // floor will do
        private bool TryFindInTunnel(Vector3 from, float radius, float skin, out Vector3 feet)
        {
            feet = from;
            Vector3 here = transform.position;
            TerrainGenerator terrain = _physics.Terrain;
            bool ends = IndoorZone.InTunnel(from);

            // Out at the far end: on the open snow there
            if (!ends && OpenSnow.TrySnowAt(from.x, from.z, from.y, _physics.GroundMask, out RaycastHit hit)
                && OpenSnow.IsOpen(terrain, hit.point, transform, _overlap, _trees, true) && !IndoorFloor.WallBetween(here, hit.point))
            {
                feet = IndoorFloor.Feet(hit, radius, skin);
                return true;
            }
            return IndoorFloor.TryFind(_physics, from, transform, _overlap, radius, skin, AnyDistance, false, out feet, true)
                || (InTunnel && IndoorFloor.TryFind(_physics, here, transform, _overlap, radius, skin, AnyDistance, false, out feet, true));
        }

        /// <summary>
        /// Where a run that is kept should be ridden on from (world): the last open snow ridden over. Where there
        /// is none for a long way (down the middle of the town's street, on the river's ice), where the rider is now (beside the ice, from on top of it): open snow
        /// is looked for near it when it comes to that. False when there is neither.
        /// </summary>
        public bool TryPlaceToRideOnFrom(out Vector3 at)
        {
            at = _lastOpenSnow;
            Vector3 here = transform.position;
            if (_hasOpenSnow && here.z - _lastOpenSnow.z < LongWithoutOpenSnow) return true;
            if (_physics == null || !_physics.IsGrounded || !(_physics.GroundIsTerrain || OnSignedFloor) || _physics.InCrevasse) return _hasOpenSnow;
            if (IndoorZone.Current != null || (_crashHandler != null && _crashHandler.IsDown)) return _hasOpenSnow;
            at = here;

            // From on top of the ice river on the bank beside the ice: a place is kept without its height, and on the ice's own it
            // would be the bed under it
            if (RideLevels.RiderLevel == RiverLevel.Top) at.x = RideLevels.BankX(_physics.Terrain, here.x, here.z);
            return true;
        }

        /// <summary>Every RiderRelocation.SafeEvery seconds of riding on open snow, remember where (StandOnOpenSnow's fallback).</summary>
        private void UpdateOpenSnow()
        {
            _openSnowTimer -= Time.deltaTime;
            if (_openSnowTimer > 0f) return;
            _openSnowTimer = RiderRelocation.SafeEvery;

            if (_physics == null || !_physics.IsGrounded || !_physics.GroundIsTerrain || _physics.InCrevasse) return;
            if (_physics.CurrentSpeedKmh < RiderRelocation.SafeMinKmh || _physics.CurrentGrindSurface != null) return;
            if (_crashHandler != null && (_crashHandler.IsInRagdoll || _crashHandler.IsRecovering)) return;
            if (_railController != null && _railController.IsGrinding) return;

            Vector3 at = transform.position;
            if (!OpenSnow.IsOpen(_physics.Terrain, at, transform, _overlap, _trees, false)) return;
            _lastOpenSnow = at;
            _hasOpenSnow = true;
        }

        /// <summary>
        /// Decision 6's watchdog: held up by something that is not snow (the ground ray misses but the
        /// controller stands on something) and moving less than RiderRelocation.HeldUpMove across the ground
        /// for RiderRelocation.HeldUpSeconds: slide them off onto open snow at recovery speed.
        /// </summary>
        private void CheckHeldUp()
        {
            bool held = _physics != null && !_physics.InCrevasse && !_physics.MovementLocked
                && !_physics.IsGrounded && _physics.Supported
                && (_crashHandler == null || (!_crashHandler.IsInRagdoll && !_crashHandler.IsRecovering))
                && (_railController == null || !_railController.IsGrinding);
            if (!held)
            {
                _heldUpTime = 0f;
                return;
            }

            Vector3 at = transform.position;
            if (_heldUpTime <= 0f) _heldUpFrom = at;
            _heldUpTime += Time.deltaTime;
            float moved = new Vector2(at.x - _heldUpFrom.x, at.z - _heldUpFrom.z).magnitude;
            if (moved >= RiderRelocation.HeldUpMove)
            {
                _heldUpTime = 0f;   // sliding along it: start counting again from here
                return;
            }
            if (!RiderRelocation.Stuck(_heldUpTime, moved)) return;

            _heldUpTime = 0f;
            if (StandOnOpenSnow(true)) _physics.SetSpeedAfterRecovery();
        }

        /// <summary>
        /// The watchdog in a building (IndoorRescue): under a metre in four seconds without braking, on the
        /// floor or not, and the rider is put on open floor ahead at recovery speed. A floor they could have
        /// ridden to first; when none is ahead, or that was tried a moment ago, one past what holds them.
        /// </summary>
        private void CheckHeldIndoors()
        {
            bool watching = IndoorZone.Current != null && _physics != null && !_physics.InCrevasse && !_physics.MovementLocked
                && (_input == null || !_input.IsBraking)
                && (_crashHandler == null || !_crashHandler.IsDown)
                && (_railController == null || !_railController.IsGrinding);
            Vector3 at = transform.position;
            if (!_indoorRescue.Tick(watching, at.x, at.z, Time.deltaTime)) return;

            float radius = _controller != null ? _controller.radius : RiderRelocation.BodyRadius;
            float skin = _controller != null ? _controller.skinWidth : 0.08f;
            bool again = _indoorRescue.Again;
            if ((again || !IndoorFloor.TryFind(_physics, at, transform, _overlap, radius, skin, AnyDistance, true, out Vector3 feet))
                && !IndoorFloor.TryFindAhead(_physics, transform, _overlap, radius, skin, again ? RescueFurther : 0f, out feet)) return;

            RelocateTo(feet, 0f);
            _physics.SetSpeedAfterRecovery();
            _indoorRescue.Rescued();
        }

        /// <summary>
        /// The watchdog on the mountain (OutdoorRescue): the board shows speed or pushes on something and the
        /// rider gets nowhere, whatever it is that holds them. They are put on open snow a little further down
        /// (SnowAhead), or on the deck or in the tunnel they are in past what stands there. Never back up the mountain.
        /// </summary>
        private void CheckHeldOutdoors()
        {
            bool watching = IndoorZone.Current == null && _physics != null && !_physics.InCrevasse && !_physics.MovementLocked
                && (_physics.IsGrounded || _physics.Supported) && _physics.CurrentGrindSurface == null
                && (_input == null || !_input.IsBraking)
                && (_crashHandler == null || !_crashHandler.IsDown)
                && (_railController == null || !_railController.IsGrinding);
            Vector3 at = transform.position;
            float speed = _physics != null ? _physics.CurrentSpeed : 0f;
            if (!_outdoorRescue.Tick(watching, at.x, at.z, speed, _crashHandler != null && _crashHandler.OnFace, Time.deltaTime)) return;

            float radius = _controller != null ? _controller.radius : RiderRelocation.BodyRadius;
            float skin = _controller != null ? _controller.skinWidth : 0.08f;
            float atLeast = _outdoorRescue.Again ? OutdoorRescue.FurtherMetres : 0f;
            Vector3 feet = at;
            bool tunnel = InTunnel;
            bool found = (tunnel || OnSignedFloor) && IndoorFloor.TryFindAhead(_physics, transform, _overlap, radius, skin, atLeast, out feet, tunnel);
            if (!found && !SnowAhead.TryFind(_physics, transform, _overlap, _trees, radius, skin, atLeast, out feet))
            {
                _outdoorRescue.TryLater();
                return;
            }

            RelocateTo(feet, 0f);
            _physics.SetSpeedAfterRecovery(OutdoorRescue.SpeedKmh);
            _outdoorRescue.Rescued();
        }

        // Public getters for other systems
        public float GetCurrentSpeed() => _physics?.CurrentSpeed ?? 0f;
        public float GetCurrentSpeedKmh() => _physics?.CurrentSpeedKmh ?? 0f;
        public bool IsGrounded() => _physics?.IsGrounded ?? true;
        public bool IsInRagdoll() => _crashHandler?.IsInRagdoll ?? false;
        public bool IsInvincible() => _crashHandler?.IsInvincible ?? false;
        public float GetAirTime() => _jumpController?.AirTime ?? 0f;

        /// <summary>
        /// IRecoverable implementation - reset player to a safe state.
        /// </summary>
        public void AttemptRecovery()
        {
            // Reset to last safe position, unless the game manager's recovery has gone back to the title:
            // the rider is at the start then, and the last safe place is far down a mountain that is gone
            GameManager game = GameManager.Instance;
            if (game == null || game.CurrentState != GameState.MainMenu) TeleportTo(_lastSafePosition, _lastSafeRotation);

            // Reset physics state
            if (_physics != null)
            {
                _physics.SetSpeedAfterRecovery();
            }

            // End any active tricks/combos
            if (_trickController != null)
            {
                SafeExecution.Try(() => _trickController.EndCombo(false), "RecoveryEndCombo");
            }

            // Deactivate until game restarts
            _isActive = false;

            Debug.Log("[PlayerController] Recovery complete - player reset to safe state");
        }
    }
}
