using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Lifts;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Slalom;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What the lift and slalom directors build, driven frame by frame in the editor on flat snow
    /// (their Awake and Update called by hand): tower pieces merged with their cables and their
    /// beacon lit by the director, solid masts and station legs (Rock on Obstacles) and nothing
    /// solid along the cables, a grind line along each cable's spans, chairs hung on the cables,
    /// and slalom poles in two colours with no collider.
    /// </summary>
    [TestFixture]
    public class LiftBuildTests
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made)
            {
                if (go == null) continue;
                foreach (MonoBehaviour behaviour in go.GetComponents<MonoBehaviour>())
                {
                    if (behaviour != null) Call(behaviour, "OnDestroy");
                }
                Object.DestroyImmediate(go);
            }
            _made.Clear();
        }

        private static void Call(object target, string method)
        {
            MethodInfo info = target.GetType().GetMethod(method, Any);
            info?.Invoke(target, null);
        }

        private static bool Flat(double x, double z, out double y)
        {
            y = 0;
            return true;
        }

        private static LiftLine AChairlift(int spans = 1)
        {
            for (int t = 0; t < 40; t++)
            {
                for (int g = LiftLayout.FirstSegment; g <= LiftLayout.LastSegment; g++)
                {
                    if (LiftLayout.TryGetChairlift(42, Settings, t, g, out LiftLine line) && line.KickerSpans.Count > 0 && line.Spans >= spans) return line;
                }
            }
            Assert.Fail("no chairlift with a kicker on seed 42");
            return null;
        }

        private GameObject Rider(Vector3 at)
        {
            var rider = new GameObject("Rider");
            rider.transform.position = at;
            _made.Add(rider);
            return rider;
        }

        // A lift director on flat snow, every piece of the line built
        private LiftDirector BuiltDirector(LiftLine line)
        {
            var go = new GameObject("LiftDirector");
            _made.Add(go);
            var director = go.AddComponent<LiftDirector>();
            Call(director, "Awake");
            director.SetWorld(42, Settings, Flat);
            director.SetPlayer(Rider(new Vector3((float)line.X - 20f, 0f, (float)line.TopZ + 40f)));

            var seats = new List<Vector3>();
            for (int i = 0; i < 4000; i++)
            {
                Call(director, "Update");
                if (director.TryGetBuiltLine(line, seats) && seats.Count == line.SupportZ.Count) break;
            }
            Assert.IsFalse((bool)typeof(LiftDirector).GetField("_failed", Any).GetValue(director), "the director kept going");
            Assert.IsTrue(director.TryGetBuiltLine(line, seats));
            Assert.AreEqual(line.SupportZ.Count, seats.Count, "every support seated");
            return director;
        }

        [Test]
        public void ATowerPiece_BuildsAsOneGroundDetail_WithItsBeaconMaterialSwapped()
        {
            LiftLine line = AChairlift();
            LiftDirector director = BuiltDirector(line);
            Transform root = director.RootOf(line);
            Assert.IsNotNull(root);

            GroundDetail[] pieces = root.GetComponentsInChildren<GroundDetail>(true);
            Assert.AreEqual(line.Spans, pieces.Length, "one piece a span: the tower below it (or the bottom station's cables) and both cables");
            int towers = 0;
            foreach (GroundDetail piece in pieces)
            {
                Renderer[] renderers = piece.GetComponentsInChildren<Renderer>(true);
                Assert.That(renderers.Length, Is.EqualTo(4).Or.EqualTo(1), "four draws for a tower, one for a station's cables");
                Assert.AreEqual(0, piece.GetComponentsInChildren<Collider>(true).Length, "nothing solid in the piece");
                Transform beacon = piece.transform.Find(LiftArt.BeaconPart);
                if (beacon == null) continue;
                towers++;
                Material material = beacon.GetComponent<Renderer>().sharedMaterial;
                Assert.AreEqual("LiftBeacon", material.name, "the director's beacon, lit at dusk");
            }
            Assert.AreEqual(line.SupportZ.Count - 2, towers);
        }

        [Test]
        public void ALineReachedPartWayDown_IsBuiltFromTheTowersInReach()
        {
            LiftLine line = AChairlift(12);
            double at = line.TopZ + 600;
            var go = new GameObject("LiftDirector");
            _made.Add(go);
            var director = go.AddComponent<LiftDirector>();
            Call(director, "Awake");

            // The rider crosses to the line 600 m below its top, whose snow is gone by then
            director.SetWorld(42, Settings, (double x, double z, out double y) =>
            {
                y = 0;
                return z >= at - 500;
            });
            director.SetPlayer(Rider(new Vector3((float)line.X - 20f, 0f, (float)at)));

            FieldInfo nextScan = typeof(LiftDirector).GetField("_nextScan", Any);
            var seats = new List<Vector3>();
            for (int i = 0; i < 4000; i++)
            {
                nextScan.SetValue(director, 0f);
                Call(director, "Update");
                if (director.TryGetBuiltLine(line, seats) && seats[seats.Count - 1].z >= (float)line.BottomZ - 0.5f) break;
            }
            Assert.IsFalse((bool)typeof(LiftDirector).GetField("_failed", Any).GetValue(director), "the director kept going");
            Assert.IsTrue(director.TryGetBuiltLine(line, seats), "the line is there");
            Assert.AreEqual((float)line.BottomZ, seats[seats.Count - 1].z, 0.5f, "down to its bottom station");
            Assert.GreaterOrEqual(seats[0].z, (float)at - 500f, "from a tower with snow under it");
            Assert.Less(seats[0].z, (float)at - 300f, "well behind the rider");

            Transform[] masts = director.RootOf(line).GetComponentsInChildren<Transform>(true).Where(t => t.name == "Mast").ToArray();
            Assert.AreEqual(seats.Count - 1, masts.Length, "a mast at every tower, the first one too");
            GrindSurface[] lines = director.RootOf(line).GetComponentsInChildren<GrindSurface>(true);
            Assert.AreEqual(2 * (seats.Count - 1), lines.Length, "a grind line a span on each cable");
        }

        [Test]
        public void ALongLine_IsTakenDownBehindTheRider_AndBuiltAgainForOneWhoComesBack()
        {
            LiftLine line = AChairlift(25);
            LiftDirector director = BuiltDirector(line);
            Transform rider = _made[_made.Count - 1].transform;
            FieldInfo nextScan = typeof(LiftDirector).GetField("_nextScan", Any);
            void Go(double z, int scans)
            {
                rider.position = new Vector3((float)line.X - 20f, 0f, (float)z);
                for (int i = 0; i < scans; i++)
                {
                    nextScan.SetValue(director, 0f);
                    Call(director, "Update");
                }
            }

            Go(line.BottomZ - 100, 60);
            Transform[] masts = director.RootOf(line).GetComponentsInChildren<Transform>(true).Where(t => t.name == "Mast").ToArray();
            Assert.Greater(masts.Length, 5, "what is near still stands");
            Assert.GreaterOrEqual(masts.Min(m => m.position.z), (float)line.BottomZ - 100f - 600.1f, "what is far behind is gone");
            Assert.IsTrue(masts.Any(m => m.position.z < (float)line.BottomZ - 500f), "but nothing nearer");

            Go(line.TopZ + 40, 200);
            masts = director.RootOf(line).GetComponentsInChildren<Transform>(true).Where(t => t.name == "Mast").ToArray();
            Assert.AreEqual(line.SupportZ.Count - 2, masts.Length, "and all of it is back at its top");
        }

        [Test]
        public void MastColliders_AreRockOnObstacles_AndTerminalsHaveSolidLegsAndHut()
        {
            LiftLine line = AChairlift();
            LiftDirector director = BuiltDirector(line);
            Transform root = director.RootOf(line);
            int obstacles = LayerMask.NameToLayer("Obstacles");

            Transform[] masts = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Mast").ToArray();
            Assert.AreEqual(line.SupportZ.Count - 2, masts.Length);
            foreach (Transform mast in masts)
            {
                Assert.AreEqual("Rock", mast.tag);
                Assert.AreEqual(obstacles, mast.gameObject.layer);
                var capsule = mast.GetComponent<CapsuleCollider>();
                Assert.IsNotNull(capsule);
                Assert.AreEqual(0.35f, capsule.radius, 1e-4f);
                Assert.Less(capsule.center.y + capsule.height * 0.5f, 14.76f, "the mast stops under the arm");
            }

            Transform[] solids = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "TerminalSolid").ToArray();
            Assert.AreEqual(2, solids.Length, "the top and bottom stations");
            foreach (Transform solid in solids)
            {
                Assert.AreEqual("Rock", solid.tag);
                Assert.AreEqual(obstacles, solid.gameObject.layer);
                BoxCollider hut = solid.GetComponents<BoxCollider>().Single();
                CapsuleCollider[] legs = solid.GetComponents<CapsuleCollider>();
                Assert.AreEqual(4, legs.Length, "the legs, each on its own");
                float legTop = 0f;
                foreach (CapsuleCollider leg in legs)
                {
                    Assert.AreEqual(1, leg.direction, "upright");
                    Assert.AreEqual(LiftArt.LegX(line.Kind), Mathf.Abs(leg.center.x), 1e-4f, "where it is drawn");
                    Assert.AreEqual(LiftArt.LegZ(line.Kind), Mathf.Abs(leg.center.z), 1e-4f);
                    Assert.That(leg.radius, Is.InRange(LiftArt.LegRadius, LiftArt.LegRadius + 0.05f), "as slim as it is drawn");
                    Assert.AreEqual(-LiftArt.LegSink, leg.center.y - leg.height * 0.5f, 1e-4f, "down into the snow");
                    legTop = Mathf.Max(legTop, leg.center.y + leg.height * 0.5f);
                }
                Assert.AreEqual(4, legs.Select(l => (l.center.x > 0f, l.center.z > 0f)).Distinct().Count(), "one at each corner");
                Assert.IsNotNull(solid.GetComponent<RidableTop>(), "coming down on either is no crash");

                // The roofs to ride: the hut's always, the housing's only for a rider over it
                foreach (string name in new[] { LiftDirector.HutRoofName, LiftDirector.HousingRoofName })
                {
                    var roof = solid.parent.Find(name).GetComponent<BoxCollider>();
                    Assert.AreEqual(LayerMask.NameToLayer("Ground"), roof.gameObject.layer, name);
                    Assert.AreEqual("Untagged", roof.tag, name);
                    Assert.AreEqual(0f, RoofDeck.Of(roof).Bounce, name);
                    Assert.AreEqual(name == LiftDirector.HutRoofName, roof.enabled, name + " for a rider on the snow");
                    Assert.Greater(roof.transform.up.z, 0.04f, name + " falls downhill, whichever way the station faces");
                    float under = name == LiftDirector.HutRoofName ? hut.center.y + hut.size.y * 0.5f : legTop;
                    Assert.Greater(roof.transform.localPosition.y - under, 0.25f, name + " is well clear of what it lies on");
                }
                Transform art = solid.parent.Find("Art");
                Assert.IsNotNull(art);
                Assert.AreEqual("LiftBeacon", art.Find(LiftArt.BeaconPart).GetComponent<Renderer>().sharedMaterial.name);
                Assert.AreEqual("LiftLamp", art.Find(LiftArt.LampPart).GetComponent<Renderer>().sharedMaterial.name);
            }
        }

        [Test]
        public void EachCable_IsAChainOfGrindLines()
        {
            LiftLine line = AChairlift();
            LiftDirector director = BuiltDirector(line);
            GrindSurface[] lines = director.RootOf(line).GetComponentsInChildren<GrindSurface>(true);
            Assume.That(lines.Length, Is.GreaterThan(0), "needs the grind lines' builder (GrindLineBuilder)");

            Assert.AreEqual(2 * line.Spans, lines.Length, "one line a span on each cable");
            foreach (GrindSurface surface in lines)
            {
                Assert.IsTrue(surface.IsLine);
                Assert.AreEqual(RailType.Cable, surface.Type);
            }
            int heads = lines.Count(s => !lines.Any(o => o.Next == s));
            Assert.AreEqual(2, heads, "two chains, one a cable");
            Assert.AreEqual(2, lines.Select(s => s.LineGroup).Distinct().Count());
        }

        [Test]
        public void Chairs_HangOnTheCables_NearTheRider()
        {
            LiftLine line = AChairlift();
            LiftDirector director = BuiltDirector(line);
            Call(director, "Update");
            Transform[] chairs = director.GetComponentsInChildren<Transform>(false).Where(t => t.name == "Chair").ToArray();
            Assert.Greater(chairs.Length, 2);
            foreach (Transform chair in chairs)
            {
                float x = chair.position.x;
                bool onACable = Mathf.Abs(x - (float)line.UpCableX) < 0.01f || Mathf.Abs(x - (float)line.DownCableX) < 0.01f;
                if (!onACable) continue;    // a neighbouring line's
                Assert.That(chair.position.z, Is.InRange((float)line.TopZ, (float)line.BottomZ));
                Assert.Less(chair.position.y, 14.76f);
                Assert.Greater(chair.position.y, 1.5f, "clear of the snow");
            }
        }

        [Test]
        public void HousingsAndCabins_AreThereToLandOn_OnlyForARiderOverThem()
        {
            LiftLine line = null;
            for (int t = 0; t < 40 && line == null; t++) LiftLayout.TryGetGondola(42, Settings, t, 0, out line);
            Assert.IsNotNull(line, "a gondola on seed 42");
            LiftDirector director = BuiltDirector(line);
            Transform rider = _made[_made.Count - 1].transform;

            Collider housing = director.RootOf(line).GetComponentsInChildren<Collider>(true).First(c => c.name == LiftDirector.HousingRoofName);
            Vector3 top = housing.transform.position;
            rider.position = top + Vector3.up * 2f;
            Call(director, "Update");
            Assert.IsTrue(housing.enabled, "coming down on it");
            rider.position = top + Vector3.down * 0.1f;
            Call(director, "Update");
            Assert.IsTrue(housing.enabled, "still there under a board sunk into it a little");
            rider.position = top + Vector3.down * 1f;
            Call(director, "Update");
            Assert.IsFalse(housing.enabled, "not for one who comes in along a cable");
            rider.position = top + Vector3.down * 0.1f;
            Call(director, "Update");
            Assert.IsFalse(housing.enabled, "nor does it come back round them");

            // Half way down the line, among the cabins: none is solid from the snow, the one under a rider is
            rider.position = new Vector3((float)line.X, 0f, (float)(line.TopZ + line.BottomZ) * 0.5f);
            Call(director, "Update");
            Collider[] cabins = director.GetComponentsInChildren<Collider>(true).Where(c => c.name == LiftDirector.CabinRoofName).ToArray();
            Assert.Greater(cabins.Length, 0);
            foreach (Collider roof in cabins)
            {
                Assert.IsFalse(roof.enabled, "a cabin overhead is drawn only");
                Assert.IsTrue(roof.GetComponent<Rigidbody>().isKinematic);
                Assert.AreEqual(0f, RoofDeck.Of(roof).Bounce);
                Assert.AreEqual(LiftArt.CabinRoof, roof.transform.localPosition.y, 1e-4f);
            }
            rider.position = cabins.First(c => c.gameObject.activeInHierarchy).transform.position + Vector3.up;
            Call(director, "Update");
            Call(director, "Update");
            Assert.IsTrue(cabins.OrderBy(c => (c.transform.position - rider.position).sqrMagnitude).First().enabled, "the one under the rider is");
            foreach (Collider roof in cabins.Where(c => c.enabled)) Assert.Less(roof.transform.position.y, rider.position.y, "and none over them");
        }

        [Test]
        public void SlalomPoles_HaveNoCollider_AndTwoColours()
        {
            SlalomCourse course = null;
            for (int t = 0; t < 40 && course == null; t++)
            {
                for (int g = SlalomLayout.FirstSegment; g <= SlalomLayout.LastSegment && course == null; g++)
                {
                    SlalomLayout.TryGetCourse(42, Settings, t, g, out course);
                }
            }
            Assert.IsNotNull(course);

            var go = new GameObject("SlalomDirector");
            _made.Add(go);
            var director = go.AddComponent<SlalomDirector>();
            Call(director, "Awake");
            director.SetWorld(42, Settings, Flat);
            director.SetPlayer(Rider(new Vector3((float)course.CentreX(course.StartZ), 0f, (float)course.StartZ - 50f)));
            for (int i = 0; i < 5 && director.ShownCourses == 0; i++) Call(director, "Update");
            Assert.Greater(director.ShownCourses, 0);

            Assert.IsTrue(director.TryGetPole(course, 0, out Vector3 foot));
            Assert.AreEqual((float)(course.GateX(0) - SlalomLayout.GateHalfWidth), foot.x, 1e-3f);
            Assert.AreEqual((float)course.GateZ(0), foot.z, 1e-3f);

            Transform set = director.transform.Cast<Transform>()
                .First(t => t.gameObject.activeSelf && (t.Find("Pole0").position - foot).sqrMagnitude < 1e-4f);
            Renderer red = set.Find("Pole0").GetComponentInChildren<Renderer>();
            Renderer blue = set.Find("Pole2").GetComponentInChildren<Renderer>();
            Assert.AreNotEqual(red.sharedMaterial.color, blue.sharedMaterial.color);
            for (int p = 0; p < 2 * SlalomCourse.Gates; p++)
            {
                Assert.AreEqual(0, set.Find("Pole" + p).GetComponentsInChildren<Collider>(true).Length, "a pole is never solid");
            }
            Collider[] posts = set.GetComponentsInChildren<Collider>(true);
            Assert.AreEqual(4, posts.Length, "the arches' four posts");
            foreach (Collider post in posts) Assert.AreEqual("Rock", post.tag);
        }
    }
}
