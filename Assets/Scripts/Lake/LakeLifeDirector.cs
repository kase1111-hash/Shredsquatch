using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using Shredsquatch.UI;

namespace Shredsquatch.Lake
{
    /// <summary>
    /// The people out on the frozen lake, in every mode but Avalanche (the rink stands empty there): the ice skaters
    /// where LakeLayout has the skating, and further down a hockey game that goes on whether anybody comes or not. One
    /// set at a time (LakeLifeRules), each body one draw. Run into too fast (SkaterRules), both sides go
    /// over; slowly, and it is a bump. The bodies have no solid colliders: this judges the touches. A fault takes
    /// everybody away with one warning. Nothing allocated a frame.
    /// </summary>
    public sealed partial class LakeLifeDirector : MonoBehaviour
    {
        // Which set is out is settled this often, not every frame (s)
        private const float SettleSeconds = 0.25f;

        // Of the rider's own way, what somebody knocked over takes with them, and how far aside (m/s)
        private const float KnockShare = 0.45f, KnockAside = 1.6f;
        private const float CheerRange = 40f;
        private const int HighQuality = 2;
        private const string LitShader = "Universal Render Pipeline/Lit";

        public static LakeLifeDirector Instance { get; private set; }

        // Somebody who is out: their body, and where they stood from the rider a frame ago
        private struct Slot
        {
            public LakeActor Actor;
            public SkateBody Body;
            public Skater Skater;
            public HockeyPlayer Player;
            public Vector3 Last;
            public bool HasLast;
            public float Again;
        }

        private readonly Slot[] _slots = new Slot[LakeLifeRules.Pool];
        private int _count;

        private readonly List<LakeActor> _actors = new List<LakeActor>();
        private readonly List<SkaterGroup> _groups = new List<SkaterGroup>();
        private readonly List<SkaterGroupPlan> _plans = new List<SkaterGroupPlan>();
        private readonly NpcLineGate _ownGate = new NpcLineGate();
        private readonly int[] _lastLine = new int[LakeLines.CastCount * LakeLines.MomentCount];
        private readonly PersonBodyCache _bodies = new PersonBodyCache("Skater", RinkLooks.ShapeCount, RinkLooks.Count,
            look => (int)RinkLooks.Get(look).Shape, (look, tone) => RinkLooks.Get(look).Tone(tone), shape => NpcArt.BuildSkater((RinkShape)shape));

        private GameManager _manager;
        private GameObject _player;
        private Transform _rider;
        private TrickController _tricks;
        private CrashHandler _crash;
        private TerrainGenerator _terrain;
        private SasquatchAI _sasquatch;
        private Material _template;
        private bool _templateSearched;

        private Vector3 _riderPosition, _riderVelocity;
        private bool _hasRider;

        private LakeSet _set;
        private LakeArea _area;
        private int _setSeed;
        private HockeySim _game;
        private HockeyRink _rink;
        private HockeyPassage _passage;
        private bool _rinkLaid;
        private float _nextSettle, _graceUntil;
        private long _paidPass = -1, _paidGoal = -1, _calledSkaters = -1, _calledHockey = -1;
        private int _warmed;
        private bool _quiet, _failed;
        private uint _rng = 0x51F15EEDu;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        /// <summary>Which set is out.</summary>
        public LakeSet Set => _set;

        /// <summary>How many are out; ActorAt and BodyAt have each of them.</summary>
        public int Count => _count;

        public LakeActor ActorAt(int i) => _slots[i].Actor;
        public SkateBody BodyAt(int i) => _slots[i].Body;

        /// <summary>The game being played; null while the hockey is not out.</summary>
        public HockeySim Game => _game;

        /// <summary>The rink; null until the first is laid.</summary>
        public HockeyRink Rink => _rink;

        #region What the bodies read

        internal Vector3 RiderPosition => _riderPosition;

        /// <summary>The run is over: they carry on behind the results without a word.</summary>
        internal bool Quiet => _quiet;

