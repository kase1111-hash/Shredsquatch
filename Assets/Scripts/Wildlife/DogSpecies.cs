using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The one dog on the mountain (SnowDog), beside the bigger of the two writings in the snow (SnowWriting), which it seems
    /// to be rather proud of. It waits there for whoever finds them, once a run for each. A secret: nothing a player reads tells of it.
    /// </summary>
    public sealed class DogSpecies : WildlifeSpecies
    {
        private const float LookEvery = 0.3f;

        // The writings whose dog has gone on its way, by where they are on the course
        private readonly HashSet<int> _met = new HashSet<int>();
        private SnowDog _dog;
        private int _here;
        private float _lookIn;

        internal DogSpecies(WildlifeDirector director) : base(director)
        {
        }

        public override string Name => "Visitor";     // a warning in the log tells no secrets either

        public override int ActiveCount => _dog != null && _dog.IsActive ? 1 : 0;

        /// <summary>The dog that is out now, or null.</summary>
        public SnowDog Dog => ActiveCount > 0 ? _dog : null;

        /// <summary>For scripted use and tests: the dog, standing on the snow at at; side: which way it will leave (-1 left, +1 right). Never null.</summary>
        public SnowDog SpawnDog(Vector3 at, float facingYaw, int side)
        {
            if (Director.TryGetGround(at.x, at.z, out float height, out _)) at.y = height;
            _here = 0;
            Ensure().Activate(at, facingYaw, side);
            return _dog;
        }

        internal override void Tick(float dt)
        {
            Run(dt, false);
            _lookIn -= dt;
            if (_lookIn > 0f || !Director.Spawning || (ActiveCount > 0 && (_here == 0 || _dog.State != DogState.Waiting))) return;
            _lookIn = LookEvery;
            Place();
        }

        internal override void Coast(float dt) => Run(dt, true);

        private void Run(float dt, bool coasting)
        {
            if (ActiveCount == 0) return;
            _dog.Tick(dt, coasting);
            if (_dog.HasWoofed && _here != 0) _met.Add(_here);
        }

        // Beside the nearest of the writings whose dog has not been met. It may be out at another: a rider can turn from one to the next
        private void Place()
        {
            WildlifeDirector director = Director;
            Vector3 rider = director.RiderPosition;
            double courseZ = CourseOrigin.CourseZ(rider.z);
            const double Reach = DogRules.ComesBeside + SnowWriting.Across + SnowWriting.Pitch * 0.5;
            if (Math.Abs(courseZ - SnowWriting.RowZ(SnowNote.Thanks)) > SnowWriting.Along + DogRules.ComesAbove + 40) return;

            SnowWritingPlace place = default;
            double nearest = double.MaxValue;
            bool ahead = false;     // the writing it is out at has not been passed
            int last = (int)Math.Floor((rider.x + Reach) / SnowWriting.Pitch);
            for (int column = (int)Math.Ceiling((rider.x - Reach) / SnowWriting.Pitch); column <= last; column++)
            {
                if (!SnowWriting.TryGet(director.Seed, director.Features, SnowNote.Thanks, column, out SnowWritingPlace found) || !found.HasDog) continue;
                if (!found.Near(rider.x, courseZ, DogRules.ComesBeside, DogRules.ComesAbove, 0) || _met.Contains(Key(in found))) continue;
                ahead |= Key(in found) == _here;
                double ax = found.DogX - rider.x, az = found.DogZ - courseZ, away = ax * ax + az * az;
                if (away >= nearest) continue;
                nearest = away;
                place = found;
            }
            if (nearest == double.MaxValue) return;

            int here = Key(in place);
            float height;
            CritterSize size = CritterSize.Of(CritterKind.Dog);
            if (ActiveCount > 0)
            {
                // It changes over only where it makes a difference (behind a rider it is of no use at all), and never before their eyes
                if (here == _here) return;
                Vector3 now = _dog.transform.position;
                float ox = now.x - rider.x, oz = now.z - rider.z, off = Mathf.Sqrt(ox * ox + oz * oz);
                if ((ahead && off < Math.Sqrt(nearest) + DogRules.ChangesFor) || !Unseen(now, off, size.Height)) return;
            }

            float x = (float)place.DogX, worldZ = CourseOrigin.WorldZ(place.DogZ);
            if (!director.TryGetGround(x, worldZ, out height, out _)) return;
            var at = new Vector3(x, height, worldZ);
            if (!Unseen(at, (float)Math.Sqrt(nearest), size.Height) || !director.IsClear(at, 0.6f)) return;

            _here = here;
            Ensure().Activate(at, Mathf.Atan2(rider.x - x, rider.z - worldZ) * Mathf.Rad2Deg, place.DogSide);
        }

        private bool Unseen(Vector3 at, float away, float height) => away >= DogRules.UnseenAt || Director.OutOfSight(at, height);

        // By where it is across the course; never 0
        private static int Key(in SnowWritingPlace place) => (int)Math.Round(place.X * 2) * 2 + 1;

        internal override void Shift(Vector3 delta)
        {
            if (ActiveCount > 0) _dog.Shift(delta);
        }

        internal override void DespawnAll()
        {
            if (ActiveCount > 0) _dog.Deactivate();
        }

        internal override void ResetRun()
        {
            _met.Clear();
            _lookIn = 0f;
            base.ResetRun();
        }

        internal override bool WarmUp()
        {
            if (!CritterBody.WarmUp(CritterKind.Dog, Director.Template(), Director.SnowMaterial())) return false;
            Ensure();
            return true;
        }

        private SnowDog Ensure()
        {
            if (_dog != null) return _dog;

            var root = new GameObject("SnowDog");
            root.SetActive(false);
            root.layer = 0;
            root.transform.SetParent(Director.transform, false);
            _dog = root.AddComponent<SnowDog>();
            _dog.Build(Director, CritterBody.Create(CritterKind.Dog, root.transform, Director.Template(), Director.SnowMaterial()));
            return _dog;
        }
    }
}
