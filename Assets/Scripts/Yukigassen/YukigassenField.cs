using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Yukigassen
{
    /// <summary>
    /// What a snow gauntlet is built of, one set of it, stood on the ice of whichever river the rider is on: the two gates, the forts, the
    /// lanterns and flags along the lane, and the snowballs in the air. All of it is drawn with the light show's one material, so
    /// it shines and glows as that does. Nothing of it is solid: a wall is ridden through (YukigassenSim), and only holds a throw up
    /// (YukigassenWall). Made a piece at a time while the rider is still far off, and let go when the river is behind them.
    /// </summary>
    public sealed class YukigassenField
    {
        /// <summary>The lane's edges stand this far out (m).</summary>
        private const float LaneOut = 6.7f;

        private const int LanePieces = (int)(YukigassenLayout.Length / YukigassenArt.LanePiece);

        // A ball's shadow by its height over the ice: how wide from and to (m), and at what height it is as small as it gets
        private const float ShadowWide = 0.62f, ShadowSmall = 0.34f, ShadowHigh = 3f;

        // The meshes, in the order they are made: the gates, the lane, the forts by shape and side, the rubble by side, balls by side, those held, the shadow
        private const int StartGate = 0, FinishGate = 1, LaneEdge = 2, FirstFort = 3, FirstRubble = FirstFort + YukigassenLayout.Shapes * 2, FirstBall = FirstRubble + 2,
            FirstHeld = FirstBall + 2, Shadow = FirstHeld + 2, Kinds = Shadow + 1;

        private readonly LightShowModel[] _models = new LightShowModel[Kinds];
        private readonly Mesh[] _meshes = new Mesh[Kinds];
        private readonly Transform _parent;
        private readonly Material _material;
        private readonly bool _light, _shadows;

        private Transform _root;
        private readonly GameObject[] _forts = new GameObject[YukigassenLayout.Forts], _rubble = new GameObject[YukigassenLayout.Forts];
        private readonly Transform[] _balls = new Transform[YukigassenSim.MostBalls * 2], _ballShadows = new Transform[YukigassenSim.MostBalls];
        private YukigassenLayout _layout;
        private int _next, _stood;

        public YukigassenField(Transform parent, Material material, bool light, bool shadows)
        {
            _parent = parent;
            _material = material;
            _light = light;
            _shadows = shadows;
        }

        /// <summary>All of it is there.</summary>
        public bool IsReady { get; private set; }

        public bool IsShown => _root != null && _root.gameObject.activeSelf;

        /// <summary>A place of the gauntlet's own measure in the world: h metres over the ice.</summary>
        public Vector3 At(float u, float w, float h) => _root.position + new Vector3(u, h - YukigassenLayout.Fall * w, w);

        /// <summary>The snowball somebody of that side holds.</summary>
        public Mesh Held(int side) => _meshes[FirstHeld + (side < 0 ? 0 : 1)];

        public Material Material => _material;

        #region Building

        /// <summary>One more piece of it for this layout: a mesh, or something stood up. IsReady when it was the last.</summary>
        public void Build(YukigassenLayout layout)
        {
            if (IsReady) return;
            if (_next < Kinds)
            {
                _models[_next] = Model(_next);
                _meshes[_next] = ArtMeshFactory.BuildMesh("Gauntlet_" + _next, LightShowArt.AsArt("Gauntlet", _models[_next]).Parts[0]);
                _next++;
                return;
            }
            if (_root == null)
            {
                _root = new GameObject("SnowGauntlet").transform;
                _root.SetParent(_parent, false);
                _root.gameObject.SetActive(false);
                _layout = layout;
                Stand("StartGate", StartGate, 0f, 0f, _shadows);
                Stand("FinishGate", FinishGate, 0f, YukigassenLayout.Length, _shadows);
                for (int i = 0; i < LanePieces; i++) Stand("Lane", LaneEdge, 0f, (i + 0.5f) * YukigassenArt.LanePiece, false);
                return;
            }
            if (_stood < YukigassenLayout.Forts)
            {
                StandFort(_stood++);
                return;
            }
            for (int i = 0; i < _ballShadows.Length; i++)
            {
                _balls[i * 2] = Drawn("RedSnowball", FirstBall, false);
                _balls[i * 2 + 1] = Drawn("BlueSnowball", FirstBall + 1, false);
                _ballShadows[i] = Drawn("SnowballShadow", Shadow, false);
            }
            IsReady = true;
        }

        private LightShowModel Model(int kind)
        {
            const float fall = YukigassenLayout.Fall;
            if (kind == StartGate || kind == FinishGate) return YukigassenArt.Gate(kind == FinishGate, fall, _light);
            if (kind == LaneEdge) return YukigassenArt.Lane(LaneOut, fall, _light);
            if (kind < FirstRubble)
            {
                int shape = (kind - FirstFort) / 2, side = SideOf(kind - FirstFort);
                return YukigassenArt.Fort(shape, side, YukigassenLayout.Turned(shape, side), fall, _light);
            }
            // Turned as the middle one of the shapes is
            if (kind < FirstBall) return YukigassenArt.Rubble(SideOf(kind - FirstRubble), YukigassenLayout.Turned(1, SideOf(kind - FirstRubble)), fall, _light);
            if (kind < FirstHeld) return YukigassenArt.Ball(SideOf(kind - FirstBall));
            return kind < Shadow ? YukigassenArt.Held(SideOf(kind - FirstHeld)) : YukigassenArt.Shadow(fall);
        }

        private static int SideOf(int i) => i % 2 == 0 ? -1 : 1;

        private void StandFort(int f)
        {
            YukigassenFort fort = _layout.Fort[f];
            int side = fort.Side < 0 ? 0 : 1;
            _forts[f] = Stand("SnowFort", FirstFort + fort.Shape * 2 + side, fort.U, fort.W, _shadows);
            _rubble[f] = Stand("BrokenFort", FirstRubble + side, fort.U, fort.W, false);
            _rubble[f].SetActive(false);

            // What a throw breaks on: thin, as high as the wall, and a trigger, so that nobody is ever stopped by it
            var wall = new GameObject("SnowWall");
            wall.transform.SetParent(_forts[f].transform, false);
            wall.transform.localRotation = Quaternion.Euler(0f, fort.Yaw * Mathf.Rad2Deg, 0f);
            BoxCollider box = wall.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(YukigassenLayout.WallHalf * 2f, YukigassenLayout.WallHigh, 0.5f);
            box.center = new Vector3(0f, YukigassenLayout.WallHigh * 0.5f, 0.1f);
            wall.AddComponent<YukigassenWall>();
        }

        private GameObject Stand(string name, int kind, float u, float w, bool shadows)
        {
            Transform piece = Drawn(name, kind, shadows);
            piece.localPosition = new Vector3(u, -YukigassenLayout.Fall * w, w);
            ShowLamp[] lamps = _models[kind].Lamps;
            if (lamps.Length > 0)
            {
                LightShowGlowSource.Add(piece.gameObject, new List<ShowLamp>(lamps));
            }
            piece.gameObject.SetActive(true);
            return piece.gameObject;
        }

        private Transform Drawn(string name, int kind, bool shadows)
        {
            var piece = new GameObject(name);
            piece.SetActive(false);
            piece.transform.SetParent(_root, false);
            piece.AddComponent<MeshFilter>().sharedMesh = _meshes[kind];
            MeshRenderer renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return piece.transform;
        }

        #endregion

        /// <summary>Stand all of it on the ice, its start line's middle at origin, for a new game: every wall whole.</summary>
        public void Place(Vector3 origin)
        {
            _root.position = origin;
            for (int f = 0; f < _forts.Length; f++) SetWall(f, true);
            HideBalls();
            _root.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (IsShown) _root.gameObject.SetActive(false);
        }

        /// <summary>The ice is a little off where it was thought to be before it was built.</summary>
        public void Settle(Vector3 origin)
        {
            if ((_root.position - origin).sqrMagnitude > 1e-4f) _root.position = origin;
        }

        /// <summary>The world moved.</summary>
        public void Shift(Vector3 delta)
        {
            if (_root != null) _root.position += delta;
        }

        /// <summary>A fort's wall, whole or ridden down.</summary>
        public void SetWall(int fort, bool whole)
        {
            if (_forts[fort].activeSelf != whole) _forts[fort].SetActive(whole);
            if (_rubble[fort].activeSelf == whole) _rubble[fort].SetActive(!whole);
        }

        #region Snowballs

        /// <summary>Every ball in the air where it is, its tail along its way and its shadow on the snow under it.</summary>
        public void Show(YukigassenBall[] balls)
        {
            for (int i = 0; i < _ballShadows.Length; i++)
            {
                ref YukigassenBall ball = ref balls[i];
                Transform red = _balls[i * 2], blue = _balls[i * 2 + 1], shown = ball.Side < 0 ? red : blue, other = ball.Side < 0 ? blue : red;
                Set(other, false);
                Set(shown, ball.Live);
                Set(_ballShadows[i], ball.Live);
                if (!ball.Live) continue;

                const float fall = YukigassenLayout.Fall;
                shown.localPosition = new Vector3(ball.U, ball.H - fall * ball.W, ball.W);
                var way = new Vector3(ball.VU, ball.VH - fall * ball.VW, ball.VW);
                if (way.sqrMagnitude > 0.01f) shown.localRotation = Quaternion.LookRotation(way, Vector3.up);
                // The tail comes out of the hand with the ball
                shown.localScale = new Vector3(1f, 1f, Mathf.Clamp(ball.Age * 8f, 0.25f, 1f));
                float wide = Mathf.Lerp(ShadowWide, ShadowSmall, ball.H / ShadowHigh);
                _ballShadows[i].localPosition = new Vector3(ball.U, 0.04f - fall * ball.W, ball.W);
                _ballShadows[i].localScale = new Vector3(wide, wide, wide);
            }
        }

        public void HideBalls()
        {
            for (int i = 0; i < _balls.Length; i++) Set(_balls[i], false);
            for (int i = 0; i < _ballShadows.Length; i++) Set(_ballShadows[i], false);
        }

        private static void Set(Transform piece, bool shown)
        {
            if (piece != null && piece.gameObject.activeSelf != shown) piece.gameObject.SetActive(shown);
        }

        #endregion

        /// <summary>The river is behind the rider: all of it goes.</summary>
        public void Release()
        {
            IsReady = false;
            if (_root != null) Drop(_root.gameObject);
            _root = null;
            for (int i = 0; i < Kinds; i++)
            {
                if (_meshes[i] != null) Drop(_meshes[i]);
                _meshes[i] = null;
                _models[i] = null;
            }
            _next = _stood = 0;
        }

        private static void Drop(Object thing)
        {
            if (Application.isPlaying) Object.Destroy(thing);
            else Object.DestroyImmediate(thing);
        }
    }
}
