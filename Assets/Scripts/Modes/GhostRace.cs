using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;
using Shredsquatch.UI;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The race against the ghost (GameMode.Ghost): the rider's best recorded run ridden beside them. Only
    /// its pace is raced: how far down the mountain it was after as many seconds. Where it rides across
    /// the slope, and on what ground, is this run's: beside the rider, on whichever side has room
    /// (GhostSide), in sight and never on top of them (GhostPlace), over the snow and off the jumps that
    /// are there (GhostFlight), and through everything else. The HUD reads the true gap from Standing.
    /// </summary>
    [DefaultExecutionOrder(10)]     // after the rider has been posed, before the camera moves (20)
    public class GhostRace : MonoBehaviour
    {
        private const float LookAroundSeconds = 0.12f;  // how often it looks for room beside the rider, and for jumps
        private const float RoomAhead = 13f;            // it wants room this far further down as well (m)
        private const float RoomRadius = 1.1f;          // m round it that must be clear of rock
        private const float SnapMetres = 12f;           // the rider moved this far in a frame: put somewhere else

        private const float HeadingRate = 5f;           // 1/s: the view swinging round
        private const float BodyMiddle = 0.9f;          // m over its feet
        private const float ViewShare = 0.85f;          // of half the view's height, for keeping it in from the bottom

        private const float ProbeOver = (float)GhostFlight.MostStepUp + 0.1f;   // decks are looked for from here over it
        private const float ProbeDown = 30f;
        private const float MinDeckUp = 0.5f;           // steeper than this is a wall
        private const float CrevasseDepth = 1.5f;       // snow this far under where the slope should be is a hole in it

        private const float HopHeight = 2f;             // what a plain jump gains, before the ramp's own (m)
        private const float MostYaw = 40f, YawRate = 8f;
        private const float MostPitch = 45f, TiltRate = 10f;
        private const float BoardHalf = 0.45f;          // where the snow is felt for the board's tilt across (m)

        private readonly GhostStanding _standing = new GhostStanding();
        private readonly GhostPlace _place = new GhostPlace();
        private readonly GhostSide _side = new GhostSide();
        private readonly GhostFlight _flight = new GhostFlight();
        private readonly Collider[] _near = new Collider[24];

        private Transform _rider;
        private SnowboardPhysics _physics;
        private FirstPersonCamera _view;
        private TerrainGenerator _terrain;
        private GhostRider _figure;
        private GhostTape _tape;
        private bool _failed;
        private bool _snap = true;
        private bool _sayWon;       // the win has still to be announced

        private int _groundMask;
        private int _triggerMask;
        private Vector3 _lastRider;
        private Vector3 _at;
        private float _heading;
        private float _yaw, _pitch, _roll;
        private float _lookIn;
        private float _lure;
        private RampZone _ramp;
        private float _rampZ;

        public static GhostRace Instance { get; private set; }

        /// <summary>A run is being raced: the mode is on, and there is a tape to race.</summary>
        public bool IsRacing { get; private set; }

        /// <summary>How the race stands, while IsRacing.</summary>
        public GhostStanding Standing => _standing;

        /// <summary>The run being raced, or null.</summary>
        public GhostTape Tape => _tape;

        /// <summary>The figure is on the slope.</summary>
        public bool IsShown => _figure != null && _figure.IsVisible;

        /// <summary>Where the figure stands (world), while IsShown.</summary>
        public Vector3 Position => _at;

        /// <summary>The figure's triangles, 0 before it is made.</summary>
        public int FigureTriangles => _figure != null ? _figure.Triangles : 0;

        /// <summary>
        /// Whether something big stands within radius of a place: world x, course z, metres. The ghost
        /// goes to the other side of the rider rather than ride through a cliff. Null: nothing does.
        /// </summary>
        public Func<float, float, float, bool> Blocked { get; set; }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            _groundMask = LayerMask.GetMask("Ground");
            _triggerMask = LayerMask.GetMask("Ignore Raycast");
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnRunStarted += HandleRunStarted;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            CourseOrigin.Shifted -= HandleShifted;
            if (GameManager.Instance != null) GameManager.Instance.OnRunStarted -= HandleRunStarted;
            _figure?.Destroy();
            _figure = null;
        }

        public void SetPlayer(GameObject player)
        {
            _rider = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _view = player != null ? player.GetComponentInChildren<FirstPersonCamera>(true) : null;
            _snap = true;
        }

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        // The world moved: what is remembered of it goes with it
        private void HandleShifted(Vector3 delta)
        {
            _at += delta;
            _lastRider += delta;
            _flight.Shift(delta.y);
            if (_figure != null) _figure.Root.position += delta;
        }

        private void HandleRunStarted()
        {
            GameManager gm = GameManager.Instance;
            IsRacing = false;
            _tape = null;
            _snap = true;
            _sayWon = false;
            _standing.Reset();
            _side.Reset();
            if (_figure != null) _figure.SetVisible(false);
            if (gm == null || gm.CurrentMode != GameMode.Ghost) return;

            // Held for the whole run: a better one recorded at its end is the next run's to race
            _tape = gm.BestTape;
            IsRacing = _tape != null;
            if (IsRacing) Dress(gm);
        }

        // A figure that cannot be made costs the figure: the gap is on the HUD all the same
        private void Dress(GameManager gm)
        {
            if (_failed) return;
            try
            {
                if (_figure == null) _figure = GhostRider.Create(transform);
                if (_figure == null)
                {
                    _failed = true;
                    return;
                }
                _figure.Dress(RiderOutfit.LookOf(Cosmetics.Resolve(GameSettings.RiderSkin, gm.Progress.BestDistance)), GearSettings.Hat,
                    new RiderClothes(GearSettings.Jacket, GearSettings.Pants));
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        private void Fail(Exception ex)
        {
            _failed = true;
            Debug.LogWarning("[GhostRace] The ghost cannot be shown; the race goes on without it: " + ex.Message);
            if (_figure != null) _figure.SetVisible(false);
        }

        private void LateUpdate()
        {
            GameManager gm = GameManager.Instance;
            if (!IsRacing || gm == null) return;

            // Under a pause it waits where it is; over the results and the title there is no race
            if (gm.CurrentState == GameState.Paused) return;
            if (gm.CurrentState != GameState.Playing || gm.CurrentMode != GameMode.Ghost)
            {
                if (_figure != null) _figure.SetVisible(false);
                if (gm.CurrentState == GameState.MainMenu) IsRacing = false;
                return;
            }

            float dt = Time.deltaTime;
            double seconds = gm.CurrentRun.RunSeconds;
            Announce(_standing.Step(_tape, seconds, gm.RunMetres, dt));
            if (_sayWon) AnnounceWin();

            if (_failed || _figure == null || _rider == null) return;
            if (_standing.Presence <= 0.0)
            {
                _figure.SetVisible(false);
                return;
            }

            try
            {
                Ride(seconds, dt);
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        private void Ride(double seconds, float dt)
        {
            Vector3 rider = _rider.position;
            if ((rider - _lastRider).sqrMagnitude > SnapMetres * SnapMetres) _snap = true;
            _lastRider = rider;
            if (_snap)
            {
                _place.Reset();
                _flight.Reset();
                _figure.Reset();
                _heading = RiderHeading();
                _lure = 0f;
                _lookIn = 0f;
                _ramp = null;
            }

            double gap = _standing.GapMetres;
            float speed = (float)_tape.SpeedAt(seconds);
            LookAround(rider, gap, dt);

            GhostView view = SeenFrom(rider, dt);
            _place.Step(gap, view, _side.Across + _lure, rider.x, speed, dt);

            Vector3 last = _at;
            _at.x = rider.x + (float)_place.Across;
            _at.z = rider.z + (float)_place.Ahead;
            if (_snap) last = new Vector3(_at.x, rider.y, _at.z);

            float snow = SnowAt(_at.x, _at.z, rider.y);
            float height = _snap ? rider.y : (float)_flight.Height;
            _flight.Step(Floor(height, snow), _snap ? 0.0 : JumpHere(last), dt);
            _at.y = (float)_flight.Drawn;

            if (_flight.TookOff) _figure.Jump();
            if (_flight.Landed) _figure.Land((float)_flight.AirTime);

            Quaternion facing = Facing(last, dt, out float turnRate);
            _figure.SetSolid((float)(GhostGap.Solid(gap) * _standing.Presence));
            _figure.Step(_at, facing, speed * 3.6f, turnRate, _flight.Grounded, dt);
            _figure.SetVisible(true);
            _snap = false;
        }

        #region Its place

        private float RiderHeading()
        {
            Vector3 way = _physics != null ? _physics.Velocity : Vector3.zero;
            way.y = 0f;
            if (way.sqrMagnitude < 4f) way = _rider.forward;
            return Mathf.Atan2(way.x, way.z);
        }

        /// <summary>
        /// The view, in the plane: the camera's own shape, from behind the rider or from their eyes. Behind
        /// the rider it follows the camera round, unless it looks back up the slope.
        /// </summary>
        private GhostView SeenFrom(Vector3 rider, float dt)
        {
            Camera camera = _view != null ? _view.ViewCamera : null;
            bool chase = _view != null && _view.ShowsChase;

            float heading = RiderHeading();
            float down = 0f, half = 37f * Mathf.Deg2Rad, aspect = 1.6f, over = 1.6f, back = 0f, right = 0f;
            if (chase)
            {
                // As the view places itself, not from where the camera is: that is still last frame's place
                back = _view.ChaseBehind;
                right = _view.ChaseAside;
            }
            if (camera != null)
            {
                Vector3 look = camera.transform.forward;
                if (chase && look.z > 0f) heading = Mathf.Atan2(look.x, look.z);
                down = Mathf.Asin(Mathf.Clamp(-look.y, -1f, 1f));
                half = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
                aspect = camera.aspect;
                over = camera.transform.position.y - rider.y;
            }
            float turned = Mathf.DeltaAngle(_heading * Mathf.Rad2Deg, heading * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            _heading += turned * (1f - Mathf.Exp(-HeadingRate * dt));

            float ghostFeet = _snap ? rider.y : (float)_flight.Height;
            return new GhostView
            {
                Back = back,
                Right = right,
                TanHalfAcross = Mathf.Tan(half) * aspect,
                Heading = _heading,
                Over = rider.y + over - (ghostFeet + BodyMiddle),
                TanDown = Mathf.Tan(Mathf.Clamp(down + half * ViewShare, 0f, 1.4f))
            };
        }

        /// <summary>A few times a second: is there room beside the rider, and is there a jump coming?</summary>
        private void LookAround(Vector3 rider, double gap, float dt)
        {
            _lookIn -= dt;
            if (_lookIn > 0f) return;
            float since = LookAroundSeconds - _lookIn;
            _lookIn = LookAroundSeconds;

            float z = rider.z + (float)(_snap ? GhostGap.Drawn(gap) : _place.Ahead);
            _side.Step(HasRoom(rider, -(float)GhostSide.Beside, z), HasRoom(rider, (float)GhostSide.Beside, z), since);
            _lure = JumpAhead(rider.x + (float)_side.Across, z);
        }

        private bool HasRoom(Vector3 rider, float across, float z)
        {
            float x = rider.x + across;
            for (int i = 0; i < 2; i++)
            {
                float at = z + i * RoomAhead;
                if (Blocked != null && Blocked(x, (float)CourseOrigin.CourseZ(at), RoomRadius)) return false;
                if (_terrain == null || !_terrain.TryGetSurfaceHeight(x, at, out float there)) continue;
                if (!_terrain.TryGetSurfaceHeight(rider.x, at, out float here)) continue;
                if (Mathf.Abs(there - here) > GhostSide.MostStep) return false;
            }
            return true;
        }

        #endregion

        #region The ground and the jumps

        /// <summary>The snow under a place, as it would be with no crevasse in it: a ghost goes over those.</summary>
        private float SnowAt(float x, float z, float fallback)
        {
            if (_terrain == null) return fallback;
            if (!_terrain.TryGetSurfaceHeight(x, z, out float snow)) return _terrain.GroundHeightAt(x, z);
            if (CourseMap.SectionAt(CourseOrigin.CourseZ(z)) != CourseSection.Glacier) return snow;
            float slope = _terrain.ModelledGroundHeight(x, z);
            return slope - snow > CrevasseDepth ? slope : snow;
        }

        /// <summary>The snow, or a deck, a floor or a roof the ghost is already level with.</summary>
        private float Floor(float height, float snow)
        {
            bool any = Physics.Raycast(new Vector3(_at.x, height + ProbeOver, _at.z), Vector3.down, out RaycastHit hit, ProbeDown,
                _groundMask, QueryTriggerInteraction.Ignore) && hit.normal.y > MinDeckUp;
            return (float)GhostFlight.Floor(height, snow, any, any ? hit.point.y : 0.0);
        }

        /// <summary>How high it is thrown (m) by a lip it went over since it was last there, or 0.</summary>
        private float JumpHere(Vector3 last)
        {
            if (!_flight.Grounded)
            {
                _ramp = null;
                return 0f;
            }

            Vector3 here = new Vector3(_at.x, last.y, _at.z);
            if (_ramp == null)
            {
                _ramp = RampAt(here);
                if (_ramp != null) _rampZ = _ramp.transform.InverseTransformPoint(last).z;
            }
            if (_ramp == null) return 0f;

            Vector3 local = _ramp.transform.InverseTransformPoint(here);
            float from = _rampZ;
            _rampZ = local.z;
            RampZone ramp = _ramp;
            if (local.z >= ramp.LipLocalZ) _ramp = null;
            if (!GhostRamps.Crosses(from, local.z, ramp.LipLocalZ, local.x, ramp.DeckHalfWidth)) return 0f;
            return (float)GhostFlight.JumpHeight(HopHeight, JumpController.BonusOf(ramp.Ramp) + ramp.ExtraLaunchHeight);
        }

        private RampZone RampAt(Vector3 place)
        {
            int count = Physics.OverlapSphereNonAlloc(place + Vector3.up * 0.5f, 0.5f, _near, _triggerMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (_near[i].TryGetComponent(out RampZone zone)) return zone;
            }
            return null;
        }

        /// <summary>The way across to the next jump's middle, when it is close enough to edge over to.</summary>
        private float JumpAhead(float x, float z)
        {
            const float ahead = (float)GhostRamps.LureAhead;
            const float across = (float)GhostRamps.MostLure;
            float y = _snap ? _rider.position.y : (float)_flight.Height;
            int count = Physics.OverlapBoxNonAlloc(new Vector3(x, y - ahead * 0.15f, z + ahead * 0.5f), new Vector3(across, 9f, ahead * 0.5f),
                _near, Quaternion.identity, _triggerMask, QueryTriggerInteraction.Collide);

            float nearest = float.MaxValue, lure = 0f;
            for (int i = 0; i < count; i++)
            {
                // Off a cliff's edge it goes anyway, wherever it is
                if (!_near[i].TryGetComponent(out RampZone zone) || zone.AutoLaunch) continue;
                Vector3 lip = zone.transform.TransformPoint(new Vector3(0f, 0f, zone.LipLocalZ));
                if (lip.z < z || lip.z >= nearest) continue;
                nearest = lip.z;
                lure = (float)GhostRamps.Lure(lip.x - x);
            }
            return lure;
        }

        #endregion

        /// <summary>The way it goes, laid along the snow and across it; level out in the air.</summary>
        private Quaternion Facing(Vector3 last, float dt, out float turnRate)
        {
            turnRate = 0f;
            float yaw = 0f, pitch = 0f, roll = 0f;
            Vector3 way = _at - last;
            float run = Mathf.Sqrt(way.x * way.x + way.z * way.z);
            bool moves = !_snap && dt > 0f && run > 0.01f && way.z > 0f;
            if (moves)
            {
                yaw = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -MostYaw, MostYaw);
                if (_flight.Grounded) pitch = Mathf.Clamp(-Mathf.Atan2(way.y, run) * Mathf.Rad2Deg, -MostPitch, MostPitch);
            }
            else if (!_snap)
            {
                yaw = _yaw;
                pitch = _pitch;
            }
            if (_flight.Grounded && _terrain != null
                && _terrain.TryGetSurfaceHeight(_at.x - BoardHalf, _at.z, out float left)
                && _terrain.TryGetSurfaceHeight(_at.x + BoardHalf, _at.z, out float right)
                && Mathf.Abs(0.5f * (left + right) - _at.y) < 0.3f)
            {
                roll = Mathf.Clamp(Mathf.Atan2(right - left, 2f * BoardHalf) * Mathf.Rad2Deg, -MostPitch, MostPitch);
            }

            float was = _yaw;
            float turn = _snap ? 1f : 1f - Mathf.Exp(-YawRate * dt);
            float tilt = _snap ? 1f : 1f - Mathf.Exp(-TiltRate * dt);
            _yaw = Mathf.Lerp(_yaw, yaw, turn);
            _pitch = Mathf.Lerp(_pitch, pitch, tilt);
            _roll = Mathf.Lerp(_roll, roll, tilt);
            if (!_snap && dt > 0f) turnRate = (_yaw - was) / dt;
            return Quaternion.Euler(_pitch, _yaw, _roll);
        }

        private void Announce(GhostNews news)
        {
            if (news == GhostNews.None) return;
            if (news == GhostNews.Beaten) _sayWon = true;
            HUDController hud = HUDController.Instance;
            if (hud == null) return;

            switch (news)
            {
                case GhostNews.RiderPassed:
                    hud.AnnounceAs(AnnounceSource.Course, GhostText.RiderPassed, null, GhostText.BannerSeconds, UiFactory.ToColor(UI.Layout.UiColors.Safe));
                    break;
                case GhostNews.GhostPassed:
                    hud.AnnounceAs(AnnounceSource.Course, GhostText.GhostPassed, null, GhostText.BannerSeconds, UiFactory.ToColor(UI.Layout.UiColors.Warning));
                    break;
            }
        }

        /// <summary>
        /// The win is said once, and waits for whatever line is up: the HUD's own "NEW BEST!" comes at the
        /// same place when the tape is of the best run there was.
        /// </summary>
        private void AnnounceWin()
        {
            HUDController hud = HUDController.Instance;
            if (hud == null || hud.IsAnnouncing) return;
            _sayWon = !hud.AnnounceAs(AnnounceSource.Course, GhostText.Won, GhostText.WonSubtitle, GhostText.BannerSeconds,
                UiFactory.ToColor(UI.Layout.UiColors.Gold));
        }
    }
}
