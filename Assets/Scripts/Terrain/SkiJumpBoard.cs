using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The lamps of a ski jump's board: two sheets on its gantry, the upper field and the running line (SkiJumpScreen). All boards
    /// there are show the same two pictures, each on a material of its own, which SkiJumpDirector writes; the line runs by
    /// moving its picture over the sheet. The pictures are made with the first board and go with the last one. Only the box's
    /// front has lamps. It shines by day as well: it is no lamp of the town's, which go out in the morning.
    /// </summary>
    public sealed class SkiJumpBoard : MonoBehaviour
    {
        // The upper field and the line
        private const int Fields = 2;
        private static readonly Material[] Materials = new Material[Fields];
        private static readonly Texture2D[] Pictures = new Texture2D[Fields];
        private static readonly bool[][] Lamps = new bool[Fields][];
        private static readonly byte[][] Bytes = new byte[Fields][];
        private static Mesh _mesh, _lineMesh;
        private static int _dots;
        private static string _slot;

        /// <summary>The boards there are.</summary>
        public static int Count { get; private set; }

        /// <summary>Another number each time the pictures were made anew: whoever writes them has to write them again.</summary>
        public static int Made { get; private set; }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            for (int i = 0; i < Fields; i++)
            {
                Materials[i] = null;
                Pictures[i] = null;
                Lamps[i] = null;
                Bytes[i] = null;
            }
            _mesh = _lineMesh = null;
            Count = 0;
        }

        /// <summary>A board's sheets, their lower edge's middle at the object's place, lit toward -z. template: the terrain's plain material. light: coarser pictures.</summary>
        public static SkiJumpBoard Build(Material template, int layer, bool light)
        {
            if (_mesh == null) Make(template, light);

            var root = new GameObject("SkiJumpBoard") { layer = layer };
            var board = root.AddComponent<SkiJumpBoard>();
            Count++;
            Sheet(root.transform, "Points", _mesh, Materials[0], layer);
            Sheet(root.transform, "Line", _lineMesh, Materials[1], layer);
            return board;
        }

        private static void Sheet(Transform parent, string name, Mesh mesh, Material material, int layer)
        {
            var sheet = new GameObject(name) { layer = layer };
            sheet.transform.SetParent(parent, false);
            sheet.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = sheet.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static void Make(Material template, bool light)
        {
            Made++;
            _dots = light ? 2 : 4;
            const float Lamp = SkiJumpSite.ScreenHigh / SkiJumpScreen.Rows;
            const float Line = SkiJumpScreen.LineRows * Lamp;
            _mesh = Face("SkiJumpPoints", Line, SkiJumpSite.ScreenHigh, 1f);
            _lineMesh = Face("SkiJumpLine", 0f, Line, (float)SkiJumpScreen.Columns / SkiJumpScreen.Loop);
            for (int i = 0; i < Fields; i++)
            {
                int columns = i == 0 ? SkiJumpScreen.Columns : SkiJumpScreen.Loop, rows = i == 0 ? SkiJumpScreen.TopRows : SkiJumpScreen.LineRows;
                Lamps[i] = new bool[columns * rows];
                Bytes[i] = new byte[columns * rows * _dots * _dots * 4];
                // Smaller pictures of it for far off, or its lamps would shimmer there
                Pictures[i] = new Texture2D(columns * _dots, rows * _dots, TextureFormat.RGBA32, true, false)
                {
                    name = i == 0 ? "Ski jump points" : "Ski jump line",
                    wrapModeU = i == 0 ? TextureWrapMode.Clamp : TextureWrapMode.Repeat,
                    wrapModeV = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Trilinear
                };
                Material material = ProceduralRig.CreateMaterial(template, Color.white);
                material.name = Pictures[i].name;
                ArtMeshFactory.SetTexture(material, Pictures[i]);
                if (material.HasProperty("_EmissionMap")) material.SetTexture("_EmissionMap", Pictures[i]);
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.1f);
                if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
                ProceduralRig.SetEmission(material, Color.white);
                Materials[i] = material;
                Upload(i, columns, rows);
            }
            _slot = Materials[1].HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
        }

        // A sheet that faces up the hill, from low to high over the board's lower edge, with so much of its picture's width on it
        private static Mesh Face(string name, float low, float high, float wide)
        {
            const float Half = SkiJumpSite.ScreenHalf;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(new[] { new Vector3(-Half, low, 0f), new Vector3(Half, low, 0f), new Vector3(Half, high, 0f), new Vector3(-Half, high, 0f) });
            mesh.SetNormals(new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            mesh.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(wide, 0f), new Vector2(wide, 1f), new Vector2(0f, 1f) });
            mesh.triangles = new[] { 0, 3, 2, 0, 2, 1 };
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>Writes the upper field.</summary>
        public static void WriteTop(string text)
        {
            if (_mesh == null) return;
            SkiJumpScreen.WriteTop(text, Lamps[0]);
            Upload(0, SkiJumpScreen.Columns, SkiJumpScreen.TopRows);
        }

        /// <summary>Writes the running line.</summary>
        public static void WriteLine(string text)
        {
            if (_mesh == null) return;
            SkiJumpScreen.WriteLine(text, Lamps[1]);
            Upload(1, SkiJumpScreen.Loop, SkiJumpScreen.LineRows);
        }

        private static void Upload(int field, int columns, int rows)
        {
            SkiJumpScreen.Paint(Lamps[field], columns, rows, _dots, Bytes[field]);
            Pictures[field].SetPixelData(Bytes[field], 0);
            Pictures[field].Apply(true);
        }

        /// <summary>Moves the line: the share of its picture that has run by.</summary>
        public static void Run(float shift)
        {
            if (Materials[1] != null) Materials[1].SetTextureOffset(_slot, new Vector2(shift, 0f));
        }

        /// <summary>The upper field's lamps on, or out for a blink.</summary>
        public static void Light(bool on)
        {
            Material material = Materials[0];
            if (material == null) return;
            Color shine = on ? Color.white : new Color(0.06f, 0.06f, 0.06f);
            material.color = shine;
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", shine);
        }

        private void OnDestroy()
        {
            if (Count == 0 || --Count > 0) return;
            for (int i = 0; i < Fields; i++)
            {
                if (Materials[i] != null) Destroy(Materials[i]);
                if (Pictures[i] != null) Destroy(Pictures[i]);
                Materials[i] = null;
                Pictures[i] = null;
                Lamps[i] = null;
                Bytes[i] = null;
            }
            if (_mesh != null) Destroy(_mesh);
            if (_lineMesh != null) Destroy(_lineMesh);
            _mesh = _lineMesh = null;
        }
    }
}
