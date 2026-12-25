using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Lifts;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;
using Object = UnityEngine.Object;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// Every roof is ridden like a ramp: a rider dropped at speed on a parked car, a shop (its slopes, the
    /// valley between two of them), the bandstand, a lift station's housing and hut, a gondola cabin, a log
    /// lodge and a cliff cabin is on its board, not in a heap, and rides off onto the snow; a car throws
    /// the rider back up, and so do a dumpster and a parked plow in an alley, which only a real hit into
    /// their side makes a wipeout. A rider left all but standing on a shop roof or in a valley gets away by gravity alone.
    /// The traffic's roofs are in TownTrafficTests. Every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class RoofRideTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const float Drop = 3f;
        private const int Seed = 42;
        private const float Grade = 0.2f;
        private const double OriginX = 0, OriginZ = 36 * 256.0;   // a chunk with a block's whole street and its snow ramp
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private Collider _landedOn;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            _landedOn = null;
            _manager = Make("GameManager").AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
            // The rider first, so that its actions let go of the devices before the Input System is put back
            if (_rider != null) Object.DestroyImmediate(_rider);
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            foreach (Mesh mesh in _meshes) Object.DestroyImmediate(mesh);
            _meshes.Clear();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            ControlScheme.SetTouch(false);
            base.TearDown();
        }

        private GameObject Make(string name)
        {
            var go = new GameObject(name);
            _made.Add(go);
            return go;
        }

        #region The snow and the roofs

        // A slope of snow through (0, 0, 0), falling grade metres a metre
        private void Snow(float grade)
        {
            GameObject snow = GameObject.CreatePrimitive(PrimitiveType.Plane);
            _made.Add(snow);
            snow.name = "Snow";
            snow.layer = LayerMask.NameToLayer("Ground");
            snow.transform.rotation = Quaternion.Euler(Mathf.Atan(grade) * Mathf.Rad2Deg, 0f, 0f);
            snow.transform.localScale = new Vector3(60f, 1f, 60f);
        }

        // The town's snow in its chunk's own space
        private static float Street(double x, double z) => (float)(-(z - OriginZ) * Grade);

        private TownBuilder.TownSolids Town(List<TownItem> items)
        {
            Snow(Grade);
            TownBuilder.TownSolids solids = TownBuilder.BuildChunkSolids(Make("Town").transform, items, OriginX, OriginZ, Street, null);
            if (solids.GroundMesh != null) _meshes.Add(solids.GroundMesh);
            if (solids.CarMesh != null) _meshes.Add(solids.CarMesh);
            while (!solids.Done) TownBuilder.AddPending(solids, 48);
            Physics.SyncTransforms();
            return solids;
        }

        private static List<TownItem> Block()
        {
            var items = new List<TownItem>();
            TownLayout.ItemsInRect(Seed, OriginX - 128, OriginZ - 128, OriginX + 128, OriginZ + 128, items);
            return items;
        }

        private static Vector3 Down(Vector3 from)
        {
            Assert.IsTrue(Physics.Raycast(from, Vector3.down, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore));
            Assert.IsNotNull(RoofDeck.Of(hit.collider), "a roof under " + from + ", not " + hit.collider.name);
            return hit.point;
        }

        // Where the rider comes down for each kind of roof, once it is built
        private Vector3 Stand(string roof)
        {
            switch (roof)
            {
                case "car":
                case "van":
                    Town(new List<TownItem> { new TownItem { Kind = roof == "car" ? TownItemKind.ParkedCar : TownItemKind.ParkedVan, X = OriginX, Z = OriginZ } });
                    return Down(new Vector3(0f, 10f, 0f));

                case "shop":
                case "valley":
                {
                    // Two shops off a real street, side by side: the ridge of the upper one, or between the two
                    List<TownItem> shops = Block().Where(i => i.Kind == TownItemKind.Shop).OrderBy(i => i.Z).ToList();
                    TownItem upper = default, lower = default;
                    bool found = false;
                    for (int i = 0; i < shops.Count && !found; i++)
                    {
                        for (int k = i + 1; k < shops.Count && !found; k++)
                        {
                            if (Math.Abs(shops[i].X - shops[k].X) > 0.01) continue;
                            if (shops[k].Z - shops[i].Z > (shops[k].Length + shops[i].Length) * 0.5 + 2) break;
                            upper = shops[i];
                            lower = shops[k];
                            found = true;
                        }
                    }
                    Assert.IsTrue(found, "two shops side by side");
                    Town(new List<TownItem> { upper, lower });
                    float x = (float)(upper.X - OriginX), z = (float)(upper.Z - OriginZ), down = roof == "shop" ? 1f : (float)upper.Length * 0.5f;
                    return Down(new Vector3(x, Street(OriginX, upper.Z + down) + 25f, z + down));
                }

                case "bandstand":
                    Town(new List<TownItem> { new TownItem { Kind = TownItemKind.Bandstand, X = OriginX, Z = OriginZ } });
                    return Down(new Vector3(0f, 15f, 1f));

                case "log lodge":
                {
                    Snow(0f);
                    var lodge = new Structure { Kind = StructureKind.Lodge, CellA = 1, CellB = 4, Side = 1, Yaw = -90f, Variant = 1 };
                    GameObject root = StructureBuilder.BuildLodge(in lodge, 2f, null);
                    _made.Add(root);
                    root.transform.SetPositionAndRotation(Vector3.up * LodgeArt.FloorLift, Quaternion.Euler(0f, -90f, 0f));
                    Physics.SyncTransforms();
                    return Down(new Vector3(0f, 20f, 1f));
                }

                case "cliff cabin":
                {
                    Snow(0f);
                    var cabins = new List<CliffCabin> { new CliffCabin { X = 0, Z = 0, Yaw = 60 } };
                    CliffFieldSolid.Build(CliffFieldArt.Build(null, cabins, null, 0, 0, (x, z) => 0), Make("Chunk").AddComponent<TerrainChunk>());
                    Physics.SyncTransforms();
                    return Down(new Vector3(0f, 20f, 1f));
                }
            }
            throw new ArgumentException(roof);
        }

        #endregion

        #region The rider

        private IEnumerator Ready()
        {
            _rider = new GameObject("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.layer = LayerMask.NameToLayer("Player");
            _rider.transform.position = new Vector3(0f, 200f, 0f);
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.3f;
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            var jump = _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<PlayerController>();
            _rider.SetActive(true);
            jump.OnLand += (air, clean) =>
            {
                if (_landedOn == null && RoofDeck.Of(_physics.GroundCollider) != null) _landedOn = _physics.GroundCollider;
            };
            _manager.SetPlayerReference(_rider.transform);
            yield return null;
            _manager.StartRun(GameMode.Standard);
            yield return null;
        }

        // StartFrom, not TeleportTo: the run began high up, and a rider far below their last safe place is put back there
        private void Put(Vector3 at, float kmh)
        {
            _rider.GetComponent<PlayerController>().StartFrom(at, Quaternion.identity);
            Physics.SyncTransforms();
            _physics.SetSpeedAfterRecovery(kmh);
            Fly(_physics, kmh);
        }

        // The board's speed is taken up on the snow only: one put in the air flies on as it left it
        internal static void Fly(SnowboardPhysics physics, float kmh)
        {
            typeof(SnowboardPhysics).GetField("_velocity", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(physics, new Vector3(0f, 0f, kmh / 3.6f));
        }

        // In the air Drop over a place on a roof when they get there
        private void DropOn(Vector3 place, float kmh, float drop = Drop)
        {
            float seconds = Mathf.Sqrt(2f * drop / _physics.Gravity);
            Put(place + new Vector3(0f, drop, -kmh / 3.6f * seconds), kmh);
        }

        private bool OnTheSnow => _physics.IsGrounded && _physics.GroundCollider != null && RoofDeck.Of(_physics.GroundCollider) == null;

        // Rides on until the board is on the snow again; most is the fastest it was thrown up on the way
        private IEnumerator RideOff(string what, float seconds, float[] most)
        {
            bool off = false;
            for (int i = 0; i < seconds / Frame && !off; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown, what + ": a wipeout at " + _rider.transform.position);
                if (_landedOn == null) continue;
                most[0] = Mathf.Max(most[0], _physics.Velocity.y);
                off = OnTheSnow;
            }
            Assert.IsNotNull(_landedOn, what + ": the roof was missed, " + _rider.transform.position);
            Assert.IsTrue(off, what + ": still up there after " + seconds + " s at " + _rider.transform.position);
        }

        #endregion

        [UnityTest]
        public IEnumerator ComingDownOnARoof_IsALanding_AndRidesOff(
            [Values("car", "van", "shop", "valley", "bandstand", "log lodge", "cliff cabin")] string roof, [Values(60f, 80f, 110f)] float kmh)
        {
            yield return Ready();
            Vector3 place = Stand(roof);
            DropOn(place, kmh);

            var most = new float[1];
            yield return RideOff(roof + " at " + kmh, 10f, most);
            if (roof == "car" || roof == "van")
            {
                Assert.AreEqual(1f, RoofDeck.Of(_landedOn).Bounce);
                Assert.GreaterOrEqual(most[0], BounceRules.Least - 0.5f, "thrown back up off it");
            }
        }

        [UnityTest]
        public IEnumerator ComingDownHalfOverACarsSide_IsNoWipeout([Values(0.9f, 1.05f, 1.2f, 1.35f, 1.36f, 1.38f, 1.41f)] float aside, [Values(-1, 1)] int side)
        {
            yield return Ready();
            Vector3 place = Stand("car");
            DropOn(new Vector3(side * aside, place.y, place.z), 60f);
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown, "a wipeout at " + _rider.transform.position);
            }
            Assert.IsTrue(OnTheSnow, "and down on the street, not still at " + _rider.transform.position);
        }

        [UnityTest]
        public IEnumerator RidingIntoACarsEnd_IsStillAWipeout([Values("car", "van")] string what, [Values(60f, 80f, 110f)] float kmh)
        {
            yield return Ready();
            Stand(what);
            Put(new Vector3(0f, Street(0, OriginZ - 12) + 0.1f, -12f), kmh);
            bool down = false;
            string way = "";
            for (int i = 0; i < 90 && !down; i++)
            {
                yield return null;
                down = _crash.IsDown;
                Vector3 at = _rider.transform.position;
                if (i % 3 == 0) way += $" ({at.x:F1}, {at.y - Street(0, OriginZ + at.z):F2}, {at.z:F1})";
            }
            Assert.IsTrue(down, "went on, x, height over the street, z:" + way);
        }

        // One thing in the town's alley, its middle at the chunk's
        private static TownItem InAlley(TownItemKind kind)
        {
            bool plow = kind == TownItemKind.ParkedPlow;
            return new TownItem
            {
                Kind = kind, X = OriginX, Z = OriginZ, Side = 1,
                Length = plow ? TownAlley.PlowLength : TownAlley.DumpsterLength, Width = plow ? TownAlley.PlowWidth : TownAlley.DumpsterWidth
            };
        }

        [UnityTest]
        public IEnumerator ComingDownOnADumpsterOrAPlow_ThrowsTheRiderBackUp(
            [Values(TownItemKind.Dumpster, TownItemKind.ParkedPlow)] TownItemKind kind, [Values(30f, 60f)] float kmh)
        {
            yield return Ready();
            Town(new List<TownItem> { InAlley(kind) });
            DropOn(Down(new Vector3(0f, 10f, -0.3f)), kmh);

            var most = new float[1];
            yield return RideOff(kind + " at " + kmh, 10f, most);
            Assert.AreEqual(1f, RoofDeck.Of(_landedOn).Bounce);
            Assert.GreaterOrEqual(most[0], BounceRules.Least - 0.5f, "thrown back up off it");
        }

        [UnityTest]
        public IEnumerator RidingIntoADumpster_IsAWipeoutOnlyAtSpeed([Values(12f, 90f)] float kmh)
        {
            yield return Ready();
            Town(new List<TownItem> { InAlley(TownItemKind.Dumpster) });
            float from = kmh > WallRules.CrashKmh ? -10f : -3f;
            Put(new Vector3(0f, Street(0, OriginZ + from) + 0.1f, from), kmh);

            bool down = false;
            for (int i = 0; i < 90 && !down; i++)
            {
                yield return null;
                down = _crash.IsDown;
            }
            Assert.AreEqual(kmh > WallRules.CrashKmh, down, "at " + kmh + " km/h into its end");
        }

        [UnityTest]
        public IEnumerator LeftAllButStandingOnAShopRoof_ARiderGetsAway([Values("shop", "valley")] string roof)
        {
            yield return Ready();
            Vector3 place = Stand(roof);
            Put(place + Vector3.up * 0.6f, 2f);
            yield return RideOff(roof, 30f, new float[1]);
        }

        [UnityTest]
        public IEnumerator TheSnowRamp_GoesUpOntoTheShopRoofs_AndTheyAreRiddenToTheirEnd()
        {
            yield return Ready();
            List<TownItem> items = Block().Where(i => i.Kind == TownItemKind.Shop || i.Kind == TownItemKind.RoofRamp).ToList();
            TownItem ramp = items.Where(i => i.Kind == TownItemKind.RoofRamp).OrderBy(i => i.Z).First();
            Town(items);

            double entry = ramp.Z - ramp.Length * 0.5 - 6;
            Put(new Vector3((float)(ramp.X - OriginX), Street(ramp.X, entry) + 0.1f, (float)(entry - OriginZ)), 80f);

            float highest = 0f;
            bool onARoof = false;
            for (int i = 0; i < 40 / Frame; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown, "a wipeout at " + _rider.transform.position);
                Vector3 at = _rider.transform.position;
                float over = at.y - Street(at.x + OriginX, at.z + OriginZ);
                highest = Mathf.Max(highest, over);
                if (_physics.IsGrounded && over > 5f) onARoof = true;
                if (onARoof && OnTheSnow) break;
            }
            Assert.IsTrue(onARoof, "up on the roofs; got " + highest + " m over the street");
            Assert.IsTrue(OnTheSnow, "and down again, not still at " + _rider.transform.position);
        }

        #region The lifts

        private static LiftLine Line(bool gondola)
        {
            for (int t = 0; t < 40; t++)
            {
                for (int g = 0; g <= LiftLayout.LastSegment; g++)
                {
                    LiftLine line;
                    if (gondola ? LiftLayout.TryGetGondola(Seed, Settings, t, g, out line) : LiftLayout.TryGetChairlift(Seed, Settings, t, g, out line)) return line;
                }
            }
            Assert.Fail("no line on seed " + Seed);
            return null;
        }

        private static bool Level(double x, double z, out double y)
        {
            y = 0;
            return true;
        }

        // The line built on level snow round (x, z), with the rider waiting high above that place
        // (all of it, or until the station of that name stands)
        private IEnumerator Lift(LiftLine line, float x, float z, string station = null)
        {
            Snow(0f);
            _made[_made.Count - 1].transform.position = new Vector3(x, 0f, z);
            yield return Ready();
            var director = Make("LiftDirector").AddComponent<LiftDirector>();
            director.SetWorld(Seed, Settings, Level);
            director.SetPlayer(_rider);
            var seats = new List<Vector3>();
            for (int i = 0; i < 4000; i++)
            {
                Put(new Vector3(x, 60f, z), 0f);
                yield return null;
                if (!director.TryGetBuiltLine(line, seats)) continue;
                if (seats.Count == line.SupportZ.Count || (station != null && director.RootOf(line).Find(station) != null)) break;
            }
            if (station != null) Assert.IsNotNull(director.RootOf(line).Find(station), station + " stands");
            Assert.GreaterOrEqual(seats.Count, 2, "the line is built");
        }

        private static Transform Nearest(string name, Vector3 to, bool onlyShown)
        {
            Transform nearest = null;
            foreach (RoofDeck deck in Object.FindObjectsByType<RoofDeck>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Transform t = deck.transform;
                if (t.name != name || (onlyShown && !deck.gameObject.activeInHierarchy)) continue;
                if (nearest == null || (t.position - to).sqrMagnitude < (nearest.position - to).sqrMagnitude) nearest = t;
            }
            Assert.IsNotNull(nearest, "no " + name);
            return nearest;
        }

        [UnityTest]
        public IEnumerator ComingDownOnALiftStation_IsALanding_AndRidesOff(
            [Values(LiftDirector.HousingRoofName, LiftDirector.HutRoofName)] string roof, [Values(60f, 80f, 110f)] float kmh)
        {
            LiftLine line = Line(false);
            float x = (float)line.X, z = (float)line.TopZ;
            yield return Lift(line, x, z);
            Transform top = Nearest(roof, new Vector3(x, 0f, z), true);
            _landedOn = null;
            DropOn(top.position, kmh);
            yield return RideOff(roof + " at " + kmh, 10f, new float[1]);
            Assert.AreEqual(roof, _landedOn.name);
        }

        [UnityTest]
        public IEnumerator RidingBetweenAStationsLegs_NothingIsInTheWay(
            [Values(false, true)] bool gondola, [Values("TopTerminal", "BottomTerminal")] string station, [Values(40f, 90f)] float kmh)
        {
            LiftLine line = Line(gondola);
            float x = (float)line.X, z = (float)(station == "TopTerminal" ? line.TopZ : line.BottomZ);
            yield return Lift(line, x, z, station);
            int grazes = 0;
            _crash.OnGraze += () => grazes++;

            Put(new Vector3(x, 0.1f, z - 12f), kmh);
            string way = "";
            bool through = false;
            for (int i = 0; i < 180 && !through; i++)
            {
                yield return null;
                Vector3 at = _rider.transform.position;
                if (i % 6 == 0) way += $" ({at.x - x:F2}, {at.y:F2}, {at.z - z:F1})";
                Assert.IsFalse(_crash.IsDown, "a wipeout, x, y, z:" + way);
                through = at.z > z + LiftArt.LegZ(line.Kind) + 2f;
            }
            Assert.IsTrue(through, "stopped on the way, x, y, z:" + way);
            Assert.AreEqual(0, grazes, "nothing was touched");
            Assert.AreEqual(x, _rider.transform.position.x, 0.3f, "nor turned aside");
            Assert.Greater(_physics.CurrentSpeedKmh, 0.8f * kmh, "and the speed kept, but for the drift back to cruising");
        }

        [UnityTest]
        public IEnumerator RidingStraightIntoAStationsLeg_IsStillAWipeout([Values(false, true)] bool gondola)
        {
            LiftLine line = Line(gondola);
            float x = (float)line.X, z = (float)line.TopZ;
            yield return Lift(line, x, z, "TopTerminal");
            Put(new Vector3(x + LiftArt.LegX(line.Kind), 0.1f, z - 12f), 90f);
            bool down = false;
            for (int i = 0; i < 90 && !down; i++)
            {
                yield return null;
                down = _crash.IsDown;
            }
            Assert.IsTrue(down, "went on to " + _rider.transform.position);
        }

        [UnityTest]
        public IEnumerator AStationsHousing_IsThereOnlyFromAbove()
        {
            LiftLine line = Line(false);
            float x = (float)line.X, z = (float)line.TopZ;
            yield return Lift(line, x, z);
            Transform roof = Nearest(LiftDirector.HousingRoofName, new Vector3(x, 0f, z), true);
            var collider = roof.GetComponent<Collider>();
            Assert.IsTrue(collider.enabled, "for a rider over it");

            // At the cables' height, as one riding a cable in arrives
            Put(roof.position + new Vector3(0f, -1f, -6f), 20f);
            yield return null;
            yield return null;
            Assert.IsFalse(collider.enabled, "and not for one who comes in along a cable");
        }

        [UnityTest]
        public IEnumerator ComingDownOnAGondolaCabin_RidesItsRoof([Values(5f, 60f, 110f)] float kmh)
        {
            LiftLine line = Line(true);
            float x = (float)line.X, z = (float)(line.TopZ + line.BottomZ) * 0.5f;
            yield return Lift(line, x, z);

            // Over one of the cabins and staying there, so that it is the nearest and keeps its place in the pool
            Transform cabin = null;
            for (int i = 0; i < 5; i++)
            {
                cabin = Nearest(LiftDirector.CabinRoofName, cabin != null ? cabin.position : new Vector3(x, 15f, z), true);
                Put(cabin.position + Vector3.up * 4f, 0f);
                yield return null;
            }
            _landedOn = null;
            Vector3 was = cabin.position;
            yield return null;
            Vector3 going = (cabin.position - was) / Frame;
            const float drop = 1.2f;
            float seconds = Mathf.Sqrt(2f * drop / _physics.Gravity);
            DropOn(cabin.position + going * seconds, kmh, drop);

            for (int i = 0; i < 120 && _landedOn == null; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown, "a wipeout on a cabin");
            }
            Assert.IsNotNull(_landedOn, "fell past it at " + _rider.transform.position + ", the cabin at " + cabin.position);
            Assert.AreEqual(LiftDirector.CabinRoofName, _landedOn.name);
        }

        #endregion
    }
}
