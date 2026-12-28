using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Configuration;
using Shredsquatch.Modes;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;
using Shredsquatch.UI;
using Shredsquatch.Progression;
using Shredsquatch.Rendering;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Core
{
    /// <summary>
    /// Initializes the game scene by wiring up all system references.
    /// Place this on a GameObject in your scene and assign the configurations.
    /// </summary>
    public class SceneInitializer : MonoBehaviour
    {
        [Header("Configuration Assets")]
        [SerializeField] private PrefabRegistry _prefabRegistry;
        [SerializeField] private VisualAssetsConfig _visualAssets;
        [SerializeField] private GameAudioConfig _audioConfig;

        [Header("Scene References")]
        [SerializeField] private Transform _playerSpawnPoint;
        [SerializeField] private TerrainGenerator _terrainGenerator;
        [SerializeField] private HUDController _hudController;

        [Header("Options")]
        [SerializeField] private bool _spawnPlayerOnStart = true;
        [SerializeField] private bool _initializeSasquatch = true;
        [SerializeField] private float _sasquatchSpawnDelay = 30f;
        [SerializeField] private float _spawnHeightOffset = 0.5f;

        // Runtime references
        private GameObject _playerInstance;

        // True from the start of a run until the world is next put back at the start line
        private bool _mountainRidden;

        private GameObject _sasquatchInstance;
        private GameAudioDirector _audioDirector;
        private GameFlowUI _flowUI;
        private TutorialPrompts _tutorial;
        private CourseOriginShifter _originShifter;
        private AvalancheDirector _avalanche;
        private StormDirector _storm;
        private CouloirRockfall _rockfall;
        private IcicleDirector _icicles;
        private GhostRace _ghost;
        private RescueDirector _rescue;
        private DogRaceDirector _dogRace;
        private CourseAnnouncer _courseAnnouncer;
        private Npc.NpcDirector _npcs;
        private Npc.PeopleDirector _people;
        private Lake.LakeLifeDirector _lakeLife;
        private Sleighs.SleighDirector _sleighs;
        private Props.PropDirector _props;
        private Wildlife.WildlifeDirector _wildlife;
        private Tracks.SnowTrackSystem _tracks;
        private Modes.TownTraffic _townTraffic;
        private Town.TownFires _townFires;
        private Modes.StreetSignalLamps _signalLamps;
        private Modes.FoldingSigns _foldingSigns;
        private Toys.PeelDirector _peels;
        private Modes.LightShowLamps _showLamps;
        private Modes.SkiJumpDirector _skiJump;
        private Modes.JumpGapDirector _jumpGaps;
        private Lifts.LiftDirector _lifts;
        private Slalom.SlalomDirector _slalom;
        private Lake.Curling.CurlingDirector _curling;
        private Yukigassen.YukigassenDirector _gauntlet;
        private MiniGames.MiniGameDirector _miniGames;
        private SweatBonus _sweat;
        private FirstSigns _signs;
        private ViewSurface _viewSurface;

        private void Awake()
        {
            ValidateReferences();
        }

        private void Start()
        {
            // Ensure GameFeedback singleton exists for wiring
            if (GameFeedback.Instance == null)
            {
                var feedbackObj = new GameObject("GameFeedback");
                feedbackObj.AddComponent<GameFeedback>();
            }

            EnsureSystems();
            PopulateRegistryIfNeeded();
            WireTerrainGenerator();

            if (_spawnPlayerOnStart)
            {
                SpawnPlayer();
            }

            if (_initializeSasquatch)
            {
                Invoke(nameof(SpawnSasquatch), _sasquatchSpawnDelay);
            }

            WireHUD();
            WireManagers();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted += HandleRunStarted;
                GameManager.Instance.OnReturnedToMenu += HandleReturnedToMenu;
                GameManager.Instance.OnRunContinued += HandleRunContinued;
                GameManager.Instance.OnRunKept += CoffeeMat.Keep;
                GameManager.Instance.OnRunContinued += CoffeeMat.Restore;
            }

            Debug.Log("[SceneInitializer] Scene initialization complete");
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= HandleRunStarted;
                GameManager.Instance.OnReturnedToMenu -= HandleReturnedToMenu;
                GameManager.Instance.OnRunContinued -= HandleRunContinued;
                GameManager.Instance.OnRunKept -= CoffeeMat.Keep;
                GameManager.Instance.OnRunContinued -= CoffeeMat.Restore;
            }
        }

        private void HandleRunStarted()
        {
            ResetToStartLine();
            _mountainRidden = true;
        }

        // The Sasquatch is made half a minute after the page has loaded. A kept run ridden on before that may have
        // had one on the hunt already: it is made now, and handed the run, which it was not there to hear of itself
        private void HandleRunContinued(KeptRun run)
        {
            if (!_initializeSasquatch || _sasquatchInstance != null) return;
            SpawnSasquatch();
            var sasquatchAI = _sasquatchInstance != null ? _sasquatchInstance.GetComponent<SasquatchAI>() : null;
            if (sasquatchAI != null) sasquatchAI.TakeUp(run);
        }

        private void HandleReturnedToMenu()
        {
            // The film goes all over the mountain and makes it as it goes: it is the start's again after that
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Film)
            {
                _mountainRidden = true;
                return;
            }
            ResetToStartLine();
            _mountainRidden = false;
        }

        /// <summary>
        /// Every run (including restarts after a long descent) begins at the spawn point,
        /// so make sure terrain exists there and the rider stands on it. Going back to the title
        /// does the same, so the menu sits over the top of the mountain and not over the place
        /// the last run ended.
        /// </summary>
        private void ResetToStartLine()
        {
            if (_playerInstance == null) return;

            var playerController = _playerInstance.GetComponent<Player.PlayerController>();
            if (playerController != null)
            {
                playerController.TeleportTo(playerController.SpawnPosition, playerController.SpawnRotation);
            }

            if (_terrainGenerator != null)
            {
                // A mountain that has been ridden is built again, so the coins that were
                // collected and anything else the run changed are back. One that has not
                // (the first run, or a run started from the title) is left as it is: building
                // it twice would only add a pause when the run starts.
                if (_mountainRidden)
                {
                    _terrainGenerator.RebuildForNewRun();
                }
                else
                {
                    _terrainGenerator.GenerateInitialChunks();
                }
            }

            PlacePlayerOnTerrain();
        }

        /// <summary>
        /// Drop the rider onto the terrain surface below/above their current XZ position.
        /// The scene places the player at a fixed height that rarely matches the generated ground.
        /// </summary>
        private void PlacePlayerOnTerrain()
        {
            if (_playerInstance == null) return;

            // Freshly generated chunk colliders must be pushed to the physics scene before querying
            Physics.SyncTransforms();

            Vector3 current = _playerInstance.transform.position;
            int groundLayer = LayerMask.NameToLayer("Ground");
            int mask = groundLayer >= 0 ? 1 << groundLayer : ~0;
            Vector3 origin = new Vector3(current.x, current.y + 500f, current.z);

            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 1500f, mask))
            {
                Debug.LogWarning("[SceneInitializer] No ground found under the spawn point; leaving player where it is");
                return;
            }

            Vector3 spawn = hit.point + Vector3.up * _spawnHeightOffset;
            Quaternion rotation = _playerInstance.transform.rotation;

            var playerController = _playerInstance.GetComponent<Player.PlayerController>();
            if (playerController != null)
            {
                playerController.TeleportTo(spawn, rotation);
                playerController.SetSpawnPoint(spawn, rotation);
            }
            else
            {
                _playerInstance.transform.position = spawn;
            }
        }

        /// <summary>
        /// Create the systems that live outside the scene file: sound, the HUD and menus, and
        /// progression. Each is built in code, so the scene needs nothing wired for them.
        /// </summary>
        private void EnsureSystems()
        {
            if (AudioManager.Instance == null)
            {
                new GameObject("AudioManager").AddComponent<AudioManager>();
            }

            _audioDirector = GameAudioDirector.Instance;
            if (_audioDirector == null)
            {
                _audioDirector = new GameObject("GameAudioDirector").AddComponent<GameAudioDirector>();
            }

            if (AchievementManager.Instance == null)
            {
                new GameObject("AchievementManager").AddComponent<AchievementManager>();
            }

            if (LeaderboardManager.Instance == null)
            {
                new GameObject("LeaderboardManager").AddComponent<LeaderboardManager>();
            }

            if (_hudController == null)
            {
                _hudController = new GameObject("HUD").AddComponent<HUDController>();
            }

            _flowUI = GameFlowUI.Instance;
            if (_flowUI == null)
            {
                _flowUI = new GameObject("GameFlowUI").AddComponent<GameFlowUI>();
            }

            // The on-screen touch controls: out of sight until a finger touches the screen (or the
            // browser says it is a phone or a tablet)
            if (TouchControls.Instance == null)
            {
                new GameObject("TouchControls").AddComponent<TouchControls>();
            }

            // Moves the world back under the rider on a long run
            _originShifter = CourseOriginShifter.Instance;
            if (_originShifter == null)
            {
                _originShifter = new GameObject("CourseOriginShifter").AddComponent<CourseOriginShifter>();
            }

            _tutorial = new GameObject("TutorialPrompts").AddComponent<TutorialPrompts>();

            if (EnvironmentController.Instance == null)
            {
                new GameObject("Environment").AddComponent<EnvironmentController>();
            }

            // Each only does anything while its mode is being played
            var modes = new GameObject("GameModes");
            _avalanche = modes.AddComponent<AvalancheDirector>();
            _storm = modes.AddComponent<StormDirector>();
            _rockfall = modes.AddComponent<CouloirRockfall>();
            _icicles = modes.AddComponent<IcicleDirector>();               // what comes down from the ceiling under the ice river
            _courseAnnouncer = modes.AddComponent<CourseAnnouncer>();      // the course's section banners, in every mode
            _townTraffic = modes.AddComponent<TownTraffic>();              // Hollypine's cars and plows, in every mode
            _townFires = modes.AddComponent<Town.TownFires>();             // and the fires in its alleys
            _signalLamps = modes.AddComponent<StreetSignalLamps>();        // and the lamps of its traffic signals
            _foldingSigns = modes.AddComponent<FoldingSigns>();            // the little signs on the resort's pavements
            _peels = modes.AddComponent<Toys.PeelDirector>();              // what is left lying on the snow to slip on
            _showLamps = modes.AddComponent<LightShowLamps>();             // the bulbs of the light show, and the glow round them
            _skiJump = modes.AddComponent<SkiJumpDirector>();              // the board of the ski jumps in the cliffs
            _jumpGaps = modes.AddComponent<JumpGapDirector>();             // marks the jump gaps, and pays for those that are cleared
            _ghost = modes.AddComponent<GhostRace>();                      // the rider's best run, ridden beside them
            _rescue = modes.AddComponent<RescueDirector>();                // hurt skiers, and the sled to bring them down on
            _dogRace = modes.AddComponent<DogRaceDirector>();              // the dogsled race, and the camp where its sled is to be had
            _sweat = modes.AddComponent<SweatBonus>();                     // the bonus every ten kilometres, in every mode
            _signs = modes.AddComponent<FirstSigns>();                     // the Sasquatch's roars and footprints before it comes
            _signs.SetPrompts(_tutorial);

            // The frame rate limit from the settings, and the counter that shows what comes of it
            var display = new GameObject("Display");
            display.AddComponent<FrameRateLimiter>();
            display.AddComponent<FpsCounter>();
            _viewSurface = display.AddComponent<ViewSurface>();            // smooth edges for the player's view
            display.AddComponent<ViewSharpness>();                         // and in a browser, as sharp as the screen shows
            display.AddComponent<SessionNotes>();                          // what the game is doing, for a web page's crash log

            // Points over hit targets and speech bubbles over shouting riders
            if (WorldLabels.Instance == null)
            {
                new GameObject("WorldLabels").AddComponent<WorldLabels>();
            }

            // The other riders on the mountain
            _npcs = Npc.NpcDirector.Instance;
            if (_npcs == null)
            {
                _npcs = new GameObject("NpcRiders").AddComponent<Npc.NpcDirector>();
            }

            // The people of the town and the lodge, who look out for the town's cars
            _people = Npc.PeopleDirector.Instance;
            if (_people == null)
            {
                _people = new GameObject("People").AddComponent<Npc.PeopleDirector>();
            }
            _people.SetTraffic(_townTraffic);

            // The skaters and the hockey game out on the frozen lake
            _lakeLife = Lake.LakeLifeDirector.Instance;
            if (_lakeLife == null)
            {
                _lakeLife = new GameObject("LakeLife").AddComponent<Lake.LakeLifeDirector>();
            }

            // Sleigh rides on the groomed runs, and Santa's down the light show
            _sleighs = Sleighs.SleighDirector.Instance;
            if (_sleighs == null)
            {
                _sleighs = new GameObject("Sleighs").AddComponent<Sleighs.SleighDirector>();
            }

            // Snowmen, signs, decorated trees and balloons near the rider
            _props = Props.PropDirector.Instance;
            if (_props == null)
            {
                _props = new GameObject("PropDirector").AddComponent<Props.PropDirector>();
            }

            // The animals: birds in the trees, elk herds, snow foxes and the bear to chase
            _wildlife = Wildlife.WildlifeDirector.Instance;
            if (_wildlife == null)
            {
                _wildlife = new GameObject("Wildlife").AddComponent<Wildlife.WildlifeDirector>();
            }

            // The marks boards, skis, feet and paws leave in the snow
            _tracks = Tracks.SnowTrackSystem.Instance;
            if (_tracks == null)
            {
                _tracks = new GameObject("SnowTracks").AddComponent<Tracks.SnowTrackSystem>();
            }

            // The snow dust in the air: its own object, not a part of the marks'
            if (Tracks.SnowDust.Instance == null)
            {
                new GameObject("SnowDust").AddComponent<Tracks.SnowDust>();
            }

            // The ski lifts: towers, cables, chairs and gondola cabins near the rider
            _lifts = Lifts.LiftDirector.Instance;
            if (_lifts == null)
            {
                _lifts = new GameObject("LiftDirector").AddComponent<Lifts.LiftDirector>();
            }

            // The slalom courses: flags, arches and the gate judge
            _slalom = Slalom.SlalomDirector.Instance;
            if (_slalom == null)
            {
                _slalom = new GameObject("SlalomDirector").AddComponent<Slalom.SlalomDirector>();
            }

            // The curling on the frozen lake: the sheet, the Keeper of the ice and the game against them
            _curling = Lake.Curling.CurlingDirector.Instance;
            if (_curling == null)
            {
                _curling = new GameObject("CurlingDirector").AddComponent<Lake.Curling.CurlingDirector>();
            }

            // The snow gauntlet on top of the ice river: the forts, the two teams and the snowballs
            _gauntlet = Yukigassen.YukigassenDirector.Instance;
            if (_gauntlet == null)
            {
                _gauntlet = new GameObject("SnowGauntlet").AddComponent<Yukigassen.YukigassenDirector>();
            }

            // The games in the lodge's corner, and the fishing on the lake
            _miniGames = MiniGames.MiniGameDirector.Instance;
            if (_miniGames == null)
            {
                _miniGames = new GameObject("MiniGameDirector").AddComponent<MiniGames.MiniGameDirector>();
            }

            // The settings page's picture of the chosen rider skin
            if (Player.RiderPreview.Instance == null)
            {
                new GameObject("RiderPreview").AddComponent<Player.RiderPreview>();
            }
        }

        private void ValidateReferences()
        {
            if (_prefabRegistry == null)
            {
                // Create a runtime PrefabRegistry so the game can boot without Inspector config
                _prefabRegistry = ScriptableObject.CreateInstance<PrefabRegistry>();
                Debug.LogWarning("[SceneInitializer] No PrefabRegistry assigned - created runtime instance");
            }

            if (_terrainGenerator == null)
            {
                _terrainGenerator = FindObjectOfType<TerrainGenerator>();
            }

            if (_hudController == null)
            {
                _hudController = FindObjectOfType<HUDController>();
            }
        }

        private void PopulateRegistryIfNeeded()
        {
            if (_prefabRegistry == null) return;

            if (_prefabRegistry.Validate(out string[] missing))
                return; // All required prefabs already assigned

            // Find or create the procedural asset factory
            var factory = ProceduralAssetFactory.Instance;
            if (factory == null)
            {
                var factoryObj = new GameObject("ProceduralAssetFactory");
                factory = factoryObj.AddComponent<ProceduralAssetFactory>();
            }

            factory.PopulatePrefabRegistry(_prefabRegistry);

            Debug.Log($"[SceneInitializer] Auto-populated {missing.Length} missing prefabs from ProceduralAssetFactory");
        }

        private void WireTerrainGenerator()
        {
            if (_terrainGenerator == null) return;

            // Set prefabs from registry
            if (_prefabRegistry != null)
            {
                _terrainGenerator.SetPrefabsFromRegistry(_prefabRegistry);
            }

            Debug.Log("[SceneInitializer] TerrainGenerator wired with prefabs");
        }

        private void SpawnPlayer()
        {
            // Adopt a scene-placed player if one exists instead of spawning a duplicate
            var scenePlayer = GameObject.FindGameObjectWithTag("Player");
            if (scenePlayer != null)
            {
                _playerInstance = scenePlayer;
                WirePlayerInstance();
                Debug.Log("[SceneInitializer] Adopted scene-placed player");
                return;
            }

            if (_prefabRegistry == null || _prefabRegistry.PlayerPrefab == null)
            {
                Debug.LogWarning("[SceneInitializer] Cannot spawn player - prefab not assigned");
                return;
            }

            Vector3 spawnPos = _playerSpawnPoint != null
                ? _playerSpawnPoint.position
                : new Vector3(0, 5, 0);

            Quaternion spawnRot = _playerSpawnPoint != null
                ? _playerSpawnPoint.rotation
                : Quaternion.identity;

            _playerInstance = Instantiate(_prefabRegistry.PlayerPrefab, spawnPos, spawnRot);
            _playerInstance.name = "Player";
            WirePlayerInstance();

            Debug.Log("[SceneInitializer] Player spawned at " + spawnPos);
        }

        private void WirePlayerInstance()
        {
            if (_playerInstance == null) return;

            // Notify GameManager
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetPlayerReference(_playerInstance.transform);
            }

            // Wire to terrain generator and generate initial terrain
            if (_terrainGenerator != null)
            {
                _terrainGenerator.SetPlayerReference(_playerInstance.transform);
                _terrainGenerator.GenerateInitialChunks();
            }

            // Stand the rider on the generated surface
            PlacePlayerOnTerrain();

            // The unlockable board trail is built in code, like the rest of the rider
            if (_playerInstance.GetComponent<Player.BoardTrail>() == null)
            {
                _playerInstance.AddComponent<Player.BoardTrail>();
            }

            // On the board, or on the snow bike once it is owned and picked
            if (_playerInstance.GetComponent<Player.RideSwitcher>() == null)
            {
                _playerInstance.AddComponent<Player.RideSwitcher>();
            }

            // So are the throwing arm and the watch for crevasses
            if (_playerInstance.GetComponent<Throwing.ProjectileThrower>() == null)
            {
                _playerInstance.AddComponent<Throwing.ProjectileThrower>();
            }

            var crevasses = _playerInstance.GetComponent<Player.CrevasseWatcher>();
            if (crevasses == null)
            {
                crevasses = _playerInstance.AddComponent<Player.CrevasseWatcher>();
            }
            crevasses.SetTerrain(_terrainGenerator);

            // And the watch over the frozen lake's thin ice
            var thinIce = _playerInstance.GetComponent<Player.ThinIceWatcher>();
            if (thinIce == null) thinIce = _playerInstance.AddComponent<Player.ThinIceWatcher>();
            thinIce.SetTerrain(_terrainGenerator);

            // And the water of the resort's hot springs
            var springs = _playerInstance.GetComponent<Player.HotSpringWatcher>();
            if (springs == null) springs = _playerInstance.AddComponent<Player.HotSpringWatcher>();
            springs.SetTerrain(_terrainGenerator);

            // Smooth edges for the player's camera
            Camera eye = _playerInstance.GetComponentInChildren<Camera>();
            if (_viewSurface != null) _viewSurface.SetCamera(eye);

            // And depth that holds far from the world's origin
            if (eye != null && eye.GetComponent<Rendering.SteadyDepth>() == null) eye.gameObject.AddComponent<Rendering.SteadyDepth>();

            // Wire GameFeedback to player components
            if (GameFeedback.Instance != null)
            {
                var crashHandler = _playerInstance.GetComponent<Player.CrashHandler>();
                if (crashHandler != null)
                    GameFeedback.Instance.SetCrashHandler(crashHandler);

                var cam = _playerInstance.GetComponentInChildren<Player.FirstPersonCamera>();
                if (cam != null)
                    GameFeedback.Instance.SetCamera(cam);
            }
        }

        private void SpawnSasquatch()
        {
            if (_prefabRegistry == null || _prefabRegistry.SasquatchPrefab == null)
            {
                Debug.LogWarning("[SceneInitializer] Cannot spawn Sasquatch - prefab not assigned");
                return;
            }

            if (_playerInstance == null)
            {
                Debug.LogWarning("[SceneInitializer] Cannot spawn Sasquatch - no player");
                return;
            }

            // Made early (a kept run ridden on at once), there is no second one when its time comes
            CancelInvoke(nameof(SpawnSasquatch));

            // Spawn behind and above player
            Vector3 spawnPos = _playerInstance.transform.position + new Vector3(0, 10, -50);
            _sasquatchInstance = Instantiate(_prefabRegistry.SasquatchPrefab, spawnPos, Quaternion.identity);
            _sasquatchInstance.name = "Sasquatch";

            // Wire Sasquatch to target player
            var sasquatchAI = _sasquatchInstance.GetComponent<SasquatchAI>();
            if (sasquatchAI != null)
            {
                sasquatchAI.SetPlayerReference(_playerInstance.transform);
            }

            // Wire HUD to Sasquatch
            if (_hudController != null)
            {
                _hudController.SetSasquatch(sasquatchAI);
            }

            // Wire GameFeedback to Sasquatch
            if (GameFeedback.Instance != null && sasquatchAI != null)
            {
                GameFeedback.Instance.SetSasquatch(sasquatchAI);
            }

            // Wire AchievementManager to Sasquatch
            var achievementManager = AchievementManager.Instance;
            if (achievementManager != null && sasquatchAI != null)
            {
                achievementManager.SetSasquatch(sasquatchAI);
            }

            // Its nearness brings the hint about it, and its coming is what the signs are about
            if (_tutorial != null) _tutorial.SetSasquatch(sasquatchAI);
            if (_signs != null) _signs.SetSasquatch(sasquatchAI);

            // The bonus every ten kilometres names the Sasquatch that got faster
            if (_sweat != null && sasquatchAI != null)
            {
                _sweat.SetSasquatch(sasquatchAI);
            }

            // Give it its voice
            if (_audioDirector != null && sasquatchAI != null)
            {
                _audioDirector.SetSasquatch(sasquatchAI);
            }

            // The other riders flee it and shout about it
            if (_npcs != null && sasquatchAI != null)
            {
                _npcs.SetSasquatch(sasquatchAI);
            }

            // So do the skaters and the hockey players
            if (_lakeLife != null && sasquatchAI != null)
            {
                _lakeLife.SetSasquatch(sasquatchAI);
            }

            // The two teams in the snow gauntlet duck behind their walls from it
            if (_gauntlet != null && sasquatchAI != null)
            {
                _gauntlet.SetSasquatch(sasquatchAI);
            }

            // It slips as well as anybody
            if (_peels != null && sasquatchAI != null)
            {
                _peels.SetSasquatch(sasquatchAI);
            }

            // The animals scatter from it, and a chased bear breaks off
            if (_wildlife != null && sasquatchAI != null)
            {
                _wildlife.SetSasquatch(sasquatchAI);
            }

            Debug.Log("[SceneInitializer] Sasquatch spawned");
        }

        private void WireHUD()
        {
            if (_hudController == null || _playerInstance == null) return;

            var playerController = _playerInstance.GetComponent<Player.PlayerController>();
            var trickController = _playerInstance.GetComponent<Tricks.TrickController>();

            if (playerController != null)
            {
                _hudController.SetPlayer(playerController);
            }

            if (trickController != null)
            {
                _hudController.SetTrickController(trickController);
            }

            var railController = _playerInstance.GetComponent<Tricks.RailGrindController>();
            if (railController != null)
            {
                _hudController.SetRailGrindController(railController);
            }

            Debug.Log("[SceneInitializer] HUD wired to player");
        }

        private void WireManagers()
        {
            // Wire AchievementManager to trick controller and rail grind controller
            var achievementManager = AchievementManager.Instance;
            if (achievementManager != null && _playerInstance != null)
            {
                var trickController = _playerInstance.GetComponent<Tricks.TrickController>();
                if (trickController != null)
                {
                    achievementManager.SetTrickController(trickController);
                }

                var railController = _playerInstance.GetComponent<Tricks.RailGrindController>();
                if (railController != null)
                {
                    achievementManager.SetRailGrindController(railController);
                }
            }

            // Unlock toasts on the HUD, and the results screen lists what a run unlocked
            if (achievementManager != null)
            {
                if (_hudController != null) _hudController.SetAchievementManager(achievementManager);
                if (_flowUI != null) _flowUI.SetAchievementManager(achievementManager);
                if (_audioDirector != null) _audioDirector.SetAchievementManager(achievementManager);
            }

            if (_playerInstance != null)
            {
                if (_originShifter != null) _originShifter.SetPlayer(_playerInstance);
                if (_audioDirector != null) _audioDirector.SetPlayer(_playerInstance);
                if (_tutorial != null) _tutorial.SetPlayer(_playerInstance);
                if (_signs != null) _signs.SetPlayer(_playerInstance);
                if (_avalanche != null) _avalanche.SetPlayer(_playerInstance);
                if (_storm != null) _storm.SetPlayer(_playerInstance);
                if (_rockfall != null) _rockfall.SetPlayer(_playerInstance);
                if (_icicles != null) _icicles.SetPlayer(_playerInstance);
                if (_ghost != null) _ghost.SetPlayer(_playerInstance);
                if (_rescue != null) _rescue.SetPlayer(_playerInstance);
                if (_dogRace != null) _dogRace.SetPlayer(_playerInstance);
                if (_courseAnnouncer != null) _courseAnnouncer.SetPlayer(_playerInstance);
                if (_npcs != null) _npcs.SetPlayer(_playerInstance);
                if (_people != null) _people.SetPlayer(_playerInstance);
                if (_lakeLife != null) _lakeLife.SetPlayer(_playerInstance);
                if (_sleighs != null) _sleighs.SetPlayer(_playerInstance);
                if (_props != null) _props.SetPlayer(_playerInstance);
                if (_wildlife != null) _wildlife.SetPlayer(_playerInstance);
                if (_tracks != null) _tracks.SetPlayer(_playerInstance);
                if (_townTraffic != null) _townTraffic.SetPlayer(_playerInstance);
                if (_townFires != null) _townFires.SetPlayer(_playerInstance);
                if (_signalLamps != null) _signalLamps.SetPlayer(_playerInstance);
                if (_foldingSigns != null) _foldingSigns.SetPlayer(_playerInstance);
                if (_peels != null) _peels.SetPlayer(_playerInstance);
                if (_skiJump != null) _skiJump.SetPlayer(_playerInstance);
                if (_jumpGaps != null) _jumpGaps.SetPlayer(_playerInstance);
                if (_lifts != null) _lifts.SetPlayer(_playerInstance);
                if (_slalom != null) _slalom.SetPlayer(_playerInstance);
                if (_curling != null) _curling.SetPlayer(_playerInstance);
                if (_gauntlet != null) _gauntlet.SetPlayer(_playerInstance);
                if (_miniGames != null) _miniGames.SetPlayer(_playerInstance);
            }

            if (_originShifter != null) _originShifter.SetTerrain(_terrainGenerator);
            if (_avalanche != null) _avalanche.SetTerrain(_terrainGenerator);
            if (_npcs != null) _npcs.SetTerrain(_terrainGenerator);
            if (_people != null) _people.SetTerrain(_terrainGenerator);
            if (_lakeLife != null) _lakeLife.SetTerrain(_terrainGenerator);
            if (_sleighs != null) _sleighs.SetTerrain(_terrainGenerator);
            if (_wildlife != null) _wildlife.SetTerrain(_terrainGenerator);
            if (_tracks != null) _tracks.SetTerrain(_terrainGenerator);
            if (_townTraffic != null) _townTraffic.SetTerrain(_terrainGenerator);
            if (_townFires != null) _townFires.SetTerrain(_terrainGenerator);
            if (_signalLamps != null) _signalLamps.SetTerrain(_terrainGenerator);
            if (_foldingSigns != null) _foldingSigns.SetTerrain(_terrainGenerator);
            if (_peels != null) _peels.SetTerrain(_terrainGenerator);
            if (_showLamps != null) _showLamps.SetTerrain(_terrainGenerator);
            if (_skiJump != null) _skiJump.SetTerrain(_terrainGenerator);
            if (_jumpGaps != null) _jumpGaps.SetTerrain(_terrainGenerator);
            if (_ghost != null)
            {
                _ghost.SetTerrain(_terrainGenerator);
                TerrainGenerator terrain = _terrainGenerator;
                _ghost.Blocked = (x, courseZ, room) => terrain != null
                    && (CragLayout.Blocks(terrain.Seed, terrain.Features, x, courseZ, room) || AFrameLayout.Blocks(terrain.Seed, terrain.Features, x, courseZ, room)
                        || SnowBeltLayout.Blocks(terrain.Seed, terrain.Features, x, courseZ, room) || BigRideLayout.BlocksStone(terrain.Seed, terrain.Features, x, courseZ, room)
                        || SummitLayout.Blocks(terrain.Seed, terrain.Features, x, courseZ, room)
                        // What stands past a jump gap's ramp, but not to a rider on its line: beside them the ghost goes past it
                        || (JumpGapLips.StopsRock(terrain.Seed, terrain.Features, x, courseZ, room)
                            && !(_playerInstance != null && JumpGapLips.StopsRock(terrain.Seed, terrain.Features, _playerInstance.transform.position.x, courseZ, room))));
            }
            if (_rescue != null) _rescue.SetTerrain(_terrainGenerator);
            if (_dogRace != null) _dogRace.SetTerrain(_terrainGenerator);
            if (_lifts != null) _lifts.SetTerrain(_terrainGenerator);
            if (_slalom != null) _slalom.SetTerrain(_terrainGenerator);
            if (_curling != null) _curling.SetTerrain(_terrainGenerator);
            if (_gauntlet != null) _gauntlet.SetTerrain(_terrainGenerator);
            if (_miniGames != null) _miniGames.SetTerrain(_terrainGenerator);

            Debug.Log("[SceneInitializer] Managers wired");
        }

        /// <summary>
        /// Get the current player instance.
        /// </summary>
        public GameObject GetPlayer()
        {
            return _playerInstance;
        }

        /// <summary>
        /// Get the current Sasquatch instance.
        /// </summary>
        public GameObject GetSasquatch()
        {
            return _sasquatchInstance;
        }

        /// <summary>
        /// Manually trigger Sasquatch spawn (for game mode changes).
        /// </summary>
        public void TriggerSasquatchSpawn()
        {
            if (_sasquatchInstance == null)
            {
                SpawnSasquatch();
            }
        }
    }
}
