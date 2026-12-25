using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Rendering;

namespace Shredsquatch.Player
{
    /// <summary>
    /// A small turntable of a rider in the chosen skin and colour, rendered to a texture for the
    /// settings page, and close looks at his gear for the page where it is chosen (Show). Off
    /// (nothing rendered) unless a page asks for it.
    /// </summary>
    /// <remarks>
    /// The figure is a stand-in built with the rider's own body and outfit code (not a copy of the
    /// rider), on a stage far below and behind the mountain, beyond the reach of the game camera.
    /// Its camera sees only the stage. The stage is lit by its own lights alone, the same on every
    /// quality level and at any hour of the run, so a colour looks in the preview as it will on
    /// the slope: the key is a directional light, the one kind Low quality draws (it draws no
    /// point lights), so it is switched on only while the preview's camera draws. For that moment
    /// the world's sun or moon is switched off and the run's ambient light and reflections are set
    /// aside for a fixed fill, and all of it is put back as soon as the picture is drawn. A short
    /// point light adds a cool rim where the quality draws point lights. While shown the figure
    /// carves gently from side to side and every few seconds raises its arm and throws (or
    /// shoulders the toy rifle and fires a burst), so the outfit is seen in motion with all of
    /// its gear. For the close looks he only stands and turns; the board is shown by itself, from
    /// the same model in the same materials as the one he rides, on a plain backdrop.
    /// </remarks>
    public class RiderPreview : MonoBehaviour
    {
        public static RiderPreview Instance { get; private set; }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private const int TextureWidth = 384;
        private const int TextureHeight = 512;

        // Far below and uphill of the start, where no terrain is ever made
        private static readonly Vector3 StagePosition = new Vector3(0f, -5000f, -5000f);

        // Framing: the whole rider, ears and spikes included, with the board turning inside the frame
        private static readonly Vector3 CameraPosition = new Vector3(0f, 1.08f, 4.5f);
        private static readonly Vector3 CameraTarget = new Vector3(0f, 0.97f, 0f);
        private const float FieldOfView = 30f;
        private static readonly Vector3 RideCamera = new Vector3(0f, 1.1f, 5f);     // room for a bike's length as it turns
        private static readonly Vector3 RideTarget = new Vector3(0f, 0.88f, 0f);
        private const float NearClip = 0.5f;

        // The close looks. Boots and bindings from the front and above, from as near as leaves both
        // feet in the picture side by side; the hat from its own height, a little above
        private static readonly Vector3 FeetCamera = new Vector3(0f, 1.05f, 1.32f);
        private const float FeetTargetHeight = 0.2f;
        private const float FeetFieldOfView = 36f;
        private static readonly Vector3 HeadCamera = new Vector3(0f, 0.16f, 1.05f);     // from the head
        private const float HeadTargetHeight = 0.05f;
        private static readonly Vector3 HairCamera = new Vector3(0f, 0.2f, 1.75f);     // from the head
        private const float HairTargetHeight = -0.1f;
        private const float CloseNearClip = 0.15f;

        // The gloves are held up before the chest and seen from in front: he only turns a
        // little to either side. The hands are placed from the shoulders, by the chest
        private static readonly Vector3 HandsCamera = new Vector3(0f, 0.1f, 1.3f);      // from between the hands
        private const float HandsInward = 0.03f, HandsUp = 0.03f, HandsForward = 0.32f;
        private static readonly Vector3 HandsElbowLeft = new Vector3(-0.35f, -1f, 0f);  // down, for the fingers to be up
        private static readonly Vector3 HandsElbowRight = new Vector3(0.35f, -1f, 0f);
        private const float HandsSwayDegrees = 38f;
        private const float HandsSwayRate = 0.8f;           // radians a second

        // The face is seen from in front too, and from nearer than a hat is
        private static readonly Vector3 SkinCamera = new Vector3(0f, 0.03f, 0.9f);      // from the head
        private const float SkinTargetHeight = -0.01f;
        private const float SkinSwayDegrees = 50f;

        private static readonly Vector3 ClothesCamera = new Vector3(0f, 1.05f, 3.55f);
        private const float ClothesTargetHeight = 0.93f;

