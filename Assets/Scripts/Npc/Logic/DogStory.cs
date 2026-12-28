using System;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// The story of Chris and the dog: what he says in the lodge's hall, on which rug a rider has to stop to hear it, and the
    /// words when the dog has been found. How far the story is, is saved with the rider (DogStorySteps). Engine-free.
    /// </summary>
    public static class DogStory
    {
        /// <summary>What Chris says to whoever stops by him, one after the other, until the dog has been found.</summary>
        public const string First = "I think I hit a dog on the slopes today.", Second = "Wish I knew if it was OK or not.";

        /// <summary>And from then on.</summary>
        public const string Thanks = "The dog's OK! Oh, thank you so much!";

        /// <summary>The second of the two comes this long after the first, and each stays up so long (s).</summary>
        public const float Between = 3f, Seconds = 2.8f;

        /// <summary>He is not asked twice by a rider who only slides off the rug's edge and back on (s).</summary>
        public const float Again = 8f;

        /// <summary>On the HUD when the dog has been found, one after the other, and how long the first stays up (s).</summary>
        public const string Found = "YOU FOUND CHRIS'S DOG!", Opened = "DOGSLED RACING IS OPEN";
        public const float FoundSeconds = 3.5f;

        /// <summary>Where Chris stands in the lodge's plan, by the wall of the hall below the lobby: across it and down it (m), not mirrored.</summary>
        public const double ChrisX = -9.6, ChrisV = 160;

        /// <summary>The old rug before him. Nobody else stands on it (LodgePeopleLayout).</summary>
        public const double RugX0 = LodgePlan.OldRugX0, RugX1 = LodgePlan.OldRugX1, RugV0 = LodgePlan.OldRugV0, RugV1 = LodgePlan.OldRugV1;

        /// <summary>Whether a rider at (x, z) is on the rug before a Chris who stands at (chrisX, chrisZ), all on the course.</summary>
        public static bool OnRug(double chrisX, double chrisZ, double x, double z)
        {
            // He is on the lane's left, or on its right in a mirrored lodge
            double lane = CourseMap.LodgeLane(chrisX), side = chrisX < lane ? 1 : -1;
            double across = (x - lane) * side, down = z - chrisZ + ChrisV;
            return across >= RugX0 && across <= RugX1 && down >= RugV0 && down <= RugV1;
        }
    }

    /// <summary>Whose turn it is to say what while a rider is on Chris's rug: he tells it once to each visit. No engine.</summary>
    public sealed class DogStoryTeller
    {
        private bool _told, _more;
        private float _moreAt, _restsUntil;

        public DogStoryTeller() => Reset();

        public void Reset()
        {
            _told = _more = false;
            _moreAt = 0f;
            _restsUntil = float.NegativeInfinity;
        }

        /// <summary>
        /// Once a frame while he is free to talk; null, or what he says now. on: the rider is on the rug; slowly: and slow
        /// enough to be asking; step: how far the story is (DogStorySteps).
        /// </summary>
        public string Step(bool on, bool slowly, int step, float now)
        {
            // Begun, it is told to the end, also after a rider who has moved on
            if (_more)
            {
                if (now < _moreAt) return null;
                _more = false;
                // Not when something came between that took him longer (somebody rode into him)
                if (now < _moreAt + DogStory.Between) return DogStory.Second;
            }
            if (!on) _told = false;
            if (!on || !slowly || _told || now < _restsUntil) return null;

            _told = true;
            _restsUntil = now + DogStory.Again;
            if (step >= DogStorySteps.Found) return DogStory.Thanks;
            _more = true;
            _moreAt = now + DogStory.Between;
            return DogStory.First;
        }
    }
}
