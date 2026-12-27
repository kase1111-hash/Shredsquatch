using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The jump gaps' share of building a chunk: the small ramps that are built for them (JumpGapLips, JumpGapArt) and what stands past each to
    /// land on (JumpGapLanding, JumpGapLandingArt), all with the chunk the ramp's lip is in, wherever the landing ends. Made by frames that built no chunk, a
    /// step at a time: the decks first, one a frame, then the landings' solids, then the look of all of them as one.
    /// Every other gap is jumped from something that is there anyway. A fault switches the ramps off with one warning.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>How far off a ramp is drawn (m), and on light settings.</summary>
        private const float JumpGapShowDistance = 260f, JumpGapShowDistanceLight = 180f;

        /// <summary>A gap longer than this (m) has a ramp that throws like a park's big kicker: the lake's rows of thin ice, which are ridden up to on the flat.</summary>
        private const double JumpGapLong = 30;

        private const string JumpGapName = "JumpGapLip";

        /// <summary>What a landing's ridden part, its walls and its rail are called (for tests).</summary>
        public const string JumpGapLandingName = "JumpGapLanding", JumpGapLandingWallsName = "JumpGapLandingWalls", JumpGapLandingRailName = "JumpGapLandingRail";

        /// <summary>One grind on a landing pays no more than this.</summary>
        private const int JumpGapRailCap = 1200;

        private readonly List<JumpGapWork> _jumpGapWork = new List<JumpGapWork>();

        // The ramps' collider meshes, which go when their chunk does
        private readonly Dictionary<TerrainChunk, List<Mesh>> _jumpGapMeshes = new Dictionary<TerrainChunk, List<Mesh>>();
        private bool _jumpGapsFailed;

        // One chunk's ramps on their way
        private sealed class JumpGapWork
        {
            public TerrainChunk Chunk;
            public double OriginX, OriginZ;
            public Func<double, double, float> Ground;
            public readonly List<JumpGapLip> Lips = new List<JumpGapLip>();
            public int NextDeck, NextLanding, NextLook;
            public ModelBuilder Look;

            // Gives back what the look borrowed, when it is a mesh or will never be one
            public void Release()
            {
                Look?.Build().Release();
                Look = null;
            }
        }

        private void JumpGaps_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_jumpGapsFailed || chunk == null || !JumpGapLips.Enabled(_features)) return;

            try
            {
                double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
                if (originZ + half <= CourseMap.HighCountryZ) return;
                var work = new JumpGapWork { Chunk = chunk, OriginX = originX, OriginZ = originZ };
                JumpGapLips.InRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, work.Lips);
                if (work.Lips.Count == 0) return;

                Func<double, double, double> snow = RockFaces_Snow(chunk);
                work.Ground = (x, z) => (float)snow(x, z);
                _jumpGapWork.Add(work);
            }
            catch (Exception ex)
            {
                JumpGaps_Fail(ex);
            }
        }

        // One step of the first chunk whose ramps are still on their way, on a frame that built no chunk
        private void JumpGaps_Continue()
        {
            if (_jumpGapsFailed || _jumpGapWork.Count == 0) return;

            try
            {
                if (_jumpGapWork[0].Chunk == null || JumpGaps_Step(_jumpGapWork[0])) _jumpGapWork.RemoveAt(0);
            }
            catch (Exception ex)
            {
                JumpGaps_Fail(ex);
            }
        }

        // True when nothing is left to do for it
        private bool JumpGaps_Step(JumpGapWork work)
        {
            if (work.NextDeck < work.Lips.Count)
            {
                JumpGaps_AddDeck(work, work.Lips[work.NextDeck++]);
                return false;
            }

            while (work.NextLanding < work.Lips.Count)
            {
                JumpGapLip lip = work.Lips[work.NextLanding++];
                if (!lip.Landing.Exists) continue;
                JumpGaps_AddLanding(work, lip);
                return false;
            }

            if (work.Look == null) work.Look = new ModelBuilder(JumpGapName, true);
            if (work.NextLook < work.Lips.Count)
            {
                JumpGapLip lip = work.Lips[work.NextLook++];
                JumpGapArt.Add(work.Look, in lip, work.OriginX, work.OriginZ, work.Ground, LightTreeLine);
                if (!lip.Landing.Exists) return false;
                JumpGapLandingArt.Body body = JumpGapLandingArt.Plan(in lip, work.OriginX, work.OriginZ, work.Ground);
                JumpGapLandingArt.Add(work.Look, in lip, in body, LightTreeLine);
                return false;
            }

            TerrainChunk chunk = work.Chunk;
            GroundDetail look = GroundDetail.Build(work.Look.Build(), SnowMaterial, PlainMaterial, chunk.gameObject.layer,
                LightTreeLine ? JumpGapShowDistanceLight : JumpGapShowDistance, !LightTreeLine);
            work.Release();
            if (look != null)
            {
                look.gameObject.name = JumpGapName;
                chunk.AdoptObject(look.gameObject, Vector3.zero, Quaternion.identity);
            }
            return true;
        }

        // One ramp's deck: ridden like the ground, with its own takeoff
        private void JumpGaps_AddDeck(JumpGapWork work, JumpGapLip lip)
        {
            GameObject root = JumpGaps_Stand(work.Chunk, JumpGapName + "Deck", JumpGapArt.Solid(in lip, work.OriginX, work.OriginZ, work.Ground));

            Vec3 top = JumpGapArt.Lip(in lip, work.OriginX, work.OriginZ, work.Ground, out float angle);
            ParkFeatureBuilder.AddTakeoffZone(root.transform, new TakeoffSpec
            {
                Ramp = lip.Gap > JumpGapLong ? JumpController.RampType.LargeKicker : JumpController.RampType.SmallBump,
                Lip = new Vector3(top.X, top.Y, top.Z),
                Yaw = Mathf.Atan2((float)lip.DirX, (float)lip.DirZ) * Mathf.Rad2Deg,
                DeckAngle = angle,
                DeckLength = (float)lip.Run * 0.75f,   // the curve's steeper part
                Width = 2f * (float)lip.HalfWidth,
                NoStripe = true,
                NoBand = true       // the lime is part of the ramp's own art
            }, GetParkMaterials());
        }

        // A solid of its own on the ground's layer, with its mesh
        private GameObject JumpGaps_Stand(TerrainChunk chunk, string name, ArtPart solid)
        {
            Mesh mesh = ArtMeshFactory.BuildMesh(name, solid, forCollider: true);
            if (!_jumpGapMeshes.TryGetValue(chunk, out List<Mesh> meshes))
            {
                meshes = new List<Mesh>();
                _jumpGapMeshes[chunk] = meshes;
            }
            meshes.Add(mesh);

            var root = new GameObject(name) { layer = ParkFeatureBuilder.GroundLayer };
            chunk.AdoptObject(root, Vector3.zero, Quaternion.identity);
            root.AddComponent<MeshCollider>().sharedMesh = mesh;
            return root;
        }

        // What one landing is made of: a bank and a top to ride, which whoever looks for the snow sees through; walls that nobody is hurt on; a rail
        private void JumpGaps_AddLanding(JumpGapWork work, JumpGapLip lip)
        {
            JumpGapLandingArt.Body body = JumpGapLandingArt.Plan(in lip, work.OriginX, work.OriginZ, work.Ground);
            ArtPart top = JumpGapLandingArt.Top(in body), walls = JumpGapLandingArt.Walls(in body);
            if (top != null) RoofDeck.Mark(JumpGaps_Stand(work.Chunk, JumpGapLandingName, top), 0f);
            if (walls != null) JumpGaps_Stand(work.Chunk, JumpGapLandingWallsName, walls).AddComponent<SoftWall>();

            var points = new List<Vec3>();
            var snow = new List<float>();
            JumpGapLandingArt.RailLine(in body, points, snow);
            if (points.Count == 0) return;

            var line = new Vector3[points.Count];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector3(points[i].X, points[i].Y, points[i].Z);
            bool log = lip.Look == JumpGapLook.Logs;
            GrindLineBuilder.Build(work.Chunk.transform, new GrindLineSpec
            {
                Kind = log ? RailType.LogPile : RailType.PipeRail,
                Points = line,
                Snow = snow.ToArray(),
                Name = JumpGapLandingRailName,
                PointsCap = JumpGapRailCap,
                SideHalfWidth = log ? JumpGapLandingArt.LogRadius : JumpGapLandingArt.PipeRadius,
                SideMaterial = log ? FenceMaterial.Wood : FenceMaterial.Metal
            });
        }

        // Drops what was still to do for a chunk that is going away, and its solids' meshes (the rest is the chunk's own)
        private void JumpGaps_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _jumpGapWork.Count - 1; i >= 0; i--)
            {
                if (_jumpGapWork[i].Chunk != chunk && _jumpGapWork[i].Chunk != null) continue;
                _jumpGapWork[i].Release();
                _jumpGapWork.RemoveAt(i);
            }

            if (chunk == null || !_jumpGapMeshes.TryGetValue(chunk, out List<Mesh> meshes)) return;
            _jumpGapMeshes.Remove(chunk);
            for (int i = 0; i < meshes.Count; i++)
            {
                if (meshes[i] != null) Destroy(meshes[i]);
            }
        }

        private void JumpGaps_Fail(Exception ex)
        {
            _jumpGapsFailed = true;
            for (int i = 0; i < _jumpGapWork.Count; i++) _jumpGapWork[i].Release();
            _jumpGapWork.Clear();
            Debug.LogWarning("[TerrainGenerator] The jump gaps' ramps and landings switched off: " + ex.Message);
        }
    }
}
