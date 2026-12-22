using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Shows a gully's rock only while it can be seen: a ridge as tall as a house stands between one gully
    /// and the next, so from inside the couloir a rider only ever sees their own (CouloirFaces.Shows). On the
    /// rock face's root; only what is drawn goes, never what is solid.
    /// </summary>
    public class CouloirSight : MonoBehaviour
    {
        private const float CheckInterval = 0.3f;

        private int _seed, _cycle, _gully;
        private double _minZ, _maxZ;
        private GameObject _art;
        private Transform _viewer;
        private float _nextCheck;

        /// <summary>Watches over the part of a gully from course z minZ to maxZ, whose drawn rock is this object's GroundDetail child.</summary>
        public void Watch(int seed, int cycle, int gully, double minZ, double maxZ)
        {
            _seed = seed;
            _cycle = cycle;
            _gully = gully;
            _minZ = minZ;
            _maxZ = maxZ;
            Procedural.GroundDetail detail = GetComponentInChildren<Procedural.GroundDetail>(true);
            _art = detail != null ? detail.gameObject : null;
        }

        private void LateUpdate()
        {
            if (_art == null || Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + CheckInterval;

            if (_viewer == null)
            {
                Camera main = Camera.main;
                if (main == null) return;
                _viewer = main.transform;
            }

            Vector3 eye = _viewer.position;
            bool show = CouloirFaces.Shows(_seed, _cycle, _gully, _minZ, _maxZ, eye.x, CourseOrigin.CourseZ(eye.z));
            if (_art.activeSelf != show) _art.SetActive(show);
        }
    }
}
