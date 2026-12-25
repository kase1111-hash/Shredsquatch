using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The ice river's two floors on real chunks, with a deck of the test's own where the layout has the ice: what RideLevels says
    /// is underfoot is what is there, a fallen rider gets up on their own floor, marks lie on it, and the Sasquatch
    /// comes down the rider's way.
    /// </summary>
    [TestFixture]
    public class RideLevelsTests
    {
        private const int Seed = 42;
        private const float Frame = 1f / 60f;
        private const float From = 420f, To = 900f;       // the stretch of the river that has the deck (m into the section)
        private const int GroundLayer = 8;

        private readonly List<Object> _made = new List<Object>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private GameObject _rider;
        private TerrainGenerator _terrain;

        private static double Start => IceRiverLayout.Start(0);

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            CourseOrigin.Reset();
            _manager = Make("GameManager").AddComponent<GameManager>();
            yield return null;

            _rider = Make("Player");
            _rider.tag = "Player";
            _rider.layer = 9;
            _rider.AddComponent<CharacterController>();
            _rider.AddComponent<PlayerInput>();
            _rider.AddComponent<SnowboardPhysics>().GroundMask = 1 << GroundLayer;
            _rider.AddComponent<PlayerController>();
            yield return null;

            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            SetField(_terrain, "_loadDistance", 400f);
            SetField(_terrain, "_unloadDistance", 700f);
            _terrain.SetPlayerReference(_rider.transform);
            _rider.GetComponent<SnowboardPhysics>().SetTerrain(_terrain);
            yield return null;
            _manager.SetPlayerReference(_rider.transform);
            _manager.StartRun(GameMode.Storm);     // nothing hunts, and no storm is in the scene
            yield return null;
            Hold(X(0f, 660f), 0f, 660f);
            _terrain.GenerateInitialChunks();
            // Made without the scene's prefab, whose layer this is
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None)) chunk.gameObject.layer = GroundLayer;
            BuildDeck();
            yield return null;
            Physics.SyncTransforms();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.Destroy(_made[i]);
            }
            _made.Clear();
            CourseOrigin.Reset();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheFloorItNames_IsTheOneThatIsThere()
        {
            int over = 0, holes = 0;
            for (float v = 470f; v < 860f; v += 7f)
            {
                foreach (float u in new[] { -24f, -13f, 0f, 11f, 24f })
                {
                    float x = X(u, v), z = Z(v);
                    Assert.IsTrue(_terrain.TryGetGroundHeight(x, z, out float bed));
                    Assert.IsTrue(RideLevels.TryFloor(_terrain, x, bed + 0.1f, z, out float floor));
                    Assert.AreEqual(bed, floor, 0.01f, "under the ice the bed");
                    Assert.AreEqual(RiverLevel.Under, RideLevels.At(_terrain, x, bed + 0.1f, z));

                    Assert.IsTrue(RideLevels.TryOpen(_terrain, x, z, out float ice));
                    Assert.IsTrue(RideLevels.TryFloor(_terrain, x, ice + 0.1f, z, out floor));
                    if (IceRiverLayout.HoleAt(Seed, 0, 0, u, v) >= 0)
                    {
                        holes++;
                        Assert.AreEqual(bed, floor, 0.01f, "nothing to stand on in a hole");
                        continue;
                    }
                    over++;
                    Assert.AreEqual(ice, floor, 0.01f);
                    Assert.IsTrue(Physics.Raycast(new Vector3(x, ice + 2f, z), Vector3.down, out RaycastHit hit, 6f, 1 << GroundLayer, QueryTriggerInteraction.Ignore), $"{u} {v}");
                    Assert.AreEqual(hit.point.y, floor, 0.3f, "the ice as it is built");
                }
            }
            Assert.Greater(over, 200);
            Assert.Greater(holes, 0);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ARiderIsStoodUp_OnTheirOwnFloor([Values(true, false)] bool top)
        {
            const float v = 700f;
            Hold(X(3f, v), top ? 12f : 0f, v);
            var controller = _rider.GetComponent<PlayerController>();
            RideLevels.Follow(_rider.transform.position);
            Assert.AreEqual(top ? RiverLevel.Top : RiverLevel.Under, RideLevels.RiderLevel);

            Vector3 at = _rider.transform.position;
            Assert.IsTrue(controller.TryFindOpenSnow(at, out Vector3 feet));
            Assert.AreEqual(at.y - feet.y + (feet.z - at.z) * -0.4f, 0f, 3f, "not twelve metres away");
            Assert.AreEqual(top ? RiverLevel.Top : RiverLevel.Under, RideLevels.At(_terrain, feet.x, feet.y, feet.z));
            Assert.IsFalse(top && RiverFloors.OverHole(Seed, _terrain.Features, feet.x, CourseOrigin.CourseZ(feet.z)));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Marks_LieOnTheFloorOfWhoeverMakesThem()
        {
            var tracks = Make("Tracks").AddComponent<SnowTrackSystem>();
            tracks.SetTerrain(_terrain);
            yield return null;
            float x = X(-2f, 640f), z = Z(640f);
            Assert.IsTrue(tracks.TryGetSurface(RiverLevel.Under, x, z, out float bed, out _));
            Assert.IsTrue(tracks.TryGetSurface(RiverLevel.Top, x, z, out float ice, out Vector3 up));
            Assert.AreEqual((float)IceRiverLayout.Depth, ice - bed, 0.3f);
            Assert.Greater(up.y, 0.85f);
            Assert.IsTrue(tracks.IsIceAt(new Vector3(x, ice, z)), "bare ice, to be scratched");
            Assert.IsFalse(tracks.IsIceAt(new Vector3(x, bed, z)), "and snow under it");

            int stroke = tracks.OpenStroke();
            var look = new TrackLook(TrackKind.Groove, 0.3f, 0.6f, 0f, 60f);
            for (float on = 0f; on < 12f; on += 0.25f)
            {
                Assert.IsTrue(RideLevels.TryOpen(_terrain, x, z + on, out ice));
                tracks.Mark(stroke, new Vector3(x, ice, z + on), 0f, look, true);
            }
            tracks.CloseStroke(stroke);
            Assert.Greater(tracks.SegmentCount, 3);
        }

        [UnityTest]
        public IEnumerator TheSasquatch_ComesDownTheRidersWay([Values(true, false)] bool riderOnTop, [Values(true, false)] bool sameLevel)
        {
            _manager.StartRun(GameMode.Standard);
            yield return null;
            Hold(X(2f, 760f), riderOnTop ? 12f : 0f, 760f);
            var beast = Make("Sasquatch").AddComponent<SasquatchAI>();
            beast.SetPlayerReference(_rider.transform);
            yield return null;
            yield return null;
            yield return null;
            Assert.IsTrue(beast.IsActive, "it appears past its spawn distance");

            bool caught = false;
            beast.OnCatchPlayer += () => caught = true;
            const float from = 660f;
            float bed = _terrain.GroundHeightAt(X(0f, from), Z(from));
            beast.transform.position = new Vector3(X(0f, from), bed + (riderOnTop == sameLevel ? 12f : 0f), Z(from));

            RiverLevel last = RideLevels.At(_terrain, beast.transform.position.x, beast.transform.position.y, beast.transform.position.z);
            for (int i = 0; i < 60 * 30 && !caught; i++)
            {
                yield return null;
                Vector3 at = beast.transform.position;
                RiverLevel now = RideLevels.At(_terrain, at.x, at.y, at.z);
                if (now != last)
                {
                    Assert.IsFalse(sameLevel, "it has no need to change over");
                    Assert.IsTrue(RiverFloors.OverHole(Seed, _terrain.Features, at.x, CourseOrigin.CourseZ(at.z)), "through a hole, and nowhere else");
                }
                last = now;
            }
            Assert.IsTrue(caught, "caught on the rider's own floor, whichever it is");
        }

        #region The river and its deck

        private static float X(float u, float v) => IceRiverLayout.CentreX(Seed, 0, 0, v) + u;

        private static float Z(float v) => CourseOrigin.WorldZ(Start + v);

        /// <summary>The rider stays where it is put: over metres over the bed, no controller to ignore the move and no physics to ride off.</summary>
        private void Hold(float x, float over, float v)
        {
            _rider.GetComponent<CharacterController>().enabled = false;
            _rider.GetComponent<SnowboardPhysics>().enabled = false;
            _rider.GetComponent<PlayerController>().enabled = false;
            _rider.transform.SetPositionAndRotation(new Vector3(x, _terrain.GroundHeightAt(x, Z(v)) + over + 0.05f, Z(v)), Quaternion.identity);
        }

        // The ice in cells of the snow's grid, its holes left out, from the layout alone
        private void BuildDeck()
        {
            const int cell = IceRiverLayout.Cell, half = (int)IceRiverLayout.SheetHalf;
            var points = new List<Vector3>();
            var faces = new List<int>();
            for (float v = From; v < To; v += cell)
            {
                for (int u = -half; u < half; u += cell)
                {
                    if (!IceRiverLayout.OnSheet(Seed, 0, 0, u + 2f, v + 2f)) continue;
                    int first = points.Count;
                    points.Add(Corner(u, v));
                    points.Add(Corner(u, v + cell));
                    points.Add(Corner(u + cell, v + cell));
                    points.Add(Corner(u + cell, v));
                    faces.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                }
            }
            var mesh = new Mesh { name = "Deck" };
            mesh.SetVertices(points);
            mesh.SetTriangles(faces, 0);
            _made.Add(mesh);
            GameObject deck = Make("Deck");
            deck.layer = GroundLayer;
            deck.AddComponent<SignedDeck>();
            deck.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        // Level with the banks beside it
        private Vector3 Corner(float u, float v)
        {
            float y = _terrain.GroundHeightAt(X(0f, v), Z(v)) + (float)IceRiverLayout.Depth;
            return new Vector3(X(u, v), y, Z(v));
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name + " was renamed: update this test");
            field.SetValue(target, value);
        }

        #endregion
    }
}
