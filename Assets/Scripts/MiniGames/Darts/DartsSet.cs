using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The darts as they are drawn: the board on the wall and the runner before it, three darts a side, the player's hand,
    /// the ring where it points, and the regular. Its root is the line on the floor, facing the board. Nothing solid.
    /// </summary>
    public sealed class DartsSet : IMiniGameSet
    {
        private static readonly Func<ArtModel> BuildBoard = () => DartsArt.Board(MiniGameText.Name(MiniGameKind.Darts));
        private static readonly Func<ArtModel> BuildRunner = DartsArt.Runner, BuildHand = DartsArt.Hand, BuildAim = DartsArt.Aim, BuildDot = DartsArt.AimDot;
        private static readonly Func<ArtModel> GoldDart = () => DartsArt.Dart(true), RedDart = () => DartsArt.Dart(false);

        // While nobody plays, somebody's last three
        private static readonly DartsHit[] Resting =
        {
            new DartsHit { X = 0.03f, Y = 0.07f }, new DartsHit { X = -0.09f, Y = -0.02f }, new DartsHit { X = 0.05f, Y = -0.11f }
        };

        private const float DotSize = 0.0045f;

        private GameObject _root;
        private Transform _runner, _hand, _held, _ring, _dot;
        private readonly Transform[] _gold = new Transform[DartsGame.Each], _red = new Transform[DartsGame.Each];
        private DartsRegularBody _regular;

        // Seconds since the last dart struck, for its quiver
        private float _struck;
        private int _sticks;

        private void Build()
        {
            Material template = MiniGameModels.Template;
            _root = new GameObject("Darts");
            MiniGameModels.Attach("DartsBoard", BuildBoard, _root.transform, template);
            _runner = MiniGameModels.Attach("DartsRunner", BuildRunner, _root.transform, template);
            _hand = MiniGameModels.Attach("DartsHand", BuildHand, _root.transform, template);
            _held = MiniGameModels.Attach("DartGold", GoldDart, _root.transform, template);
            _ring = MiniGameModels.Attach("DartsAim", BuildAim, _root.transform, template);
            _dot = MiniGameModels.Attach("DartsAimDot", BuildDot, _root.transform, template);
            for (int i = 0; i < DartsGame.Each; i++)
            {
                _gold[i] = MiniGameModels.Attach("DartGold", GoldDart, _root.transform, template);
                _red[i] = MiniGameModels.Attach("DartRed", RedDart, _root.transform, template);
            }
            // Drawn on the board or right before the eye: no shadow of theirs would be right
            NoShadow(_hand);
            NoShadow(_held);
            NoShadow(_ring);
            NoShadow(_dot);

            _regular = new GameObject("Regular").AddComponent<DartsRegularBody>();
            _regular.transform.SetParent(_root.transform, false);
            _regular.Build(template);
        }

        public Transform Root => _root != null ? _root.transform : null;

        /// <summary>The one to beat: null before the first Place.</summary>
        public DartsRegularBody Regular => _regular;

        public void Place(Vector3 at, Quaternion facing, int side)
        {
            if (_root == null) Build();
            _root.transform.SetPositionAndRotation(at, facing);
            // The floor falls down the hill, and so does what lies on it: across the way to the board
            float fall = Mathf.Atan((float)LodgeFloor.TreadGrade) * Mathf.Rad2Deg;
            _runner.localRotation = Quaternion.Euler(0f, 0f, side < 0 ? -fall : fall);
            _regular.Regular.Reset();
            _root.SetActive(true);
            Show(null, 0f);
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
        }

        public void Destroy()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
        }

        public void Show(IMiniGame game, float seconds)
        {
            var darts = game as DartsGame;
            _regular.Pose(darts, seconds);
            if (darts == null)
            {
                On(_hand, false);
                On(_held, false);
                On(_ring, false);
                On(_dot, false);
                for (int i = 0; i < DartsGame.Each; i++)
                {
                    On(_gold[i], false);
                    On(_red[i], true);
                    DartsLook.Stuck(Resting[i], 1f, out Vec3 point, out Vec3 along);
                    Put(_red[i], point, along);
                }
                return;
            }
            ShowHand(darts);
            ShowThrown(darts, seconds);
        }

        private void ShowHand(DartsGame game)
        {
            bool throwing = game.MyTurn && game.Phase != DartsPhase.StepUp && game.Phase != DartsPhase.Total && !game.Over;
            On(_hand, throwing);
            On(_held, throwing && game.Aiming);
            On(_ring, game.Aiming);
            On(_dot, game.Aiming);
            if (!throwing) return;

            DartsLook.Hand(game, out Vec3 point, out Vec3 along, out _);
            Put(_hand, point, along);
            if (!game.Aiming) return;
            Put(_held, point, along);
            // Before the flights of the darts that are in the board already
            Vec3 face = DartsLook.OnFace(game.AimX, game.AimY), before = face + (DartsLook.Eye - face).Normalized() * 0.21f;
            var at = new Vector3(before.X, before.Y, before.Z);
            float near = 1f - 0.21f / (face - DartsLook.Eye).Length, ring = DartsLook.RingRadius(game) * near, dot = DotSize * near;
            _ring.localPosition = _dot.localPosition = at;
            _ring.localScale = new Vector3(ring, ring, ring);
            _dot.localScale = new Vector3(dot, dot, dot);
        }

        private void ShowThrown(DartsGame game, float seconds)
        {
            bool flies = game.Phase == DartsPhase.Flight, cleared = game.Phase == DartsPhase.StepUp && game.InPhase > 0.35f || game.Phase == DartsPhase.Aim && game.Thrown == 0;
            int sticks = flies ? game.Thrown - 1 : game.Thrown;
            _struck = sticks == _sticks ? _struck + seconds : 0f;
            _sticks = sticks;

            Transform[] mine = game.MyTurn ? _gold : _red, others = game.MyTurn ? _red : _gold;
            for (int i = 0; i < DartsGame.Each; i++)
            {
                // The other side's stay in until this turn has begun: whoever comes up to the line pulls them out
                if (cleared || game.Thrown > 0) On(others[i], false);
                bool shown = i < game.Thrown;
                On(mine[i], shown);
                if (!shown) continue;
                Vec3 point, along;
                if (flies && i == game.Thrown - 1) DartsLook.Flying(game, out point, out along);
                else DartsLook.Stuck(game.Hit(i), i == sticks - 1 ? _struck : 1f, out point, out along);
                Put(mine[i], point, along);
            }
        }

        private static void Put(Transform thing, Vec3 point, Vec3 along)
        {
            thing.localPosition = new Vector3(point.X, point.Y, point.Z);
            thing.localRotation = Quaternion.LookRotation(new Vector3(along.X, along.Y, along.Z), Vector3.up);
        }

        private static void On(Transform thing, bool on)
        {
            if (thing.gameObject.activeSelf != on) thing.gameObject.SetActive(on);
        }

        private static void NoShadow(Transform thing)
        {
            var renderer = thing.GetComponent<MeshRenderer>();
            if (renderer == null) return;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
