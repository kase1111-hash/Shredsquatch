using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rider flips at FlipRules' rate wherever it is built: the player prefab and the game scene
    /// hold 450 degrees a second for the flip (and 360 for the spin), and a rider put together in
    /// code takes the same from TrickController's default.
    /// </summary>
    [TestFixture]
    public class TrickRatesTests
    {
        [Test]
        public void ThePrefabAndTheScene_FlipAtTheRulesRate()
        {
            Assert.That(FlipRules.FlipRate, Is.EqualTo(450f));
            foreach (string path in new[] { Path.Combine("Prefabs", "Player", "Player.prefab"), Path.Combine("Scenes", "GameScene.unity") })
            {
                string text = File.ReadAllText(Path.Combine(Application.dataPath, path)).Replace("\r\n", "\n");
                Assert.That(Count(text, "\n  _flipSpeed: 450\n"), Is.EqualTo(1), path + " flips at 450 degrees a second");
                Assert.That(Count(text, "\n  _spinSpeed: 360\n"), Is.EqualTo(1), path + " spins at 360 degrees a second");
                Assert.That(text.Contains("_flipSpeed: 360"), Is.False, path + " holds no old flip rate");
            }
        }

        [Test]
        public void ACodeBuiltRider_FlipsAtTheRulesRate()
        {
            var rider = new GameObject("TrickRatesRider");
            try
            {
                var tricks = rider.AddComponent<TrickController>();
                var serialized = new SerializedObject(tricks);
                SerializedProperty flip = serialized.FindProperty("_flipSpeed");
                Assert.That(flip, Is.Not.Null, "TrickController serializes its flip rate");
                Assert.That(flip.floatValue, Is.EqualTo(FlipRules.FlipRate));
            }
            finally
            {
                Object.DestroyImmediate(rider);
            }
        }

        private static int Count(string text, string line)
        {
            int n = 0;
            for (int at = text.IndexOf(line, System.StringComparison.Ordinal); at >= 0; at = text.IndexOf(line, at + 1, System.StringComparison.Ordinal)) n++;
            return n;
        }
    }
}