        // The board alone stands on its tail, as far off as shows the whole of it
        private const float BoardHeight = 1f;
        private const float BoardDistance = 3.15f;
        private const float BoardTurnSeconds = 0.25f;       // to come round to the other side
        private const float BoardSwayDegrees = 25f;
        private const float BoardSwayRate = 0.9f;           // radians a second

        /// <summary>
        /// How much of the picture's height the board's length fills while its face lies flat to the
        /// camera (PreviewView.Face). There the camera sees no perspective: the picture's middle is the
        /// board's, and a metre is as long everywhere.
        /// </summary>
        public const float FaceFill = 0.97f;

        // The rider stands still for the close looks, but nods, which is what swings a pom-pom
        private const float NodDegrees = 5f;
        private const float NodRate = 5f;                   // radians a second
        private const float NewHatKick = 0.9f;              // metres a second

        // Behind the close looks: light enough for a dark board, dark enough for a white one
        private static readonly Color Backdrop = new Color(0.42f, 0.5f, 0.6f, 1f);
        private static readonly Color NoBackdrop = new Color(0f, 0f, 0f, 0f);

        private const float TurnDegreesPerSecond = 24f;
        // Side-on, a three-quarter view of the rider's front to begin with: the chest turned 30
        // degrees from the camera, the board seen at its full length, the nose to screen right
        private const float StartAngle = -90f;
        private const float EyeHeight = 1.6f;       // RiderPoseSolver's own
        private const float CarveRate = 0.9f;        // radians per second of the side-to-side sway

        // One showcase every few seconds: ride, raise the arm, throw (or fire a burst), lower it
        private const float CycleSeconds = 7f;
        private const float AimFrom = 3.4f;
        private const float AimTo = 6f;
        private const float ThrowAt = 4.7f;
        private static readonly float[] ShotsAt = { 4.6f, 4.85f, 5.1f };

        // How fast he is meant to go. An outfit with a hat to hold goes faster for the first part of each
        // round, so that he is seen to hold it
        private const float RideKmh = 45f;
        private const float HoldHatKmh = 88f;
        private const float HoldHatTo = 2.9f;
        private const float SpeedUp = 70f;          // km/h a second

        // The same thresholds as the rider's: the rifle comes off the back once the arms are
        // most of the way up; the snowball shows once the hand is, and again after a throw
        private const float RifleDrawnWeight = 0.4f;
        private const float SnowballHeldWeight = 0.6f;
        private const float SnowballRegrowSeconds = 0.3f;

        private RenderTexture _texture;
        private Transform _stage;
        private Transform _turntable;
        private Transform _rig;
        private Transform _board;
        private Transform _stand;       // the board by itself
        private float _boardAngle;
        private float _boardTurn;
        private Camera _camera;
        private RiderPoseSolver _solver;
        private BikePoseSolver _bikeSolver;
        private BikeRig _bike;
        private bool _onBike;
        private float _speedKmh = RideKmh;
        private RiderBody _body;
        private RiderOutfit _outfit;
        private readonly List<Renderer> _renderers = new List<Renderer>();

        // Lights the preview's own draws and no others
        private StageLighting _lighting;

        private bool _visible;
        private bool _failed;
        private bool _shootsPellets;
        private float _time;
        private float _sinceThrow;

        /// <summary>
        /// The picture to show: transparent until the preview is first shown. Made on first use,
        /// so a game that never opens the settings page never makes it.
        /// </summary>
        public Texture PreviewTexture => EnsureTexture();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= Refresh;
            GearSettings.Changed -= HandleGearChanged;
            if (_lighting != null) _lighting.Hook(false);
            if (_outfit != null) _outfit.RemoveGear();

            if (_camera != null) _camera.targetTexture = null;
            if (_texture != null)
            {
                _texture.Release();
                Destroy(_texture);
                _texture = null;
            }

            if (Instance == this) Instance = null;
        }

        /// <summary>What the picture is asked to be of.</summary>
        public PreviewView View { get; private set; }

        /// <summary>Which side of the board Board and Face show: its top, or its base.</summary>
        public bool ShowsTop { get; private set; } = true;

