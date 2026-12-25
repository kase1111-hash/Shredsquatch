using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The ice fishing as it is drawn: the clear ice with its hole, the rack, the stool, the windbreak and the lantern;
    /// the mat and the sign up beside it where a rider comes down; and the rod, the float, the shadows and the fish, which move.
    /// Its root is the hole. Nothing solid.
    /// </summary>
    public sealed class FishingSet : IMiniGameSet
    {
        /// <summary>The mat is this wide to each side (m); the sign stands just below it on the hole's side.</summary>
        private const float MatHalf = 3.4f, SignAside = 6.2f, SignBelow = 2.2f;

        private const int RodPoints = 10, LinePoints = 2;
        private const float RodThick = 0.012f, RodThin = 0.004f, LineThick = 0.0038f;

        private static readonly Func<ArtModel> BuildSite = FishingArt.Site, BuildHandle = FishingArt.Handle, BuildHand = FishingArt.Hand, BuildCrank = FishingArt.Crank,
            BuildCrankHand = FishingArt.CrankHand, BuildFloat = FishingArt.Float, BuildBang = FishingArt.Bang, BuildSplash = FishingArt.Splash, BuildShadow = FishingArt.Shadow;

        // One builder a fish, made once: nothing is made anew when the first of a kind comes out
        private static readonly Func<ArtModel>[] BuildFish = MakeFish();
        private static readonly string[] FishKeys = MakeKeys();

        private GameObject _root;
        private Transform _handle, _hand, _crank, _crankHand, _float, _bang, _splash, _shadow, _around;
        private readonly Transform[] _mats = new Transform[2], _signs = new Transform[2];
        private readonly Transform[] _passers = new Transform[FishingLook.Passers];
        private FishingTube _rod, _line;

        // The fish on the rack and, last, the one in the air: each shows the mesh of its kind
        private readonly Transform[] _fish = new Transform[FishingGame.MostShown + 1];
        private readonly MeshFilter[] _fishMesh = new MeshFilter[FishingGame.MostShown + 1];
        private readonly Mesh[] _kinds = new Mesh[FishingKinds.Count];
        private Material _template;
        private float _idle;

        private static Func<ArtModel>[] MakeFish()
        {
            var all = new Func<ArtModel>[FishingKinds.Count];
            for (int i = 0; i < all.Length; i++)
            {
                var kind = (FishingCatch)i;
                all[i] = () => FishingArt.Fish(kind);
            }
            return all;
        }

        private static string[] MakeKeys()
        {
            var all = new string[FishingKinds.Count];
            for (int i = 0; i < all.Length; i++) all[i] = "Fish/" + (FishingCatch)i;
            return all;
        }

        private void Build()
        {
            _template = MiniGameModels.Template;
            _root = new GameObject("IceFishing");
            Transform root = _root.transform;
            MiniGameModels.Attach("FishingSite", BuildSite, root, _template);
            _handle = MiniGameModels.Attach("FishingHandle", BuildHandle, root, _template);
            _hand = MiniGameModels.Attach("FishingHand", BuildHand, root, _template);
            _crank = MiniGameModels.Attach("FishingCrank", BuildCrank, root, _template);
            _crankHand = MiniGameModels.Attach("FishingCrankHand", BuildCrankHand, root, _template);
            _float = MiniGameModels.Attach("FishingFloat", BuildFloat, root, _template);
            _bang = MiniGameModels.Attach("FishingBang", BuildBang, root, _template);
            _splash = MiniGameModels.Attach("FishingSplash", BuildSplash, root, _template);
            _shadow = MiniGameModels.Attach("FishingShadow", BuildShadow, root, _template);
            for (int i = 0; i < _passers.Length; i++)
            {
                _passers[i] = MiniGameModels.Attach("FishingShadow", BuildShadow, root, _template);
                NoShadow(_passers[i]);
            }
            _rod = new FishingTube("FishingRod", RodPoints, RodThick, RodThin, FishingArt.RodDot(), root, _template);
            _line = new FishingTube("FishingLine", LinePoints, LineThick, LineThick, FishingArt.LineDot(), root, _template);
            for (int i = 0; i < _fish.Length; i++)
            {
                // Any of the kinds to begin with: what hangs there is known when it is caught
                _fish[i] = MiniGameModels.Attach(FishKeys[(int)FishingCatch.Perch], BuildFish[(int)FishingCatch.Perch], root, _template);
                _fishMesh[i] = _fish[i].GetComponent<MeshFilter>();
            }
            _kinds[(int)FishingCatch.Perch] = _fishMesh[0].sharedMesh;

            // Beside the rider's way, and lying on the lake however the hole is turned
            _around = new GameObject("Around").transform;
            _around.SetParent(root, false);
            for (int i = 0; i < 2; i++)
            {
                // To the hole's side: 0 to the right of the mat, 1 to its left
                int toHole = i == 0 ? 1 : -1;
                _mats[i] = MiniGameModels.Attach(i == 0 ? "FishingMat/right" : "FishingMat/left", () => FishingArt.Mat(MatHalf, (float)LakeGamePlace.MatLength, toHole), _around, _template);
                _mats[i].localPosition = new Vector3(-toHole * (float)LakeGamePlace.MatAside, 0f, -(float)LakeGamePlace.MatFromHole);
                _signs[i] = MiniGameModels.Attach(i == 0 ? "FishingSign/right" : "FishingSign/left",
                    () => FishingArt.Sign(MiniGameText.Name(MiniGameKind.IceFishing), toHole), _around, _template);
                _signs[i].localPosition = _mats[i].localPosition + new Vector3(toHole * SignAside, 0f, (float)LakeGamePlace.MatLength + SignBelow);
            }

            // Before the eye, in the air for a moment, or under the ice
            NoShadow(_hand);
            NoShadow(_handle);
            NoShadow(_crank);
            NoShadow(_crankHand);
            NoShadow(_bang);
            NoShadow(_splash);
            NoShadow(_shadow);
        }

        public Transform Root => _root != null ? _root.transform : null;

        public void Place(Vector3 at, Quaternion facing, int side)
        {
            if (_root == null) Build();
            // The lake falls down the hill and not across it, and this looks neither way: it lies on the ice
            Vector3 up = new Vector3(0f, 1f, (float)CourseMap.LakeGrade).normalized;
            _root.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.ProjectOnPlane(facing * Vector3.forward, up), up));
            _around.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, up), up);
            int from = side < 0 ? 0 : 1;
            for (int i = 0; i < 2; i++)
            {
                On(_mats[i], i == from);
                On(_signs[i], i == from);
            }
            _root.SetActive(true);
            Show(null, 0f);
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
        }

        public void Destroy()
        {
            _rod?.Destroy();
            _line?.Destroy();
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
            _rod = _line = null;
        }

        public void Show(IMiniGame game, float seconds)
        {
            if (_root == null) return;
            var fishing = game as FishingGame;
            _idle += seconds;
            ShowRod(fishing);
            ShowWater(fishing);
            ShowFish(fishing);
        }

        private void ShowRod(FishingGame game)
        {
            Vec3[] points = _rod.Points;
            for (int i = 0; i < points.Length; i++) points[i] = FishingLook.Rod(game, i / (float)(points.Length - 1));
            _rod.Bend();
            _line.Points[0] = points[points.Length - 1];
            _line.Points[1] = FishingLook.LineEnd(game);
            _line.Bend();

            Quaternion held = Quaternion.LookRotation(At(FishingLook.RodWay(game)), Vector3.up);
            _handle.localPosition = _hand.localPosition = At(points[0]);
            _handle.localRotation = _hand.localRotation = held;
            bool playing = game != null && !game.Over;
            On(_hand, playing);
            On(_crankHand, playing);
            On(_crank, playing);
            if (!playing) return;

            FishingLook.Crank(game, out Vec3 axle, out Vec3 way, out Vec3 knob);
            _crank.localPosition = At(axle);
            _crank.localRotation = Quaternion.LookRotation(At(FishingLook.CrankFront(game)), At(way));
            _crankHand.localPosition = At(knob);
            _crankHand.localRotation = held;
        }

        private void ShowWater(FishingGame game)
        {
            float clock = game != null ? game.Clock : _idle;
            for (int i = 0; i < _passers.Length; i++)
            {
                FishingLook.Passer(clock, i, out Vec3 at, out float yaw, out float length);
                Swim(_passers[i], length > 0.02f, at, yaw, length);
            }
            bool comes = FishingLook.Shadow(game, out Vec3 there, out float turned, out float grown);
            Swim(_shadow, comes, there, turned, grown);

            bool floats = FishingLook.HasFloat(game);
            On(_float, floats);
            if (floats) _float.localPosition = At(FishingLook.Float(game));

            bool bites = game != null && game.Phase == FishingPhase.Bite;
            On(_bang, bites);
            if (bites) _bang.localPosition = At(FishingLook.Bang(game));

            float splash = FishingLook.Splash(game);
            On(_splash, splash > 0f);
            if (splash <= 0f) return;
            FishingLook.SplashSize(splash, out float wide, out float high);
            _splash.localPosition = new Vector3(0f, FishingLook.ClearY, 0f);
            _splash.localScale = new Vector3(wide, high, wide);
        }

        private static void Swim(Transform shadow, bool seen, Vec3 at, float yaw, float length)
        {
            On(shadow, seen);
            if (!seen) return;
            shadow.localPosition = At(at);
            shadow.localRotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
            shadow.localScale = new Vector3(length, 1f, length);
        }

        private void ShowFish(FishingGame game)
        {
            bool lands = game != null && game.Phase == FishingPhase.Land;
            for (int i = 0; i < FishingGame.MostShown; i++)
            {
                bool hangs = game != null && i < game.Caught && !(lands && i == game.LastHangs);
                On(_fish[i], hangs);
                if (!hangs) continue;
                FishingCaught caught = game.At(i);
                Vec3 mouth = FishingLook.Hangs(i);
                // In the wind
                Fish(i, caught.Fish, caught.Grams, mouth, 0.035f * Mathf.Sin(game.Clock * 1.7f + i * 1.3f));
            }
            On(_fish[FishingGame.MostShown], lands);
            if (!lands) return;
            FishingLook.Landed(game, out Vec3 at, out float sway);
            Fish(FishingGame.MostShown, game.Fish, game.Grams, at, sway);
        }

        private void Fish(int slot, FishingCatch kind, int grams, Vec3 mouth, float sway)
        {
            Mesh mesh = _kinds[(int)kind];
            if (mesh == null)
            {
                // The first of its kind: made now, and kept
                Transform first = MiniGameModels.Attach(FishKeys[(int)kind], BuildFish[(int)kind], _root.transform, _template);
                mesh = _kinds[(int)kind] = first.GetComponent<MeshFilter>().sharedMesh;
                UnityEngine.Object.Destroy(first.gameObject);
            }
            if (_fishMesh[slot].sharedMesh != mesh) _fishMesh[slot].sharedMesh = mesh;
            float length = FishingKinds.Length(kind, grams);
            _fish[slot].localPosition = At(mouth);
            _fish[slot].localRotation = Quaternion.Euler(0f, 0f, -sway * Mathf.Rad2Deg);
            _fish[slot].localScale = new Vector3(length, length, length);
        }

        private static Vector3 At(Vec3 v) => new Vector3(v.X, v.Y, v.Z);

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
