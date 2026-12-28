using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Powerups;
using Shredsquatch.Procedural;
using Shredsquatch.Throwing;
using Shredsquatch.Tricks;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Procedurally animates and dresses the rider. Builds a smooth body around the board and
    /// camera (RiderBody) and dresses it in the outfit picked in Settings (RiderOutfit), then poses
    /// it every frame from the physics, jump, trick, rail, crash, crevasse and throwing state via
    /// RiderPoseSolver. Owns the board's pose: edge lean, ollie, grab tweaks, skids and slides.
    /// The rider stands side-on, left foot forward, and after a landed half-turn rides switch
    /// (the mirror image) for as long as SnowboardPhysics.RidingSwitch says. On the snow bike
    /// (SetRide) BikePoseSolver poses the rider and BikeRig instead; the board goes on being posed,
    /// unseen, as the trails are laid from it.
    /// While the camera is in or right by the head (first person) the head, the torso and
    /// everything worn on them only cast shadows, so they never block the view; the chase view
    /// shows the whole rider. The gold skis go on the back while PowerupManager says the run
    /// holds them.
    /// </summary>
    /// <remarks>
    /// Hierarchy built at runtime:
    /// Player > RiderRig (hips: flips, wipeouts, balance) > CameraMount > camera holder,
    /// plus the board, the body parts and the outfit's sockets under RiderRig.
    /// </remarks>
    public partial class RiderAnimator : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Board model. Found by name (\"Snowboard\") or created when empty.")]
        [SerializeField] private Transform _board;
        [Tooltip("Transform the FirstPersonCamera rotates. Found automatically when empty.")]
        [SerializeField] private Transform _cameraHolder;

        // The toy rifle comes off the back once the arms are most of the way up. A snowball shows
        // in the hand once it is up, and a new one takes a moment to appear after each throw.
        private const float RifleDrawnWeight = 0.4f;
        private const float SnowballHeldWeight = 0.6f;
        private const float SnowballRegrowSeconds = 0.3f;

        /// <summary>
        /// The lit material every outfit copies (the board's own, so its shader is sure to be in
        /// the build), for the settings-page preview. Null until a rider has been built.
        /// </summary>
        public static Material OutfitTemplate { get; private set; }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OutfitTemplate = null;
        }

        // Gameplay state
        private SnowboardPhysics _physics;
        private PlayerInput _input;
        private JumpController _jump;
        private TrickController _tricks;
        private RailGrindController _rails;
        private CrashHandler _crash;
        private CrevasseWatcher _crevasse;
        private FirstPersonCamera _view;
        private GameManager _game;
        private PowerupManager _powerups;

        private RiderPoseSolver _solver;
        private BikePoseSolver _bikeSolver;
        private BikeRig _bike;
        private bool _onBike;
        private bool _bikeFailed;
        private DogSledPoseSolver _sledSolver;
        private PlayerDogSled _sled;            // the dogsled and its team; the solver stands on it
        private bool _onSled;
        private RiderBody _body;
        private RiderOutfit _outfit;
        private Material _template;
        private Material _ownBoardMaterial;     // made here when the scene has no board

        // Rig
        private Transform _rig;
        private Transform _cameraMount;

        // The flash while invincible after a wipeout
        private Renderer[] _flashRenderers;
        private bool _flashing;
        private bool _flashHidden;

        // Throwing
        private bool _aiming;
        private bool _shootsPellets;
        private float _sinceThrow = SnowballRegrowSeconds;
        private bool _outfitFailed;

        private void Awake()
        {
            _physics = GetComponent<SnowboardPhysics>();
            _input = GetComponent<PlayerInput>();
            _jump = GetComponent<JumpController>();
            _tricks = GetComponent<TrickController>();
            _rails = GetComponent<RailGrindController>();
            _crash = GetComponent<CrashHandler>();
            _crevasse = GetComponent<CrevasseWatcher>();
            _view = GetComponentInChildren<FirstPersonCamera>(true);
            _powerups = GetComponent<PowerupManager>();

            BuildRig();
            RefreshOutfit();
            ApplyPose(CurrentPose);
        }

        private void Start()
        {
            if (_jump != null)
            {
                _jump.OnJump += HandleJump;
                _jump.OnLand += HandleLand;
            }

            if (_physics != null)
            {
                _physics.OnHeadingCorrected += HandleHeadingCorrected;
                _physics.OnEdgeCatch += HandleEdgeCatch;
                _physics.OnMotionReset += HandleMotionReset;
                _physics.OnRelocated += HandleRelocated;
            }

            // Added to the rider after it was built
            if (_crevasse == null) _crevasse = GetComponent<CrevasseWatcher>();
            if (_powerups == null) _powerups = GetComponent<PowerupManager>();
            if (_powerups != null) _powerups.OnGoldSkis += HandleGoldSkis;

            _game = GameManager.Instance;
            if (_game != null)
            {
                _game.OnRunStarted += HandleRunReset;
                _game.OnReturnedToMenu += HandleRunReset;
            }

            GameSettings.Changed += RefreshOutfit;
            GearSettings.Changed += HandleGearChanged;

            // Head and torso hide by where the camera really is, not by which view was picked:
            // the switch glides, and the camera is still far off (or still in the head) at first
            if (_view != null)
            {
                _view.OnCameraAtHeadChanged += HandleCameraAtHead;
                HandleCameraAtHead(_view.CameraAtHead);
            }

            // The progress has loaded by now (and the skis, if a run already holds them, go on)
            RefreshOutfit();
        }

        private void OnDestroy()
        {
            if (_jump != null)
            {
                _jump.OnJump -= HandleJump;
                _jump.OnLand -= HandleLand;
            }

            if (_physics != null)
            {
                _physics.OnHeadingCorrected -= HandleHeadingCorrected;
                _physics.OnEdgeCatch -= HandleEdgeCatch;
                _physics.OnMotionReset -= HandleMotionReset;
                _physics.OnRelocated -= HandleRelocated;
            }

            if (_powerups != null) _powerups.OnGoldSkis -= HandleGoldSkis;

            if (_game != null)
            {
                _game.OnRunStarted -= HandleRunReset;
                _game.OnReturnedToMenu -= HandleRunReset;
            }

            GameSettings.Changed -= RefreshOutfit;
            GearSettings.Changed -= HandleGearChanged;
            if (_view != null) _view.OnCameraAtHeadChanged -= HandleCameraAtHead;

            if (_outfit != null) _outfit.RemoveGear();
            if (OutfitTemplate == _template) OutfitTemplate = null;
            if (_ownBoardMaterial != null) Destroy(_ownBoardMaterial);
        }

        private void LateUpdate()
        {
            if (_solver == null || _body == null) return;

            RiderPoseInput input = GatherInput();
            RiderPose pose = _onSled ? _sledSolver.Step(input, SledUnder, Time.deltaTime)
                : _onBike ? _bikeSolver.Step(input, Time.deltaTime) : _solver.Step(input, Time.deltaTime);
            if (_buried) StickOut(ref pose, Time.deltaTime);
            ApplyPose(pose);
            UpdateGear(pose);
            if (_outfit != null) _outfit.StepHat(Time.deltaTime);
            UpdateFlash();
        }

        /// <summary>
        /// Invincible after a wipeout, the body flashes (WipeoutRules.FlashHidden): every renderer on
        /// the rig is switched off for part of each flash. The renderers are gathered once as each
        /// flash starts, so gear put on since is included, and nothing is allocated per frame.
        /// </summary>
        private void UpdateFlash()
        {
            float since = _crash != null ? _crash.SinceControlsBack : -1f;
            bool hide = WipeoutRules.FlashHidden(since);
            if (since >= 0f && !_flashing)
            {
                _flashing = true;
                _flashRenderers = _rig.GetComponentsInChildren<Renderer>(true);
            }
            else if (since < 0f)
            {
                _flashing = false;
            }

            if (hide == _flashHidden || _flashRenderers == null) return;
            _flashHidden = hide;
            for (int i = 0; i < _flashRenderers.Length; i++)
            {
                if (_flashRenderers[i] != null) _flashRenderers[i].forceRenderingOff = hide;
            }
        }

        /// <summary>
        /// Stand the rider up, in the stance the physics rides in (regular at a run start), and
        /// cancel any animation in progress (run start).
        /// </summary>
        public void ResetPose()
        {
            if (_solver == null || _body == null) return;
            ResetSolvers();
            _buried = false;
            _aiming = false;
            _sinceThrow = SnowballRegrowSeconds;
            ApplyPose(CurrentPose);
            if (_outfit != null)
            {
                _outfit.SetGearState(false, false);
                _outfit.ResetHat();
            }
        }

        /// <summary>
        /// Hold the throwing arm up with a snowball in it (the toy soldier: the rifle up in both
        /// hands) for as long as aiming is true.
        /// </summary>
        public void SetAiming(bool aiming)
        {
            _aiming = aiming;
        }

        /// <summary>
        /// Swing the throwing arm once: a quick overarm throw, or for the toy soldier a short
        /// recoil of the rifle. Ignored in a wipeout.
        /// </summary>
        public void PlayThrow()
        {
            if (_solver == null) return;

            if (_onSled)
            {
                if (_shootsPellets) _sledSolver.Shoot();
                else _sledSolver.Throw();
            }
            else if (_onBike)
            {
                if (_shootsPellets) _bikeSolver.Shoot();
                else _bikeSolver.Throw();
            }
            else if (_shootsPellets) _solver.Shoot();
            else _solver.Throw();
            _sinceThrow = 0f;
        }

        /// <summary>
        /// Where snowballs and pellets leave from, in the world, as posed for this frame: the toy
        /// rifle's muzzle, else the throwing hand's release point (RiderPose.ReleasePoint: in front
        /// of the right shoulder along the look, where the overarm swing lets go), else the right
        /// mitten. Always a finite, sensible point, a wipeout and switch included.
        /// </summary>
        public Vector3 ThrowOrigin
        {
            get
            {
                if (_outfit != null && _outfit.TryGetMuzzle(out Vector3 muzzle)) return muzzle;
                if (_rig != null && _solver != null)
                {
                    Vector3 release = _rig.TransformPoint(CurrentPose.ReleasePoint);
                    if (IsFinite(release)) return release;
                }
                if (_body != null && _body.GloveRight != null) return _body.GloveRight.position;
                return _cameraMount != null ? _cameraMount.position : transform.position + Vector3.up * 1.4f;
            }
        }

        /// <summary>
        /// True once an outfit could not be built. The rider then wears the classic outfit for the
        /// rest of the session, whatever the settings say, so it throws snowballs, not pellets.
        /// </summary>
        public bool OutfitFailed => _outfitFailed;

        private RiderPose CurrentPose => _onSled ? _sledSolver.Pose : _onBike ? _bikeSolver.Pose : _solver.Pose;

        // Where the sled is this frame (PlayerDogSled goes first)
        private SledPlace SledUnder => _sled != null && _sled.IsShown ? _sled.Under : DogSledPoseSolver.Level;

        /// <summary>What the rider is drawn riding: the board where the bike could not be built.</summary>
        public RideKind Ride => _onSled ? RideKind.DogSled : _onBike ? RideKind.SnowBike : RideKind.Snowboard;

        /// <summary>Put the rider on the board, on the snow bike or behind a dog team, at once (RideSwitcher).</summary>
        public void SetRide(RideKind ride)
        {
            if (_solver == null || _outfit == null) return;
            bool bike = ride == RideKind.SnowBike && !_bikeFailed, sled = ride == RideKind.DogSled;
            if (bike == _onBike && sled == _onSled) return;
            if (sled && _sled == null) _sled = GetComponent<PlayerDogSled>();

            try
            {
                _bike.Show(bike);
            }
            catch (System.Exception ex)
            {
                _bikeFailed = true;
                bike = false;
                Debug.LogWarning("[RiderAnimator] Could not build the snow bike; riding the board: " + ex.Message);
                if (!_onBike && sled == _onSled) return;
            }

            _onBike = bike;
            _onSled = sled;
            _outfit.Ride = Ride;
            ResetSolvers();
            RefreshOutfit();
            ApplyPose(CurrentPose);
            _outfit.ResetHat();
            _flashing = false;      // the flash gathers what is worn anew
        }

        private void ResetSolvers()
        {
            _solver.Reset(RidingSwitch);
            _bikeSolver.Reset();
            _sledSolver.Reset();
        }

        private void HandleJump(float estimatedAirtime)
        {
            if (_onSled) return;        // no more than a hop: the sled brings the rider up with it
            if (_onBike) _bikeSolver.Jump();
            else _solver.Jump();
        }

        // The hat's pom-pom needs no knock of its own: it feels the head go down
        private void HandleLand(float airTime, bool wasClean)
        {
            if (_onSled) _sledSolver.Land(airTime);
            else if (_onBike) _bikeSolver.Land(airTime);
            else _solver.Land(airTime);
        }

        private void HandleHeadingCorrected(float deltaDegrees)
        {
            if (_onSled) return;        // the sled is drawn as it goes, and never backwards
            if (_onBike) _bikeSolver.CorrectHeading(deltaDegrees);
            else _solver.CorrectHeading(deltaDegrees);
        }

        private void HandleEdgeCatch()
        {
            if (_onSled) return;
            if (_onBike) _bikeSolver.EdgeCatch();
            else _solver.EdgeCatch();
        }

        private bool RidingSwitch => _physics != null && _physics.RidingSwitch;

        // A teleport (a run start, a respawn, an error recovery, a catch after falling through the
        // world) starts regular: stand that way at once, not with the board swinging round from switch
        private void HandleMotionReset()
        {
            if (_solver == null || _body == null) return;
            ResetSolvers();
            ApplyPose(CurrentPose);
            if (_outfit != null) _outfit.ResetHat();
        }

        // Put down a few metres off, which the hat would swing from as from a hard knock. The pose
        // carries on: a wipeout may still be getting up
        private void HandleRelocated()
        {
            if (_outfit != null) _outfit.ResetHat();
        }

        private void HandleGoldSkis(bool has)
        {
            if (_outfit != null) _outfit.ShowGoldSkis(has);
        }

        private void HandleCameraAtHead(bool atHead)
        {
            if (_outfit != null) _outfit.SetFirstPerson(atHead);
        }

        private void HandleRunReset()
        {
            // A new run, or back at the title: arms down with nothing in them, and a choice that
            // the last run's progress now allows is worn
            _buried = false;
            _aiming = false;
            _sinceThrow = SnowballRegrowSeconds;
            if (_crevasse == null) _crevasse = GetComponent<CrevasseWatcher>();
            RefreshOutfit();
            if (_outfit != null)
            {
                _outfit.SetGearState(false, false);
                _outfit.ResetHat();
            }
        }

        // Every frame while a colour is dragged: only another style is something to put on
        private void HandleGearChanged()
        {
            if (_outfit != null && _outfit.GearChanged) RefreshOutfit();
        }

        /// <summary>Wear what the settings say. Cheap when nothing changed.</summary>
        private void RefreshOutfit()
        {
            if (_outfit == null) return;

            GameManager game = GameManager.Instance;
            float best = game != null ? game.Progress.BestDistance : 0f;
            RiderSkinType skin = Cosmetics.Resolve(GameSettings.RiderSkin, best);
            ToyColorDefinition toy = Cosmetics.Toy(Cosmetics.Resolve(GameSettings.RiderColor));
            RiderLook look = _outfitFailed ? RiderLook.Classic : RiderOutfit.LookOf(skin);

            // Every settings change comes through here: an outfit that cannot be built must not
            // take the settings screen down with it
            try
            {
                _outfit.Wear(look, RiderOutfit.ToArt(toy.Plastic), RiderOutfit.ToArt(toy.Shade));
            }
            catch (System.Exception ex)
            {
                _outfitFailed = true;
                Debug.LogWarning("[RiderAnimator] Could not dress the rider as " + skin + "; riding in the classic outfit: " + ex.Message);
                WearClassic();
            }

            // Pose by what is worn: a toy soldier whose gear could not be built is dressed as the
            // classic rider, so it throws overarm instead of raising and recoiling a rifle it lacks
            _shootsPellets = _outfit.HasRifle;

            // Whatever is worn now carries the skis if the run holds them
            if (_powerups != null) _outfit.ShowGoldSkis(_powerups.HasGoldSkis);
        }

        private void WearClassic()
        {
            try
            {
                _outfit.Wear(RiderLook.Classic, ArtColor.Black, ArtColor.Black);
            }
            catch (System.Exception)
            {
                // The plain body is left as it is, without gear
                _outfit.RemoveGear();
            }
        }

        private RiderPoseInput GatherInput()
        {
            if (_buried) return BuriedInput();

            var state = new RiderPoseInput { Grounded = true, Rifle = _shootsPellets, HoldsHat = _outfit != null && _outfit.HoldsHat };

            if (_crash != null)
            {
                state.Crashed = _crash.IsInRagdoll;
                state.Recovering = _crash.IsRecovering;
                state.Wipeout = _crash.Phase;
                state.WipeoutProgress = _crash.PhaseProgress;
                state.Tumble = _crash.Tumble;
                state.SlideSpeed = _crash.SlideSpeed;
                state.GroundPitch = GroundPitch();
            }

            // The bike's skis lie along the snow
            if (_onBike) state.GroundPitch = GroundPitch();

            // A fall into a crevasse lasts until the run is reset, past the end of the run
            if (_crevasse != null) state.Falling = _crevasse.IsFalling;

            // Regular or switch, in every state: the stance outlasts the run's end
            state.Switch = RidingSwitch;

            // The head (and a raised arm) turn to where the camera looks. In first person the
            // camera hangs on the head's mount, which glides round after a half-turn
            // (RiderPose.ViewYaw): the look is passed relative to that mount, as last placed, so
            // the head follows the view through the glide. The chase camera is placed in the world
            // on its own, so its look is passed as seen from the rig.
            if (_view != null)
            {
                Vector3 seen = _rig.InverseTransformDirection(_view.AimRay.direction);
                state.LookFromView = !_view.ShowsChase;
                state.AimDirection = state.LookFromView
                    ? Quaternion.Euler(0f, -CurrentPose.ViewYaw, 0f) * seen
                    : seen;
            }

            // Outside a run (menus, the start countdown, game over) the gameplay systems stop
            // updating, so just stand there rather than freeze mid-move
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return state;
            }

            state.Aiming = _aiming;

            if (_physics != null)
            {
                state.Grounded = _physics.IsGrounded;
                state.SpeedKmh = _physics.CurrentSpeedKmh;
                state.Lean = _physics.LeanAngle;
            }

            if (_input != null)
            {
                // On the snow the carve's own steer (a deep carve holds its arc with the stick let go)
                state.Steer = _physics != null && state.Grounded ? _physics.CarveSteer : _input.SteerInput;
                state.Tucking = _input.IsTucking;
                state.Braking = _input.IsBraking;
            }

            // Spins only turn the rider after a launch, not when rolling off an edge, and the body
            // turns at the rate the trick controller spins the rider
            if (_tricks != null && _tricks.IsAirborne) state.Spin = _tricks.SpinRate;

            if (_jump != null)
            {
                state.Charging = _jump.IsCharging;
                state.Charge = _jump.ChargeProgress;
            }

            if (_tricks != null)
            {
                state.SwayRoll = _tricks.SwayRoll;
                state.Grab = _tricks.HeldGrab;
                state.Flipping = _tricks.IsFlipping;
                state.FlipAngle = _tricks.FlipRotation;
            }

            // Boxes are ridden on their deck; rails are triggers the rider passes through at snow
            // level, so a rail grind only shows while the board is down (not if it rolls off a crest)
            if (_rails != null && _rails.IsGrinding && (_rails.IsBoxGrinding || state.Grounded))
            {
                state.Grinding = true;
                state.OnBox = _rails.IsBoxGrinding;
                state.Balance = _rails.Balance;
                state.Grab = _input != null ? (GrabType)_input.GrabInput : GrabType.None;
            }

            return state;
        }

        // Degrees the snow under the board falls away ahead of the root (+ downhill), on the snow; 0 in the air
        private float GroundPitch()
        {
            if (_physics == null || !_physics.IsGrounded) return 0f;
            Vector3 normal = _physics.GroundNormal;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (normal.y < 0.05f || forward.sqrMagnitude < 1e-6f) return 0f;
            forward.Normalize();
            return Mathf.Atan2(Vector3.Dot(normal, forward), normal.y) * Mathf.Rad2Deg;
        }

        // The rifle on the back or in the hands, and the snowball held up ready
        private void UpdateGear(in RiderPose pose)
        {
            if (_outfit == null) return;

            _sinceThrow = Mathf.Min(_sinceThrow + Time.deltaTime, SnowballRegrowSeconds + 1f);
            bool playing = GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing;

            bool drawn = _shootsPellets && pose.AimWeight > RifleDrawnWeight;
            bool snowball = !_shootsPellets && playing && _aiming
                && pose.AimWeight > SnowballHeldWeight
                && _sinceThrow >= SnowballRegrowSeconds
                && (ProjectileThrower.Local == null || ProjectileThrower.Local.ReadyFraction >= 0.999f);
            _outfit.SetGearState(drawn, snowball, pose.RightHandFree);
            _outfit.SnowPitch = _onBike || _crash != null ? GroundPitch() : 0f;
        }

        private void BuildRig()
        {
            if (_cameraHolder == null)
            {
                if (_view != null)
                {
                    _cameraHolder = _view.transform;
                }
                else
                {
                    var anyCamera = GetComponentInChildren<Camera>(true);
                    if (anyCamera != null) _cameraHolder = anyCamera.transform;
                }
            }

            if (_board == null) _board = transform.Find("Snowboard");
            if (_board == null) _board = CreateBoard();

            // Fit the body to wherever the scene placed the eyes and the board
            float eyeHeight = _cameraHolder != null
                ? transform.InverseTransformPoint(_cameraHolder.position).y
                : 1.6f;
            eyeHeight = Mathf.Max(eyeHeight, RiderPoseSolver.HipHeight + RiderPoseSolver.NeckHeight);
            float boardHeight = transform.InverseTransformPoint(_board.position).y;

            // Board footprint, so a tipped board can be rested on a box deck by its edge
            Vector3 boardHalfSize = 0.5f * _board.localScale;
            var boardMesh = _board.GetComponent<MeshFilter>();
            if (boardMesh != null && boardMesh.sharedMesh != null)
            {
                boardHalfSize = Vector3.Scale(boardMesh.sharedMesh.bounds.extents, _board.localScale);
            }

            _solver = new RiderPoseSolver(eyeHeight, boardHeight, boardHalfSize.z, boardHalfSize.x);

            _bikeSolver = new BikePoseSolver(eyeHeight, new RiderPoseSolver(eyeHeight, boardHeight, boardHalfSize.z, boardHalfSize.x));

            _sledSolver = new DogSledPoseSolver(eyeHeight, new RiderPoseSolver(eyeHeight, boardHeight, boardHalfSize.z, boardHalfSize.x));

            _rig = new GameObject("RiderRig").transform;
            _rig.gameObject.layer = gameObject.layer;
            _rig.SetParent(transform, false);

            _cameraMount = new GameObject("CameraMount").transform;
            _cameraMount.gameObject.layer = gameObject.layer;
            _cameraMount.SetParent(_rig, false);

            if (_cameraHolder != null)
            {
                _cameraHolder.SetParent(_cameraMount, false);
                _cameraHolder.localPosition = Vector3.zero;
            }

            _board.SetParent(_rig, false);

            // Every outfit copies the board's material, so the body renders with whatever
            // pipeline the scene uses; the body wears it until the first outfit goes on
            Material boardMaterial = null;
            var boardRenderer = _board.GetComponent<Renderer>();
            if (boardRenderer != null) boardMaterial = boardRenderer.sharedMaterial;
            _template = boardMaterial;
            if (_template != null)
            {
                OutfitTemplate = _template;
                GearLook.Template = _template;
            }

            _body = new RiderBody(_rig, _board, boardMaterial);
            bool firstPerson = _view == null || _view.CameraAtHead;
            _outfit = new RiderOutfit(_body, _template, firstPerson);
            _bike = new BikeRig(_rig, _template);
        }

        private Transform CreateBoard()
        {
            _ownBoardMaterial = ProceduralRig.CreateMaterial(null, new Color(0.1f, 0.1f, 0.15f));
            Transform board = ProceduralRig.CreatePart("Snowboard", PrimitiveType.Cube, transform, _ownBoardMaterial);
            board.localPosition = new Vector3(0f, 0.05f, 0f);
            board.localScale = new Vector3(RiderProportions.BoardWidth, RiderProportions.BoardThickness, RiderProportions.BoardLength);
            return board;
        }

        private void ApplyPose(in RiderPose pose)
        {
            _rig.localPosition = pose.RigPosition;
            _rig.localRotation = pose.RigRotation;

            _cameraMount.localPosition = pose.CameraPosition;
            _cameraMount.localRotation = pose.CameraRotation;

            _board.localPosition = pose.BoardPosition;
            _board.localRotation = pose.BoardRotation;

            if (_onBike) _bike.Place(_bikeSolver.Bike);
            _body.Place(pose);
        }

        private static bool IsFinite(Vector3 v)
        {
            return !float.IsNaN(v.x) && !float.IsInfinity(v.x)
                && !float.IsNaN(v.y) && !float.IsInfinity(v.y)
                && !float.IsNaN(v.z) && !float.IsInfinity(v.z);
        }
    }
}