        /// <summary>
        /// Choose what the picture is of; top says which side of the board, where that matters. Shown or
        /// not, it stays chosen until the next call. The toy soldier wears none of the gear, so for the
        /// close looks the classic rider stands in for him.
        /// </summary>
        public void Show(PreviewView view, bool top)
        {
            bool changed = view != View;
            View = view;
            ShowsTop = top;
            if (!changed || _stage == null) return;

            Frame();
            if (!_visible) return;
            Refresh();
            if (_failed) return;
            Animate(0f);
            _outfit.ResetHat();
        }

        /// <summary>Start or stop rendering the preview (the settings page is open or closed).</summary>
        public void SetVisible(bool visible)
        {
            if (visible == _visible) return;
            _visible = visible;

            if (visible && _stage == null && !_failed) Build();
            if (_stage == null) return;

            if (visible)
            {
                // Every opening starts the show from the top, riding regular, in a three-quarter view
                _time = 0f;
                _speedKmh = RideKmh;
                _sinceThrow = SnowballRegrowSeconds;
                _solver.Reset();
                _bikeSolver.Reset();
                Frame();
                Refresh();
                if (_failed) return;
                Animate(0f);
                _outfit.ResetHat();
                _lighting.FindWorldLights();
            }

            _stage.gameObject.SetActive(visible);
            _camera.enabled = visible;
            _lighting.Hook(visible);
        }

