using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Player
{
    /// <summary>
    /// What is seen of the ice giving way (ThinIceWatcher runs it): white stars of cracks by the board, a fixed
    /// number used over and over, then the hole with its splash, the ripples and the pieces bobbing in it. The
    /// models are LakeWaterArt's, made once; nothing is made while riding.
    /// </summary>
    public sealed class ThinIceWater
    {
        private const int Stars = 10;
        private const float StarLift = 0.05f, HoleLift = 0.045f;
        private const float StarGrowSeconds = 0.12f;
        private const float SplashSeconds = 0.75f, RippleSeconds = 1.1f;
        private const int Ripples = 2;

        private readonly TerrainGenerator _terrain;
        private readonly Transform _root;
        private readonly Transform[] _stars = new Transform[Stars];
        private readonly float[] _starSize = new float[Stars], _starAge = new float[Stars];
        private int _nextStar;

        private readonly Transform _hole, _splash;
        private readonly Transform[] _floes = new Transform[LakeWaterArt.FloeVariants];
        private readonly Transform[] _ripples = new Transform[Ripples];
        private float _holeAge;

        /// <summary>True from the moment the ice breaks until it is put away: the hole stays behind the rider.</summary>
        public bool HoleShown => _hole != null && _hole.gameObject.activeSelf;

        /// <summary>The middle of the last hole (world).</summary>
        public Vector3 HoleAt => _hole.position;

        /// <summary>How many crack stars are drawn now.</summary>
        public int StarsShown
        {
            get
            {
                int shown = 0;
                for (int i = 0; i < Stars; i++) if (_stars[i].gameObject.activeSelf) shown++;
                return shown;
            }
        }

        public ThinIceWater(TerrainGenerator terrain)
        {
            _terrain = terrain;
            _root = new GameObject("ThinIceWater").transform;
            for (int i = 0; i < Stars; i++)
            {
                int variant = i % LakeWaterArt.StarVariants;
                _stars[i] = Prop("Crack", "Lake/Star" + variant, () => LakeWaterArt.Star(variant), _root);
            }

            _hole = Prop("Hole", "Lake/Hole", LakeWaterArt.Hole, _root);
            _splash = Prop("Splash", "Lake/Splash", LakeWaterArt.Splash, _hole);
            for (int i = 0; i < _floes.Length; i++)
            {
                int variant = i;
                _floes[i] = Prop("Floe", "Lake/Floe" + variant, () => LakeWaterArt.Floe(variant), _hole);
            }
            for (int i = 0; i < Ripples; i++) _ripples[i] = Prop("Ripple", "Lake/Ripple", LakeWaterArt.Ripple, _hole);
            Clear();
        }

        private Transform Prop(string name, string key, System.Func<ArtModel> build, Transform parent)
        {
            Transform prop = new GameObject(name).transform;
            prop.SetParent(parent, false);
            ParkFeatureBuilder.DrawAsProp(ArtMeshFactory.AttachModel(key, build, prop, _terrain.PlainMaterial), false);
            return prop;
        }

        /// <summary>A star of cracks opens on the ice at (x, z): size is how far its arms reach, in metres.</summary>
        public void Crack(float x, float z, float yaw, float size)
        {
            Transform star = _stars[_nextStar];
            if (!LayOnIce(star, x, z, yaw, StarLift)) return;
            star.localScale = Vector3.one * 0.05f;
            star.gameObject.SetActive(true);
            _starSize[_nextStar] = size;
            _starAge[_nextStar] = 0f;
            _nextStar = (_nextStar + 1) % Stars;
        }

        /// <summary>The ice breaks at (x, z): the hole opens and the water goes up.</summary>
        public void Break(float x, float z)
        {
            for (int i = 0; i < Stars; i++) _stars[i].gameObject.SetActive(false);
            _holeAge = 0f;
            _hole.gameObject.SetActive(LayOnIce(_hole, x, z, 0f, HoleLift));
            Pose();
        }

        /// <summary>Whatever moves goes on by dt seconds.</summary>
        public void Step(float dt)
        {
            for (int i = 0; i < Stars; i++)
            {
                if (_starAge[i] >= StarGrowSeconds || !_stars[i].gameObject.activeSelf) continue;
                _starAge[i] += dt;
                float open = Mathf.Clamp01(_starAge[i] / StarGrowSeconds);
                _stars[i].localScale = Vector3.one * (_starSize[i] * open * (2f - open));
            }

            if (!HoleShown) return;
            _holeAge += dt;
            Pose();
        }

        private void Pose()
        {
            // The splash springs up, hangs a moment and falls back in, spreading as it goes
            float t = Mathf.Clamp01(_holeAge / SplashSeconds);
            bool up = t < 1f;
            if (_splash.gameObject.activeSelf != up) _splash.gameObject.SetActive(up);
            if (up)
            {
                float height = Mathf.Max(0.02f, 1.5f * 4f * t * (1f - t));
                float wide = 0.7f + 0.65f * t;
                _splash.localScale = new Vector3(wide, height, wide);
            }

            float calm = Mathf.Exp(-0.9f * _holeAge);
            for (int i = 0; i < _floes.Length; i++)
            {
                float a = i * 2.2f + 0.6f, bob = Mathf.Sin(_holeAge * 5f + i * 1.7f) * calm;
                float away = Mathf.Lerp(0.75f, 1.12f, Mathf.Clamp01(_holeAge));
                _floes[i].localPosition = new Vector3(Mathf.Sin(a) * away, 0.05f * bob, Mathf.Cos(a) * away);
                _floes[i].localRotation = Quaternion.Euler(13f * bob, i * 70f + 9f * _holeAge * calm, 9f * bob);
            }

            for (int i = 0; i < Ripples; i++)
            {
                float age = _holeAge - 0.2f - i * RippleSeconds * 0.5f;
                float r = age / RippleSeconds;
                bool shown = age >= 0f && _holeAge < 3f && (r - Mathf.Floor(r)) < 0.92f;
                if (_ripples[i].gameObject.activeSelf != shown) _ripples[i].gameObject.SetActive(shown);
                float grow = 0.35f + 1.0f * (r - Mathf.Floor(r));
                _ripples[i].localPosition = new Vector3(0f, 0.012f, 0f);
                _ripples[i].localScale = new Vector3(grow, 1f, grow);
            }
        }

        // Flat on the ice there, as steep as it lies. False where no ground is loaded
        private bool LayOnIce(Transform thing, float x, float z, float yaw, float lift)
        {
            if (!_terrain.TryGetGroundHeight(x, z, out float y)) return false;
            if (!_terrain.TryGetGroundHeight(x, z + 1f, out float down)) down = y;
            Quaternion slope = Quaternion.FromToRotation(Vector3.up, new Vector3(0f, 1f, y - down).normalized);
            thing.SetPositionAndRotation(new Vector3(x, y + lift, z), slope * Quaternion.Euler(0f, yaw, 0f));
            return true;
        }

        /// <summary>All of it out of sight: a new run, the menu, or the lake far behind.</summary>
        public void Clear()
        {
            for (int i = 0; i < Stars; i++) if (_stars[i].gameObject.activeSelf) _stars[i].gameObject.SetActive(false);
            if (_hole.gameObject.activeSelf) _hole.gameObject.SetActive(false);
        }

        /// <summary>The world moved.</summary>
        public void Shift(Vector3 delta)
        {
            if (_root != null) _root.position += delta;
        }

        public void Destroy()
        {
            if (_root != null) Object.Destroy(_root.gameObject);
        }
    }
}
