using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The sets of the ice fishing, the toasting and the shuffleboard by themselves: put down where they are told, shown with
    /// nobody playing and all through a game, put down again elsewhere, hidden and taken away; nothing solid in them, and no lights.
    /// </summary>
    [TestFixture]
    public class MiniGameSetTests
    {
        private static readonly MiniGameKind[] Kinds = { MiniGameKind.IceFishing, MiniGameKind.Marshmallow, MiniGameKind.Shuffleboard };

        private Material _template;
        private Material _before;
        private IMiniGameSet _set;

        [SetUp]
        public void SetUp()
        {
            _before = MiniGameModels.Template;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            _template = new Material(shader != null ? shader : Shader.Find("Standard"));
            MiniGameModels.Template = _template;
        }

        [TearDown]
        public void TearDown()
        {
            _set?.Destroy();
            _set = null;
            MiniGameModels.Template = _before;
            Object.Destroy(_template);
        }

        private static IMiniGameSet SetOf(MiniGameKind kind)
        {
            switch (kind)
            {
                case MiniGameKind.IceFishing: return new FishingSet();
                case MiniGameKind.Marshmallow: return new ToastSet();
                default: return new ShuffleSet();
            }
        }

        private static IMiniGame GameOf(MiniGameKind kind)
        {
            switch (kind)
            {
                case MiniGameKind.IceFishing: return new FishingGame();
                case MiniGameKind.Marshmallow: return new ToastGame();
                default: return new ShuffleGame();
            }
        }

        [UnityTest]
        public IEnumerator ASet_IsPutDown_PlayedAt_AndTakenAway([ValueSource(nameof(Kinds))] MiniGameKind kind)
        {
            _set = SetOf(kind);
            Assert.IsNull(_set.Root, "nothing is made before it is needed");
            var at = new Vector3(40f, 12f, -30f);
            Quaternion facing = Quaternion.Euler(3f, 90f, 0f);
            _set.Place(at, facing, 1);
            yield return null;

            Transform root = _set.Root;
            Assert.IsNotNull(root);
            Assert.Less(Vector3.Distance(at, root.position), 0.01f);
            Assert.IsTrue(root.gameObject.activeInHierarchy);
            Assert.Greater(Drawn(root), 0);
            Assert.AreEqual(0, root.GetComponentsInChildren<Collider>(true).Length, "nothing solid");
            Assert.AreEqual(0, root.GetComponentsInChildren<Light>(true).Length);

            for (int i = 0; i < 20; i++)
            {
                _set.Show(null, 1f / 60f);
                yield return null;
            }

            // A whole game, the button now down and now up, a picture of it now and then
            IMiniGame game = GameOf(kind);
            game.Begin(Difficulty.Normal, 5);
            for (int i = 0; i < 60 * 240 && !game.Over; i++)
            {
                game.Step(1f / 60f, new MiniGameInput { Button = i % 50 < 28, X = i % 200 < 30 ? 1f : 0f, Y = i % 300 < 60 ? 1f : i % 300 < 90 ? -1f : 0f });
                game.TakeNews();
                _set.Show(game, 1f / 60f);
                if (i % 120 == 0) yield return null;
            }
            Assert.IsTrue(game.Over);
            foreach (Transform thing in root.GetComponentsInChildren<Transform>(true))
            {
                Vector3 p = thing.position;
                Assert.IsFalse(float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z), thing.name);
                Assert.Less(Vector3.Distance(root.position, p), 40f, thing.name);
            }
            Assert.LessOrEqual(Drawn(root), 60, kind + ": things drawn at once");

            // The next lake or lodge: the same things, moved
            _set.Hide();
            Assert.IsFalse(root.gameObject.activeSelf);
            _set.Place(at + new Vector3(0f, -200f, 900f), Quaternion.identity, -1);
            Assert.AreSame(root, _set.Root);
            Assert.IsTrue(root.gameObject.activeSelf);
            _set.Show(null, 1f / 60f);
            yield return null;

            _set.Destroy();
            _set = null;
            yield return null;
            Assert.IsTrue(root == null, "taken away whole");
        }

        [UnityTest]
        public IEnumerator ASet_IsNotSeenThrough_AfterItIsBuiltTwice([ValueSource(nameof(Kinds))] MiniGameKind kind)
        {
            // Taken away and wanted again: the shared models are still there, or are made once more
            for (int round = 0; round < 2; round++)
            {
                _set = SetOf(kind);
                _set.Place(Vector3.zero, Quaternion.identity, 1);
                yield return null;
                foreach (MeshFilter filter in _set.Root.GetComponentsInChildren<MeshFilter>(true)) Assert.IsTrue(filter.sharedMesh != null, filter.name);
                foreach (Renderer renderer in _set.Root.GetComponentsInChildren<Renderer>(true)) Assert.IsTrue(renderer.sharedMaterial != null, renderer.name);
                _set.Destroy();
                _set = null;
                yield return null;
            }
        }

        private static int Drawn(Transform root)
        {
            int count = 0;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(false)) if (renderer.enabled) count++;
            return count;
        }
    }
}
