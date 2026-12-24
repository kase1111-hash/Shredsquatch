using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Tracks;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// Procedurally animates the Sasquatch. Replaces the placeholder capsule with the body of
    /// SasquatchBodyArt, sixteen rigid pieces in the coat of its skin (SasquatchLook), and drives it with
    /// SasquatchGait: a loping bound matched to how fast it is really covering ground, a roar when it appears,
    /// a dazed swat while repelled and a lunge when it catches the rider. SasquatchStance says where each piece
    /// goes. While the AI says it is angry it burns with it (SasquatchFury). A snowball stun
    /// leaves it reeling on top of that: swaying on sagging knees, head lolling round, arms hanging
    /// limp, with a ring of gold stars circling over its head. Off a cliff's edge it opens its arms and
    /// legs for the fall, and up a wall it reaches overhead.
    /// </summary>
    public class SasquatchAnimator : MonoBehaviour
    {
        private const float MaxMeasuredSpeed = 60f;   // m/s; ignores teleports
        private const float FurSmoothness = 0.1f;
        private const float EyeSmoothness = 0.75f;
        private static readonly Color PlainFur = new Color(0.3f, 0.2f, 0.1f);

        // A skin's own glow lies in its fur's shades: this much of the figure in Cosmetics looks like gold, all of it like a lamp
        private const float FurGlowScale = 0.6f;

        // What a foot leaves in the snow: across and along (m)
        private static readonly Vector2 PrintSize = new Vector2(0.32f, 0.56f);

        // The middle of a foot, ahead of its ankle
        private static readonly Vector3 FootReach = new Vector3(0f, 0f, 0.12f);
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

        private readonly SasquatchStance _stance = new SasquatchStance();

        private Material _template;         // what the placeholder wore: the prefab's asset, never changed
        private Material _coatMaterial;     // both its own, copies of it
        private Material _eyeMaterial;
        private SkinDefinition _skin;
        private float _coatLightness;

        private Vector3 _lastPosition;
        private bool _hasLastPosition;
        private float _speed;

        private Transform _model;
        private readonly Transform[] _parts = new Transform[SasquatchStance.Count];
        private Transform _jaw;

        private float _daze;
        private float _dazeTime;
        private Transform _stars;
        private bool _starsFailed;
        private float _starSpin;

        // In the air off a cliff (or up a wall): how far into the leap's pose it is, and how much of that is a climb
        private const float LeapFollowRate = 12f;
        private float _leap;
        private float _leapUp;

        private float _fury;
        private float _furyTime;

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

            if (_coatMaterial != null) Destroy(_coatMaterial);
            if (_eyeMaterial != null) Destroy(_eyeMaterial);
        }

        /// <summary>Wear a skin: its coat all over, its eyes, and what glow it has.</summary>
        public void Wear(SasquatchSkinType skin)
        {
            EnsureModel();

            _skin = Cosmetics.Skin(skin);
            _coatLightness = SasquatchCoat.Of(skin).Lightness;

            Texture2D coat = SasquatchLook.Coat(skin);
            SetPicture(_coatMaterial, coat);
            SetPicture(_eyeMaterial, SasquatchLook.Eye());
            Glow();
        }

        // The same picture is what glows, so that the fur, its locks and the eye's pupil still show in the glow
        private static void SetPicture(Material material, Texture2D picture)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", picture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", picture);
            if (material.HasProperty("_EmissionMap")) material.SetTexture("_EmissionMap", picture);
        }

        // The colours of the two materials, by the skin and by how angry it is. A material's colour is turned into
        // linear light by Unity; a glow is taken as it is given
        private void Glow()
        {
            Color fur = SasquatchLook.Coat(_skin.Type) != null ? Color.white : new Color(_skin.Fur.R, _skin.Fur.G, _skin.Fur.B, 1f);
            _coatMaterial.color = (fur.linear * SasquatchFury.Tint(_fury, _coatLightness)).gamma;
            ProceduralRig.SetEmission(_coatMaterial,
                fur.linear * (_skin.FurGlow * FurGlowScale) + SasquatchFury.Flush(_fury, _coatLightness, _furyTime));

            var eyes = new Color(_skin.Eyes.R, _skin.Eyes.G, _skin.Eyes.B, 1f);
            _eyeMaterial.color = eyes;
            ProceduralRig.SetEmission(_eyeMaterial, eyes.linear * (_skin.EyeGlow * SasquatchFury.EyeGlow(_fury)));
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
            CalmDown();
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            MeasureSpeed(dt);

            bool repelled = _ai != null && _ai.IsRepelled;
            float phase = _gait.Phase;
            UpdateFury(dt);
            // At its meal it keeps time with the crunching, however angry it still looks
            bool hunting = _ai == null || _ai.IsActive;
            SasquatchPose pose = _gait.Step(_speed, repelled, hunting ? SasquatchFury.Hurried(dt, _fury) : dt);
            LeavePrints(phase, _gait.Phase, pose);

            _leap = ProceduralAnimation.Damp(_leap, _ai != null && _ai.IsLeaping ? 1f : 0f, LeapFollowRate, dt);
            _leapUp = ProceduralAnimation.Damp(_leapUp, _ai != null && _ai.IsLeapingUp ? 1f : 0f, LeapFollowRate, dt);
            if (_leap > 0.001f) pose = Leaping(pose, _leap, _leapUp);

            if (_fury > 0f) pose = SasquatchFury.Shaken(pose, _fury, _furyTime);

            UpdateDaze(dt);
            if (_daze > 0.001f) pose = Dazed(pose, _daze, _dazeTime);

            ApplyPose(pose);
            // Only what is seen spins round after a slip: the way it runs stays as it was
            if (_model != null) _model.localRotation = Quaternion.Euler(0f, _ai != null ? _ai.SlipYaw : 0f, 0f);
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
            tracks.Stamp(at, yaw, PrintSize.y, PrintSize.x, TrackKind.Print, PrintStrength, TrackProfile.PrintLife);
        }

        // In a moment it is furious, and it takes a while to get over it. Calm, nothing is touched
        private void UpdateFury(float dt)
        {
            bool angry = _ai != null && _ai.IsAngry;
            if (!angry && _fury <= 0f) return;

            _furyTime += dt;
            _fury = ProceduralAnimation.Damp(_fury, angry ? 1f : 0f, angry ? SasquatchFury.RiseRate : SasquatchFury.FadeRate, dt);
            if (!angry && _fury < 0.01f) CalmDown();
            else Glow();
        }

        private void CalmDown()
        {
            if (_fury <= 0f) return;
            _fury = 0f;
            _furyTime = 0f;
            Glow();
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
                ArtMeshFactory.AttachModel(StarsKey, ProjectileArt.DizzyStars, _stars, _template);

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
            CalmDown();
            _gait.Reset();
            _gait.Roar();
        }

        private void HandleCatch()
        {
            _gait.Munch();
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
            // gives way to the animated body but lends it its material: a build keeps only the shaders an asset uses
            Renderer placeholder = null;
            Transform body = transform.Find("Body");
            if (body != null) placeholder = body.GetComponent<Renderer>();
            if (placeholder == null) placeholder = GetComponent<Renderer>();
            if (placeholder != null) _template = placeholder.sharedMaterial;

            _coatMaterial = ProceduralRig.CreateMaterial(_template, PlainFur);
            if (_coatMaterial.HasProperty("_Smoothness")) _coatMaterial.SetFloat("_Smoothness", FurSmoothness);
            _eyeMaterial = ProceduralRig.CreateMaterial(_template, Color.white);
            if (_eyeMaterial.HasProperty("_Smoothness")) _eyeMaterial.SetFloat("_Smoothness", EyeSmoothness);

            // Cancel the root's scale so the model is built in metres and rotating limbs never shear
            _model = new GameObject("SasquatchModel").transform;
            _model.gameObject.layer = gameObject.layer;
            _model.SetParent(transform, false);
            Vector3 scale = transform.lossyScale;
            _model.localScale = new Vector3(1f / SafeScale(scale.x), 1f / SafeScale(scale.y), 1f / SafeScale(scale.z));

            CreatePart("Torso", SasquatchPart.Torso, SasquatchPiece.Torso);
            Transform head = CreatePart("Head", SasquatchPart.Head, SasquatchPiece.Head);
            CreatePart("UpperArm_L", SasquatchPart.UpperArmLeft, SasquatchPiece.UpperArm);
            CreatePart("Forearm_L", SasquatchPart.ForearmLeft, SasquatchPiece.Forearm);
            CreatePart("Hand_L", SasquatchPart.HandLeft, SasquatchPiece.HandLeft);
            CreatePart("UpperArm_R", SasquatchPart.UpperArmRight, SasquatchPiece.UpperArm);
            CreatePart("Forearm_R", SasquatchPart.ForearmRight, SasquatchPiece.Forearm);
            CreatePart("Hand_R", SasquatchPart.HandRight, SasquatchPiece.HandRight);
            CreatePart("Thigh_L", SasquatchPart.ThighLeft, SasquatchPiece.Thigh);
            CreatePart("Shin_L", SasquatchPart.ShinLeft, SasquatchPiece.Shin);
            CreatePart("Foot_L", SasquatchPart.FootLeft, SasquatchPiece.FootLeft);
            CreatePart("Thigh_R", SasquatchPart.ThighRight, SasquatchPiece.Thigh);
            CreatePart("Shin_R", SasquatchPart.ShinRight, SasquatchPiece.Shin);
            CreatePart("Foot_R", SasquatchPart.FootRight, SasquatchPiece.FootRight);

            _jaw = ProceduralRig.CreatePart("Jaw", SasquatchLook.Mesh(SasquatchPiece.Jaw), head, _coatMaterial);
            Vec3 hinge = SasquatchBodyArt.JawHinge;
            _jaw.localPosition = new Vector3(hinge.X, hinge.Y, hinge.Z);
            ProceduralRig.CreatePart("Eyes", SasquatchLook.Mesh(SasquatchPiece.Eyes), head, _eyeMaterial);

            // With no body made, a capsule that chases you is still a Sasquatch
            if (placeholder != null) placeholder.enabled = SasquatchLook.Mesh(SasquatchPiece.Torso) == null;

            Wear(SasquatchSkinType.Default);
        }

        private Transform CreatePart(string name, SasquatchPart part, SasquatchPiece piece)
        {
            Transform made = ProceduralRig.CreatePart(name, SasquatchLook.Mesh(piece), _model, _coatMaterial);
            _parts[(int)part] = made;
            return made;
        }

        private static float SafeScale(float value)
        {
            return Mathf.Abs(value) > 0.0001f ? value : 1f;
        }

        private void ApplyPose(in SasquatchPose pose)
        {
            _stance.Place(pose);
            for (int i = 0; i < _parts.Length; i++)
            {
                var part = (SasquatchPart)i;
                _parts[i].localPosition = _stance.At(part);
                _parts[i].localRotation = _stance.Turn(part);
            }
            _jaw.localRotation = Quaternion.Euler(pose.Jaw * SasquatchBodyArt.JawOpens, 0f, 0f);
        }

        /// <summary>
        /// For a camera behind its eyes: the head, its face and the torso cast their shadows and are not drawn,
        /// and the arms, legs and feet stay in view.
        /// </summary>
        public void SetHeadShadowOnly(bool shadowOnly)
        {
            EnsureModel();
            ShadowCastingMode mode = shadowOnly ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            SetShadows(_parts[(int)SasquatchPart.Head], mode);      // and the jaw and the eyes, which hang on it
            SetShadows(_parts[(int)SasquatchPart.Torso], mode);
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
