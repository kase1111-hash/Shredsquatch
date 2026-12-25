using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The owls: a brown one on a bough, or a snow owl on a stump, a log, a stone or a mound of
    /// snow, about one every 700 m and nearly never two at once. They are the mountain's quiet
    /// company: nothing to dodge, nothing to win, only something to have seen.
    ///
    /// They come by distance (OwlSchedule). When one is due the trees or the stones 75-160 m ahead
    /// are looked over once, the best seat a little off the rider's line wins (OwlRules.SeatScore),
    /// and the owl is there long before anybody could see it arrive. Brown owls keep off the trees
    /// the birds have (BirdRules.TreeHasFlock) and use the birds' own knowledge of every crown
    /// (BirdCrowns). An owl is a pooled OwlActor.
    /// </summary>
    public sealed class OwlSpecies : WildlifeSpecies
    {
        private const int PoolSize = 3;

        /// <summary>A tree line trunk is found from its collider within this of its layout's place.</summary>
        private const float TrunkReach = 1.5f;

        private readonly OwlActor[] _owls = new OwlActor[PoolSize];
        private readonly Transform[] _mounds = new Transform[PoolSize];
        private readonly OwlSchedule _schedule = new OwlSchedule();
        private readonly BirdCrowns _crowns = new BirdCrowns();
        private readonly BirdPerchSpot[] _spots = new BirdPerchSpot[1];
        private readonly List<TreeLineTree> _tall = new List<TreeLineTree>();
        private readonly Collider[] _near = new Collider[8];
        private Collider[] _hits;
        private bool _scheduled;
        private int _order;
        private int _scripted;
        private int _warmStep;
        private float _moundTimer;
        private int _moundsRaised;

        // The rider's line, for the seats looked over now
        private Vector3 _rider;
        private Vector3 _forward;
        private Vector3 _right;

        internal OwlSpecies(WildlifeDirector director) : base(director)
        {
        }

        public override string Name => "Owls";

        public override int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _owls.Length; i++)
                {
                    if (_owls[i] != null && _owls[i].IsActive) count++;
                }
                return count;
            }
        }

        /// <summary>
        /// For scripted use and tests: an owl of this kind with its feet at seat, its body facing
        /// facingYaw degrees about +Y from +Z. Works whether or not natural spawning is on; when all
        /// are out the oldest makes way. Never null.
        /// </summary>
        public OwlActor SpawnOwl(OwlKind kind, Vector3 seat, float facingYaw)
        {
            return Place(kind, seat, facingYaw * Mathf.Deg2Rad, null, OwlSchedule.BrainSeed(Director.Seed, 100000 + ++_scripted));
        }

        /// <summary>For scripted use and tests: a snow owl on its own mound of snow at at (on the snow there, when that is loaded).</summary>
        public OwlActor SpawnOnMound(Vector3 at, float facingYaw)
        {
            Vector3 up = Vector3.up;
            if (Director.TryGetGround(at.x, at.z, out float height, out Vector3 normal))
            {
                at.y = height;
                up = normal;
            }
            return SpawnOwl(OwlKind.Snow, RaiseMound(at, up), facingYaw);
        }

        /// <summary>For scripted use and tests: the owls out now, put into into (cleared first).</summary>
        public void GetActive(List<OwlActor> into)
        {
            into.Clear();
            for (int i = 0; i < _owls.Length; i++)
            {
                if (_owls[i] != null && _owls[i].IsActive) into.Add(_owls[i]);
            }
        }

        internal override void Tick(float dt)
        {
            Schedule();
            TickOwls(dt, false);
        }

        internal override void Coast(float dt)
        {
            TickOwls(dt, true);
        }

        internal override void DespawnAll()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                if (_owls[i] != null && _owls[i].IsActive) _owls[i].Deactivate();
                if (_mounds[i] != null) _mounds[i].gameObject.SetActive(false);
            }
        }

        internal override void ResetRun()
        {
            // The schedule starts again from the seed at the run's first frame
            _scheduled = false;
            _scripted = 0;
            _moundsRaised = 0;
            base.ResetRun();
        }

        internal override bool WarmUp()
        {
            // The two shared bodies, the first owl, the mound, then the trees' crowns one by one
            int step = _warmStep++;
            if (step < 2) OwlBody.WarmUp((OwlKind)step, Director.Template());
            else if (step == 2) Ensure(0);
            else if (step == 3) EnsureMound(0);
            else return _crowns.WarmOne(true);
            return false;
        }

        internal override void Shift(Vector3 delta)
        {
            for (int i = 0; i < PoolSize; i++)
            {
                if (_owls[i] != null && _owls[i].IsActive) _owls[i].Shift(delta);
                if (_mounds[i] != null) _mounds[i].position += delta;
            }
        }

        internal override void Show(WildlifeSpotting eyes)
        {
            for (int i = 0; i < _owls.Length; i++)
            {
                OwlActor owl = _owls[i];
                if (owl != null && owl.IsActive) eyes.Look(OwlActor.AnimalOf(owl.Kind), owl.Body.Face);
            }
        }

        private void TickOwls(float dt, bool coasting)
        {
            for (int i = 0; i < _owls.Length; i++)
            {
                if (_owls[i] != null && _owls[i].IsActive) _owls[i].Tick(dt, coasting);
            }

            _moundTimer -= dt;
            if (_moundTimer > 0f) return;
            _moundTimer = 0.5f;
            for (int i = 0; i < _mounds.Length; i++) ClearMound(_mounds[i]);
        }

        #region Placing

        private void Schedule()
        {
            WildlifeDirector director = Director;
            float riderZ = director.RiderCourseZ;
            if (!_scheduled)
            {
                _schedule.Start(director.Seed);
                _scheduled = true;
            }

            _schedule.CatchUp(riderZ);
            if (!_schedule.IsDue(riderZ)) return;

            // Natural spawning off: this owl is passed over, so the next comes where it would have
            if (!director.Spawning)
            {
                _schedule.Advance();
                return;
            }

            // Not now: it waits, and is let go if the rider is long past it (CatchUp)
            if (director.RiderDown || director.RiderSpeed < OwlRules.PlaceMinSpeed) return;

            if (TryPlace()) _schedule.Advance();
            else _schedule.Retry();
        }

        private bool TryPlace()
        {
            WildlifeDirector director = Director;
            _rider = director.RiderPosition;

            // Ahead means down the slope, even for a rider going across it
            Vector3 heading = director.RiderForward;
            _forward = new Vector3(heading.x, 0f, Mathf.Max(heading.z, 0.5f)).normalized;
            _right = new Vector3(_forward.z, 0f, -_forward.x);

            double courseZ = director.RiderCourseZ + OwlRules.ProbeAhead;
            OwlKind wanted = _schedule.Kind;
            if (!OwlRules.Contains(courseZ, wanted)) wanted = OwlKind.Snow;
            if (TryPlace(wanted, courseZ)) return true;

            // Nowhere for that one: before the mountain goes without, the other will do
            return _schedule.Tries >= OwlRules.EitherKindFrom && TryPlace(wanted == OwlKind.Snow ? OwlKind.Brown : OwlKind.Snow, courseZ);
        }

        private bool TryPlace(OwlKind kind, double courseZ)
        {
            if (!OwlRules.Contains(courseZ, kind)) return false;
            Vector3 seat;
            Collider on;
            if (kind == OwlKind.Brown)
            {
                if (!TryTree(out seat, out on)) return false;
            }
            else if (!TryStone(out seat, out on))
            {
                on = null;
                if (_schedule.Tries < OwlRules.MoundFrom || !TryMound(out seat)) return false;
            }

            // Facing the way the rider comes from, more or less
            int serial = _schedule.Serial;
            float turn = (float)(Director.Roll(serial, 3, OwlRules.SaltOwlChance) - 0.5) * 2.4f;
            float yaw = Mathf.Atan2(_rider.x - seat.x, _rider.z - seat.z) + turn;
            Place(kind, seat, yaw, on, OwlSchedule.BrainSeed(Director.Seed, serial));
            return true;
        }

        // How good a seat at spot is for this rider; below 0: not at all
        private float Score(Vector3 spot, float height, OwlKind kind)
        {
            float dx = spot.x - _rider.x;
            float dz = spot.z - _rider.z;
            double courseZ = CourseOrigin.CourseZ(spot.z);
            float roll = (float)Director.Roll(BirdRules.TreeCell(spot.x), BirdRules.TreeCell(courseZ), OwlRules.SaltOwlSeat);
            float score = OwlRules.SeatScore(dx * _forward.x + dz * _forward.z, dx * _right.x + dz * _right.z, height, roll);
            if (score < 0f || !OwlRules.Contains(courseZ, kind)) return -1f;

            Vector3 velocity = Director.RiderVelocity;
            return OwlRules.CanPerch(dx, dz, velocity.x, velocity.z) ? score : -1f;
        }

        // Nobody would see an owl appear there
        private bool Quiet(Vector3 spot)
        {
            if (Director.OutOfSight(spot, OwlRig.Height * 1.5f)) return true;
            Camera view = Director.ViewCamera;
            return view == null || Vector3.Distance(view.transform.position, spot) > OwlRules.QuietDistance;
        }

        private int Probe()
        {
            if (_hits == null) _hits = new Collider[OwlRules.MostSeats];
            Vector3 probe = _rider + _forward * OwlRules.ProbeAhead;
            if (Director.TryGetHeight(probe.x, probe.z, out float ground)) probe.y = ground + 3f;
            return Physics.OverlapSphereNonAlloc(probe, OwlRules.ProbeRadius, _hits, WildlifeDirector.ObstacleMask,
                QueryTriggerInteraction.Ignore);
        }

        // The best tree without birds in it: the Art kit's, or one of the high country's tall ones
        private bool TryTree(out Vector3 seat, out Collider on)
        {
            seat = default;
            on = null;
            float best = 0f;
            int count = Probe();
            for (int i = 0; i < count; i++)
            {
                Collider collider = _hits[i];
                _hits[i] = null;
                if (collider == null) continue;

                ModelArt art = collider.CompareTag("Tree") ? collider.GetComponentInParent<ModelArt>() : null;
                bool dressed = art != null && BirdCrowns.IsTree(art.Kind);
                Vector3 foot;
                float height = 0f;
                if (dressed) foot = art.transform.position;
                else if (!TryGetTall(collider, out foot, out height)) continue;

                // Bare trees first: an owl shows best on them, and sits lower
                float open = dressed && art.Kind != ArtKind.Pine ? (art.Kind == ArtKind.DeadTree ? 1.2f : 0.8f) : 0f;
                float score = Score(foot, 0f, OwlKind.Brown);
                if (score < 0f || score + open <= best) continue;

                double courseZ = CourseOrigin.CourseZ(foot.z);
                double roll = Director.Roll(BirdRules.TreeCell(foot.x), BirdRules.TreeCell(courseZ), WildlifeRules.SaltBirdTree);
                if (BirdRules.TreeHasFlock(roll, courseZ)) continue;
                if (!TrySeat(art, dressed, foot, height, out Vector3 spot) || !Quiet(spot)) continue;

                best = score + open;
                seat = spot;
                on = collider;
            }
            return on != null;
        }

        private bool TrySeat(ModelArt art, bool dressed, Vector3 foot, float height, out Vector3 seat)
        {
            Vector3 toward = _rider - foot;
            int seed = _schedule.Serial;
            if (dressed)
            {
                Transform root = art.transform;
                Vector3 local = root.InverseTransformDirection(new Vector3(toward.x, 0f, toward.z));
                bool found = _crowns.PerchOwl(art.Kind, art.Variant, seed, local.x, local.z, out BirdPerchSpot spot);
                seat = root.TransformPoint(new Vector3(spot.X, spot.Y, spot.Z));
                return found;
            }

            int placed = _crowns.PerchTall(height, TerrainGenerator.LightTreeLine, 1, seed, toward.x, toward.z, _spots);
            seat = foot + new Vector3(_spots[0].X, _spots[0].Y - BirdRig.PerchHeight, _spots[0].Z);
            return placed > 0;
        }

        // A glade tree of the high country's tree line, from its trunk, as BirdSpecies finds them
        private bool TryGetTall(Collider collider, out Vector3 foot, out float height)
        {
            foot = default;
            height = 0f;
            if (!(collider is CapsuleCollider)) return false;

            Bounds bounds = collider.bounds;
            Vector3 centre = bounds.center;
            double courseZ = CourseOrigin.CourseZ(centre.z);
            if (CourseMap.SectionAt(courseZ) != CourseSection.TreeLine) return false;

            _tall.Clear();
            CourseMap.TreesInRect(Director.Seed, centre.x - TrunkReach, courseZ - TrunkReach, centre.x + TrunkReach,
                courseZ + TrunkReach, _tall);
            for (int i = 0; i < _tall.Count; i++)
            {
                if (_tall[i].Role != TreeLineRole.Glade || _tall[i].Lean != 0.0) continue;
                height = (float)_tall[i].Height;
                foot = new Vector3(centre.x, bounds.min.y + TreeLineArt.CapsuleSink, centre.z);
                return true;
            }
            return false;
        }

        // The best stump, log or stone standing out of the snow
        private bool TryStone(out Vector3 seat, out Collider on)
        {
            seat = default;
            on = null;
            float best = 0f;
            int count = Probe();
            for (int i = 0; i < count; i++)
            {
                Collider collider = _hits[i];
                _hits[i] = null;
                if (collider == null || !collider.CompareTag("Rock") || !TryTop(collider, out Vector3 top)) continue;
                if (!Director.TryGetHeight(top.x, top.z, out float ground)) continue;

                Vector3 half = collider.bounds.extents;
                if (!OwlRules.IsSeat(half.x, half.z, top.y - ground)) continue;

                float score = Score(top, top.y - ground, OwlKind.Snow);
                if (score <= best || !Quiet(top) || Covered(top, collider)) continue;
                best = score;
                seat = top;
                on = collider;
            }
            return on != null;
        }

        // Where an owl's feet are on top of a box or a ball; the thin caps of snow on wood stand a little over its box
        private static bool TryTop(Collider collider, out Vector3 top)
        {
            top = default;
            Transform root = collider.transform;
            if (collider is SphereCollider ball)
            {
                // The loose rocks' balls are not their shapes: only the boulder field's are
                if (collider.GetComponentInParent<ModelArt>() != null) return false;
                top = root.TransformPoint(ball.center) + Vector3.up * (ball.radius * root.lossyScale.y);
                return true;
            }
            if (!(collider is BoxCollider box) || root.up.y < 0.8f) return false;

            top = root.TransformPoint(box.center + Vector3.up * (0.5f * box.size.y));
            float narrow = Mathf.Min(box.size.x, box.size.z);
            if (narrow < 1f) top.y += OwlRules.SnowCap;
            return true;
        }

        // Something else stands where the owl's body would be
        private bool Covered(Vector3 top, Collider seat)
        {
            int count = Physics.OverlapSphereNonAlloc(top + Vector3.up * 0.75f, 0.4f, _near, WildlifeDirector.ObstacleMask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (_near[i] != seat && !WildlifeDirector.IsSnow(_near[i])) return true;
            }
            return false;
        }

        // A mound of its own, on open snow a little off the line
        private bool TryMound(out Vector3 seat)
        {
            seat = default;
            int serial = _schedule.Serial;
            int salt = OwlRules.SaltOwlSeat;
            for (int k = 0; k < 4; k++)
            {
                int attempt = _schedule.Tries * 4 + k;
                float ahead = Mathf.Lerp(OwlRules.QuietDistance + 8f, OwlRules.AheadMax, (float)Director.Roll(serial, 2 * attempt, salt));
                float roll = (float)Director.Roll(serial, 2 * attempt + 1, salt) * 2f - 1f;
                float side = Mathf.Sign(roll) * Mathf.Lerp(OwlRules.MoundSideMin, OwlRules.MoundSideMax, Mathf.Abs(roll));
                Vector3 spot = _rider + _forward * ahead + _right * side;

                // Off the groomed runs: nobody grooms round an owl
                if (!Director.IsOpenSnow(spot.x, spot.z, false)) continue;
                if (!Director.TryGetGround(spot.x, spot.z, out float height, out Vector3 normal) || normal.y < OwlRules.MinGroundUp) continue;
                spot.y = height;
                if (!Director.IsClear(spot, OwlRules.MoundClear) || Score(spot, 0f, OwlKind.Snow) < 0f || !Quiet(spot)) continue;

                seat = RaiseMound(spot, normal);
                return true;
            }
            return false;
        }

        // A mound at at, square to the slope: returns where its owl's feet are
        private Vector3 RaiseMound(Vector3 at, Vector3 up)
        {
            int slot = 0;
            for (int i = 0; i < _mounds.Length; i++)
            {
                if (_mounds[i] != null && _mounds[i].gameObject.activeSelf) continue;
                slot = i;
                break;
            }
            Transform mound = EnsureMound(slot);
            float turn = 360f * (float)Director.Roll(++_moundsRaised, 5, OwlRules.SaltOwlChance);
            mound.SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, turn, 0f));
            mound.gameObject.SetActive(true);
            return at + up * OwlRules.MoundHeight;
        }

        // A mound outlasts its owl: it goes once it is behind the rider, or far off, with nobody looking
        private void ClearMound(Transform mound)
        {
            if (mound == null || !mound.gameObject.activeSelf) return;
            Vector3 at = mound.position;
            Vector3 away = at - Director.RiderPosition;
            Vector3 forward = Director.RiderForward;
            if (away.x * forward.x + away.z * forward.z > -OwlRules.BehindMargin && away.magnitude < WildlifeRules.DespawnDistance) return;
            for (int i = 0; i < _owls.Length; i++)
            {
                OwlActor owl = _owls[i];
                if (owl != null && owl.IsActive && owl.State == OwlState.Perched && (owl.transform.position - at).sqrMagnitude < 4f) return;
            }
            if (Director.OutOfSight(at, 1.5f)) mound.gameObject.SetActive(false);
        }

        private OwlActor Place(OwlKind kind, Vector3 seat, float yaw, Collider on, uint seed)
        {
            OwlActor owl = Free();
            owl.Activate(kind, seat, yaw, on, seed, ++_order);
            return owl;
        }

        #endregion

        #region The pool

        // An owl from the pool; when every one is out the oldest makes way
        private OwlActor Free()
        {
            int oldest = 0;
            for (int i = 0; i < _owls.Length; i++)
            {
                OwlActor owl = _owls[i];
                if (owl == null || !owl.IsActive) return Ensure(i);
                if (owl.Order < _owls[oldest].Order) oldest = i;
            }
            _owls[oldest].Deactivate();
            return _owls[oldest];
        }

        // The pooled owl in slot index, built the first time it is wanted
        private OwlActor Ensure(int index)
        {
            OwlActor owl = _owls[index];
            if (owl != null) return owl;

            var root = new GameObject("Owl " + index);
            root.SetActive(false);
            root.layer = 0;
            root.transform.SetParent(Director.transform, false);

            owl = root.AddComponent<OwlActor>();
            owl.Build(Director, OwlBody.Create(root.transform, Director.Template()));
            _owls[index] = owl;
            return owl;
        }

        // The mounds are one mesh in the slope's own snow, no collider: the rider goes through them like through any drift
        private Transform EnsureMound(int index)
        {
            if (_mounds[index] != null) return _mounds[index];
            var root = new GameObject("Owl Mound " + index);
            root.SetActive(false);
            root.transform.SetParent(Director.transform, false);
            Transform art = ArtMeshFactory.AttachModel("OwlMound", OwlArt.Mound, root.transform, Director.Template());
            Material snow = Director.SnowMaterial();
            if (art != null && snow != null)
            {
                MeshRenderer[] renderers = art.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterial = snow;
            }
            _mounds[index] = root.transform;
            return root.transform;
        }

        #endregion
    }
}
