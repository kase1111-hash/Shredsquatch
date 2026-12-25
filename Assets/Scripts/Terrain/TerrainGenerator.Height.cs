using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The snow's height anywhere on the mountain, loaded or not: the Sasquatch runs far behind the
    /// rider, often over ground whose chunk was never built or is already gone, and must still keep
    /// its feet on the snow.
    /// </summary>
    public partial class TerrainGenerator
    {
        // NoiseGenerator's per-octave offsets for _octaveSeed, made on first use and again only
        // when the seed changes
        private Vector2[] _octaveOffsets;
        private int _octaveSeed;
        private int _octaveCount = -1;
        private float _noiseMax;

        /// <summary>
        /// World height (m) of the snow at world (x, z): the loaded chunk's mesh where one is loaded
        /// (TryGetGroundHeight), else ModelledGroundHeight. Valid for any x, z; never NaN.
        /// </summary>
        public float GroundHeightAt(float x, float z)
        {
            if (TryGetGroundHeight(x, z, out float h) && !float.IsNaN(h)) return h;
            return ModelledGroundHeight(x, z);
        }

        /// <summary>
        /// The world height the chunk build would give at world (x, z), worked out from the generator's own
        /// formula without a chunk: curve(noise), settled round the lodge (CourseMap.SettleNoise),
        /// * height multiplier - CourseMap.Drop(z) +
        /// TerrainFeatures.HeightOffset(seed, features, x, z). Between vertices it follows the
        /// smooth noise where the mesh is flat between them (within about half a metre on the
        /// noise); the glacier's ice cuts and anything a chunk adds after its height map are not
        /// included. Never NaN.
        /// </summary>
        public float ModelledGroundHeight(float x, float z)
        {
            if (float.IsNaN(x) || float.IsNaN(z)) return 0f;
            double courseZ = CourseOrigin.CourseZ(z);
            EnsureOctaves();

            int span = Mathf.Max(1, _chunkResolution - 1);
            float spacing = _chunkSize / span;
            if (!(spacing > 0f)) spacing = 1f;

            // The global vertex index, continuous, and NoiseGenerator's centre for it: the apron
            // sample xa of chunk c is read at xa - (res + 2) / 2 + offset + c * span, and the
            // global vertex is c * span + xa - 1
            float gx = (x + _chunkSize * 0.5f) / spacing;
            float gz = (float)((courseZ + _chunkSize * 0.5) / spacing);
            float centre = (_chunkResolution + 2) * 0.5f - 1f;
            float scale = _noiseScale <= 0f ? 0.0001f : _noiseScale;

            float amplitude = 1f;
            float frequency = 1f;
            float n = 0f;
            for (int i = 0; i < _octaveOffsets.Length; i++)
            {
                float sx = (gx - centre + _octaveOffsets[i].x) / scale * frequency;
                float sy = (gz - centre + _octaveOffsets[i].y) / scale * frequency;
                n += (Mathf.PerlinNoise(sx, sy) * 2f - 1f) * amplitude;
                amplitude *= _persistence;
                frequency *= _lacunarity;
            }

            float noise = Mathf.InverseLerp(-_noiseMax, _noiseMax, n);
            float shaped = _heightCurve != null && _heightCurve.length > 0 ? _heightCurve.Evaluate(noise) : noise;
            shaped = CourseMap.SettleNoise(_features, shaped, x, courseZ);
            double height = (double)shaped * _heightMultiplier - CourseMap.Drop(courseZ);
            if (_features != null && _features.Enabled && _heightMultiplier > 0f)
                height += TerrainFeatures.HeightOffset(_seed, _features, x, courseZ);

            float result = CourseOrigin.WorldY(height);
            return float.IsNaN(result) || float.IsInfinity(result) ? 0f : result;
        }

        /// <summary>
        /// How high over the course's own line (-CourseMap.Drop) the snow lies where its hills are settled (CourseMap.SettleNoise)
        /// and nothing is added to it: what is built from the layout alone, as the river's ice, stands on this.
        /// </summary>
        public double SettledHeight => CourseMap.NoiseMid * _heightMultiplier;

        private void EnsureOctaves()
        {
            int octaves = Mathf.Max(0, _octaves);
            if (_octaveOffsets != null && _octaveSeed == _seed && _octaveCount == octaves) return;

            // The same draws, in the same order, as NoiseGenerator.GenerateNoiseMap
            var prng = new System.Random(_seed);
            _octaveOffsets = new Vector2[octaves];
            for (int i = 0; i < octaves; i++)
            {
                float offsetX = prng.Next(-100000, 100000);
                float offsetY = prng.Next(-100000, 100000);
                _octaveOffsets[i] = new Vector2(offsetX, offsetY);
            }

            float max = 0f;
            float amp = 1f;
            for (int i = 0; i < octaves; i++)
            {
                max += amp;
                amp *= _persistence;
            }
            _noiseMax = max;
            _octaveSeed = _seed;
            _octaveCount = octaves;
        }
    }
}
