using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Lake;
using Shredsquatch.Modes;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Toys
{
    /// <summary>
    /// The peels on the snow. ToyEvents.PeelDropped puts one down, at most three at once (PeelPile), and whoever goes
    /// over one goes down in their own way: the player (CrashHandler.Slip), the riders and the patrol, the business
    /// mogul, the skaters, the people out for a walk, the animals, the cars and the Sasquatch. Nobody but the player
    /// has a body in the physics, so this one looks at them all, swept from where they were a frame ago. It allocates
    /// nothing a frame, builds the first peel when one is dropped, and does nothing at all while there is none. On
    /// "GameModes", in every mode.
    /// </summary>
    public sealed class PeelDirector : MonoBehaviour
    {
        private const string LitShader = "Universal Render Pipeline/Lit";
        private const string ModelKey = "Toys/Peel";

        // Seconds between two looks at the snow a peel lies on: it is drawn finer as the rider comes near
        private const float SettleEvery = 0.4f;
        private const float SettleRate = 6f;
        private const float SlopeStep = 0.35f;
        // Not every body moves in the same order as this looks: a little more than the last frame's step
        private const float StepSlack = 1.3f;

        private sealed class Body
        {
            public Transform Root;
            public Vector3 At;              // on the snow
            public float Floor;             // the snow as it was last looked up
            public Vector3 Way;             // flown off: which way
            public float Yaw, UntilSettle;
            public Quaternion Lie = Quaternion.identity;
        }

        private readonly PeelPile _pile = new PeelPile();
        private readonly Body[] _bodies = new Body[PeelRules.Bodies];
        private readonly List<RabbitActor> _rabbits = new List<RabbitActor>();

        private Transform _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private TerrainGenerator _terrain;
        private SasquatchAI _sasquatch;
        private TownTraffic _traffic;
        private Vector3 _last;
        private bool _tracked, _subscribed, _off;
        private int _dropped;

        /// <summary>How many lie on the snow now (for tests).</summary>
        public int Lying => _pile.Lying;

        /// <summary>Where the peels lie, the ones that do (for tests and the camera).</summary>
        public void GetLying(List<Vector3> into)
        {
            into.Clear();
            for (int i = 0; i < _bodies.Length; i++)
            {
                if (_pile.StateOf(i) == PeelState.Lying) into.Add(_bodies[i].Root.position);
            }
        }

        /// <summary>Wired by SceneInitializer.WirePlayerInstance.</summary>
        public void SetPlayer(GameObject player)
        {
            _rider = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            _tracked = false;
        }

        /// <summary>Wired by SceneInitializer.WirePlayerInstance.</summary>
        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        /// <summary>Wired by SceneInitializer once it is on the slope.</summary>
        public void SetSasquatch(SasquatchAI sasquatch)
        {
            _sasquatch = sasquatch;
        }

        private void Awake()
        {
            _traffic = GetComponent<TownTraffic>();
            ToyEvents.PeelDropped += HandleDropped;
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnRunStarted += Clear;
            GameManager.Instance.OnReturnedToMenu += Clear;
            _subscribed = true;
        }

        private void OnDestroy()
        {
            ToyEvents.PeelDropped -= HandleDropped;
            CourseOrigin.Shifted -= HandleShifted;
            if (_subscribed && GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= Clear;
                GameManager.Instance.OnReturnedToMenu -= Clear;
            }
            for (int i = 0; i < _bodies.Length; i++)
            {
                if (_bodies[i] != null && _bodies[i].Root != null) Destroy(_bodies[i].Root.gameObject);
            }
        }

        private void HandleShifted(Vector3 delta)
        {
            _last += delta;
            for (int i = 0; i < _bodies.Length; i++)
            {
                Body body = _bodies[i];
                if (body == null || body.Root == null) continue;
                body.At += delta;
                body.Floor += delta.y;
                body.Root.position += delta;
            }
        }

        /// <summary>A new run, or the title: the snow is clean.</summary>
        private void Clear()
        {
            _pile.Clear();
            _tracked = false;
            for (int i = 0; i < _bodies.Length; i++) Hide(i);
        }

        private void Hide(int i)
        {
            if (_bodies[i] != null && _bodies[i].Root != null) _bodies[i].Root.gameObject.SetActive(false);
        }

        private void HandleDropped(Vector3 point)
        {
            GameManager game = GameManager.Instance;
            if (_off || game == null || game.CurrentState != GameState.Playing) return;

            try
            {
                PutDown(point);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void PutDown(Vector3 point)
        {
            int i = _pile.Put();
            Body body = _bodies[i];
            if (body == null || body.Root == null) body = _bodies[i] = Make();

            // On the snow as it is drawn, tipped with the slope
            if (RideLevels.TryDrawn(_terrain, point.x, point.y, point.z, out float snow)) point.y = snow;
            body.At = point;
            body.Floor = point.y;
            body.Yaw = 137f * _dropped++;
            body.UntilSettle = SettleEvery;
            body.Lie = Lie(point) * Quaternion.Euler(0f, body.Yaw, 0f);
            body.Root.gameObject.SetActive(true);
            Pose(i);
        }

        private Body Make()
        {
            var root = new GameObject("FourFlaps").transform;
            root.SetParent(transform, false);
            ArtMeshFactory.AttachModel(ModelKey, PeelArt.Build, root, FindTemplate());
            return new Body { Root = root };
        }

        // A lit material already on the rider, so that the peel is drawn with the scene's pipeline
        private Material FindTemplate()
        {
            if (_rider == null) return null;
            MeshRenderer[] renderers = _rider.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material material = renderers[i].sharedMaterial;
                if (material != null && material.shader != null && material.shader.name == LitShader && material.renderQueue < 3000) return material;
            }
            return null;    // the factory falls back to the pipeline's lit shader
        }

        private Quaternion Lie(Vector3 at)
        {
            RiverLevel level = RideLevels.At(_terrain, at.x, at.y, at.z);
            if (!RideLevels.TryDrawnOn(_terrain, level, at.x + SlopeStep, at.z, out float right) || !RideLevels.TryDrawnOn(_terrain, level, at.x - SlopeStep, at.z, out float left)
                || !RideLevels.TryDrawnOn(_terrain, level, at.x, at.z + SlopeStep, out float ahead) || !RideLevels.TryDrawnOn(_terrain, level, at.x, at.z - SlopeStep, out float behind))
            {
                return Quaternion.identity;
            }
            return Quaternion.FromToRotation(Vector3.up, new Vector3(left - right, 2f * SlopeStep, behind - ahead).normalized);
        }

        private void Update()
        {
            if (_off) return;
            GameManager game = GameManager.Instance;
            if (game == null || _pile.Empty)
            {
                _tracked = false;
                return;
            }
            GameState state = game.CurrentState;
            if (state == GameState.MainMenu || state == GameState.Film)
            {
                Clear();
                return;
            }
            // Paused it all waits; once the run is over the others ride on, and so do their feet
            if (state != GameState.Playing && state != GameState.GameOver) return;

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (dt <= 0f) return;

            try
            {
                Vector3 rider = _rider != null ? _rider.position : Vector3.zero;
                if (!_tracked) _last = rider;
                for (int i = 0; i < _bodies.Length; i++)
                {
                    if (!_pile.Ready(i)) continue;
                    if (_rider != null && rider.z - _bodies[i].At.z > PeelRules.KeptBehind)
                    {
                        _pile.Take(i);
                        Hide(i);
                        continue;
                    }
                    if (SomebodySlips(i, rider, dt, state == GameState.Playing, out Vector3 way, out bool player)) Used(i, way, player);
                }
                _last = rider;
                _tracked = _rider != null;

                _pile.Step(dt);
                for (int i = 0; i < _bodies.Length; i++)
                {
                    if (_pile.StateOf(i) == PeelState.None) Hide(i);
                    else
                    {
                        Settle(i, dt);
                        Pose(i);
                    }
                }
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        // A fault here must not count toward the game's error recovery: no peels for the rest of the session
        private void Fail(Exception e)
        {
            _off = true;
            Clear();
            Debug.LogWarning("[PeelDirector] switched off after an error: " + e.Message);
        }

        private void Used(int i, Vector3 way, bool player)
        {
            Body body = _bodies[i];
            _pile.Use(i);
            body.Way = new Vector3(way.x, 0f, way.z).normalized;
            if (player) ToyAudio.Play(ToyCue.PeelSlip);
            else if (_playing) ToyAudio.PlayAt(ToyCue.PeelSlip, body.At);     // not behind the results
            if (!player && SnowDust.Instance != null) SnowDust.Instance.Puff(body.At, way * 0.4f, 6, 0.7f, 2.2f);
        }

        // The snow under it, now that more of it may be drawn
        private void Settle(int i, float dt)
        {
            Body body = _bodies[i];
            if (_pile.StateOf(i) != PeelState.Lying) return;
            body.UntilSettle -= dt;
            if (body.UntilSettle <= 0f)
            {
                body.UntilSettle = SettleEvery;
                if (RideLevels.TryDrawn(_terrain, body.At.x, body.At.y, body.At.z, out float snow)) body.Floor = snow;
            }
            body.At.y = Mathf.MoveTowards(body.At.y, body.Floor, SettleRate * dt);
        }

        private void Pose(int i)
        {
            Body body = _bodies[i];
            float age = _pile.AgeOf(i), size;
            Vector3 at = body.At;
            Quaternion turn = body.Lie;
            switch (_pile.StateOf(i))
            {
                case PeelState.Flying:
                    PeelRules.Fly(age, out float along, out float up, out float over, out size);
                    at += body.Way * along + Vector3.up * up;
                    turn = Quaternion.AngleAxis(over, Vector3.Cross(Vector3.up, body.Way)) * turn;
                    break;
                case PeelState.Shrinking:
                    size = PeelRules.Shrink(age);
                    break;
                default:
                    size = PeelRules.Pop(age);
                    break;
            }
            body.Root.SetPositionAndRotation(at, turn);
            body.Root.localScale = new Vector3(size, size, size);
        }

        #region Who is on it

        private Vector3 _at;
        private float _dt;
        private bool _playing;

        private bool SomebodySlips(int i, Vector3 rider, float dt, bool playing, out Vector3 way, out bool player)
        {
            _at = _bodies[i].At;
            _dt = dt;
            player = false;

            _playing = playing;
            if (playing && _crash != null && _physics != null && _physics.IsGrounded && _pile.AgeOf(i) >= PeelRules.RiderAfter)
            {
                Vector3 a = _last - _at, b = rider - _at;
                if (PeelRules.Crossed(a.x, a.y, a.z, b.x, b.y, b.z, PeelRules.RiderHalf))
                {
                    way = _physics.Velocity;
                    if (_crash.Slip(_at))
                    {
                        player = true;
                        return true;
                    }
                }
            }
            return RiderSlips(out way) || SkaterSlips(out way) || WalkerSlips(out way) || SasquatchSlips(out way)
                || AnimalSlips(out way) || CarSlips(out way);
        }

        // Somebody at now, on their way at velocity, went over it this frame
        private bool Over(Vector3 now, Vector3 velocity, float half)
        {
            if (velocity.x * velocity.x + velocity.z * velocity.z < PeelRules.LeastSpeed * PeelRules.LeastSpeed) return false;
            Vector3 b = now - _at, a = b - velocity * (_dt * StepSlack);
            return PeelRules.Crossed(a.x, b.y, a.z, b.x, b.y, b.z, half);
        }

        private bool RiderSlips(out Vector3 way)
        {
            way = Vector3.zero;
            NpcDirector npcs = NpcDirector.Instance;
            for (int i = 0; npcs != null && i < npcs.RiderCount; i++)
            {
                NpcRider rider = npcs.RiderAt(i);
                if (rider == null || !rider.IsActive) continue;
                way = rider.transform.forward * rider.Speed;
                if (Over(rider.transform.position, way, PeelRules.RiderHalf) && npcs.Slip(rider)) return true;
            }
            return false;
        }

        private bool SkaterSlips(out Vector3 way)
        {
            way = Vector3.zero;
            LakeLifeDirector lake = LakeLifeDirector.Instance;
            for (int i = 0; lake != null && i < lake.Count; i++)
            {
                LakeActor actor = lake.ActorAt(i);
                if (actor == null || !actor.IsShown) continue;
                way = actor.Velocity;
                if (Over(actor.transform.position, way, PeelRules.WalkerHalf) && lake.Slip(i)) return true;
            }
            return false;
        }

        private bool WalkerSlips(out Vector3 way)
        {
            way = Vector3.zero;
            PeopleDirector people = PeopleDirector.Instance;
            if (people == null) return false;
            IReadOnlyList<PersonActor> all = people.People;
            for (int i = 0; i < all.Count; i++)
            {
                PersonActor person = all[i];
                if (person == null || !person.IsShown) continue;
                way = person.Velocity;
                if (Over(person.transform.position, way, PeelRules.WalkerHalf) && person.Slip()) return true;
            }
            return false;
        }

        private bool SasquatchSlips(out Vector3 way)
        {
            way = Vector3.zero;
            if (_sasquatch == null || !_sasquatch.IsActive) return false;
            way = _sasquatch.Velocity;
            return Over(_sasquatch.transform.position, way, PeelRules.SasquatchHalf) && _sasquatch.Slip();
        }

        private bool AnimalSlips(out Vector3 way)
        {
            way = Vector3.zero;
            WildlifeDirector wild = WildlifeDirector.Instance;
            if (wild == null) return false;

            BearActor bear = wild.Bears != null ? wild.Bears.Current : null;
            if (bear != null)
            {
                way = bear.Velocity;
                if (Over(bear.transform.position, way, PeelRules.AnimalHalf) && bear.Slip()) return true;
            }

            IReadOnlyList<ElkHerd> herds = wild.Elk != null ? wild.Elk.Herds : null;
            for (int h = 0; herds != null && h < herds.Count; h++)
            {
                IReadOnlyList<CritterBody> members = herds[h].Members;
                for (int i = 0; i < members.Count; i++)
                {
                    CritterBody elk = members[i];
                    if (elk == null || !elk.gameObject.activeSelf) continue;
                    way = elk.Velocity;
                    if (Over(elk.transform.position, way, PeelRules.AnimalHalf) && herds[h].Slip(elk)) return true;
                }
            }

            MooseActor moose = wild.Moose != null ? wild.Moose.Current : null;
            if (moose != null)
            {
                way = moose.Body.Velocity;
                if (Over(moose.transform.position, way, PeelRules.AnimalHalf) && moose.Slip()) return true;
            }

            for (int i = 0; wild.Foxes != null && i < FoxSpecies.PoolSize; i++)
            {
                SnowFox fox = wild.Foxes.FoxAt(i);
                if (fox == null || fox.Body == null) continue;
                way = fox.Body.Velocity;
                if (Over(fox.transform.position, way, PeelRules.WalkerHalf) && fox.Slip()) return true;
            }

            if (wild.Rabbits == null || wild.Rabbits.ActiveCount == 0) return false;
            wild.Rabbits.GetActive(_rabbits);
            for (int i = 0; i < _rabbits.Count; i++)
            {
                RabbitActor rabbit = _rabbits[i];
                if (rabbit.Body == null) continue;
                way = rabbit.Body.Velocity;
                if (Over(rabbit.transform.position, way, PeelRules.WalkerHalf) && rabbit.Slip()) return true;
            }
            return false;
        }

        // A car's front wheels, or all but
        private bool CarSlips(out Vector3 way)
        {
            way = Vector3.zero;
            TrafficSim sim = _traffic != null ? _traffic.Sim : null;
            // The cars stand where they are once the run is over
            if (sim == null || !_playing || !_traffic.IsOut) return false;
            IReadOnlyList<TownVehicle> vehicles = sim.Vehicles;
            for (int i = 0; i < vehicles.Count; i++)
            {
                TownVehicle v = vehicles[i];
                way = new Vector3(v.VX, 0f, v.VZ);
                float ahead = v.HalfLength * 0.7f * v.Heading;
                // The street is the snow the peel lies on
                var front = new Vector3(v.X + (v.Axis == 1 ? ahead : 0f), _at.y, v.Z + (v.Axis == 1 ? 0f : ahead));
                if (Over(front, way, v.HalfWidth) && _traffic.Slip(v.Id)) return true;
            }
            return false;
        }

        #endregion
    }
}
