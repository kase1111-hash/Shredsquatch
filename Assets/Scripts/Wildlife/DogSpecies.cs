using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The one dog on the mountain (SnowDog), below the lodge, beside the bigger of the two writings in the snow (SnowWriting),
    /// which it seems to be rather proud of. It waits there for whoever comes, once a run at each lodge, and is the one Chris in
    /// the lodge worries about (DogStory). A secret: nothing a player reads before tells of it.
    /// </summary>
    public sealed class DogSpecies : WildlifeSpecies
    {
        private const float LookEvery = 0.3f;

        // The lodges whose dog has gone on its way (Key)
        private readonly HashSet<int> _met = new HashSet<int>();
        private SnowDog _dog;
        private int _here, _story;
        private bool _greeted;     // the one that is out has been met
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
            _greeted = false;
            Ensure().Activate(at, facingYaw, side);
            return _dog;
        }

        internal override void Tick(float dt)
        {
            Listen();
            Run(dt, false);
            _lookIn -= dt;
            if (_lookIn > 0f || !Director.Spawning || ActiveCount > 0) return;
            _lookIn = LookEvery;
            Place();
        }

        internal override void Coast(float dt) => Run(dt, true);

        private void Run(float dt, bool coasting)
        {
            if (ActiveCount == 0) return;
            _dog.Tick(dt, coasting);
            if (_greeted || !_dog.HasWoofed) return;
            _greeted = true;
            Met();
        }

        // The rider has met it. Whoever heard Chris in the lodge ask after it has found it (DogStory), and it is glad of that. Not with a
        // sled in tow, which is no time for games: then it is to be found below another lodge, or on another run
        private void Met()
        {
            if (_here != 0) _met.Add(_here);
            GameManager game = GameManager.Instance;
            if (game == null || game.CurrentState != GameState.Playing || game.Progress == null || game.Progress.DogStory != DogStorySteps.Told || game.CurrentRun.Towing) return;
            if (game.TellDogStory(DogStorySteps.Found)) _dog.RunAlong();
        }

        // Chris has told his story: from now on it is there to be found, also where it was met before
        private void Listen()
        {
            GameManager game = GameManager.Instance;
            int step = game != null && game.Progress != null ? game.Progress.DogStory : DogStorySteps.Unheard;
            if (step == _story) return;
            _story = step;
            if (step == DogStorySteps.Told) _met.Clear();
        }

        // Beside the bigger writing below the lodge the rider is coming to, if it has not been met there
        private void Place()
        {
            WildlifeDirector director = Director;
            Vector3 rider = director.RiderPosition;
            if (!SnowWriting.TryNear(director.Seed, director.Features, rider.x, CourseOrigin.CourseZ(rider.z), DogRules.ComesBeside, DogRules.ComesAbove, 0, out SnowWritingPlace place)
                || !place.HasDog) return;
            int here = Key(in place);
            if (_met.Contains(here)) return;

            float x = (float)place.DogX, worldZ = CourseOrigin.WorldZ(place.DogZ);
            if (!director.TryGetGround(x, worldZ, out float height, out _)) return;
            var at = new Vector3(x, height, worldZ);
            float away = Vector2.Distance(new Vector2(rider.x, rider.z), new Vector2(x, worldZ));
            if (!Unseen(at, away, CritterSize.Of(CritterKind.Dog).Height) || !director.IsClear(at, 0.6f)) return;

            _here = here;
            _greeted = false;
            Ensure().Activate(at, Mathf.Atan2(rider.x - x, rider.z - worldZ) * Mathf.Rad2Deg, place.DogSide);
        }

        private bool Unseen(Vector3 at, float away, float height) => away >= DogRules.UnseenAt || Director.OutOfSight(at, height);

        // By which lodge it is below; never 0
        private static int Key(in SnowWritingPlace place) => unchecked(place.Cycle * 4096 + place.Lane + 2049);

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
