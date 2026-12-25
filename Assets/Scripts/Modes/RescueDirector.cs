using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.UI;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Ski Rescue (GameMode.Rescue). Somebody lies hurt further down, under a column of orange smoke, on a
    /// sled the patrol has packed. Riding close by hooks the sled on, and it follows the rider's own path down
    /// to the patrol's hut or the Alpine Lodge; then there is somebody else. A wreck with the sled on ends
    /// the run (RunEndReason.PatientHurt), and how far short of the lodge it was is the headline. RescueRun has
    /// the rules, RescuePlan the places, SledTow the sled's way; this finds the ground for them, moves what is
    /// seen and tells the rest of the game (RescueEvents).
    /// </summary>
    [DefaultExecutionOrder(12)]     // after the rider has been posed, before the camera moves (20)
    public class RescueDirector : MonoBehaviour
    {
        /// <summary>A sled in tow takes this much of the board's top speed.</summary>
        public const float TowSpeed = 0.9f;

        /// <summary>A wreck with the sled on: at least and at most this long before the results.</summary>
        public const float HurtSeconds = 1.3f, MostHurtSeconds = 2.8f;

        private const int SpotsPerFrame = 4;            // looked at, each a few rays and overlaps
        private const float NearestSpot = 60f;          // no skier appears nearer ahead than this (m)
        private const float LodgeWithin = 300f;         // the hut and its flags go up this far ahead
        private const float HutBy = 110f;               // ...and no hut is put up nearer than this
        private const float ClearOf = 45f;              // the last site is this far behind before the next (m)
        private const float HideBehind = 70f;           // what lies further back than this is put away (m)
        private const float TickWithin = 160f;          // further off than this nobody moves
        private const float RampClear = 20f;            // nobody lies in a kicker's landing (m)

        private const float PatrollerCalls = 95f, PatientCalls = 45f;   // m to the skier
        private const float BigAir = 0.85f, AirLineEvery = 9f;          // s in the air, s between lines about it
        private const float CheerSeconds = 5f;

        // Beside the line for the hut: across from the rider's line, down from the drop line
        private static readonly float[] HutAcross = { 16f, -16f, 21f, -21f, 27f, -27f, 34f, -34f };
        private static readonly float[] HutAlong = { 5f, 11f, 18f };
        private static readonly float[] GreeterAcross = { 8f, -8f, 11f, -11f, 15f, -15f };

        /// <summary>Who gets hurt, in turns. All of them lie down well (NpcArt.LiesFlat).</summary>
        private static readonly NpcArchetype[] Patients =
        {
            NpcArchetype.OldTimer, NpcArchetype.PowderBro, NpcArchetype.LodgeSnob, NpcArchetype.HotDogger,
            NpcArchetype.RetroRacer, NpcArchetype.Instructor, NpcArchetype.Rival
        };

        private enum SledAt { Nowhere, Site, Path }

        private readonly RescueRun _run = new RescueRun();
        private readonly SledTow _tow = new SledTow();
        private readonly NpcBodyCache _bodies = new NpcBodyCache();
        private readonly Collider[] _near = new Collider[24];
        private readonly List<TreeLineTree> _trees = new List<TreeLineTree>();

        private Transform _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private CrevasseWatcher _crevasses;
        private CharacterController _body;
        private FirstPersonCamera _camera;
        private TerrainGenerator _terrain;
        private GameManager _manager;

        // What is seen, made once a rescue is ridden
        private Transform _world;
        private RescueSled _sled;
        private RescueSite _site;
        private RescueHut _hut;
        private RescueFigure _patroller;
        private RescueSmoke _smoke;
        private int _made;

        private bool _on;
        private bool _failed;       // the mode itself: a plain run from then on
        private bool _bare;         // only what is seen: the rules and the HUD go on
        private bool _fresh;        // the rider was put somewhere: no way was ridden there
        private double _lastX, _lastZ;
        private float _gap = 0.1f;  // the feet over the snow
        private float _startLineIn;

        private int _spot;
        private double _clearFrom;  // course z from which the next skier may be put up
        private SledAt _sledAt;
        private SledPose _standing;
        private double _siteZ;
        private bool _siteUp;
        private float _siteSide = 1f;
        private bool _patrollerCalled, _patientCalled;

        private bool _flagsUp, _lodgeDone;
        private int _hutSpot;
        private float _lineX;
        private double _lineZ;
        private bool _greeting;     // the patroller waits at the line, not at the site

        private float _hurtFor = -1f;
        private float _nextAirLine;
        private float _reliefUntil;
        private int _lines;         // turns taken by what is said

        public static RescueDirector Instance { get; private set; }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        /// <summary>A rescue is being ridden.</summary>
        public bool IsOn => _on;

        /// <summary>How it stands, while IsOn.</summary>
        public RescueRun Run => _run;

        /// <summary>The sled's way behind the rider.</summary>
        public SledTow Tow => _tow;

        /// <summary>How far to the side of the rider the waiting skier is (m, + to the right).</summary>
        public float SkierAside => _run.Placed && _rider != null ? (float)_run.SiteX - _rider.position.x : 0f;

        /// <summary>The sled, the site, the hut and the smoke, or null before they are made (for tests).</summary>
        public RescueSled Sled => _sled;
        public RescueSite Site => _site;
        public RescueHut Hut => _hut;
        public RescueSmoke Smoke => _smoke;
        public RescueFigure Patroller => _patroller;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            _manager = GameManager.Instance;
            if (_manager == null) return;
            _manager.OnRunStarted += HandleRunStarted;
            _manager.OnReturnedToMenu += HandleReturnedToMenu;
            _manager.OnRunKept += HandleRunKept;
            _manager.OnRunContinued += HandleRunContinued;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            CourseOrigin.Shifted -= HandleShifted;
            if (_manager != null)
            {
                _manager.OnRunStarted -= HandleRunStarted;
                _manager.OnReturnedToMenu -= HandleReturnedToMenu;
                _manager.OnRunKept -= HandleRunKept;
                _manager.OnRunContinued -= HandleRunContinued;
            }
            SetPlayer(null);
            _bodies.Clear();
            _sled?.Dispose();
        }

        public void SetPlayer(GameObject player)
        {
            if (_crash != null) _crash.OnRagdollStart -= HandleWreck;
            if (_physics != null)
            {
                _physics.OnMotionReset -= HandleRelocated;
                _physics.OnRelocated -= HandleRelocated;
            }

            _rider = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            _crevasses = player != null ? player.GetComponent<CrevasseWatcher>() : null;
            _body = player != null ? player.GetComponent<CharacterController>() : null;
            _camera = player != null ? player.GetComponentInChildren<FirstPersonCamera>(true) : null;
            _fresh = true;

            if (_crash != null) _crash.OnRagdollStart += HandleWreck;
            if (_physics != null)
            {
                _physics.OnMotionReset += HandleRelocated;
                _physics.OnRelocated += HandleRelocated;
            }
        }

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        // The world moved: all of it that stands goes along. The rules and the sled's path are kept on the course
        private void HandleShifted(Vector3 delta)
        {
            _sled?.Shift(delta);
            _site?.Shift(delta);
            _hut?.Shift(delta);
            if (_patroller != null) _patroller.Root.position += delta;
        }

        private void HandleRelocated()
        {
            _fresh = true;
        }

        private void HandleReturnedToMenu()
        {
            Stop();
        }

        private void HandleRunStarted()
        {
            Stop();
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentMode != GameMode.Rescue || _failed || _rider == null || _physics == null) return;

            _run.Reset();
            _on = true;
            _fresh = true;
            _startLineIn = 1.2f;
            _spot = 0;
            _clearFrom = double.NegativeInfinity;
            _nextAirLine = 0f;
            _lines = Mathf.Abs(_terrain != null ? _terrain.Seed : 0) % 97;
        }

        // A patient hurt is the end of the run, and it was that already a moment before the results
        private void HandleRunKept(KeptRun run)
        {
            if (!_on) return;
            run.RescueLeg = _run.Leg.Index;
            if (_run.State != RescueState.Hurt || run.Over) return;
            run.Over = true;
            run.EndReason = RunEndReason.PatientHurt;
        }

        // The skiers brought in are the run's. Nobody is on the sled any more: whoever was waits further down
        private void HandleRunContinued(KeptRun run)
        {
            if (!_on) return;
            _startLineIn = 0f;
            Vector3 rider = _rider.position;
            _run.Restore(run.Stats.Rescued, run.RescueLeg, run.Stats.RescueScore, rider.x, CourseOrigin.CourseZ(rider.z));
            _fresh = true;
            Count(_manager.CurrentRun);
        }

        /// <summary>No rescue any more: nothing in tow, nothing standing on the mountain.</summary>
        private void Stop()
        {
            _on = false;
            LetGo();
            _tow.Release();
            _hurtFor = -1f;
            _reliefUntil = 0f;
            _sledAt = SledAt.Nowhere;
            _siteUp = false;
            _greeting = false;
            ClearLodge();
            _sled?.SetVisible(false);
            _site?.SetVisible(false);
            _patroller?.SetVisible(false);
            if (_smoke != null) _smoke.Clear();
        }

        // The board and the view are the rider's own again
        private void LetGo()
        {
            if (_physics != null) _physics.SetSpeedScale(SpeedSource.Tow, 1f);
            if (_camera != null) _camera.SetTowing(false);
        }

        private void Fail(Exception ex)
        {
            _failed = true;
            Debug.LogWarning("[RescueDirector] No ski rescue for the rest of the session: " + ex.Message);
            Stop();
        }

        private void LateUpdate()
        {
            GameManager gm = GameManager.Instance;
            if (!_on || gm == null || _rider == null) return;
            if (gm.CurrentState != GameState.Playing) return;   // under a pause and the results all of it stays where it is

            float dt = Time.deltaTime;
            try
            {
                Ride(gm, dt);
            }
            catch (Exception ex)
            {
                Fail(ex);
                return;
            }

            if (_bare || !_on) return;
            try
            {
                Show(dt);
            }
            catch (Exception ex)
            {
                _bare = true;
                Debug.LogWarning("[RescueDirector] The rescue cannot be shown; it goes on without the sled: " + ex.Message);
                _sled?.SetVisible(false);
                _site?.SetVisible(false);
                _patroller?.SetVisible(false);
            }
        }

        #region The rescue

        private void Ride(GameManager gm, float dt)
        {
            Vector3 rider = _rider.position;
            double x = rider.x, z = CourseOrigin.CourseZ(rider.z);
            double feet = CourseOrigin.CourseY(rider.y - Gap());

            if (_fresh)
            {
                _fresh = false;
                _lastX = x;
                _lastZ = z;

                // On the rope the sled is behind them again at once. After a wreck it lies where it is, and one
                // that was brought in is not dragged along
                if (_sledAt == SledAt.Path && _run.State == RescueState.Searching) PutSledAway();
                if (_run.State != RescueState.Hurt) _tow.Reset(x, feet, z, _rider.eulerAngles.y * Mathf.Deg2Rad, Drop(rider));
            }

            if (_startLineIn > 0f)
            {
                _startLineIn -= dt;
                if (_startLineIn <= 0f && HUDController.Instance != null)
                {
                    HUDController.Instance.AnnounceAs(AnnounceSource.Course, RescueText.StartTitle, RescueText.StartLine, 3.5f,
                        UiFactory.ToColor(UI.Layout.UiColors.Accent));
                }
            }

            // Down a crevasse the run ends by itself: how far it had come stays as it was at the edge
            if (!Falling)
            {
                _tow.Step(x, feet, z, dt);
                RescueLeg leg = _run.Leg;
                RescueMoment moment = _run.Step(_lastX, _lastZ, x, z);
                _lastX = x;
                _lastZ = z;
                switch (moment)
                {
                    case RescueMoment.PickedUp: PickUp(); break;
                    case RescueMoment.Delivered: Deliver(gm, in leg); break;
                    case RescueMoment.Missed: Miss(); break;
                }

                if (_run.State == RescueState.Searching) LookForSpot(rider, z);
                else if (_run.State == RescueState.Towing) LookForLodge(rider, z);
            }
            Count(gm.CurrentRun);

            if (_hurtFor < 0f) return;
            _hurtFor += dt;
            bool still = _crash == null || !_crash.IsInRagdoll;
            if (_hurtFor >= MostHurtSeconds || (_hurtFor >= HurtSeconds && still))
            {
                _hurtFor = -1f;
                gm.EndRun(RunEndReason.PatientHurt);
            }
        }

        private bool Falling => _physics.InCrevasse || (_crevasses != null && _crevasses.IsFalling);

        private void Count(RunStats stats)
        {
            stats.Rescued = _run.Delivered;
            stats.RescueScore = _run.Score;
            stats.Towing = _run.State != RescueState.Searching;
            stats.RescueMetresLeft = (float)_run.MetresToGo;
        }

        private void Tell(RescueMoment moment, int points, double metres, bool lodge)
        {
            RescueEvents.Raise(new RescueNews(moment, _run.Delivered, points, metres, lodge, _run.SameSkier));
        }

        private void PickUp()
        {
            _sledAt = SledAt.Path;
            _tow.Hook(in _standing);
            _physics.SetSpeedScale(SpeedSource.Tow, TowSpeed);
            if (_camera != null) _camera.SetTowing(true);
            if (_smoke != null) _smoke.PutOut();
            ClearLodge();
            _nextAirLine = Time.time + 2f;
            Tell(RescueMoment.PickedUp, 0, _run.MetresToGo, _run.Leg.AtAlpineLodge);
            if (_sled != null && !_bare) _sled.Patient.Say(RescueText.PatientOnBoard(_lines++), ShoutMood.Cheer);
        }

        private void Deliver(GameManager gm, in RescueLeg leg)
        {
            LetGo();
            _tow.Release();
            _clearFrom = leg.DropZ + ClearOf;
            _spot = 0;
            _reliefUntil = Time.time + CheerSeconds;
            gm.AddBonusScore(RescueRun.PointsPerSkier, ScoreSource.Rescue);
            Tell(RescueMoment.Delivered, RescueRun.PointsPerSkier, 0.0, leg.AtAlpineLodge);

            if (_bare) return;
            if (_sled != null)
            {
                _sled.Patient.Gesture(NpcGesture.Cheer, CheerSeconds);
                _sled.Patient.Say(RescueText.PatientThanks(_lines++), ShoutMood.Cheer);
            }
            if (_patroller != null && _greeting)
            {
                _patroller.Gesture(NpcGesture.Cheer, CheerSeconds);
                _patroller.Say(RescueText.PatrollerThanks(_lines), ShoutMood.Cheer);
            }
        }

        private void Miss()
        {
            _clearFrom = _siteZ + ClearOf;
            _spot = 0;
            Tell(RescueMoment.Missed, 0, 0.0, false);
            if (!_bare && _run.SameSkier) _patroller?.Say(RescueText.PatrolAfterMiss, ShoutMood.Chatter);
        }

        /// <summary>The rider went down. Alone that costs time; with the sled on it is the end of the run.</summary>
        private void HandleWreck()
        {
            GameManager gm = GameManager.Instance;
            if (!_on || gm == null || gm.CurrentState != GameState.Playing || Falling) return;
            if (_run.Wreck(CourseOrigin.CourseZ(_rider.position.z)) != RescueMoment.Hurt) return;

            _hurtFor = 0f;
            _tow.Release();
            Count(gm.CurrentRun);
            gm.KeepRun();       // it ends in a moment: closing the page now must not undo it
            Tell(RescueMoment.Hurt, 0, _run.MetresToGo, _run.Leg.AtAlpineLodge);
            if (_bare || _sled == null) return;
            _sled.HideRope();
            _sled.Tip(_tow.Pose.Roll < 0f ? -1f : 1f);
            _sled.Patient.Gesture(NpcGesture.Flinch, 1.2f);
            _sled.Patient.Say(RescueText.PatientHurt(_lines++), ShoutMood.Scared);
        }

        #endregion

        #region Places

        // The feet over the snow: the board rests this far under the rider's own place
        private float Gap()
        {
            if (_physics.IsGrounded && _body != null) _gap = CrestPop.RestGap(_body.radius, _body.skinWidth, _physics.GroundNormal.y);
            return _gap;
        }

        // How far the snow falls a metre, straight up the hill from here
        private float Drop(Vector3 rider)
        {
            const float back = 6f;
            RiverLevel level = RideLevels.At(_terrain, rider.x, rider.y, rider.z);
            if (!RideLevels.TryDrawnOn(_terrain, level, rider.x, rider.z, out float here)
                || !RideLevels.TryDrawnOn(_terrain, level, rider.x, rider.z - back, out float above)) return 0.35f;
            return Mathf.Clamp((above - here) / back, 0f, 1.2f);
        }

        /// <summary>A few places a frame, until one of them will do for the next skier.</summary>
        private void LookForSpot(Vector3 rider, double z)
        {
            if (!_run.WantsSpot || z < _clearFrom || (!_bare && !Made())) return;

            int side = (_run.Leg.Index & 1) == 0 ? 1 : -1;
            for (int i = 0; i < SpotsPerFrame; i++)
            {
                RescuePlan.Spot(_spot, side, out float dx, out float dz);
                double at = _run.WantedZ + dz;
                float x = rider.x + dx, worldZ = CourseOrigin.WorldZ(at);
                if (at - z >= NearestSpot && RescuePlan.MayWaitAt(at))
                {
                    // Snow that is not there yet comes with the next chunk
                    if (!TrySurface(x, worldZ, out float height)) return;
                    if (IsRoomy(x, worldZ, height, out Vector3 snow))
                    {
                        PlaceSite(snow, at, dx);
                        return;
                    }
                }
                _spot = (_spot + 1) % RescuePlan.Spots;
            }
        }

        private bool TrySurface(float x, float z, out float height)
        {
            height = 0f;
            return _terrain != null && _terrain.TryGetSurfaceHeight(x, z, out height);
        }

        // Open snow for a sled, somebody beside it and the skis uphill, and no kicker that lands on them
        private bool IsRoomy(float x, float z, float height, out Vector3 snow)
        {
            return IsOpen(x, z, height, out snow) && IsOpen(x - 2.2f, z, height, out _) && IsOpen(x + 2.2f, z, height, out _)
                && IsOpen(x, z - RescueSite.SkisUphill, height, out _) && !UnderKicker(snow);
        }

        private bool IsOpen(float x, float z, float height, out Vector3 snow)
        {
            snow = Vector3.zero;
            if (!OpenSnow.TrySnowAt(x, z, height, _physics.GroundMask, out RaycastHit hit)) return false;
            snow = hit.point;
            return OpenSnow.IsOpen(_terrain, snow, _rider, _near, _trees, true);
        }

        private bool UnderKicker(Vector3 snow)
        {
            Vector3 above = snow + new Vector3(0f, 2f, -RampClear * 0.7f);
            int count = Physics.OverlapSphereNonAlloc(above, RampClear, _near, 1 << 2, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (_near[i] != null && _near[i].GetComponent<RampZone>() != null) return true;
            }
            return false;
        }

        // The snow at a place near one known, or as high as that one
        private Vector3 Snow(float x, float z, float height)
        {
            return OpenSnow.TrySnowAt(x, z, height, _physics.GroundMask, out RaycastHit hit) ? hit.point : new Vector3(x, height, z);
        }

        private void PlaceSite(Vector3 snow, double z, float aside)
        {
            _run.SiteAt(snow.x, z);
            _spot = 0;
            _siteZ = z;
            _siteUp = true;
            _siteSide = aside < 0f ? -1f : 1f;
            _patrollerCalled = _patientCalled = false;
            _sledAt = SledAt.Site;
            _greeting = false;

            // The sled lies as the snow does, nose down the hill
            Vector3 nose = Snow(snow.x, snow.z + 1f, snow.y), tail = Snow(snow.x, snow.z - 1f, snow.y);
            Vector3 left = Snow(snow.x - 0.5f, snow.z, snow.y), right = Snow(snow.x + 0.5f, snow.z, snow.y);
            _standing = new SledPose
            {
                X = snow.x,
                Y = CourseOrigin.CourseY((nose.y + tail.y) * 0.5f),
                Z = z,
                Pitch = Mathf.Atan2(tail.y - nose.y, 2f),
                Roll = Mathf.Atan2(left.y - right.y, 1f)
            };

            if (!_bare)
            {
                Material template = Template();
                _sled.Right();
                _sled.Place(in _standing, 0f, 0f);
                _sled.HideRope();
                _sled.Patient.Dress(_bodies, Patients[(_run.Leg.Index + SeedTurn()) % Patients.Length], true, template);
                _sled.SetVisible(true);
                float x = snow.x, wz = snow.z;
                _site.Place(Snow(x, wz - RescueSite.SkisUphill, snow.y),
                    Snow(x - _siteSide * RescueSite.FlareAside, wz - RescueSite.FlareUphill, snow.y));
                StandPatroller(Snow(x + _siteSide * RescueSite.PatrollerAside, wz + 0.2f, snow.y), _siteSide);
                _smoke.Burn(_site.FlareTip);
            }
            Tell(RescueMoment.Placed, 0, 0.0, _run.Leg.AtAlpineLodge);
        }

        private int SeedTurn() => _terrain != null ? Mathf.Abs(_terrain.Seed % Patients.Length) : 0;

        // Skis across the hill, facing the middle: side is the side of it they stand on
        private void StandPatroller(Vector3 at, float side)
        {
            _patroller.Dress(_bodies, NpcArchetype.PatrolSkier, false, Template());
            _patroller.Root.SetPositionAndRotation(at, Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f));
            _patroller.SetVisible(true);
        }

        /// <summary>The line of flags and the hut go up once the drop is near, beside where the rider comes down.</summary>
        private void LookForLodge(Vector3 rider, double z)
        {
            RescueLeg leg = _run.Leg;
            if (_lodgeDone || _bare || !Made() || leg.DropZ - z > LodgeWithin) return;

            float worldZ = CourseOrigin.WorldZ(leg.DropZ);
            if (!_flagsUp)
            {
                if (!TrySurface(rider.x, worldZ, out float middle)) return;
                _lineX = rider.x;
                _lineZ = leg.DropZ;
                _flagsUp = true;
                for (int i = 0; i < RescueHut.Flags; i++)
                {
                    float x = _lineX + (i - (RescueHut.Flags - 1) * 0.5f) * RescueHut.FlagGap;
                    if (!TrySurface(x, worldZ, out float height)) height = middle;
                    if (IsOpen(x, worldZ, height, out Vector3 snow)) _hut.PlaceFlag(i, snow);
                }
                return;
            }

            // The Alpine Lodge needs no hut, nor does ground with no room for one
            int spots = HutAcross.Length * HutAlong.Length;
            if (leg.AtAlpineLodge || _hutSpot >= spots || leg.DropZ - z < HutBy)
            {
                Greet(worldZ);
                return;
            }

            float hutX = _lineX + HutAcross[_hutSpot % HutAcross.Length];
            float hutZ = worldZ + HutAlong[_hutSpot / HutAcross.Length];
            _hutSpot++;
            if (!TryFloor(hutX, hutZ, out Vector3 floor)) return;

            _hut.PlaceHut(floor);
            float side = hutX > _lineX ? 1f : -1f;
            float standX = hutX - side * (RescueArt.HutHalfX + 1.7f), standZ = hutZ - RescueArt.HutHalfZ - 0.8f;
            Welcome(Snow(standX, standZ, floor.y), side);
        }

        // Room for the whole hut, and its floor at the highest snow under it
        private bool TryFloor(float x, float z, out Vector3 floor)
        {
            floor = Vector3.zero;
            if (!TrySurface(x, z, out float height)) return false;
            float highest = float.MinValue, lowest = float.MaxValue;
            for (int ix = -1; ix <= 1; ix++)
            {
                for (int iz = -1; iz <= 1; iz++)
                {
                    if (!IsOpen(x + ix * (RescueArt.HutHalfX + 0.4f), z + iz * (RescueArt.HutHalfZ + 0.3f), height, out Vector3 snow)) return false;
                    highest = Mathf.Max(highest, snow.y);
                    lowest = Mathf.Min(lowest, snow.y);
                }
            }
            floor = new Vector3(x, highest, z);
            return highest - lowest < RescueArt.HutFoundation - 0.2f && !UnderKicker(floor);
        }

        // Nobody at the line without a hut but the patroller, wherever there is room
        private void Greet(float worldZ)
        {
            for (int i = 0; i < GreeterAcross.Length; i++)
            {
                float x = _lineX + GreeterAcross[i];
                if (!TrySurface(x, worldZ + 2f, out float height) || !IsOpen(x, worldZ + 2f, height, out Vector3 snow)) continue;
                Welcome(snow, GreeterAcross[i] > 0f ? 1f : -1f);
                return;
            }
            _lodgeDone = true;
        }

        private void Welcome(Vector3 at, float side)
        {
            _lodgeDone = true;
            _greeting = true;
            StandPatroller(at, side);
            _patroller.Gesture(NpcGesture.Wave, 60f, -side);
        }

        private void ClearLodge()
        {
            _flagsUp = false;
            _lodgeDone = false;
            _hutSpot = 0;
            _hut?.Hide();
        }

        #endregion

        #region What is seen

        /// <summary>A part of it a frame, so that a run does not begin with a stutter. True once all of it is there.</summary>
        private bool Made()
        {
            const int parts = 6;
            if (_made >= parts) return true;
            if (_terrain == null) return false;

            Material template = Template();
            switch (_made)
            {
                case 0:
                    if (_world == null)
                    {
                        _world = new GameObject("SkiRescue").transform;
                        _world.SetParent(transform, false);
                    }
                    _sled = new RescueSled(_world, template);
                    break;
                case 1:
                    _site = new RescueSite(_world, template);
                    break;
                case 2:
                    _hut = new RescueHut(_world, template);
                    break;
                case 3:
                    _patroller = new RescueFigure("Patroller", _world);
                    _smoke = _world.gameObject.AddComponent<RescueSmoke>();
                    break;
                case 4:
                    _bodies.TryGet(NpcArchetype.PatrolSkier, template, out _, out _);
                    break;
                case 5:
                    _bodies.TryGetOnFoot(Patients[SeedTurn()], template, out _, out _);
                    break;
            }
            _made++;
            return false;
        }

        // Any lit material the mountain already shows: copying it keeps its shader in a web build
        private Material Template()
        {
            ParkMaterials park = _terrain != null ? _terrain.ParkMaterials : null;
            return park == null ? null : park.Kicker != null ? park.Kicker : park.Marker;
        }

        private void Show(float dt)
        {
            if (!Made()) return;

            Vector3 rider = _rider.position;
            double z = CourseOrigin.CourseZ(rider.z);
            ShowSled(rider, z, dt);
            ShowPeople(rider, z, dt);

            if (_siteUp && _run.State != RescueState.Hurt && z - _siteZ > HideBehind)
            {
                _siteUp = false;
                _site.SetVisible(false);
                _smoke.PutOut();
                if (!_greeting) _patroller.SetVisible(false);
            }
            if (_flagsUp && _run.State == RescueState.Searching && z - _lineZ > HideBehind)
            {
                ClearLodge();
                if (_greeting)
                {
                    _greeting = false;
                    _patroller.SetVisible(false);
                }
            }
        }

        private void ShowSled(Vector3 rider, double z, float dt)
        {
            if (_sledAt == SledAt.Nowhere) return;
            if (_sledAt == SledAt.Site)
            {
                if (!_run.Placed && z - _siteZ > HideBehind) PutSledAway();
                return;
            }

            SledPose pose = _tow.Pose;
            if (_run.State == RescueState.Searching && z - pose.Z > HideBehind)
            {
                PutSledAway();
                return;
            }

            // It goes where the board went. Out to the side of that the snow may be a little higher
            float lift = 0f;
            var over = new Vector3((float)pose.X, CourseOrigin.WorldY(pose.Y) + 1.4f, CourseOrigin.WorldZ(pose.Z));
            if (Physics.Raycast(over, Vector3.down, out RaycastHit hit, 1.4f, _physics.GroundMask, QueryTriggerInteraction.Ignore))
            {
                lift = 1.4f - hit.distance;
            }
            _sled.Place(in pose, lift, dt);
            if (_tow.Hooked && _run.State == RescueState.Towing) _sled.Tie(rider + Vector3.up * 0.95f - _rider.forward * 0.16f);
            else _sled.HideRope();
        }

        private void PutSledAway()
        {
            _sledAt = SledAt.Nowhere;
            _sled?.SetVisible(false);
        }

        private void ShowPeople(Vector3 rider, double z, float dt)
        {
            if (_run.Placed)
            {
                float metres = (float)_run.MetresToSkier;
                if (metres < PatrollerCalls && !_patrollerCalled)
                {
                    _patrollerCalled = true;
                    _patroller.Gesture(NpcGesture.Wave, 12f, _siteSide);
                    _patroller.Say(RescueText.Patroller(_lines++), ShoutMood.Cheer);
                }
                if (metres < PatientCalls && !_patientCalled)
                {
                    _patientCalled = true;
                    _sled.Patient.Gesture(NpcGesture.Wave, 6f, -_siteSide);
                    _sled.Patient.Say(RescueText.PatientWaiting(_lines++), ShoutMood.Chatter);
                }
            }
            else if (_run.State == RescueState.Towing && !_physics.IsGrounded && _physics.AirTime > BigAir)
            {
                if (Time.time >= _nextAirLine)
                {
                    _nextAirLine = Time.time + AirLineEvery;
                    _sled.Patient.Gesture(NpcGesture.Flail, 1.4f);
                    _sled.Patient.Say(RescueText.PatientInTheAir(_lines++), ShoutMood.Scared);
                }
            }

            if (_sled.IsVisible && (_sled.Root.position - rider).sqrMagnitude < TickWithin * TickWithin)
            {
                _sled.Patient.Tick(_sledAt == SledAt.Site ? Mathf.Clamp((rider.x - _sled.Root.position.x) * 0.12f, -0.9f, 0.9f) : 0f, dt);
            }
            if (_patroller.IsVisible && (_patroller.Root.position - rider).sqrMagnitude < TickWithin * TickWithin)
            {
                Vector3 toward = _patroller.Root.InverseTransformPoint(rider);
                _patroller.Tick(Mathf.Atan2(toward.x, toward.z), dt);
            }
        }

        #endregion
    }
}
