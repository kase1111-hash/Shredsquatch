using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tracks
{
    /// <summary>
    /// The marks left in the snow: the rider's board, the other riders' skis and boards, the
    /// Sasquatch's prints and the animals' tracks, drawn on the snow and fading out after a while.
    /// One system for the whole slope (built in SceneInitializer.EnsureSystems); everything that
    /// leaves a mark calls it. Marks are cleared when a run starts and at the title.
    ///
    /// Two ways to leave a mark: a stroke (a continuous line: open one, Mark it every frame,
    /// close it when done) and a stamp (one print or patch).
    ///
    /// Every mark is a strip of segments in one world-space mesh (TrackRing's slots, written over
    /// oldest first), drawn with one transparent URP Lit material in one draw call. The colour
    /// and the fade come from a small palette texture (TrackPalette, TrackFade): only the
    /// segments written this frame are uploaded, and the fade is one texture transform a frame.
    /// The marks lie 2 cm above the snow exactly as its triangles are drawn.
    /// </summary>
    [DefaultExecutionOrder(900)]
    public class SnowTrackSystem : MonoBehaviour
    {
        /// <summary>Segments the mesh holds: once it is full the oldest are written over.</summary>
        public const int Capacity = 4096;

        /// <summary>How far above the drawn snow the marks lie (metres).</summary>
        public const float SurfaceLift = TrackProfile.SurfaceLift;

        /// <summary>Drawn after the sky (2501-2505) and before the falling snow (3000).</summary>
        public const int RenderQueue = 2990;

        private const int MaxStrokes = 32;
        private const float Smoothness = 0.25f;

        private const MeshUpdateFlags UploadFlags = MeshUpdateFlags.DontRecalculateBounds
            | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers
            | MeshUpdateFlags.DontResetBoneBounds;

        // Never culled: the marks are spread down the whole slope, and it is one cheap draw
        private static readonly Bounds WorldBounds = new Bounds(Vector3.zero, new Vector3(1e6f, 1e6f, 1e6f));

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        public static SnowTrackSystem Instance { get; private set; }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TrackVertex
        {
            public Vector3 Position;
            public Vector3 Normal;
            public Vector2 Uv;
        }

        /// <summary>One continuous line: its pen, and the cross-section its next segment starts from.</summary>
        private sealed class Stroke
        {
            public bool Open;
            public TrackPen Pen;
            public TrackLook Look;              // at the last Mark on the snow (a closing section uses it)
            public bool HasSection;
            public TrackLook SectionLook;       // what the section below was built as
            public float SectionX, SectionZ, SectionHeading, SectionDistance;
            public Vector3 SectionNormal;
            public RiverLevel Level;            // the floor of the ice river the line is drawn on
            public readonly TrackVertex[] Section = new TrackVertex[TrackProfile.Across];

            /// <summary>The right runner's section, of a mark that is two grooves (Section is the left one's).</summary>
            public readonly TrackVertex[] Second = new TrackVertex[TrackProfile.Across];
        }

        private readonly Stroke[] _strokes = new Stroke[MaxStrokes];

        // Scratch space for building cross-sections (made once)
        private readonly float[] _offsets = new float[TrackProfile.Across];
        private readonly float[] _rows = new float[TrackProfile.Across];
        private readonly float[] _tilts = new float[TrackProfile.Across];
        private readonly TrackVertex[] _next = new TrackVertex[TrackProfile.Across];
        private readonly TrackVertex[] _nextSecond = new TrackVertex[TrackProfile.Across];
        private readonly TrackVertex[] _heel = new TrackVertex[TrackProfile.Across];
        private readonly TrackVertex[] _middle = new TrackVertex[TrackProfile.Across];
        private readonly TrackVertex[] _toe = new TrackVertex[TrackProfile.Across];

        private TrackRing _ring;
        private TrackVertex[] _vertices;
        private Mesh _mesh;
        private Material _material;
        private Texture2D _palette;
        private GameObject _view;
        private MeshRenderer _renderer;
        private int _drawn;
        private float _epoch;
        private bool _built;
        private bool _failed;

        private TerrainGenerator _terrain;
        private GameManager _manager;

        // Which floor of the ice river the mark being made is on: the top of the ice is as good as snow to draw on
        private RiverLevel _level;

        /// <summary>Marks alive on the slope now (laid and not yet faded away).</summary>
        public int SegmentCount => _ring != null ? _ring.CountLive(Time.time - _epoch) : 0;

        /// <summary>Marks of one kind alive on the slope now (for tests and the capture).</summary>
        public int CountOf(TrackKind kind)
        {
            return _ring != null ? _ring.CountLive(Time.time - _epoch, kind) : 0;
        }

        /// <summary>The terrain the marks lie on (null until SetTerrain).</summary>
        public TerrainGenerator Terrain => _terrain;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            for (int i = 0; i < _strokes.Length; i++) _strokes[i] = new Stroke();
            _epoch = Time.time;
            Build();
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            EnsureSubscribed();
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (Instance == this) Instance = null;

            if (_manager != null)
            {
                _manager.OnRunStarted -= ClearAll;
                _manager.OnReturnedToMenu -= ClearAll;
                _manager = null;
            }

            if (_view != null) Destroy(_view);
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
            if (_palette != null) Destroy(_palette);
        }

        /// <summary>The rider whose board leaves the main track.</summary>
        public void SetPlayer(GameObject player)
        {
            if (player == null) return;
            if (!player.TryGetComponent(out BoardTracks _)) player.AddComponent<BoardTracks>();
        }

        /// <summary>The terrain the marks lie on.</summary>
        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        /// <summary>A slot for a continuous mark (a slide, a line); -1 when none is free (then Mark and Lift do nothing).</summary>
        public int OpenStroke()
        {
            return OpenStroke(TrackPen.MinSpacing, TrackPen.MaxSpacing);
        }

        /// <summary>
        /// A stroke whose sections are minSpacing (at bends) to maxSpacing (on a straight) metres
        /// apart: wider apart for a long, fast line that is seen from afar. -1 when none is free.
        /// </summary>
        public int OpenStroke(float minSpacing, float maxSpacing)
        {
            if (_failed) return -1;

            for (int i = 0; i < _strokes.Length; i++)
            {
                Stroke stroke = _strokes[i];
                if (stroke.Open) continue;

                stroke.Open = true;
                stroke.Pen = new TrackPen(minSpacing, maxSpacing);
                stroke.HasSection = false;
                return i;
            }
            return -1;
        }

        /// <summary>Done with a stroke: what it laid stays and fades; the slot is free again.</summary>
        public void CloseStroke(int stroke)
        {
            if (!IsOpen(stroke)) return;

            Lift(stroke);
            _strokes[stroke].Open = false;
        }

        /// <summary>
        /// Where a stroke's owner is now: call every frame it moves. The system lays a new section
        /// when it has come far enough or turned. position is on the ground; heading is radians
        /// about +Y from +Z; width is metres across; strength 0..1 (how deep or dark); the mark
        /// fades away over lifeSeconds. contact false (in the air): nothing is laid and the line
        /// breaks.
        /// </summary>
        public void Mark(int stroke, Vector3 position, float headingRad, TrackKind kind, float width, float strength,
            float lifeSeconds, bool contact)
        {
            Mark(stroke, position, headingRad, new TrackLook(kind, width, strength, 0f, lifeSeconds), contact);
        }

        /// <summary>As Mark, with a whole look: a carve's berm side and depth come with it.</summary>
        public void Mark(int stroke, Vector3 position, float headingRad, in TrackLook look, bool contact)
        {
            if (!_built || !IsOpen(stroke)) return;

            try
            {
                Stroke s = _strokes[stroke];
                RiverLevel level = RideLevels.At(_terrain, position.x, position.y, position.z);
                if (level != s.Level && level != RiverLevel.None && s.Level != RiverLevel.None) Lift(stroke);     // no line goes through a hole
                _level = s.Level = level;
                MarkStroke(s, position.x, position.z, headingRad, look, contact);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        /// <summary>Break a stroke here (a teleport, hiding, taking off): the next Mark starts a new line.</summary>
        public void Lift(int stroke)
        {
            if (!IsOpen(stroke)) return;

            Stroke s = _strokes[stroke];
            if (!s.Pen.IsDown)
            {
                s.HasSection = false;
                return;
            }

            if (!_built)
            {
                s.Pen.Reset();
                s.HasSection = false;
                return;
            }

            try
            {
                _level = s.Level;
                PenStep step = s.Pen.Lift();
                if (step == PenStep.Broke && s.Pen.Count > 0) LaySection(s, 0, s.Look);
                s.HasSection = false;
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        /// <summary>
        /// One print or patch, centred on position (on the ground), turned yaw radians about +Y
        /// from +Z: length along that, width across, strength 0..1, fading away over lifeSeconds.
        /// </summary>
        public void Stamp(Vector3 position, float yawRad, float length, float width, TrackKind kind, float strength,
            float lifeSeconds)
        {
            if (!_built) return;

            try
            {
                _level = RideLevels.At(_terrain, position.x, position.y, position.z);
                StampAt(position.x, position.z, yawRad, length, width, kind, strength, lifeSeconds);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        /// <summary>
        /// The snow's surface as it is drawn at (x, z): exact height and its normal. On the ice river the top of the ice for level
        /// Top, the bed for any other. False where no snow is loaded.
        /// </summary>
        public bool TryGetSurface(RiverLevel level, float x, float z, out float height, out Vector3 normal)
        {
            normal = Vector3.up;
            _level = level;
            if (!TryDrawnAt(x, z, out height))
            {
                height = 0f;
                return false;
            }

            TryGetNormal(x, z, out normal);
            return true;
        }

        /// <summary>
        /// True where the snow at (x, z) is drawn as the glacier's bare ice: the cell of the mesh
        /// under it, not how icy the slope is there on the whole, so the board's scratch and the
        /// prints beside it start and stop with the ragged edge of the ice as it is drawn.
        /// </summary>
        private bool IsIceAt(float x, float z)
        {
            if (OnTheRiversIce(x, z)) return !RideLevels.IsPackedSnow(z);
            return _terrain != null && CourseOrigin.CourseZ(z) >= GlacierLayout.StartZ && _terrain.IsDrawnAsIce(x, z);
        }

        /// <summary>The same for feet at a place in the world: on top of the ice river's ice, bare but for the packed snow of the gauntlet, or under it.</summary>
        public bool IsIceAt(Vector3 feet)
        {
            _level = RideLevels.At(_terrain, feet.x, feet.y, feet.z);
            return IsIceAt(feet.x, feet.z);
        }

        /// <summary>Whether the snow at a place in the world is a groomed run's, or packed on the river's ice. False before the terrain is there.</summary>
        public bool IsGroomedAt(Vector3 feet)
        {
            _level = RideLevels.At(_terrain, feet.x, feet.y, feet.z);
            return IsGroomed(feet.x, feet.z);
        }

        // The mark being made is on top of the ice river's ice at (x, z), and not over a hole
        private bool OnTheRiversIce(float x, float z)
        {
            return _level == RiverLevel.Top && RideLevels.TryIce(_terrain, x, z, out _)
                && !RiverFloors.OverHole(_terrain.Seed, _terrain.Features, x, CourseOrigin.CourseZ(z));
        }

        // The surface the mark being made is drawn on. False where none is loaded, and over a hole in the ice
        private bool TryDrawnAt(float x, float z, out float height)
        {
            height = 0f;
            if (_terrain == null) return false;
            if (_level != RiverLevel.Top) return _terrain.TryGetSurfaceHeight(x, z, out height);
            return !RiverFloors.OverHole(_terrain.Seed, _terrain.Features, x, CourseOrigin.CourseZ(z)) && RideLevels.TryOpen(_terrain, x, z, out height);
        }

        // The smooth height the normal is taken from, on the same level
        private bool TryShadedAt(float x, float z, out float height)
        {
            return _level == RiverLevel.Top ? RideLevels.TryOpen(_terrain, x, z, out height) : _terrain.TryGetGroundHeight(x, z, out height);
        }

        /// <summary>Every mark gone now (a run starts, back to the title).</summary>
        public void ClearAll()
        {
            for (int i = 0; i < _strokes.Length; i++)
            {
                Stroke stroke = _strokes[i];
                if (stroke == null) continue;
                stroke.Pen.Reset();
                stroke.HasSection = false;
            }

            _epoch = Time.time;
            if (_ring == null) return;
            _ring.Clear();

            if (!_built) return;
            try
            {
                SetDrawn(0);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private bool IsOpen(int stroke)
        {
            return stroke >= 0 && stroke < _strokes.Length && _strokes[stroke] != null && _strokes[stroke].Open;
        }

        // The world moved: every mark goes with the snow it lies on, and every line goes on from
        // where it was. The vertices themselves are moved, not the object they hang on, so they stay
        // near the origin however long the run gets.
        private void HandleShifted(Vector3 delta)
        {
            for (int i = 0; i < _strokes.Length; i++)
            {
                Stroke stroke = _strokes[i];
                if (stroke == null) continue;
                stroke.Pen.Shift(delta.x, delta.z);
                stroke.SectionX += delta.x;
                stroke.SectionZ += delta.z;
                for (int v = 0; v < stroke.Section.Length; v++)
                {
                    stroke.Section[v].Position += delta;
                    stroke.Second[v].Position += delta;
                }
            }

            if (!_built) return;
            try
            {
                int count = _ring.HighWater * TrackRing.VerticesPerSegment;
                if (count == 0) return;
                for (int v = 0; v < count; v++) _vertices[v].Position += delta;
                _mesh.SetVertexBufferData(_vertices, 0, 0, count, 0, UploadFlags);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        #region Strokes

        private void MarkStroke(Stroke s, float x, float z, float heading, in TrackLook look, bool contact)
        {
            bool onSnow = contact && OnSnow(x, z);

            // How far the ground has folded since the last section (a convex crease lays one early)
            float fold = 0f;
            if (onSnow && s.HasSection && TryGetNormal(x, z, out Vector3 normal))
            {
                fold = Vector3.Angle(normal, s.SectionNormal);
            }

            PenStep step = s.Pen.Move(x, z, heading, onSnow, fold);
            switch (step)
            {
                case PenStep.Started:
                    s.Look = look;
                    StartLine(s, x, z, heading);
                    break;

                case PenStep.Laid:
                    s.Look = look;
                    for (int i = 0; i < s.Pen.Count; i++) LaySection(s, i, look);
                    break;

                case PenStep.Broke:
                    if (s.Pen.Count > 0) LaySection(s, 0, s.Look);
                    s.HasSection = false;
                    break;

                case PenStep.Restarted:
                    if (s.Pen.Count > 0) LaySection(s, 0, s.Look);
                    s.Look = look;
                    StartLine(s, x, z, heading);
                    break;

                default:
                    if (onSnow) s.Look = look;
                    break;
            }
        }

        // A new line: its first section, faded to nothing (the line ramps in from it)
        private void StartLine(Stroke s, float x, float z, float heading)
        {
            TrackLook look = TrackProfile.OnSurface(s.Look, IsGroomed(x, z));
            float u = TrackFade.Encode(Time.time + look.Life, _epoch);
            s.HasSection = FillLook(look, 0f, x, z, heading, u, s.Section, s.Second, out Vector3 normal);
            Remember(s, look, x, z, heading, 0f, normal);
        }

        // The index-th section the pen asks for: a segment from the last one to it
        private void LaySection(Stroke s, int index, TrackLook look)
        {
            s.Pen.Section(index, out float x, out float z, out float heading, out float distance);

            TrackLook surfaced = TrackProfile.OnSurface(look, IsGroomed(x, z));
            float expiry = Time.time + surfaced.Life;
            float u = TrackFade.Encode(expiry, _epoch);
            bool pair = IsPair(surfaced.Kind);
            if (!FillLook(surfaced, surfaced.Strength * TrackProfile.RampIn(distance), x, z, heading, u, _next, _nextSecond, out Vector3 normal))
            {
                // Off the loaded snow or over a hole: the line goes on from the next point that is on it
                s.HasSection = false;
                return;
            }

            if (s.HasSection)
            {
                // A change to another pair of palette rows (a skid, ice, a fall) starts at the
                // last section in the new look, so no row in between shows along the segment
                if (TrackPalette.ClearRow(s.SectionLook.Kind) != TrackPalette.ClearRow(surfaced.Kind) || IsPair(s.SectionLook.Kind) != pair)
                {
                    float started = s.Section[0].Uv.x;
                    float strength = surfaced.Strength * TrackProfile.RampIn(s.SectionDistance);
                    FillLook(surfaced, strength, s.SectionX, s.SectionZ, s.SectionHeading, started, s.Section, s.Second, out _);
                }

                WriteSegment(s.Section, _next, surfaced.Kind);
                if (pair) WriteSegment(s.Second, _nextSecond, surfaced.Kind);
            }

            Array.Copy(_next, s.Section, TrackProfile.Across);
            if (pair) Array.Copy(_nextSecond, s.Second, TrackProfile.Across);
            s.HasSection = true;
            Remember(s, surfaced, x, z, heading, distance, normal);
        }

        private static void Remember(Stroke s, in TrackLook look, float x, float z, float heading, float distance,
            Vector3 normal)
        {
            s.SectionLook = look;
            s.SectionX = x;
            s.SectionZ = z;
            s.SectionHeading = heading;
            s.SectionDistance = distance;
            s.SectionNormal = normal;
        }

        #endregion

        #region Stamps

        private void StampAt(float x, float z, float yaw, float length, float width, TrackKind kind, float strength,
            float life)
        {
            if (length <= 0f || width <= 0f || life <= 0f || !OnSnow(x, z)) return;

            // Feet on the glacier's bare ice leave a frosty scratch, not a print
            if (kind == TrackKind.Print && IsIceAt(x, z)) kind = TrackKind.Scratch;

            float u = TrackFade.Encode(Time.time + life, _epoch);
            float half = length * 0.5f;
            float sin = Mathf.Sin(yaw);
            float cos = Mathf.Cos(yaw);

            TrackProfile.StampSection(0, kind, width, strength, _offsets, _rows, _tilts);
            if (!FillSection(x - sin * half, z - cos * half, yaw, u, _heel, out _)) return;
            TrackProfile.StampSection(1, kind, width, strength, _offsets, _rows, _tilts);
            if (!FillSection(x, z, yaw, u, _middle, out _)) return;
            TrackProfile.StampSection(2, kind, width, strength, _offsets, _rows, _tilts);
            if (!FillSection(x + sin * half, z + cos * half, yaw, u, _toe, out _)) return;

            WriteSegment(_heel, _middle, kind);
            WriteSegment(_middle, _toe, kind);
        }

        #endregion

        #region Building the mesh

        // Runners are two grooves with the snow between them left alone, so two of the ring's segments a step
        private static bool IsPair(TrackKind kind) => kind == TrackKind.Runners;

        // The section of a line in this look, or both of a pair's
        private bool FillLook(in TrackLook look, float strength, float x, float z, float heading, float u, TrackVertex[] section,
            TrackVertex[] second, out Vector3 normal)
        {
            if (!IsPair(look.Kind))
            {
                TrackProfile.Section(look, strength, _offsets, _rows, _tilts);
                return FillSection(x, z, heading, u, section, out normal);
            }

            TrackProfile.Runner(look, strength, -1, _offsets, _rows, _tilts);
            if (!FillSection(x, z, heading, u, section, out normal)) return false;
            TrackProfile.Runner(look, strength, 1, _offsets, _rows, _tilts);
            return FillSection(x, z, heading, u, second, out normal);
        }

        /// <summary>
        /// One cross-section from the profile in _offsets, _rows and _tilts: each point on the drawn
        /// snow under it plus the lift, its normal the ground's tilted by the profile, its U the
        /// encoded expiry. False where the snow under the centre is not loaded.
        /// </summary>
        private bool FillSection(float x, float z, float heading, float u, TrackVertex[] section, out Vector3 normal)
        {
            normal = Vector3.up;
            if (_terrain == null || !TryDrawnAt(x, z, out float centre)) return false;
            TryGetNormal(x, z, out normal);

            float sin = Mathf.Sin(heading);
            float cos = Mathf.Cos(heading);
            float rightX = cos;
            float rightZ = -sin;

            // Across the line in the ground's plane, for leaning the walls' normals
            Vector3 across = Vector3.Cross(normal, new Vector3(sin, 0f, cos));
            float length = across.magnitude;
            across = length > 1e-4f ? across / length : new Vector3(rightX, 0f, rightZ);

            for (int i = 0; i < TrackProfile.Across; i++)
            {
                float px = x + rightX * _offsets[i];
                float pz = z + rightZ * _offsets[i];
                if (!TryDrawnAt(px, pz, out float height)) height = centre;

                float tilt = _tilts[i] * Mathf.Deg2Rad;
                section[i].Position = new Vector3(px, height + SurfaceLift, pz);
                section[i].Normal = normal * Mathf.Cos(tilt) + across * Mathf.Sin(tilt);
                section[i].Uv = new Vector2(u, _rows[i]);
            }
            return true;
        }

        // The next slot gets both cross-sections
        private void WriteSegment(TrackVertex[] start, TrackVertex[] end, TrackKind kind)
        {
            float expiry = Mathf.Max(start[0].Uv.x, end[0].Uv.x);
            int slot = _ring.Claim(kind, expiry);
            int first = slot * TrackRing.VerticesPerSegment;
            Array.Copy(start, 0, _vertices, first, TrackProfile.Across);
            Array.Copy(end, 0, _vertices, first + TrackProfile.Across, TrackProfile.Across);
        }

        private void LateUpdate()
        {
            EnsureSubscribed();
            if (!_built) return;

            try
            {
                Upload();
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        // This frame's new segments to the GPU, the drawn range, and the fade
        private void Upload()
        {
            int runs = _ring.DirtyRuns;
            for (int r = 0; r < runs; r++)
            {
                _ring.DirtyRun(r, out int start, out int count);
                if (count <= 0) continue;
                int first = start * TrackRing.VerticesPerSegment;
                _mesh.SetVertexBufferData(_vertices, first, first, count * TrackRing.VerticesPerSegment, 0, UploadFlags);
            }
            _ring.ClearDirty();

            if (_ring.HighWater != _drawn) SetDrawn(_ring.HighWater);

            TrackFade.Transform(Time.time, _epoch, out float scale, out float offset);
            _material.SetTextureScale(BaseMapId, new Vector2(scale, 1f));
            _material.SetTextureOffset(BaseMapId, new Vector2(offset, 0f));
        }

        // Draw the first segments slots (the rest hold nothing current); set the range by hand,
        // as Unity leaves it alone when the bounds are not recalculated
        private void SetDrawn(int segments)
        {
            _drawn = segments;
            var range = new SubMeshDescriptor(0, segments * TrackRing.IndicesPerSegment, MeshTopology.Triangles)
            {
                baseVertex = 0,
                firstVertex = 0,
                vertexCount = segments * TrackRing.VerticesPerSegment,
                bounds = WorldBounds
            };
            _mesh.SetSubMesh(0, range, UploadFlags);
            if (_renderer != null) _renderer.enabled = segments > 0;
        }

        private void Build()
        {
            if (_built || _failed) return;

            try
            {
                _ring = new TrackRing(Capacity);
                _vertices = new TrackVertex[Capacity * TrackRing.VerticesPerSegment];

                var indices = new ushort[Capacity * TrackRing.IndicesPerSegment];
                TrackRing.FillIndices(indices, Capacity);

                _mesh = new Mesh { name = "SnowTracks" };
                _mesh.MarkDynamic();
                _mesh.SetVertexBufferParams(_vertices.Length,
                    new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                    new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
                _mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt16);
                _mesh.SetIndexBufferData(indices, 0, 0, indices.Length, UploadFlags);
                _mesh.subMeshCount = 1;
                _mesh.bounds = WorldBounds;

                _palette = BuildPalette();
                _material = BuildMaterial(_palette);

                // The mesh is in world space: its object stays at the origin
                _view = new GameObject("SnowTracksMesh");
                _view.layer = 0;
                _view.transform.SetParent(transform, false);
                _view.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                _view.AddComponent<MeshFilter>().sharedMesh = _mesh;
                _renderer = _view.AddComponent<MeshRenderer>();
                _renderer.sharedMaterial = _material;
                _renderer.shadowCastingMode = ShadowCastingMode.Off;
                _renderer.receiveShadows = true;
                _renderer.lightProbeUsage = LightProbeUsage.Off;
                _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                _renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

                SetDrawn(0);
                _built = true;
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private static Texture2D BuildPalette()
        {
            var palette = new Texture2D(TrackPalette.Columns, TrackPalette.Rows, TextureFormat.RGBA32, false)
            {
                name = "SnowTrackPalette",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[TrackPalette.Columns * TrackPalette.Rows];
            for (int row = 0; row < TrackPalette.Rows; row++)
            {
                for (int column = 0; column < TrackPalette.Columns; column++)
                {
                    TrackPalette.Pixel(column, row, out float r, out float g, out float b, out float a);
                    pixels[row * TrackPalette.Columns + column] = new Color32(Byte(r), Byte(g), Byte(b), Byte(a));
                }
            }

            palette.SetPixels32(pixels);
            palette.Apply(false, true);
            return palette;
        }

        private static byte Byte(float value)
        {
            return (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
        }

        /// <summary>
        /// URP Lit, the variant the snow itself uses, blended over the snow through the shader's
        /// own blend properties (no keyword, so no variant a WebGL build might have stripped): it
        /// takes the sun, the headlamp, shadows and fog just as the snow does.
        /// </summary>
        private static Material BuildMaterial(Texture2D palette)
        {
            Material material = ProceduralRig.CreateMaterial(null, Color.white);
            material.name = "SnowTracks";

            material.SetTexture(BaseMapId, palette);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", Smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = RenderQueue;
            return material;
        }

        #endregion

        #region The snow underneath

        // On the snow and not over a crevasse (a hole has nothing to lie on)
        private bool OnSnow(float x, float z)
        {
            if (_terrain == null) return false;
            double courseZ = CourseOrigin.CourseZ(z);
            if (courseZ >= GlacierLayout.StartZ)
            {
                TerrainFeatureSettings features = _terrain.Features;
                if (features != null && GlacierLayout.IsCrevasse(_terrain.Seed, features, x, courseZ)) return false;
            }
            return TryDrawnAt(x, z, out _);
        }

        private bool IsGroomed(float x, float z)
        {
            if (_terrain == null) return false;
            if (OnTheRiversIce(x, z)) return RideLevels.IsPackedSnow(z);
            TerrainFeatureSettings features = _terrain.Features;
            return features != null && RunLayout.IsOnGroomedRun(_terrain.Seed, features, x, CourseOrigin.CourseZ(z));
        }

        // The snow's smooth normal (central differences over one grid spacing, as the chunks shade it)
        private bool TryGetNormal(float x, float z, out Vector3 normal)
        {
            normal = Vector3.up;
            if (_terrain == null) return false;

            float step = Mathf.Max(0.5f, _terrain.SurfaceSpacing);
            if (!TryShadedAt(x + step, z, out float east)
                || !TryShadedAt(x - step, z, out float west)
                || !TryShadedAt(x, z + step, out float south)
                || !TryShadedAt(x, z - step, out float north))
            {
                return false;
            }

            normal = new Vector3(west - east, 2f * step, north - south).normalized;
            return true;
        }

        #endregion

        private void EnsureSubscribed()
        {
            GameManager manager = GameManager.Instance;
            if (manager == _manager) return;

            if (_manager != null)
            {
                _manager.OnRunStarted -= ClearAll;
                _manager.OnReturnedToMenu -= ClearAll;
            }

            _manager = manager;
            if (_manager != null)
            {
                _manager.OnRunStarted += ClearAll;
                _manager.OnReturnedToMenu += ClearAll;
            }
        }

        // Something went wrong: say so once and carry on without marks
        private void Fail(Exception e)
        {
            if (_failed) return;
            _failed = true;
            _built = false;
            if (_renderer != null) _renderer.enabled = false;
            Debug.LogWarning("[SnowTracks] Marks in the snow switched off after an error: " + e.Message);
        }
    }
}