        internal NpcLineGate Gate => NpcDirector.Instance != null ? NpcDirector.Instance.Gate : _ownGate;

        #endregion

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            ResetLines();
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            EnsureSubscribed();
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            Unsubscribe();
            if (_tricks != null) _tricks.OnTrickCompleted -= HandleTrickCompleted;
            _tricks = null;
            _bodies.Clear();
            if (Instance == this) Instance = null;
        }

        // The world moved: everybody's place on the course is the same, what is drawn goes with it
        private void HandleShifted(Vector3 delta)
        {
            _riderPosition += delta;
            for (int i = 0; i < _count; i++) _slots[i].Actor.Shift(delta);
            _rink?.Shift(delta);
        }

        public void SetPlayer(GameObject player)
        {
            if (_tricks != null) _tricks.OnTrickCompleted -= HandleTrickCompleted;
            _player = player;
            _rider = player != null ? player.transform : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            _tricks = player != null ? player.GetComponent<TrickController>() : null;
            if (_tricks != null) _tricks.OnTrickCompleted += HandleTrickCompleted;
            _template = null;
            _templateSearched = false;
            _hasRider = false;
        }

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
            _nextSettle = 0f;
        }

        /// <summary>Everybody runs from it.</summary>
        public void SetSasquatch(SasquatchAI sasquatch)
        {
            _sasquatch = sasquatch;
        }

        #region Runs

        private void EnsureSubscribed()
        {
            GameManager manager = GameManager.Instance;
            if (manager == _manager) return;
            Unsubscribe();
            _manager = manager;
            if (_manager == null) return;
            _manager.OnRunStarted += HandleRun;
            _manager.OnReturnedToMenu += HandleRun;
            _manager.OnRunKept += HandleRunKept;
            _manager.OnRunContinued += HandleRunContinued;
        }

        private void Unsubscribe()
        {
            if (_manager == null) return;
            _manager.OnRunStarted -= HandleRun;
            _manager.OnReturnedToMenu -= HandleRun;
            _manager.OnRunKept -= HandleRunKept;
            _manager.OnRunContinued -= HandleRunContinued;
            _manager = null;
        }

        // Each lake's hockey pays once in a run, also in one that is cut off and ridden on
        private void HandleRunKept(KeptRun run)
        {
            run.HockeyPassLake = _paidPass;
            run.HockeyGoalLake = _paidGoal;
        }

        private void HandleRunContinued(KeptRun run)
        {
            _paidPass = run.HockeyPassLake;
            _paidGoal = run.HockeyGoalLake;
        }

        // A run begins or is over and done with: empty ice
        private void HandleRun()
        {
            ClearIce();
            _paidPass = _paidGoal = _calledSkaters = _calledHockey = -1;
            _hasRider = false;
            _nextSettle = _graceUntil = 0f;
            _ownGate.Reset();
            ResetLines();
        }

        private void ResetLines()
        {
            for (int i = 0; i < _lastLine.Length; i++) _lastLine[i] = -1;
        }

        private void HandleTrickCompleted(string trick, int points)
        {
            if (_failed || _quiet || _manager == null || _manager.CurrentState != GameState.Playing) return;
            try
            {
                CheerTrick(trick == "Air");
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        // The skaters near enough to see it; the players have a game on
        private void CheerTrick(bool plainAir)
        {
            float now = Time.time, nearest = CheerRange;
            LakeActor speaker = null;
            for (int i = 0; i < _count; i++)
            {
                LakeActor actor = _slots[i].Actor;
                if (_slots[i].Skater == null || !actor.IsShown || !_slots[i].Body.InControl || actor.RiderDistance > CheerRange) continue;
                if (Next01() < (plainAir ? 0.4f : 0.85f)) actor.Cheer(now);
                if (actor.RiderDistance >= nearest) continue;
                nearest = actor.RiderDistance;
                speaker = actor;
            }
            if (speaker != null && Next01() < (plainAir ? 0.25f : 0.65f)) speaker.Ask(LakeMoment.Cheer, now);
        }

        #endregion

        #region Per frame

        private void Update()
        {
            if (_failed) return;
            try
            {
                Tick();
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void Fail(Exception e)
        {
            _failed = true;
            Report("Skaters and hockey players switched off after an error: ", e);
            for (int i = 0; i < _actors.Count; i++)
            {
                if (_actors[i] != null) _actors[i].gameObject.SetActive(false);
            }
            _rink?.Hide();
        }

        private static void Report(string what, Exception e)
        {
            Debug.LogWarning("[LakeLifeDirector] " + what + e.Message);
        }

        private void Tick()
        {
            EnsureSubscribed();
            if (_manager == null || _rider == null || _terrain == null) return;

            GameState state = _manager.CurrentState;
            bool playing = state == GameState.Playing;
            double z = CourseOrigin.CourseZ(_rider.position.z);
            if (_warmed < RinkLooks.ShapeCount + LakeLifeRules.Pool && NpcSpawnRules.CanWarmUp(playing, (float)z)) WarmUp();
            if (!playing && state != GameState.GameOver) return;
            _quiet = !playing;

            float real = Time.deltaTime, dt = Mathf.Min(real, 0.1f), now = Time.time;
            if (dt <= 0f) return;
            Vector3 before = _riderPosition;
            bool rode = FollowRider(real);

            if (now >= _nextSettle)
            {
                _nextSettle = now + SettleSeconds;
                Settle(_riderPosition.x, z);
            }
            if (_set == LakeSet.None) return;

            if (_crash != null && _crash.IsDown) _graceUntil = now + SkaterRules.GraceSeconds;
            Vector3 origin = Origin();
            SkateWorld world = World(origin, playing);
            if (_set == LakeSet.Skaters)
            {
                for (int i = 0; i < _groups.Count; i++) _groups[i].Step(dt, world);
            }
            else if (_game != null)
            {
                if (playing && rode && KickPuck(origin, before)) TellGame(origin);
                _game.Step(dt, world);
                TellGame(origin);
            }

            Draw(origin, dt, now);
            if (_set == LakeSet.Hockey)
            {
                LayRink(origin);
                if (_rink != null && _rink.IsShown && _game != null) _rink.Show(_game);
            }
            if (playing && rode) Meet(real, now);
            else ForgetTouches();
            if (playing)
            {
                if (_game != null) WatchPassage(origin, dt);
                CallOut(_riderPosition.x, z);
                Scrapes(now);
            }
        }

        // False on the frame the rider was put somewhere: that is no ride
        private bool FollowRider(float dt)
        {
            Vector3 position = _rider.position, moved = position - _riderPosition;
            bool rode = _hasRider && moved.sqrMagnitude <= SkaterRules.TeleportStep * SkaterRules.TeleportStep;
            if (rode) _riderVelocity = Vector3.Lerp(_riderVelocity, moved / dt, 1f - Mathf.Exp(-14f * dt));
            else
            {
                _riderVelocity = Vector3.zero;
                _nextSettle = 0f;
                _passage.Reset();
            }
            _hasRider = true;
            _riderPosition = position;
            return rode;
        }

        // Where the set's own metres begin, in the world: the skaters count from the top edge, the game from the middle
        private Vector3 Origin()
        {
            double z = _set == LakeSet.Hockey ? (_area.StartZ + _area.EndZ) * 0.5 : _area.StartZ;
            return new Vector3((float)_area.CentreX, 0f, CourseOrigin.WorldZ(z));
        }

        private SkateWorld World(Vector3 origin, bool playing)
        {
            var world = new SkateWorld
            {
                RiderX = _riderPosition.x - origin.x,
                RiderZ = _riderPosition.z - origin.z,
                RiderVX = _riderVelocity.x,
                RiderVZ = _riderVelocity.z,
                Riding = playing && (_crash == null || !_crash.IsDown),
                Difficulty = _manager.CurrentDifficulty,
                Towing = _manager.CurrentRun != null && _manager.CurrentRun.Towing
            };
            if (playing && _sasquatch != null && _sasquatch.IsActive && !_sasquatch.IsGone)
            {
                Vector3 beast = _sasquatch.transform.position;
                float middle = _set == LakeSet.Hockey ? 0f : (float)(_area.EndZ - _area.StartZ) * 0.5f;
                world.BeastX = beast.x - origin.x;
                world.BeastZ = beast.z - origin.z;
                world.Beast = Mathf.Abs(world.BeastZ - middle) < LakeLifeRules.BeastReach && Mathf.Abs(world.BeastX) < LakeLifeRules.BeastReach;
            }
            return world;
        }

        private void Draw(Vector3 origin, float dt, float now)
        {
            float tip = (float)Math.Atan(CourseMap.LakeGrade);
            for (int i = 0; i < _count; i++)
            {
                ref Slot slot = ref _slots[i];
                SkateBody body = slot.Body;
                var at = new Vector3(origin.x + body.X, 0f, origin.z + body.Z);
                bool stands = _terrain.TryGetSurfaceHeight(at.x, at.z, out float height);
                at.y = height;

                float size = slot.Actor.Size;
                SkatePoseInput pose = slot.Skater != null ? RinkPose.Of(slot.Skater, size, now + i * 1.7f) : RinkPose.Of(slot.Player, size, now + i * 1.7f);
                slot.Actor.Tick(stands, at, body.Yaw, tip, new Vector3(body.VX, 0f, body.VZ), pose, body.InControl, dt, now);

                if (body.JustUp) slot.Actor.Ask(LakeMoment.Up, now);
                if (slot.Skater != null ? slot.Skater.JustDodged : slot.Player.JustMadeWay) slot.Actor.Ask(LakeMoment.HeadsUp, now);
            }
        }

        private void LayRink(Vector3 origin)
        {
            if (_rinkLaid) return;
            // The whole of the ice under it has to be there: the heaps would hang over nothing
            const float x = HockeyRules.HalfWidth, z = HockeyRules.HalfLength;
            if (!_terrain.TryGetSurfaceHeight(origin.x - x, origin.z - z, out float a) || !_terrain.TryGetSurfaceHeight(origin.x + x, origin.z - z, out float b)
                || !_terrain.TryGetSurfaceHeight(origin.x - x, origin.z + z, out float c) || !_terrain.TryGetSurfaceHeight(origin.x + x, origin.z + z, out float d)) return;

            if (_rink == null) _rink = new HockeyRink(transform, Template());
            _rink.Place(new Vector3(origin.x, (a + b + c + d) * 0.25f, origin.z), Mathf.Atan2((a + b - c - d) * 0.5f, 2f * z), -_area.Side);
            if (_game == null) _rink.ShowEmpty();
            _rinkLaid = true;
        }

        #endregion

        #region Who is out

        private void Settle(double x, double z)
        {
            LakeSet set = LakeSet.None;
            LakeArea area = default;
            bool second = false;
            int seed = _terrain.Seed;
            if (LakeLayout.On(_terrain.Features) && LakeLayout.TryGetPlace(x, z, out int cycle, out int lane, out _, out _)
                && LakeLayout.TryArea(seed, cycle, lane, LakeAreaKind.Skating, 0, out LakeArea skating)
                && LakeLayout.TryArea(seed, cycle, lane, LakeAreaKind.Hockey, 0, out LakeArea hockey))
            {
                set = LakeLifeRules.SetAt(z, skating.StartZ, skating.EndZ, hockey.StartZ, hockey.EndZ);
                area = set == LakeSet.Hockey ? hockey : skating;
                second = LakeLayout.TryArea(seed, cycle, lane, LakeAreaKind.Skating, 1, out _);
            }

            if (set == _set && (set == LakeSet.None || (seed == _setSeed && area.Cycle == _area.Cycle && area.Lane == _area.Lane))) return;
            // Those out stay while the results are up
            if (_quiet && _set != LakeSet.None) return;

            ClearIce();
            _set = set;
            _area = area;
            _setSeed = seed;
            if (set == LakeSet.None) return;

            PrepareSounds();
            GameMode mode = _manager.CurrentMode;
            // An avalanche is no day for skating
            if (mode == GameMode.Avalanche) return;
            bool light = TerrainGenerator.LightTreeLine || mode == GameMode.Storm;
            if (set == LakeSet.Hockey) ComeToPlay(light);
            else ComeToSkate(second, light);
        }

        private void ComeToSkate(bool second, bool light)
        {
            Skate(_area, second, light, 0f, 0f);
            if (!second || !LakeLayout.TryArea(_setSeed, _area.Cycle, _area.Lane, LakeAreaKind.Skating, 1, out LakeArea other)) return;
            Skate(other, true, light, (float)(other.CentreX - _area.CentreX), (float)(other.StartZ - _area.StartZ));
        }

        // The second place's groups count from the first's middle and top edge too
        private void Skate(in LakeArea area, bool both, bool light, float offX, float offZ)
        {
            SkatersLayout.Plan(_setSeed, area, both, light, _plans);
            for (int p = 0; p < _plans.Count; p++)
            {
                SkaterGroupPlan plan = _plans[p];
                plan.X += offX;
                plan.Z += offZ;
                var group = new SkaterGroup(plan);
                _groups.Add(group);
                for (int i = 0; i < group.Skaters.Length; i++)
                {
                    Skater skater = group.Skaters[i];
                    ComeOut(RinkLooks.OfSkater(skater.Role, i, plan.LookSeed), LakeLines.CastOf(skater.Role), skater.IsSmall, skater.Body, skater, null);
                }
            }
        }

        private void ComeToPlay(bool light)
        {
            _game = new HockeySim(HockeyRules.SeedOf(_setSeed, _area.Cycle, _area.Lane), light);
            _passage.Reset();
            for (int i = 0; i < _game.Players.Length; i++)
            {
                HockeyPlayer player = _game.Players[i];
                ComeOut(RinkLooks.OfPlayer(player.Team, player.Slot, player.Keeper), player.Keeper ? LakeCast.Goalie : LakeCast.Player, false, player.Body, null, player);
            }
        }

        private void ComeOut(int look, LakeCast cast, bool small, SkateBody body, Skater skater, HockeyPlayer player)
        {
            if (_count >= _slots.Length || !_bodies.TryGet(look, Template(), out Mesh mesh, out Material material)) return;
            LakeActor actor = FreeActor();
            if (actor == null) return;
            actor.Appear(look, cast, small, mesh, material, QualitySettings.GetQualityLevel() >= HighQuality, (uint)(Next01() * 4e9f));
            _slots[_count++] = new Slot { Actor = actor, Body = body, Skater = skater, Player = player };
        }

        // One whose words still hang there only when there is nobody else: the bubble would go over to somebody new
        private LakeActor FreeActor()
        {
            LakeActor talking = null;
            for (int i = 0; i < _actors.Count; i++)
            {
                if (_actors[i].IsActive) continue;
                if (!_actors[i].IsTalking(Time.time)) return _actors[i];
                talking = _actors[i];
            }
            return _actors.Count < LakeLifeRules.Pool ? NewActor() : talking;
        }

        private LakeActor NewActor()
        {
            var body = new GameObject("Skater " + _actors.Count);
            body.transform.SetParent(transform, false);
            LakeActor actor = body.AddComponent<LakeActor>();
            actor.Build(this);
            body.SetActive(false);
            _actors.Add(actor);
            return actor;
        }

        private void ClearIce()
        {
            for (int i = 0; i < _count; i++)
            {
                _slots[i].Actor.Leave();
                _slots[i] = default;
            }
            _count = 0;
            _groups.Clear();
            _game = null;
            _passage.Reset();
            _rink?.Hide();
            _rinkLaid = false;
            _set = LakeSet.None;
        }

        // One thing a frame at a quiet moment: every shape's mesh, then the bodies, so that the first lake costs nothing
        private void WarmUp()
        {
            try
            {
                if (_warmed < RinkLooks.ShapeCount) _bodies.Warm(_warmed);
                else if (_actors.Count < (TerrainGenerator.LightTreeLine ? LakeLifeRules.LightPool : LakeLifeRules.Pool)) NewActor();
                _warmed++;
            }
            catch (Exception e)
            {
                // Whoever comes first still builds what is missing
                _warmed = int.MaxValue;
                Report("Skaters not built ahead after an error: ", e);
            }
        }

        // A lit material of the rider's to copy
        private Material Template()
        {
            if (_templateSearched || _player == null) return _template;
            _templateSearched = true;
            Renderer[] renderers = _player.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material material = renderers[i] != null ? renderers[i].sharedMaterial : null;
                if (material == null || material.shader == null || material.shader.name != LitShader || material.renderQueue >= 3000) continue;
                _template = material;
                break;
            }
            return _template;
        }

        #endregion

        #region Meeting the rider

        private void ForgetTouches()
        {
            for (int i = 0; i < _count; i++) _slots[i].HasLast = false;
        }

        // Everybody the rider's board came near this frame, by how the two moved against each other
        private void Meet(float dt, float now)
        {
            for (int i = 0; i < _count; i++)
            {
                ref Slot slot = ref _slots[i];
                if (!slot.Actor.IsShown)
                {
                    slot.HasLast = false;
                    continue;
                }

                Vector3 last = slot.Last, apart = _riderPosition - slot.Actor.transform.position;
                bool had = slot.HasLast;
                slot.Last = apart;
                slot.HasLast = true;
                if (!had || now < slot.Again || slot.Body.Stage == SkateStage.Sliding) continue;
                if (!SkaterRules.Touched(last.x, last.y, last.z, apart.x, apart.y, apart.z, dt, out float closing)) continue;
                slot.Again = now + SkaterRules.AgainSeconds;
                Touch(ref slot, i, last, closing * 3.6f, now);
            }
        }

        private void Touch(ref Slot slot, int index, Vector3 from, float closingKmh, float now)
        {
            _passage.Spoil();
            if (_crash == null) return;

            Vector3 body = slot.Actor.transform.position;
            Vector3 toRider = new Vector3(from.x, 0f, from.z).normalized;
            Vector3 point = body + toRider * 0.4f + Vector3.up * 0.9f;
            bool towing = _manager.CurrentRun != null && _manager.CurrentRun.Towing;
            float wipeout = SkaterRules.WipeoutKmh(_manager.CurrentDifficulty, towing);
            SkateHit hit = SkaterRules.Judge(closingKmh, wipeout, now < _graceUntil, slot.Body.IsDown);

            if (hit == SkateHit.Wipeout && _crash.Vulnerable)
            {
                // Over the front and off to the side they were on
                Vector3 way = new Vector3(_riderVelocity.x, 0f, _riderVelocity.z), push = way.normalized + toRider * 0.8f;
                if (_crash.Knockdown(point, closingKmh, push))
                {
                    Vector3 aside = Vector3.Cross(Vector3.up, way.normalized) * (Vector3.Dot(Vector3.Cross(Vector3.up, way), -toRider) >= 0f ? 1f : -1f);
                    Vector3 off = way * KnockShare + aside * KnockAside;
                    if (slot.Player != null) _game.Knock(index, off.x, off.z);
                    else slot.Body.Knock(off.x, off.z);
                    Puff(body + Vector3.up * 0.2f, off);
                    ThudSound(point, 1f);
                    return;
                }
            }

            if (slot.Body.IsDown) return;
            bool paid = _crash.Bump(point, SkaterRules.BumpCostKmh, SkaterRules.BumpKeepsKmh);
            if (slot.Player != null) _game.Bump(index, -toRider.x, -toRider.z);
            else slot.Body.Bump(-toRider.x, -toRider.z);
            ThudSound(point, 0.45f);
            slot.Actor.Ask(LakeMoment.Bumped, now);
            if (paid && HUDController.Instance != null) HUDController.Instance.ShowCallout(LakeLifeText.Bumped, 0);
        }

        /// <summary>
        /// One of them skated over something slippery: down on the seat and round, on the way they were going, as a knock
        /// does it (a hockey player loses the puck). False for one who is not on their feet.
        /// </summary>
        internal bool Slip(int index)
        {
            if (index < 0 || index >= _count) return false;
            ref Slot slot = ref _slots[index];
            SkateBody body = slot.Body;
            if (!slot.Actor.IsShown || body.IsDown || body.Stage == SkateStage.Sliding) return false;
            if (slot.Player != null) _game.Knock(index, body.VX, body.VZ);
            else body.Knock(body.VX, body.VZ);
            return true;
        }

        // The rider's board over the ice this frame, and the puck
        private bool KickPuck(Vector3 origin, Vector3 before)
        {
            _game.News.Clear();
            if (_rink == null || !_rink.IsShown || (_crash != null && _crash.IsDown)) return false;
            if (_riderPosition.y - _rink.PuckPosition.y > HockeyRules.KickHeight) return false;
            return _game.Kick(before.x - origin.x, before.z - origin.z, _riderPosition.x - origin.x, _riderPosition.z - origin.z, _riderVelocity.x, _riderVelocity.z);
        }

        private void WatchPassage(Vector3 origin, float dt)
        {
            if (_crash != null && _crash.IsDown) _passage.Spoil();
            if (!_passage.Step(_riderPosition.x - origin.x, _riderPosition.z - origin.z, dt) || !Once(ref _paidPass)) return;
            Pay(LakeLifeText.Through, HockeyRules.PassPoints, ScoreSource.HockeyPass);
        }

        private void Pay(string words, int points, ScoreSource source)
        {
            _manager.AddBonusScore(points, source);
            if (HUDController.Instance != null) HUDController.Instance.ShowBonus(words, points);
        }

        // Once a lake: true the first time on this one
        private bool Once(ref long done)
        {
            long lake = _area.Cycle * 100000L + _area.Lane + 50000;
            if (done == lake) return false;
            done = lake;
            return true;
        }

        private void CallOut(double x, double z)
        {
            if (_count == 0 || _area.StartZ - z > LakeLifeRules.CallAhead || z > _area.StartZ) return;
            bool hockey = _set == LakeSet.Hockey;
            if (!Once(ref hockey ? ref _calledHockey : ref _calledSkaters)) return;
            int side = System.Math.Abs(_area.CentreX - x) <= _area.HalfWidth ? 0 : _area.CentreX < x ? -1 : 1;
            if (HUDController.Instance != null) HUDController.Instance.ShowCallout(LakeLifeText.Ahead(hockey, side), 0);
        }

        // What just happened in the game: sounds, words, and the rider's own goal
        private void TellGame(Vector3 origin)
        {
            float now = Time.time;
            for (int i = 0; i < _game.News.Count; i++)
            {
                HockeyNews news = _game.News[i];
                GameSound(news, _rink != null && _rink.IsShown ? _rink.PuckPosition : origin);
                if (news.Moment != HockeyMoment.Goal || _quiet) continue;

                for (int s = 0; s < _count; s++)
                {
                    HockeyPlayer player = _slots[s].Player;
                    if (player == null || player.Team != news.Team || player.Keeper || !player.Body.InControl) continue;
                    _slots[s].Actor.Ask(LakeMoment.Goal, now);
                    break;
                }
                if (news.Rider && _manager.CurrentState == GameState.Playing && Once(ref _paidGoal)) Pay(LakeLifeText.Goal, HockeyRules.GoalPoints, ScoreSource.HockeyGoal);
            }
        }

        #endregion

        private float Next01()
        {
            _rng ^= _rng << 13;
            _rng ^= _rng >> 17;
            _rng ^= _rng << 5;
            return (_rng >> 8) * (1f / 16777216f);
        }
    }
}
