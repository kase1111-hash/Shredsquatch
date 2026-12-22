using System;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Rendering;

namespace Shredsquatch.Player
{
    /// <summary>
    /// A board trail in the picture: TrailPainter works it out, this draws it, in one draw. A plain
    /// class its owner steps once a frame, after the camera has been placed. In world space unless
    /// it is given a space of its own (a stage in a menu); then the frames it is stepped with are in
    /// that space too.
    /// </summary>
    public sealed class TrailFx : IDisposable
    {
        private readonly TrailPainter _painter = new TrailPainter();
        private readonly SoftMeshView _view;
        private readonly Transform _space;
        private readonly bool _light;

        /// <summary>light draws fewer loose bits, for a phone.</summary>
        public TrailFx(int layer, bool light, Transform space = null)
        {
            _light = light;
            _space = space;
            _view = new SoftMeshView("BoardTrail", TrailPainter.MaxVertices, TrailPainter.MaxIndices,
                SoftTrailMaterial.TrailQueue, layer, space);
        }

        /// <summary>Triangles in the picture now.</summary>
        public int Triangles => _view.IsShown ? _view.Mesh.Triangles : 0;

        /// <summary>Whether the board is on the snow and laying more of it.</summary>
        public bool IsLaying => _painter.Path.Laying;

        /// <summary>The way the board has come (for tests).</summary>
        public TrailPath Path => _painter.Path;

        /// <summary>The trail to draw from now on, begun afresh.</summary>
        public void Show(TrailDefinition look)
        {
            _painter.Show(look, _light);
            _view.Hide();
        }

        /// <summary>dt seconds go by (0: it hangs where it is) and it is drawn anew for camera; without one only the time goes by.</summary>
        public void Step(in TrailFrame frame, Camera camera, float dt)
        {
            _painter.Step(frame, dt);
            if (camera == null) return;

            SoftEye eye = SoftMeshView.Eye(camera, _space);
            _view.Mesh.Clear();
            _painter.Draw(_view.Mesh, eye);
            _view.Upload(eye);
        }

        /// <summary>All of it gone at once.</summary>
        public void Clear()
        {
            _painter.Clear();
            _view.Hide();
        }

        /// <summary>The world has moved by delta, and the trail with it.</summary>
        public void Shift(Vector3 delta)
        {
            _painter.Shift(delta.x, delta.y, delta.z);
            _view.Shift(delta);
        }

        public void Dispose() => _view.Dispose();
    }
}
