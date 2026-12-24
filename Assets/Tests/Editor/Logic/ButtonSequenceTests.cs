using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The old button sequence: from keys, pad or finger, forgiving of a wrong press at the start, and
    /// forgotten by whoever stops to think.
    /// </summary>
    [TestFixture]
    public class ButtonSequenceTests
    {
        private const SequencePress U = SequencePress.Up, D = SequencePress.Down, L = SequencePress.Left, R = SequencePress.Right,
            B = SequencePress.B, A = SequencePress.A, Key = SequencePress.LetterA;

        private static readonly SequencePress[] Whole = { U, U, D, D, L, R, L, R, B, A };

        private float _now;
        private ButtonSequence _sequence;

        [SetUp]
        public void SetUp()
        {
            _now = 50f;
            _sequence = new ButtonSequence();
        }

        private SequenceStep Go(IEnumerable<SequencePress> presses, float between = 0.2f)
        {
            SequenceStep last = SequenceStep.Nothing;
            foreach (SequencePress press in presses)
            {
                Assert.AreNotEqual(SequenceStep.Done, last, "done before its last press");
                _now += between;
                last = _sequence.Press(press, _now);
            }
            return last;
        }

        [Test]
        public void TheWholeOfIt_IsDone_AndCanBeEnteredAgain()
        {
            Assert.AreEqual(Whole.Length, ButtonSequence.Length);
            Assert.AreEqual(SequenceStep.Done, Go(Whole));
            Assert.AreEqual(0, _sequence.Progress);
            Assert.AreEqual(SequenceStep.Done, Go(Whole));
            Assert.AreEqual(2 * Whole.Length, _sequence.Presses);
        }

        [Test]
        public void OnlyTheLastTwoPressesAreKeptFromAMenu()
        {
            for (int i = 0; i < Whole.Length; i++)
            {
                _now += 0.1f;
                SequenceStep expected = i == 8 ? SequenceStep.NextToLast : i == 9 ? SequenceStep.Done : SequenceStep.Nothing;
                Assert.AreEqual(expected, _sequence.Press(Whole[i], _now), "press " + i);
            }

            // B and A by themselves are a menu's own
            Assert.AreEqual(SequenceStep.Nothing, Go(new[] { B }));
            Assert.AreEqual(SequenceStep.Nothing, Go(new[] { A }));
            Assert.AreEqual(SequenceStep.Nothing, Go(new[] { U, U, D, D, L, R, L, B }));
        }

        [Test]
        public void TheKeyboardsA_IsLeftOrA_AsWanted()
        {
            Assert.AreEqual(SequenceStep.Done, Go(new[] { U, U, D, D, Key, R, Key, R, B, Key }));
            Assert.AreEqual(SequenceStep.Done, Go(new[] { U, U, D, D, L, R, Key, R, B, A }));
            Assert.AreEqual(SequenceStep.Nothing, Go(new[] { U, U, D, D, Key, R, Key, R, Key, B }));

            // The pad's A does not steer
            Assert.AreEqual(SequenceStep.Nothing, Go(new[] { U, U, D, D, A, R, A, R, B, A }));
        }

        [Test]
        public void AWrongPress_CostsNoMoreThanItMust()
        {
            // One up too many still leaves the last two
            Assert.AreEqual(SequenceStep.Done, Go(new[] { U, U, U, D, D, L, R, L, R, B, A }));
            Assert.AreEqual(SequenceStep.Done, Go(new[] { R, D, U, U, U, U, D, D, L, R, L, R, B, A }));

            // Begun again in the middle
            Assert.AreEqual(SequenceStep.Done, Go(new[] { U, U, D, U, U, D, D, L, R, L, R, B, A }));

            // One too many further on spoils it
            Assert.AreEqual(SequenceStep.Nothing, Go(new[] { U, U, D, D, D, L, R, L, R, B, A }));
            Assert.AreEqual(SequenceStep.Nothing, Go(new[] { U, U, D, D, L, R, L, R, A, B }));
        }

        [Test]
        public void StandingStill_ForgetsIt()
        {
            Assert.AreEqual(SequenceStep.Done, Go(Whole, 1.95f), "slow, but never as long as that");
            for (int stop = 1; stop < Whole.Length; stop++)
            {
                for (int i = 0; i < Whole.Length; i++)
                {
                    _now += i == stop ? ButtonSequence.Patience + 0.05f : 0.1f;
                    Assert.AreNotEqual(SequenceStep.Done, _sequence.Press(Whole[i], _now), "after a stop before press " + stop);
                }
            }
        }

        [Test]
        public void TwoInOneFrame_TheWantedOneFirst()
        {
            Go(new[] { U, U, D, D, L });
            _now += 0.1f;
            // A stick pushed to the left that also goes up a little on its way, and the right one with it
            Assert.AreEqual(SequenceStep.Nothing, _sequence.Press(R | L, _now));
            Assert.AreEqual(7, _sequence.Progress);
            _now += 0.1f;
            Assert.AreEqual(SequenceStep.NextToLast, _sequence.Press(R | B, _now));
            _now += 0.1f;
            Assert.AreEqual(SequenceStep.Done, _sequence.Press(A, _now));
            Assert.AreEqual(SequenceStep.Nothing, _sequence.Press(SequencePress.None, _now));
        }

        [Test]
        public void AFinger_SwipesTheWaysAndTapsTheButtons()
        {
            Assert.AreEqual(U, _sequence.Finger(500f, 500f, 510f, 620f));
            Assert.AreEqual(D, _sequence.Finger(500f, 500f, 480f, 420f));
            Assert.AreEqual(L, _sequence.Finger(500f, 500f, 400f, 530f));
            Assert.AreEqual(R, _sequence.Finger(500f, 500f, 560f, 490f));
            Assert.AreEqual(SequencePress.None, _sequence.Finger(500f, 500f, 590f, 580f), "slantwise is no direction");

            var ways = new[] { new[] { 0f, 80f }, new[] { 0f, 80f }, new[] { 0f, -80f }, new[] { 0f, -80f },
                new[] { -80f, 0f }, new[] { 80f, 0f }, new[] { -80f, 0f }, new[] { 80f, 0f }, new[] { 3f, 2f }, new[] { -2f, 4f } };
            SequenceStep last = SequenceStep.Nothing;
            foreach (float[] way in ways)
            {
                _now += 0.5f;
                last = _sequence.Press(_sequence.Finger(300f, 900f, 300f + way[0], 900f + way[1]), _now);
            }
            Assert.AreEqual(SequenceStep.Done, last);
        }
    }
}
