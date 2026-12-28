using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The race's gate: two striped posts and the cloth between them. At the first river it stands before the teams; at every one after that right on
    /// the line that ends the lap. One, moved from river to river.
    /// </summary>
    internal sealed class DogRaceGate
    {
        private const float HangsBelow = 0.25f;

        private readonly ShowThing _inner, _outer, _cloth;
        private readonly Transform _root;

        public DogRaceGate(Transform parent, Material material, bool light, bool shadows)
        {
            _root = new GameObject("Dogsled race gate").transform;
            _root.SetParent(parent, false);
            LightShowModel post = SledCampArt.GatePost(light);
            _inner = new ShowThing("Gate post", _root, post, material, shadows);
            _outer = new ShowThing("Gate post", _root, post, material, shadows);
            foreach (ShowThing one in new[] { _inner, _outer }) one.Solid(new Vector3(0f, 2f, 0f), new Vector3(0.34f, 5f, 0.34f));
            _cloth = new ShowThing("Gate cloth", _root, SledCampArt.GateCloth(DogRaceText.StartTitle, (float)(DogRaceStart.GateOuter - DogRaceStart.GateInner) * 0.5f, light), material, false);
        }

        public bool Stands { get; private set; }
        public int Cycle { get; private set; }

        /// <summary>Put it up at a river, its middle at course x, z (DogRaceStart.GateAt). False while the snow is not there.</summary>
        public bool Stand(TerrainGenerator terrain, in DogRacePlace place, double middleX, double courseZ)
        {
            _root.position = Vector3.zero;
            float z = CourseOrigin.WorldZ(courseZ), half = (float)(DogRaceStart.GateOuter - DogRaceStart.GateInner) * 0.5f, inner = (float)middleX - half, outer = (float)middleX + half;
            if (!ShowThing.TrySnow(terrain, inner, z, 0.8f, out Vector3 a, out Vector3 upA) || !ShowThing.TrySnow(terrain, outer, z, 0.8f, out Vector3 b, out Vector3 upB))
            {
                Hide();
                return false;
            }
            _inner.Stand(a, Quaternion.identity, upA);
            _outer.Stand(b, Quaternion.identity, upB);

            // The cloth goes from post to post, whichever of them stands higher: its words are read from up the hill
            Vector3 across = a.x < b.x ? b - a : a - b, middle = (a + b) * 0.5f + Vector3.up * (SledCampArt.GateHeight - HangsBelow);
            _cloth.Stand(middle, Quaternion.LookRotation(Vector3.forward, Vector3.Cross(Vector3.forward, across).normalized), Vector3.up);
            Stands = true;
            Cycle = place.Cycle;
            return true;
        }

        public void Hide()
        {
            Stands = false;
            _inner.Show(false);
            _outer.Show(false);
            _cloth.Show(false);
        }

        /// <summary>The world moved (CourseOrigin.Shifted).</summary>
        public void Shift(Vector3 delta) => _root.position += delta;

        public void Clear()
        {
            _inner.Clear();
            _outer.Clear();
            _cloth.Clear();
        }
    }
}
