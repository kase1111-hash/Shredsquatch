using UnityEngine;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    public class TerrainChunk : MonoBehaviour
    {
        [Header("Mesh")]
        [SerializeField] private MeshFilter _meshFilter;
        [SerializeField] private MeshCollider _meshCollider;
        [SerializeField] private MeshRenderer _meshRenderer;

        [Header("Settings")]
        public Vector2Int ChunkCoord;
        public float Size;

        private Mesh _mesh;
        private List<GameObject> _spawnedObjects = new List<GameObject>();
        private bool _isActive;

        // Final (world-unit) vertex heights, indexed [x, z-row]; used to place objects on the surface
        private float[,] _heights;
        private float _vertexSpacing = 1f;

        // The snow the chunk is drawn with, and whether the renderer has it alone, as Initialize leaves it
        private Material _terrainMaterial;
        private bool _plainSnow;

        public bool IsActive => _isActive;
        public Bounds Bounds => _meshRenderer != null ? _meshRenderer.bounds : new Bounds(transform.position, Vector3.one * Size);

        public void Initialize(Vector2Int coord, float size, Material terrainMaterial)
        {
            ChunkCoord = coord;
            Size = size;

            // Wire component references if not assigned (procedural chunks)
            if (_meshFilter == null) _meshFilter = GetComponent<MeshFilter>();
            if (_meshCollider == null) _meshCollider = GetComponent<MeshCollider>();
            if (_meshRenderer == null) _meshRenderer = GetComponent<MeshRenderer>();

            _terrainMaterial = terrainMaterial;
            _plainSnow = true;
            if (_meshRenderer != null && terrainMaterial != null)
            {
                _meshRenderer.material = terrainMaterial;
            }

            _mesh = new Mesh();
            _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

            if (_meshFilter != null)
            {
                _meshFilter.mesh = _mesh;
            }
        }

        /// <summary>
        /// Build the chunk surface. heightMap[x, y] is indexed so that y grows toward +Z
        /// (downhill), matching TerrainGenerator's slope bias and object placement.
        /// </summary>
        /// <param name="apronHeights">
        /// Optional (width + 2) x (height + 2) map with one extra ring of samples around heightMap
        /// (apronHeights[x + 1, y + 1] == heightMap[x, y]). When given, normals come from central
        /// differences over it, so border vertices shade the same as the neighbouring chunk's;
        /// otherwise Unity recalculates them from this chunk's triangles only.
        /// </param>
        /// <param name="glacier">
        /// Optional plan from GlacierMesh.Plan, one entry per cell: on the glacier ice cells go to a
        /// second submesh drawn with iceMaterial, and hole cells (crevasses) are left out of the
        /// drawn mesh and the collider alike, so the rider falls through them. Without it the chunk
        /// is built exactly as it always was.
        /// </param>
        /// <param name="paletteUVs">
        /// Optional UV0 per vertex (row by row, width x height), the ground tint's coordinates into
        /// the ground material's palette. Without it UV0 is the chunk's 0-1 grid, as it always was.
        /// </param>
        /// <param name="thinIceMaterial">
        /// What the frozen lake's thin ice cells are drawn with, a submesh of their own. Without it they
        /// are drawn as the rest of the ice. One collider serves them all.
        /// </param>
        public void GenerateMesh(float[,] heightMap, float heightMultiplier, AnimationCurve heightCurve, float[,] apronHeights = null,
            GlacierCell[] glacier = null, Material iceMaterial = null, Vector2[] paletteUVs = null,
            Material thinIceMaterial = null)
        {
            int width = heightMap.GetLength(0);
            int height = heightMap.GetLength(1);

            // A plan only fits the square grid it was made for
            if (glacier != null && (width != height || glacier.Length != (width - 1) * (height - 1)))
            {
                glacier = null;
            }

            // Scale factor to match chunk size (vertices to world units)
            _vertexSpacing = Size / (width - 1);
            float originX = Size / -2f;
            float originZ = Size / -2f;

            Vector3[] vertices = new Vector3[width * height];
            Vector2[] uvs = new Vector2[width * height];
            int[] triangles = glacier == null ? new int[(width - 1) * (height - 1) * 6] : null;
            _heights = new float[width, height];

            int vertexIndex = 0;
            int triangleIndex = 0;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float heightValue = heightCurve != null && heightCurve.length > 0
                        ? heightCurve.Evaluate(heightMap[x, y])
                        : heightMap[x, y];

                    float worldHeight = heightValue * heightMultiplier;
                    _heights[x, y] = worldHeight;

                    vertices[vertexIndex] = new Vector3(
                        originX + x * _vertexSpacing,
                        worldHeight,
                        originZ + y * _vertexSpacing
                    );

                    uvs[vertexIndex] = new Vector2(x / (float)(width - 1), y / (float)(height - 1));

                    if (triangles != null && x < width - 1 && y < height - 1)
                    {
                        // Rows advance toward +Z, so wind (v, v+width, v+width+1) to keep normals facing up
                        triangles[triangleIndex] = vertexIndex;
                        triangles[triangleIndex + 1] = vertexIndex + width;
                        triangles[triangleIndex + 2] = vertexIndex + width + 1;

                        triangles[triangleIndex + 3] = vertexIndex + width + 1;
                        triangles[triangleIndex + 4] = vertexIndex + 1;
                        triangles[triangleIndex + 5] = vertexIndex;

                        triangleIndex += 6;
                    }

                    vertexIndex++;
                }
            }

            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.uv = paletteUVs != null && paletteUVs.Length == uvs.Length ? paletteUVs : uvs;

            if (triangles != null)
            {
                _mesh.triangles = triangles;
                UsePlainSnow();
            }
            else
            {
                // Snow, ice and the lake's thin ice, holes in none (one submesh per material drawn)
                GlacierMesh.Triangles(glacier, width, out int[] snow, out int[] ice, out int[] thin);
                if (thin.Length > 0 && thinIceMaterial == null)
                {
                    ice = Join(ice, thin);
                    thin = new int[0];
                }
                if (ice.Length > 0 && iceMaterial == null)
                {
                    snow = Join(snow, ice);
                    ice = new int[0];
                }
                if (ice.Length + thin.Length == 0)
                {
                    _mesh.triangles = snow;
                    UsePlainSnow();
                }
                else
                {
                    Material snowMaterial = _terrainMaterial != null || _meshRenderer == null ? _terrainMaterial : _meshRenderer.sharedMaterial;
                    var materials = new List<Material>(3);
                    _mesh.subMeshCount = (snow.Length > 0 ? 1 : 0) + (ice.Length > 0 ? 1 : 0) + (thin.Length > 0 ? 1 : 0);
                    AddSubMesh(snow, snowMaterial, materials);
                    AddSubMesh(ice, iceMaterial, materials);
                    AddSubMesh(thin, thinIceMaterial, materials);
                    if (_meshRenderer != null) _meshRenderer.sharedMaterials = materials.ToArray();
                    _plainSnow = false;
                }
            }

            bool hasApron = apronHeights != null
                && apronHeights.GetLength(0) == width + 2
                && apronHeights.GetLength(1) == height + 2;
            if (hasApron)
            {
                _mesh.normals = ComputeApronNormals(apronHeights, width, height, heightMultiplier, heightCurve);
            }
            else
            {
                _mesh.RecalculateNormals();
            }

            _mesh.RecalculateBounds();

            if (_meshCollider != null)
            {
                _meshCollider.sharedMesh = _mesh;
            }
        }

        private void AddSubMesh(int[] triangles, Material material, List<Material> materials)
        {
            if (triangles.Length == 0) return;
            _mesh.SetTriangles(triangles, materials.Count, false);
            materials.Add(material);
        }

        /// <summary>The terrain material alone. Plain snow chunks are left as Initialize set them up.</summary>
        private void UsePlainSnow()
        {
            if (_meshRenderer == null || _plainSnow) return;
            _plainSnow = true;
            _meshRenderer.sharedMaterials = new[] { _terrainMaterial != null ? _terrainMaterial : _meshRenderer.sharedMaterial };
        }

        private static int[] Join(int[] a, int[] b)
        {
            var joined = new int[a.Length + b.Length];
            System.Array.Copy(a, joined, a.Length);
            System.Array.Copy(b, 0, joined, a.Length, b.Length);
            return joined;
        }

        internal Vector3[] ComputeApronNormals(float[,] apron, int width, int height, float heightMultiplier, AnimationCurve heightCurve)
        {
            bool useCurve = heightCurve != null && heightCurve.length > 0;
            Vector3[] normals = new Vector3[width * height];
            float twoSpacing = 2f * _vertexSpacing;

            int i = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float left = apron[x, y + 1];
                    float right = apron[x + 2, y + 1];
                    float back = apron[x + 1, y];
                    float front = apron[x + 1, y + 2];
                    float here = apron[x + 1, y + 1];

                    if (useCurve)
                    {
                        left = heightCurve.Evaluate(left);
                        right = heightCurve.Evaluate(right);
                        back = heightCurve.Evaluate(back);
                        front = heightCurve.Evaluate(front);
                        here = heightCurve.Evaluate(here);
                    }

                    float dx = (left - right) * heightMultiplier;
                    float dz = (back - front) * heightMultiplier;

                    // By the edge of a vertical step the snow shades as its own side of it (SnowEdge)
                    if (SnowEdge.IsBreak(left * heightMultiplier, here * heightMultiplier, right * heightMultiplier, _vertexSpacing))
                    {
                        dx = -twoSpacing * (float)SnowEdge.Slope(left * heightMultiplier, here * heightMultiplier, right * heightMultiplier, _vertexSpacing);
                    }
                    if (SnowEdge.IsBreak(back * heightMultiplier, here * heightMultiplier, front * heightMultiplier, _vertexSpacing))
                    {
                        dz = -twoSpacing * (float)SnowEdge.Slope(back * heightMultiplier, here * heightMultiplier, front * heightMultiplier, _vertexSpacing);
                    }

                    // Surface y = h(x, z): normal is (-dh/dx, 1, -dh/dz), scaled by 2 * spacing
                    normals[i++] = new Vector3(dx, twoSpacing, dz).normalized;
                }
            }

            return normals;
        }

        /// <summary>
        /// Surface height (local Y) at a chunk-local XZ position, bilinearly interpolated
        /// from the generated vertices. Returns 0 before the mesh has been generated.
        /// </summary>
        public float SampleHeight(float localX, float localZ)
        {
            if (_heights == null) return 0f;

            int width = _heights.GetLength(0);
            int height = _heights.GetLength(1);

            float fx = Mathf.Clamp((localX + Size / 2f) / _vertexSpacing, 0f, width - 1);
            float fz = Mathf.Clamp((localZ + Size / 2f) / _vertexSpacing, 0f, height - 1);

            int x0 = Mathf.FloorToInt(fx);
            int z0 = Mathf.FloorToInt(fz);
            int x1 = Mathf.Min(x0 + 1, width - 1);
            int z1 = Mathf.Min(z0 + 1, height - 1);
            float tx = fx - x0;
            float tz = fz - z0;

            float near = Mathf.Lerp(_heights[x0, z0], _heights[x1, z0], tx);
            float far = Mathf.Lerp(_heights[x0, z1], _heights[x1, z1], tx);
            return Mathf.Lerp(near, far, tz);
        }

        /// <summary>
        /// Surface height (local Y) at a chunk-local XZ position on the flat triangles the chunk
        /// is drawn with (TerrainSurface.PlanarHeight), clamped to the chunk like SampleHeight.
        /// What lies flat on the snow uses this: the bilinear height cuts through the triangles.
        /// Returns 0 before the mesh has been generated.
        /// </summary>
        public float SampleSurfaceHeight(float localX, float localZ)
        {
            if (_heights == null) return 0f;

            int width = _heights.GetLength(0);
            int height = _heights.GetLength(1);
            if (width < 2 || height < 2) return _heights[0, 0];

            float fx = Mathf.Clamp((localX + Size / 2f) / _vertexSpacing, 0f, width - 1);
            float fz = Mathf.Clamp((localZ + Size / 2f) / _vertexSpacing, 0f, height - 1);

            // The cell the point is in (the last row and column belong to the cell before them)
            int x0 = Mathf.Min(Mathf.FloorToInt(fx), width - 2);
            int z0 = Mathf.Min(Mathf.FloorToInt(fz), height - 2);
            return TerrainSurface.PlanarHeight(_heights[x0, z0], _heights[x0 + 1, z0], _heights[x0, z0 + 1],
                _heights[x0 + 1, z0 + 1], fx - x0, fz - z0);
        }

        public void SpawnObject(GameObject prefab, Vector3 localPosition, Quaternion rotation, Vector3 scale)
        {
            GameObject obj = Instantiate(prefab, transform);
            obj.transform.localPosition = localPosition;
            obj.transform.localRotation = rotation;
            obj.transform.localScale = scale;
            _spawnedObjects.Add(obj);
        }

        /// <summary>
        /// Parent a code-built object to this chunk without touching its scale (unlike SpawnObject).
        /// Clear() destroys it with the rest of the chunk's objects.
        /// </summary>
        public void AdoptObject(GameObject obj, Vector3 localPosition, Quaternion localRotation)
        {
            if (obj == null) return;
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = localPosition;
            obj.transform.localRotation = localRotation;
            _spawnedObjects.Add(obj);
        }

        public void SetActive(bool active)
        {
            _isActive = active;
            gameObject.SetActive(active);
        }

        public void Clear()
        {
            foreach (var obj in _spawnedObjects)
            {
                if (obj != null)
                {
                    Destroy(obj);
                }
            }
            _spawnedObjects.Clear();

            if (_mesh != null)
            {
                _mesh.Clear();
            }
        }

        private void OnDestroy()
        {
            Clear();
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }
    }
}
