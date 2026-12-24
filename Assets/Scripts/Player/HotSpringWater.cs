using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Player
{
    /// <summary>
    /// What is seen of a board going through a hot spring (HotSpringWatcher runs it): water thrown up beside it and rings spreading behind it, a
    /// fixed number of each used over and over. The models are the frozen lake's (LakeWaterArt), made once; nothing is made
    /// while riding.
    /// </summary>
    public sealed class HotSpringWater
    {
        private const int Splashes = 5, Rings = 8;
        private const float SplashSeconds = 0.55f, RingSeconds = 1.3f;

        private readonly Transform _root;
        private readonly Transform[] _splashes = new Transform[Splashes], _rings = new Transform[Rings];
        private readonly float[] _splashAge = new float[Splashes], _splashSize = new float[Splashes], _ringAge = new float[Rings];
        private int _nextSplash, _nextRing;

        /// <summary>How many splashes and rings are drawn now.</summary>
        public int Shown
        {
            get
            {
                int shown = 0;
                for (int i = 0; i < Splashes; i++) if (_splashes[i].gameObject.activeSelf) shown++;
                for (int i = 0; i < Rings; i++) if (_rings[i].gameObject.activeSelf) shown++;
                return shown;
            }
        }

        public HotSpringWater(Material plain)
        {
            _root = new GameObject("HotSpringWater").transform;
            for (int i = 0; i < Splashes; i++) _splashes[i] = Prop("Splash", "Lake/Splash", LakeWaterArt.Splash, plain);
            for (int i = 0; i < Rings; i++) _rings[i] = Prop("Ring", "Lake/Ripple", LakeWaterArt.Ripple, plain);
        }

        private Transform Prop(string name, string key, System.Func<ArtModel> build, Material plain)
        {
            Transform prop = new GameObject(name).transform;
            prop.SetParent(_root, false);
            ParkFeatureBuilder.DrawAsProp(ArtMeshFactory.AttachModel(key, build, prop, plain), false);
            prop.gameObject.SetActive(false);
            return prop;
        }

        /// <summary>Water goes up at a point on the surface, size about 0.2 to 1.</summary>
        public void Splash(Vector3 at, float size)
        {
            _splashSize[_nextSplash] = size;
            Start(_splashes, _splashAge, ref _nextSplash, at);
        }

        /// <summary>A ring begins to spread from a point on the surface.</summary>
        public void Ring(Vector3 at) => Start(_rings, _ringAge, ref _nextRing, at);

        private void Start(Transform[] things, float[] ages, ref int next, Vector3 at)
        {
            things[next].SetPositionAndRotation(at, Quaternion.Euler(0f, next * 77f, 0f));
            things[next].localScale = Vector3.one * 0.05f;
            things[next].gameObject.SetActive(true);
            ages[next] = 0f;
            next = (next + 1) % things.Length;
        }

        /// <summary>Whatever moves goes on by dt seconds.</summary>
        public void Step(float dt)
        {
            for (int i = 0; i < Splashes; i++)
            {
                if (!_splashes[i].gameObject.activeSelf) continue;
                _splashAge[i] += dt;
                float t = _splashAge[i] / SplashSeconds;
                if (t >= 1f)
                {
                    _splashes[i].gameObject.SetActive(false);
                    continue;
                }
                float wide = _splashSize[i] * (0.55f + 0.9f * t);
                _splashes[i].localScale = new Vector3(wide, Mathf.Max(0.02f, _splashSize[i] * 1.7f * 4f * t * (1f - t)), wide);
            }

            for (int i = 0; i < Rings; i++)
            {
                if (!_rings[i].gameObject.activeSelf) continue;
                _ringAge[i] += dt;
                float t = _ringAge[i] / RingSeconds;
                if (t >= 1f)
                {
                    _rings[i].gameObject.SetActive(false);
                    continue;
                }
                float grow = 0.3f + 1.3f * t;
                _rings[i].localScale = new Vector3(grow, 1f, grow);
            }
        }

        /// <summary>All of it out of sight: a new run, the menu, or the spring far behind.</summary>
        public void Clear()
        {
            for (int i = 0; i < Splashes; i++) if (_splashes[i].gameObject.activeSelf) _splashes[i].gameObject.SetActive(false);
            for (int i = 0; i < Rings; i++) if (_rings[i].gameObject.activeSelf) _rings[i].gameObject.SetActive(false);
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
