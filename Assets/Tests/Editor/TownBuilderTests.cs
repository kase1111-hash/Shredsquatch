using System;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The town's solids are built in code (TownBuilder), so their colliders, layers and tags can
    /// be checked in Edit Mode on a town chunk laid on a synthetic street grade: the parked cars
    /// are kickers with rideable, springy roofs over a crash body, the benches and ledges grind lines,
    /// the shops crash boxes under roofs to ride with snow ramps up to them, the bandstand a deck and a
    /// roof to ride, the terraces landable ground pitched with the street, and the garden sets and lamps
    /// drawn only. And one town chunk's build never takes more than 4 ms a step.
    /// </summary>
    [TestFixture]
    public class TownBuilderTests
    {
        private const int Seed = 42;
        private const int GroundLayer = 8;
        private const int ObstaclesLayer = 10;
        private const int IgnoreRaycastLayer = 2;
        private const double ChunkSize = 256;
        private static readonly Vector2Int Plaza = new Vector2Int(0, 37), Block = new Vector2Int(0, 36);
        private Vector2Int Coord = Plaza;
        private const float Grade = 0.2f;

        /// <summary>The most one step of a town chunk's build may take on a desktop (ms).</summary>
        private const double StepBudgetMs = 4.0;

        private readonly List<GameObject> _created = new List<GameObject>();
        private readonly List<Object> _meshes = new List<Object>();

        private double OriginX => Coord.x * ChunkSize;
        private double OriginZ => Coord.y * ChunkSize;

        [SetUp]
        public void SetUp()
        {
            Coord = Plaza;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _created)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _created.Clear();
            foreach (Object mesh in _meshes)
            {
                if (mesh != null) Object.DestroyImmediate(mesh);
            }
            _meshes.Clear();
        }

        // The street's snow (chunk-local) at a world x and z: the town's grade, falling downhill (+Z)
        private Func<double, double, float> Ground()
        {
            double oz = OriginZ;
            return (x, z) => (float)(-(z - oz) * Grade);
        }

        private List<TownItem> Items()
        {
            var items = new List<TownItem>();
            double half = ChunkSize * 0.5;
            TownLayout.ItemsInRect(Seed, OriginX - half, OriginZ - half, OriginX + half, OriginZ + half, items);
            Assert.Greater(items.Count, 100, "the chunk is in the town");
            return items;
        }

        // The chunk's solids, all of them added
        private GameObject Build(List<TownItem> items, out TownBuilder.TownSolids solids)
        {
            var parent = new GameObject("TownChunk");
            _created.Add(parent);
            solids = TownBuilder.BuildChunkSolids(parent.transform, items, OriginX, OriginZ, Ground(), null);
            if (solids.GroundMesh != null) _meshes.Add(solids.GroundMesh);
            if (solids.CarMesh != null) _meshes.Add(solids.CarMesh);
            int guard = 0;
            while (!solids.Done && guard++ < 1000) TownBuilder.AddPending(solids, 48);
            Assert.IsTrue(solids.Done);
            Physics.SyncTransforms();
            return parent;
        }

        private static int Count(List<TownItem> items, TownItemKind kind)
        {
            int n = 0;
            foreach (TownItem item in items)
            {
                if (item.Kind == kind) n++;
            }
            return n;
        }

        private Vector3 Local(double x, double y, double z) => new Vector3((float)(x - OriginX), (float)y, (float)(z - OriginZ));

        private static bool Down(Vector3 from, out RaycastHit hit)
        {
            return Physics.Raycast(from, Vector3.down, out hit, 20f, ~0, QueryTriggerInteraction.Ignore);
        }

        [Test]
        public void ParkedCar_IsAKicker()
        {
            List<TownItem> items = Items();
            GameObject parent = Build(items, out TownBuilder.TownSolids solids);
            Func<double, double, float> ground = Ground();

            Assert.AreEqual(GroundLayer, solids.Ground.layer);
            Assert.AreEqual("Untagged", solids.Ground.tag);
            MeshCollider mesh = solids.Ground.GetComponent<MeshCollider>();
            Assert.IsNotNull(mesh, "the roofs and drifts are one mesh collider");
            Assert.IsFalse(mesh.isTrigger);
            Assert.AreEqual(0f, RoofDeck.Of(mesh).Bounce, "a building has no spring");

            Transform decks = solids.Ground.transform.Find(TownBuilder.CarsName);
            Assert.IsNotNull(decks, "the cars' tops are one more");
            Assert.AreEqual(GroundLayer, decks.gameObject.layer);
            Assert.AreEqual("Untagged", decks.tag);
            Assert.AreEqual(1f, RoofDeck.Of(decks.GetComponent<MeshCollider>()).Bounce, "a car has");

            int cars = 0, ramps = 0;
            foreach (TownItem car in items)
            {
                if (car.Kind != TownItemKind.ParkedCar && car.Kind != TownItemKind.ParkedVan) continue;
                cars++;
                int shape = TownArt.ParkedShape(car);
                float foot = ground(car.X, car.Z);

                // Landing on the roof is landing on a car's deck, at the roof's snow cap
                Assert.IsTrue(Down(Local(car.X, foot + 6, car.Z), out RaycastHit roof), "a roof under the sky");
                Assert.AreSame(decks.gameObject, roof.collider.gameObject, "the roof is ridden");
                Assert.AreEqual(foot + CarDeck.Top(shape), roof.point.y, 0.1f);
                Assert.Greater(roof.normal.y, 0.9f);

                // Its bonnet too, lower down
                float nose = CarArt.Length[shape] * 0.5f - 0.3f;
                Assert.IsTrue(Down(Local(car.X, foot + 6, car.Z + nose), out RaycastHit bonnet));
                Assert.AreSame(decks.gameObject, bonnet.collider.gameObject, "the bonnet is ridden");
                // It is tipped with the street, so that what is over the snow leans downhill: where on the car the ray comes down
                float tip = Mathf.Atan(Grade), at = nose;
                for (int i = 0; i < 8; i++) at = (nose - CarDeck.HeightAt(shape, at) * Mathf.Sin(tip)) / Mathf.Cos(tip);
                Assert.AreEqual(foot + CarDeck.HeightAt(shape, at) * Mathf.Cos(tip) - at * Mathf.Sin(tip), bonnet.point.y, 0.05f);

                if (!car.Ramp) continue;
                ramps++;

                // Half way up the drift, its deck
                TownArt.DriftShape d = TownArt.Drift(car, OriginX, OriginZ, ground);
                Vector3 mid = (Vec(d.EntryLeft) + Vec(d.EntryRight) + Vec(d.LipLeft) + Vec(d.LipRight)) * 0.25f;
                Assert.IsTrue(Down(mid + Vector3.up * 5f, out RaycastHit deck));
                Assert.AreEqual(solids.Ground, deck.collider.gameObject, "the drift is ridden");
                Assert.AreEqual(mid.y, deck.point.y, 0.05f);
            }
            Assert.Greater(cars, 10);
            Assert.Greater(ramps, 3);

            // The bodies: Rock on Obstacles, under the roof plane and inside its outline
            int bodies = 0;
            foreach (Transform t in solids.Rock.transform)
            {
                if (t.name != TownBuilder.CarName) continue;
                bodies++;
                Assert.AreEqual(ObstaclesLayer, t.gameObject.layer);
                Assert.AreEqual("Rock", t.tag);
                Assert.AreEqual(0f, t.localEulerAngles.y, 1e-3f);
                Assert.AreEqual(0f, t.localEulerAngles.z, 1e-3f);
                BoxCollider box = t.GetComponent<BoxCollider>();
                float top = box.center.y + box.size.y * 0.5f;
                Assert.LessOrEqual(top, Mathf.Max(CarDeck.BodyTop(0), CarDeck.BodyTop(1), CarDeck.BodyTop(2)) + 1e-4f, "under the bonnet");
                Assert.LessOrEqual(box.size.x, Mathf.Max(CarArt.Width[0], CarArt.Width[1], CarArt.Width[2]) + 1e-4f);
                Assert.IsNotNull(t.GetComponentInParent<RidableTop>(), "coming down on top of one is no crash");
            }
            Assert.AreEqual(cars, bodies);

            // A takeoff zone on every ramp car's lip (D's AddTakeoffZone builds it), and on the alleys' kickers
            var zones = new List<RampZone>();
            foreach (Transform t in solids.Ground.transform)
            {
                if (t.name != TownBuilder.ZoneName) continue;
                RampZone zone = t.GetComponentInChildren<RampZone>(true);
                Assert.IsNotNull(zone, "AddTakeoffZone gives every car drift a zone");
                zones.Add(zone);
                Assert.AreEqual(JumpController.RampType.CarDrift, zone.Ramp);
                Assert.IsFalse(zone.AutoLaunch);
                Assert.IsTrue(zone.Takeoff);
                Assert.AreEqual(IgnoreRaycastLayer, zone.gameObject.layer);
            }
            int kickers = 0;
            foreach (TownItem item in items) if (TownAlley.IsAlley(item.Kind) && item.Ramp) kickers++;
            Assert.Greater(kickers, 3);
            Assert.AreEqual(ramps + kickers, zones.Count);
        }

        [Test]
        public void EveryShop_HasItsDrawnRoofToRide_AndARampUpToSomeOfThem()
        {
            Coord = Block;      // no shops, and so no ramps, stand at the plaza
            List<TownItem> items = Items();
            Build(items, out TownBuilder.TownSolids solids);
            Func<double, double, float> ground = Ground();

            int shops = 0, ramps = 0, joined = 0;
            foreach (TownItem item in items)
            {
                if (item.Kind == TownItemKind.Shop)
                {
                    TownArt.RoofShape roof = TownArt.ShopRoof(item);
                    float floor = TownArt.ShopFloor(item, ground, out _);
                    for (int i = -3; i <= 3; i++)
                    {
                        float along = i / 3.2f * roof.HalfAlong;
                        Assert.IsTrue(Down(Local(item.X, floor + 15, item.Z + along), out RaycastHit hit));
                        if (hit.collider.gameObject != solids.Ground) continue;     // a neighbour's stands over the edge
                        float expected = Mathf.Lerp(roof.Ridge, roof.Eave, Mathf.Abs(along) / roof.HalfAlong);
                        Assert.GreaterOrEqual(hit.point.y, floor + expected - 0.05f, $"the roof {along:F1} m from its ridge");
                        Assert.Greater(hit.normal.y, 0.8f, "not too steep to stand on");
                        shops++;
                    }
                }
                else if (item.Kind == TownItemKind.RoofRamp)
                {
                    TownArt.DriftShape d = TownArt.RoofRamp(item, OriginX, OriginZ, ground);
                    Vector3 mid = (Vec(d.EntryLeft) + Vec(d.EntryRight) + Vec(d.LipLeft) + Vec(d.LipRight)) * 0.25f;
                    Assert.IsTrue(Down(mid + Vector3.up * 5f, out RaycastHit deck));
                    Assert.AreEqual(solids.Ground, deck.collider.gameObject, "the ramp is ridden");
                    Assert.AreEqual(mid.y, deck.point.y, 0.05f);

                    // Past its lip, the shop's eaves, just under it (unless the shop is the next chunk's to build)
                    double end = item.Z + item.Length * 0.5 + 1;
                    ramps++;
                    if (!items.Exists(i => i.Kind == TownItemKind.Shop && Math.Abs(i.X - item.X) < 8 && Math.Abs(i.Z - end) < i.Length * 0.5)) continue;
                    joined++;
                    Vector3 lip = (Vec(d.LipLeft) + Vec(d.LipRight)) * 0.5f;
                    Assert.IsTrue(Down(lip + new Vector3(0f, 5f, 0.1f), out RaycastHit eaves));
                    Assert.AreEqual(solids.Ground, eaves.collider.gameObject);
                    Assert.That(lip.y - eaves.point.y, Is.InRange(-0.15f, 0.1f), "no step onto the roof");
                }
            }
            Assert.Greater(shops, 40);
            Assert.Greater(ramps, 0);
            Assert.Greater(joined, 0);
        }

        [Test]
        public void Bandstand_HasADeckAndARoofToRide()
        {
            var stand = new TownItem { Kind = TownItemKind.Bandstand, X = OriginX, Z = OriginZ };
            Func<double, double, float> ground = Ground();
            Build(new List<TownItem> { stand }, out TownBuilder.TownSolids solids);

            Assert.IsTrue(Down(new Vector3(2f, 12f, 0f), out RaycastHit roof));
            Assert.AreEqual(solids.Ground, roof.collider.gameObject);
            Assert.That(roof.point.y, Is.InRange(TownArt.StandEaves, TownArt.StandRidge));

            Assert.IsTrue(Down(new Vector3(0f, 3f, 0f), out RaycastHit deck), "a deck under the roof");
            Assert.AreEqual(TownArt.StandDeck, deck.point.y, 0.02f);
            Assert.AreEqual(TownArt.DeckFall, Vector3.Angle(Vector3.up, deck.normal), 0.1f);
            Assert.Greater(deck.normal.z, 0f, "falling downhill, so that nobody comes to rest on it");
        }

        [Test]
        public void BenchAndLedge_AreGrindSurfaces()
        {
            List<TownItem> items = Items();
            GameObject parent = Build(items, out TownBuilder.TownSolids solids);

            int benches = 0, ledges = 0, joined = 0;
            foreach (GrindSurface surface in parent.GetComponentsInChildren<GrindSurface>(true))
            {
                Assert.IsTrue(surface.IsLine);
                Assert.AreEqual(0f, surface.transform.localEulerAngles.z, 1e-3f, "never rolled");
                Assert.AreEqual(0f, Mathf.DeltaAngle(0f, surface.transform.localEulerAngles.y), 0.5f, "along the street");
                Assert.AreEqual(0f, Mathf.DeltaAngle(0f, surface.transform.localEulerAngles.x), 1e-3f, "turned by yaw only");
                Assert.AreNotEqual("Tree", surface.tag);
                if (surface.Type == RailType.Bench)
                {
                    benches++;
                    Assert.AreEqual(TownBuilder.BenchHalfWidth, surface.DeckHalfWidth, 1e-4f);
                    Assert.AreEqual(TownBuilder.BenchCap, surface.PointsCap);
                    Assert.AreEqual(TownLayout.BenchRowLength, surface.DeckEndZ, 0.05, "one deck across the gaps");
                }
                else
                {
                    Assert.AreEqual(RailType.Ledge, surface.Type);
                    ledges++;
                    Assert.AreEqual(TownBuilder.LedgeHalfWidth, surface.DeckHalfWidth, 1e-4f);
                    // A block's long ledge pays as one long rail
                    Assert.AreEqual(surface.LineGroup != 0 ? RailLineLooks.Cap : TownBuilder.LedgeCap, surface.PointsCap);
                    Assert.AreEqual(surface.LineGroup != 0, surface.IsLongLine);
                    if (surface.LineGroup != 0) joined++;
                }
            }
            Assert.AreEqual(Count(items, TownItemKind.BenchRow), benches);
            Assert.AreEqual(Count(items, TownItemKind.Ledge), ledges);
            Assert.Greater(joined, 0, "some of them make a long ledge");
        }

        [Test]
        public void Shops_AreRockBoxes_OnTheRockHolder()
        {
            List<TownItem> items = Items();
            GameObject parent = Build(items, out TownBuilder.TownSolids solids);

            Assert.AreEqual(ObstaclesLayer, solids.Rock.layer);
            Assert.AreEqual("Rock", solids.Rock.tag);
            int expected = Count(items, TownItemKind.Shop) + Count(items, TownItemKind.WelcomeBoard)
                + Count(items, TownItemKind.PlazaTree) + 2 * Count(items, TownItemKind.Arch);
            Assert.AreEqual(expected, solids.Rock.GetComponents<BoxCollider>().Length);

            foreach (Collider c in parent.GetComponentsInChildren<Collider>(true))
            {
                Assert.AreNotEqual("Tree", c.tag, c.name);
                Assert.AreNotEqual("Rail", c.tag, c.name);
            }

            // Riding into a shop's front crashes
            Func<double, double, float> ground = Ground();
            foreach (TownItem shop in items)
            {
                if (shop.Kind != TownItemKind.Shop || Math.Abs(shop.X - OriginX) > 100) continue;
                Vector3 from = Local(shop.X - shop.Side * 20, ground(shop.X, shop.Z) + 2.5, shop.Z);
                Vector3 dir = new Vector3(shop.Side, 0f, 0f);
                Assert.IsTrue(Physics.Raycast(from, dir, out RaycastHit hit, 30f, 1 << ObstaclesLayer, QueryTriggerInteraction.Ignore));
                Assert.AreEqual(solids.Rock, hit.collider.gameObject);
                break;
            }
        }

        [Test]
        public void TheAlleys_AreSolid_UnderTopsToRide()
        {
            List<TownItem> items = Items();
            Build(items, out TownBuilder.TownSolids solids);
            Func<double, double, float> ground = Ground();

            Assert.IsNotNull(solids.Alley);
            Assert.AreEqual(ObstaclesLayer, solids.Alley.layer);
            Assert.AreEqual(0, solids.Alley.GetComponents<Collider>().Length, "each thing has its own: a rider slides off its own middle");
            GameObject springs = solids.Ground.transform.Find(TownBuilder.CarsName).gameObject;
            int things = 0, tops = 0, kickers = 0;
            foreach (TownItem item in items)
            {
                if (!TownAlley.IsAlley(item.Kind)) continue;
                int parts = TownArt.AlleyParts(item);
                if (parts > 0) things++;
                TownArt.AlleySeat(item, ground, out float y, out float pitch);
                var seat = Matrix4x4.TRS(Local(item.X, y, item.Z), Quaternion.Euler(pitch, 0f, 0f), Vector3.one);
                for (int i = 0; i < parts; i++)
                {
                    // Over the middle of each part: its own top, where it is drawn, over a solid body
                    TownArt.AlleyPart p = TownArt.AlleyPartOf(item, i);
                    Vector3 top = seat.MultiplyPoint3x4(new Vector3((p.X0 + p.X1) * 0.5f, (p.Rear + p.Front) * 0.5f, (p.Z0 + p.Z1) * 0.5f));
                    Assert.IsTrue(Down(top + Vector3.up * 2f, out RaycastHit hit), item.Kind.ToString());
                    bool plow = item.Kind == TownItemKind.ParkedPlow;
                    if (p.Ridden || (plow && i == 0))
                    {
                        Assert.AreSame(p.Springy || plow ? springs : solids.Ground, hit.collider.gameObject, item.Kind + " is ridden");
                        Assert.AreEqual(top.y + (plow ? CarDeck.Top(CarDeck.Plow) - CarDeck.BodyTop(CarDeck.Plow) : 0f), hit.point.y, 0.12f, item.Kind.ToString());
                        Assert.Greater(hit.normal.y, 0.9f);
                        tops++;
                    }
                    float side = Mathf.Min(p.Rear, p.Front) * 0.4f;
                    Vector3 middle = seat.MultiplyPoint3x4(new Vector3((p.X0 + p.X1) * 0.5f, side, (p.Z0 + p.Z1) * 0.5f));
                    Collider[] at = Physics.OverlapSphere(middle, 0.02f, 1 << ObstaclesLayer, QueryTriggerInteraction.Ignore);
                    Assert.AreEqual(1, at.Length, item.Kind + " is solid");
                    Assert.AreEqual("Rock", at[0].tag);
                    Assert.IsNotNull(at[0].GetComponentInParent<LodgeWall>(), "only a real hit into it is a crash");
                    Assert.IsNotNull(at[0].GetComponentInParent<RidableTop>());
                }

                if (!item.Ramp) continue;
                kickers++;
                TownArt.DriftShape d = TownArt.AlleyKicker(item, OriginX, OriginZ, ground);
                Vector3 mid = (Vec(d.EntryLeft) + Vec(d.EntryRight) + Vec(d.LipLeft) + Vec(d.LipRight)) * 0.25f;
                Assert.IsTrue(Down(mid + Vector3.up * 5f, out RaycastHit deck));
                Assert.AreSame(solids.Ground, deck.collider.gameObject, "the kicker is ridden");
                Assert.AreEqual(mid.y, deck.point.y, 0.05f);
            }
            Assert.Greater(things, 60);
            Assert.Greater(tops, 50);
            Assert.Greater(kickers, 3);
            Assert.AreEqual(things, solids.Alley.transform.childCount);
        }

        [Test]
        public void AStreetWithoutAnAlley_HasNoHolderForOne()
        {
            var car = new TownItem { Kind = TownItemKind.ParkedCar, X = OriginX, Z = OriginZ, Length = 4.5, Width = 1.8 };
            var boxes = new TownItem { Kind = TownItemKind.Boxes, X = OriginX + 9, Z = OriginZ, Length = 2, Width = 1.4 };
            Build(new List<TownItem> { car, boxes }, out TownBuilder.TownSolids solids);
            Assert.IsNull(solids.Alley);
            Assert.AreEqual(0, TownBuilder.CollidersOf(boxes), "a rider goes through cardboard");
        }

        [Test]
        public void Terrace_IsLandableGround_PitchedWithTheStreet()
        {
            List<TownItem> items = Items();
            Build(items, out TownBuilder.TownSolids solids);
            Func<double, double, float> ground = Ground();

            int terraces = 0;
            foreach (Transform t in solids.Ground.transform)
            {
                if (t.name != TownBuilder.TerraceName) continue;
                terraces++;
                Assert.AreEqual(GroundLayer, t.gameObject.layer);
                Assert.AreEqual("Untagged", t.tag);
                Assert.AreEqual(Mathf.Atan(Grade) * Mathf.Rad2Deg, t.localEulerAngles.x, 0.1f, "pitched with the street");
            }
            Assert.AreEqual(Count(items, TownItemKind.Terrace), terraces);

            foreach (TownItem terrace in items)
            {
                if (terrace.Kind != TownItemKind.Terrace) continue;
                TownArt.TerraceTop(terrace, ground, out float top0, out float top1);
                Assert.IsTrue(Down(Local(terrace.X, (top0 + top1) * 0.5f + 5, terrace.Z), out RaycastHit hit));
                Assert.AreEqual(GroundLayer, hit.collider.gameObject.layer, "a landing on a terrace is snow");
                Assert.AreEqual((top0 + top1) * 0.5f, hit.point.y, 0.05f);
            }
        }

        [Test]
        public void Garden_AndLamps_AreDrawnOnly()
        {
            List<TownItem> items = Items();
            Build(items, out _);
            Func<double, double, float> ground = Ground();

            int checkedSets = 0;
            foreach (TownItem item in items)
            {
                if (item.Kind == TownItemKind.GardenSet)
                {
                    // Over a garden set: nothing above the terrace's deck
                    double streetX = item.X;
                    float deck = ground(item.X, item.Z) + (float)TownLayout.TerraceHeight;
                    if (Down(Local(streetX, deck + 6, item.Z), out RaycastHit hit))
                    {
                        Assert.LessOrEqual(hit.point.y, deck + 0.3f, "no collider over the garden set");
                    }
                    checkedSets++;
                }
                else if (item.Kind == TownItemKind.Lamp || item.Kind == TownItemKind.BackLamp)
                {
                    float foot = ground(item.X, item.Z);
                    if (Down(Local(item.X, foot + 6, item.Z), out RaycastHit hit))
                    {
                        Assert.LessOrEqual(hit.point.y, foot + 0.3f, "a lamp has no collider");
                    }
                }
            }
            Assert.Greater(checkedSets, 0);
        }

        [Test]
        public void TownChunk_BuildsInStepsOf4msOrLess()
        {
            List<TownItem> items = Items();
            Func<double, double, float> ground = Ground();

            // Once to warm up, then the best of three timed builds' slowest steps (a collection
            // landing in one step is not the build's cost)
            Run(items, ground, false, out _);
            double worst = double.MaxValue, worstLight = double.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                Run(items, ground, false, out double one);
                Run(items, ground, true, out double light);
                worst = Math.Min(worst, one);
                worstLight = Math.Min(worstLight, light);
            }
            TestContext.Progress.WriteLine($"[TownBuilderTests] worst step {worst:F2} ms (Light {worstLight:F2} ms)");
            Assert.LessOrEqual(worst, StepBudgetMs);
            Assert.LessOrEqual(worstLight, StepBudgetMs);
        }

        // Every step of one chunk's town as TerrainGenerator takes them: the art, the solids, the colliders
        private void Run(List<TownItem> items, Func<double, double, float> ground, bool light, out double worst)
        {
            worst = 0;
            var clock = new Stopwatch();
            var art = new TownArt.ChunkBuild(Seed, items, OriginX, OriginZ, ground, light);
            while (!art.Done)
            {
                clock.Restart();
                art.Step();
                worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds);
            }

            var parent = new GameObject("TownChunk");
            _created.Add(parent);
            clock.Restart();
            TownBuilder.TownSolids solids = TownBuilder.BuildChunkSolids(parent.transform, items, OriginX, OriginZ, ground, null);
            worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds);
            if (solids.GroundMesh != null) _meshes.Add(solids.GroundMesh);
            if (solids.CarMesh != null) _meshes.Add(solids.CarMesh);
            while (!solids.Done)
            {
                clock.Restart();
                TownBuilder.AddPending(solids, 48);
                worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds);
            }
        }

        private static Vector3 Vec(Vec3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
