using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Tricks;
using Shredsquatch.Procedural;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    public enum ParkPiece
    {
        KickerSmall,
        KickerMedium,
        KickerLarge,
        FunBox,
        FlatBox,
        DownBox,
        LogRamp         // a kicker with logs laid up its deck (LogRampArt); kicker tables index it as 6
    }

    /// <summary>Materials for park features. Any of them may be null (the renderer keeps its default).</summary>
    public sealed class ParkMaterials
    {
        public Material Kicker;
        public Material Marker;

        /// <summary>The boxes' sprayed boards (SprayPaintMaterial), asked for with Kicker as the template by the first box when null. The whole mountain's: whoever owns these does not destroy it.</summary>
        public Material Boxes;

        /// <summary>The sprayed lime of the takeoff bands (AddTakeoffZone): the same, by the first band, with Marker.</summary>
        public Material Takeoff;
    }

    /// <summary>
    /// A chunk-local XZ trapezoid starting at Origin and running Length along Dir (unit length),
    /// widening linearly from HalfWidthStart to HalfWidthEnd. Covers a park feature's body or
    /// landing, or the snow a park line is ridden along.
    /// </summary>
    public struct ParkReservation
    {
        public Vector2 Origin;
        public Vector2 Dir;
        public float Length;
        public float HalfWidthStart;
        public float HalfWidthEnd;

        public bool Contains(float x, float z)
        {
            float px = x - Origin.x;
            float pz = z - Origin.y;
            float along = px * Dir.x + pz * Dir.y;
            if (along < 0f || along > Length) return false;

            float lateral = Mathf.Abs(px * Dir.y - pz * Dir.x);
            return lateral <= Mathf.Lerp(HalfWidthStart, HalfWidthEnd, Length > 0f ? along / Length : 0f);
        }
    }

    /// <summary>
    /// A kicker-like deck's takeoff, in its feature root's frame (the root level; any yaw), for
    /// ParkFeatureBuilder.AddTakeoffZone. A float marked "0 = default" takes the default when 0.
    /// </summary>
    public struct TakeoffSpec
    {
        /// <summary>The ramp type whose launch bonus the takeoff pays.</summary>
        public JumpController.RampType Ramp;
        /// <summary>Root-local centre of the lip, on the deck's top.</summary>
        public Vector3 Lip;
        /// <summary>Root-local yaw (degrees) the deck faces (0 = +Z).</summary>
        public float Yaw;
        /// <summary>Degrees the deck rises above level.</summary>
        public float DeckAngle;
        /// <summary>Metres along the deck's surface, entry edge to lip.</summary>
        public float DeckLength;
        /// <summary>The deck's width (m).</summary>
        public float Width;
        /// <summary>0 = Constants.Launch.KickerMaxEntryAngle.</summary>
        public float MaxEntryAngle;
        /// <summary>0 = Constants.Launch.DefaultMinSpeed (m/s).</summary>
        public float MinSpeed;
        /// <summary>Metres of launch height on top of the ramp type's bonus.</summary>
        public float ExtraLaunchHeight;
        /// <summary>0 = TakeoffRules.BandLength(DeckLength).</summary>
        public float BandLength;
        /// <summary>0 = TakeoffRules.RunUp (8 m).</summary>
        public float RunUp;
        /// <summary>True: no lip stripe (the caller draws its own lip mark).</summary>
        public bool NoStripe;
        /// <summary>True: no lime band (the caller draws it into its own merged mesh, with SprayPaint).</summary>
        public bool NoBand;
    }

    /// <summary>
    /// Builds park features in code: snow kickers, grindable boxes and the trigger zones for
    /// drops and halfpipe walls. Rideable solids go on the Ground layer and triggers on Ignore
    /// Raycast; nothing is tagged, so CrashHandler never treats them as obstacles.
    /// Park lines are planned per chunk from a hash-seeded RNG, so they never touch
    /// TerrainGenerator's shared random stream.
    /// </summary>
    public static class ParkFeatureBuilder
    {
        /// <summary>Extra launch height on a cliff's lip: its landing and runout leave room for it.</summary>
        public const float CliffExtraLaunchHeight = 2.5f;

        // Kickers (index = (int)ParkPiece): the root is level and the deck rises at a fixed angle.
        // Entries 3-5 hold the boxes' places and are never read; the log ramp is entry 6. These
        // stay the first tables: Footprint and BodyHalfWidth below are built from them.
        private static readonly float[] KickerWidth = { 4f, 5f, 6f, 0f, 0f, 0f, LogRampArt.Width };
        private static readonly float[] KickerAngle = { 16f, 20f, 24f, 0f, 0f, 0f, LogRampArt.DeckAngle };
        private static readonly float[] KickerSlopeLength = { 4.5f, 6.5f, 8.5f, 0f, 0f, 0f, LogRampArt.SlopeLength };
        private static readonly JumpController.RampType[] KickerRamp =
        {
            JumpController.RampType.SmallBump,
            JumpController.RampType.MediumRamp,
            JumpController.RampType.LargeKicker,
            JumpController.RampType.None,
            JumpController.RampType.None,
            JumpController.RampType.None,
            JumpController.RampType.LogRamp
        };
        private const float KickerEntryY = -0.10f;    // entry edge buried 0.10 m
        private const float KickerSideSlope = 30f;

        // Boxes: profile segments (z0, y0, z1, y1) in the root frame and the grindable deck range
        private struct BoxProfile
        {
            public RailType Type;
            public float DeckStartZ;
            public float DeckEndZ;
            public Vector4[] Segments;
        }

        private static readonly BoxProfile[] BoxProfiles =
        {
            new BoxProfile
            {
                Type = RailType.FunBox, DeckStartZ = 3f, DeckEndZ = 15f,
                Segments = new[] { new Vector4(0f, -0.10f, 3f, 0.60f), new Vector4(3f, 0.60f, 15f, 0.60f), new Vector4(15f, 0.60f, 18f, -0.10f) }
            },
            new BoxProfile
            {
                Type = RailType.FlatBox, DeckStartZ = 2.5f, DeckEndZ = 16.5f,
                Segments = new[] { new Vector4(0f, -0.10f, 2.5f, 0.80f), new Vector4(2.5f, 0.80f, 16.5f, 0.80f) }
            },
            new BoxProfile
            {
                Type = RailType.DownBox, DeckStartZ = 4f, DeckEndZ = 18f,
                Segments = new[] { new Vector4(0f, -0.10f, 4f, 1.10f), new Vector4(4f, 1.10f, 18f, 0.30f) }
            }
        };
        private const float BoxDeckHalfWidth = 0.8f;
        private const float BoxWingAngle = 25f;       // degrees below horizontal
        private const float MinBoxPitch = 3f;
        private const float MaxBoxPitch = 16f;

        // Line tables (index = (int)ParkPiece; declared after the kicker table they read)
        // Footprint: along-line length. After: room needed past it inside the chunk, kept clear of
        // trees and rocks (a landing at the main slope's top speed with gold skis, 136 km/h, on the
        // 0.23 grade with a full charge: 86, 104 and 129 m off the small, medium and large kickers,
        // plus 14-17 m). Gap: footprint end to the next entry. BodyHalfWidth includes the kicker flare.
        private static readonly float[] Footprint =
        {
            KickerDeckLength(0), KickerDeckLength(1), KickerDeckLength(2), 18f, 16.5f, 18f, KickerDeckLength(6)
        };
        private static readonly float[] After = { 100f, 120f, 146f, 14f, 14f, 14f, LogRampArt.After };
        private static readonly float[] Gap = { 46f, 58f, 74f, 22f, 22f, 22f, LogRampArt.Gap };
        private static readonly float[] BodyHalfWidth =
        {
            KickerBodyHalfWidth(0), KickerBodyHalfWidth(1), KickerBodyHalfWidth(2), 4.5f, 4.5f, 4.5f, KickerBodyHalfWidth(6)
        };

        // Piece weights per zone tier (Tutorial, Forest, Extreme), index = (int)ParkPiece; each row sums to 1
        private static readonly float[][] PieceWeights =
        {
            new[] { 0.5f, 0f, 0f, 0.5f, 0f, 0f, 0f },
            new[] { 0.2f, 0.25f, 0f, 0.2f, 0.1f, 0.1f, 0.15f },
            new[] { 0f, 0.2f, 0.3f, 0f, 0.15f, 0.2f, 0.15f }
        };

        // Park line layout in chunk-local metres (tuned for 256 m chunks)
        private const float LineStartZ = -112f;
        private const float LineSpanZ = 236f;
        private const float LineSpreadX = 96f;
        private const float LineMaxEndX = 112f;
        private const float LineMaxYaw = 10f;          // degrees either side of the fall line
        private const float LineMinSeparation = 40f;
        private const int LineAttempts = 4;
        private const int LinePieceGuard = 48;
        private const float OnboardingFirstEntry = 70f;
        private const float RetryStep = 12f;
        // Among the hills (HillLayout) even snow comes in shorter stretches, so a line looks for it twice as often
        private const float HillRetryStep = 6f;
        private const float GapJitter = 8f;
        private const float ChunkEdgeMargin = 4f;

        // The snow a line is ridden along, either side of its axis: as wide as a box's own ground,
        // so it holds the widest deck (a 6 m kicker) with 3 m to spare
        private const float RiddenHalfWidth = 6f;

        // Shared, reused across chunks
        private const string HazardPoleKey = "Cliff/HazardPole";

        private const int MostSegments = 3;            // of any box's profile
        private static Mesh _cubeMesh, _bandMesh;
        private static readonly Mesh[] _boxDecks = new Mesh[3 * MostSegments];
        private static readonly Mesh[] _kickerMeshes = new Mesh[7];     // by KickerIndex: 0-2 and the log ramp's 6
        private static readonly List<Vector2> _acceptedLines = new List<Vector2>();
        private static readonly List<ParkReservation> _scratchReservations = new List<ParkReservation>();
        private static readonly double[] _landingCorners = new double[8];   // a kicker's landing, world x, z

        /// <summary>Everything one SpawnChunkFeatures call works with.</summary>
        private struct ChunkContext
        {
            public TerrainChunk Chunk;
            public int Seed;
            public TerrainFeatureSettings Settings;
            public ParkMaterials Materials;
            public List<ParkReservation> Reservations;
            public List<ParkReservation> Lines;     // may be null
            public float Size;
            public double CentreX;     // world position of the chunk origin (its centre)
            public double CentreZ;
            public double MinX;        // world bounds, half-open: [Min, Max)
            public double MaxX;
            public double MinZ;
            public double MaxZ;
        }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _cubeMesh = _bandMesh = null;
            for (int i = 0; i < _boxDecks.Length; i++) _boxDecks[i] = null;
            for (int i = 0; i < _kickerMeshes.Length; i++) _kickerMeshes[i] = null;
            _acceptedLines.Clear();
            _scratchReservations.Clear();
        }

        public static int GroundLayer
        {
            get
            {
                int layer = LayerMask.NameToLayer("Ground");
                return layer >= 0 ? layer : 8;
            }
        }

        public static int TriggerLayer
        {
            get
            {
                int layer = LayerMask.NameToLayer("Ignore Raycast");
                return layer >= 0 ? layer : 2;
            }
        }

        private static Mesh CubeMesh
        {
            get
            {
                if (_cubeMesh == null)
                {
                    var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tmp.SetActive(false);
                    _cubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                    if (Application.isPlaying) UnityEngine.Object.Destroy(tmp);
                    else UnityEngine.Object.DestroyImmediate(tmp);
                }
                return _cubeMesh;
            }
        }

        public static bool IsKicker(ParkPiece piece)
        {
            return piece <= ParkPiece.KickerLarge || piece == ParkPiece.LogRamp;
        }

        // The log ramp has its own entry; anything else reads the three kickers' as it always did
        private static int KickerIndex(ParkPiece piece)
        {
            return piece == ParkPiece.LogRamp ? (int)ParkPiece.LogRamp : Mathf.Clamp((int)piece, 0, 2);
        }

        /// <summary>
        /// How often a park line picks the piece in a zone tier (0 Tutorial, 1 Forest, 2 Extreme).
        /// Each tier's weights sum to 1.
        /// </summary>
        public static float PieceWeight(int zoneTier, ParkPiece piece)
        {
            float[] weights = PieceWeights[Mathf.Clamp(zoneTier, 0, PieceWeights.Length - 1)];
            int index = (int)piece;
            return index >= 0 && index < weights.Length ? weights[index] : 0f;
        }

        /// <summary>A piece's spacing along a park line: its length, the room kept past it, the gap to the next piece and its half width.</summary>
        public static void GetPieceSpacing(ParkPiece piece, out float footprint, out float after, out float gap, out float bodyHalfWidth)
        {
            int index = Mathf.Clamp((int)piece, 0, Footprint.Length - 1);
            footprint = Footprint[index];
            after = After[index];
            gap = Gap[index];
            bodyHalfWidth = BodyHalfWidth[index];
        }

        private static int BoxIndex(ParkPiece piece)
        {
            return Mathf.Clamp((int)piece - (int)ParkPiece.FunBox, 0, 2);
        }

        public static void GetKickerDims(ParkPiece p, out float width, out float zLip, out float yLip, out float yBottom, out float flare)
        {
            int i = KickerIndex(p);
            float angle = KickerAngle[i] * Mathf.Deg2Rad;
            width = KickerWidth[i];
            zLip = KickerSlopeLength[i] * Mathf.Cos(angle);
            yLip = KickerEntryY + KickerSlopeLength[i] * Mathf.Sin(angle);
            yBottom = -(0.25f * zLip + 0.5f);
            flare = (yLip - yBottom) / Mathf.Tan(KickerSideSlope * Mathf.Deg2Rad);
        }

        private static float KickerDeckLength(int index)
        {
            GetKickerDims((ParkPiece)index, out _, out float zLip, out _, out _, out _);
            return zLip;
        }

        private static float KickerBodyHalfWidth(int index)
        {
            GetKickerDims((ParkPiece)index, out float width, out _, out _, out _, out float flare);
            return width * 0.5f + flare;
        }

        /// <summary>The shared kicker mesh, generated once per size.</summary>
        public static Mesh GetKickerMesh(ParkPiece piece)
        {
            int i = KickerIndex(piece);
            if (_kickerMeshes[i] == null)
            {
                GetKickerDims(piece, out float width, out float zLip, out float yLip, out float yBottom, out _);
                _kickerMeshes[i] = ProceduralMeshGenerator.GenerateKicker(width, zLip, KickerEntryY, yLip, yBottom, KickerSideSlope);
            }
            return _kickerMeshes[i];
        }

        #region Builders

        /// <summary>
        /// A kicker root at the origin, level and unscaled: a convex snow body, a lip stripe, the
        /// lime takeoff band and a takeoff zone (no auto-launch) whose origin sits on the lip.
        /// </summary>
        public static GameObject BuildKicker(ParkPiece p, ParkMaterials mats)
        {
            int i = KickerIndex(p);
            GetKickerDims(p, out float width, out float zLip, out float yLip, out _, out _);
            float angle = KickerAngle[i];

            var root = new GameObject("ParkKicker_" + p);
            root.layer = GroundLayer;

            Mesh mesh = GetKickerMesh(p);
            var body = new GameObject("KickerBody");
            body.layer = GroundLayer;
            body.transform.SetParent(root.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            var bodyRenderer = body.AddComponent<MeshRenderer>();
            Material kickerMat = mats != null ? mats.Kicker : null;
            if (kickerMat != null) bodyRenderer.sharedMaterial = kickerMat;
            var bodyCollider = body.AddComponent<MeshCollider>();
            bodyCollider.convex = true;
            bodyCollider.sharedMesh = mesh;

            // The log ramp's deck is the same snow with its logs laid on it: drawn only (no
            // colliders, never tagged Rail), and too flat on the deck to need shadows
            if (p == ParkPiece.LogRamp)
            {
                Material template = kickerMat != null ? kickerMat : (mats != null ? mats.Marker : null);
                Transform logs = ArtMeshFactory.AttachModel(LogRampArt.Key, LogRampArt.Build, root.transform, template);
                DrawAsProp(logs, false);
            }

            // The lip stripe, the lime band before it and the takeoff zone over the run-up and deck
            AddTakeoffZone(root.transform, new TakeoffSpec
            {
                Ramp = KickerRamp[i],
                Lip = new Vector3(0f, yLip, zLip),
                Yaw = 0f,
                DeckAngle = angle,
                DeckLength = KickerSlopeLength[i],
                Width = width
            }, mats);

            return root;
        }

        /// <summary>
        /// A box root at the origin, unscaled, carrying the GrindSurface: one deck slab per profile
        /// segment, flanked by wings that slope down into the snow so the sides are rideable.
        /// The root must only be pitched and yawed when placed.
        /// </summary>
        public static GameObject BuildBox(ParkPiece p, ParkMaterials mats)
        {
            BoxProfile profile = BoxProfiles[BoxIndex(p)];

            var root = new GameObject("ParkBox_" + p);
            root.layer = GroundLayer;

            GrindSurface surface = root.AddComponent<GrindSurface>();
            surface.Type = profile.Type;
            surface.DeckStartZ = profile.DeckStartZ;
            surface.DeckEndZ = profile.DeckEndZ;
            surface.DeckHalfWidth = BoxDeckHalfWidth;

            Material deckMat = null;
            Material wingMat = null;
            if (mats != null)
            {
                wingMat = mats.Kicker;
                if (mats.Boxes == null && wingMat != null) mats.Boxes = SprayPaintMaterial.Get(SprayKind.Boxes, wingMat);
                deckMat = mats.Boxes;
            }

            float wingCos = Mathf.Cos(BoxWingAngle * Mathf.Deg2Rad);
            float wingSin = Mathf.Sin(BoxWingAngle * Mathf.Deg2Rad);

            for (int i = 0; i < profile.Segments.Length; i++)
            {
                Vector4 segment = profile.Segments[i];
                Vector3 start = new Vector3(0f, segment.y, segment.x);
                Vector3 end = new Vector3(0f, segment.w, segment.z);
                Vector3 along = end - start;
                float length = along.magnitude;
                Vector3 alongDir = along / length;
                float top = Mathf.Max(segment.y, segment.w);

                GameObject deck = AddSlab(root.transform, "Deck" + i, new Vector3(-BoxDeckHalfWidth, segment.y, segment.x),
                    along, length, Vector3.right, 2f * BoxDeckHalfWidth, top + 0.5f, deckMat);
                deck.GetComponent<MeshFilter>().sharedMesh = BoxDeckMesh(BoxIndex(p), i, top + 0.5f, length);

                for (int side = 1; side >= -1; side -= 2)
                {
                    // Sized so the wing's outer edge ends below the snow
                    Vector3 down = new Vector3(side * wingCos, -wingSin, 0f);
                    Vector3 across = (down - Vector3.Dot(down, alongDir) * alongDir).normalized;
                    float acrossLength = (top + 0.35f) / Mathf.Abs(across.y) + 0.1f;
                    AddSlab(root.transform, (side > 0 ? "WingR" : "WingL") + i,
                        new Vector3(side * BoxDeckHalfWidth, segment.y, segment.x),
                        along, length, down, acrossLength, 0.3f, wingMat);
                }
            }

            return root;
        }

        // A deck slab's own cube, with its places on the sprayed sheet, made once per box and segment
        private static Mesh BoxDeckMesh(int box, int segment, float height, float length)
        {
            int index = box * MostSegments + segment;
            if (_boxDecks[index] == null)
            {
                string name = "BoxDeck" + box + "_" + segment;
                ModelBuilder model = SprayBoards.Slab(SprayBoards.Paint(new ModelBuilder(name), name, SprayKind.Boxes), box, 2f * BoxDeckHalfWidth, height, length);
                _boxDecks[index] = ArtMeshFactory.BuildMesh(name, model.Build().Parts[0]);
            }
            return _boxDecks[index];
        }

        /// <summary>
        /// Draw a model attached by ArtMeshFactory like any prop: on the default layer whatever
        /// its parent's, casting shadows or not.
        /// </summary>
        internal static void DrawAsProp(Transform art, bool castShadows)
        {
            if (art == null) return;
            art.gameObject.layer = 0;
            for (int i = 0; i < art.childCount; i++)
            {
                Transform part = art.GetChild(i);
                part.gameObject.layer = 0;
                if (castShadows) continue;

                MeshRenderer renderer = part.GetComponent<MeshRenderer>();
                if (renderer != null) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        internal static GameObject AddVisualCube(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            var go = new GameObject(name);
            go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;

            go.AddComponent<MeshFilter>().sharedMesh = CubeMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            if (mat != null) renderer.sharedMaterial = mat;
            return go;
        }

        /// <summary>
        /// A solid box whose top face starts at topOrigin and spans alongLen by acrossLen
        /// (acrossDir is made perpendicular to alongDir), extending thickness below it.
        /// </summary>
        private static GameObject AddSlab(Transform parent, string name, Vector3 topOrigin, Vector3 alongDir, float alongLen,
            Vector3 acrossDir, float acrossLen, float thickness, Material mat)
        {
            Vector3 along = alongDir.normalized;
            Vector3 across = (acrossDir - Vector3.Dot(acrossDir, along) * along).normalized;
            Vector3 normal = Vector3.Cross(along, across);
            if (normal.y < 0f) normal = -normal;

            var go = new GameObject(name);
            go.layer = GroundLayer;
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.LookRotation(along, normal);
            go.transform.localScale = new Vector3(acrossLen, thickness, alongLen);
            go.transform.localPosition = topOrigin + along * (alongLen * 0.5f) + across * (acrossLen * 0.5f) - normal * (thickness * 0.5f);

            go.AddComponent<MeshFilter>().sharedMesh = CubeMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            if (mat != null) renderer.sharedMaterial = mat;
            go.AddComponent<BoxCollider>();
            return go;
        }

        internal static void ConfigureZone(GameObject go, JumpController.RampType ramp, bool autoLaunch, float maxEntryAngle, Vector3 center, Vector3 size)
        {
            go.layer = TriggerLayer;

            RampZone zone = go.AddComponent<RampZone>();
            zone.Ramp = ramp;
            zone.AutoLaunch = autoLaunch;
            zone.LipLocalZ = 0f;
            zone.MaxEntryAngle = maxEntryAngle;
            zone.MinSpeed = Constants.Launch.DefaultMinSpeed;

            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = center;
            box.size = size;
        }

        #endregion

        #region Takeoffs

        /// <summary>
        /// The takeoff of a kicker-like deck under root: the lip stripe (0.3 m, Marker) unless
        /// NoStripe, the lime sprayed on uphill of it (no collider, no shadow) unless NoBand, and the
        /// LaunchZone trigger (Ignore Raycast, RampZone with Takeoff true and AutoLaunch false)
        /// covering the run-up, the deck and TakeoffRules.PastLip beyond the lip. Returns the zone.
        /// </summary>
        public static RampZone AddTakeoffZone(Transform root, in TakeoffSpec spec, ParkMaterials mats)
        {
            if (root == null) return null;

            float a = spec.DeckAngle * Mathf.Deg2Rad;
            float sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            Quaternion yaw = Quaternion.Euler(0f, spec.Yaw, 0f);
            Quaternion deck = yaw * Quaternion.Euler(-spec.DeckAngle, 0f, 0f);
            Vector3 back = yaw * new Vector3(0f, -sin, -cos);      // unit, from the lip down the deck

            if (!spec.NoStripe)
            {
                AddVisualCube(root, "LipStripe", spec.Lip + back * (TakeoffRules.LipStripe * 0.5f) + Vector3.up * 0.03f, deck,
                    new Vector3(spec.Width, 0.05f, TakeoffRules.LipStripe), mats != null ? mats.Marker : null);
            }

            float band = spec.BandLength > 0f ? spec.BandLength : TakeoffRules.BandLength(spec.DeckLength);
            if (!spec.NoBand && band > 0f)
            {
                // The object is the band itself; its picture reaches a little further back, for the specks
                GameObject b = AddVisualCube(root, "TakeoffBand",
                    spec.Lip + back * (TakeoffRules.LipStripe + band * 0.5f) + Vector3.up * 0.03f, deck,
                    new Vector3(spec.Width, 0.05f, band), TakeoffMaterial(mats));
                b.GetComponent<MeshFilter>().sharedMesh = BandMesh;
                b.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var go = new GameObject("LaunchZone");
            go.transform.SetParent(root, false);
            go.transform.localPosition = spec.Lip;
            go.transform.localRotation = yaw;

            // Over the run-up snow (up to 4.6 m above the entry 8 m uphill on a 30 degree slope) and
            // the whole deck, and PastLip beyond the lip
            float flat = spec.DeckLength * cos;
            float rise = spec.DeckLength * sin;
            float runUp = spec.RunUp > 0f ? spec.RunUp : TakeoffRules.RunUp;
            float zMin = -(flat + runUp), zMax = TakeoffRules.PastLip;
            float yMin = -(rise + 0.4f), yMax = 5f;
            ConfigureZone(go, spec.Ramp, false, spec.MaxEntryAngle > 0f ? spec.MaxEntryAngle : Constants.Launch.KickerMaxEntryAngle,
                new Vector3(0f, (yMin + yMax) * 0.5f, (zMin + zMax) * 0.5f),
                new Vector3(spec.Width + 1f, yMax - yMin, zMax - zMin));

            RampZone zone = go.GetComponent<RampZone>();
            zone.Takeoff = true;
            zone.DeckStartLocalZ = -flat;
            zone.DeckHalfWidth = spec.Width * 0.5f;
            if (spec.MinSpeed > 0f) zone.MinSpeed = spec.MinSpeed;
            zone.ExtraLaunchHeight = spec.ExtraLaunchHeight;
            return zone;
        }

        /// <summary>
        /// The sprayed band as one sheet on top of the cube it is scaled as: the band is z -0.5 to 0.5, its lip end
        /// at +0.5, and the overspray lies behind it.
        /// </summary>
        private static Mesh BandMesh
        {
            get
            {
                if (_bandMesh == null)
                {
                    const float top = 0.5f, back = 1f + SprayPaint.Over;
                    var b = new ModelBuilder("TakeoffBand");
                    SprayPaint.Paint(b, "TakeoffBand");
                    SprayBoards.Face(b, new Vec3(-0.5f, top, 0.5f - back), new Vec3(-0.5f, top, 0.5f), new Vec3(0.5f, top, 0.5f), new Vec3(0.5f, top, 0.5f - back), Vec3.Up,
                        SprayPaint.At(0f, back), SprayPaint.At(0f, 0f), SprayPaint.At(1f, 0f), SprayPaint.At(1f, back));
                    _bandMesh = ArtMeshFactory.BuildMesh("TakeoffBand", b.Build().Parts[0]);
                }
                return _bandMesh;
            }
        }

        /// <summary>The band's sprayed lime, asked for with Marker as its template and kept on mats. Null when mats or Marker is null.</summary>
        internal static Material TakeoffMaterial(ParkMaterials mats)
        {
            if (mats == null) return null;
            if (mats.Takeoff == null && mats.Marker != null)
            {
                mats.Takeoff = SprayPaintMaterial.Get(SprayKind.Coat, mats.Marker);
            }
            return mats.Takeoff;
        }

        /// <summary>The takeoff band's lime.</summary>
        public static readonly Color TakeoffColor = new Color(SprayPaint.Lime.R, SprayPaint.Lime.G, SprayPaint.Lime.B);

        /// <summary>
        /// A kicker seated on the snow ground gives (heights by local XZ), by the same seating and
        /// rejection rules as the chunk's own kickers: the entry edge at entry, running along dir
        /// (unit), turned yaw degrees. On success root is the kicker, unparented, at the seated
        /// entry, with its takeoff zone. False (root null) when the snow rejects it.
        /// </summary>
        public static bool TryPlaceKicker(ParkPiece piece, Vector2 entry, Vector2 dir, float yaw, Func<Vector2, float> ground, ParkMaterials mats, out GameObject root)
        {
            root = null;
            if (!IsKicker(piece) || ground == null) return false;

            Vector2 right = new Vector2(dir.y, -dir.x);
            if (!SeatKicker(piece, entry, dir, right, null, ground, out float h0)) return false;

            root = BuildKicker(piece, mats);
            root.transform.SetPositionAndRotation(new Vector3(entry.x, h0, entry.y), Quaternion.Euler(0f, yaw, 0f));
            return true;
        }

        #endregion

        #region Chunk Features

        /// <summary>
        /// Build the chunk's drop and halfpipe zones and plan its park lines. Call after the chunk
        /// mesh exists (heights come from SampleHeight). Each park feature adds its chunk-local
        /// footprint to reservations so scattered obstacles can stay clear of it. Each line with a
        /// piece also adds the snow it is ridden along to lines (when given): from its first
        /// piece's entry, through the gaps between pieces, to its last piece's run-out. Nothing
        /// here reads lines back, so the pieces stand where they would without it.
        /// </summary>
        public static void SpawnChunkFeatures(TerrainChunk chunk, int seed, TerrainFeatureSettings s, int zoneTier,
            ParkMaterials mats, List<ParkReservation> reservations, List<ParkReservation> lines = null)
        {
            if (chunk == null || s == null || !s.Enabled) return;
            if (reservations == null)
            {
                reservations = _scratchReservations;
                reservations.Clear();
            }

            double size = chunk.Size;
            double centreX = chunk.ChunkCoord.x * size;
            double centreZ = chunk.ChunkCoord.y * size;
            var ctx = new ChunkContext
            {
                Chunk = chunk,
                Seed = seed,
                Settings = s,
                Materials = mats,
                Reservations = reservations,
                Lines = lines,
                Size = chunk.Size,
                CentreX = centreX,
                CentreZ = centreZ,
                MinX = centreX - size * 0.5,
                MaxX = centreX + size * 0.5,
                MinZ = centreZ - size * 0.5,
                MaxZ = centreZ + size * 0.5
            };

            if (s.Drops) SpawnDropZones(in ctx);

            // Cabins and lodges; a failure there logs once and switches them off (StructureBuilder),
            // and the halfpipes and park lines below are built all the same
            if (StructureLayout.Enabled(s)) StructureBuilder.SpawnChunkStructures(chunk, seed, s, mats);

            if (s.Chutes) SpawnHalfpipeZones(in ctx);
            if (s.ParkLines && chunk.ChunkCoord.y >= 1) SpawnParkLines(in ctx, Mathf.Clamp(zoneTier, 0, 2));
        }

        private static void SpawnDropZones(in ChunkContext ctx)
        {
            int iMin = (int)Math.Floor(ctx.MinX / TerrainFeatures.DropCellX);
            int iMax = (int)Math.Floor(ctx.MaxX / TerrainFeatures.DropCellX);
            int jMin = (int)Math.Floor(ctx.MinZ / TerrainFeatures.DropCellZ);
            int jMax = (int)Math.Floor(ctx.MaxZ / TerrainFeatures.DropCellZ);
            Material marker = ctx.Materials != null ? ctx.Materials.Marker : null;

            for (int i = iMin; i <= iMax; i++)
            {
                for (int j = jMin; j <= jMax; j++)
                {
                    if (!TerrainFeatures.TryGetDrop(ctx.Seed, ctx.Settings, i, j, out DropFeature drop)) continue;

                    // Half-open ownership: exactly one chunk builds each drop's zone
                    if (drop.LipX < ctx.MinX || drop.LipX >= ctx.MaxX || drop.LipZ < ctx.MinZ || drop.LipZ >= ctx.MaxZ) continue;

                    float lx = (float)(drop.LipX - ctx.CentreX);
                    float lz = (float)(drop.LipZ - ctx.CentreZ);
                    float lipY = ctx.Chunk.SampleHeight(lx, lz);
                    var go = new GameObject(drop.IsCliff ? "CliffZone" : "DropZone");
                    ctx.Chunk.AdoptObject(go, new Vector3(lx, lipY, lz), Quaternion.identity);

                    // The zone spans the full-height core of the lip, a metre past it each side
                    float halfWidth = (float)drop.Core + 1f;
                    ConfigureZone(go, JumpController.RampType.CliffJump, true, Constants.Launch.DropMaxEntryAngle,
                        new Vector3(0f, 1.5f, -3f), new Vector3(halfWidth * 2f, 6f, 8f));

                    // A cliff's lip throws the rider higher than a drop's, to match the bigger face
                    if (drop.IsCliff) go.GetComponent<RampZone>().ExtraLaunchHeight = CliffExtraLaunchHeight;

                    // Poles either side of the lip, standing on the snow, so the edge reads from the
                    // run-up: orange for a drop, banded orange and black for a cliff
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * halfWidth;
                        float ground = GroundHeight(ctx.Chunk, lx + x, lz) - lipY;
                        string name = side < 0 ? "MarkerL" : "MarkerR";

                        if (drop.IsCliff) AddHazardPole(go.transform, name, new Vector3(x, ground, 0f), side, marker);
                        else AddVisualCube(go.transform, name, new Vector3(x, ground + 0.8f, 0f), Quaternion.identity, new Vector3(0.15f, 1.6f, 0.15f), marker);
                    }
                }
            }
        }

        /// <summary>
        /// A cliff's lip pole (CliffArt.BuildHazardPole, meshes shared by every cliff), its pennant
        /// flying away from the lane. No collider: riding past it is fine.
        /// </summary>
        private static void AddHazardPole(Transform zone, string name, Vector3 localPosition, int side, Material template)
        {
            Transform pole = ArtMeshFactory.AttachModel(HazardPoleKey, CliffArt.BuildHazardPole, zone, template);
            pole.name = name;
            pole.localPosition = localPosition;
            pole.localRotation = side < 0 ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;

            // Drawn like any prop, not on the zone's Ignore Raycast layer
            pole.gameObject.layer = 0;
            for (int i = 0; i < pole.childCount; i++)
            {
                pole.GetChild(i).gameObject.layer = 0;
            }
        }

        /// <summary>
        /// The snow's height at a chunk-local point, carried on past the chunk's edges along the
        /// slope at the edge (TerrainChunk.SampleHeight stops at the edge). Good to a few
        /// centimetres over the metre or two a lip pole, a fence span or a rock reaches past it.
        /// </summary>
        public static float GroundHeight(TerrainChunk chunk, float localX, float localZ)
        {
            if (chunk == null) return 0f;

            const float Step = 1f;
            float half = chunk.Size * 0.5f;
            float x = Mathf.Clamp(localX, -half, half);
            float z = Mathf.Clamp(localZ, -half, half);
            float edge = chunk.SampleHeight(x, z);
            float height = edge;

            if (localX != x)
            {
                float outward = localX > x ? 1f : -1f;
                height += (edge - chunk.SampleHeight(x - outward * Step, z)) / Step * Mathf.Abs(localX - x);
            }

            if (localZ != z)
            {
                float outward = localZ > z ? 1f : -1f;
                height += (edge - chunk.SampleHeight(x, z - outward * Step)) / Step * Mathf.Abs(localZ - z);
            }

            return height;
        }

        /// <summary>
        /// The snow's height at a chunk-local point for seating a cabin or a lodge, good to
        /// centimetres ten metres or more past the chunk's edges, where their eaves and corners can
        /// reach. Inside the chunk it is SampleHeight. Outside, only the terrain's smooth base is
        /// carried on along its slope at the edge (SampleHeight less the world-pure
        /// TerrainFeatures.HeightOffset there), and the exact HeightOffset at the point itself is
        /// added back: rollers and chutes past the edge are where the neighbour will build them,
        /// where GroundHeight's straight line is off by decimetres nine metres out.
        /// </summary>
        public static float StructureGroundHeight(TerrainChunk chunk, int seed, TerrainFeatureSettings s, float localX, float localZ)
        {
            if (chunk == null) return 0f;

            float half = chunk.Size * 0.5f;
            float x = Mathf.Clamp(localX, -half, half);
            float z = Mathf.Clamp(localZ, -half, half);
            if (x == localX && z == localZ) return chunk.SampleHeight(localX, localZ);

            // The base's slope over a few metres in from the edge (the base is smooth there; a
            // longer step also evens out the mesh's facets)
            const float Step = 8f;
            double originX = chunk.ChunkCoord.x * (double)chunk.Size;
            double originZ = chunk.ChunkCoord.y * (double)chunk.Size;
            double edge = BaseHeight(chunk, seed, s, originX, originZ, x, z);
            double height = edge;

            if (localX != x)
            {
                float outward = localX > x ? 1f : -1f;
                height += (edge - BaseHeight(chunk, seed, s, originX, originZ, x - outward * Step, z)) / Step * Math.Abs(localX - x);
            }

            if (localZ != z)
            {
                float outward = localZ > z ? 1f : -1f;
                height += (edge - BaseHeight(chunk, seed, s, originX, originZ, x, z - outward * Step)) / Step * Math.Abs(localZ - z);
            }

            return (float)(height + TerrainFeatures.HeightOffset(seed, s, originX + localX, originZ + localZ));
        }

        // The chunk's height at a local point inside it, less the terrain features there
        private static double BaseHeight(TerrainChunk chunk, int seed, TerrainFeatureSettings s, double originX, double originZ, float x, float z)
        {
            return chunk.SampleHeight(x, z) - TerrainFeatures.HeightOffset(seed, s, originX + x, originZ + z);
        }

        /// <summary>Button-only HalfpipeLip zones along both upper walls of well-formed chute stretches.</summary>
        private static void SpawnHalfpipeZones(in ChunkContext ctx)
        {
            int slices = Mathf.Max(1, Mathf.FloorToInt(ctx.Size / 32f));
            float sliceLength = ctx.Size / slices;
            int laneMin = TerrainFeatures.LaneOf(ctx.MinX);
            int laneMax = TerrainFeatures.LaneOf(ctx.MaxX);

            for (int lane = laneMin; lane <= laneMax; lane++)
            {
                if (!TerrainFeatures.TryGetChute(ctx.Seed, ctx.Settings, lane, out double jitter, out double phase)) continue;

                for (int k = 0; k < slices; k++)
                {
                    double z = ctx.MinZ + (k + 0.5) * sliceLength;
                    if (TerrainFeatures.ChutePresence(ctx.Seed, ctx.Settings, lane, z) < 0.6) continue;

                    double centre = TerrainFeatures.ChuteCentre(lane, z, jitter, phase);
                    float yaw = (float)(Math.Atan(TerrainFeatures.ChuteCentreSlope(z, phase)) * 180.0 / Math.PI);

                    for (int side = 1; side >= -1; side -= 2)
                    {
                        double x = centre + side * TerrainFeatures.ChuteZoneOffset;
                        if (x < ctx.MinX || x >= ctx.MaxX) continue;

                        float lx = (float)(x - ctx.CentreX);
                        float lz = (float)(z - ctx.CentreZ);
                        var go = new GameObject("HalfpipeZone");
                        ctx.Chunk.AdoptObject(go, new Vector3(lx, ctx.Chunk.SampleHeight(lx, lz), lz), Quaternion.Euler(0f, yaw, 0f));
                        ConfigureZone(go, JumpController.RampType.HalfpipeLip, false, 90f,
                            new Vector3(0f, 0.5f, 0f), new Vector3(12f, 7f, sliceLength));
                    }
                }
            }
        }

        /// <summary>
        /// One to three line slots (by zone tier), each filled by chance with a line running within
        /// 10 degrees of the fall line through the chunk. Lines start and end at least 40 m apart.
        /// Chunk (0, 1) always gets the onboarding line straight ahead of the spawn.
        /// </summary>
        private static void SpawnParkLines(in ChunkContext ctx, int zoneTier)
        {
            Vector2Int coord = ctx.Chunk.ChunkCoord;
            var rng = new System.Random(unchecked((int)TerrainFeatures.Hash(ctx.Seed, coord.x, coord.y, TerrainFeatures.SaltPark)));
            int slots = zoneTier == 0 ? 1 : (zoneTier == 1 ? 2 : 3);
            _acceptedLines.Clear();

            for (int slot = 0; slot < slots; slot++)
            {
                bool forced = coord.x == 0 && coord.y == 1 && slot == 0;
                if (!forced && rng.NextDouble() >= ctx.Settings.ParkLineChance) continue;

                for (int attempt = 0; attempt < LineAttempts; attempt++)
                {
                    double r1 = rng.NextDouble();
                    double r2 = rng.NextDouble();
                    float x0 = forced ? 0f : (float)(-LineSpreadX + 2f * LineSpreadX * r1);
                    float yaw = forced ? 0f : (float)(-LineMaxYaw + 2f * LineMaxYaw * r2);
                    float yawRad = yaw * Mathf.Deg2Rad;

                    Vector2 dir = new Vector2(Mathf.Sin(yawRad), Mathf.Cos(yawRad));
                    Vector2 right = new Vector2(Mathf.Cos(yawRad), -Mathf.Sin(yawRad));
                    Vector2 start = new Vector2(x0, LineStartZ);
                    float length = LineSpanZ / Mathf.Cos(yawRad);
                    float xEnd = x0 + Mathf.Sin(yawRad) * length;
                    if (Mathf.Abs(xEnd) > LineMaxEndX || CrowdsAcceptedLine(x0, xEnd)) continue;

                    _acceptedLines.Add(new Vector2(x0, xEnd));
                    WalkLine(in ctx, rng, zoneTier, forced, start, dir, right, yaw, length);
                    break;
                }
            }

            _acceptedLines.Clear();
        }

        private static bool CrowdsAcceptedLine(float x0, float xEnd)
        {
            for (int i = 0; i < _acceptedLines.Count; i++)
            {
                Vector2 line = _acceptedLines[i];
                if (Mathf.Abs(x0 - line.x) < LineMinSeparation || Mathf.Abs(xEnd - line.y) < LineMinSeparation) return true;
            }
            return false;
        }

        /// <summary>
        /// Place pieces along one line, each clear of other lines and of terrain features, then
        /// note the snow the line is ridden along (AddRiddenSnow).
        /// </summary>
        private static void WalkLine(in ChunkContext ctx, System.Random rng, int zoneTier, bool forced,
            Vector2 start, Vector2 dir, Vector2 right, float yaw, float length)
        {
            int lineStart = ctx.Reservations.Count;
            float distance = forced ? OnboardingFirstEntry : (float)(6.0 + 10.0 * rng.NextDouble());
            int forcedIndex = 0;

            // Along the line: the first piece's entry, and the end of the last piece's run-out
            bool anyBuilt = false;
            float riddenFrom = 0f;
            float riddenTo = 0f;

            for (int guard = 0; guard < LinePieceGuard; guard++)
            {
                // The onboarding line opens with a small kicker, then a fun box
                ParkPiece piece;
                if (forced && forcedIndex < 2)
                {
                    piece = forcedIndex == 0 ? ParkPiece.KickerSmall : ParkPiece.FunBox;
                    forcedIndex++;
                }
                else
                {
                    piece = Pick(zoneTier, rng.NextDouble());
                }

                float foot = Footprint[(int)piece];
                float after = After[(int)piece];
                if (distance + foot + after > length) break;

                Vector2 entry = start + dir * distance;
                bool built = FootprintClear(in ctx, lineStart, piece, entry, dir, right)
                    && (IsKicker(piece)
                        ? TryBuildKicker(in ctx, piece, entry, dir, right, yaw)
                        : TryBuildBox(in ctx, piece, entry, dir, right, yaw));

                if (built)
                {
                    if (!anyBuilt) riddenFrom = distance;
                    anyBuilt = true;

                    // Past the last piece, clear snow as far as the next entry would have come at the soonest
                    riddenTo = distance + foot + Gap[(int)piece];
                    distance += foot + Gap[(int)piece] + (float)(GapJitter * rng.NextDouble());
                }
                else
                {
                    distance += !forced && ctx.Settings.Hills ? HillRetryStep : RetryStep;
                }
            }

            if (anyBuilt) AddRiddenSnow(in ctx, start + dir * riddenFrom, dir, riddenTo - riddenFrom);
        }

        /// <summary>
        /// The snow a line is ridden along, from its first piece's entry to the end of its last
        /// piece's run-out, RiddenHalfWidth either side of its axis. The pieces' reservations leave
        /// holes in it: up to 8 m after a box, 12 m more for each piece that could not be built,
        /// and a last box's run-out past the 14 m its own reservation takes. It goes in a list of
        /// its own, which only the forest and the ground items read: among the reservations it
        /// would turn later lines' pieces away (FootprintClear) and move the props, scattered
        /// trees, rocks, coins and rails, which keep off the reservations.
        /// </summary>
        private static void AddRiddenSnow(in ChunkContext ctx, Vector2 from, Vector2 dir, float length)
        {
            if (ctx.Lines == null) return;

            ctx.Lines.Add(new ParkReservation
            {
                Origin = from,
                Dir = dir,
                Length = length,
                HalfWidthStart = RiddenHalfWidth,
                HalfWidthEnd = RiddenHalfWidth
            });
        }

        private static ParkPiece Pick(int zoneTier, double u)
        {
            float[] weights = PieceWeights[zoneTier];
            double cumulative = 0;
            int last = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0f) continue;
                cumulative += weights[i];
                last = i;
                if (u < cumulative) return (ParkPiece)i;
            }
            return (ParkPiece)last;   // only reached through float rounding of the weight sum
        }

        /// <summary>
        /// The piece's body (and, for kickers, its landing) stays inside the chunk, off rollers,
        /// chutes and drops, and out of earlier lines' reservations. Pieces of the same line may
        /// sit in each other's landing fan. A kicker's whole landing keeps CabinLandingMargin off
        /// the solid parts of cabins and lodges (it may still cross a cabin's drift, which is
        /// snow to ride).
        /// </summary>
        private static bool FootprintClear(in ChunkContext ctx, int lineStart, ParkPiece piece, Vector2 entry, Vector2 dir, Vector2 right)
        {
            float foot = Footprint[(int)piece];
            float after = After[(int)piece];
            float halfWidth = BodyHalfWidth[(int)piece];
            float bound = ctx.Size * 0.5f - ChunkEdgeMargin;

            // Kickers launch anywhere within KickerMaxEntryAngle of their axis. Only this chunk clears
            // trees from the landing fan, so the angled landings must stay inside it too.
            if (IsKicker(piece))
            {
                float angle = Constants.Launch.KickerMaxEntryAngle * Mathf.Deg2Rad;
                Vector2 lip = entry + dir * foot;
                Vector2 along = dir * (Mathf.Cos(angle) * after);
                Vector2 across = right * (Mathf.Sin(angle) * after);
                Vector2 leftLanding = lip + along - across;
                Vector2 rightLanding = lip + along + across;
                if (Mathf.Abs(leftLanding.x) > bound || Mathf.Abs(leftLanding.y) > bound
                    || Mathf.Abs(rightLanding.x) > bound || Mathf.Abs(rightLanding.y) > bound)
                {
                    return false;
                }
            }

            for (int ti = 0; ti < 6; ti++)
            {
                float t = ti switch
                {
                    0 => -8f,
                    1 => 0f,
                    2 => foot * 0.5f,
                    3 => foot,
                    4 => foot + after * 0.5f,
                    _ => foot + after
                };

                for (int li = -1; li <= 1; li++)
                {
                    Vector2 p = entry + dir * t + right * (li * halfWidth);
                    if (t <= foot && (Mathf.Abs(p.x) > bound || Mathf.Abs(p.y) > bound)) return false;
                    if (TerrainFeatures.BlocksPark(ctx.Seed, ctx.Settings, ctx.CentreX + p.x, ctx.CentreZ + p.y)) return false;

                    for (int r = 0; r < lineStart; r++)
                    {
                        if (ctx.Reservations[r].Contains(p.x, p.y)) return false;
                    }
                }
            }

            // Those rows sit up to 55 m apart past the lip, and a lodge keeps park lines off only
            // 37.6 m down the slope, so one can stand between them; riders also land anywhere in
            // the fan. So the whole landing, as TryBuildKicker reserves it, keeps
            // CabinLandingMargin off every cabin's and lodge's solid parts, and off every crag and A-frame, and never
            // reaches a snow belt.
            if (IsKicker(piece))
            {
                Vector2 lip = entry + dir * foot;
                ParkReservation landing = KickerLanding(piece, lip, dir);
                Vector2 far = lip + dir * landing.Length;
                SetLandingCorner(in ctx, 0, lip - right * landing.HalfWidthStart);
                SetLandingCorner(in ctx, 1, lip + right * landing.HalfWidthStart);
                SetLandingCorner(in ctx, 2, far + right * landing.HalfWidthEnd);
                SetLandingCorner(in ctx, 3, far - right * landing.HalfWidthEnd);
                if (StructureLayout.MeetsSolid(ctx.Seed, ctx.Settings, _landingCorners, StructureLayout.CabinLandingMargin)) return false;
                if (CragLayout.Meets(ctx.Seed, ctx.Settings, _landingCorners, StructureLayout.CabinLandingMargin)) return false;
                if (AFrameLayout.Meets(ctx.Seed, ctx.Settings, _landingCorners, StructureLayout.CabinLandingMargin)) return false;
                if (SnowBeltLayout.Meets(ctx.Seed, ctx.Settings, _landingCorners, 0)) return false;
            }

            return true;
        }

        // Corner k of _landingCorners, in world metres, from a chunk-local point
        private static void SetLandingCorner(in ChunkContext ctx, int k, Vector2 local)
        {
            _landingCorners[2 * k] = ctx.CentreX + local.x;
            _landingCorners[2 * k + 1] = ctx.CentreZ + local.y;
        }

        /// <summary>
        /// The landing a kicker keeps clear past its lip: After long, 3 m wider than the deck
        /// either side at the lip and widening by 0.6 m a metre (31 degrees, past the 30 a rider
        /// launches off the axis). TryBuildKicker reserves it; FootprintClear tests it first.
        /// </summary>
        private static ParkReservation KickerLanding(ParkPiece piece, Vector2 lip, Vector2 dir)
        {
            GetKickerDims(piece, out float width, out _, out _, out _, out _);
            float halfWidth = width * 0.5f;
            float after = After[(int)piece];
            return new ParkReservation
            {
                Origin = lip,
                Dir = dir,
                Length = after,
                HalfWidthStart = halfWidth + 3f,
                HalfWidthEnd = halfWidth + 3f + 0.6f * after
            };
        }

        /// <summary>
        /// Where a kicker's entry edge sits on the snow (the chunk's, or ground's when given), and
        /// whether the snow takes it: none floating under the lip and none swallowing it.
        /// </summary>
        private static bool SeatKicker(ParkPiece piece, Vector2 entry, Vector2 dir, Vector2 right,
            TerrainChunk chunk, Func<Vector2, float> ground, out float h0)
        {
            GetKickerDims(piece, out float width, out float zLip, out float yLip, out float yBottom, out float flare);
            float halfWidth = width * 0.5f;

            // Seat the entry edge just under the lowest snow across its width
            h0 = Mathf.Min(Snow(chunk, ground, entry),
                Mathf.Min(Snow(chunk, ground, entry + right * halfWidth), Snow(chunk, ground, entry - right * halfWidth))) - 0.02f;

            // Snow falling away under the lip would leave the bottom floating
            Vector2 lip = entry + dir * zLip;
            float floorY = h0 + yBottom + 0.15f;
            float lipSnow = Snow(chunk, ground, lip);
            if (lipSnow < floorY
                || Snow(chunk, ground, lip + right * (halfWidth + flare)) < floorY
                || Snow(chunk, ground, lip - right * (halfWidth + flare)) < floorY)
            {
                return false;
            }

            // Snow rising toward the lip would swallow it; on a cross-slope that happens at a corner first
            float lipClear = h0 + yLip - 0.6f;
            if (lipSnow > lipClear
                || Snow(chunk, ground, lip + right * halfWidth) > lipClear
                || Snow(chunk, ground, lip - right * halfWidth) > lipClear)
            {
                return false;
            }
            return true;
        }

        private static float Snow(TerrainChunk chunk, Func<Vector2, float> ground, Vector2 local)
        {
            return ground != null ? ground(local) : Height(chunk, local);
        }

        private static bool TryBuildKicker(in ChunkContext ctx, ParkPiece piece, Vector2 entry, Vector2 dir, Vector2 right, float yaw)
        {
            TerrainChunk chunk = ctx.Chunk;
            if (!SeatKicker(piece, entry, dir, right, chunk, null, out float h0)) return false;
            GetKickerDims(piece, out _, out float zLip, out _, out _, out _);
            Vector2 lip = entry + dir * zLip;

            GameObject root = BuildKicker(piece, ctx.Materials);
            chunk.AdoptObject(root, new Vector3(entry.x, h0, entry.y), Quaternion.Euler(0f, yaw, 0f));

            int index = (int)piece;
            ctx.Reservations.Add(new ParkReservation
            {
                Origin = entry - dir * 8f,
                Dir = dir,
                Length = 8f + zLip,
                HalfWidthStart = BodyHalfWidth[index] + 2f,
                HalfWidthEnd = BodyHalfWidth[index] + 2f
            });
            ctx.Reservations.Add(KickerLanding(piece, lip, dir));
            return true;
        }

        private static bool TryBuildBox(in ChunkContext ctx, ParkPiece piece, Vector2 entry, Vector2 dir, Vector2 right, float yaw)
        {
            TerrainChunk chunk = ctx.Chunk;
            float length = Footprint[(int)piece];
            Vector2 end = entry + dir * length;
            float hEntry = Height(chunk, entry);
            float hEnd = Height(chunk, end);

            // Boxes follow the fall line: downhill, but not steeply
            float pitch = Mathf.Atan2(hEntry - hEnd, length) * Mathf.Rad2Deg;
            if (pitch < MinBoxPitch || pitch > MaxBoxPitch) return false;

            // The snow must follow the chord along the box and be level across both ends
            for (int i = 1; i <= 3; i++)
            {
                float t = i * 0.25f;
                if (Mathf.Abs(Height(chunk, entry + dir * (length * t)) - (hEntry + (hEnd - hEntry) * t)) > 0.15f) return false;
            }
            if (Mathf.Abs(Height(chunk, entry + right * 1.6f) - Height(chunk, entry - right * 1.6f)) > 0.3f
                || Mathf.Abs(Height(chunk, end + right * 1.6f) - Height(chunk, end - right * 1.6f)) > 0.3f)
            {
                return false;
            }

            // Positive Euler X tips +Z down; the pitched axis lies on the sampled chord, so the
            // deck heights above the snow hold along the whole box
            GameObject root = BuildBox(piece, ctx.Materials);
            chunk.AdoptObject(root, new Vector3(entry.x, hEntry, entry.y), Quaternion.Euler(pitch, yaw, 0f));

            ctx.Reservations.Add(new ParkReservation
            {
                Origin = entry - dir * 8f,
                Dir = dir,
                Length = 8f + length + 14f,
                HalfWidthStart = 6f,
                HalfWidthEnd = 6f
            });
            return true;
        }

        private static float Height(TerrainChunk chunk, Vector2 local)
        {
            return chunk.SampleHeight(local.x, local.y);
        }

        #endregion
    }
}
