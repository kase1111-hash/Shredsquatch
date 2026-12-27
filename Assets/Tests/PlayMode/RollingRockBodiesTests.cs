using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Modes;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The bodies of rolling rocks (RollingRockBodies) in a scene: jagged art without colliders, standing on
    /// the snow, gone when not put, kept and used again, moving with the world; the small ones throw no shadow, and
    /// the splinters are one draw that goes away by itself.
    /// </summary>
    public class RollingRockBodiesTests
    {
        private GameObject _owner;
        private RollingRockBodies _bodies;

        [SetUp]
        public void SetUp()
        {
            _owner = new GameObject("Rocks");
            _bodies = new RollingRockBodies(_owner.transform, RockTone.Pale, "Rock");
        }

        [TearDown]
        public void TearDown()
        {
            _bodies.Dispose();
            Object.Destroy(_owner);
        }

        private int Shown()
        {
            int count = 0;
            foreach (Transform child in _owner.transform)
            {
                if (child.gameObject.activeSelf) count++;
            }
            return count;
        }

        private Vector3 Put(int id, int variant, float radius, float x, float z, float fall = 0f)
        {
            return _bodies.Put(id, variant, radius, 1f, x, z, 0f, 12f, fall, true, 3f, Vector3.up, 0f, 1f / 60f);
        }

        [Test]
        public void Warm_MakesAsManyAsAsked()
        {
            _bodies.Warm(2);
            Assert.AreEqual(4 * RollingRockArt.Variants, _owner.transform.childCount, "two of each shape and size");
            Assert.AreEqual(0, Shown(), "put away");
            _bodies.Warm(2);
            _bodies.Warm();
            Assert.AreEqual(4 * RollingRockArt.Variants, _owner.transform.childCount, "no more than there are");

            // Two rocks of one shape find a body each
            _bodies.Begin();
            Put(1, 2, 2f, 0f, 0f);
            Put(2, 2, 2f, 9f, 0f);
            _bodies.End(Vector3.zero, 1f / 60f);
            Assert.AreEqual(4 * RollingRockArt.Variants, _owner.transform.childCount);
            Assert.AreEqual(2, Shown());
        }

        [UnityTest]
        public IEnumerator RocksComeAndGo_AndTheirBodiesAreUsedAgain()
        {
            _bodies.Warm();
            Assert.AreEqual(2 * RollingRockArt.Variants, _owner.transform.childCount, "one of each shape and size");
            Assert.AreEqual(0, Shown(), "put away");

            for (int step = 0; step < 90; step++)
            {
                _bodies.Begin();
                Vector3 great = Put(1, 2, 2f, 0f, step * 0.2f);
                Vector3 lesser = Put(2, 5, 0.5f, 4f, step * 0.2f);
                _bodies.End(Vector3.zero, 1f / 60f);
                Assert.That(great.y, Is.InRange(3f + 0.35f * 2f, 3f + 1.9f * 2f), "stands on snow at 3 m");
                Assert.That(lesser.y, Is.InRange(3f + 0.35f * 0.5f, 3f + 1.9f * 0.5f));
            }
            Assert.AreEqual(2, _bodies.Count);
            Assert.AreEqual(2, Shown());
            Assert.Greater(_bodies.Rumble, 0f);
            Assert.AreEqual(0, _owner.GetComponentsInChildren<Collider>(true).Length, "the sims decide what a rock hits");

            foreach (MeshRenderer part in _owner.GetComponentsInChildren<MeshRenderer>())
            {
                bool small = part.transform.lossyScale.x < 1f;
                Assert.AreEqual(small ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On, part.shadowCastingMode);
                Assert.IsNotNull(part.sharedMaterial);

                // Up out of the snow
                Assert.Greater(part.bounds.max.y, 3f, part.name);
            }

            _bodies.Begin();
            Put(2, 5, 0.5f, 4f, 0f);
            _bodies.End(Vector3.zero, 1f / 60f);
            Assert.AreEqual(1, Shown(), "the one not put is gone");
            Assert.IsFalse(_bodies.TryGet(1, out _));

            _bodies.Begin();
            Put(3, 2, 1.8f, 0f, 0f);
            _bodies.End(Vector3.zero, 1f / 60f);
            Assert.AreEqual(1, Shown());
            Assert.AreEqual(2 * RollingRockArt.Variants, _owner.transform.childCount, "no body made while they roll");
            _bodies.Clear();
            Assert.AreEqual(0, Shown());
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheWorldMoves_AndTheRocksWithIt()
        {
            _bodies.Begin();
            Vector3 before = Put(1, 0, 1.5f, 2f, 8000f);
            _bodies.End(Vector3.zero, 1f / 60f);
            var delta = new Vector3(0f, 900f, -4000f);
            _bodies.Shift(delta);
            Assert.IsTrue(_bodies.TryGet(1, out Vector3 after));
            Assert.Less(Vector3.Distance(before + delta, after), 0.01f);

            // Where no snow is known it stays at the height it had
            _bodies.Begin();
            Vector3 still = _bodies.Put(1, 0, 1.5f, 1f, 2f, 4000f, 0f, 12f, 0f, false, 0f, Vector3.up, 0f, 1f / 60f);
            _bodies.End(Vector3.zero, 1f / 60f);
            Assert.That(still.y, Is.InRange(903f, 907f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Splinters_AreOneDraw_AndGoAway()
        {
            _bodies.Begin();
            Put(1, 0, 1.5f, 0f, 0f);
            _bodies.End(Vector3.zero, 1f / 60f);
            int shown = Shown();
            _bodies.Burst(1, 6, 0);
            _bodies.Burst(1, 6, 0);
            Assert.AreEqual(shown + 1, Shown(), "however many");

            for (int step = 0; step < 120; step++)
            {
                _bodies.Begin();
                Put(1, 0, 1.5f, 0f, 0f);
                _bodies.End(Vector3.zero, 1f / 60f);
            }
            Assert.AreEqual(shown, Shown(), "gone in two seconds");
            yield return null;
        }
    }
}
