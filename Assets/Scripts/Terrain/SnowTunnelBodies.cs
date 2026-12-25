using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// A stretch of a snow tunnel on its chunk (SnowTunnelArt): the banks, ground that is ridden like snow and turns the nose back
    /// down (SignedDeck, SnowTunnelBank); the wall and the vault, and the hump outside with the rims of its holes, on which nobody is ever hurt (SoftWall);
    /// and the boxes that say who is in there (IndoorZone). All of it is Ground that a search for the mountain looks
    /// through (RoofDeck). Owns its meshes, which go when the chunk destroys it. The inside's one material is made here too.
    /// </summary>
    public class SnowTunnelBodies : MonoBehaviour
    {
        public const string SolidName = "SnowTunnelSolid", BanksName = "SnowTunnelBanks", WallsName = "SnowTunnelWalls", HumpName = "SnowTunnelHump", RoomName = "SnowTunnelRoom";

        private readonly Mesh[] _meshes = new Mesh[3];
        private static Material _material;
        private static Texture2D _colors, _lights;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _material = null;
            _colors = _lights = null;
        }

        #region Solids

        /// <summary>Puts what there is to meet between two course z of a tunnel on a chunk. snow: the chunk's drawn snow (its own heights).</summary>
        public static SnowTunnelBodies Build(in SnowTunnel tunnel, double from, double to, TerrainChunk chunk, double originX, double originZ, Func<double, double, double> snow)
        {
            var root = new GameObject(SolidName);
            var bodies = root.AddComponent<SnowTunnelBodies>();
            chunk.AdoptObject(root, Vector3.zero, Quaternion.identity);

            SnowTunnelArt.Solid solid = SnowTunnelArt.BuildSolid(in tunnel, from, to, originX, originZ, snow);
            GameObject banks = bodies.Stand(0, BanksName, solid.Banks);
            if (banks != null)
            {
                SnowTunnel t = tunnel;
                banks.AddComponent<SignedDeck>();
                banks.AddComponent<SnowTunnelBank>().Middle = t.CentreX;
            }
            GameObject walls = bodies.Stand(1, WallsName, solid.Walls);
            if (walls != null) walls.AddComponent<SoftWall>();
            GameObject hump = bodies.Stand(2, HumpName, solid.Hump);
            if (hump != null)
            {
                hump.AddComponent<SoftWall>();
                hump.AddComponent<SignedDeck>();
            }

            // Only where there is a roof: between the ridges at both ends it is out of doors
            const double Longest = SnowTunnelRoom.Long;
            double end = Math.Min(to, tunnel.EndZ);
            for (double z = Math.Max(from, tunnel.StartZ); z < end - 0.01; z += Longest)
            {
                double next = Math.Min(z + Longest, end);
                bodies.AddRoom(new SnowTunnelRoom(in tunnel, z, next, false, snow), originX, originZ);
                bodies.AddRoom(new SnowTunnelRoom(in tunnel, z, next, true, snow), originX, originZ);
            }
            return bodies;
        }

        /// <summary>The snow over a tunnel through a ridge (SnowTunnelLid), drawn and ridden like the mountain's; the mesh goes with it. Whoever looks for the mountain looks through it, to the floor below.</summary>
        public static GameObject Lid(string name, Mesh mesh, Material snow, int layer)
        {
            var lid = new GameObject(name) { layer = layer };
            lid.AddComponent<SnowTunnelBodies>()._meshes[0] = mesh;
            lid.AddComponent<MeshFilter>().sharedMesh = mesh;
            lid.AddComponent<MeshRenderer>().sharedMaterial = snow;
            lid.AddComponent<MeshCollider>().sharedMesh = mesh;
            lid.AddComponent<SignedDeck>();
            RoofDeck.Mark(lid, 0f);
            return lid;
        }

        private GameObject Stand(int slot, string name, ArtPart part)
        {
            if (part.Vertices.Count == 0) return null;
            var obj = new GameObject(name);
            int ground = LayerMask.NameToLayer("Ground");
            if (ground >= 0) obj.layer = ground;
            obj.transform.SetParent(transform, false);
            RoofDeck.Mark(obj, 0f);
            _meshes[slot] = Weld(name, part);
            obj.AddComponent<MeshCollider>().sharedMesh = _meshes[slot];
            return obj;
        }

        // The corners that triangles share once each and no normals: an eighth of the memory, of which a collider's mesh keeps its copy
        // (it has to stay readable: ArtMeshFactory.BuildMesh)
        private static Mesh Weld(string name, ArtPart part)
        {
            var points = new List<Vector3>();
            var known = new Dictionary<Vector3, int>();
            var triangles = new int[part.Vertices.Count];
            for (int i = 0; i < triangles.Length; i++)
            {
                Vec3 v = part.Vertices[i];
                var at = new Vector3(v.X, v.Y, v.Z);
                if (!known.TryGetValue(at, out int index))
                {
                    known.Add(at, index = points.Count);
                    points.Add(at);
                }
                triangles[i] = index;
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void AddRoom(in SnowTunnelRoom room, double originX, double originZ)
        {
            var obj = new GameObject(RoomName);
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = new Vector3((float)(room.X - originX), (float)room.Floor, (float)(room.Z - originZ));
            obj.transform.localRotation = Quaternion.Euler(0f, (float)room.Yaw, (float)room.Roll);
            var zone = obj.AddComponent<IndoorZone>();
            zone.Kind = IndoorKind.HighRoof;
            zone.Under = UnderKind.SnowTunnel;
            zone.Passage = true;
            zone.Center = new Vector3(0f, (float)(0.5 * (room.Top - SnowTunnelRoom.Under)), 0f);
            zone.Size = new Vector3((float)room.Width, (float)(room.Top + SnowTunnelRoom.Under), (float)room.Length);
            zone.CeilingY = (float)room.Ceiling;
            zone.CeilingGrade = (float)room.Grade;
            zone.Shade = (float)room.Shade;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _meshes.Length; i++) if (_meshes[i] != null) Destroy(_meshes[i]);
        }

        #endregion

        #region The inside's material

        /// <summary>The one material of every tunnel's inside, made on first use from the terrain's plain one.</summary>
        public static Material MaterialOf(Material template)
        {
            if (_material != null) return _material;

            _colors = NewPicture("Snow tunnel colours", false, SnowTunnelPalette.Color);
            // Linear: a material's emission colour is taken as it is written, and so is this
            _lights = NewPicture("Snow tunnel lights", true, SnowTunnelPalette.Light);
            _material = ProceduralRig.CreateMaterial(template, Color.white);
            _material.name = "Snow tunnel";
            ArtMeshFactory.SetTexture(_material, _colors);
            if (_material.HasProperty("_EmissionMap")) _material.SetTexture("_EmissionMap", _lights);
            if (_material.HasProperty("_Smoothness")) _material.SetFloat("_Smoothness", SnowTunnelPalette.Smoothness);
            if (_material.HasProperty("_Metallic")) _material.SetFloat("_Metallic", 0f);
            ProceduralRig.SetEmission(_material, Color.white);
            return _material;
        }

        private static Texture2D NewPicture(string name, bool linear, Func<int, ArtColor> of)
        {
            // Blended between its dots, so that the shades run into one another
            var picture = new Texture2D(SnowTunnelPalette.Size, SnowTunnelPalette.Size, TextureFormat.RGBA32, false, linear)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var dots = new Color32[SnowTunnelPalette.Cells];
            for (int cell = 0; cell < dots.Length; cell++)
            {
                ArtColor c = of(cell);
                dots[cell] = new Color(c.R, c.G, c.B);
            }
            picture.SetPixels32(dots);
            picture.Apply(false, true);
            return picture;
        }

        /// <summary>Gives the part of a tunnel's look that is its inside this material (GroundDetail made it a plain one).</summary>
        public static void Dress(GroundDetail look, Material template)
        {
            Transform inside = look != null ? look.transform.Find(SnowTunnelArt.InsidePart) : null;
            if (inside == null || !inside.TryGetComponent(out MeshRenderer renderer)) return;
            renderer.sharedMaterial = MaterialOf(template);
            // The hump throws the shadow; the wall inside it need not throw it again
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        #endregion
    }
}
