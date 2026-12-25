using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Npc;
using NpcVoices = Shredsquatch.Audio.NpcVoices;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The cast of riders (each with its own colour and riding style, and a voice that suits it) and the gate that
    /// keeps them from all talking at once.
    /// </summary>
    [TestFixture]
    public class NpcArchetypesTests
    {
        [Test]
        public void SeventeenArchetypes_EachWithItsOwnTitleAndColour_AndAVoice()
        {
            Assert.AreEqual(17, NpcArchetypes.Count);
            Assert.AreEqual(NpcArchetypes.Count, Enum.GetValues(typeof(NpcArchetype)).Length);

            // The business mogul and the ski patrol come last, outside the archetypes the slope rolls for
            Assert.AreEqual(14, NpcArchetypes.RoamingCount);
            Assert.AreEqual(NpcArchetype.BusinessMogul, (NpcArchetype)NpcArchetypes.RoamingCount);
            Assert.AreEqual(NpcArchetype.PatrolSkier, (NpcArchetype)(NpcArchetypes.RoamingCount + 1));
            Assert.AreEqual(NpcArchetype.PatrolSled, (NpcArchetype)(NpcArchetypes.RoamingCount + 2));

            var voices = new HashSet<int>();
            var titles = new HashSet<string>();
            int skiers = 0;
            for (int i = 0; i < NpcArchetypes.Count; i++)
            {
                var kind = (NpcArchetype)i;
                NpcArchetypeInfo info = NpcArchetypes.Get(kind);
                Assert.AreEqual(kind, info.Kind);

                // There are eight voices for seventeen characters: every one is heard, some from two of them
                Assert.That(info.Voice, Is.InRange(0, NpcVoices.Count - 1), kind.ToString());
                voices.Add(info.Voice);
                Assert.AreEqual(kind == NpcArchetype.PatrolSkier || kind == NpcArchetype.PatrolSled, info.IsPatrol, kind.ToString());
                Assert.That(info.Size, Is.InRange(0.6f, 1f), kind.ToString());
                Assert.That(info.Wobble, Is.InRange(0f, 1f), kind.ToString());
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

            Assert.AreEqual(NpcVoices.Count, voices.Count, "every voice is heard");
            Assert.GreaterOrEqual(skiers, 2, "some skiers");
            Assert.GreaterOrEqual(NpcArchetypes.Count - skiers, 3, "some boarders, the sledders and the snowmobile");
            Assert.AreEqual(NpcStyle.Snowmobile, NpcArchetypes.Get(NpcArchetype.PatrolSled).Style);
            Assert.Less(NpcArchetypes.Get(NpcArchetype.SchoolKid).Size, 0.8f, "the kid is small");
            Assert.Greater(NpcArchetypes.Get(NpcArchetype.Beginner).Wobble, 0.5f, "the beginner wobbles");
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
            int placed = 1 << (int)NpcArchetype.BusinessMogul | 1 << (int)NpcArchetype.PatrolSkier | 1 << (int)NpcArchetype.PatrolSled;
            for (int busy = 0; busy <= all; busy++)
            {
                var reached = new HashSet<NpcArchetype>();
                for (int r = 0; r <= 60; r++)
                {
                    NpcArchetype pick = NpcArchetypes.Pick(r / 60.0, busy);
                    Assert.That((int)pick, Is.InRange(0, NpcArchetypes.RoamingCount - 1));
                    if (busy != all) Assert.AreEqual(0, busy & (1 << (int)pick), $"busy {busy}: picked {pick}");
                    Assert.AreEqual(pick, NpcArchetypes.Pick(r / 60.0, busy | placed), "the mogul and the patrol on the slope change nothing");
                    reached.Add(pick);
                }

                // Every free character can come up (all of them when none is free), never the mogul or the patrol
                Assert.IsFalse(reached.Contains(NpcArchetype.BusinessMogul), $"busy {busy}: the mogul is never rolled");
                Assert.IsFalse(reached.Contains(NpcArchetype.PatrolSkier) || reached.Contains(NpcArchetype.PatrolSled), $"busy {busy}: nor the patrol");
                for (int i = 0; i < NpcArchetypes.RoamingCount; i++)
                {
                    bool free = (busy & (1 << i)) == 0 || busy == all;
                    Assert.AreEqual(free, reached.Contains((NpcArchetype)i), $"busy {busy}: archetype {i}");
                }
            }

            Assert.AreEqual(NpcArchetype.HotDogger, NpcArchetypes.Pick(-1.0, 0));
            Assert.AreEqual(NpcArchetype.TobogganPair, NpcArchetypes.Pick(2.0, 0));
        }

        [Test]
        public void ThreeOfThem_SitLowOnSleds_EachOnItsOwnKind()
        {
            Assert.AreEqual(NpcStyle.Sled, NpcArchetypes.Get(NpcArchetype.SledKid).Style);
            Assert.AreEqual(NpcStyle.Tube, NpcArchetypes.Get(NpcArchetype.TubeRider).Style);
            Assert.AreEqual(NpcStyle.Toboggan, NpcArchetypes.Get(NpcArchetype.TobogganPair).Style);
            int sledders = 0;
            for (int i = 0; i < NpcArchetypes.Count; i++)
            {
                NpcArchetypeInfo info = NpcArchetypes.Get((NpcArchetype)i);
                if (!info.IsSledder) continue;
                sledders++;
                Assert.IsTrue(info.IsSeated, info.Title);
                Assert.IsFalse(info.IsSkier || info.IsPatrol, info.Title);
                Assert.LessOrEqual(info.Pace, 0.95f, info.Title + " is no racer");
                Assert.LessOrEqual(info.Swing, 4f, info.Title + " hardly steers");
            }
            Assert.AreEqual(3, sledders);
            Assert.IsTrue(NpcArchetypes.Get(NpcArchetype.PatrolSled).IsSeated);
            Assert.IsFalse(NpcArchetypes.Get(NpcArchetype.PatrolSled).IsSledder, "a snowmobile has a throttle");
            Assert.IsFalse(NpcArchetypes.Get(NpcArchetype.PowderBro).IsSeated);
        }

        [Test]
        public void Pick_WithoutSledders_NeverPicksOne_EvenWhenAllTheOthersAreBusy()
        {
            for (int busy = 0; busy < 1 << NpcArchetypes.RoamingCount; busy += 7)
            {
                for (int r = 0; r <= 20; r++) Assert.IsFalse(NpcArchetypes.Get(NpcArchetypes.Pick(r / 20.0, busy, false)).IsSledder, $"busy {busy}");
            }
            var reached = new HashSet<NpcArchetype>();
            for (int r = 0; r <= 60; r++) reached.Add(NpcArchetypes.Pick(r / 60.0, (1 << NpcArchetypes.RoamingCount) - 1, false));
            Assert.AreEqual(NpcArchetypes.RoamingCount - 3, reached.Count, "all the others still come up");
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
