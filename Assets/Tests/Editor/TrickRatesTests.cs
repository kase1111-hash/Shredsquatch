using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rider flips at FlipRules' rate and spins at SpinRules' wherever it is built: the player prefab
    /// and the game scene hold 300 degrees a second for the flip and 270 for the spin, and a rider put
    /// together in code takes the same from TrickController's defaults.
    /// </summary>
    [TestFixture]
    public class TrickRatesTests
    {
        [Test]
        public void ThePrefabAndTheScene_TurnAtTheRulesRates()
        {
            Assert.That(FlipRules.FlipRate, Is.EqualTo(300f));
            Assert.That(SpinRules.SpinRate, Is.EqualTo(270f));
            foreach (string path in new[] { Path.Combine("Prefabs", "Player", "Player.prefab"), Path.Combine("Scenes", "GameScene.unity") })
            {
                string text = File.ReadAllText(Path.Combine(Application.dataPath, path)).Replace("\r\n", "\n");
                Assert.That(Count(text, "\n  _flipSpeed: 300\n"), Is.EqualTo(1), path + " flips at 300 degrees a second");
                Assert.That(Count(text, "\n  _spinSpeed: 270\n"), Is.EqualTo(1), path + " spins at 270 degrees a second");
                Assert.That(Count(text, "\n  _flipSpeed: ") + Count(text, "\n  _spinSpeed: "), Is.EqualTo(2), path + " holds no other rate");
                Assert.That(text.Contains("_baseJumpForce"), Is.False, path + " holds no jump force: JumpRules has the heights");
            }
        }

        [Test]
        public void ACodeBuiltRider_TurnsAtTheRulesRates()
        {
            var rider = new GameObject("TrickRatesRider");
            try
            {
                var tricks = rider.AddComponent<TrickController>();
                var serialized = new SerializedObject(tricks);
                SerializedProperty flip = serialized.FindProperty("_flipSpeed");
                Assert.That(flip, Is.Not.Null, "TrickController serializes its flip rate");
                Assert.That(flip.floatValue, Is.EqualTo(FlipRules.FlipRate));
                SerializedProperty spin = serialized.FindProperty("_spinSpeed");
                Assert.That(spin, Is.Not.Null, "and its spin rate");
                Assert.That(spin.floatValue, Is.EqualTo(SpinRules.SpinRate));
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
