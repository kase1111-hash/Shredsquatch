using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What goes round every mini game: card, game, question, wait, score, another one, countdown. The game in it is the simplest there is.</summary>
    [TestFixture]
    public class MiniGameSessionTests
    {
        private const float Frame = 1f / 60f;

        /// <summary>Over after so many presses, each seen as the button goes down.</summary>
        private sealed class Presses : IMiniGame
        {
            private readonly int _wanted;
            private bool _held;

            public int Seen, Begun, Drops, Seed;
            public float Seconds;
            public MiniGameInput Last;

            public Presses(MiniGameKind kind, int wanted)
            {
                Kind = kind;
                _wanted = wanted;
            }

            public MiniGameKind Kind { get; }

            public void Begin(Difficulty difficulty, int seed)
            {
                Begun++;
                Seed = seed;
                Seen = 0;
                Seconds = 0f;
                _held = false;
            }

            public void Step(float seconds, in MiniGameInput input)
            {
                Seconds += seconds;
                Last = input;
                if (input.Button && !_held)
                {
                    Seen++;
                    _news |= MiniGameNews.Throw;
                }
                _held = input.Button;
            }

            public void Drop()
            {
                Drops++;
                _held = false;
            }

            public bool Over => Seen >= _wanted;
            public MiniGameResult Result => new MiniGameResult { Kind = Kind, Score = Seen };

            private MiniGameNews _news;

            public MiniGameNews TakeNews()
            {
                MiniGameNews news = _news;
                _news = MiniGameNews.None;
                return news;
            }

            public void Tell(ref MiniGameView view) => view.Headline = "PRESS";

            public void Stage(bool tall, out Vec3 eye, out Vec3 look, out float fieldOfView)
            {
                eye = look = Vec3.Zero;
                fieldOfView = 60f;
            }
        }

        private static MiniGameNews Run(MiniGameSession session, float seconds, bool button = false)
        {
            var input = new MiniGameInput { Button = button, X = 0.5f };
            MiniGameNews news = MiniGameNews.None;
            for (float t = 0f; t < seconds; t += Frame)
            {
                session.Advance(Frame, in input);
                news |= session.TakeNews();
            }
            return news;
        }

        private static MiniGameSession With(params IMiniGame[] games)
        {
            var session = new MiniGameSession();
            session.Begin(Difficulty.Normal, 5, games);
            return session;
        }

        [Test]
        public void ACardFirst_ThenTheGame_ItsScore_AndTheCountdown()
        {
            var game = new Presses(MiniGameKind.IceFishing, 2);
            MiniGameSession session = With(game);
            Assert.AreEqual(MiniGamePhase.Card, session.Phase);
            Assert.AreEqual(MiniGameKind.IceFishing, session.Kind);
            Run(session, 2f, true);
            Assert.AreEqual(0, game.Begun, "nothing runs under the card");
            session.Tell(out MiniGameView view);
            Assert.IsNull(view.Headline);

            session.Play();
            Assert.IsTrue(session.Playing);
            session.Tell(out view);
            Assert.AreEqual("PRESS", view.Headline);

            // The press that started it is still held: no throw, though the direction counts
            Run(session, 0.5f, true);
            Assert.AreEqual(0, game.Seen);
            Assert.AreEqual(0.5f, game.Last.X);
            Assert.IsTrue(game.Last.HeldOver, "but it is told of it");
            Run(session, Frame);
            Assert.IsFalse(game.Last.HeldOver);
            Assert.AreEqual(MiniGameNews.Throw, Run(session, 0.1f, true));
            Run(session, Frame);
            Assert.AreEqual(MiniGameNews.Throw, Run(session, 0.1f, true));

            // It lies still a moment before the score covers it, and hears nothing meanwhile
            Assert.AreEqual(MiniGamePhase.Play, session.Phase);
            Assert.AreEqual(0f, game.Last.X);
            Assert.AreEqual(MiniGameNews.Finished, Run(session, MiniGameSession.SettleSeconds + 0.1f));
            Assert.AreEqual(MiniGamePhase.Result, session.Phase);
            Assert.IsTrue(session.PlayedOut);
            Assert.IsFalse(session.MayGoOn, "one game was all there was");
            Assert.AreEqual(MiniGameNews.None, Run(session, 5f), "paid for once");

            session.Leave();
            var counts = new List<int>();
            int beats = 0;
            for (int i = 0; i < 1000 && session.Phase != MiniGamePhase.Done; i++)
            {
                if (counts.Count == 0 || counts[counts.Count - 1] != session.CountShown) counts.Add(session.CountShown);
                if ((session.TakeNews() & MiniGameNews.Count) != 0) beats++;
                session.Advance(Frame, default);
            }
            CollectionAssert.AreEqual(new[] { 3, 2, 1 }, counts);
            Assert.AreEqual(3, beats);
            Assert.AreEqual(0, session.CountShown);
        }

        [Test]
        public void Leaving_IsAskedInTheMiddleOfAGame_AndNotFromTheCard()
        {
            var game = new Presses(MiniGameKind.Darts, 3);
            MiniGameSession session = With(game);
            session.Leave();
            Assert.AreEqual(MiniGamePhase.Countdown, session.Phase);

            session = With(game);
            session.Play();
            Run(session, Frame);
            Run(session, 0.1f, true);
            Assert.AreEqual(1, game.Seen);
            session.Leave();
            Assert.IsTrue(session.Asking);
            Assert.AreEqual(1, game.Drops, "what was held is put down");
            float before = game.Seconds;
            Run(session, 1f, true);
            Assert.AreEqual(before, game.Seconds, "it all stands still");

            session.Answer(false);
            Run(session, 0.2f, true);
            Assert.AreEqual(1, game.Seen, "the press that answered is no throw");
            Run(session, Frame);
            Run(session, 0.1f, true);
            Assert.AreEqual(2, game.Seen);

            session.Leave();
            session.Leave();
            Assert.IsFalse(session.Asking, "the same key takes the question back");
            session.Leave();
            session.Answer(true);
            Assert.AreEqual(MiniGamePhase.Countdown, session.Phase);
            Assert.IsFalse(session.PlayedOut);
            Assert.AreEqual(MiniGameNews.None, Run(session, 5f) & MiniGameNews.Finished, "leaving pays nothing");
        }

        [Test]
        public void LeavingOnceItIsOver_ShowsTheScore()
        {
            var game = new Presses(MiniGameKind.Darts, 1);
            MiniGameSession session = With(game);
            session.Play();
            Run(session, Frame);
            Run(session, Frame, true);
            Assert.IsTrue(game.Over);
            session.Leave();
            Assert.AreEqual(MiniGamePhase.Result, session.Phase);
            Assert.AreNotEqual(MiniGameNews.None, session.TakeNews() & MiniGameNews.Finished);
        }

        [Test]
        public void LookingAway_HoldsEverything_TheCountdownToo()
        {
            var game = new Presses(MiniGameKind.Darts, 1);
            MiniGameSession session = With(game);
            session.Play();
            Run(session, Frame);
            session.Wait(true);
            Run(session, 3f, true);
            Assert.AreEqual(0, game.Seen);
            Assert.IsFalse(session.Playing);
            session.Wait(false);
            Run(session, 0.3f, true);
            Assert.AreEqual(0, game.Seen, "the tap that came back is no throw");

            session.Leave();
            session.Answer(true);
            session.Wait(true);
            Run(session, 10f);
            Assert.AreEqual(3, session.CountShown);
            session.Wait(false);
            Run(session, 3f);
            Assert.AreEqual(MiniGamePhase.Done, session.Phase);
            session.Wait(true);
            Assert.IsFalse(session.Waiting, "there is nothing left to wait with");
        }

        [Test]
        public void ThreeGames_OnePickedAfterTheOther()
        {
            var darts = new Presses(MiniGameKind.Darts, 1);
            var toast = new Presses(MiniGameKind.Marshmallow, 1);
            var pucks = new Presses(MiniGameKind.Shuffleboard, 1);
            MiniGameSession session = With(darts, null, toast, pucks);
            Assert.AreEqual(3, session.Offered.Count);
            session.Pick(7);
            Assert.AreEqual(0, session.Picked);
            session.Pick(1);
            Assert.AreSame(toast, session.Game);

            var played = new List<MiniGameKind>();
            for (int i = 0; i < 3; i++)
            {
                session.Play();
                played.Add(session.Kind);
                session.Pick(0);
                Assert.AreEqual(played[i], session.Kind, "not while it is on");
                Run(session, Frame);
                Run(session, Frame, true);
                Run(session, 2f);
                Assert.AreEqual(MiniGamePhase.Result, session.Phase);
                Assert.AreEqual(i < 2, session.MayGoOn);
                session.Another();
            }
            CollectionAssert.AreEqual(new[] { MiniGameKind.Marshmallow, MiniGameKind.Darts, MiniGameKind.Shuffleboard }, played);
            Assert.AreEqual(MiniGamePhase.Result, session.Phase, "nothing else to play");
            Assert.AreNotEqual(darts.Seed, pucks.Seed, "each has its own luck");
            Assert.AreEqual(1, darts.Begun);

            session.Clear();
            Assert.AreEqual(MiniGamePhase.Done, session.Phase);
            Assert.IsNull(session.Game);
            Assert.AreEqual(MiniGameKind.None, session.Kind);
            Assert.AreEqual(MiniGamePhase.Done, With().Phase, "nothing offered, nothing asked");
        }

        [Test]
        public void ALongFrame_IsStillOneStep_AndNoTimeIsNone()
        {
            var game = new Presses(MiniGameKind.Darts, 9);
            MiniGameSession session = With(game);
            session.Play();
            session.Advance(0f, default);
            session.Advance(float.NaN, default);
            session.Advance(-1f, default);
            Assert.AreEqual(0f, game.Seconds);
            session.Advance(4f, default);
            Assert.AreEqual(4f, game.Seconds);
        }
    }
}
