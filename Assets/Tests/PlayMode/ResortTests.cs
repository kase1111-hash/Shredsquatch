using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Tricks;
using Shredsquatch.UI;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The mountain resort on real chunks with a rider built in code: it is drawn and solid a while after the rider comes near; the
    /// breezeways are ridden through, with a roof over the camera and nobody indoors; a hot spring takes speed and gives the board
    /// back; the little signs put a fast rider down, bump a slow one, and lie flat after a snowball. Every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class ResortTests
    {
        private const int Seed = 42;
        private static readonly string[] Kept = { "PlayerProgress", "Achievements", "LocalLeaderboard", "RunTape" };

        private readonly List<Object> _made = new List<Object>();
        private readonly string[] _saved = new string[Kept.Length];
        private float _savedCaptureDeltaTime;
        private bool _savedThirdPerson;
        private int _falls;

        private GameManager _manager;
        private TerrainGenerator _terrain;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private PlayerController _player;
        private CourseOriginShifter _shifter;
        private HotSpringWatcher _water;
        private FoldingSigns _signs;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            CourseOrigin.Reset();
            for (int i = 0; i < Kept.Length; i++)
            {
                _saved[i] = PlayerPrefs.HasKey(Kept[i]) ? PlayerPrefs.GetString(Kept[i]) : null;
                PlayerPrefs.DeleteKey(Kept[i]);
            }
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _savedThirdPerson = GameSettings.ThirdPerson;
            GameSettings.ThirdPerson = false;
            _falls = 0;

            _manager = Make("GameManager").AddComponent<GameManager>();
            yield return null;
            _rider = Make("Player");
            _rider.tag = "Player";
            _rider.transform.position = new Vector3(0f, 0f, 40f);

            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            SetField(_terrain, "_loadDistance", 300f);
            SetField(_terrain, "_unloadDistance", 700f);
            _terrain.SetSeed(Seed);
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(0f, 40f, out float ground), "the start is on loaded snow");
            _rider.transform.position = new Vector3(0f, ground + 0.05f, 40f);

            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _player = _rider.AddComponent<PlayerController>();
            _physics.SetTerrain(_terrain);
            _water = _rider.AddComponent<HotSpringWatcher>();
            _water.SetTerrain(_terrain);
            _signs = Make("GameModes").AddComponent<FoldingSigns>();
            _signs.SetPlayer(_rider);
            _signs.SetTerrain(_terrain);
            _manager.SetPlayerReference(_rider.transform);
            _crash.OnRagdollStart += () => _falls++;

            var holder = new GameObject("CameraHolder");
            holder.transform.SetParent(_rider.transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var eye = new GameObject("MainCamera") { tag = "MainCamera" };
            eye.transform.SetParent(holder.transform, false);
            eye.AddComponent<Camera>();
            holder.AddComponent<FirstPersonCamera>();

            _shifter = Make("CourseOriginShifter").AddComponent<CourseOriginShifter>();
            _shifter.SetPlayer(_rider);
            _shifter.SetTerrain(_terrain);
            var hud = Make("HUD").AddComponent<HUDController>();
            hud.SetPlayer(_player);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            GameSettings.ThirdPerson = _savedThirdPerson;
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.Destroy(_made[i]);
            }
            _made.Clear();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            yield return null;
            CourseOrigin.Reset();
            for (int i = 0; i < Kept.Length; i++)
            {
                if (_saved[i] != null) PlayerPrefs.SetString(Kept[i], _saved[i]);
                else PlayerPrefs.DeleteKey(Kept[i]);
            }
            PlayerPrefs.Save();
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        private static void SetField(object on, string name, object value)
        {
            FieldInfo field = on.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name);
            field.SetValue(on, value);
        }

        private static double Top => ResortLayout.Start(0);
        private double RiderZ => CourseOrigin.CourseZ(_rider.transform.position.z);
        private float Kmh => _physics.CurrentSpeedKmh;

        private static List<ResortItem> Items(double from, double to)
        {
            var items = new List<ResortItem>();
            ResortLayout.ItemsInRect(Seed, -110, Top + from, 110, Top + to, items);
            return items;
        }

        // Nothing solid, wet or folding within margin of the line down to (x, z) from up metres above it
        private static bool Clear(double x, double z, double up)
        {
            for (double d = 1.5; d <= up; d += 0.5)
            {
                if (ResortLayout.BlocksStone(Seed, new TerrainFeatureSettings(), x, z - d, 1.2) || HotSpringLayout.Near(Seed, x, z - d, 0)) return false;
                foreach (ResortItem o in Items(z - Top - d - 1, z - Top - d + 1))
                {
                    if (o.Kind != ResortItemKind.Kicker && o.Kind != ResortItemKind.HandRail && o.Kind != ResortItemKind.BathHouse) continue;
                    if (System.Math.Abs(x - o.X) < o.Width * 0.5 + 1 && z - d > o.MinZ - 1 && z - d < o.MaxZ + 1) return false;
                }
            }
            return true;
        }

        private static ResortSign ASign(double up)
        {
            var signs = new List<ResortSign>();
            ResortLayout.SignsInRect(Seed, -60, Top + 150, 60, Top + 420, signs);
            foreach (ResortSign sign in signs)
            {
                bool alone = !ResortLayout.NearSign(Seed, sign.X, sign.Z - up, 1.5, up - 1.5);
                if (alone && Clear(sign.X, sign.Z, up)) return sign;
            }
            Assert.Fail("no sign with open pavement above it");
            return default;
        }

        // A run with the resort's snow round courseZ loaded and the rider on it at (x, courseZ), going down at speed (m/s)
        private IEnumerator Begin(float x, double courseZ, float speed, int frames = 160)
        {
            _manager.StartRun(GameMode.Standard, Difficulty.Normal);
            yield return null;
            _shifter.MoveCourseTo(courseZ);
            yield return null;
            Stand(x, courseZ, 0f);
            // The resort is put up a piece a frame
            for (int i = 0; i < frames; i++)
            {
                _physics.ResetMotion();
                yield return null;
            }
            Stand(x, courseZ, speed);
        }

        private void Stand(float x, double courseZ, float speed)
        {
            float z = CourseOrigin.WorldZ(courseZ);
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(x, z, out float ground), "loaded snow at " + courseZ);
            _player.StartFrom(new Vector3(x, ground + 0.05f, z), Quaternion.identity);
            _falls = 0;
            if (speed > 0f) _physics.ApplyBoost(speed);
        }

        private FoldingSign Out(in ResortSign sign)
        {
            var at = new Vector2((float)sign.X, CourseOrigin.WorldZ(sign.Z));
            foreach (FoldingSign one in Object.FindObjectsByType<FoldingSign>(FindObjectsSortMode.None))
            {
                Vector3 p = one.transform.position;
                if ((new Vector2(p.x, p.z) - at).magnitude < 0.1f) return one;
            }
            return null;
        }

        [UnityTest]
        public IEnumerator TheResort_IsPutUpAroundTheRider_AndGoesWithItsChunks()
        {
            yield return Begin(0f, Top + 260, 0f, 600);

            int blocks = 0, props = 0;
            foreach (ResortPiece piece in Object.FindObjectsByType<ResortPiece>(FindObjectsSortMode.None))
            {
                if (piece.name == "ResortBlock") blocks++;
                else props++;
                Assert.AreEqual(1, piece.GetComponent<MeshFilter>().sharedMesh.subMeshCount, "one draw each");
                Assert.AreSame(ResortLook.GetMaterial(null), piece.GetComponent<MeshRenderer>().sharedMaterial, "all with one material");
            }
            Assert.Greater(blocks, 4);
            Assert.Greater(props, 1);
            Assert.LessOrEqual(ResortLook.BlockMeshes, blocks, "blocks that look alike share a mesh");

            foreach (string name in new[] { ResortBuilder.WallsName, ResortBuilder.DecksName, ResortBuilder.PassagesName })
            {
                int found = 0;
                foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                {
                    if (t.name != name) continue;
                    found++;
                    if (name == ResortBuilder.WallsName) Assert.IsTrue(t.CompareTag("Rock") && t.GetComponent<LodgeWall>() != null && t.gameObject.layer == StructureBuilder.ObstaclesLayer);
                    if (name == ResortBuilder.DecksName) Assert.IsTrue(t.CompareTag("Untagged") && t.gameObject.layer == ParkFeatureBuilder.GroundLayer);
                }
                Assert.Greater(found, 0, name);
            }
            var smoke = _terrain.GetComponentInChildren<ChimneySmoke>();
            Assert.IsNotNull(smoke, "it steams");
            Assert.Greater(smoke.Count, 3);

            _shifter.MoveCourseTo(0);
            for (int i = 0; i < 40; i++) yield return null;
            Assert.AreEqual(0, Object.FindObjectsByType<ResortPiece>(FindObjectsSortMode.None).Length, "it goes with its chunks");
            Assert.AreEqual(0, ResortLook.BlockMeshes, "and so do its meshes");
        }

        [UnityTest]
        public IEnumerator ABreezeway_IsRiddenThrough_WithARoofOverTheCamera_AndNobodyIndoors()
        {
            ResortItem house = default;
            bool any = false;
            foreach (ResortItem o in Items(150, 480))
            {
                if (o.Kind != ResortItemKind.Apartments || any) continue;
                double side = o.X - 3.2, bar = o.Z - ResortLayout.BarLength * 0.5;
                if (!Clear(side, bar + ResortLayout.BarLength + 4, 34)) continue;
                house = o;
                any = true;
            }
            Assert.IsTrue(any, "a house with open snow above it");

            yield return Begin((float)house.X - 3.2f, house.Z - 24, 16f);
            bool under = false;
            for (int i = 0; i < 300 && RiderZ < house.Z + ResortLayout.BarLength * 0.5 + 6; i++)
            {
                yield return null;
                Assert.IsNull(IndoorZone.Current, "a way through is not indoors: the chase goes on");
                under |= IndoorZone.Overhead != null && IndoorZone.Overhead.Passage;
            }
            Assert.Greater(RiderZ, house.Z + ResortLayout.BarLength * 0.5, "out at the other end");
            Assert.IsTrue(under, "and under a roof on the way");
            Assert.AreEqual(0, _falls);
        }

        [UnityTest]
        public IEnumerator ASpring_SlowsTheBoard_Splashes_AndLetsItGoAgain()
        {
            ResortItem pool = default;
            bool any = false;
            foreach (ResortItem o in Items(150, 480))
            {
                if (o.Kind != ResortItemKind.Pool || any || !Clear(o.X, o.MinZ, 18)) continue;
                pool = o;
                any = true;
            }
            Assert.IsTrue(any, "a spring with open snow above it");

            yield return Begin((float)pool.X, pool.MinZ - 14, 24f);
            for (int i = 0; i < 120 && !_water.IsWading; i++) yield return null;
            Assert.IsTrue(_water.IsWading, "in the water");
            Assert.AreEqual(HotSpringRules.TopScale, _physics.GetSpeedScale(SpeedSource.Water), 1e-4f);
            float before = Kmh;
            yield return null;
            Assert.Greater(_water.Water.Shown, 0, "it splashes");

            // The world may move while they are in it
            Vector3 at = _rider.transform.position;
            CourseOrigin.Shift(CourseOriginMath.Step, CourseOriginMath.OffsetYFor(CourseOriginMath.Step));
            Physics.SyncTransforms();
            Assert.Less(_rider.transform.position.z, at.z - 1000f);
            yield return null;
            Assert.IsTrue(_water.IsWading, "still in the same water");

            for (int i = 0; i < 300 && _water.IsWading; i++) yield return null;
            Assert.IsFalse(_water.IsWading, "and out of it");
            Assert.Less(Kmh, before - 12f, "slower");
            Assert.GreaterOrEqual(Kmh, HotSpringRules.FloorKmh - 1f, "but not stopped");
            Assert.AreEqual(1f, _physics.GetSpeedScale(SpeedSource.Water));
            Assert.IsFalse(_physics.InWater);
            Assert.AreEqual(0, _falls, "nobody falls over in a bath");
        }

        [UnityTest]
        public IEnumerator ASign_PutsAFastRiderDown_AndBumpsASlowOne()
        {
            ResortSign sign = ASign(16);
            yield return Begin((float)sign.X, sign.Z - 14, 22f);
            Assert.IsNotNull(Out(sign), "it stands there");
            Assert.LessOrEqual(_signs.Out, FoldingSignRules.Most);
            for (int i = 0; i < 90 && !_crash.IsDown; i++) yield return null;
            Assert.IsTrue(_crash.IsDown, "over the sign");
            Assert.AreEqual(1, _signs.Knocked);

            // Another run: it stands again, and at a walk it is a bump
            yield return Begin((float)sign.X, sign.Z - 2.5, 4f);
            Assert.AreEqual(0, _signs.Knocked, "put up again");
            for (int i = 0; i < 120 && _signs.Knocked == 0; i++) yield return null;
            Assert.AreEqual(1, _signs.Knocked);
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(0, _falls);
        }

        [UnityTest]
        public IEnumerator ASnowball_LaysASignFlat_ForPointsOnce_AndItHurtsNobodyThen()
        {
            ResortSign sign = ASign(16);
            yield return Begin((float)sign.X, sign.Z - 14, 0f);
            FoldingSign one = Out(sign);
            Assert.IsNotNull(one);
            float score = _manager.CurrentRun.TrickScore;
            var shot = new ShotInfo(AmmoKind.Snowball, one.transform.position + Vector3.up, Vector3.back, Vector3.forward, 30f, Color.white, _rider.transform.position);
            Assert.IsTrue(one.OnShot(shot));
            Assert.Greater(_manager.CurrentRun.TrickScore, score, "it pays");
            float paid = _manager.CurrentRun.TrickScore;
            Assert.IsFalse(one.OnShot(shot), "once");
            Assert.AreEqual(paid, _manager.CurrentRun.TrickScore);

            for (int i = 0; i < 45; i++)
            {
                _physics.ResetMotion();
                yield return null;
            }
            Transform boards = one.transform.GetChild(0);
            Assert.Less(Vector3.Angle(boards.up, Vector3.up), 110f);
            Assert.Greater(Vector3.Angle(boards.up, Vector3.up), 70f, "flat on the snow");

            Stand((float)sign.X, sign.Z - 14, 22f);
            for (int i = 0; i < 120 && RiderZ < sign.Z + 4; i++) yield return null;
            Assert.Greater(RiderZ, sign.Z + 4, "over it");
            Assert.AreEqual(0, _falls);
        }
    }
}