        private void LateUpdate()
        {
            // The stage's lights are only ever on inside the preview's own draw, never into a frame
            if (_lighting != null) _lighting.Off();

            if (!_visible || _stage == null) return;

            // The page is open over a paused game too
            Animate(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        }

        private void Build()
        {
            try
            {
                BuildStage();
                GameSettings.Changed += Refresh;
                GearSettings.Changed += HandleGearChanged;
            }
            catch (System.Exception ex)
            {
                _failed = true;
                Debug.LogWarning("[RiderPreview] Could not build the rider preview; the settings page shows none: " + ex.Message);
                if (_stage != null) Destroy(_stage.gameObject);
                _stage = null;
                _camera = null;
            }
        }

        private void BuildStage()
        {
            _stage = new GameObject("RiderPreviewStage").transform;
            _stage.gameObject.layer = gameObject.layer;
            _stage.SetParent(transform, false);
            _stage.SetPositionAndRotation(StagePosition, Quaternion.identity);
            _stage.gameObject.SetActive(false);

            _turntable = NewChild("Turntable", _stage);
            _rig = NewChild("RiderRig", _turntable);

            // The rider's shader, so the figure looks just like the rider (URP Lit when there is
            // no rider yet)
            Material template = RiderAnimator.OutfitTemplate;
            var starter = new ArtPart { Name = "Rider", Color = new ArtColor(0.5f, 0.5f, 0.5f), Smoothness = 0.5f };
            Material material = ArtMeshFactory.GetMaterial(starter, template);

            _board = ProceduralRig.CreatePart("Snowboard", PrimitiveType.Cube, _rig, material);
            _board.localScale = new Vector3(RiderProportions.BoardWidth, RiderProportions.BoardThickness, RiderProportions.BoardLength);

            _solver = new RiderPoseSolver();
            _bikeSolver = new BikePoseSolver(EyeHeight, new RiderPoseSolver());
            _bike = new BikeRig(_rig, template);
            _body = new RiderBody(_rig, _board, material);
            _outfit = new RiderOutfit(_body, template, false);

            _stand = NewChild("Board", _stage);
            _stand.localPosition = new Vector3(0f, BoardHeight, 0f);
            Transform alone = ArtMeshFactory.AttachModel("Gear/Board", BoardArt.Build, _stand, template);
            alone.GetComponentsInChildren(true, _renderers);
            for (int i = 0; i < _renderers.Count; i++)
            {
                if (GearLook.TryGetSurface(_renderers[i].name, out GearSurface surface)) _renderers[i].sharedMaterial = GearLook.For(surface);
            }
            NoShadows();

            var cameraObject = new GameObject("PreviewCamera");
            cameraObject.layer = _stage.gameObject.layer;
            cameraObject.transform.SetParent(_stage, false);

            _camera = cameraObject.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.farClipPlane = 12f;
            _camera.allowHDR = false;
            _camera.allowMSAA = true;
            _camera.useOcclusionCulling = false;
            _camera.depth = -10f;
            _camera.targetTexture = EnsureTexture();
            Frame();

            _lighting = new StageLighting(_stage, _camera, CameraTarget);
        }

        /// <summary>Point the camera at what is to be seen, and show only that.</summary>
        private void Frame()
        {
            bool alone = View == PreviewView.Board || View == PreviewView.Face;
            _turntable.gameObject.SetActive(!alone);
            _stand.gameObject.SetActive(alone);
            _boardAngle = ShowsTop ? 0f : 180f;
            _boardTurn = 0f;

            bool close = View == PreviewView.Feet || View == PreviewView.Head || View == PreviewView.Hair || View == PreviewView.Hands || View == PreviewView.Skin;
            _camera.nearClipPlane = close ? CloseNearClip : NearClip;
            _camera.backgroundColor = Whole ? NoBackdrop : Backdrop;
            _camera.fieldOfView = View == PreviewView.Feet ? FeetFieldOfView : FieldOfView;
            _camera.orthographic = View == PreviewView.Face;
            _camera.orthographicSize = RiderProportions.BoardLength * 0.5f / FaceFill;

            // The head, the face and the hands are followed as they turn (Stand); the rest stays where it is
            if (alone) Aim(new Vector3(0f, BoardHeight, BoardDistance), new Vector3(0f, BoardHeight, 0f));
            else if (View == PreviewView.Feet) Aim(FeetCamera, new Vector3(0f, FeetTargetHeight, 0f));
            else if (View == PreviewView.Clothes) Aim(ClothesCamera, new Vector3(0f, ClothesTargetHeight, 0f));
            else if (View == PreviewView.Bike) Aim(RideCamera, RideTarget);
            else Aim(CameraPosition, CameraTarget);
        }

        private void Aim(Vector3 from, Vector3 to)
        {
            _camera.transform.localPosition = from;
            _camera.transform.localRotation = Quaternion.LookRotation(to - from, Vector3.up);
        }

        private Transform NewChild(string name, Transform parent)
        {
            var child = new GameObject(name);
            child.layer = parent.gameObject.layer;
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        /// <summary>Dress the figure as the settings say. Cheap when nothing changed.</summary>
        private void Refresh()
        {
            if (_outfit == null || _failed) return;

            GameManager game = GameManager.Instance;
            float best = game != null ? game.Progress.BestDistance : 0f;
            RiderSkinType skin = Cosmetics.Resolve(GameSettings.RiderSkin, best);
            ToyColorDefinition toy = Cosmetics.Toy(Cosmetics.Resolve(GameSettings.RiderColor));
            if (!Whole && RiderOutfit.LookOf(skin) == RiderLook.ToySoldier) skin = RiderSkinType.Classic;

            // Only one outfit wears the jacket and the pants that are being chosen
            if (View == PreviewView.Clothes) skin = RiderSkinType.Classic;

            // Every settings change comes through here: a figure that cannot be dressed must not
            // take the settings screen down with it
            try
            {
                _shootsPellets = Cosmetics.RiderSkin(skin).ShootsPellets;
                MountRide();
                bool changed = _outfit.Wear(RiderOutfit.LookOf(skin), RiderOutfit.ToArt(toy.Plastic), RiderOutfit.ToArt(toy.Shade));
                if (changed) NoShadows();
            }
            catch (System.Exception ex)
            {
                _failed = true;
                Debug.LogWarning("[RiderPreview] Could not dress the preview as " + skin + "; the settings page shows none: " + ex.Message);
                _visible = false;
                _stage.gameObject.SetActive(false);
                _camera.enabled = false;
                _lighting.Hook(false);
                ClearTexture();
            }
        }

        // The whole figure is in the picture, riding
        private bool Whole => View == PreviewView.Rider || View == PreviewView.Bike;

        // Only the pages about the bike show it, bought or not: the rest are about the board
        private bool WantsBike => View == PreviewView.Bike;

        private void MountRide()
        {
            bool bike = WantsBike;
            _bike.Show(bike);
            _outfit.Ride = bike ? RideKind.SnowBike : RideKind.Snowboard;
            if (bike == _onBike) return;
            _onBike = bike;
            if (bike) _bikeSolver.Reset();
            else _solver.Reset();
            NoShadows();
        }

        // Every frame while a colour is dragged: only another style is something to put on
        private void HandleGearChanged()
        {
            if (_outfit == null || _failed) return;

            bool head = _outfit.HatChanged || _outfit.ExtrasChanged;
            if (!head && !_outfit.ClothesChanged) return;
            Refresh();
            if (head && !_failed) _outfit.KickHat(NewHatKick);
        }

        // Nothing on the stage casts or takes shadows: no shadow map is drawn for the preview
        private void NoShadows()
        {
            _stage.GetComponentsInChildren(true, _renderers);
            for (int i = 0; i < _renderers.Count; i++)
            {
                _renderers[i].shadowCastingMode = ShadowCastingMode.Off;
                _renderers[i].receiveShadows = false;
            }
            _renderers.Clear();
        }

        private void Animate(float dt)
        {
            if (Whole)
            {
                Ride(dt);
            }
            else
            {
                _time += dt;
                if (View == PreviewView.Board || View == PreviewView.Face) TurnBoard(dt);
                else Stand(dt);
            }

            // By the clock of the page, which is open over a paused game too
            _outfit.StepHat(dt);
        }

        // The board by itself, its nose up: round its long axis to the chosen side, where it sways to
        // and fro; laid flat for a picture it does not move
        private void TurnBoard(float dt)
        {
            float side = ShowsTop ? 0f : 180f, sway = 0f;
            if (View == PreviewView.Face)
            {
                _boardAngle = side;
            }
            else
            {
                _boardAngle = Mathf.SmoothDamp(_boardAngle, side, ref _boardTurn, BoardTurnSeconds, Mathf.Infinity, Mathf.Max(dt, 0.0001f));
                sway = BoardSwayDegrees * Mathf.Sin(_time * BoardSwayRate);
            }
            _stand.localRotation = Quaternion.Euler(0f, _boardAngle + sway, 0f) * Quaternion.LookRotation(Vector3.up, Vector3.forward);
        }

        // The rider at ease on his board, turning, for a look at his boots, his clothes or his head
        private void Stand(float dt)
        {
            _outfit.Wind = Vector3.zero;
            if (View == PreviewView.Hands)
            {
                HoldUpHands(dt);
                return;
            }
            if (View == PreviewView.Skin)
            {
                TurnFace(dt);
                return;
            }

            bool hair = View == PreviewView.Hair;
            _turntable.localRotation = Quaternion.Euler(0f, StartAngle + _time * TurnDegreesPerSecond, 0f);
            RiderPose pose = _solver.Step(new RiderPoseInput { Grounded = true }, dt);
            Pose(pose);
            _outfit.SetGearState(false, false);
            if (!hair && View != PreviewView.Head) return;

            // The camera goes round with the head but does not nod with it
            Vector3 at = _stage.InverseTransformPoint(_body.Socket(RiderSocket.Head).position);
            at.y += hair ? HairTargetHeight : HeadTargetHeight;
            Aim(at + (hair ? HairCamera : HeadCamera), at);
            _rig.localRotation = pose.RigRotation * Quaternion.Euler(0f, 0f, NodDegrees * Mathf.Sin(_time * NodRate));
        }

        // Both hands up before the chest, and the chest to the camera, whichever way the stance has it
        private void HoldUpHands(float dt)
        {
            RiderPose pose = _solver.Step(new RiderPoseInput { Grounded = true }, dt);
            Quaternion chest = pose.UpperBody;
            pose.ElbowLeft = ProceduralAnimation.SolveTwoBone(pose.ShoulderLeft, pose.ShoulderLeft + chest * new Vector3(HandsInward, HandsUp, HandsForward),
                RiderPoseSolver.UpperArmLength, RiderPoseSolver.ForearmLength, chest * HandsElbowLeft, out pose.HandLeft);
            pose.ElbowRight = ProceduralAnimation.SolveTwoBone(pose.ShoulderRight, pose.ShoulderRight + chest * new Vector3(-HandsInward, HandsUp, HandsForward),
                RiderPoseSolver.UpperArmLength, RiderPoseSolver.ForearmLength, chest * HandsElbowRight, out pose.HandRight);

            Vector3 front = pose.RigRotation * chest * Vector3.forward;
            float facing = Mathf.Atan2(front.x, front.z) * Mathf.Rad2Deg;
            _turntable.localRotation = Quaternion.Euler(0f, HandsSwayDegrees * Mathf.Sin(_time * HandsSwayRate) - facing, 0f);
            Pose(pose);
            _outfit.SetGearState(false, false);

            Vector3 at = _stage.InverseTransformPoint((_body.Socket(RiderSocket.HandLeft).position + _body.Socket(RiderSocket.HandRight).position) * 0.5f);
            Aim(at + HandsCamera, at);
        }

        // The face to the camera, whichever way he looks, turning a little to either side to show an ear
        private void TurnFace(float dt)
        {
            Pose(_solver.Step(new RiderPoseInput { Grounded = true }, dt));
            _outfit.SetGearState(false, false);

            Transform head = _body.Socket(RiderSocket.Head);
            Vector3 front = _turntable.InverseTransformDirection(head.forward);
            float facing = Mathf.Atan2(front.x, front.z) * Mathf.Rad2Deg;
            _turntable.localRotation = Quaternion.Euler(0f, SkinSwayDegrees * Mathf.Sin(_time * HandsSwayRate) - facing, 0f);

            Vector3 at = _stage.InverseTransformPoint(head.position);
            at.y += SkinTargetHeight;
            Aim(at + SkinCamera, at);
        }

        private void Pose(in RiderPose pose)
        {
            _rig.localPosition = pose.RigPosition;
            _rig.localRotation = pose.RigRotation;
            _board.localPosition = pose.BoardPosition;
            _board.localRotation = pose.BoardRotation;
            _body.Place(pose);
        }

        private void Ride(float dt)
        {
            float previous = _time % CycleSeconds;
            _time += dt;
            _sinceThrow = Mathf.Min(_sinceThrow + dt, SnowballRegrowSeconds + 1f);
            float t = _time % CycleSeconds;

            _turntable.localRotation = Quaternion.Euler(0f, StartAngle + _time * TurnDegreesPerSecond, 0f);

            bool aiming = t >= AimFrom && t < AimTo;
            if (t > previous)
            {
                if (_shootsPellets)
                {
                    for (int i = 0; i < ShotsAt.Length; i++)
                    {
                        if (previous < ShotsAt[i] && t >= ShotsAt[i]) Shoot();
                    }
                }
                else if (previous < ThrowAt && t >= ThrowAt)
                {
                    Throw();
                    _sinceThrow = 0f;
                }
            }

            float carve = Mathf.Sin(_time * CarveRate);
            _speedKmh = Mathf.MoveTowards(_speedKmh, _outfit.HoldsHat && t < HoldHatTo ? HoldHatKmh : RideKmh, SpeedUp * dt);
            var input = new RiderPoseInput
            {
                Grounded = true,
                SpeedKmh = _speedKmh,
                Lean = (_onBike ? 18f : 9f) * carve,
                Steer = 0.7f * carve,
                Aiming = aiming,
                Rifle = _shootsPellets,
                HoldsHat = _outfit.HoldsHat
            };
            RiderPose pose = _onBike ? _bikeSolver.Step(input, dt) : _solver.Step(input, dt);

            Pose(pose);
            if (_onBike) _bike.Place(_bikeSolver.Bike);

            bool drawn = _shootsPellets && pose.AimWeight > RifleDrawnWeight;
            bool snowball = !_shootsPellets && aiming && pose.AimWeight > SnowballHeldWeight && _sinceThrow >= SnowballRegrowSeconds;
            _outfit.SetGearState(drawn, snowball, pose.RightHandFree);

            // He goes nowhere, so a cape has to be told
            _outfit.Wind = _turntable.forward * (_speedKmh / 3.6f);
        }

        private void Shoot()
        {
            if (_onBike) _bikeSolver.Shoot();
            else _solver.Shoot();
        }

        private void Throw()
        {
            if (_onBike) _bikeSolver.Throw();
            else _solver.Throw();
        }

        private RenderTexture EnsureTexture()
        {
            if (_texture != null) return _texture;

            _texture = new RenderTexture(TextureWidth, TextureHeight, 16, RenderTextureFormat.ARGB32)
            {
                name = "RiderPreview",
                antiAliasing = 4,
                useMipMap = false,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            _texture.Create();
            ClearTexture();
            return _texture;
        }

        private void ClearTexture()
        {
            if (_texture == null) return;

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _texture;
            GL.Clear(true, true, new Color(0f, 0f, 0f, 0f));
            RenderTexture.active = previous;
        }
    }
}
