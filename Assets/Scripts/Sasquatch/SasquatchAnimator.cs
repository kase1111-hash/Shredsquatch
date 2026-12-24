using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Tracks;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// Procedurally animates the Sasquatch. Replaces the placeholder capsule with a furry body
    /// (legs, long arms, head with glowing eyes) and drives it with SasquatchGait: a loping bound
    /// matched to how fast it is really covering ground, a roar when it appears, a dazed swat
    /// while repelled and a lunge when it catches the rider. The body's parts carry the models
    /// of SasquatchArt (a face, a crest and mane, claws), which move with them. A snowball stun
    /// leaves it reeling on top of that: swaying on sagging knees, head lolling round, arms hanging
    /// limp, with a ring of gold stars circling over its head. Off a cliff's edge it opens its arms and
    /// legs for the fall, and up a wall it reaches overhead.
    /// </summary>
    public class SasquatchAnimator : MonoBehaviour
    {
        [Header("Look")]
        [SerializeField] private Color _furColor = new Color(0.3f, 0.2f, 0.1f);
        [SerializeField] private Color _eyeColor = new Color(1f, 0.15f, 0.05f);
        [SerializeField] private float _eyeGlow = 3f;

        private const float MaxMeasuredSpeed = 60f;   // m/s; ignores teleports
        private const float FurSmoothness = 0.1f;
        private const float TorsoWidth = 1.0f;
        private const float TorsoDepth = 0.75f;
        private static readonly Vector3 HeadSize = new Vector3(0.62f, 0.6f, 0.66f);
        private const float EyeSize = 0.09f;
        private const float UpperArmThickness = 0.3f;
        private const float ForearmThickness = 0.26f;
        private const float HandSize = 0.34f;
        private const float ThighThickness = 0.4f;
        private const float ShinThickness = 0.32f;
        private static readonly Vector3 FootSize = new Vector3(0.32f, 0.16f, 0.56f);

        // The foot models sit this far ahead of the ankle; each print is the foot's size
        private static readonly Vector3 FootReach = new Vector3(0f, 0f, 0.12f);
        private static readonly Vector3 FootOffset = new Vector3(0f, -0.05f, 0.12f);     // the box's middle from the ankle
        private const float PrintStrength = 0.9f;

        // Dazed: a slow sway round in a loop, the head lolling faster, stars wheeling overhead
        private const float DazeSwaySpeed = 4.2f;       // radians per second
        private const float DazeHeadSpeed = 7.5f;
        private const float DazeFollowRate = 14f;
        private const float StarHeight = 0.55f;         // above the middle of the head
        private const float StarSpinSpeed = 260f;       // degrees per second
        private const string StarsKey = "Throwing/DizzyStars";

        private SasquatchAI _ai;
        private readonly SasquatchGait _gait = new SasquatchGait();

        private Material _furMaterial;      // the fur it is built with: the prefab's, or a brown of its own
        private bool _ownsFurMaterial;
        private Material _skinMaterial;     // a recoloured copy of the fur while a skin is worn
        private Material _eyeMaterial;
        private readonly List<Renderer> _furRenderers = new List<Renderer>();

        private Vector3 _lastPosition;
        private bool _hasLastPosition;
        private float _speed;

        private Transform _model;
        private Transform _torso, _head, _eyeLeft, _eyeRight;
        private Transform _upperArmLeft, _forearmLeft, _handLeft;
        private Transform _upperArmRight, _forearmRight, _handRight;
        private Transform _thighLeft, _shinLeft, _footLeft;
        private Transform _thighRight, _shinRight, _footRight;

        private float _daze;
        private float _dazeTime;
        private Transform _stars;
        private bool _starsFailed;
        private float _starSpin;

        // In the air off a cliff (or up a wall): how far into the leap's pose it is, and how much of that is a climb
        private const float LeapFollowRate = 12f;
        private float _leap;
        private float _leapUp;

        private void Awake()
        {
            _ai = GetComponent<SasquatchAI>();
            CourseOrigin.Shifted += HandleShifted;
            EnsureModel();
            ApplyPose(_gait.Pose);

            // Subscribed for the object's lifetime: the AI keeps it inactive until it spawns
            if (_ai != null)
            {
                _ai.OnSpawn += HandleSpawn;
                _ai.OnCatchPlayer += HandleCatch;
            }
        }

        // The world moved: how far it has come since the last frame is measured from the moved place
        private void HandleShifted(Vector3 delta)
        {
            _lastPosition += delta;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (_ai != null)
            {
                _ai.OnSpawn -= HandleSpawn;
                _ai.OnCatchPlayer -= HandleCatch;
            }

            if (_ownsFurMaterial && _furMaterial != null) Destroy(_furMaterial);
            if (_skinMaterial != null) Destroy(_skinMaterial);
            if (_eyeMaterial != null) Destroy(_eyeMaterial);
        }

        /// <summary>
        /// Wear a skin: the same body with its fur and eyes recoloured. The fur is a copy of the
        /// material the body was built with (never the shared asset), so RestoreLook can undo it.
        /// </summary>
        public void ApplyLook(Color fur, float furGlow, Color eyes, float eyeGlow)
        {
            EnsureModel();

            Material previous = _skinMaterial;
            _skinMaterial = ProceduralRig.CreateMaterial(_furMaterial, fur);
            if (furGlow > 0f) ProceduralRig.SetEmission(_skinMaterial, fur * furGlow);

            SetFur(_skinMaterial);
            SetEyes(eyes, eyeGlow);

            if (previous != null) Destroy(previous);
        }

        /// <summary>Back to the fur and eyes the body was built with.</summary>
        public void RestoreLook()
        {
            EnsureModel();

            SetFur(_furMaterial);
            SetEyes(_eyeColor, _eyeGlow);

            if (_skinMaterial != null) Destroy(_skinMaterial);
            _skinMaterial = null;
        }

        private void SetFur(Material material)
        {
            for (int i = 0; i < _furRenderers.Count; i++)
            {
                if (_furRenderers[i] != null) _furRenderers[i].sharedMaterial = material;
            }
        }

        private void SetEyes(Color color, float glow)
        {
            if (_eyeMaterial == null) return;

            _eyeMaterial.color = color;
            ProceduralRig.SetEmission(_eyeMaterial, color * glow);
        }

        /// <summary>
        /// Stand as someone else's gait says: for a Sasquatch with no AI whose component is switched off, on
        /// the credits' stage. (Switched on, the next frame takes its own pose again.)
        /// </summary>
        public void Hold(in SasquatchPose pose)
        {
            EnsureModel();
            ApplyPose(pose);
        }

        /// <summary>
        /// Build the body once. Normally from Awake, but a skin can be applied by a component
        /// whose Awake ran first.
        /// </summary>
        private void EnsureModel()
        {
            if (_model == null) BuildModel();
        }

        private void OnEnable()
        {
            _hasLastPosition = false;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            MeasureSpeed(dt);

            bool repelled = _ai != null && _ai.IsRepelled;
            float phase = _gait.Phase;
            SasquatchPose pose = _gait.Step(_speed, repelled, dt);
            LeavePrints(phase, _gait.Phase, pose);

            _leap = ProceduralAnimation.Damp(_leap, _ai != null && _ai.IsLeaping ? 1f : 0f, LeapFollowRate, dt);
            _leapUp = ProceduralAnimation.Damp(_leapUp, _ai != null && _ai.IsLeapingUp ? 1f : 0f, LeapFollowRate, dt);
            if (_leap > 0.001f) pose = Leaping(pose, _leap, _leapUp);

            UpdateDaze(dt);
            if (_daze > 0.001f) pose = Dazed(pose, _daze, _dazeTime);

            ApplyPose(pose);
            PlaceStars(pose, dt);
        }

        /// <summary>Each foot that came down this frame leaves a print in the snow (only in a run, while it chases).</summary>
        private void LeavePrints(float before, float after, in SasquatchPose pose)
        {
            Footfall.Crossed(before, after, out bool left, out bool right);
            if (!left && !right) return;

            SnowTrackSystem tracks = SnowTrackSystem.Instance;
            if (tracks == null || _model == null || _ai == null || !_ai.IsActive || _ai.IsStunned || _ai.IsLeaping) return;

            GameManager manager = GameManager.Instance;
            if (manager == null || manager.CurrentState != GameState.Playing) return;

            float yaw = transform.eulerAngles.y * Mathf.Deg2Rad;
            if (left) PrintFoot(tracks, pose.FootLeft, yaw);
            if (right) PrintFoot(tracks, pose.FootRight, yaw);
        }

        private void PrintFoot(SnowTrackSystem tracks, Vector3 foot, float yaw)
        {
            Vector3 at = _model.TransformPoint(foot + FootReach);
            tracks.Stamp(at, yaw, FootSize.z, FootSize.x, TrackKind.Print, PrintStrength, TrackProfile.PrintLife);
        }

        private void UpdateDaze(float dt)
        {
            float target = _ai != null ? _ai.Daze : 0f;
            _daze = ProceduralAnimation.Damp(_daze, target, DazeFollowRate, dt);

            if (target <= 0f && _daze < 0.001f)
            {
                _daze = 0f;
                _dazeTime = 0f;
            }
            else
            {
                _dazeTime += dt;
            }
        }

        /// <summary>
        /// Layer the daze over the gait's pose, weighted by amount: the upper body sways round a
        /// slow loop on knees that sag, the head lolls round in circles, and the arms drop to hang
        /// limp, swinging a little.
        /// </summary>
        private static SasquatchPose Dazed(SasquatchPose pose, float amount, float time)
        {
            float sway = time * DazeSwaySpeed;
            Quaternion wobble = Quaternion.Euler(
                (-5f + 6f * Mathf.Cos(sway)) * amount,
                0f,
                10f * Mathf.Sin(sway) * amount);
            Vector3 sag = Vector3.down * ((0.12f + 0.03f * Mathf.Sin(sway * 2f)) * amount);

            Vector3 pelvis = pose.Pelvis;
            Vector3 lowered = pelvis + sag;
            pose.Chest = lowered + wobble * (pose.Chest - pelvis);
            pose.Head = lowered + wobble * (pose.Head - pelvis);
            pose.ShoulderLeft = lowered + wobble * (pose.ShoulderLeft - pelvis);
            pose.ShoulderRight = lowered + wobble * (pose.ShoulderRight - pelvis);
            Vector3 handLeft = lowered + wobble * (pose.HandLeft - pelvis);
            Vector3 handRight = lowered + wobble * (pose.HandRight - pelvis);
            pose.Pelvis = lowered;
            pose.BodyRotation = wobble * pose.BodyRotation;

            // The head goes round and round, out of step with the body
            float circle = time * DazeHeadSpeed;
            Quaternion loll = Quaternion.Euler(
                14f * Mathf.Sin(circle) * amount,
                9f * Mathf.Sin(circle * 0.5f) * amount,
                16f * Mathf.Cos(circle) * amount);
            pose.HeadRotation = wobble * pose.HeadRotation * loll;

            // Knees give a little: the hips drop, the feet stay where they are
            pose.HipLeft += sag;
            pose.HipRight += sag;
            pose.KneeLeft = ProceduralAnimation.SolveTwoBone(pose.HipLeft, pose.FootLeft,
                SasquatchGait.ThighLength, SasquatchGait.ShinLength, Vector3.forward, out pose.FootLeft);
            pose.KneeRight = ProceduralAnimation.SolveTwoBone(pose.HipRight, pose.FootRight,
                SasquatchGait.ThighLength, SasquatchGait.ShinLength, Vector3.forward, out pose.FootRight);

            // Arms hang straight down from the shoulders, swaying
            pose.ElbowLeft = LimpArm(pose.ShoulderLeft, handLeft, -1f, pose.BodyRotation, amount, time, out pose.HandLeft);
            pose.ElbowRight = LimpArm(pose.ShoulderRight, handRight, 1f, pose.BodyRotation, amount, time, out pose.HandRight);

            return pose;
        }

        /// <summary>
        /// Layer a leap over the gait's pose, weighted by amount. Falling, it opens out: arms up and wide,
        /// legs apart, one ahead of the other to land on. Climbing (up toward 1), it reaches overhead with
        /// both arms, its knees drawn up under it.
        /// </summary>
        private static SasquatchPose Leaping(SasquatchPose pose, float amount, float up)
        {
            Quaternion body = pose.BodyRotation;
            Vector3 armLeft = Vector3.Lerp(new Vector3(-0.85f, 0.75f, 0.3f), new Vector3(-0.2f, 1.2f, 0.75f), up);
            Vector3 armRight = Vector3.Lerp(new Vector3(0.85f, 0.75f, 0.3f), new Vector3(0.2f, 1.35f, 0.6f), up);
            pose.ElbowLeft = ProceduralAnimation.SolveTwoBone(pose.ShoulderLeft,
                Vector3.Lerp(pose.HandLeft, pose.ShoulderLeft + armLeft, amount), SasquatchGait.UpperArmLength,
                SasquatchGait.ForearmLength, body * new Vector3(-0.6f, -0.2f, -1f), out pose.HandLeft);
            pose.ElbowRight = ProceduralAnimation.SolveTwoBone(pose.ShoulderRight,
                Vector3.Lerp(pose.HandRight, pose.ShoulderRight + armRight, amount), SasquatchGait.UpperArmLength,
                SasquatchGait.ForearmLength, body * new Vector3(0.6f, -0.2f, -1f), out pose.HandRight);

            Vector3 legLeft = Vector3.Lerp(new Vector3(-0.12f, -1.15f, 0.65f), new Vector3(-0.05f, -0.75f, 0.45f), up);
            Vector3 legRight = Vector3.Lerp(new Vector3(0.12f, -1.05f, -0.45f), new Vector3(0.05f, -1.15f, -0.35f), up);
            pose.KneeLeft = ProceduralAnimation.SolveTwoBone(pose.HipLeft,
                Vector3.Lerp(pose.FootLeft, pose.HipLeft + legLeft, amount), SasquatchGait.ThighLength,
                SasquatchGait.ShinLength, Vector3.forward, out pose.FootLeft);
            pose.KneeRight = ProceduralAnimation.SolveTwoBone(pose.HipRight,
                Vector3.Lerp(pose.FootRight, pose.HipRight + legRight, amount), SasquatchGait.ThighLength,
                SasquatchGait.ShinLength, Vector3.forward, out pose.FootRight);
            return pose;
        }

        private static Vector3 LimpArm(Vector3 shoulder, Vector3 gaitHand, float side, Quaternion body, float amount,
            float time, out Vector3 hand)
        {
            float reach = (SasquatchGait.UpperArmLength + SasquatchGait.ForearmLength) * 0.96f;
            float swing = 0.14f * Mathf.Sin(time * DazeSwaySpeed + side);
            Vector3 hanging = shoulder + new Vector3(side * 0.12f, -reach, 0.1f + swing);
            Vector3 target = Vector3.Lerp(gaitHand, hanging, amount);

            return ProceduralAnimation.SolveTwoBone(shoulder, target, SasquatchGait.UpperArmLength,
                SasquatchGait.ForearmLength, body * new Vector3(side * 0.6f, -0.2f, -1f), out hand);
        }

        /// <summary>The ring of stars over a dazed head: pops in with the daze, wheels round, shrinks away as it comes round.</summary>
        private void PlaceStars(SasquatchPose pose, float dt)
        {
            if (_daze <= 0.02f)
            {
                if (_stars != null && _stars.gameObject.activeSelf) _stars.gameObject.SetActive(false);
                return;
            }

            if (_stars == null && !BuildStars()) return;
            if (!_stars.gameObject.activeSelf) _stars.gameObject.SetActive(true);

            _starSpin = Mathf.Repeat(_starSpin + StarSpinSpeed * dt, 360f);
            float tilt = _dazeTime * DazeSwaySpeed;
            _stars.localPosition = pose.Head + Vector3.up * StarHeight;
            _stars.localRotation = Quaternion.Euler(9f * Mathf.Cos(tilt), _starSpin, 9f * Mathf.Sin(tilt));
            _stars.localScale = Vector3.one * Mathf.Max(0.001f, ProceduralAnimation.EaseOutBack(_daze));
        }

        private bool BuildStars()
        {
            if (_starsFailed || _model == null) return false;

            try
            {
                _stars = new GameObject("DizzyStars").transform;
                _stars.gameObject.layer = _model.gameObject.layer;
                _stars.SetParent(_model, false);
                ArtMeshFactory.AttachModel(StarsKey, ProjectileArt.DizzyStars, _stars, _furMaterial);

                // Little glowing things: no shadows
                foreach (Renderer renderer in _stars.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
                return true;
            }
            catch (System.Exception ex)
            {
                // The daze still shows in the pose
                Debug.LogWarning("[SasquatchAnimator] Could not build the dazed stars: " + ex.Message);
                _starsFailed = true;
                if (_stars != null) Destroy(_stars.gameObject);
                _stars = null;
                return false;
            }
        }

        private void HandleSpawn()
        {
            // It has just been placed far up the slope; don't read that as speed
            _hasLastPosition = false;
            _speed = 0f;
            _daze = 0f;
            _dazeTime = 0f;
            _leap = 0f;
            _leapUp = 0f;
            _gait.Reset();
            _gait.Roar();
        }

        private void HandleCatch()
        {
            _gait.Lunge();
        }

        /// <summary>
        /// Gait follows how fast it actually covers ground, whether moved by NavMesh or directly.
        /// </summary>
        private void MeasureSpeed(float dt)
        {
            Vector3 position = transform.position;

            if (_hasLastPosition && dt > 0f)
            {
                Vector3 moved = position - _lastPosition;
                moved.y = 0f;
                float measured = moved.magnitude / dt;
                if (measured <= MaxMeasuredSpeed)
                {
                    _speed = ProceduralAnimation.Damp(_speed, measured, 6f, dt);
                }
            }

            _lastPosition = position;
            _hasLastPosition = true;
        }

        private void BuildModel()
        {
            // The placeholder mesh (the prefab's "Body", or the procedural template's own capsule)
            // gives way to the animated body but lends it its fur
            Renderer placeholder = null;
            Transform body = transform.Find("Body");
            if (body != null) placeholder = body.GetComponent<Renderer>();
            if (placeholder == null) placeholder = GetComponent<Renderer>();

            if (placeholder != null)
            {
                _furMaterial = placeholder.sharedMaterial;
                placeholder.enabled = false;
            }

            if (_furMaterial == null)
            {
                // As dull as the prefab's fur
                _furMaterial = ProceduralRig.CreateMaterial(null, _furColor);
                if (_furMaterial.HasProperty("_Smoothness")) _furMaterial.SetFloat("_Smoothness", FurSmoothness);
                _ownsFurMaterial = true;
            }

            _eyeMaterial = ProceduralRig.CreateMaterial(_furMaterial, _eyeColor);
            ProceduralRig.SetEmission(_eyeMaterial, _eyeColor * _eyeGlow);

            // Cancel the root's scale so the model is built in metres and rotating limbs never shear
            _model = new GameObject("SasquatchModel").transform;
            _model.gameObject.layer = gameObject.layer;
            _model.SetParent(transform, false);
            Vector3 scale = transform.lossyScale;
            _model.localScale = new Vector3(1f / SafeScale(scale.x), 1f / SafeScale(scale.y), 1f / SafeScale(scale.z));

            _torso = CreateFurPart("Torso", PrimitiveType.Capsule);
            _head = CreateFurPart("Head", PrimitiveType.Sphere);
            _head.localScale = HeadSize;
            _eyeLeft = ProceduralRig.CreatePart("Eye_L", PrimitiveType.Sphere, _model, _eyeMaterial);
            _eyeRight = ProceduralRig.CreatePart("Eye_R", PrimitiveType.Sphere, _model, _eyeMaterial);
            _eyeLeft.localScale = _eyeRight.localScale = Vector3.one * EyeSize;

            _upperArmLeft = CreateFurPart("UpperArm_L", PrimitiveType.Capsule);
            _forearmLeft = CreateFurPart("Forearm_L", PrimitiveType.Capsule);
            _handLeft = CreateFurPart("Hand_L", PrimitiveType.Sphere);
            _upperArmRight = CreateFurPart("UpperArm_R", PrimitiveType.Capsule);
            _forearmRight = CreateFurPart("Forearm_R", PrimitiveType.Capsule);
            _handRight = CreateFurPart("Hand_R", PrimitiveType.Sphere);
            _handLeft.localScale = _handRight.localScale = Vector3.one * HandSize;

            _thighLeft = CreateFurPart("Thigh_L", PrimitiveType.Capsule);
            _shinLeft = CreateFurPart("Shin_L", PrimitiveType.Capsule);
            _footLeft = CreateFurPart("Foot_L", PrimitiveType.Cube);
            _thighRight = CreateFurPart("Thigh_R", PrimitiveType.Capsule);
            _shinRight = CreateFurPart("Shin_R", PrimitiveType.Capsule);
            _footRight = CreateFurPart("Foot_R", PrimitiveType.Cube);
            _footLeft.localScale = _footRight.localScale = FootSize;

            Dress();
        }

        /// <summary>
        /// Hang the face, the mane and the claws on the parts that carry them. Each model is
        /// made in its part's own space, so it stretches and turns with the part. Its fur is
        /// the body's fur (and takes a skin's colour with it); the rest keeps its own colours.
        /// </summary>
        private void Dress()
        {
            try
            {
                Wear(ArtKind.SasquatchHead, 0, _head);
                Wear(ArtKind.SasquatchMane, 0, _torso);
                Wear(ArtKind.SasquatchClaws, 0, _handLeft);
                Wear(ArtKind.SasquatchClaws, 0, _handRight);
                Wear(ArtKind.SasquatchClaws, 1, _footLeft);
                Wear(ArtKind.SasquatchClaws, 1, _footRight);
            }
            catch (System.Exception ex)
            {
                // The plain body is still a Sasquatch
                Debug.LogWarning("[SasquatchAnimator] Could not build the face and fur, keeping the plain body: " + ex.Message);
            }
        }

        private void Wear(ArtKind kind, int variant, Transform part)
        {
            Transform art = ArtMeshFactory.Attach(kind, variant, part, _furMaterial);

            for (int i = 0; i < art.childCount; i++)
            {
                Transform piece = art.GetChild(i);
                if (piece.name != SasquatchArt.FurPart) continue;

                var fur = piece.GetComponent<Renderer>();
                if (fur == null) continue;
                fur.sharedMaterial = _furMaterial;
                _furRenderers.Add(fur);
            }
        }

        private Transform CreateFurPart(string name, PrimitiveType shape)
        {
            Transform part = ProceduralRig.CreatePart(name, shape, _model, _furMaterial);
            _furRenderers.Add(part.GetComponent<Renderer>());
            return part;
        }

        /// <summary>An eye's place on the head in metres: where the face (SasquatchArt) leaves room for it.</summary>
        private static Vector3 EyeOffset(float side)
        {
            return new Vector3(side * SasquatchArt.EyeX * HeadSize.x, SasquatchArt.EyeY * HeadSize.y, SasquatchArt.EyeZ * HeadSize.z);
        }

        private static float SafeScale(float value)
        {
            return Mathf.Abs(value) > 0.0001f ? value : 1f;
        }

        private void ApplyPose(SasquatchPose pose)
        {
            ProceduralRig.PlaceCapsule(_torso, pose.Pelvis, pose.Chest, TorsoWidth, TorsoDepth);
            if (pose.Turned) _torso.localRotation = pose.BodyRotation;

            _head.localPosition = pose.Head;
            _head.localRotation = pose.HeadRotation;
            _eyeLeft.localPosition = pose.Head + pose.HeadRotation * EyeOffset(-1f);
            _eyeRight.localPosition = pose.Head + pose.HeadRotation * EyeOffset(1f);

            ProceduralRig.PlaceCapsule(_upperArmLeft, pose.ShoulderLeft, pose.ElbowLeft, UpperArmThickness);
            ProceduralRig.PlaceCapsule(_forearmLeft, pose.ElbowLeft, pose.HandLeft, ForearmThickness);
            _handLeft.localPosition = pose.HandLeft;
            ProceduralRig.PlaceCapsule(_upperArmRight, pose.ShoulderRight, pose.ElbowRight, UpperArmThickness);
            ProceduralRig.PlaceCapsule(_forearmRight, pose.ElbowRight, pose.HandRight, ForearmThickness);
            _handRight.localPosition = pose.HandRight;

            ProceduralRig.PlaceCapsule(_thighLeft, pose.HipLeft, pose.KneeLeft, ThighThickness);
            ProceduralRig.PlaceCapsule(_shinLeft, pose.KneeLeft, pose.FootLeft, ShinThickness);
            PlaceFoot(_footLeft, pose.FootLeft, pose.Turned ? pose.FootRotationLeft : Quaternion.identity);
            ProceduralRig.PlaceCapsule(_thighRight, pose.HipRight, pose.KneeRight, ThighThickness);
            ProceduralRig.PlaceCapsule(_shinRight, pose.KneeRight, pose.FootRight, ShinThickness);
            PlaceFoot(_footRight, pose.FootRight, pose.Turned ? pose.FootRotationRight : Quaternion.identity);

            _handLeft.localRotation = pose.Turned ? pose.HandRotationLeft : Quaternion.identity;
            _handRight.localRotation = pose.Turned ? pose.HandRotationRight : Quaternion.identity;
        }

        private static void PlaceFoot(Transform foot, Vector3 ankle, Quaternion turn)
        {
            foot.localRotation = turn;
            foot.localPosition = ankle + turn * FootOffset;
        }

        /// <summary>
        /// For a camera behind its eyes: the head, its face and the torso cast their shadows and are not drawn,
        /// and the arms, legs and feet stay in view.
        /// </summary>
        public void SetHeadShadowOnly(bool shadowOnly)
        {
            EnsureModel();
            ShadowCastingMode mode = shadowOnly ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            SetShadows(_head, mode);
            SetShadows(_torso, mode);
            SetShadows(_eyeLeft, mode);
            SetShadows(_eyeRight, mode);
        }

        private static void SetShadows(Transform part, ShadowCastingMode mode)
        {
            foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>(true)) renderer.shadowCastingMode = mode;
        }

        /// <summary>What the pose is in: metres, the ground under the hips, +Z ahead. Things it wears or stands on hang here.</summary>
        public Transform Model
        {
            get
            {
                EnsureModel();
                return _model;
            }
        }
    }
}
