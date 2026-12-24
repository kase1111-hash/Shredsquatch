using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Toys;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// One elk herd on the slope: a bull and his cows grazing in the open snow beside the rider's
    /// line. They lift their heads and watch the rider go by (ElkRules.WatchRange), and scatter
    /// when it comes close (ElkRules.ScatterRange), when the Sasquatch comes near, or when a throw
    /// hits one of them or lands close by: every elk gallops off its own way, away from the threat
    /// and across or down the slope, round the trees, kicking up snow and leaving prints, until
    /// nobody sees it any more.
    ///
    /// The herd's root carries this component and is the parent of its elk bodies (CritterBody),
    /// so a throw that hits any elk reaches the herd (IShotTarget). ElkSpecies places herds,
    /// ticks them and takes them back when they are gone; they are pooled, so a herd that has left
    /// may come back elsewhere as a new one.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ElkHerd : MonoBehaviour, IShotTarget
    {
        // Grazing: a slow step now and then, never far from where the elk was placed
        private const float HomeRadius = 4f;
        private const float StepTurnRate = 0.6f;
        private const float StepAccel = 1.5f;

        // Watching: heads come up in a ripple and follow the rider; the body turns when the neck runs out
        private const float BlendRate = 2.5f;
        private const float LookRate = 5f;
        private const float NeckReach = 85f;
        private const float BullReach = 30f;
        private const float BullTurnChance = 0.6f;
        private const float WatchTurnRate = 0.9f;
        private const float ShuffleSpeed = 0.35f;

        // Fleeing
        private const float GallopAccel = 9f;
        private const float FleeTurnRate = 4f;
        private const float ProbeEvery = 0.1f;
        private const float AvoidHold = 0.5f;
        private const float ProbeRadius = 1.4f;
        private const float BackTowardThreat = 110f;
        private const float BoxedInSpeed = 0.4f;
        private const int KickStrides = 3;
        private static readonly float[] ProbeTurns = { 0f, 30f, -30f, 60f, -60f, 90f, -90f };

        // Ground and pose
        private const float MinNormalY = 0.8f;
        private const float NormalRate = 8f;
        private const float ContactRange = 45f;
        private const float PoseRange = 220f;

        // Leaving
        private const float CheckEvery = 0.25f;
        private const float HideAfterRun = 2f;
        private const float RunOverstay = 4f;
        private const float GiveUpAfter = 4f;
        private const float BehindMargin = 15f;
        private const float EndMargin = 100f;

        // Prints in the snow (the track system's prints last 40 s)
        private const float PrintLife = 40f;

        private enum Graze
        {
            HeadDown,
            Step,
            HeadUp
        }

        // One elk of the herd: where it stands, what it is doing, and its body
        private sealed class Elk
        {
            public CritterBody Body;
            public CritterKind Kind;
            public int Slot;
            public bool Out;

            public float X;
            public float Y;
            public float Z;
            public float Yaw;
            public float TurnRate;
            public float Speed;
            public Vector3 Normal = Vector3.up;
            public float Skid = -1f;            // seconds since its hooves went from under it, below 0 for not at all
            public float Unloaded;
            public float RiderDistance;

            public float HomeX;
            public float HomeZ;
            public Graze Action;
            public float ActionLeft;
            public float StepSpeed;
            public float StepYaw;
            public float GlanceYaw;
            public uint Noise;

            public float GrazeAmount = 1f;
            public float AlertAmount;
            public float LookYaw;
            public float LookPitch;
            public float Delay;

            public float Heading;
            public float Avoid;
            public float AvoidLeft;
            public float AvoidSide = 1f;
            public float ProbeLeft;
            public bool Boxed;
            public float Gallop;
            public float RunLeft;
            public float Ran;
            public int Kicks;
            public bool Launched;
        }

        private readonly List<CritterBody> _members = new List<CritterBody>(ElkRules.MaxHerd);
        private readonly ElkMind _mind = new ElkMind();
        private readonly Elk[] _slots = new Elk[ElkRules.MaxHerd];
        private readonly Elk[] _herd = new Elk[ElkRules.MaxHerd];
        private readonly Elk[] _runners = new Elk[ElkRules.MaxHerd];
        private readonly float[] _lateral = new float[ElkRules.MaxHerd];
        private readonly float[] _headings = new float[ElkRules.MaxHerd];

        private WildlifeDirector _director;
        private Action<ShotLanded> _onShotLanded;
        private int _count;
        private int _key;
        private bool _out;
        private bool _broken;
        private bool _startled;
        private bool _bullTurns;
        private float _away;
        private float _nearest = float.MaxValue;
        private float _nearestSasquatch = float.MaxValue;
        private float _checkLeft;

        #region For scripted use and tests

        /// <summary>What the herd is doing: Gone once it has left the slope (or before it is placed).</summary>
        public ElkState State => _out ? _mind.State : ElkState.Gone;

        /// <summary>The herd's elk, the bull first when there is one. Empty once the herd is gone.</summary>
        public IReadOnlyList<CritterBody> Members => _members;

        /// <summary>The middle of the elk still on the slope (the herd's last place once they are gone).</summary>
        public Vector3 Centre
        {
            get
            {
                Vector3 sum = Vector3.zero;
                int count = 0;
                for (int i = 0; i < _count; i++)
                {
                    Elk elk = _herd[i];
                    if (!elk.Out) continue;
                    sum += new Vector3(elk.X, elk.Y, elk.Z);
                    count++;
                }
                return count > 0 ? sum / count : transform.position;
            }
        }

        /// <summary>
        /// Scare the herd away from threat (a point in the world), for scripted use and tests: every
        /// elk breaks and gallops off. Nothing happens to a herd that is already running or gone.
        /// </summary>
        public void Scatter(Vector3 threat)
        {
            if (!_out || _mind.State == ElkState.Fleeing || _mind.State == ElkState.Gone) return;

            ElkNews news = _mind.Startle();
            Break(threat);
            if (news == ElkNews.Scattered) Tell(WildlifeMoment.HerdScattered);
        }

        /// <summary>One of them trod on something slippery: it skids round once, and off they all go. False when it is skidding already.</summary>
        internal bool Slip(CritterBody body)
        {
            if (!_out || _director == null || body == null) return false;
            for (int i = 0; i < _count; i++)
            {
                Elk elk = _herd[i];
                if (!elk.Out || elk.Body != body) continue;
                if (elk.Skid >= 0f) return false;
                elk.Skid = 0f;
                _director.Puff(body.transform.position + Vector3.up * 0.2f, elk.Body.Velocity * 0.5f + Vector3.up, 9, 2.2f, 0.08f, elk.Y);
                Scatter(body.transform.position + Forward(elk.Yaw) * 2f);
                return true;
            }
            return false;
        }

        /// <summary>A throw hit one of the elk: a puff of snow off its coat and the herd scatters. No points.</summary>
        public bool OnShot(ShotInfo shot)
        {
            if (!_out || _director == null) return false;

            Elk struck = NearestTo(shot.Point);
            float floor = struck != null ? struck.Y : shot.Point.y - 1f;
            Vector3 carried = struck != null ? struck.Body.Velocity : Vector3.zero;
            bool pellet = shot.Ammo == AmmoKind.Pellet;
            _director.Puff(shot.Point, carried, pellet ? 4 : 9, pellet ? 1.6f : 2.2f, pellet ? 0.035f : 0.08f, floor);

            Scatter(shot.ShooterPosition);
            return true;
        }

        #endregion

        #region For ElkSpecies

        /// <summary>On the slope now (placed and not yet gone).</summary>
        internal bool IsOut => _out;

        /// <summary>
        /// Make the herd's bodies (a bull and the most cows a herd has), all hidden until it is
        /// placed. template is the URP/Lit material to copy, snow the slope's own (both may be null).
        /// </summary>
        internal void Build(WildlifeDirector director, Material template, Material snow)
        {
            _director = director;
            _onShotLanded = HandleShotLanded;

            for (int slot = 0; slot < _slots.Length; slot++)
            {
                CritterKind kind = slot == 0 ? CritterKind.ElkBull : CritterKind.ElkCow;
                CritterBody body = CritterBody.Create(kind, transform, template, snow);
                body.gameObject.SetActive(false);
                _slots[slot] = new Elk { Body = body, Kind = kind, Slot = slot };
            }
        }

        /// <summary>
        /// Put count elk on the slope at spots (on the ground), facing yaws (degrees), and let them
        /// graze. key seeds the herd's own rolls (gallops, how long each runs). The first is the
        /// bull when count is at least two.
        /// </summary>
        internal void Place(int count, Vector3[] spots, float[] yaws, int key)
        {
            count = ElkRules.ClampCount(count);
            _count = count;
            _key = key;
            _mind.Reset();
            _broken = false;
            _startled = false;
            _nearest = float.MaxValue;
            _nearestSasquatch = float.MaxValue;
            _checkLeft = CheckEvery;
            _bullTurns = _director.Roll(key, 7, WildlifeRules.SaltElkChance) < BullTurnChance;

            for (int i = 0; i < _slots.Length; i++) _slots[i].Out = false;

            _members.Clear();
            Vector3 middle = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                // A lone elk is a cow: the bull's body only stands with a herd
                Elk elk = count >= 2 ? _slots[i] : _slots[1];
                _herd[i] = elk;
                _members.Add(elk.Body);
                Settle(elk, spots[i], yaws[i], i);
                middle += spots[i];
            }

            // Each placed herd's bull wears the antlers its own key picks, not its pooled root's
            if (count >= 2) _herd[0].Body.SetVariant(key);

            transform.position = middle / count;
            _out = true;
            gameObject.SetActive(true);

            for (int i = 0; i < count; i++)
            {
                Elk elk = _herd[i];
                elk.Body.gameObject.SetActive(true);
                PlaceBody(elk);
                elk.Body.SnapPose();
                elk.Body.Animate(0f, Motion(elk));
            }
        }

        /// <summary>
        /// One frame: sense the rider, the Sasquatch and any near miss (only when reactive: in a
        /// run, not behind the results), then move, pose and take away whoever is done.
        /// </summary>
        internal void Tick(float dt, bool reactive)
        {
            if (!_out || _director == null) return;

            Vector3 rider = _director.RiderPosition;
            Measure(rider);

            ElkState before = _mind.State;
            if (reactive) React(dt, rider);
            else _startled = false;
            ElkState now = _mind.State;
            if (now != before) Turn(before, now);

            for (int i = 0; i < _count; i++)
            {
                Elk elk = _herd[i];
                if (!elk.Out) continue;

                switch (now)
                {
                    case ElkState.Watching:
                        Watch(elk, dt, rider);
                        break;
                    case ElkState.Fleeing:
                        Flee(elk, dt);
                        break;
                    default:
                        GrazeStep(elk, dt);
                        break;
                }

                Move(elk, dt);
                Pose(elk, dt);
            }

            _checkLeft -= dt;
            if (_checkLeft <= 0f)
            {
                _checkLeft = CheckEvery;
                CheckLeaving(rider);
            }
        }

        /// <summary>The world moved by delta (CourseOrigin): the herd goes with it (its bodies hang on this object).</summary>
        internal void Shift(Vector3 delta)
        {
            if (!_out) return;
            transform.position += delta;
            for (int i = 0; i < _slots.Length; i++)
            {
                Elk elk = _slots[i];
                if (elk == null) continue;
                elk.Y += delta.y;
                elk.Z += delta.z;
                elk.HomeZ += delta.z;
            }
        }

        /// <summary>Off the slope at once: every body hidden, the herd gone (back to the pool).</summary>
        internal void Retire()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                Elk elk = _slots[i];
                if (elk == null) continue;
                elk.Out = false;
                if (elk.Body != null)
                {
                    elk.Body.Velocity = Vector3.zero;
                    elk.Body.gameObject.SetActive(false);
                }
            }

            _mind.Leave();
            _members.Clear();
            _count = 0;
            _out = false;
            _startled = false;
            gameObject.SetActive(false);
        }

        #endregion

        private void OnEnable()
        {
            if (_onShotLanded != null) ToyEvents.ShotLandedAt += _onShotLanded;
        }

        private void OnDisable()
        {
            if (_onShotLanded != null) ToyEvents.ShotLandedAt -= _onShotLanded;
        }

        // A throw landed somewhere: close to an elk, the herd bolts (next tick, not inside the event)
        private void HandleShotLanded(ShotLanded shot)
        {
            if (!_out || _mind.State == ElkState.Fleeing || _mind.State == ElkState.Gone) return;

            Elk nearest = NearestTo(shot.Point);
            if (nearest == null) return;
            float distance = Vector3.Distance(shot.Point, new Vector3(nearest.X, nearest.Y, nearest.Z));
            if (ElkRules.IsNearMiss(distance)) _startled = true;
        }

        #region Senses

        // How far the rider and the Sasquatch are from the nearest elk (across the snow)
        private void Measure(Vector3 rider)
        {
            bool sasquatch = _director.SasquatchActive;
            Vector3 beast = _director.SasquatchPosition;
            float nearest = float.MaxValue;
            float nearestBeast = float.MaxValue;

            for (int i = 0; i < _count; i++)
            {
                Elk elk = _herd[i];
                if (!elk.Out) continue;

                elk.RiderDistance = Planar(elk, rider);
                nearest = Mathf.Min(nearest, elk.RiderDistance);
                if (sasquatch) nearestBeast = Mathf.Min(nearestBeast, Planar(elk, beast));
            }

            _nearest = nearest;
            _nearestSasquatch = nearestBeast;
        }

        private void React(float dt, Vector3 rider)
        {
            if (_startled)
            {
                _startled = false;
                Scatter(rider);
                return;
            }

            ElkNews news = _mind.Sense(dt, _nearest, _nearestSasquatch);
            if (_mind.State == ElkState.Fleeing && !_broken)
            {
                Vector3 threat = _nearest <= ElkRules.ScatterRange ? rider : _director.SasquatchPosition;
                Break(threat);
            }

            if (news == ElkNews.Alerted) Tell(WildlifeMoment.HerdAlerted);
            else if (news == ElkNews.Scattered) Tell(WildlifeMoment.HerdScattered);
        }

        // Heads up one after another as the herd starts watching; back down to grazing when it settles
        private void Turn(ElkState before, ElkState now)
        {
            for (int i = 0; i < _count; i++)
            {
                Elk elk = _herd[i];
                if (now == ElkState.Watching)
                {
                    elk.Delay = 0.08f * i + 0.25f * Noise(elk);
                }
                else if (now == ElkState.Grazing && before == ElkState.Watching)
                {
                    elk.Delay = 0f;
                    elk.Action = Graze.HeadUp;
                    elk.ActionLeft = 0.5f + 2f * Noise(elk);
                    elk.GlanceYaw = elk.LookYaw;
                }
            }
        }

        // The herd breaks: a fan of headings away from the threat, one per elk by where it stands
        private void Break(Vector3 threat)
        {
            _broken = true;
            Vector3 middle = Centre;
            Vector3 forward = _director.RiderForward;
            float fallback = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            _away = ElkRules.AwayYaw(middle.x - threat.x, middle.z - threat.z, fallback);

            int runners = 0;
            for (int i = 0; i < _count; i++)
            {
                Elk elk = _herd[i];
                if (!elk.Out) continue;
                _lateral[runners] = ElkRules.Lateral(_away, elk.X - middle.x, elk.Z - middle.z);
                _runners[runners] = elk;
                runners++;
            }
            if (runners == 0) return;

            float spread = ElkRules.Spread(_director.Roll(_key, 11, WildlifeRules.SaltElkChance), runners);
            ElkRules.Scatter(_away, runners, spread, _lateral, _headings);

            for (int k = 0; k < runners; k++)
            {
                Elk elk = _runners[k];
                elk.Heading = _headings[k];
                elk.Gallop = ElkRules.GallopSpeed(_director.Roll(_key, 20 + elk.Slot, WildlifeRules.SaltElkChance));
                elk.RunLeft = ElkRules.RunSeconds(_director.Roll(_key, 30 + elk.Slot, WildlifeRules.SaltElkChance));
                elk.Ran = 0f;
                elk.Kicks = KickStrides;
                elk.Launched = false;
                elk.Avoid = 0f;
                elk.AvoidLeft = 0f;
                elk.AvoidSide = _lateral[k] >= 0f ? 1f : -1f;
                elk.ProbeLeft = 0.02f * k;
                elk.Boxed = false;

                // The one nearest the threat goes first, the rest a beat after
                int closer = 0;
                float distance = Planar(elk, threat);
                for (int j = 0; j < runners; j++)
                {
                    if (j != k && Planar(_runners[j], threat) < distance) closer++;
                }
                elk.Delay = 0.12f * closer + 0.1f * Noise(elk);
            }
        }

        #endregion

        #region What each elk does

        private void GrazeStep(Elk elk, float dt)
        {
            elk.ActionLeft -= dt;
            if (elk.ActionLeft <= 0f) PickGrazing(elk);

            float speed = 0f;
            elk.TurnRate = 0f;
            if (elk.Action == Graze.Step)
            {
                // Wandering off: the next steps lead back
                float hx = elk.HomeX - elk.X;
                float hz = elk.HomeZ - elk.Z;
                if (hx * hx + hz * hz > HomeRadius * HomeRadius) elk.StepYaw = Mathf.Atan2(hx, hz) * Mathf.Rad2Deg;
                TurnToward(elk, elk.StepYaw, StepTurnRate, dt);
                speed = elk.StepSpeed;
            }

            elk.Speed = Mathf.MoveTowards(elk.Speed, speed, StepAccel * dt);
            elk.GrazeAmount = Mathf.MoveTowards(elk.GrazeAmount, elk.Action == Graze.HeadUp ? 0.15f : 1f, 1.5f * dt);
            elk.AlertAmount = Mathf.MoveTowards(elk.AlertAmount, 0f, dt);

            float lookYaw = elk.Action == Graze.HeadUp ? elk.GlanceYaw : 0f;
            Look(elk, lookYaw, 0f, dt);
        }

        private void PickGrazing(Elk elk)
        {
            float roll = Noise(elk);
            if (roll < 0.45f)
            {
                elk.Action = Graze.Step;
                elk.ActionLeft = 1.2f + 1.3f * Noise(elk);
                elk.StepSpeed = 0.35f + 0.35f * Noise(elk);
                elk.StepYaw = elk.Yaw + (Noise(elk) - 0.5f) * 60f;
            }
            else if (roll < 0.75f)
            {
                elk.Action = Graze.HeadUp;
                elk.ActionLeft = 1.5f + 1.5f * Noise(elk);
                elk.GlanceYaw = (Noise(elk) - 0.5f) * 1.2f;
            }
            else
            {
                elk.Action = Graze.HeadDown;
                elk.ActionLeft = 2f + 3f * Noise(elk);
            }
        }

        private void Watch(Elk elk, float dt, Vector3 rider)
        {
            if (elk.Delay > 0f)
            {
                // Not looked up yet
                elk.Delay -= dt;
                elk.Speed = Mathf.MoveTowards(elk.Speed, 0f, StepAccel * dt);
                elk.TurnRate = 0f;
                return;
            }

            elk.GrazeAmount = Mathf.MoveTowards(elk.GrazeAmount, 0f, BlendRate * dt);
            elk.AlertAmount = Mathf.MoveTowards(elk.AlertAmount, 1f, BlendRate * dt);

            // Where the rider is, seen from the elk's head
            float head = CritterSize.Of(elk.Kind).Shoulder + 0.35f;
            float dx = rider.x - elk.X;
            float dz = rider.z - elk.Z;
            float dy = rider.y + 1.2f - (elk.Y + head);
            float bearing = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
            float off = Mathf.DeltaAngle(elk.Yaw, bearing);

            // The neck turns so far; past that the body turns (the bull may face the rider square on)
            float reach = elk.Kind == CritterKind.ElkBull && _bullTurns ? BullReach : NeckReach;
            float speed = 0f;
            elk.TurnRate = 0f;
            if (Mathf.Abs(off) > reach)
            {
                TurnToward(elk, bearing - Mathf.Sign(off) * (reach - 10f), WatchTurnRate, dt);
                speed = ShuffleSpeed;
                off = Mathf.DeltaAngle(elk.Yaw, bearing);
            }
            elk.Speed = Mathf.MoveTowards(elk.Speed, speed, StepAccel * dt);

            float flat = Mathf.Sqrt(dx * dx + dz * dz);
            Look(elk, off * Mathf.Deg2Rad, -Mathf.Atan2(dy, Mathf.Max(flat, 0.1f)), dt);
        }

        private void Flee(Elk elk, float dt)
        {
            elk.GrazeAmount = Mathf.MoveTowards(elk.GrazeAmount, 0f, 4f * dt);
            if (elk.Delay > 0f)
            {
                // A beat with the head up, then off
                elk.Delay -= dt;
                elk.AlertAmount = Mathf.MoveTowards(elk.AlertAmount, 1f, 4f * dt);
                elk.TurnRate = 0f;
                return;
            }

            if (!elk.Launched)
            {
                elk.Launched = true;
                Vector3 feet = new Vector3(elk.X, elk.Y + 0.1f, elk.Z);
                Vector3 kick = -Forward(elk.Heading) * 3f + Vector3.up * 1.5f;
                _director.Puff(feet, kick, 6, 2f, 0.08f, elk.Y);
            }

            elk.Ran += dt;
            elk.RunLeft -= dt;
            elk.AlertAmount = Mathf.MoveTowards(elk.AlertAmount, 0.5f, dt);

            elk.ProbeLeft -= dt;
            if (elk.ProbeLeft <= 0f)
            {
                elk.ProbeLeft = ProbeEvery;
                Probe(elk);
            }
            if (elk.AvoidLeft > 0f) elk.AvoidLeft -= dt;
            else elk.Avoid = 0f;

            TurnToward(elk, elk.Heading + elk.Avoid, FleeTurnRate, dt);
            float top = elk.Boxed ? elk.Gallop * BoxedInSpeed : elk.Gallop;
            elk.Speed = Mathf.MoveTowards(elk.Speed, top, GallopAccel * dt);
            Look(elk, 0f, 0f, dt);
        }

        // Look ahead: the way it means to go if that is clear, else the nearest clear way that is
        // still away from the threat (the outside of the herd first)
        private void Probe(Elk elk)
        {
            float ahead = 3f + 0.5f * Mathf.Max(elk.Speed, 4f);
            for (int k = 0; k < ProbeTurns.Length; k++)
            {
                float offset = ProbeTurns[k] * elk.AvoidSide;
                float yaw = elk.Heading + offset;
                if (Mathf.Abs(Mathf.DeltaAngle(yaw, _away)) > BackTowardThreat) continue;
                if (!IsWayClear(elk, yaw, ahead)) continue;

                elk.Avoid = offset;
                elk.AvoidLeft = offset != 0f ? AvoidHold : 0f;
                elk.Boxed = false;
                return;
            }

            // Nowhere clear: slow down, and look the other way round first next time
            elk.Boxed = true;
            elk.AvoidSide = -elk.AvoidSide;
        }

        private bool IsWayClear(Elk elk, float yaw, float ahead)
        {
            Vector3 way = Forward(yaw);
            for (int step = 1; step <= 2; step++)
            {
                float distance = ahead * 0.5f * step;
                float x = elk.X + way.x * distance;
                float z = elk.Z + way.z * distance;
                if (!_director.TryGetGround(x, z, out float height, out Vector3 normal)) return false;
                if (normal.y < MinNormalY) return false;
                if (!_director.IsClear(new Vector3(x, height, z), ProbeRadius)) return false;
            }
            return true;
        }

        private void Look(Elk elk, float yaw, float pitch, float dt)
        {
            float blend = 1f - Mathf.Exp(-LookRate * dt);
            elk.LookYaw = Mathf.Lerp(elk.LookYaw, Mathf.Clamp(yaw, -1.6f, 1.6f), blend);
            elk.LookPitch = Mathf.Lerp(elk.LookPitch, Mathf.Clamp(pitch, -0.7f, 0.7f), blend);
        }

        private static void TurnToward(Elk elk, float yaw, float rate, float dt)
        {
            float most = rate * Mathf.Rad2Deg * dt;
            float step = Mathf.Clamp(Mathf.DeltaAngle(elk.Yaw, yaw), -most, most);
            elk.Yaw = ElkRules.Wrap180(elk.Yaw + step);
            elk.TurnRate = dt > 0f ? step * Mathf.Deg2Rad / dt : 0f;
        }

        #endregion

        #region Moving and posing

        // A new elk on the slope at spot, facing yaw, grazing
        private void Settle(Elk elk, Vector3 spot, float yaw, int index)
        {
            elk.Out = true;
            elk.X = spot.x;
            elk.Y = spot.y;
            elk.Z = spot.z;
            elk.Yaw = ElkRules.Wrap180(yaw);
            elk.HomeX = spot.x;
            elk.HomeZ = spot.z;
            elk.Speed = 0f;
            elk.TurnRate = 0f;
            elk.Unloaded = 0f;
            elk.RiderDistance = float.MaxValue;
            elk.Normal = _director.TryGetGround(spot.x, spot.z, out _, out Vector3 normal) ? normal : Vector3.up;

            elk.Noise = (uint)(_key * 73856093 ^ (index + 1) * 19349663) | 1u;
            elk.Action = Graze.HeadDown;
            elk.ActionLeft = 4f * Noise(elk);
            elk.GrazeAmount = 1f;
            elk.AlertAmount = 0f;
            elk.LookYaw = 0f;
            elk.LookPitch = 0f;
            elk.Delay = 0f;

            elk.Heading = elk.Yaw;
            elk.Avoid = 0f;
            elk.AvoidLeft = 0f;
            elk.Boxed = false;
            elk.Ran = 0f;
            elk.RunLeft = 0f;
            elk.Kicks = 0;
            elk.Launched = false;
            elk.Skid = -1f;
        }

        // Along the way it faces, then onto the snow
        private void Move(Elk elk, float dt)
        {
            Vector3 way = Forward(elk.Yaw);
            elk.X += way.x * elk.Speed * dt;
            elk.Z += way.z * elk.Speed * dt;

            if (_director.TryGetGround(elk.X, elk.Z, out float height, out Vector3 normal))
            {
                // Close to the rider the hooves stand on the snow as it is drawn
                if (elk.RiderDistance < ContactRange && _director.TryGetSnow(elk.X, elk.Z, height, out float snow)) height = snow;

                elk.Y = height;
                elk.Normal = Vector3.Slerp(elk.Normal, normal, 1f - Mathf.Exp(-NormalRate * dt));
                elk.Unloaded = 0f;
            }
            else
            {
                elk.Unloaded += dt;
            }

            if (elk.Skid >= 0f)
            {
                elk.Skid += dt;
                if (elk.Skid >= SlipRules.AnimalSeconds) elk.Skid = -1f;
            }
            PlaceBody(elk);
            elk.Body.Velocity = way * elk.Speed;
        }

        private void PlaceBody(Elk elk)
        {
            Quaternion facing = Facing(elk.Yaw, elk.Normal);
            if (elk.Skid >= 0f) facing *= Quaternion.Euler(0f, SlipRules.Skid(elk.Skid, SlipRules.AnimalSeconds, 1, (elk.Slot & 1) == 0 ? 1 : -1), 0f);
            elk.Body.transform.SetPositionAndRotation(new Vector3(elk.X, elk.Y, elk.Z), facing);
        }

        // Pose the body (always close by, else only while somebody sees it), then its prints and the snow its first strides throw up
        private void Pose(Elk elk, float dt)
        {
            CritterBody body = elk.Body;
            bool near = elk.RiderDistance < ContactRange;
            if (!near && !(body.IsVisible && elk.RiderDistance < PoseRange)) return;

            body.Animate(dt, Motion(elk));

            int falls = body.FootfallCount;
            if (falls <= 0) return;

            CritterSize size = CritterSize.Of(elk.Kind);
            float strength = Mathf.Lerp(0.45f, 0.85f, Mathf.Clamp01(elk.Speed / 8f));
            for (int i = 0; i < falls; i++)
            {
                Vector3 at = body.FootfallPosition(i);
                _director.Print(at, body.FootfallYaw(i), size.PrintLength, size.PrintWidth, strength, PrintLife);

                if (elk.Kicks <= 0 || _mind.State != ElkState.Fleeing) continue;
                elk.Kicks--;
                Vector3 kick = -Forward(elk.Yaw) * 2.5f + Vector3.up * 1.2f;
                _director.Puff(at + Vector3.up * 0.05f, kick, 4, 1.8f, 0.07f, at.y);
            }
        }

        private CritterMotion Motion(Elk elk)
        {
            return new CritterMotion
            {
                Speed = elk.Speed,
                TurnRate = elk.TurnRate,
                LookYaw = elk.LookYaw,
                LookPitch = elk.LookPitch,
                Graze = elk.GrazeAmount,
                Alert = elk.AlertAmount,
                Stumble = elk.Skid >= 0f ? SlipRules.Stagger(elk.Skid, SlipRules.AnimalSeconds) : 0f
            };
        }

        // Turned to yaw and pitched to the slope along that way, never rolled across it
        private static Quaternion Facing(float yaw, Vector3 normal)
        {
            Vector3 forward = Forward(yaw);
            var right = new Vector3(forward.z, 0f, -forward.x);
            Vector3 along = forward;
            if (normal.y > 0.2f)
            {
                along.y = -(normal.x * forward.x + normal.z * forward.z) / normal.y;
                along.Normalize();
            }
            return Quaternion.LookRotation(along, Vector3.Cross(along, right));
        }

        private static Vector3 Forward(float yaw)
        {
            float radians = yaw * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
        }

        #endregion

        #region Leaving

        private void CheckLeaving(Vector3 rider)
        {
            if (_nearest > WildlifeRules.DespawnDistance)
            {
                Retire();
                return;
            }

            if (_mind.State == ElkState.Fleeing)
            {
                // Each runner leaves once its run is over (or it is at the end of the snow) and
                // nobody sees it, or once it has run a little and gone out of sight
                int left = 0;
                for (int i = 0; i < _count; i++)
                {
                    Elk elk = _herd[i];
                    if (!elk.Out) continue;

                    bool done = elk.RunLeft <= 0f
                        || WildlifeRange.SnowLeft(CourseOrigin.CourseZ(elk.Z)) < EndMargin;
                    bool leave = elk.Unloaded > GiveUpAfter || elk.RunLeft <= -RunOverstay
                        || ((done || elk.Ran >= HideAfterRun) && Unseen(elk));
                    if (leave) Hide(elk);
                    else left++;
                }
                if (left == 0) Retire();
                return;
            }

            // A standing herd leaves once the rider has gone by and nobody sees it, or the snow under it is gone
            Vector3 forward = _director.RiderForward;
            bool behind = true;
            for (int i = 0; i < _count; i++)
            {
                Elk elk = _herd[i];
                if (!elk.Out) continue;
                if (elk.Unloaded > GiveUpAfter)
                {
                    Retire();
                    return;
                }

                float ahead = (elk.X - rider.x) * forward.x + (elk.Z - rider.z) * forward.z;
                if (ahead > -BehindMargin) behind = false;
            }
            if (!behind) return;

            for (int i = 0; i < _count; i++)
            {
                Elk elk = _herd[i];
                if (elk.Out && !Unseen(elk)) return;
            }
            Retire();
        }

        private bool Unseen(Elk elk)
        {
            if (elk.Body.IsVisible) return false;
            return _director.OutOfSight(new Vector3(elk.X, elk.Y, elk.Z), CritterSize.Of(elk.Kind).Height);
        }

        private static void Hide(Elk elk)
        {
            elk.Out = false;
            elk.Body.Velocity = Vector3.zero;
            elk.Body.gameObject.SetActive(false);
        }

        #endregion

        private void Tell(WildlifeMoment moment)
        {
            Transform source = _count > 0 ? _herd[0].Body.transform : transform;
            _director.Tell(new WildlifeNews(moment, Centre, source, _count));
        }

        private Elk NearestTo(Vector3 point)
        {
            Elk best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < _count; i++)
            {
                Elk elk = _herd[i];
                if (!elk.Out) continue;

                float dx = elk.X - point.x;
                float dy = elk.Y - point.y;
                float dz = elk.Z - point.z;
                float distance = dx * dx + dy * dy + dz * dz;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = elk;
            }
            return best;
        }

        private static float Planar(Elk elk, Vector3 point)
        {
            float dx = elk.X - point.x;
            float dz = elk.Z - point.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // The elk's own little dice for how it grazes (cosmetic): 0..1
        private static float Noise(Elk elk)
        {
            uint x = elk.Noise;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            elk.Noise = x;
            return (x & 0xFFFFFF) / 16777216f;
        }
    }
}
