using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The people of the town and the lodge on real chunks: a body for the nearest of them and no more, on the
    /// snow, one draw each and nothing solid; out of sight where no snow is loaded; out of the way of a rider, or
    /// over and up again with a word; the hiker among them, found once a run; and with the world when it moves. The player is a bare object the test moves.
    /// </summary>
    [TestFixture]
    public class PeopleTests
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<ShoutInfo> _shouts = new List<ShoutInfo>();
        private GameManager _game;
        private TerrainGenerator _terrain;
        private PeopleDirector _people;
        private Transform _player;
        private float _savedCaptureDeltaTime;
        private const string ProgressKey = "PlayerProgress";
        private string _savedProgress;

        [SetUp]
        public void SetUp()
        {
            CourseOrigin.Reset();
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _shouts.Clear();
            _savedProgress = PlayerPrefs.HasKey(ProgressKey) ? PlayerPrefs.GetString(ProgressKey) : null;
            ToyEvents.Shouted += Hear;
        }

        [TearDown]
        public void TearDown()
        {
            ToyEvents.Shouted -= Hear;
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            if (_savedProgress != null) PlayerPrefs.SetString(ProgressKey, _savedProgress);
            else PlayerPrefs.DeleteKey(ProgressKey);
            PlayerPrefs.Save();
            CourseOrigin.Reset();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
        }

        private void Hear(ShoutInfo shout)
        {
            _shouts.Add(shout);
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        // A run with the snow from z0 to z1 loaded (the chunks x is in), the rider standing at (x, z)
        private IEnumerator Begin(double x, double z, double z0, double z1)
        {
            _game = Make("GameManager").AddComponent<GameManager>();
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            // The top of the mountain has people behind the title too: SummitTests
            _terrain.Features.Summit = false;
            yield return null;

            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Vector2Int) }, null);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            int left = Mathf.RoundToInt((float)(x - 40) / ChunkSize), right = Mathf.RoundToInt((float)(x + 40) / ChunkSize);
            for (int cz = Mathf.RoundToInt((float)z0 / ChunkSize); cz <= Mathf.RoundToInt((float)z1 / ChunkSize); cz++)
            {
                for (int cx = left; cx <= right; cx++) generate.Invoke(_terrain, new object[] { new Vector2Int(cx, cz) });
            }
            yield return null;
            Physics.SyncTransforms();

            _player = Make("Rider").transform;
            _game.SetPlayerReference(_player);
            _people = Make("People").AddComponent<PeopleDirector>();
            _people.SetPlayer(_player.gameObject);
            _people.SetTerrain(_terrain);
            yield return null;
            Assert.AreEqual(0, _people.ActiveCount, "nobody before a run");

            _game.StartRun(GameMode.Standard, Difficulty.Normal);
            Stand(x, z);
            yield return null;
        }

        private void Stand(double x, double z)
        {
            float wz = CourseOrigin.WorldZ(z);
            _player.position = new Vector3((float)x, _terrain.TryGetSurfaceHeight((float)x, wz, out float y) ? y : 0f, wz);
        }

        private static IEnumerator Wait(int frames)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }

        // The hiker in Hollypine: his turn there with this seed, and on the snow
        private static PersonSpot Hiding()
        {
            // As the director will have it, before there is one
            TownPeopleLayout.AlleyFires = TownAlley.BarrelsInRect;
            double centre = TownLayout.StreetCentreX(Seed, 0, 0), start = TownLayout.TownStart(0);
            var his = new List<PersonSpot>();
            HikerLayout.SpotsInRect(new HikerAsk(Seed, new TerrainFeatureSettings(), null, centre - 600, start + 210, centre + 600, start + TownLayout.RoadEnd - 210), his);
            foreach (PersonSpot spot in his)
            {
                if (!spot.Raised) return spot;
            }
            Assert.Fail("he is nowhere in town");
            return default;
        }

        // Somebody stood on the snow by the town's street, with a wall on neither side or on both
        private static PersonSpot Standing(bool room)
        {
            double centre = TownLayout.StreetCentreX(Seed, 0, 0), start = TownLayout.TownStart(0);
            var spots = new List<PersonSpot>();
            TownPeopleLayout.AlleyFires = TownAlley.BarrelsInRect;
            TownPeopleLayout.SpotsInRect(Seed, centre - 60, start + 150, centre + 60, start + TownLayout.RoadEnd - 100, spots);
            // Whoever's place the hiker has is not there
            HikerLayout.Join(new HikerAsk(Seed, new TerrainFeatureSettings(), null, centre - 60, start + 150, centre + 60, start + TownLayout.RoadEnd - 100), spots);
            foreach (PersonSpot spot in spots)
            {
                bool still = spot.Activity == PersonActivity.Stand || spot.Activity == PersonActivity.Keeper || spot.Activity == PersonActivity.Chat || spot.Activity == PersonActivity.Sit;
                if (!still || spot.Raised || spot.Hiker || !PersonRules.KeptWhenLight(spot.Key)) continue;
                if (!room || Mathf.Max(spot.RoomLeft, spot.RoomRight) > 1.5f) return spot;
            }
            Assert.Fail("nobody stands anywhere in town");
            return default;
        }

        private PersonActor At(in PersonSpot spot)
        {
            foreach (PersonActor person in _people.People)
            {
                if (person.IsActive && person.Key == spot.Key) return person;
            }
            Assert.Fail("nobody at the spot");
            return null;
        }

        [UnityTest]
        public IEnumerator TheStreet_HasItsPeople_OnTheSnow_OneDrawEach_AndNothingSolid()
        {
            PersonSpot spot = Standing(false);
            yield return Begin(spot.X, spot.Z - 20, spot.Z - 60, spot.Z + 200);
            yield return Wait(40);

            int pool = TerrainGenerator.LightTreeLine ? PersonRules.LightPool : PersonRules.Pool;
            Assert.That(_people.ActiveCount, Is.InRange(4, pool));
            Assert.LessOrEqual(_people.People.Count, pool, "no more bodies than the pool");
            Assert.IsTrue(At(spot).IsShown);

            var keys = new HashSet<int>();
            foreach (PersonActor person in _people.People)
            {
                Assert.AreEqual(0, person.GetComponentsInChildren<Rigidbody>(true).Length);
                foreach (Collider collider in person.GetComponentsInChildren<Collider>(true))
                {
                    Assert.IsTrue(collider.isTrigger, "nothing to run into");
                    Assert.AreEqual(person.IsShown, collider.enabled);
                }
                if (!person.IsShown) continue;
                Assert.IsTrue(keys.Add(person.Key), "one body a person");

                var skin = person.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.IsTrue(skin.enabled);
                Assert.AreEqual(1, skin.sharedMaterials.Length);
                Assert.AreEqual(1, skin.sharedMesh.subMeshCount);

                Vector3 at = person.transform.position;
                Assert.IsTrue(_terrain.TryGetSurfaceHeight(at.x, at.z, out float snow));
                if (person.Spot.Raised) Assert.Greater(at.y, snow + 0.3f, "up on the terrace");
                else Assert.AreEqual(snow, at.y, 1.2f, "on the snow");
            }
        }

        [UnityTest]
        public IEnumerator WhereNoSnowIsLoaded_NobodyIsSeen()
        {
            PersonSpot spot = Standing(false);
            // Only the chunk uphill of theirs
            double edge = (Math.Round(spot.Z / ChunkSize) - 0.5) * ChunkSize;
            yield return Begin(spot.X, Math.Max(spot.Z - 90, edge - 100), edge - 100, edge - 100);
            yield return Wait(60);
            Assert.Greater(_people.ActiveCount, 0, "somebody belongs there");

            foreach (PersonActor person in _people.People)
            {
                bool loaded = _terrain.TryGetSurfaceHeight(person.transform.position.x, CourseOrigin.WorldZ(person.Mind.Z), out _);
                if (person.IsActive && person.Mind.Z > edge + 1) Assert.IsFalse(person.IsShown, "standing on nothing at " + person.Mind.Z);
                if (!loaded || !person.IsActive) Assert.IsFalse(person.GetComponent<Collider>().enabled);
            }
        }

        [UnityTest]
        public IEnumerator ARiderComingStraight_IsHoppedOutOfTheWayOf()
        {
            PersonSpot spot = Standing(true);
            yield return Begin(spot.X, spot.Z - 60, spot.Z - 80, spot.Z + 60);
            yield return Wait(20);
            PersonActor person = At(spot);

            float aside = 0f;
            bool hopped = false;
            for (double z = spot.Z - 60; z < spot.Z + 20; z += 14.0 / 60.0)
            {
                Stand(spot.X, z);
                yield return null;
                hopped |= person.Mind.Stage == PersonStage.Hopping;
                aside = Mathf.Max(aside, Mathf.Abs((float)(person.Mind.X - spot.X)));
                Assert.AreNotEqual(PersonStage.Tumbling, person.Mind.Stage, "touched at " + z);
            }
            Assert.IsTrue(hopped);
            Assert.Greater(aside, PersonRules.TouchRadius);

            Stand(spot.X + 6, spot.Z + 20);
            yield return Wait(300);
            Assert.AreEqual(PersonStage.Living, person.Mind.Stage);
            Assert.AreEqual(spot.X, person.Mind.X, 0.01, "back to what they were at");
        }

        [UnityTest]
        public IEnumerator Touched_TheyGoOver_AndGetUpWithAWord()
        {
            PersonSpot spot = Standing(false);
            yield return Begin(spot.X, spot.Z - 60, spot.Z - 80, spot.Z + 60);
            yield return Wait(20);
            PersonActor person = At(spot);

            // Out of nowhere, right behind them: far too late to hop
            Stand(spot.X + 0.1, spot.Z - 3);
            yield return null;
            for (int i = 1; i <= 20; i++)
            {
                Stand(spot.X + 0.1, spot.Z - 3 + i * 0.5);
                yield return null;
            }
            Assert.That(person.Mind.Stage, Is.EqualTo(PersonStage.Tumbling));
            _shouts.Clear();

            float highest = 0f;
            for (int i = 0; i < 480 && person.Mind.Stage != PersonStage.Living; i++)
            {
                highest = Mathf.Max(highest, person.Mind.Lift);
                yield return null;
            }
            Assert.AreEqual(PersonStage.Living, person.Mind.Stage, "and that was all");
            Assert.Greater(highest, 0.3f);
            Assert.AreEqual(spot.X, person.Mind.X, 0.01);
            yield return Wait(300);

            var up = new List<string>();
            for (int i = 0; i < PersonLines.Count(spot.Cast, PersonMoment.Up); i++) up.Add(PersonLines.Get(spot.Cast, PersonMoment.Up, i));
            Assert.IsTrue(_shouts.Exists(s => s.Speaker == person.transform && up.Contains(s.Text)), "a word when they are up");
            Assert.AreEqual(GameState.Playing, _game.CurrentState);
        }

        [UnityTest]
        public IEnumerator ASnowball_GetsAFlinch_AndAWord()
        {
            PersonSpot spot = Standing(false);
            yield return Begin(spot.X - 8, spot.Z - 14, spot.Z - 40, spot.Z + 60);
            // Everybody has said hello, and got their breath back
            yield return Wait(480);
            PersonActor person = At(spot);
            _shouts.Clear();

            Vector3 chest = person.transform.position + Vector3.up * 1.2f;
            var shot = new ShotInfo(AmmoKind.Snowball, chest, Vector3.back, Vector3.forward, 25f, Color.white, _player.position);
            Assert.IsTrue(person.OnShot(shot));
            yield return Wait(240);
            Assert.AreEqual(PersonStage.Living, person.Mind.Stage, "nobody is knocked over by snow");
            Assert.IsTrue(_shouts.Exists(s => s.Speaker == person.transform && s.Mood != ShoutMood.Angry), "taken in good part");

            _game.ReturnToMenu();
            yield return Wait(2);
            Assert.IsFalse(person.OnShot(shot), "somebody who is not there is not hit");
        }

        [UnityTest]
        public IEnumerator TheHiker_WavesAndDucks_AndASnowballFindsHim_OnceARun()
        {
            PersonSpot spot = Hiding();
            int found = 0;
            Action count = () => found++;
            HikerEvents.OnTagged += count;
            try
            {
                yield return Begin(spot.X - 8, spot.Z - 60, spot.Z - 70, spot.Z + 60);
                yield return Wait(30);
                PersonActor person = At(spot);
                Assert.IsTrue(person.IsShown);
                Assert.AreEqual(PersonLooks.Hiker, person.Spot.Look);
                Assert.AreEqual(1, new List<PersonActor>(_people.People).FindAll(p => p.IsActive && (p.transform.position - person.transform.position).magnitude < 0.6f).Count, "nobody else in his place");

                // Past him, as anybody would: a hand goes up, and then he goes down
                Transform[] bones = person.GetComponentInChildren<SkinnedMeshRenderer>().bones;
                Transform head = bones[(int)NpcBone.Head];
                float still = head.position.y - person.transform.position.y, lowest = still, resting = Highest(bones, person), highest = resting;
                for (double z = spot.Z - 60; z < spot.Z + 15; z += 14.0 / 60.0)
                {
                    Stand(spot.X - 8, z);
                    yield return null;
                    lowest = Mathf.Min(lowest, head.position.y - person.transform.position.y);
                    highest = Mathf.Max(highest, Highest(bones, person));
                }
                Assert.Greater(highest, resting + 0.15f, "a wave");
                if (spot.Activity != PersonActivity.Sit) Assert.Less(lowest, still - 0.12f, "a duck");
                Assert.AreEqual(0, found, "seeing him is not finding him");

                Stand(spot.X - 8, spot.Z - 12);
                yield return Wait(30);
                person = At(spot);
                Vector3 chest = person.transform.position + Vector3.up * 1.1f;
                var shot = new ShotInfo(AmmoKind.Pellet, chest, Vector3.back, Vector3.forward, 25f, Color.white, _player.position);
                Assert.IsTrue(person.OnShot(shot));
                Assert.IsTrue(person.OnShot(shot));
                Assert.AreEqual(1, found, "once");

                // Another run, and he is hiding there again
                _game.ReturnToMenu();
                yield return Wait(5);
                _game.StartRun(GameMode.Standard, Difficulty.Normal);
                Stand(spot.X - 8, spot.Z - 12);
                yield return Wait(30);
                Assert.IsTrue(At(spot).OnShot(shot));
                Assert.AreEqual(2, found);
            }
            finally
            {
                HikerEvents.OnTagged -= count;
            }
        }

        // The higher of their two elbows
        private static float Highest(Transform[] bones, PersonActor person)
        {
            return Mathf.Max(bones[(int)NpcBone.ForearmL].position.y, bones[(int)NpcBone.ForearmR].position.y) - person.transform.position.y;
        }

        [UnityTest]
        public IEnumerator RidingIntoTheHiker_FindsHimToo()
        {
            PersonSpot spot = Hiding();
            int found = 0;
            Action count = () => found++;
            HikerEvents.OnTagged += count;
            try
            {
                yield return Begin(spot.X, spot.Z - 60, spot.Z - 70, spot.Z + 60);
                yield return Wait(20);
                PersonActor person = At(spot);
                for (double z = spot.Z - 60; z < spot.Z + 5; z += 14.0 / 60.0)
                {
                    Stand(spot.X, z);
                    yield return null;
                }
                Assert.AreEqual(PersonStage.Tumbling, person.Mind.Stage);
                Assert.AreEqual(1, found);
                yield return Wait(300);
                Assert.AreEqual(PersonStage.Living, person.Mind.Stage, "up again, and none the worse");
                Assert.AreEqual(GameState.Playing, _game.CurrentState);
            }
            finally
            {
                HikerEvents.OnTagged -= count;
            }
        }

        [UnityTest]
        public IEnumerator WhenTheWorldMoves_TheyMoveWithIt_AndTheTitleEmptiesTheStreet()
        {
            PersonSpot spot = Standing(false);
            yield return Begin(spot.X, spot.Z - 20, spot.Z - 60, spot.Z + 60);
            yield return Wait(30);
            PersonActor person = At(spot);
            Vector3 before = person.transform.position;
            Assert.IsTrue(person.IsShown);

            CourseOrigin.Shift(4096.0, -900.0);
            Stand(spot.X, spot.Z - 20);
            Assert.Less(Vector3.Distance(before + new Vector3(0f, 900f, -4096f), person.transform.position), 0.05f, "at once");
            yield return Wait(10);
            Assert.AreSame(person, At(spot));
            Assert.IsTrue(person.IsShown);
            Assert.AreEqual(PersonStage.Living, person.Mind.Stage, "nobody was run over by it");
            Assert.AreEqual(spot.Z, CourseOrigin.CourseZ(person.transform.position.z), 0.01);

            _game.EndRun();
            yield return Wait(5);
            Assert.IsTrue(person.IsActive, "still there behind the results");
            _game.ReturnToMenu();
            yield return Wait(5);
            Assert.AreEqual(0, _people.ActiveCount);
        }

        [UnityTest]
        public IEnumerator TheLodge_HasItsGuests_InTheTub_AtTheFires_AndInTheQueue()
        {
            LodgePlan plan = LodgeLayout.PlanAt(Seed, 0, 0);
            LodgeProp tub = default;
            foreach (LodgeProp prop in plan.Props) if (prop.Kind == LodgePropKind.HotTub) tub = prop;
            yield return Begin(plan.CentreX + tub.X + 6, plan.StartZ + tub.V - 20, plan.StartZ + tub.V - 60, plan.StartZ + tub.V + 60);
            yield return Wait(40);
            int soaking = 0;
            foreach (PersonActor person in _people.People)
            {
                if (person.IsShown && person.Spot.Activity == PersonActivity.Soak) soaking++;
            }
            Assert.AreEqual(PersonLooks.Bathers, soaking, "two in the tub");

            // On down to the bar, by a recovery's kind of jump: whoever belongs there is there
            Stand(plan.CentreX, plan.StartZ + LodgePlan.MatV0 - 30);
            yield return Wait(20);
            int queue = 0;
            foreach (PersonActor person in _people.People)
            {
                if (person.IsActive && person.Spot.Activity == PersonActivity.Queue) queue++;
            }
            Assert.Greater(queue, 0, "a queue at the bar");
        }

        [UnityTest]
        public IEnumerator Chris_TellsWhoeverStopsOnHisRug_AndThanksThemOnceTheDogIsFound()
        {
            LodgePlan plan = LodgeLayout.PlanAt(Seed, 0, 0);
            double z = plan.StartZ + 0.5 * (DogStory.RugV0 + DogStory.RugV1), x = plan.CentreX + 0.5 * (DogStory.RugX0 + DogStory.RugX1) * plan.Side;
            yield return Begin(plan.CentreX, z - 40, z - 80, z + 60);
            _game.Progress.DogStory = DogStorySteps.Unheard;
            yield return Wait(20);
            PersonActor chris = null;
            foreach (PersonActor person in _people.People) if (person.IsActive && person.Spot.Story) chris = person;
            Assert.IsNotNull(chris, "there he is");
            Assert.IsTrue(chris.IsShown);

            // Over the rug at a rider's pace: a rider who does not stop has not asked
            for (double at = z - 30; at < z + 12; at += 14.0 / 60.0)
            {
                Stand(x, at);
                yield return null;
            }
            Assert.AreEqual(0, Said(chris, DogStory.First));
            Assert.AreEqual(DogStorySteps.Unheard, _game.Progress.DogStory);

            // Back up beside it, and onto it at a walk: a jump there would be a rider at full speed to him
            yield return Glide(x, z + 12, plan.CentreX, z);
            yield return Wait(120);
            yield return Glide(plan.CentreX, z, x, z);
            yield return Wait(60);
            Assert.AreEqual(1, Said(chris, DogStory.First), "he has something on his mind");
            Assert.AreEqual(0, Said(chris, DogStory.Second), "one thing at a time");
            Assert.AreEqual(DogStorySteps.Told, _game.Progress.DogStory);

            // The rider rolls off again, and hears the rest
            yield return Glide(x, z, plan.CentreX, z + 4);
            yield return Wait(200);
            Assert.AreEqual(1, Said(chris, DogStory.Second));
            yield return Glide(plan.CentreX, z + 4, plan.CentreX, z);
            yield return Wait(400);

            Assert.IsTrue(_game.TellDogStory(DogStorySteps.Found));
            yield return Glide(plan.CentreX, z, x, z);
            yield return Wait(240);
            Assert.AreEqual(1, Said(chris, DogStory.Thanks));
            Assert.AreEqual(1, Said(chris, DogStory.First), "and no more of that");
            Assert.AreEqual(GameState.Playing, _game.CurrentState, "nothing stops for it");
            Assert.AreEqual(PersonStage.Living, chris.Mind.Stage, "nor did he have to jump aside");
        }

        // From one place to another at a walk
        private IEnumerator Glide(double fromX, double fromZ, double toX, double toZ)
        {
            double far = Math.Sqrt((toX - fromX) * (toX - fromX) + (toZ - fromZ) * (toZ - fromZ));
            for (double gone = 0; gone < far; gone += 3.0 / 60.0)
            {
                Stand(fromX + (toX - fromX) * gone / far, fromZ + (toZ - fromZ) * gone / far);
                yield return null;
            }
            Stand(toX, toZ);
        }

        private int Said(PersonActor person, string line)
        {
            int count = 0;
            foreach (ShoutInfo shout in _shouts) if (shout.Speaker == person.transform && shout.Text == line) count++;
            return count;
        }
    }
}
