using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Props;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The light show on real chunks: one material and few draws, houses and trunks solid and nothing on the
    /// drive, hedges that burst under the rider or a snowball without a wreck, and lamps that glow, change
    /// with the run's clock and are seen from far up the hill. A generator that builds only the chunks it is asked for;
    /// every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class LightShowTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;
        private const int IdleFrames = 260;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private RenderTexture _picture;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);
            CourseOrigin.Reset();
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _manager = Make("GameManager").AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
            CourseOrigin.Reset();
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            if (_picture != null) Object.DestroyImmediate(_picture);
            _picture = null;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            ControlScheme.SetTouch(false);
            base.TearDown();
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        [UnityTest]
        public IEnumerator TheShowsLamps_FallOnTheRider_AtNightInTheShow_AndNowhereElse()
        {
            yield return null;
            var lamps = new FestiveLamps();
            Transform home = Make("Home").transform;
            var rider = new Vector3(3f, 2f, 40f);

            lamps.Step(home, rider, Start - 50, 1f);
            Assert.AreEqual(0, home.childCount, "not even made before the first show");

            lamps.Step(home, rider, Start + 300, 1f);
            Light[] lights = home.GetComponentsInChildren<Light>();
            Assert.AreEqual(2, lights.Length);
            foreach (Light light in lights)
            {
                Assert.IsTrue(light.enabled);
                Assert.Greater(light.intensity, 1f);
                Assert.Less(Vector3.Distance(light.transform.position, rider), light.range * 0.5f, "it goes with the rider");
                Assert.AreEqual(0, light.cullingMask & LayerMask.GetMask("Ground"), "the snow keeps the few lights it has room for");
                Assert.AreNotEqual(0, light.cullingMask & LayerMask.GetMask("Player"));
            }

            lamps.Step(home, rider, Start + 300, 0f);
            Assert.IsFalse(lights[0].enabled || lights[1].enabled, "by day");
            lamps.Step(home, rider, Start + 310, 1f);
            Assert.IsTrue(lights[0].enabled && lights[1].enabled);
            lamps.Step(home, rider, CourseMap.SectionEnd(CourseSection.LightShow, 0) + 5, 1f);
            Assert.IsFalse(lights[0].enabled || lights[1].enabled, "below the show");
            Assert.AreEqual(2, home.GetComponentsInChildren<Light>().Length, "the same two, not new ones");
        }

        private static double Start => CourseMap.SectionStart(CourseSection.LightShow, 0);

        private static List<LightShowItem> ItemsOf(LightShowKind kind)
        {
            var items = new List<LightShowItem>();
            LightShowLayout.ItemsInRect(Seed, -128, Start, 128, Start + CourseMap.LightShowLength, TerrainGenerator.LightTreeLine, items);
            items.RemoveAll(i => i.Kind != kind);
            return items;
        }

        private static int RowOf(double z) => (int)System.Math.Floor(z / ChunkSize + 0.5);

        // The generator with a column of chunks built and their light show finished. No rider: it does not wait for one
        private IEnumerator Build(int firstZ, int lastZ)
        {
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            yield return null;

            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", Hidden, null, new[] { typeof(Vector2Int) }, null);
            MethodInfo carryOn = typeof(TerrainGenerator).GetMethod("Sections_Continue", Hidden);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            Assert.IsNotNull(carryOn, "TerrainGenerator.Sections_Continue");
            for (int cz = firstZ; cz <= lastZ; cz++) generate.Invoke(_terrain, new object[] { new Vector2Int(0, cz) });
            for (int i = 0; i < IdleFrames; i++) carryOn.Invoke(_terrain, null);
            yield return null;
            Physics.SyncTransforms();
        }

        private static TerrainChunk ChunkAt(int cz)
        {
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None))
            {
                if (chunk.ChunkCoord == new Vector2Int(0, cz)) return chunk;
            }
            Assert.Fail($"no chunk (0, {cz})");
            return null;
        }

        private float SnowAt(double x, double z)
        {
            Assert.IsTrue(_terrain.TryGetSurfaceHeight((float)x, (float)z, out float height), $"no snow at ({x:F1}, {z:F1})");
            return height;
        }

        [UnityTest]
        public IEnumerator TheShow_StandsInItsChunks_OneMaterialAndFewDraws_AndIsLetGo()
        {
            LightShowItem shop = ItemsOf(LightShowKind.Workshop)[0], tree = ItemsOf(LightShowKind.GiantTree)[0];
            int first = RowOf(Start), last = RowOf(Start + CourseMap.LightShowLength);
            yield return Build(first, last);

            Material material = null;
            for (int cz = first; cz <= last; cz++)
            {
                int draws = 0;
                foreach (Transform child in ChunkAt(cz).transform)
                {
                    if (!child.name.StartsWith("LightShow")) continue;
                    foreach (MeshRenderer renderer in child.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        draws++;
                        if (material == null) material = renderer.sharedMaterial;
                        Assert.AreSame(material, renderer.sharedMaterial, renderer.name);
                    }
                }
                Assert.That(draws, Is.LessThanOrEqualTo(20), "draws in row " + cz);
            }
            Assert.IsNotNull(material);
            Assert.IsTrue(LightShowBodies.HasMaterial);

            // What the layout calls solid is, and hitting it is a crash; the house is a wall one may slide along
            var solids = new List<LightShowSolid>();
            LightShowLayout.SolidsInRect(Seed, -128, Start, 128, Start + CourseMap.LightShowLength, TerrainGenerator.LightTreeLine, solids);
            Assert.Greater(solids.Count, 10);
            foreach (LightShowSolid solid in solids)
            {
                var from = new Vector3((float)solid.X, SnowAt(solid.X, solid.Z) + solid.High + 20f, (float)solid.Z);
                Assert.IsTrue(Physics.Raycast(from, Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore));
                Assert.IsTrue(hit.collider.CompareTag("Rock"), $"nothing solid at ({solid.X:F1}, {solid.Z:F1}) but {hit.collider.name}");
                Assert.AreEqual(!solid.Round, hit.collider.GetComponentInParent<LodgeWall>() != null);
            }

            // The drive is free of it all from end to end
            for (double z = Start + 4; z < Start + LightShowLayout.LastV; z += 5)
            {
                double x = LightShowLayout.DriveX(Seed, 0, z);
                foreach (double off in new[] { -5.0, 0.0, 5.0 })
                {
                    var from = new Vector3((float)(x + off), SnowAt(x + off, z) + 3f, (float)z);
                    Assert.IsTrue(Physics.SphereCast(from, 0.4f, Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Collide));
                    Assert.IsNull(hit.collider.GetComponentInParent<LightShowHedge>(), $"a hedge on the drive at v {z - Start:F0}");
                    Assert.IsFalse(hit.collider.CompareTag("Rock"), $"{hit.collider.name} on the drive at v {z - Start:F0}");
                }
            }

            // The two big ones share their meshes, and the workshop's cogs turn while it is seen
            Transform house = ChunkAt(RowOf(shop.Z)).transform.Find("LightShowWorkshop/Workshop");
            Transform fir = ChunkAt(RowOf(tree.Z)).transform.Find("LightShowGiantTree/GiantTree");
            Assert.IsNotNull(house);
            Assert.IsNotNull(fir);
            Mesh houseMesh = house.GetComponent<MeshFilter>().sharedMesh, firMesh = fir.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreSame(LightShowBodies.Shared(LightShowKind.Workshop, TerrainGenerator.LightTreeLine), houseMesh);
            Assert.IsNotNull(house.GetComponent<LightShowMill>());
            Camera eye = Make("Camera").AddComponent<Camera>();
            eye.enabled = false;    // Watch has it draw
            _picture = new RenderTexture(128, 72, 24);
            eye.targetTexture = _picture;
            eye.farClipPlane = 1000f;
            eye.transform.position = house.position + house.rotation * new Vector3(0f, 6f, 40f);
            eye.transform.LookAt(house.position + Vector3.up * 5f);
            yield return Watch(eye, 3);
            Assert.IsTrue(house.GetComponent<Renderer>().isVisible, "the workshop is on the picture");
            Quaternion before = house.Find("Cog").localRotation;
            yield return Watch(eye, 20);
            Assert.Greater(Quaternion.Angle(before, house.Find("Cog").localRotation), 3f, "the cog turns");

            // Gone with the last chunk, meshes and all; the glow has no lamps left
            MethodInfo unload = typeof(TerrainGenerator).GetMethod("UnloadChunk", Hidden);
            for (int cz = first; cz <= last; cz++) unload.Invoke(_terrain, new object[] { new Vector2Int(0, cz) });
            yield return null;
            yield return null;
            Assert.IsTrue(houseMesh == null, "the workshop's mesh outlived the show");
            Assert.IsTrue(firMesh == null, "the tree's mesh outlived the show");
            Assert.AreEqual(0, LightShowGlowSource.All.Count);
        }

        // Frames that are really drawn. In batch mode no camera draws by itself, and what nobody draws is not visible
        private static IEnumerator Watch(Camera eye, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                eye.Render();
                yield return null;
            }
        }

        private SnowboardPhysics Rider(Vector3 feet, Vector3 heading, out CrashHandler crash)
        {
            GameObject rider = Make("Rider");
            rider.tag = "Player";
            rider.SetActive(false);
            CharacterController controller = rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            rider.AddComponent<PlayerInput>();
            var physics = rider.AddComponent<SnowboardPhysics>();
            rider.AddComponent<JumpController>();
            crash = rider.AddComponent<CrashHandler>();
            rider.AddComponent<PlayerController>();
            rider.transform.SetPositionAndRotation(feet + Vector3.up * 0.1f, Quaternion.LookRotation(heading));
            rider.SetActive(true);
            physics.SetTerrain(_terrain);
            return physics;
        }

        [UnityTest]
        public IEnumerator AHedge_BurstsUnderTheRider_WhoRidesOn()
        {
            LightShowItem item = ItemsOf(LightShowKind.Snowman).Count > 0 ? ItemsOf(LightShowKind.Snowman)[0] : ItemsOf(LightShowKind.Reindeer)[0];
            int row = RowOf(item.Z);
            yield return Build(row - 1, row);

            LightShowHedge hedge = null;
            foreach (LightShowHedge h in Object.FindObjectsByType<LightShowHedge>(FindObjectsSortMode.None))
            {
                if (Mathf.Abs(h.transform.position.x - (float)item.X) < 0.1f && Mathf.Abs(h.transform.position.z - (float)item.Z) < 0.1f) hedge = h;
            }
            Assert.IsNotNull(hedge, "the hedge stands where the layout has it");
            Mesh mesh = hedge.GetComponentInChildren<MeshFilter>().sharedMesh;
            int lit = LightShowGlowSource.All.Count;

            const float back = 14f;
            double fromZ = item.Z - back;
            SnowboardPhysics physics = Rider(new Vector3((float)item.X, SnowAt(item.X, fromZ), (float)fromZ), Vector3.forward, out CrashHandler crash);
            yield return null;
            _manager.StartRun(GameMode.Standard);
            physics.SetSpeedAfterRecovery(60f);
            for (int i = 0; i < 120 && physics.transform.position.z < (float)item.Z + 8f; i++)
            {
                yield return null;
                Assert.IsFalse(crash.IsDown, "a hedge is soft");
            }
            Assert.IsTrue(hedge.IsGone, "it burst");
            Assert.Greater(physics.transform.position.z, (float)item.Z + 4f, "and the rider is through");
            Assert.Greater(physics.Velocity.magnitude * 3.6f, 35f, "at speed");
            yield return null;
            Assert.IsNull(hedge.GetComponentInChildren<MeshRenderer>(), "nothing of it is left standing");
            Assert.IsTrue(mesh == null, "its mesh is let go at once");
            Assert.AreEqual(lit - 1, LightShowGlowSource.All.Count, "its lights are out");
        }

        [UnityTest]
        public IEnumerator ASnowball_BurstsAHedge_Once()
        {
            LightShowItem item = ItemsOf(LightShowKind.Reindeer)[0];
            yield return Build(RowOf(item.Z), RowOf(item.Z));
            LightShowHedge hedge = Object.FindAnyObjectByType<LightShowHedge>();
            Assert.IsNotNull(hedge);
            var shot = new ShotInfo(AmmoKind.Snowball, hedge.transform.position, Vector3.back, Vector3.forward, 30f, Color.white, hedge.transform.position + Vector3.back * 10f);

            Assert.IsFalse(((IShotTarget)hedge).OnShot(shot), "not before the run");
            Assert.IsFalse(hedge.IsGone);
            _manager.StartRun(GameMode.Standard);
            yield return null;
            Assert.IsTrue(((IShotTarget)hedge).OnShot(shot));
            Assert.IsTrue(hedge.IsGone);
            Assert.IsFalse(((IShotTarget)hedge).OnShot(shot), "only once");
        }

        // What fills the sides is of the same kind: soft things burst one by one, and what is only light is in the chunk's one mesh
        [UnityTest]
        public IEnumerator AGingerbreadHouse_BurstsLikeAHedge_AndTheBigWheelStandsFast()
        {
            LightShowItem house = ItemsOf(LightShowKind.GingerHouse)[0], wheel = ItemsOf(LightShowKind.BigWheel)[0];
            yield return Build(Mathf.Min(RowOf(house.Z), RowOf(wheel.Z)), Mathf.Max(RowOf(house.Z), RowOf(wheel.Z)));
            LightShowHedge soft = null;
            foreach (LightShowHedge h in Object.FindObjectsByType<LightShowHedge>(FindObjectsSortMode.None))
            {
                if (Mathf.Abs(h.transform.position.x - (float)house.X) < 0.1f && Mathf.Abs(h.transform.position.z - (float)house.Z) < 0.1f) soft = h;
            }
            Assert.IsNotNull(soft, "the house stands where the layout has it");
            _manager.StartRun(GameMode.Standard);
            yield return null;
            var shot = new ShotInfo(AmmoKind.Snowball, soft.transform.position, Vector3.back, Vector3.forward, 30f, Color.white, soft.transform.position + Vector3.back * 10f);
            Assert.IsTrue(((IShotTarget)soft).OnShot(shot));
            Assert.IsTrue(soft.IsGone);

            var from = new Vector3((float)wheel.X, SnowAt(wheel.X, wheel.Z) + 30f, (float)wheel.Z);
            Assert.IsTrue(Physics.Raycast(from, Vector3.down, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore));
            Assert.IsTrue(hit.collider.CompareTag("Rock"), "the wheel's stand is solid");
        }

        [UnityTest]
        public IEnumerator TheLamps_GlowNearBy_TheTreeFromAfar_AndNothingOutsideTheShow()
        {
            int row = RowOf(Start + 100);
            yield return Build(row, row);
            LightShowLamps lamps = Make("GameModes").AddComponent<LightShowLamps>();
            lamps.SetTerrain(_terrain);
            GameObject lens = Make("Camera");
            lens.tag = "MainCamera";
            lens.AddComponent<Camera>();
            double z = Start + 60;
            float x = (float)LightShowLayout.DriveX(Seed, 0, z);
            lens.transform.position = new Vector3(x, SnowAt(x, z) + 2.5f, (float)z);
            lens.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -0.16f, 1f));
            yield return null;
            yield return null;
            Assert.IsTrue(lamps.Renderer != null && lamps.Renderer.enabled);
            Assert.That(lamps.Count, Is.InRange(20, TerrainGenerator.LightTreeLine ? LightShowGlow.LightLamps : LightShowGlow.Lamps));
            Assert.Greater(lamps.TreeCount, 0, "the giant tree is steered by from up here");

            // The picture of the lights changes with the clock, and not without it
            byte[] at = LightShowBodies.Lights.GetRawTextureData();
            for (int i = 0; i < 60; i++) yield return null;
            byte[] then = LightShowBodies.Lights.GetRawTextureData();
            CollectionAssert.AreNotEqual(at, then, "nothing blinks");
            Time.timeScale = 0f;
            yield return null;
            yield return null;
            then = LightShowBodies.Lights.GetRawTextureData();
            yield return new WaitForSecondsRealtime(0.3f);
            CollectionAssert.AreEqual(then, LightShowBodies.Lights.GetRawTextureData(), "a paused game's lights stand still");
            Time.timeScale = 1f;

            // Far from any show there is nothing to draw
            lens.transform.position = new Vector3(0f, 0f, 1000f);
            yield return new WaitForSecondsRealtime(0.7f);
            yield return null;
            Assert.AreEqual(0, lamps.TreeCount);
            Assert.AreEqual(0, lamps.Count);
        }
    }
}
