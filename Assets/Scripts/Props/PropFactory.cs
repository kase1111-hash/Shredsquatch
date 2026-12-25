using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Props
{
    /// <summary>
    /// Builds the props PropLayout plans: the model (shared meshes from ArtMeshFactory), the
    /// colliders and the behaviour. A prop's root stands on the snow at its plan's spot; hit
    /// volumes are triggers on Default, except a Christmas tree's trunk, which is solid on the
    /// Obstacles layer and tagged Tree like every other tree.
    /// </summary>
    internal static class PropFactory
    {
        private const string TreeTag = "Tree";
        private const int MaxBalloons = 5;

        // Sinking a prop a little into the snow hides the gap a slope leaves under one side
        private const float Sink = 0.06f;

        private static readonly int[] _colours = new int[MaxBalloons];
        private static Material _snow;
        private static Mesh _treeHull;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _snow = null;
            _treeHull = null;
        }

        /// <summary>
        /// How high (chunk-local) a prop's root goes at chunk-local (x, z): the lowest snow under
        /// its footprint, a little below, so nothing hangs in the air on a slope.
        /// </summary>
        public static float BaseHeight(PropPlan plan, TerrainChunk chunk, float x, float z)
        {
            float reach;
            switch (plan.Kind)
            {
                case PropKind.Snowman: reach = 0.45f; break;
                case PropKind.Balloons: reach = 0.15f; break;
                case PropKind.ChristmasTree: reach = 0.9f; break;
                default: reach = (float)PropLayout.SignHalfWidth(plan.Kind, plan.Text); break;
            }

            // The footprint's middle and four points round it (a sign's along its board)
            float radians = plan.Yaw * Mathf.Deg2Rad;
            float ax = Mathf.Cos(radians), az = -Mathf.Sin(radians);
            bool sign = plan.Kind == PropKind.TrailSign || plan.Kind == PropKind.WarningSign || plan.Kind == PropKind.InfoSign;

            float lowest = chunk.SampleHeight(x, z);
            for (int k = 0; k < 4; k++)
            {
                float u = (k & 1) == 0 ? reach : -reach;
                float px, pz;
                if (k < 2 || sign)
                {
                    float along = k < 2 ? u : u * 0.5f;
                    px = x + ax * along;
                    pz = z + az * along;
                }
                else
                {
                    px = x - az * u;
                    pz = z + ax * u;
                }
                lowest = Mathf.Min(lowest, chunk.SampleHeight(px, pz));
            }
            return lowest - Sink;
        }

        /// <summary>The prop for a plan, not yet placed (null for an unknown kind).</summary>
        public static GameObject Build(PropPlan plan, Material template)
        {
            switch (plan.Kind)
            {
                case PropKind.Snowman: return BuildSnowman(plan, template);
                case PropKind.Balloons: return BuildBalloons(plan, template);
                case PropKind.ChristmasTree: return BuildChristmasTree(plan, template);
                case PropKind.TrailSign:
                case PropKind.WarningSign:
                case PropKind.InfoSign:
                    return BuildSign(plan, template);
                default:
                    return null;
            }
        }

        private static GameObject BuildSnowman(PropPlan plan, Material template)
        {
            int look = ((plan.Variant % PropArt.SnowmanLooks) + PropArt.SnowmanLooks) % PropArt.SnowmanLooks;
            var root = new GameObject("Snowman");

            var trigger = root.AddComponent<CapsuleCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.55f;
            trigger.height = 1.9f;
            trigger.center = new Vector3(0f, 0.95f, 0f);

            Transform holder = Child("Look", root.transform);
            Transform art = ArtMeshFactory.AttachModel("Prop/Snowman/" + look, () => PropArt.Snowman(look), holder, template);
            Shadows(art, "Twigs", false);

            root.AddComponent<SnowmanProp>().Init(look, template, trigger, holder, art);
            return root;
        }

        private static GameObject BuildSign(PropPlan plan, Material template)
        {
            string text = plan.Text ?? string.Empty;
            float width, top;
            string key;
            System.Func<ArtModel> build;

            switch (plan.Kind)
            {
                case PropKind.TrailSign:
                {
                    int difficulty = plan.Variant;
                    width = PropArt.TrailSignWidth(text);
                    top = PropArt.TrailSignTop;
                    key = "Prop/Trail/" + difficulty + "/" + text;
                    build = () => PropArt.TrailSign(difficulty, text);
                    break;
                }
                case PropKind.WarningSign:
                    width = PropArt.WarningSignWidth(text);
                    top = PropArt.WarningSignTop;
                    key = "Prop/Warning/" + text;
                    build = () => PropArt.WarningSign(text);
                    break;
                default:
                {
                    int style = plan.Variant;
                    width = PropArt.InfoSignWidth(text);
                    top = PropArt.InfoTopOf(text);
                    key = "Prop/Info/" + style + "/" + text;
                    build = () => PropArt.InfoSign(text, style);
                    break;
                }
            }

            var root = new GameObject(plan.Kind.ToString());
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, top * 0.5f, 0f);
            trigger.size = new Vector3(width + 0.1f, top, 0.45f);

            Transform pivot = Child("Pivot", root.transform);
            Transform art = ArtMeshFactory.AttachModel(key, build, pivot, template);
            Shadows(art, PropArt.InkPart, false);
            Shadows(art, PropArt.LettersPart, false);
            Shadows(art, PropArt.SymbolPart, false);

            root.AddComponent<SignProp>().Init(plan.Kind, top, pivot, SnowMaterial(template));
            return root;
        }

        private static GameObject BuildBalloons(PropPlan plan, Material template)
        {
            int count = Mathf.Clamp(plan.Count, 1, MaxBalloons);
            var root = new GameObject("Balloons");
            Transform stake = ArtMeshFactory.AttachModel("Prop/BalloonStake", PropArt.BalloonStake, root.transform, template);

            PropLayout.BalloonColours(plan.Seed, count, _colours);
            float tieY = PropArt.BalloonTieY;

            for (int i = 0; i < count; i++)
            {
                int colour = _colours[i];
                int height = PropLayout.BalloonHeight(plan.Seed, i);
                PropLayout.BalloonLean(plan.Seed, i, count, out float heading, out float tilt);

                Transform balloon = Child("Balloon", root.transform);
                balloon.localPosition = new Vector3(0f, tieY, 0f);
                balloon.localRotation = Quaternion.Euler(0f, heading, 0f);

                Transform look = Child("Look", balloon);
                Transform sway = Child("Sway", look);
                sway.localRotation = Quaternion.Euler(tilt, 0f, 0f);
                ArtMeshFactory.AttachModel("Prop/Balloon/" + colour + "/" + height, () => PropArt.Balloon(colour, height), sway, template);

                // Hit volume: the balloon and the lower ribbon, down to about the rider's waist,
                // so riding through the bunch pops the balloons it passes
                float centre = PropArt.BalloonCentre(height);
                Vector3 middle = sway.localRotation * new Vector3(0f, centre, 0f);
                float bottom = 0.75f;
                float topY = middle.y + PropArt.BalloonRadius * PropArt.BalloonStretch + 0.04f;

                var trigger = balloon.gameObject.AddComponent<CapsuleCollider>();
                trigger.isTrigger = true;
                trigger.direction = 1;
                trigger.radius = 0.36f;
                trigger.height = topY - bottom;
                trigger.center = new Vector3(middle.x, (topY + bottom) * 0.5f, middle.z);

                float phase = (float)TerrainFeatures.U01(plan.Seed, i, 3, PropLayout.SaltVariant) * 6f;
                balloon.gameObject.AddComponent<BalloonProp>().Init(look, sway, i == 0 ? stake : null, trigger, centre, phase);
            }
            return root;
        }

        private static GameObject BuildChristmasTree(PropPlan plan, Material template)
        {
            var root = new GameObject("ChristmasTree");
            int obstacles = LayerMask.NameToLayer("Obstacles");
            if (obstacles >= 0) root.layer = obstacles;
            root.tag = TreeTag;

            // The trunk, solid like a pine's (and, like a pine's, the Sasquatch can knock it flying).
            // It stops below the narrow top, inside the cone the shots land on
            var trunk = root.AddComponent<CapsuleCollider>();
            trunk.radius = PropArt.TreeTrunkRadius;
            trunk.height = PropArt.TreeTrunkHeight;
            trunk.center = new Vector3(0f, PropArt.TreeTrunkHeight * 0.5f, 0f);
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.mass = 60f;

            // Where shots land: triggers on Default fitted to the branches (a cone) and the star
            // (a flat box), so a throw beside the narrow top flies on past it
            Transform zone = Child("ShotZone", root.transform);
            zone.gameObject.layer = 0;
            var shots = zone.gameObject.AddComponent<MeshCollider>();
            shots.convex = true;
            shots.sharedMesh = TreeHull();
            shots.isTrigger = true;
            var star = zone.gameObject.AddComponent<BoxCollider>();
            star.isTrigger = true;
            star.center = new Vector3(0f, PropArt.TreeStarY, 0f);
            star.size = new Vector3(PropArt.TreeStarReach * 2f, PropArt.TreeStarReach * 2f, PropArt.TreeStarDepth * 2f);

            Transform look = Child("Look", root.transform);
            look.gameObject.layer = 0;
            Transform art = ArtMeshFactory.AttachModel("Prop/ChristmasTree", PropArt.ChristmasTree, look, template);
            for (int i = 0; i < 3; i++) Shadows(art, PropArt.TreeLightPart(i), false);

            float phase = (float)TerrainFeatures.U01(plan.Seed, 0, 4, PropLayout.SaltVariant) * 2f;
            root.AddComponent<ChristmasTreeProp>().Init(look, art, phase);
            return root;
        }

        // The Christmas tree's shot cone (PropArt's corners round the foot of the branches and
        // an apex above the star), built once and shared by every tree
        private static Mesh TreeHull()
        {
            if (_treeHull != null) return _treeHull;

            int sides = PropArt.TreeHullSides;
            var vertices = new Vector3[sides + 1];
            for (int i = 0; i < sides; i++)
            {
                Vec3 corner = PropArt.TreeHullCorner(i);
                vertices[i] = new Vector3(corner.X, corner.Y, corner.Z);
            }
            vertices[sides] = new Vector3(0f, PropArt.TreeHullTopY, 0f);

            // The sides up to the apex and the base as a fan, all wound to face out
            var triangles = new int[(sides * 2 - 2) * 3];
            int t = 0;
            for (int i = 0; i < sides; i++)
            {
                triangles[t++] = i;
                triangles[t++] = (i + 1) % sides;
                triangles[t++] = sides;
            }
            for (int i = 1; i < sides - 1; i++)
            {
                triangles[t++] = 0;
                triangles[t++] = i + 1;
                triangles[t++] = i;
            }

            _treeHull = new Mesh { name = "ChristmasTreeHull" };
            _treeHull.vertices = vertices;
            _treeHull.triangles = triangles;
            _treeHull.RecalculateBounds();
            return _treeHull;
        }

        private static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name);
            child.layer = parent.gameObject.layer;
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        private static void Shadows(Transform art, string part, bool cast)
        {
            Transform child = art != null ? art.Find(part) : null;
            MeshRenderer renderer = child != null ? child.GetComponent<MeshRenderer>() : null;
            if (renderer != null) renderer.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        // The snow a hit knocks off a sign
        private static Material SnowMaterial(Material template)
        {
            if (_snow == null)
            {
                var part = new ArtPart { Name = PropArt.SnowPart, Color = new ArtColor(0.95f, 0.97f, 1f), Smoothness = 0.3f };
                _snow = ArtMeshFactory.GetMaterial(part, template);
            }
            return _snow;
        }
    }
}
