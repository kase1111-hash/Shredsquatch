using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Npc;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The cast of riders (each with its own voice, colour and riding style) and the gate that
    /// keeps them from all talking at once.
    /// </summary>
    [TestFixture]
    public class NpcArchetypesTests
    {
        [Test]
        public void EightArchetypes_EachWithItsOwnVoiceTitleAndColour()
        {
            Assert.AreEqual(8, NpcArchetypes.Count);
            Assert.AreEqual(NpcArchetypes.Count, Enum.GetValues(typeof(NpcArchetype)).Length);

            // The business mogul comes last, outside the archetypes the slope rolls for
            Assert.AreEqual(7, NpcArchetypes.RoamingCount);
            Assert.AreEqual(NpcArchetype.BusinessMogul, (NpcArchetype)NpcArchetypes.RoamingCount);

            var voices = new HashSet<int>();
            var titles = new HashSet<string>();
            int skiers = 0;
            for (int i = 0; i < NpcArchetypes.Count; i++)
            {
                var kind = (NpcArchetype)i;
                NpcArchetypeInfo info = NpcArchetypes.Get(kind);
                Assert.AreEqual(kind, info.Kind);
                Assert.AreEqual(i, info.Voice, "the voice number is the archetype's place in the list");
                Assert.IsTrue(voices.Add(info.Voice));
                Assert.IsFalse(string.IsNullOrWhiteSpace(info.Title));
                Assert.IsTrue(titles.Add(info.Title));
                if (info.IsSkier) skiers++;

                // A bright bubble colour that reads against snow and night sky alike
                foreach (float c in new[] { info.R, info.G, info.B })
                {
                    Assert.GreaterOrEqual(c, 0f, kind.ToString());
                    Assert.LessOrEqual(c, 1f, kind.ToString());
                }
                float max = Math.Max(info.R, Math.Max(info.G, info.B));
                float min = Math.Min(info.R, Math.Min(info.G, info.B));
                Assert.GreaterOrEqual(max, 0.7f, kind + " is too dark");
                Assert.GreaterOrEqual(max - min, 0.3f, kind + " is too grey");

                Assert.That(info.Pace, Is.InRange(0.85f, 1.1f), kind.ToString());
                Assert.That(info.Swing, Is.InRange(3f, 10f), kind.ToString());
                Assert.That(info.Crouch, Is.InRange(0f, 1f), kind.ToString());
            }

            Assert.GreaterOrEqual(skiers, 2, "some skiers");
            Assert.GreaterOrEqual(NpcArchetypes.Count - skiers, 2, "some boarders");
            Assert.IsTrue(NpcArchetypes.Get(NpcArchetype.HotDogger).IsSkier);
            Assert.IsFalse(NpcArchetypes.Get(NpcArchetype.PowderBro).IsSkier);
            Assert.IsFalse(NpcArchetypes.Get(NpcArchetype.Rival).IsSkier);
            Assert.IsTrue(NpcArchetypes.Get(NpcArchetype.OldTimer).IsSkier);
        }

        [Test]
        public void Get_OutOfRange_FallsBackToTheFirst()
        {
            Assert.AreEqual(NpcArchetype.HotDogger, NpcArchetypes.Get((NpcArchetype)(-1)).Kind);
            Assert.AreEqual(NpcArchetype.HotDogger, NpcArchetypes.Get((NpcArchetype)42).Kind);
        }

        [Test]
        public void Pick_ChoosesACharacterNotAlreadyOnTheSlope()
        {
            int all = (1 << NpcArchetypes.RoamingCount) - 1;
            int mogul = 1 << (int)NpcArchetype.BusinessMogul;
            for (int busy = 0; busy <= all; busy++)
            {
                var reached = new HashSet<NpcArchetype>();
                for (int r = 0; r <= 200; r++)
                {
                    NpcArchetype pick = NpcArchetypes.Pick(r / 200.0, busy);
                    Assert.That((int)pick, Is.InRange(0, NpcArchetypes.RoamingCount - 1));
                    if (busy != all) Assert.AreEqual(0, busy & (1 << (int)pick), $"busy {busy}: picked {pick}");
                    Assert.AreEqual(pick, NpcArchetypes.Pick(r / 200.0, busy | mogul), "the mogul on the slope changes nothing");
                    reached.Add(pick);
                }

                // Every free character can come up (all of them when none is free), never the mogul
                Assert.IsFalse(reached.Contains(NpcArchetype.BusinessMogul), $"busy {busy}: the mogul is never rolled");
                for (int i = 0; i < NpcArchetypes.RoamingCount; i++)
                {
                    bool free = (busy & (1 << i)) == 0 || busy == all;
                    Assert.AreEqual(free, reached.Contains((NpcArchetype)i), $"busy {busy}: archetype {i}");
                }
            }

            Assert.AreEqual(NpcArchetype.HotDogger, NpcArchetypes.Pick(-1.0, 0));
            Assert.AreEqual(NpcArchetype.SkiBunny, NpcArchetypes.Pick(2.0, 0));
        }

        [Test]
        public void TheGate_KeepsEachRiderAndTheSlope_FromChattering()
        {
            Assert.GreaterOrEqual(NpcLineGate.RiderCooldown, 4f, "a rider waits at least 4 s between lines");
            Assert.That(NpcLineGate.GlobalGap, Is.InRange(1.25f, 2f), "about one line every 1.5 s on the slope");

            var gate = new NpcLineGate();
            Assert.IsTrue(gate.IsOpen(0f, NpcLineGate.Never));

            gate.Spoke(10f);
            Assert.AreEqual(10f, gate.LastLine);

            // Another rider waits out the slope's gap
            Assert.IsFalse(gate.IsOpen(10f + NpcLineGate.GlobalGap - 0.01f, NpcLineGate.Never));
            Assert.IsTrue(gate.IsOpen(10f + NpcLineGate.GlobalGap, NpcLineGate.Never));

            // The one who spoke waits out its own cooldown
            Assert.IsFalse(gate.IsOpen(10f + NpcLineGate.RiderCooldown - 0.01f, 10f));
            Assert.IsTrue(gate.IsOpen(10f + NpcLineGate.RiderCooldown, 10f));

            gate.Reset();
            Assert.IsTrue(gate.IsOpen(10f, NpcLineGate.Never), "a new run starts with the gate open");
        }

        [Test]
        public void AWaitingLine_GivesWayToAStrongerMood_AndLapses()
        {
            Assert.Greater(NpcLineGate.Priority(NpcMood.Angry), NpcLineGate.Priority(NpcMood.Scared));
            Assert.Greater(NpcLineGate.Priority(NpcMood.Scared), NpcLineGate.Priority(NpcMood.Cheer));
            Assert.Greater(NpcLineGate.Priority(NpcMood.Cheer), NpcLineGate.Priority(NpcMood.Chatter));

            var request = new NpcLineRequest();
            Assert.IsFalse(request.IsWaiting(0f));

            request.Offer(NpcMood.Chatter, 0f);
            Assert.IsTrue(request.IsWaiting(0.5f));
            Assert.AreEqual(NpcMood.Chatter, request.Mood);

            request.Offer(NpcMood.Angry, 0.5f);
            Assert.AreEqual(NpcMood.Angry, request.Mood, "being hit beats small talk");

            request.Offer(NpcMood.Cheer, 0.6f);
            Assert.AreEqual(NpcMood.Angry, request.Mood, "a weaker mood waits its turn");

            Assert.IsTrue(request.IsWaiting(0.5f + NpcLineGate.WaitSeconds));
            Assert.IsFalse(request.IsWaiting(0.5f + NpcLineGate.WaitSeconds + 0.01f), "a stale line is dropped");

            request.Offer(NpcMood.Cheer, 5f);
            Assert.AreEqual(NpcMood.Cheer, request.Mood);
            request.Clear();
            Assert.IsFalse(request.IsWaiting(5f));
        }
    }
}
