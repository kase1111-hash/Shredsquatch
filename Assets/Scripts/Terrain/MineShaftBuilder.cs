using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Stands one part of a mine shaft (MineShaft) on a terrain chunk: first what is solid of it, the hillock's snow to ride on
    /// (Ground, and a RoofDeck, so that what looks for the mountain looks through it), its walls and roof (tagged Rock, on
    /// Obstacles) and the zones that say what it is under it, then its models on later frames. The component sits on the
    /// part's root and owns the collider's mesh, which goes when the chunk destroys it; GroundDetail owns the drawn ones.
    /// </summary>
    public class MineShaftBuilder : MonoBehaviour
    {
        /// <summary>The outside is a landmark, its tower over the hillock; the inside is seen down the tunnel and from its mouths (m).</summary>
        public const float ShowDistance = 480f, InsideDistance = 260f, LightInsideDistance = 180f;

        public const string RootName = "MineShaft_", SnowName = "MineHillock", SolidName = "MineSolid", ZoneName = "MineZone";

        private Mesh _snow;

        private static readonly List<Vec3> s_skin = new List<Vec3>();
        private static readonly List<MineBox> s_boxes = new List<MineBox>();
        private static readonly List<MineZone> s_zones = new List<MineZone>();

        /// <summary>The solids and the zones of one part, on the chunk in whose frame the shaft was made.</summary>
        public static MineShaftBuilder Begin(MineShaft shaft, int part, TerrainChunk chunk)
        {
            var root = new GameObject(RootName + part);
            root.layer = chunk.gameObject.layer;
            var builder = root.AddComponent<MineShaftBuilder>();
            chunk.AdoptObject(root, Vector3.zero, Quaternion.identity);
            builder.AddSnow(shaft, part);

            s_boxes.Clear();
            shaft.AddSolids(part, s_boxes);
            int layer = LayerMask.NameToLayer("Obstacles");
            for (int i = 0; i < s_boxes.Count; i++) builder.AddBox(s_boxes[i], layer);

            s_zones.Clear();
            shaft.AddZones(part, s_zones);
            for (int i = 0; i < s_zones.Count; i++) builder.AddZone(s_zones[i]);
            return builder;
        }

        /// <summary>One of the part's models. The inside throws no shadow: there is no sun in it.</summary>
        public void Draw(ArtModel model, Material snow, Material plain, bool inside, bool light)
        {
            float far = !inside ? ShowDistance : light ? LightInsideDistance : InsideDistance;
            GroundDetail detail = GroundDetail.Build(model, snow, plain, gameObject.layer, far, !inside);
            if (detail == null) return;

            detail.gameObject.name = model.Name;
            detail.transform.SetParent(transform, false);
        }

        private void AddSnow(MineShaft shaft, int part)
        {
            s_skin.Clear();
            shaft.AddMound(part, s_skin);
            var vertices = new Vector3[s_skin.Count];
            var triangles = new int[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = At(s_skin[i]);
                triangles[i] = i;
            }

            _snow = new Mesh { name = SnowName };
            _snow.vertices = vertices;
            _snow.triangles = triangles;
            _snow.RecalculateBounds();

            var ground = new GameObject(SnowName);
            int layer = LayerMask.NameToLayer("Ground");
            if (layer >= 0) ground.layer = layer;
            ground.transform.SetParent(transform, false);
            ground.AddComponent<MeshCollider>().sharedMesh = _snow;
            RoofDeck.Mark(ground, 0f);
            ground.AddComponent<SignedDeck>();
        }

        private void AddBox(in MineBox box, int layer)
        {
            var solid = new GameObject(SolidName);
            if (layer >= 0) solid.layer = layer;
            solid.tag = "Rock";
            solid.transform.SetParent(transform, false);
            solid.transform.localPosition = At(box.Middle);
            solid.transform.localRotation = Quaternion.Euler(box.Lean, box.Yaw, 0f);
            solid.AddComponent<BoxCollider>().size = At(box.Size);
            solid.AddComponent<LodgeWall>().CrashKmh = box.CrashKmh;
        }

        private void AddZone(in MineZone box)
        {
            var go = new GameObject(ZoneName);
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = At(box.Middle);
            var zone = go.AddComponent<IndoorZone>();
            zone.Kind = IndoorKind.HighRoof;
            zone.Passage = true;
            zone.Under = UnderKind.Mine;
            zone.Size = At(box.Size);
            zone.CeilingY = box.CeilingY - box.Middle.Y;
            zone.CeilingGrade = box.Fall;
            zone.Shade = box.Shade;
        }

        private static Vector3 At(Vec3 v) => new Vector3(v.X, v.Y, v.Z);

        private void OnDestroy()
        {
            if (_snow != null) Destroy(_snow);
        }
    }
}
