using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// Small flocks perched in the trees near the rider, which burst out and fly off when the
    /// rider passes close (or a throw lands by the tree, or the Sasquatch goes by).
    ///
    /// A few times a second the trees a little way ahead of the rider are looked through; each
    /// tree rolls once, by where it stands, against its zone's chance of holding a flock, so a
    /// run's seed gives the same birds in the same trees. A tree that rolls in gets one flock of
    /// five to eight, sat on its crown out of the camera's sight or far enough off to be specks,
    /// from a pool of four flocks; one that has flown is reused for the next tree.
    /// </summary>
    public sealed class BirdSpecies : WildlifeSpecies
    {
        /// <summary>Where the trees' colliders are: Default and Obstacles.</summary>
        private const int TreeMask = (1 << 0) | (1 << 10);

        /// <summary>A perched flock left this far behind the rider, out of sight, is let go.</summary>
        private const float BehindDistance = 15f;

        /// <summary>Perched birds look about only where they can be seen this close.</summary>
        private const float IdleRange = 70f;

        private readonly BirdFlock[] _flocks = new BirdFlock[BirdRules.PoolSize];
        private readonly BirdState[] _states = new BirdState[BirdRules.PoolSize];
        private readonly float[] _since = new float[BirdRules.PoolSize];
        private readonly Collider[] _hits = new Collider[64];
        private readonly BirdTreeRing _trees = new BirdTreeRing();
        private readonly BirdCrowns _crowns = new BirdCrowns();
        private readonly BirdPerchSpot[] _spots = new BirdPerchSpot[BirdRig.MaxBirds];
        private readonly Vector3[] _positions = new Vector3[BirdRig.MaxBirds];
        private readonly float[] _yaws = new float[BirdRig.MaxBirds];

        private bool _poolBuilt;
        private float _scanTimer;
        private float _clock;

        internal BirdSpecies(WildlifeDirector director) : base(director)
        {
        }

        public override string Name => "Birds";

        /// <summary>Flocks out now: sitting in a tree or flying off.</summary>
        public override int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _flocks.Length; i++)
                {
                    if (_flocks[i] != null && _flocks[i].State != BirdState.Flown) count++;
                }
                return count;
            }
        }

        /// <summary>
        /// For scripted use and tests: perch a flock on tree now, whatever its roll and wherever
        /// it is, natural spawning on or off. The flock that has been gone longest is used (or,
        /// with all four out, the one flying or sitting longest); a tree with a flock already
        /// sitting in it keeps that one. Null only when tree is null.
        /// </summary>
        public BirdFlock SpawnFlock(Collider tree)
        {
            if (tree == null) return null;
            EnsurePool();

            for (int i = 0; i < _flocks.Length; i++)
            {
                if (_flocks[i].State == BirdState.Perched && _flocks[i].Tree == tree) return _flocks[i];
            }

            int slot = BirdRules.PickSlot(States(), _since, true);
            if (slot < 0) return null;

            if (_flocks[slot].State != BirdState.Flown) Retire(slot);
            Perch(slot, tree);
            return _flocks[slot];
        }

        internal override void Tick(float dt)
        {
            _clock += dt;

            if (Director.Spawning)
            {
                _scanTimer -= dt;
                if (_scanTimer <= 0f)
                {
                    _scanTimer = BirdRules.ScanInterval;
                    Scan();
                }
            }

            for (int i = 0; i < _flocks.Length; i++)
            {
                BirdFlock flock = _flocks[i];
                if (flock == null) continue;

                if (flock.State == BirdState.Perched) Watch(i, flock, dt);
                else if (flock.State == BirdState.Bursting) Fly(i, flock, dt);
            }
        }

        internal override void Coast(float dt)
        {
            // The results are up: birds already in the air fly on; the rest sit tight
            _clock += dt;
            for (int i = 0; i < _flocks.Length; i++)
            {
                BirdFlock flock = _flocks[i];
                if (flock != null && flock.State == BirdState.Bursting) Fly(i, flock, dt);
            }
        }

        internal override void DespawnAll()
        {
            for (int i = 0; i < _flocks.Length; i++)
            {
                if (_flocks[i] != null && _flocks[i].State != BirdState.Flown) Retire(i);
            }
        }

        internal override void ResetRun()
        {
            _trees.Clear();
            _scanTimer = 0f;
            base.ResetRun();
        }

        internal override bool WarmUp()
        {
            // One piece a call: the pool (and the mesh its flocks share), then the trees' crowns one by one
            if (!_poolBuilt)
            {
                EnsurePool();
                return false;
            }
            return _crowns.WarmOne();
        }

        /// <summary>A flock has just burst out of its tree (the species' own flush, or a scripted one).</summary>
        internal void Stamp(BirdFlock flock)
        {
            for (int i = 0; i < _flocks.Length; i++)
            {
                if (_flocks[i] == flock) _since[i] = _clock;
            }
        }

        #region The flocks

        // A perched flock: flushed by the rider, a throw or the Sasquatch, or let go once left behind
        private void Watch(int index, BirdFlock flock, float dt)
        {
            Vector3 rider = Director.RiderPosition;
            Vector3 velocity = Director.RiderVelocity;
            Vector3 tree = flock.TreeBase;
            float dx = tree.x - rider.x;
            float dz = tree.z - rider.z;

            if (flock.TakeShot(out Vector3 shot))
            {
                // Away from where it landed, unless it landed right on the tree
                float sx = shot.x - tree.x;
                float sz = shot.z - tree.z;
                flock.Burst(sx * sx + sz * sz > 1f ? shot : rider);
                return;
            }

            if (BirdRules.RiderFlushes(dx, dz, velocity.x, velocity.z) || flock.TreeGone)
            {
                flock.Burst(rider);
                return;
            }

            if (Director.SasquatchActive)
            {
                Vector3 sasquatch = Director.SasquatchPosition;
                if (BirdRules.SasquatchFlushes(tree.x - sasquatch.x, tree.z - sasquatch.z))
                {
                    flock.Burst(sasquatch);
                    return;
                }
            }

            if (dx * dx + dz * dz > WildlifeRules.DespawnDistance * WildlifeRules.DespawnDistance)
            {
                Retire(index);
                return;
            }

            Vector3 forward = Director.RiderForward;
            if (dx * forward.x + dz * forward.z < -BehindDistance && Director.OutOfSight(tree, flock.TreeHeight))
            {
                Retire(index);
                return;
            }

            flock.Idle(dt, flock.Seen && CameraDistance(flock.Crown) < IdleRange);
        }

        // A flock in the air: gone after its flight, or once it is out of view or far off
        private void Fly(int index, BirdFlock flock, float dt)
        {
            flock.Fly(dt);

            float time = flock.FlightTime;
            if (time >= BirdRules.FlightSeconds
                || (time >= BirdRules.MinFlightSeconds
                    && (!flock.Seen || CameraDistance(flock.Centre) > BirdRules.LeaveDistance)))
            {
                Retire(index);
            }
        }

        private void Retire(int index)
        {
            _flocks[index].Retire();
            _since[index] = _clock;
        }

        private float CameraDistance(Vector3 position)
        {
            Camera camera = Director.ViewCamera;
            return camera != null ? Vector3.Distance(camera.transform.position, position) : float.MaxValue;
        }

        private BirdState[] States()
        {
            for (int i = 0; i < _flocks.Length; i++)
            {
                _states[i] = _flocks[i] != null ? _flocks[i].State : BirdState.Flown;
            }
            return _states;
        }

        private void EnsurePool()
        {
            if (_poolBuilt) return;
            _poolBuilt = true;

            Material template = Director.Template();
            for (int i = 0; i < _flocks.Length; i++)
            {
                var go = new GameObject("Flock" + i);
                go.transform.SetParent(Director.transform, false);
                BirdFlock flock = go.AddComponent<BirdFlock>();
                flock.Build(this, Director, template);
                _flocks[i] = flock;
                _since[i] = float.MinValue;
            }
        }

        #endregion

        #region Finding trees

        // The trees ahead: each that rolls in, has had no flock, can take one unseen and has a
        // flock free gets one
        private void Scan()
        {
            Vector3 rider = Director.RiderPosition;
            if (rider.z + BirdRules.ProbeFar + BirdRules.ProbeRadius < WildlifeRules.StartZ) return;
            if (rider.z - BirdRules.ProbeRadius > WildlifeRules.LimitZ) return;

            EnsurePool();
            if (BirdRules.PickSlot(States(), _since, false) < 0) return;

            Vector3 forward = Director.RiderForward;
            Vector3 velocity = Director.RiderVelocity;
            Vector3 probe = rider + forward * BirdRules.ProbeAhead(Director.RiderSpeed);
            if (Director.TryGetHeight(probe.x, probe.z, out float ground)) probe.y = ground + 5f;

            int count = Physics.OverlapSphereNonAlloc(probe, BirdRules.ProbeRadius, _hits, TreeMask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = _hits[i];
                _hits[i] = null;
                if (collider == null || !collider.CompareTag("Tree")) continue;

                // Only the Art kit's trees: props dressed as trees have their own tricks
                ModelArt art = collider.GetComponentInParent<ModelArt>();
                if (art == null || !BirdCrowns.IsTree(art.Kind)) continue;

                Vector3 tree = art.transform.position;
                if (tree.z < WildlifeRules.StartZ || tree.z > WildlifeRules.LimitZ) continue;
                if (_trees.Contains(BirdRules.TreeKey(tree.x, tree.z))) continue;

                double roll = Director.Roll(BirdRules.TreeCell(tree.x), BirdRules.TreeCell(tree.z),
                    WildlifeRules.SaltBirdTree);
                if (!BirdRules.TreeHasFlock(roll, tree.z)) continue;

                // Ahead of the rider, not about to be flushed, and nobody to see the birds arrive
                float dx = tree.x - rider.x;
                float dz = tree.z - rider.z;
                if (dx * forward.x + dz * forward.z < 0f) continue;
                if (!BirdRules.CanPerch(dx, dz, velocity.x, velocity.z)) continue;

                float height = TreeHeight(art, collider);
                if (!Director.OutOfSight(tree, height)
                    && CameraDistance(tree + Vector3.up * (0.6f * height)) < BirdRules.QuietPerchDistance)
                {
                    continue;
                }

                int slot = BirdRules.PickSlot(States(), _since, false);
                if (slot < 0) return;
                Perch(slot, collider);
            }
        }

        // Sit a flock on a tree: the Art kit's trees on their own crowns, anything else on a cone
        private void Perch(int slot, Collider collider)
        {
            ModelArt art = collider.GetComponentInParent<ModelArt>();
            bool dressed = art != null && BirdCrowns.IsTree(art.Kind);

            Transform root = dressed ? art.transform : collider.transform;
            Bounds bounds = collider.bounds;
            Vector3 treeBase = dressed ? root.position : new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            float height = TreeHeight(art, collider);

            int cellX = BirdRules.TreeCell(treeBase.x);
            int cellZ = BirdRules.TreeCell(treeBase.z);
            int size = BirdRules.FlockSize(Director.Roll(cellX, cellZ, WildlifeRules.SaltBirdFlock));
            int seed = BirdRules.FlockSeed(Director.Roll(cellX, cellZ, WildlifeRules.SaltBirdChance));

            // More of them on the side the rider is coming from, where they can be seen
            Vector3 toward = Director.RiderPosition - treeBase;
            toward.y = 0f;

            int placed;
            if (dressed)
            {
                Vector3 local = root.InverseTransformDirection(toward);
                int variant = ArtLibrary.VariantAt(art.Kind, treeBase.x, treeBase.z);
                placed = _crowns.Perch(art.Kind, variant, size, seed, local.x, local.z, _spots);
                for (int i = 0; i < placed; i++)
                {
                    BirdPerchSpot spot = _spots[i];
                    _positions[i] = root.TransformPoint(new Vector3(spot.X, spot.Y, spot.Z));
                    Vector3 facing = root.TransformDirection(new Vector3(Mathf.Sin(spot.Yaw), 0f, Mathf.Cos(spot.Yaw)));
                    _yaws[i] = Mathf.Atan2(facing.x, facing.z);
                }
            }
            else
            {
                placed = _crowns.PerchCone(height, size, seed, toward.x, toward.z, _spots);
                for (int i = 0; i < placed; i++)
                {
                    BirdPerchSpot spot = _spots[i];
                    _positions[i] = treeBase + new Vector3(spot.X, spot.Y, spot.Z);
                    _yaws[i] = spot.Yaw;
                }
            }

            if (placed <= 0)
            {
                // No crown to speak of: one bird on top
                _positions[0] = treeBase + Vector3.up * (height + BirdRig.PerchHeight);
                _yaws[0] = 0f;
                placed = 1;
            }

            _flocks[slot].Perch(collider, treeBase, height, seed, placed, _positions, _yaws);
            _since[slot] = _clock;
            _trees.Add(BirdRules.TreeKey(treeBase.x, treeBase.z));
        }

        // How tall a tree stands: the Art kit's height for its kind and variant at its scale, or its collider's
        private static float TreeHeight(ModelArt art, Collider collider)
        {
            if (art != null && BirdCrowns.IsTree(art.Kind))
            {
                Transform root = art.transform;
                Vector3 position = root.position;
                int variant = ArtLibrary.VariantAt(art.Kind, position.x, position.z);
                float scale = Mathf.Abs(root.lossyScale.y);
                return BirdPerch.TreeHeight(art.Kind, variant) * (scale > 1e-3f ? scale : 1f);
            }

            Bounds bounds = collider.bounds;
            return Mathf.Max(0.5f, bounds.size.y);
        }

        #endregion
    }
}
