using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Audio;
using Shredsquatch.Lake.Curling;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Props;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Tricks;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// The people of the town, the lodge, the light show and the resort, and the frozen lake's fishers, in every
    /// mode: TownPeopleLayout, LodgePeopleLayout, PeopleInRect of the two layouts and LakeLayout.Fishers say who
    /// belongs where, this gives a body to those nearest the rider (PersonRules.Pool of them, LightPool with the
    /// light tree line) and takes it back once they are behind. Each is one draw (PersonBodyCache), casts a
    /// shadow on the High quality level only, and is hidden while the snow under them is not loaded. They share
    /// the riders' line gate, so the slope and the street never talk over each other. A fault takes them all
    /// away with one warning. Nothing allocated a frame. The hiker in red and white stripes (HikerLayout) is one of
    /// them, on the open mountain too: he is given a body before anybody else, on a phone as well, and is
    /// found once a place a run (HikerEvents). Those at the top of the mountain (SummitPeopleLayout) are about behind the title
    /// too, without a word; when a run sets off, three of them have a tip for the rider (LiftAdvice), one after the other.
    /// </summary>
    public sealed class PeopleDirector : MonoBehaviour
    {
        /// <summary>The places near the rider are asked for again after this far down the hill or across it (m).</summary>
        public const float AskDown = 32f, AskAcross = 24f;

        // Who gets a body is settled this often, not every frame (s)
        private const float SettleSeconds = 0.2f;

        // The hiker, Chris, and whoever has something to tell a rider who sets off, wait this far ahead of everybody else in the queue for a body (m of score)
        private const float HikerFirst = 1000f;

        // A run that is taken up further down than this has set off long ago: no tips (course z)
        private const double SetsOffAbove = 40;

        private const float CheerRange = 40f, StreetReach = 45f;
        private const int HighQuality = 2;
        private const string LitShader = "Universal Render Pipeline/Lit";

        public static PeopleDirector Instance { get; private set; }

        private readonly List<PersonActor> _people = new List<PersonActor>();
        private readonly List<PersonSpot> _spots = new List<PersonSpot>();
        private readonly PersonBodyCache _bodies = new PersonBodyCache();
        private readonly NpcLineGate _ownGate = new NpcLineGate();
        private readonly int[] _lastLine = new int[PersonLines.SpeakerCount * PersonLines.MomentCount];

        private GameManager _manager;
        private GameObject _player;
        private Transform _rider;
        private TrickController _tricks;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private TerrainGenerator _terrain;
        private TownTraffic _traffic;
        private Material _template;
        private bool _templateSearched;
        private Vector3 _riderPosition, _riderVelocity;
        private bool _hasRider;
        private readonly List<int> _tagged = new List<int>(16);     // where the hiker was found on this run
        private Func<double, double, double> _cover;
        private double _askedX, _askedZ;
        private int _askedSeed;
        private readonly AdviceClock _advice = new AdviceClock();
        private AdviceNeeds _adviceNeeds;
        private int _adviceRun = -1;
        private bool _setsOff;
        private bool _asked, _fresh;
        private float _nextSettle;
        private int _warmed;
        private int _groundMask, _obstacleMask;
        private bool _light;
        private bool _quiet, _muted, _failed;
        private uint _rng = 0x9E3779B9u;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        /// <summary>How many have a body now.</summary>
        public int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _people.Count; i++) if (_people[i].IsActive) count++;
                return count;
            }
        }

        /// <summary>The bodies, in use or not.</summary>
        public IReadOnlyList<PersonActor> People => _people;

        #region What the people read

        internal Vector3 RiderPosition => _riderPosition;
        internal Vector3 RiderVelocity => _riderVelocity;

        /// <summary>The run is over: they carry on behind the results without a word, and get out of nobody's way.</summary>
        internal bool Quiet => _quiet;

        internal NpcLineGate Gate => NpcDirector.Instance != null ? NpcDirector.Instance.Gate : _ownGate;

        /// <summary>The drawn snow at world (x, z); false while that chunk is not loaded.</summary>
        internal bool TryGetSnow(float x, float z, out float height)
        {
            height = 0f;
            return _terrain != null && _terrain.TryGetSurfaceHeight(x, z, out height);
        }

        /// <summary>Whether a tree, a rock or anything else to run into stands within radius of a point.</summary>
        internal bool IsSolid(Vector3 at, float radius) => Physics.CheckSphere(at, radius, _obstacleMask, QueryTriggerInteraction.Ignore);

        /// <summary>The deck built under a point; false until it is.</summary>
        internal bool TryGetDeck(Vector3 from, float reach, out float height)
        {
            bool found = RoofDeck.TryGround(from, reach, _groundMask, out RaycastHit hit);
            height = found ? hit.point.y : 0f;
            return found;
        }

        /// <summary>No car comes near a crossing before somebody could be over it.</summary>
        internal bool RoadClear(in PersonSpot spot)
        {
            TrafficSim sim = _traffic != null ? _traffic.Sim : null;
            if (sim == null) return true;
            float seconds = (float)Math.Abs(spot.WalkToX - spot.X) / PersonRules.CrossSpeed;
            return sim.CrossingClear((float)((spot.X + spot.WalkToX) * 0.5), CourseOrigin.WorldZ(spot.Z), seconds);
        }

        #endregion

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            _groundMask = LayerMask.GetMask("Ground");
            _obstacleMask = LayerMask.GetMask("Obstacles");
            TownPeopleLayout.AlleyFires = TownAlley.BarrelsInRect;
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

        // The world moved: everybody's place on the course is the same, their bodies go with it
        private void HandleShifted(Vector3 delta)
        {
            _riderPosition += delta;
            for (int i = 0; i < _people.Count; i++)
            {
                if (_people[i].IsActive) _people[i].Shift(delta);
            }
        }

        public void SetPlayer(GameObject player)
        {
            if (_tricks != null) _tricks.OnTrickCompleted -= HandleTrickCompleted;
            _player = player;
            _rider = player != null ? player.transform : null;
            _tricks = player != null ? player.GetComponent<TrickController>() : null;
            if (_tricks != null) _tricks.OnTrickCompleted += HandleTrickCompleted;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            _template = null;
            _templateSearched = false;
            _hasRider = false;
        }

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
            _cover = terrain != null ? terrain.PropCover : (Func<double, double, double>)null;
            _asked = false;
        }

        /// <summary>The street's cars, for those who want to cross; without them the road is always clear.</summary>
        public void SetTraffic(TownTraffic traffic)
        {
            _traffic = traffic;
        }

        #region Runs

        private void EnsureSubscribed()
        {
            GameManager manager = GameManager.Instance;
            if (manager == _manager) return;
            Unsubscribe();
            _manager = manager;
            if (_manager == null) return;
            _manager.OnRunStarted += HandleRunStarted;
            _manager.OnReturnedToMenu += HandleRun;
        }

        private void Unsubscribe()
        {
            if (_manager == null) return;
            _manager.OnRunStarted -= HandleRunStarted;
            _manager.OnReturnedToMenu -= HandleRun;
            _manager = null;
        }

        private void HandleRunStarted()
        {
            HandleRun();
            _setsOff = true;
        }

        // A run begins or is over and done with: an empty street
        private void HandleRun()
        {
            for (int i = 0; i < _people.Count; i++)
            {
                if (_people[i].IsActive) _people[i].Leave();
                _people[i].Hush();
            }
            _spots.Clear();
            _tagged.Clear();
            _asked = false;
            _hasRider = false;
            _nextSettle = 0f;
            _advice.Stop();
            _setsOff = false;
            _ownGate.Reset();
            ResetLines();
        }

        private void ResetLines()
        {
            for (int i = 0; i < _lastLine.Length; i++) _lastLine[i] = -1;
        }

        // The first moment of a run, once the rider stands where it begins: what is true of it, and whose tips it hears
        private void SetOff(double z, float now)
        {
            _setsOff = false;
            if (z > SetsOffAbove || !SummitLayout.Enabled(_terrain.Features)) return;

            // A run cut short at once is not counted, but the next one still hears something new
            PlayerProgress progress = _manager.Progress;
            _adviceRun = Math.Max(progress != null ? progress.TotalRuns : 0, _adviceRun + 1);
            _adviceNeeds = NeedsOf(_manager.CurrentMode, _manager.CurrentDifficulty, progress);
            _advice.Start(now);
        }

        private static AdviceNeeds NeedsOf(GameMode mode, Difficulty difficulty, PlayerProgress progress)
        {
            AdviceNeeds met = AdviceNeeds.Always;
            if (GameModes.HasSasquatch(mode, difficulty)) met |= AdviceNeeds.Chase;
            if (mode != GameMode.Avalanche) met |= AdviceNeeds.Moose;
            if (mode != GameMode.Rescue) met |= AdviceNeeds.NoSled;
            if (progress == null || !progress.SnowBikeUnlocked) met |= AdviceNeeds.NoBike;
            if (!Cosmetics.RiderSkin(Cosmetics.Resolve(GameSettings.RiderSkin, progress != null ? progress.BestDistance : 0f)).ShootsPellets) met |= AdviceNeeds.Snowballs;
            return met;
        }

        /// <summary>
        /// What this one has to tell the rider now, in the words of the controls in use; null when it is not their turn, not
        /// their run, or not yet. ahead: how far uphill of them the rider is (m). TipSaid once it is out.
        /// </summary>
        internal string TipOf(in PersonSpot spot, float ahead, float now)
        {
            if (_quiet || spot.Advice == 0 || !_advice.IsDue(spot.Advice, ahead, now) || AdviceClock.VoiceOf(spot.Advice, _adviceRun) != spot.Voice) return null;
            return LiftAdvice.Get(spot.Voice, _adviceNeeds, AdviceClock.TurnOf(spot.Voice, _adviceRun), ControlScheme.Touch);
        }

        internal void TipSaid(in PersonSpot spot, float now) => _advice.Said(spot.Advice, now);

        // As high over his boots as a rider on the rug still is (m): not one in a jump over it
        private const float RugReach = 1.2f;

        /// <summary>Whether the rider is on Chris's rug (DogStory), and slow enough there to be asking, as at a mini game's mat.</summary>
        internal bool OnRugOf(in PersonSpot spot, float height, out bool slowly)
        {
            slowly = false;
            if (!GameModes.HasStops(_manager.CurrentMode)) return false;
            if (Mathf.Abs(_riderPosition.y - height) > RugReach || !DogStory.OnRug(spot.X, spot.Z, _riderPosition.x, CourseOrigin.CourseZ(_riderPosition.z))) return false;
            float kmh = _physics != null ? _physics.CurrentSpeedKmh : _riderVelocity.magnitude * 3.6f;
            slowly = CurlingMatRules.Ask(_physics == null || _physics.IsGrounded, _crash != null && _crash.IsDown, _manager.CurrentRun.Towing, kmh) == CurlingWelcome.Play;
            return true;
        }

        /// <summary>How far the rider is with the story of the dog (DogStorySteps).</summary>
        internal int StoryStep => _manager != null && _manager.Progress != null ? _manager.Progress.DogStory : DogStorySteps.Unheard;

        /// <summary>Chris has told it: from now on the dog can be found.</summary>
        internal void StoryTold()
        {
            if (StoryStep == DogStorySteps.Unheard) _manager.TellDogStory(DogStorySteps.Told);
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

        // Everybody near enough to see it, most of the time; the nearest may say so
        private void CheerTrick(bool plainAir)
        {
            float now = Time.time, nearest = CheerRange;
            PersonActor speaker = null;
            for (int i = 0; i < _people.Count; i++)
            {
                PersonActor person = _people[i];
                if (!person.CanCheer || person.RiderDistance > CheerRange) continue;
                if (Next01() < (plainAir ? 0.4f : 0.85f)) person.Cheer(now);
                if (person.RiderDistance >= nearest) continue;
                nearest = person.RiderDistance;
                speaker = person;
            }
            if (speaker != null && Next01() < (plainAir ? 0.25f : 0.65f)) speaker.Ask(PersonMoment.Cheer, now);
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
            Report("People switched off after an error: ", e);
            for (int i = 0; i < _people.Count; i++)
            {
                if (_people[i] != null) _people[i].gameObject.SetActive(false);
            }
        }

        private static void Report(string what, Exception e)
        {
            Debug.LogWarning("[PeopleDirector] " + what + e.Message);
        }

        private void Tick()
        {
            EnsureSubscribed();
            if (_manager == null || _rider == null || _terrain == null) return;

            GameState state = _manager.CurrentState;
            bool playing = state == GameState.Playing;
            double z = CourseOrigin.CourseZ(_rider.position.z);
            if (_warmed < PersonLooks.ShapeCount + PersonRules.Pool && NpcSpawnRules.CanWarmUp(playing, (float)z)) WarmUp();
            // Behind the title the top of the mountain is as busy as ever
            bool title = state == GameState.MainMenu && z < SummitLayout.To && SummitLayout.Enabled(_terrain.Features);
            if (!playing && !title && state != GameState.GameOver) return;
            _quiet = !playing;

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (dt <= 0f) return;
            float now = Time.time;
            FollowRider(dt);
            if (_setsOff && playing) SetOff(z, now);

            double x = _riderPosition.x;
            if (!_asked || _askedSeed != _terrain.Seed || Math.Abs(z - _askedZ) > AskDown || Math.Abs(x - _askedX) > AskAcross) AskAround(x, z);
            if (now >= _nextSettle)
            {
                _nextSettle = now + SettleSeconds;
                Settle(x, z);
            }

            for (int i = 0; i < _people.Count; i++)
            {
                if (_people[i].IsActive) _people[i].Tick(dt, now);
            }
        }

        private void FollowRider(float dt)
        {
            Vector3 position = _rider.position, moved = position - _riderPosition;
            // A run's start or a recovery is not speed, and nobody was in the way of it
            if (!_hasRider || moved.sqrMagnitude > PersonRules.TeleportStep * PersonRules.TeleportStep)
            {
                _riderVelocity = Vector3.zero;
                _fresh = true;
                _nextSettle = 0f;
            }
            else
            {
                _riderVelocity = Vector3.Lerp(_riderVelocity, moved / dt, 1f - Mathf.Exp(-14f * dt));
            }
            _hasRider = true;
            _riderPosition = position;
        }

        // Everybody who belongs anywhere near
        private void AskAround(double x, double z)
        {
            // A long way from where it was asked last (or never): nobody has been seen there yet
            if (!_asked || Math.Abs(z - _askedZ) > PersonRules.TeleportStep + AskDown) _fresh = true;
            _asked = true;
            _askedX = x;
            _askedZ = z;
            _askedSeed = _terrain.Seed;
            _light = TerrainGenerator.LightTreeLine;
            _spots.Clear();

            TerrainFeatureSettings features = _terrain.Features;
            if (features == null || !features.Enabled) return;

            const double across = PersonRules.Across + AskAcross;
            double from = z - PersonRules.Behind - AskDown, to = z + PersonRules.Ahead + AskDown;

            // Those at the top of the mountain, which has no sections yet
            if (SummitLayout.Reaches(from, to)) SummitPeopleLayout.PeopleInRect(_askedSeed, features, x - across, from, x + across, to, _light, _spots);
            if (!features.Sections) return;

            int street = _spots.Count;
            // Those who stroll are planned from the uphill end of their way
            TownPeopleLayout.SpotsInRect(_askedSeed, x - across, from - StreetReach, x + across, to, _spots);
            if (_light)
            {
                // Half of the street's places, whole pairs at a time, rather than all of them half as far
                int kept = street;
                for (int i = street; i < _spots.Count; i++)
                {
                    if (PersonRules.KeptWhenLight(_spots[i].Key)) _spots[kept++] = _spots[i];
                }
                _spots.RemoveRange(kept, _spots.Count - kept);
            }

            // The fishers of the frozen lake, by their holes
            if (LakeLayout.Reaches(from, to)) LakeLayout.Fishers(_askedSeed, x - across, from, x + across, to, _light, _spots);

            // Those of the light show and of the resort
            if (LightShowLayout.Reaches(from, to)) LightShowLayout.PeopleInRect(_askedSeed, x - across, from, x + across, to, _light, _spots);
            if (ResortLayout.Reaches(from, to)) ResortLayout.PeopleInRect(_askedSeed, x - across, from, x + across, to, _light, _spots);

            // Those who watch the ski jumps
            SkiJumpLayout.PeopleInRect(_askedSeed, features, x - across, from, x + across, to, _light, _spots);

            AskTheLodge(x, z, from, to);

            // Last, and after a phone's half have gone: he takes the place of whoever stands where he hides
            HikerLayout.Join(new HikerAsk(_askedSeed, features, _cover, x - across, from, x + across, to), _spots);

            // A race goes down where some of them would stand
            for (int i = _spots.Count - 1; i >= 0; i--)
            {
                if (Modes.DogRaceDirector.NeedsRoom(_spots[i].X, _spots[i].Z, PersonRoom)) _spots.RemoveAt(i);
            }
        }

        // From a sled's middle to somebody who stands beside its way (m)
        private const double PersonRoom = 1.9;

        private void AskTheLodge(double x, double z, double from, double to)
        {
            int cycle = CourseMap.CycleOf(z);
            if (cycle < 0) return;
            double lodge = CourseMap.SectionStart(CourseSection.Lodge, cycle);
            if (to < lodge || from > lodge + CourseMap.LodgeLength) return;
            double lane = CourseMap.LodgeLane(x);
            if (Math.Abs(x - lane) > LodgeLayout.Footprint + PersonRules.Across + AskAcross) return;
            LodgePeopleLayout.Spots(LodgeLayout.PlanAt(_askedSeed, cycle, (int)Math.Round(lane / CourseMap.LodgeLanePitch)), _spots);
        }

        // Bodies to those nearest, from those left behind
        private void Settle(double x, double z)
        {
            int free = 0;
            float worstScore = 0f;
            PersonActor worst = null;
            for (int i = 0; i < _people.Count; i++)
            {
                PersonActor person = _people[i];
                if (!person.IsActive)
                {
                    free++;
                    continue;
                }
                float px = (float)(person.Mind.X - x), pz = (float)(person.Mind.Z - z);
                // Knocked over: not taken away before they are up again and have said so to the end
                if ((person.HasToGetUp || person.IsTalking(Time.time)) && pz > -PersonRules.BehindDown && pz <= 0f && Math.Abs(px) <= PersonRules.Across) continue;
                float score = PersonRules.Score(px, pz);
                if (float.IsPositiveInfinity(score))
                {
                    person.Leave();
                    free++;
                }
                else if (score > worstScore && !person.IsTalking(Time.time) && !MustNotBeMissing(person.Spot))
                {
                    worstScore = score;
                    worst = person;
                }
            }
            int pool = _light ? PersonRules.LightPool : PersonRules.Pool;
            free += pool - _people.Count;

            for (int n = 0; n < pool; n++)
            {
                int best = NearestWaiting(x, z, out float score);
                if (best < 0) break;
                if (free <= 0)
                {
                    // Somebody far away makes room for somebody much nearer, once a time
                    if (worst == null || worstScore < PersonRules.KeepWithin || score + 15f > worstScore) break;
                    worst.Leave();
                    worst = null;
                    free++;
                }
                PersonActor body = FreeBody(pool);
                if (body == null) break;
                PersonSpot spot = _spots[best];
                if (!_bodies.TryGet(spot.Look, Template(), out Mesh mesh, out Material material)) break;
                body.Appear(spot, mesh, material, QualitySettings.GetQualityLevel() >= HighQuality);
                free--;
            }
            _fresh = false;
        }

        private int NearestWaiting(double x, double z, out float score)
        {
            int best = -1;
            score = float.PositiveInfinity;
            for (int i = 0; i < _spots.Count; i++)
            {
                PersonSpot spot = _spots[i];
                float dx = (float)(spot.X - x), dz = (float)(spot.Z - z), s = PersonRules.Score(dx, dz);
                if (MustNotBeMissing(spot)) s -= HikerFirst;
                if (s >= score) continue;
                // Nobody comes out of nowhere near the rider, unless the rider has
                if (!_fresh && PersonRules.Sudden(dx, dz, spot.Activity == PersonActivity.Walk ? (float)(spot.WalkToZ - z) : dz)) continue;
                if (IsOut(spot.Key)) continue;
                score = s;
                best = i;
            }
            return best;
        }

        // The hiker, one in a crowd, those the rider is to have a tip from, and Chris
        private static bool MustNotBeMissing(in PersonSpot spot) => spot.Hiker || spot.Advice > 0 || spot.Story;

        private bool IsOut(int key)
        {
            for (int i = 0; i < _people.Count; i++)
            {
                if (_people[i].IsActive && _people[i].Key == key) return true;
            }
            return false;
        }

        private PersonActor FreeBody(int pool)
        {
            for (int i = 0; i < _people.Count; i++)
            {
                // Not one whose words still hang there: the bubble would go over to somebody else
                if (!_people[i].IsActive && !_people[i].IsTalking(Time.time)) return _people[i];
            }
            return _people.Count < pool ? NewBody() : null;
        }

        private PersonActor NewBody()
        {
            var body = new GameObject("Person " + _people.Count);
            body.transform.SetParent(transform, false);
            PersonActor person = body.AddComponent<PersonActor>();
            person.Build(this);
            body.SetActive(false);
            _people.Add(person);
            return person;
        }

        // One thing a frame at a quiet moment: every shape's mesh, then the bodies, so that the first street costs nothing
        private void WarmUp()
        {
            try
            {
                if (_warmed < PersonLooks.ShapeCount) _bodies.Warm(_warmed);
                else if (_people.Count < (TerrainGenerator.LightTreeLine ? PersonRules.LightPool : PersonRules.Pool)) NewBody();
                _warmed++;
            }
            catch (Exception e)
            {
                // Whoever comes first still builds what is missing
                _warmed = int.MaxValue;
                Report("People not built ahead after an error: ", e);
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

        #region Sounds, puffs and words

        /// <summary>A line for a speaker (PersonLines.SpeakerOf) at a moment, never the one just heard.</summary>
        internal string PickLine(int speaker, PersonMoment moment)
        {
            int slot = speaker * PersonLines.MomentCount + (int)moment;
            int pick = NpcLines.Pick(PersonLines.Count(speaker, moment), Next01(), _lastLine[slot]);
            if (pick < 0) return null;
            _lastLine[slot] = pick;
            return PersonLines.Get(speaker, moment, pick);
        }

        // The listeners (bubbles, voices) belong to others: a fault there must not empty the street
        internal void Say(in ShoutInfo shout, Vector3 from, int voice)
        {
            if (_muted) return;
            try
            {
                ToyEvents.Shout(shout);
                ToyAudio.Shout(from, voice, shout.Mood);
            }
            catch (Exception e)
            {
                Mute(e);
            }
        }

        internal void Sound(ToyCue cue, Vector3 at, float volume)
        {
            if (_muted || _quiet || volume <= 0.01f) return;
            try
            {
                ToyAudio.PlayAt(cue, at, volume);
            }
            catch (Exception e)
            {
                Mute(e);
            }
        }

        private void Mute(Exception e)
        {
            _muted = true;
            Report("People's voices switched off after an error: ", e);
        }

        /// <summary>What a throw knocks off somebody: the riders' own puff.</summary>
        internal void Splat(in ShotInfo shot)
        {
            if (NpcDirector.Instance != null) NpcDirector.Instance.Splat(shot, Vector3.zero);
        }

        /// <summary>The hiker at a place (its key) was found, by a throw or by the board: news the first time on a run.</summary>
        internal void HikerFound(int key)
        {
            if (_tagged.Contains(key)) return;
            _tagged.Add(key);
            HikerEvents.RaiseTagged();
        }

        /// <summary>Snow thrown up where somebody goes over.</summary>
        internal void Puff(Vector3 at, Vector3 velocity)
        {
            Splat(new ShotInfo(AmmoKind.Snowball, at, Vector3.up, Vector3.up, 0f, Color.white, at - velocity.normalized));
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
