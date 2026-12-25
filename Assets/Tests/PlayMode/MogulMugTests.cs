using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Powerups;
using Shredsquatch.Terrain;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The business mogul in a code-built world: a game in a Standard run, a bare rider object
    /// (with its powerups) that the test moves by hand, and the riders' director. No terrain (the
    /// snow is level at y = 0), no camera and no fog, so he is placed at once, 300 m ahead, as
    /// the rider enters the first mogul section.
    /// </summary>
    [TestFixture]
    public class MogulMugTests
    {
        private GameObject _gameObj;
        private GameObject _rider;
        private GameObject _npcObj;
        private GameManager _game;
        private NpcDirector _npcs;
        private PowerupManager _powerups;
        private float _savedTimeScale;
        private float _savedCaptureDeltaTime;

        private int _payouts;
        private int _points;
        private string _label;
        private int _skisOn;
        private int _skisOff;
        private float _start;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedTimeScale = Time.timeScale;
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.timeScale = 1f;

            _gameObj = new GameObject("GameManager");
            _game = _gameObj.AddComponent<GameManager>();
            yield return null;

            _rider = new GameObject("Rider");
            _rider.transform.position = Vector3.zero;
            _powerups = _rider.AddComponent<PowerupManager>();
            _game.SetPlayerReference(_rider.transform);

            _npcObj = new GameObject("NpcRiders");
            _npcs = _npcObj.AddComponent<NpcDirector>();
            _npcs.SetPlayer(_rider);

            _payouts = 0;
            _points = 0;
            _label = null;
            _skisOn = 0;
            _skisOff = 0;
            _game.OnTargetScored += Count;
            _powerups.OnGoldSkis += CountSkis;
            yield return null;      // Start: the director and the powerups find the game

            _game.StartRun(GameMode.Standard);
            yield return null;

            float inside = (float)CourseMap.SectionStart(CourseSection.Moguls, 0) + 540f;
            Assert.IsTrue(MogulRules.TryGetSection(inside, out _start, out _, out _), "the first mogul section");
            _rider.transform.position = new Vector3(0f, 0f, _start + 10f);
            yield return null;      // the director places him
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_powerups != null) _powerups.OnGoldSkis -= CountSkis;
            if (_game != null) _game.OnTargetScored -= Count;

            if (_npcObj != null) Object.Destroy(_npcObj);
            if (_rider != null) Object.Destroy(_rider);
            if (_gameObj != null) Object.Destroy(_gameObj);

            Time.timeScale = _savedTimeScale;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            yield return null;
        }

        private void Count(TargetScore score)
        {
            if (score.Kind != ScoreTargetKind.Mogul) return;
            _payouts++;
            _points += score.Points;
            _label = score.Label;
        }

        private void CountSkis(bool on)
        {
            if (on) _skisOn++;
            else _skisOff++;
        }

        [UnityTest]
        public IEnumerator RidingIntoTheMogul_MugsHimOnce_ForThePointsAndTheSkis()
        {
            NpcRider mogul = _npcs.Mogul;
            Assert.IsNotNull(mogul, "placed as the rider enters the mogul section");
            Assert.AreEqual(NpcArchetype.BusinessMogul, mogul.Archetype);
            Assert.IsTrue(mogul.IsBusinessMogul);
            Assert.IsFalse(mogul.IsMugged);
            Assert.Greater(mogul.Z - _rider.transform.position.z, MogulRules.AheadMin - 1f, "ahead, out of sight");

            yield return RunFor(1f, mogul, 20f);
            Assert.AreEqual(0, _payouts, "nothing for riding behind him");
            Assert.IsFalse(mogul.IsMugged);

            // Close right in on his tail
            yield return RunFor(1.5f, mogul, 1f);
            Assert.IsTrue(mogul.IsMugged, "bumped, he is mugged");
            Assert.AreEqual(1, _payouts, "paid exactly once");
            Assert.AreEqual(MogulRules.MugPoints, _points, "his points");
            Assert.AreEqual(MogulText.MuggedLabel, _label, "with the word over him");
            Assert.AreEqual(MogulRules.MugPoints, _game.CurrentRun.TargetPoints, "counted in the run");
            Assert.IsTrue(_powerups.HasGoldSkis, "the rider has his skis");
            Assert.AreEqual(1, _skisOn, "handed over once");

            // Stay on top of him while he tumbles and sits
            yield return RunFor(2f, mogul, 0f);
            Assert.AreEqual(1, _payouts, "no second payout");
            Assert.AreEqual(0f, mogul.Speed, 1e-3f, "sat in the snow");

            // The next mogul section: a new mogul pays again, the skis do not come twice
            float nextStart = _start + (float)CourseMap.CycleLength;
            _rider.transform.position = new Vector3(0f, 0f, nextStart + 10f);
            yield return null;
            yield return null;
            NpcRider next = _npcs.Mogul;
            Assert.IsNotNull(next, "placed in the next section");
            Assert.IsFalse(next.IsMugged, "a fresh one, the old one left behind");
            Assert.Greater(next.Z, nextStart, "in the next section");

            yield return RunFor(1.5f, next, 1f);
            Assert.IsTrue(next.IsMugged, "mugged too");
            Assert.AreEqual(2, _payouts, "a new mogul pays again");
            Assert.AreEqual(1, _skisOn, "won once a run");
            Assert.IsTrue(_powerups.HasGoldSkis);

            // A new run takes it all away. The rider goes back to the start line first, as the
            // game's run start puts it there (a bare rider stays where it is put, and left in a
            // mogul section's entry window it would have a new mogul placed at once); measured
            // from there the old run is too short to record, so the saved progress is untouched.
            _rider.transform.position = Vector3.zero;
            yield return null;
            _game.StartRun(GameMode.Standard);
            yield return null;
            Assert.IsNull(_npcs.Mogul, "no mogul at the start of a new run");
            Assert.IsFalse(_powerups.HasGoldSkis, "the skis go back");
            Assert.AreEqual(1, _skisOff, "and say so");
        }

        [UnityTest]
        public IEnumerator PassingHighOverHim_OrFarToOneSide_IsNoMug()
        {
            // Frames of a fixed length: his weave carries him only a few centimetres across
            // between the rider's steps
            Time.captureDeltaTime = 1f / 60f;
            NpcRider mogul = _npcs.Mogul;
            Assert.IsNotNull(mogul, "placed as the rider enters the mogul section");

            // From 20 m back, along over his head 3 m up (more than MogulRules.BumpHeight)...
            yield return RunFor(0.5f, mogul, 20f, 3f);
            yield return RunFor(1.5f, mogul, 0f, 3f);
            Assert.AreEqual(0, _payouts, "riding over him is no mug");
            Assert.IsFalse(mogul.IsMugged);

            // ...then back, down, and level beside him 3.5 m to his side (more than MogulRules.BumpRadius)
            yield return RunFor(0.5f, mogul, 20f, 3f);
            yield return RunFor(0.5f, mogul, 20f, 0f, 3.5f);
            yield return RunFor(1.5f, mogul, 0f, 0f, 3.5f);
            Assert.AreEqual(0, _payouts, "nor is riding beside him");
            Assert.IsFalse(mogul.IsMugged, "he rides on unmugged");
            Assert.IsFalse(_powerups.HasGoldSkis, "with his skis");
            Assert.Greater(mogul.Speed, 5f, "still riding");
        }

        [UnityTest]
        public IEnumerator Mugged_HeSitsWithoutSkis_AndTheRigComesBackSquare()
        {
            Time.captureDeltaTime = 1f / 60f;
            NpcRider mogul = _npcs.Mogul;
            Assert.IsNotNull(mogul, "placed as the rider enters the mogul section");

            SkinnedMeshRenderer skin = mogul.GetComponentInChildren<SkinnedMeshRenderer>();
            Transform rig = mogul.transform.Find("Rig");
            Assert.IsNotNull(skin, "his skinned body");
            Assert.IsNotNull(rig, "the rig the bones hang from");
            Mesh full = skin.sharedMesh;
            Assert.IsNotNull(full);
            Assert.IsFalse(full.name.EndsWith(" NoSkis"), "on his skis");

            yield return RunFor(0.5f, mogul, 20f);
            yield return RunFor(0.1f, mogul, 1f);
            Assert.IsTrue(mogul.IsMugged, "bumped, he is mugged");

            // Mid-somersault the rig is turned well over...
            yield return RunFor(0.3f, mogul, 1f);
            Assert.Greater(Quaternion.Angle(rig.localRotation, Quaternion.identity), 60f, "mid-somersault");

            // ...and once he sits it is square under him again, without his skis, and he is still
            yield return RunFor(1.5f, mogul, 1f);
            Mesh mugged = skin.sharedMesh;
            Assert.IsNotNull(mugged);
            StringAssert.EndsWith(" NoSkis", mugged.name, "his skis are off");
            Assert.Less(Triangles(mugged), Triangles(full), "fewer triangles without them");
            Assert.AreEqual(mugged.subMeshCount, skin.sharedMaterials.Length, "a material a surface");
            Assert.Less(Quaternion.Angle(rig.localRotation, Quaternion.identity), 0.01f, "the rig comes back square");
            Assert.Less(rig.localPosition.magnitude, 1e-4f, "and back in place");
            Assert.AreEqual(0f, mogul.Speed, 1e-3f, "sat in the snow");
            Assert.AreEqual(1, _payouts, "paid once");
        }

        // Let the game run for seconds (as the director counts them), the rider riding along gap
        // metres up the slope behind him (on his tail when gap is small), rise metres above him
        // and side metres to his right (+X)
        private IEnumerator RunFor(float seconds, NpcRider mogul, float gap, float rise = 0f, float side = 0f)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                if (mogul != null && mogul.IsActive)
                {
                    Vector3 at = mogul.transform.position;
                    _rider.transform.position = new Vector3(at.x + side, at.y + rise, at.z - gap);
                }
                yield return null;
                elapsed += Mathf.Min(Time.deltaTime, 0.1f);
            }
        }

        private static int Triangles(Mesh mesh)
        {
            long indices = 0;
            for (int s = 0; s < mesh.subMeshCount; s++) indices += mesh.GetIndexCount(s);
            return (int)(indices / 3);
        }
    }
}
