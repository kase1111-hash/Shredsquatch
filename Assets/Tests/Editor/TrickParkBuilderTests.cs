using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Player;
using Shredsquatch.Props;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The trick park's solids as TrickParkBuilder makes them, on a chunk of plain slope: what is ridden is
    /// untagged Ground, what is run into is a Rock on Obstacles judged by the speed into it (LodgeWall), the
    /// banks pull like snow (SignedDeck), every lip has its takeoff and the whole keeps to its budget.
    /// </summary>
    [TestFixture]
    public class TrickParkBuilderTests
    {
        private const int Seed = 42;
        private const double ChunkSize = 256;
        private const float Grade = (float)CourseMap.TrickParkGrade;

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made)
            {
                if (o != null) Object.DestroyImmediate(o);
            }
            _made.Clear();
        }

        private static double OriginZ(int row) => row * ChunkSize;

        private static Func<double, double, float> Ground(int row)
        {
            double oz = OriginZ(row);
            return (x, z) => (float)(-(z - oz) * Grade);
        }

        // column 0 is the middle of a lane, 1 the wedge between two with the field of stumps
        private static List<TrickParkItem> Items(int row, int column = 0)
        {
            var items = new List<TrickParkItem>();
            double half = ChunkSize * 0.5, x = column * ChunkSize;
            TrickParkLayout.ItemsInRect(Seed, new TerrainFeatureSettings(), x - half, OriginZ(row) - half, x + half, OriginZ(row) + half, items);
            return items;
        }

        // The first of the first park's four rows of chunks
        private static int Top => (int)Math.Floor(CourseMap.SectionStart(CourseSection.TrickPark, 0) / ChunkSize + 0.5);

        private GameObject Build(int row, out List<TrickParkItem> items, int column = 0)
        {
            items = Items(row, column);
            Assert.Greater(items.Count, 10, $"chunk ({column}, {row}) is in the park");
            var parent = new GameObject("ParkChunk");
            _made.Add(parent);
            TrickParkBuilder.ParkSolids solids = TrickParkBuilder.BuildChunkSolids(parent.transform, items, column * ChunkSize, OriginZ(row), Ground(row), null);
            _made.AddRange(solids.Meshes);
            int guard = 0;
            while (!solids.Done && guard++ < 1000) Assert.LessOrEqual(TrickParkBuilder.AddPending(solids, 7), 7);
            Assert.IsTrue(solids.Done);
            Assert.AreEqual(0, solids.Remaining);
            Physics.SyncTransforms();
            return parent;
        }

        private static Vector3 Local(int row, double x, double up, double z)
        {
            return new Vector3((float)x, Ground(row)(x, z) + (float)up, (float)(z - OriginZ(row)));
        }

        private static List<TrickParkItem> Of(List<TrickParkItem> items, TrickParkItemKind kind) => items.Where(i => i.Kind == kind).ToList();

        [Test]
        public void EveryChunk_KeepsToItsColliders_OnItsLayersAndTags([Values(0, 1, 2, 3)] int down, [Values(0, 1)] int column)
        {
            int row = Top + down;
            if (column == 1 && down == 3)
            {
                Assert.IsEmpty(Items(row, column), "down there the slope behind the fences is the forest's again");
                return;
            }
            GameObject parent = Build(row, out List<TrickParkItem> items, column);
            Collider[] all = parent.GetComponentsInChildren<Collider>(true);
            Assert.LessOrEqual(all.Length, 240);
            Assert.LessOrEqual(all.Length, TrickParkShapes.MeshColliders + items.Sum(i => TrickParkShapes.Colliders(i)), "as TrickParkShapes counts them");
            TestContext.WriteLine($"chunk ({column}, {row}): {all.Length} colliders");

            foreach (Collider c in all)
            {
                if (c.GetComponent<BonkBarrel>() != null)
                {
                    Assert.IsTrue(c.isTrigger, "a barrel stops nobody");
                }
                else if (c.isTrigger)
                {
                    Assert.IsNotNull(c.GetComponent<RampZone>(), c.name);
                    Assert.AreEqual(ParkFeatureBuilder.TriggerLayer, c.gameObject.layer, c.name);
                }
                else if (c.GetComponentInParent<BounceFence>() != null)
                {
                    Assert.AreEqual(StructureBuilder.ObstaclesLayer, c.gameObject.layer, c.name);
                    Assert.AreEqual("Untagged", c.tag, c.name + ": a rail's side bounces, a rock does not");
                }
                else if (c.gameObject.layer == StructureBuilder.ObstaclesLayer)
                {
                    Assert.AreEqual("Rock", c.tag, c.name);
                    if (c.name == TrickParkBuilder.StumpsName) Assert.IsNull(c.GetComponentInParent<LodgeWall>(), "a stump leads nobody along it");
                    else Assert.IsNotNull(c.GetComponentInParent<LodgeWall>(), c.name + ": judged by the speed into it");
                }
                else
                {
                    Assert.AreEqual(ParkFeatureBuilder.GroundLayer, c.gameObject.layer, c.name);
                    Assert.AreEqual("Untagged", c.tag, c.name);
                    Assert.IsNull(c.GetComponentInParent<LodgeWall>(), c.name);
                }
            }
        }

        [Test]
        public void Kickers_AreGround_WithATakeoffAtTheLip()
        {
            int row = Top + 1;
            GameObject parent = Build(row, out List<TrickParkItem> items);
            List<TrickParkItem> kickers = Of(items, TrickParkItemKind.Kicker);
            Assert.GreaterOrEqual(kickers.Count, 2);
            foreach (TrickParkItem item in kickers)
            {
                float yaw = (float)item.Yaw;
                Vector3 along = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Vector3 at = Local(row, item.X, 6, item.Z) - along * 0.2f;
                Assert.IsTrue(Physics.Raycast(at, Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore));
                Assert.AreEqual(TrickParkBuilder.KickersName, hit.collider.name);
                Assert.AreEqual(TrickParkShapes.LipOverSnow(item.Size), hit.point.y - Ground(row)(item.X, item.Z), 0.25, "its lip's height");
                Assert.AreEqual(TrickParkShapes.LipAngle(item.Size), Vector3.Angle(hit.normal, Vector3.up), 1f, "the lip's rise");

                RampZone zone = ZoneAt(parent, Local(row, item.X, TrickParkShapes.LipOverSnow(item.Size), item.Z));
                Assert.AreEqual(TrickParkBuilder.RampOf(item.Size), zone.Ramp);
                Assert.IsTrue(zone.Takeoff);
                Assert.IsFalse(zone.AutoLaunch, "never jumps for the rider");
                Assert.AreEqual(0f, Mathf.DeltaAngle(yaw, zone.transform.eulerAngles.y), 0.1f);
            }
        }

        private static RampZone ZoneAt(GameObject parent, Vector3 lip)
        {
            RampZone best = null;
            foreach (RampZone zone in parent.GetComponentsInChildren<RampZone>(true))
            {
                if (best == null || Vector3.Distance(zone.transform.position, lip) < Vector3.Distance(best.transform.position, lip)) best = zone;
            }
            Assert.IsNotNull(best);
            Assert.Less(Vector3.Distance(best.transform.position, lip), 0.6f, "a takeoff on the lip");
            return best;
        }

        [Test]
        public void Banks_PullLikeSnow_AndHaveTakeoffsAlongTheirTops()
        {
            int faces = 0;
            foreach (int row in new[] { Top + 1, Top + 2, Top + 3 })
            {
                GameObject parent = Build(row, out List<TrickParkItem> items);
                foreach (TrickParkItem item in items)
                {
                    if (item.Kind != TrickParkItemKind.Wallride && item.Kind != TrickParkItemKind.Spine) continue;
                    foreach (int side in item.Kind == TrickParkItemKind.Spine ? new[] { -1, 1 } : new[] { item.Side })
                    {
                        faces++;
                        double foot = item.Kind == TrickParkItemKind.Spine ? item.X - side * TrickParkLayout.BankWidth : item.X;
                        double x = foot + side * TrickParkLayout.BankWidth * 0.8, z = item.Z + item.Length * 0.6;
                        Assert.IsTrue(Physics.Raycast(Local(row, x, 8, z), Vector3.down, out RaycastHit hit, 16f, ~0, QueryTriggerInteraction.Ignore));
                        Assert.AreEqual(TrickParkBuilder.BanksName, hit.collider.name);
                        Assert.IsNotNull(hit.collider.GetComponentInParent<SignedDeck>(), "up it costs speed");
                        Assert.That(Vector3.Angle(hit.normal, Vector3.up), Is.InRange(33f, 44f));
                        Assert.Less(hit.normal.x * side, -0.4f, "it faces away from the way it rises");

                        double top = foot + side * TrickParkLayout.BankWidth;
                        int zones = parent.GetComponentsInChildren<RampZone>(true).Count(r => r.Takeoff && r.Ramp == JumpController.RampType.HalfpipeLip
                            && Mathf.Abs(r.transform.position.x - (float)top) < 0.1f
                            && Mathf.Abs(Mathf.DeltaAngle(r.transform.eulerAngles.y, side * 90f)) < 0.1f
                            && r.transform.position.z + OriginZ(row) > item.Z && r.transform.position.z + OriginZ(row) < item.Z + item.Length);
                        Assert.AreEqual(TrickParkShapes.BankZones(item), zones, "takeoffs along its top, over it");
                    }

                    if (item.Kind != TrickParkItemKind.Wallride) continue;
                    double behind = item.X + item.Side * (TrickParkLayout.BankWidth + 4), middle = item.Z + item.Length * 0.6;
                    Assert.IsTrue(Physics.Raycast(Local(row, behind, 1.2, middle), Vector3.left * item.Side, out RaycastHit wall, 8f, ~0, QueryTriggerInteraction.Ignore));
                    Assert.AreEqual(TrickParkBuilder.BacksName, wall.collider.name);
                    Assert.Less(Mathf.Abs(wall.normal.y), 0.05f, "upright");
                }
            }
            Assert.AreEqual(4, faces, "two wallrides and a spine's two sides");
        }

        [Test]
        public void TheFences_AreOneFlatFace_OnTheirLine()
        {
            int row = Top + 2;
            Build(row, out List<TrickParkItem> items);
            double start = CourseMap.SectionStart(CourseSection.TrickPark, 0);
            Assert.Greater(Of(items, TrickParkItemKind.Fence).Count, 30);
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 normal = Vector3.zero;
                // The fences are inside the middle chunk from v 480 on
                for (double z = start + 500; z < OriginZ(row) + 126; z += 1.3)
                {
                    double line = side * TrickParkLayout.FenceHalf(z - start);
                    foreach (double up in new[] { 0.5, 3.5 })
                    {
                        Assert.IsTrue(Physics.Raycast(Local(row, line - side * 5, up, z), Vector3.right * side, out RaycastHit hit, 8f,
                            1 << StructureBuilder.ObstaclesLayer, QueryTriggerInteraction.Ignore), $"a gap at v {z - start}");
                        Assert.AreEqual(5f, hit.distance, 0.05f, "on its line");
                        if (normal == Vector3.zero) normal = hit.normal;
                        Assert.Less(Vector3.Angle(normal, hit.normal), 0.1f, "no corner between two panels");
                        Assert.Less(hit.normal.z, -0.2f, "it leads on down the slope");
                    }
                }
            }
        }

        [Test]
        public void EveryPost_WearsABow()
        {
            GameObject parent = Build(Top, out List<TrickParkItem> items);
            var x = new double[2];
            var z = new double[2];
            int posts = 0;
            foreach (TrickParkItem item in items)
            {
                int n = TrickParkShapes.Pads(item, x, z);
                for (int i = 0; i < n; i++)
                {
                    posts++;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 from = Local(Top, x[i] + side * TrickParkShapes.PadHalf * 0.6, 1, z[i] - 8);
                        Assert.IsTrue(Physics.Raycast(from, Vector3.forward, out RaycastHit hit, 9f, ~0, QueryTriggerInteraction.Ignore), "a post to hit");
                        Assert.AreEqual(TrickParkBuilder.PadName, hit.collider.name);
                        Assert.Greater(hit.normal.x * side, 0.9f, "it turns a rider aside");
                    }
                }
            }
            Assert.AreEqual(8, posts, "the arch's two and three gates'");
            Assert.AreEqual(posts, parent.GetComponentsInChildren<LodgeWall>(true).Count(w => w.name == TrickParkBuilder.PadName));
        }

        [Test]
        public void BoxesAndRails_AreGrindSurfaces()
        {
            GameObject parent = Build(Top + 1, out List<TrickParkItem> items);
            GrindSurface[] surfaces = parent.GetComponentsInChildren<GrindSurface>(true);
            Assert.AreEqual(Of(items, TrickParkItemKind.Rail).Count, surfaces.Count(s => s.IsLine));
            Assert.AreEqual(Of(items, TrickParkItemKind.Box).Count, surfaces.Count(s => !s.IsLine));
            foreach (GrindSurface s in surfaces)
            {
                if (s.IsLine)
                {
                    Assert.AreEqual(RailType.PipeRail, s.Type);
                    Assert.AreEqual(TrickParkBuilder.RailCap, s.PointsCap);
                    Assert.IsTrue(s.DeckColliders.All(d => !d.enabled), "closed until somebody rides onto it");
                    continue;
                }

                // Its deck is where it says, and is ridden
                Vector3 on = s.transform.TransformPoint(new Vector3(0f, 4f, (s.DeckStartZ + s.DeckEndZ) * 0.5f));
                Assert.IsTrue(Physics.Raycast(on, Vector3.down, out RaycastHit hit, 8f, 1 << ParkFeatureBuilder.GroundLayer, QueryTriggerInteraction.Ignore));
                Assert.AreEqual(s.transform, hit.collider.transform.parent);
                Assert.That(4f - hit.distance, Is.InRange(0.3f, 1.4f), "a box's height");
            }
        }

        [Test]
        public void EveryStump_IsASolidOfItsHeight()
        {
            int row = Top + 1;
            GameObject parent = Build(row, out List<TrickParkItem> items, 1);
            List<TrickParkItem> stumps = Of(items, TrickParkItemKind.Stump);
            Assert.Greater(stumps.Count, 50);
            Assert.AreEqual(stumps.Count, parent.transform.Find(TrickParkBuilder.StumpsName).GetComponents<BoxCollider>().Length);
            foreach (TrickParkItem item in stumps)
            {
                var above = new Vector3((float)(item.X - ChunkSize), Ground(row)(item.X, item.Z) + 9f, (float)(item.Z - OriginZ(row)));
                Assert.IsTrue(Physics.Raycast(above, Vector3.down, out RaycastHit hit, 12f, 1 << StructureBuilder.ObstaclesLayer, QueryTriggerInteraction.Ignore));
                Assert.AreEqual(9f - (float)item.Height, hit.distance, 0.01f);
            }
        }

        [Test]
        public void TheSnowCat_IsRiddenOverItsTop_AndHasSides()
        {
            int row = Top + 1;
            GameObject parent = Build(row, out List<TrickParkItem> items, 1);
            // Its lane is the left one of the two the wedge lies between
            TrickParkItem cat = Of(items, TrickParkItemKind.SnowCat).Single();
            GrindSurface surface = parent.GetComponentsInChildren<GrindSurface>(true).Single(s => s.name == TrickParkBuilder.CatName);
            Assert.AreEqual("Snow Cat", surface.DisplayName);
            float middle = (surface.DeckStartZ + surface.DeckEndZ) * 0.5f;
            Vector3 on = surface.transform.TransformPoint(new Vector3(0f, 5f, middle));
            Assert.IsTrue(Physics.Raycast(on, Vector3.down, out RaycastHit hit, 9f, 1 << ParkFeatureBuilder.GroundLayer, QueryTriggerInteraction.Ignore));
            Assert.That(5f - hit.distance, Is.InRange(1.4f, 1.8f));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 beside = surface.transform.TransformPoint(new Vector3(side * 6f, 0.7f, middle));
                Assert.IsTrue(Physics.Raycast(beside, surface.transform.right * -side, out hit, 8f, ~0, QueryTriggerInteraction.Ignore));
                Assert.AreEqual(TrickParkBuilder.CatSideName, hit.collider.name);
            }
            Assert.Greater(cat.Length, 12);
        }

        [Test]
        public void TheHalfPipesLips_HaveTheirZones()
        {
            GameObject parent = Build(Top + 1, out List<TrickParkItem> items);
            List<TrickParkItem> lips = Of(items, TrickParkItemKind.PipeLip);
            Assert.Greater(lips.Count, 6);
            RampZone[] zones = parent.GetComponentsInChildren<RampZone>(true).Where(z => z.name == TrickParkBuilder.PipeZoneName).ToArray();
            Assert.AreEqual(lips.Count, zones.Length);
            foreach (RampZone zone in zones)
            {
                Assert.AreEqual(JumpController.RampType.HalfpipeLip, zone.Ramp);
                Assert.IsFalse(zone.AutoLaunch);
                Assert.IsTrue(zone.GetComponent<BoxCollider>().isTrigger);
            }
        }
    }
}
