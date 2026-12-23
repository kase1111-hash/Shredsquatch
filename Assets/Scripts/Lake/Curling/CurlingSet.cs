using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Lake.Curling
{
    /// <summary>
    /// Everything of the curling that is drawn: the sheet with its rings and bunting, the mat and the sign on the
    /// way to it, the six stones, the player's broom, the dots of the way a stone will go, and the Keeper. One set
    /// for the whole mountain, put down on the lake the rider comes to; under its root is the sheet's own space (CurlingRink),
    /// y 0 the playing ice. Nothing solid: a rider goes over and through it all. Nothing allocated a frame.
    /// </summary>
    public sealed class CurlingSet
    {
        /// <summary>The mat, on the snow above the sheet: how far its middle is to the side, where it begins, its size (m).</summary>
        public const float MatAside = 14f, MatFrom = -17f, MatLength = 4f, MatHalfWidth = 3.4f;

        /// <summary>The sign: beside the way down from the mat, never in it.</summary>
        public const float SignAside = 4.1f, SignZ = -6f;

        private const int Dots = 48, DotSides = 6;
        private const float DotApart = 0.5f, DotSize = 0.065f, EndDotSize = 0.2f, DotLift = 0.014f;

        private static readonly Func<ArtModel> BuildSheet = () => CurlingArt.Sheet(CurlingRink.Length, CurlingRink.HalfWidth, CurlingRink.ReleaseZ,
            CurlingRink.TeeZ, CurlingRink.HouseRadius, CurlingRink.SecondRing, CurlingRink.ThirdRing, CurlingRink.Button, CurlingRink.HackZ);
        private static readonly Func<ArtModel> BuildSign = () => CurlingArt.Sign(CurlingText.Sign);
        private static readonly Func<ArtModel> GoldStone = () => CurlingArt.Stone(true, CurlingRink.StoneRadius);
        private static readonly Func<ArtModel> RedStone = () => CurlingArt.Stone(false, CurlingRink.StoneRadius);
        private static readonly Func<ArtModel> GoldBroom = () => CurlingArt.Broom(true, CurlingKeeperPose.BroomBelow);
        private static readonly Func<ArtModel> MatToRight = () => CurlingArt.Mat(MatHalfWidth, MatLength, 1);
        private static readonly Func<ArtModel> MatToLeft = () => CurlingArt.Mat(MatHalfWidth, MatLength, -1);

        private readonly GameObject _root;
        private readonly Transform _matLeft, _matRight, _sign, _broom, _way;
        private readonly Transform[] _stones = new Transform[CurlingRink.Stones];
        private readonly CurlingKeeperBody _keeper;

        private readonly Mesh _wayMesh;
        private readonly Vector3[] _wayPoints = new Vector3[Dots * DotSides];
        private readonly float[] _xs = new float[Dots], _zs = new float[Dots];
        private float _wayAim = float.NaN, _wayShown = -1f;
        private int _wayCurl;

        public CurlingSet(Transform parent, Material template)
        {
            _root = new GameObject("Curling");
            _root.transform.SetParent(parent, false);

            // The sheet, the mat and the sign stand on the lake's ice, a little under the playing ice
            float ice = -CurlingArt.SheetHeight;
            Put("Sheet", "CurlingSheet", BuildSheet, new Vector3(0f, ice, 0f), template);
            _sign = Put("Sign", "CurlingSign", BuildSign, new Vector3(0f, ice, SignZ), template);
            _matLeft = Put("MatLeft", "CurlingMat/left", MatToLeft, new Vector3(0f, ice, MatFrom), template);
            _matRight = Put("MatRight", "CurlingMat/right", MatToRight, new Vector3(0f, ice, MatFrom), template);
            for (int i = 0; i < _stones.Length; i++)
            {
                bool gold = SideOf(i) == CurlingSide.Player;
                _stones[i] = Put("Stone" + i, gold ? "CurlingStone/gold" : "CurlingStone/red", gold ? GoldStone : RedStone, Vector3.zero, template);
            }

            _broom = Put("Broom", "CurlingBroom/gold", GoldBroom, Vector3.zero, template);
            _broom.gameObject.SetActive(false);

            _wayMesh = BuildWay();
            _way = new GameObject("Way").transform;
            _way.SetParent(_root.transform, false);
            _way.gameObject.AddComponent<MeshFilter>().sharedMesh = _wayMesh;
            var line = _way.gameObject.AddComponent<MeshRenderer>();
            line.sharedMaterial = ArtMeshFactory.GetPlainMaterial(CurlingArt.WayDot().Parts[0], template);
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            _way.gameObject.SetActive(false);

            _keeper = new GameObject("Keeper").AddComponent<CurlingKeeperBody>();
            _keeper.transform.SetParent(_root.transform, false);
            _keeper.Build(template);

            _root.SetActive(false);
        }

        public Transform Root => _root.transform;
        public CurlingKeeperBody Keeper => _keeper;
        public bool IsShown => _root.activeSelf;

        /// <summary>Whose stone is thrown at which turn: the Keeper begins.</summary>
        public static CurlingSide SideOf(int stone) => (stone & 1) == 0 ? CurlingSide.Keeper : CurlingSide.Player;

        /// <summary>Put it all down: the sheet's near end in the world, the way it runs, and the side the mat is on.</summary>
        public void Place(Vector3 near, Quaternion along, int apronSide)
        {
            _root.transform.SetPositionAndRotation(near, along);
            Vector3 up = new Vector3(0f, -CurlingArt.SheetHeight, 0f);
            _sign.localPosition = up + new Vector3(apronSide * SignAside, 0f, SignZ);
            _matLeft.localPosition = _matRight.localPosition = up + new Vector3(apronSide * MatAside, 0f, MatFrom);
            _matLeft.gameObject.SetActive(apronSide > 0);
            _matRight.gameObject.SetActive(apronSide < 0);
            _root.SetActive(true);
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
        }

        public void Destroy()
        {
            if (_wayMesh != null) UnityEngine.Object.Destroy(_wayMesh);
            if (_root != null) UnityEngine.Object.Destroy(_root);
        }

        /// <summary>Everything where the game and the stage have it, seconds on from the last time.</summary>
        public void Show(CurlingGame game, CurlingStage stage, float seconds)
        {
            ShowStones(game.Sim, stage);
            ShowBroom(stage);
            ShowWay(game);
            _keeper.Pose(stage, seconds);
        }

        private void ShowStones(CurlingSim sim, CurlingStage stage)
        {
            for (int i = 0; i < _stones.Length; i++)
            {
                Transform stone = _stones[i];
                bool there = true;
                Vector3 at;
                float turned = 0f;
                if (i < sim.Thrown)
                {
                    CurlingStone thrown = sim.Stones[i];
                    there = thrown.InPlay;
                    at = new Vector3(thrown.X, 0f, thrown.Z);
                    turned = thrown.Turned;
                }
                else if (i == sim.Thrown && stage.HasHeldStone)
                {
                    at = new Vector3(stage.HeldStone.X, 0f, stage.HeldStone.Z);
                }
                else
                {
                    // Waiting their turn along the boards, each side's on its own
                    at = new Vector3(SideOf(i) == CurlingSide.Player ? 2.05f : -2.05f, 0f, 0.5f + 0.55f * (i / 2));
                }

                if (stone.gameObject.activeSelf != there) stone.gameObject.SetActive(there);
                if (!there) continue;
                stone.localPosition = at;
                stone.localRotation = Quaternion.Euler(0f, turned * Mathf.Rad2Deg, 0f);
            }
        }

        private void ShowBroom(CurlingStage stage)
        {
            bool shown = stage.BroomOut;
            if (_broom.gameObject.activeSelf != shown) _broom.gameObject.SetActive(shown);
            if (!shown) return;

            // Leant over, its head stays on the ice
            Quaternion lean = Quaternion.AngleAxis(-stage.BroomLean * Mathf.Rad2Deg, Vector3.forward) * Quaternion.AngleAxis(-20f, Vector3.right);
            _broom.localRotation = lean;
            _broom.localPosition = new Vector3(stage.BroomAt.X, stage.BroomAt.Y, stage.BroomAt.Z) + lean * new Vector3(0f, CurlingKeeperPose.BroomBelow, 0f);
        }

        // As much of the way as the level gives away, from the stone on; its very end is a big dot
        private void ShowWay(CurlingGame game)
        {
            bool shown = (game.Phase == CurlingPhase.Aim || game.Phase == CurlingPhase.Weight) && !game.Asking;
            if (_way.gameObject.activeSelf != shown) _way.gameObject.SetActive(shown);
            if (!shown || (game.Aim == _wayAim && game.Curl == _wayCurl && game.Level.LineShown == _wayShown)) return;

            _wayAim = game.Aim;
            _wayCurl = game.Curl;
            _wayShown = game.Level.LineShown;
            int count = CurlingSim.Path(game.Pointed, DotApart, _xs, _zs);
            int drawn = Mathf.CeilToInt(count * _wayShown);
            for (int i = 0; i < Dots; i++)
            {
                float size = i >= drawn ? 0f : i == count - 1 ? EndDotSize : DotSize;
                Vector3 middle = i < drawn ? new Vector3(_xs[i], DotLift, _zs[i]) : Vector3.zero;
                for (int s = 0; s < DotSides; s++)
                {
                    float turn = 2f * Mathf.PI * s / DotSides;
                    // Longer down the sheet than across, for an eye that sees it from so low
                    _wayPoints[i * DotSides + s] = middle + new Vector3(Mathf.Sin(turn) * size, 0f, Mathf.Cos(turn) * size * 1.7f);
                }
            }
            _wayMesh.SetVertices(_wayPoints);
        }

        private static Mesh BuildWay()
        {
            var normals = new Vector3[Dots * DotSides];
            var triangles = new int[Dots * (DotSides - 2) * 3];
            int t = 0;
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            for (int i = 0; i < Dots; i++)
            {
                for (int s = 1; s < DotSides - 1; s++)
                {
                    triangles[t++] = i * DotSides;
                    triangles[t++] = i * DotSides + s;
                    triangles[t++] = i * DotSides + s + 1;
                }
            }

            var mesh = new Mesh { name = "CurlingWay" };
            mesh.MarkDynamic();
            mesh.vertices = new Vector3[Dots * DotSides];
            mesh.normals = normals;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(new Vector3(0f, 0f, 0.5f * CurlingRink.Length), new Vector3(2f * CurlingRink.HalfWidth, 0.2f, CurlingRink.Length));
            return mesh;
        }

        private Transform Put(string name, string key, Func<ArtModel> build, Vector3 at, Material template)
        {
            Transform thing = new GameObject(name).transform;
            thing.SetParent(_root.transform, false);
            thing.localPosition = at;
            ArtMeshFactory.AttachModel(key, build, thing, template);
            return thing;
        }
    }
}
