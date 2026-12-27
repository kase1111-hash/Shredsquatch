using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Lake
{
    /// <summary>
    /// The rink a hockey game is played on: the snow heaped round it, its lines, two solid goals, the scoreboard and
    /// the puck. One set, laid on the ice of whichever lake the rider is on. The lake's ice is one flat plane, so it
    /// is one flat thing. Only the goals and the board are run into.
    /// </summary>
    public sealed class HockeyRink
    {
        // Slower than this the puck has no streak; and how many metres of it a metre a second makes
        private const float StreakFrom = 5f, StreakShare = 0.13f, StreakMost = 3f;

        private readonly Transform _root, _board, _puck, _streak;
        private readonly Transform _red, _blue;
        private readonly Material _template;
        private readonly GameObject[] _redDigits = new GameObject[10], _blueDigits = new GameObject[10];
        private int _redShown = -1, _blueShown = -1;

        public HockeyRink(Transform parent, Material template)
        {
            _template = template;
            _root = Child("HockeyRink", parent);
            ParkFeatureBuilder.DrawAsProp(ArtMeshFactory.AttachModel("Rink/Ice", RinkArt.Rink, _root, template), false);
            for (int end = -1; end <= 1; end += 2)
            {
                Solid(_root, "HockeyGoal", new Vector3(0f, HockeyRules.GoalHeight * 0.5f, end * (HockeyRules.GoalLine + HockeyRules.GoalDepth * 0.5f)),
                    new Vector3(HockeyRules.GoalHalfWidth * 2f + 0.1f, HockeyRules.GoalHeight, HockeyRules.GoalDepth));
            }

            _board = Child("Scoreboard", _root);
            ParkFeatureBuilder.DrawAsProp(ArtMeshFactory.AttachModel("Rink/Scoreboard", RinkArt.Scoreboard, _board, template), true);
            const float height = RinkArt.BoardY + RinkArt.BoardHeight * 0.5f;
            Solid(_board, "ScoreboardPosts", new Vector3(0f, height * 0.5f, 0.06f), new Vector3(RinkArt.BoardWidth, height, 0.25f));
            _red = Child("Red", _board);
            _red.localPosition = new Vector3(-RinkArt.DigitX, RinkArt.DigitY, RinkArt.TextZ);
            _blue = Child("Blue", _board);
            _blue.localPosition = new Vector3(RinkArt.DigitX, RinkArt.DigitY, RinkArt.TextZ);

            _puck = Child("Puck", _root);
            ParkFeatureBuilder.DrawAsProp(ArtMeshFactory.AttachModel("Rink/Puck", RinkArt.Puck, _puck, template), false);
            _streak = Child("PuckStreak", _root);
            ParkFeatureBuilder.DrawAsProp(ArtMeshFactory.AttachModel("Rink/Streak", RinkArt.Streak, _streak, template), false);
            _root.gameObject.SetActive(false);
        }

        private static Transform Child(string name, Transform parent)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        // Run into from any side; its top can be landed on
        private static void Solid(Transform parent, string name, Vector3 centre, Vector3 size)
        {
            Transform solid = Child(name, parent);
            solid.gameObject.layer = StructureBuilder.ObstaclesLayer;
            solid.gameObject.tag = "Rock";
            solid.localPosition = centre;
            solid.gameObject.AddComponent<BoxCollider>().size = size;
            solid.gameObject.AddComponent<RidableTop>();
        }

        public bool IsShown => _root.gameObject.activeSelf;

        /// <summary>The middle of the ice, in the world.</summary>
        public Vector3 Position => _root.position;

        /// <summary>Where the puck is, in the world.</summary>
        public Vector3 PuckPosition => _puck.position;

        /// <summary>
        /// Lay it on the ice, its middle at centre, tipped down the hill with it (radians); the scoreboard on the side
        /// boardSide says (+1 to +x).
        /// </summary>
        public void Place(Vector3 centre, float tip, float boardSide)
        {
            _root.SetPositionAndRotation(centre, Quaternion.Euler(tip * Mathf.Rad2Deg, 0f, 0f));
            _board.localPosition = new Vector3(boardSide * (HockeyRules.HalfWidth + HockeyRules.BoardOut), 0f, HockeyRules.BoardAlong);
            // Turned a little toward those who come down the lake beside the rink
            _board.localRotation = Quaternion.Euler(0f, boardSide * 14f, 0f);
            _root.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (_root.gameObject.activeSelf) _root.gameObject.SetActive(false);
        }

        /// <summary>Show the game as it stands.</summary>
        public void Show(HockeySim game)
        {
            Puck(game.PuckX, game.PuckZ, game.PuckVX, game.PuckVZ, game.Carrier < 0 && !game.PuckInNet, true);
            Score(_red, _redDigits, game.Red, ref _redShown);
            Score(_blue, _blueDigits, game.Blue, ref _blueShown);
        }

        /// <summary>Nobody is playing: the puck lies in the middle, the board says nothing each.</summary>
        public void ShowEmpty()
        {
            Puck(0f, 0f, 0f, 0f, false, false);
            Score(_red, _redDigits, 0, ref _redShown);
            Score(_blue, _blueDigits, 0, ref _blueShown);
        }

        private void Puck(float x, float z, float vx, float vz, bool loose, bool shown)
        {
            _puck.localPosition = new Vector3(x, 0f, z);
            if (_puck.gameObject.activeSelf != shown) _puck.gameObject.SetActive(shown);
            float speed = Mathf.Sqrt(vx * vx + vz * vz);
            bool fast = shown && loose && speed > StreakFrom;
            if (_streak.gameObject.activeSelf != fast) _streak.gameObject.SetActive(fast);
            if (!fast) return;
            _streak.localPosition = new Vector3(x, 0f, z);
            _streak.localRotation = Quaternion.Euler(0f, Mathf.Atan2(vx, vz) * Mathf.Rad2Deg, 0f);
            _streak.localScale = new Vector3(1f, 1f, Mathf.Min(StreakMost, speed * StreakShare));
        }

        private void Score(Transform at, GameObject[] digits, int number, ref int shown)
        {
            number = Mathf.Clamp(number, 0, 9);
            if (number == shown) return;
            if (shown >= 0 && digits[shown] != null) digits[shown].SetActive(false);
            shown = number;
            if (digits[number] == null)
            {
                Transform digit = Child("Digit" + number, at);
                ParkFeatureBuilder.DrawAsProp(ArtMeshFactory.AttachModel("Rink/Digit/" + number, () => RinkArt.Digit(number), digit, _template), false);
                digits[number] = digit.gameObject;
            }
            digits[number].SetActive(true);
        }

        /// <summary>The world moved.</summary>
        public void Shift(Vector3 delta)
        {
            _root.position += delta;
        }
    }
}
