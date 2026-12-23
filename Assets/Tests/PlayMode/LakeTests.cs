using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The frozen lake on real chunks with a rider built in code: three looks of ground on one collider, shacks to
    /// run into and fishers by them, thin ice that carries a fast rider and gives way under a slow one, once,
    /// who is up again on thick ice a few seconds later, wherever the world's origin is. Every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class LakeTests
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;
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
        private ThinIceWatcher _ice;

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
            _ice = _rider.AddComponent<ThinIceWatcher>();
            _ice.SetTerrain(_terrain);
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

        private static double Top => CourseMap.SectionStart(CourseSection.Lake, 0);
        private double RiderZ => CourseOrigin.CourseZ(_rider.transform.position.z);

        // A wide thin patch of the lane's first field, and a line down it that is thin from the third metre on for over 25 m
        private static LakePatch Patch(out float x, out double z)
        {
            var patches = new List<LakePatch>();
            LakeLayout.PatchesInRect(Seed, -120, Top, 120, Top + LakeLayout.Field1To, patches);
            foreach (LakePatch patch in patches)
            {
                for (double at = patch.MinX + 10; at < patch.MaxX - 10; at += 4)
                {
                    double from = patch.StartZ;
                    while (from < patch.EndZ && !LakeLayout.ThinAt(Seed, at, from)) from += 1;
                    bool thin = true;
                    for (double d = 0; d <= 25; d++) thin &= LakeLayout.ThinAt(Seed, at, from + d);
                    if (!thin) continue;
                    x = (float)at;
                    z = from;
                    return patch;
                }
            }
            Assert.Fail("no wide thin patch in the lane");
            x = 0f;
            z = 0;
            return default;
        }

        // A run with the lake's snow round courseZ loaded, the rider on the ice at (x, courseZ) going down at speed (m/s)
        private IEnumerator Begin(float x, double courseZ, float speed, Difficulty difficulty = Difficulty.Normal)
        {
            _manager.StartRun(GameMode.Standard, difficulty);
            yield return null;
            _shifter.MoveCourseTo(courseZ);
            yield return null;
            Stand(x, courseZ, speed);
        }

        private void Stand(float x, double courseZ, float speed)
        {
            float z = CourseOrigin.WorldZ(courseZ);
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(x, z, out float ground), "loaded ice at " + courseZ);
            _player.StartFrom(new Vector3(x, ground + 0.05f, z), Quaternion.identity);
            _falls = 0;
            if (speed > 0f) _physics.ApplyBoost(speed);
        }

        private IEnumerator UntilDown(int frames)
        {
            for (int i = 0; i < frames && !_crash.IsDown; i++) yield return null;
            Assert.IsTrue(_crash.IsDown, "through the ice; strain " + _ice.Strain);
        }

        private IEnumerator UntilUp()
        {
            for (int i = 0; i < 260 && _crash.IsDown; i++) yield return null;
            Assert.IsFalse(_crash.IsDown, "up again within some four seconds");
        }

        private static string TextOf(string id)
        {
            foreach (Text text in Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (text.name == id) return text.text;
            }
            return null;
        }

        [UnityTest]
        public IEnumerator Snow_ThickIce_AndThinIce_AreThreeLooksOfOneGround()
        {
            Patch(out float x, out double z);
            yield return Begin(x, z - 30, 0f);
            int three = 0;
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None))
            {
                Material[] looks = chunk.GetComponent<MeshRenderer>().sharedMaterials;
                Mesh mesh = chunk.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(mesh.subMeshCount, looks.Length, "a material a surface");
                Assert.AreEqual(1, chunk.GetComponents<MeshCollider>().Length, "one ground to ride on");
                if (looks.Length < 3) continue;
                three++;
                Assert.AreNotSame(looks[1], looks[2]);
                Assert.Greater(looks[1].color.grayscale, 2f * looks[2].color.grayscale, "thin ice is the dark one");
                Assert.LessOrEqual(looks[2].renderQueue, 2500);
            }
            Assert.Greater(three, 0, "a chunk with snow, thick ice and thin");

            // The board meets the same collider on either ice
            Physics.SyncTransforms();
            Assert.IsTrue(Physics.Raycast(new Vector3(x, _rider.transform.position.y + 20f, CourseOrigin.WorldZ(z + 8)), Vector3.down, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore));
            Assert.IsNotNull(hit.collider.GetComponent<TerrainChunk>());
        }

        [UnityTest]
        public IEnumerator ASlowRider_GoesInOnce_AndIsUpAgainOnThickIce()
        {
            LakePatch patch = Patch(out float x, out double z);
            yield return Begin(x, z - 4, 5f);
            bool cracked = false;
            for (int i = 0; i < 240 && !_crash.IsDown; i++)
            {
                yield return null;
                cracked |= _ice.Water != null && _ice.Water.StarsShown > 0;
            }
            Assert.IsTrue(_crash.IsDown, "through the ice");
            Assert.IsTrue(cracked, "and it was seen coming");
            Assert.AreEqual(WipeoutCause.Dunk, _crash.LastCause);
            Assert.IsTrue(_ice.IsDunking);
            Assert.IsTrue(_ice.Water.HoleShown);
            double hole = RiderZ;
            bool moved = false;
            yield return null;
            Assert.AreEqual(HUDController.DunkTitle, TextOf(HudLayout.Announce));

            float white = 0f;
            for (int i = 0; i < 260 && _crash.IsDown; i++)
            {
                yield return null;
                white = Mathf.Max(white, _ice.FadeAlpha);
                if (moved || RiderZ < hole + 5) continue;
                moved = true;
                Assert.Greater(_ice.FadeAlpha, 0.95f, "nobody sees the rider moved");
            }
            Assert.IsFalse(_crash.IsDown, "up again");
            Assert.IsTrue(moved);
            Assert.AreEqual(1f, white, 1e-3f);
            Assert.Greater(RiderZ, patch.EndZ, "past the ice that broke");
            Assert.AreEqual(GameState.Playing, _manager.CurrentState, "the run goes on");
            Assert.IsFalse(LakeLayout.ThinAt(Seed, _rider.transform.position.x, RiderZ));

            for (int i = 0; i < 240; i++) yield return null;
            Assert.AreEqual(1, _falls, "once");
            Assert.AreEqual(0f, _ice.FadeAlpha);
            Assert.IsFalse(_ice.IsDunking);
        }

        [UnityTest]
        public IEnumerator AFastRider_IsCarried()
        {
            LakePatch patch = Patch(out float x, out double z);
            yield return Begin(x, z - 10, 20f);
            for (int i = 0; i < 400 && RiderZ < patch.EndZ; i++)
            {
                yield return null;
                Assert.AreEqual(0f, _ice.Strain);
            }
            Assert.Greater(RiderZ, patch.EndZ);
            Assert.AreEqual(0, _falls);
        }

        [UnityTest]
        public IEnumerator TheWorldMoves_WhileTheRiderIsInTheWater()
        {
            LakePatch patch = Patch(out float x, out double z);
            yield return Begin(x, z + 1, 3f);
            yield return UntilDown(240);
            for (int i = 0; i < 20; i++) yield return null;
            Vector3 off = _ice.Water.HoleAt - _rider.transform.position;
            CourseOrigin.Shift(CourseOriginMath.Step, CourseOriginMath.OffsetYFor(CourseOriginMath.Step));
            Physics.SyncTransforms();
            Assert.Less((_ice.Water.HoleAt - _rider.transform.position - off).magnitude, 0.02f, "the hole stays round them");

            yield return UntilUp();
            Assert.That(RiderZ, Is.InRange(patch.EndZ, patch.EndZ + 140), "set down where they would have been");
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(_rider.transform.position.x, _rider.transform.position.z, out float ice));
            Assert.AreEqual(ice, _rider.transform.position.y, 0.6f, "and on the ice");
            Assert.AreEqual(1, _falls);
        }

        [UnityTest]
        public IEnumerator ANewRun_AndTheMenu_ClearItAllAway()
        {
            Patch(out float x, out double z);
            yield return Begin(x, z + 1, 3f);
            yield return UntilDown(240);
            for (int i = 0; i < 100; i++) yield return null;
            Assert.Greater(_ice.FadeAlpha, 0f);
            _manager.ReturnToMenu();
            yield return null;
            Assert.AreEqual(0f, _ice.FadeAlpha);
            Assert.IsFalse(_ice.IsDunking);
            Assert.IsFalse(_ice.Water.HoleShown);
            Assert.AreEqual(0, _ice.Water.StarsShown);

            yield return Begin(x, z + 1, 3f);
            yield return UntilDown(240);
            _manager.StartRun(GameMode.Standard, Difficulty.Normal);
            yield return null;
            Assert.AreEqual(0f, _ice.Strain);
            Assert.IsFalse(_ice.IsDunking);
            Assert.IsFalse(_ice.Water.HoleShown);
        }

        [UnityTest]
        public IEnumerator TheVillage_HasShacksToRunInto_AndFishersByThem()
        {
            var shacks = new List<LakeShack>();
            LakeLayout.ShacksInRect(Seed, -256, Top, 256, Top + CourseMap.LakeLength, shacks);
            LakeShack shack = shacks.Find(s => !s.Extra);
            var people = Make("People").AddComponent<PeopleDirector>();
            people.SetPlayer(_rider);
            people.SetTerrain(_terrain);
            yield return Begin((float)shack.X + 12f, shack.Z - 45, 0f);

            var boxes = new List<BoxCollider>();
            BoxCollider mine = null;
            var at = new Vector3((float)shack.X, 0f, CourseOrigin.WorldZ(shack.Z));
            for (int i = 0; i < 600 && mine == null; i++)
            {
                yield return null;
                boxes.Clear();
                boxes.AddRange(Array.FindAll(Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None), b => b.name == "LakeShack"));
                mine = boxes.Find(b => new Vector2(b.transform.position.x - at.x, b.transform.position.z - at.z).magnitude < 0.1f);
            }
            Assert.IsNotNull(mine, "its solid stands where it is drawn");
            Assert.IsTrue(mine.CompareTag("Rock"));
            Assert.IsNotNull(mine.GetComponentInParent<LodgeWall>(), "a touch slides the rider along");
            Assert.AreEqual(shack.Width, mine.size.x, 1e-3);
            Assert.AreEqual(shack.Length, mine.size.z, 1e-3);

            for (int i = 0; i < 60; i++) yield return null;
            int fishing = 0;
            foreach (PersonActor person in people.People) if (person.IsActive && person.IsShown && person.Spot.Fishing) fishing++;
            Assert.Greater(fishing, 0, "somebody is at a hole");
        }
    }
}
