# Changelog

All notable changes to Shredsquatch will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Fixed

- The project now opens, compiles and runs in Unity 2023.2.20f1. Opening it
  for the first time turned up, in order:
  - `Assets/csc.rsp` had comments in it. Unity passes every word of that file
    to the compiler, which took them for source files (CS2001) and built
    nothing. It holds only the two options now
  - `ProjectSettings/TagManager.asset` was written in a form Unity read as
    having no custom layers. `LayerMask.NameToLayer("Ground")` returned -1,
    so ground raycasts hit the rider's own collider and each new run started
    the rider a body-height higher. Unity has rewritten the file
  - The scene's skybox setting pointed at a shader instead of a material,
    which raised a cast error from `RenderSettings` during a run and tripped
    error recovery
  - Shader errors: hyphens inside `[Header(...)]` in SnowTracks and
    SasquatchFur, and four shadow passes that used `LerpWhiteTo` without
    including `CommonMaterial.hlsl`
  - `ShredsquatchControls.inputactions` used ids that are not GUIDs and
    failed to import
  - Two Play Mode tests were wrong (one moved a CharacterController by its
    transform, one expected a catch from a Sasquatch that had not spawned)
- `StartingGround`, a 1 km by 2 km plane left in the scene from before the
  terrain was procedural, lay above the real slope from about 0.3 km to
  1 km. Its renderer is off (the collider under the spawn point stays), so
  the first kilometre is no longer hidden under it or in its shadow
- Snowflakes were drawn as squares. They are soft round dots: the flake
  material blends a small generated disc texture using the lit shader's own
  blend properties, so no extra shader variant is needed

- Going back to the title screen left the world where the last run ended.
  The rider, terrain, powerups, camera, snowfall and sky now return to the
  start line (`GameManager.OnReturnedToMenu`)
- After a short run, the coins already collected near the start stayed gone
  on the next run, because the chunks they were on were still loaded. A
  mountain that has been ridden is now rebuilt from the start of its seed for
  the next run (`TerrainGenerator.RebuildForNewRun`), which also puts the
  trees and rocks at the start in the same places every run
- The headlamp burned the snow at the rider's feet to plain white: its
  bright core was 20° wide. The core is now 6°, so the beam lays a soft
  pool of light ahead
- The daylight was tuned as if colours were added up the way they look on
  screen; the project renders in linear light, where the same numbers
  washed the snow out. The sun, ambient light and sky colours are worked
  out in linear light now
- The best trick score was never saved: only the best distance was. Runs are
  now folded into the saved progress in one place (`PlayerProgress.RecordRun`),
  which also keeps the best combo and lifetime totals
- Restarting from the pause menu left the new run frozen (time scale 0) and
  threw the old run away; quitting to the menu lost it too. Any run that went
  somewhere is now banked, and achievements and the local leaderboard record
  every finished run (`GameManager.OnRunRecorded`), not only the ones the
  Sasquatch ended
- The Golden Board's x2 was shown but never applied to trick or grind points
- A combo never ended on its own: the counter stayed up until the next
  landing or a crash, so the coin magnet (which only works during a combo)
  stayed on for the rest of the run. A combo now ends when its one-second
  chain window lapses
- Every coin searched the scene for the `Player` tag every frame; coins now
  share one cached lookup
- Coin and powerup prefabs carried a component written as an AudioSource but
  tagged with the AudioListener class ID, giving every pickup on the slope
  its own listener. Collected pickups now hide at once instead of hanging in
  the air until their delayed destroy
- Controller rumble from the Sasquatch being close never switched off again
  after it fell back
- Powerups still running when a run ended carried into the next one
- The cursor was locked at boot regardless of the game state, which would
  have left the new title screen unclickable; it is now locked only while riding

- Terrain streaming no longer regenerates chunks every frame: chunks loaded
  in a square but unloaded by radius, so the corners were rebuilt and
  destroyed nonstop. Loading and unloading now share a circular distance
  (512 m load, 768 m unload) with a chunk of hysteresis
- Landing a 180 no longer sends the rider back uphill at full speed into
  the Sasquatch: a rider landing facing uphill rides away switch, and the
  heading stays within 80° of straight downhill
- A rider who drops 150 m below their last grounded spot is put back on the
  slope instead of falling for the rest of the run
- Terrain chunk borders no longer show a lighting seam: normals come from a
  one-vertex apron of the neighbouring heights instead of each chunk's own
  triangles
- The ground check counted trigger volumes as ground, so any trigger inside
  the ground mask acted as an invisible floor
- Leaving one of two overlapping same-type ramp triggers cancelled the ramp
  bonus; `JumpController` now reference-counts ramp triggers
- Grinds did not end on crash, teleport, run reset or game over, so a stale
  grind could carry into the next run
- Grind score lost points to per-frame rounding (a 150 pts/s rail scored
  about 120 pts/s at 60 fps)
- The jump force used a hard-coded gravity of 20 instead of the
  `SnowboardPhysics` gravity
- Project compiles again in the Editor: `ProjectSetupValidator` caught an
  unqualified `Exception` with no `using System;`, and the PlayMode tests had
  an ambiguous `Object` reference plus `SafeExecution.Try` calls that resolved
  to the `Func<T>` overload. Added `com.unity.test-framework` to the manifest,
  which the test asmdefs already referenced
- Runs no longer start in the void: `PlayerController` reset the rider to the
  world origin (below the start plane and inside the terrain). Runs now start
  from a spawn point that `SceneInitializer` snaps onto the generated terrain,
  and restarts regenerate the terrain around it first
- Terrain chunks now line up: noise offsets were in metres but sampled by
  vertex index, so every chunk border was a cliff. The mesh row index also ran
  toward -Z while the slope bias and obstacle placement assumed +Z, leaving
  trees and rails floating or buried. The mountain now descends continuously
  (`_slopeBias` is the drop per metre) instead of flattening to zero after
  ~2.5 km
- `TerrainGenerator` no longer throws when `SceneInitializer` generates the
  first chunks before its own `Start` has run
- Jumping works: the ground check re-grounded the rider on the frame after a
  jump and wiped the vertical velocity, so no airtime, landing, or trick score
  ever happened
- Crashes work: `CrashHandler` only listened for `OnCollisionEnter`, which a
  CharacterController never sends. Obstacle hits now come through
  `OnControllerColliderHit`, stop the board, and lock movement during ragdoll
- Speed constants (km/h) were compared directly against metres-per-second
  speeds, giving a 180 km/h cruise cap and a 108 km/h post-crash speed
- Pausing could never be undone because pause input was ignored while paused
- Steering did nothing to the first-person view: the camera holder was given
  a world-space rotation that cancelled the rider's yaw
- Rail prefabs were tagged `Rail_Fence`/`Rail_Metal`/`Rail_Pipe`/
  `Rail_FallenPine`, none of which exist; grinding only checks for `Rail`
- Nitro had no effect on the scene player (`PowerupManager` had no physics
  reference fallback); coins and powerups are now placed on the terrain
  surface instead of at a fixed world height
- Sasquatch follows the terrain surface and no longer carries a NavMeshAgent
  that logged errors on every enable (no NavMesh exists on procedural terrain)
- Letting go of W mid-frontflip reversed the flip (and could score it as a
  backflip); a flip now keeps the direction it started in
- Tucking (W) or braking (S) through a kicker or drop that launched the rider
  on its own started a flip they never asked for; a W/S already held at a
  no-button launch must be released and pressed again (the other key, or
  holding Jump through the lip, still flips straight away)
- A lip launch in the middle of a rail grind left the grind running in the
  air, where a jump press launched the rider a second time; launching now
  ends the grind
- The Sasquatch placeholder used Unity's built-in default material, which
  renders magenta under URP; it now uses `SasquatchFur.mat`
- The game's assembly definition did not list `UnityEngine.UI`, which its HUD
  code uses and an assembly definition has to reference explicitly; added
- `ProjectSettings.asset` set the colour space under a key Unity does not
  read (`colorSpace`), so the Linear setting was never applied; it now uses
  `m_ActiveColorSpace`
- The manifest pinned TextMesh Pro 3.0.6, which Unity 2023.2 ships inside
  `com.unity.ugui` 2.0 and nothing here uses; the pin and the asmdef
  reference are removed
- Camera shake only died away while playing, so it carried on behind any
  menu; crash, trick and jump state survived a restart; the Sasquatch,
  powerup timers and magnetised coins kept running after a run ended
- The Sasquatch reported a distance of 0 on the frame it first appeared

### Added

- Models. The trees, rocks, logs, coins, powerups, rails and chairlifts were
  placeholder cubes, cylinders and capsules, several of them on Unity's
  built-in default material, which URP draws as solid magenta. They are now
  low-poly models built in code (`Shredsquatch.Art`:
  `ModelBuilder`, `ArtLibrary`), several variants of each, shown by a
  `ModelArt` component on the prefab. Colliders, tags and layers are
  unchanged
- A sky (`SkyDome`, `SkyBackdrop`): a gradient from the fog colour at the
  horizon to a deeper colour overhead, a visible sun and moon with a halo,
  320 stars at night and three layers of far ridges with the summit behind
  the rider. Storm Mode closes it to the fog colour
- Ground cover (`GroundScatter`, `GroundDetail`): snow drifts, grass tufts,
  pebbles and twigs on every chunk, kept off the park lines, chute floors
  and drop landings, and drawn only near the camera
- The Sasquatch has a face, a crest and beard, a shoulder mane and claws
  (`SasquatchArt`), worn by its animated body and recoloured by its skin
- A total run score with its multipliers: the longest stretch without a
  crash (x1.1 per whole kilometre, up to x2), an average speed of 100 km/h
  or more on a run of at least a kilometre (x1.5), and ten coins doubling
  trick and grind points. Shown on the HUD and the results screen
- Selectable Sasquatch skins and board trails: the ones your best distance
  has unlocked are picked in Settings (`Cosmetics`, `SasquatchSkinManager`,
  `BoardTrail`)
- A complete game flow, built in code (`GameFlowUI`): a title screen with mode
  select, your records and the local top runs; a pause menu (resume, restart,
  settings, end run); a results screen with the run's numbers, new bests,
  leaderboard rank, unlocks and achievements; and settings for master, music
  and effects volume, look sensitivity and controller rumble. Keyboard,
  gamepad and mouse. The game now boots to the title screen instead of
  starting a run by itself
- A full HUD (`HUDController`, laid out in `HudLayout`): distance and best,
  trick score and coins, speed with a bar, the Sasquatch chase meter (green,
  yellow, red, then pulsing with a red tint at the screen edges), trick and
  combo popups, a grind balance meter, a jump charge meter, powerup timers,
  announcements (Sasquatch, new best, wipeout, time of day), achievement
  toasts, hazard warnings and how-to prompts for a rider's first three runs
- Sound. Every effect, loop and music track is synthesized at runtime by
  `Shredsquatch.Audio.Synth` and played by a rewritten `AudioManager`;
  `GameAudioDirector` wires it to gameplay: board, wind and snow loops that
  follow speed, edge and braking; jumps, landings, wipeouts; trick and combo
  stingers; grinds; coins that climb in pitch through a streak; powerups; the
  Sasquatch's roar, footfalls, breathing and snarls, heard from where it is,
  with a heartbeat inside 150 m; and a chase theme that takes over when it is
  within 300 m
- Day/night cycle (`SkyModel`, `EnvironmentController`): the sun, ambient
  light, sky and fog follow the distance from dawn through midday and dusk to
  night, with the documented visibility for each phase, a headlamp at night
  once unlocked, and snowfall
- Avalanche Mode (`AvalancheSim`, `AvalancheDirector`): waves of boulders roll
  down from behind with an alarm, a rumble and on-screen warnings, flatten
  trees, and wipe the rider out; near misses and hops over a boulder score
- Storm Mode (`WindModel`, `StormDirector`): 50 m visibility, heavy snow and
  announced gusts that push the rider sideways (less when tucked, more in the air)
- Achievements and the local leaderboard are live: their managers are created
  at boot, distance achievements unlock as the mark is passed, and the hidden
  one can be found
- `GameSettings` for player options, and `GameManager` events for a coin
  pickup and for passing the previous best distance mid-run
- Engine-free tests that also run without Unity (`dotnet test Tools/LogicTests`,
  and in CI): UI layouts at five aspect ratios, number formatting, the
  day/night curve and how its light meets the slope, both game modes' rules,
  progression and unlocks, the sound synthesis and the in-key pitch ladders
- P pauses as well as Esc (a browser keeps Esc for itself while the pointer
  is locked)

- Animations for every movement and trick, driven in code (the project has no
  rigged models or animation clips). `RiderAnimator` gives the first-person
  rider a body (legs, boots, arms, gloves; the torso and head only cast
  shadows so the view stays clear) and poses it from the gameplay state:
  soft-knee stance, edging into carves, tuck, braking skid, jump charge
  crouch, ollie pop, landing compression scaled by airtime, all four grabs
  (the hand reaches the right spot on a tweaked board and the view tips down
  to it), spin wind-up, flips (body and view rotate with the scored flip, then
  settle upright), boardslides with the board across the rail (up on top of
  it) or across a park box deck, the body wobbling with balance and sinking
  into a charged box ollie, a head-over-heels wipeout or a sideways slam for an
  edge catch, and getting back up. A landed 180 that turns into riding switch
  now swings the view round instead of snapping it
- `SasquatchAnimator` replaces the Sasquatch's capsule with a body and long
  arms and animates a loping bound matched to its real ground speed, a roar
  when it appears, swatting at its head while repelled, and a lunge when it
  catches the rider
- The HUD trick name pops in and fades out
- Edit Mode tests for the limb IK, rider poses, and Sasquatch gait
  (`ProceduralAnimationTests`)

- Terrain features (`TerrainFeatures`), pure world-space height terms so
  chunk seams stay exact. None of them appear within 320 m of the spawn:
  - Rolling "whoops" fields: 60 m swells across the fall line on about a
    third of the slope
  - Meandering halfpipe chutes, 4.5-6.5 m deep with walls of at most 34°,
    with `HalfpipeLip` zones on the upper walls
  - Cornice drops from 2 km: 5-7 m tables with a knuckle and a steep
    landing, which auto-launch as `CliffJump`
- Park lines down the fall line (`ParkFeatureBuilder`), with their landing
  zones cleared of trees, rocks, rails and terrain-placed coins (sized for a
  fully charged launch at 120 km/h; drop landings fan out at 45°). Lines
  mix small, medium
  and large snow kickers (with flared, rideable sides) and Fun, Flat and
  Down boxes. Tutorial lines start at about 0.2 km, beginning with a kicker
  and a fun box straight ahead
- Kickers and drops pop the rider at the lip without a button press
  (`RampZone`). Holding jump through the lip adds the charge, and a hop
  just before a kicker still pops at its lip. Releasing jump within 0.12 s
  of leaving the ground still jumps
- Boxes are ridden on top (`GrindSurface`): the heading locks to the box,
  the rider is kept centred, and the slide scores 400/450/500 pts/s plus a
  +300 clear bonus and the +200 ollie bonus. Box slides and rail grinds now
  show a HUD popup
- EditMode tests for the terrain features and the park builders
- Minimal in-game overlay for Game Over ("press R"), Paused, and the reset
  state error recovery returns to; the scene has no menu or game-over canvas

- Project now imports cleanly: added the 66 missing `.meta` files (scene,
  shaders, scripts, asmdefs, materials, WebGL plugin, folders) so GUID
  references no longer break on first import
- Added `EditorBuildSettings.asset` (GameScene was missing from the build
  list), `ProjectVersion.txt`, and renamed `Physics.asset` to Unity's
  expected `DynamicsManager.asset`
- Consolidated runtime code into a single `Shredsquatch` assembly; the
  previous per-feature asmdefs had circular type dependencies
  (Player<->Tricks, GameFeedback<->Player/Powerups, UI->Progression) and
  could not compile
- Repaired `guid: 0` references: Aurora/Trail materials now point at their
  shaders, PrefabRegistry.asset at its script, powerup/coin prefabs at
  their pickup scripts, and obstacle/rail/ramp/chairlift renderers at real
  materials (previously magenta)
- Populated PrefabRegistry.asset with the existing prefabs (player,
  sasquatch, terrain chunk, trees, rocks, ramps, rails, collectibles)
- Wired the game to actually boot: SceneInitializer, AutoSetup,
  PowerupSpawner, and AudioManager are now in GameScene; SceneInitializer
  adopts the scene-placed player instead of requiring a prefab spawn
- HUD text now renders: switched HUD to built-in UI Text (no TextMeshPro
  font assets exist in the project); AudioManager self-configures with
  generated placeholder audio; scene uses the procedural skybox
- Removed the orphaned `Prefabs/UI.meta` and the dead duplicate
  `Assets/InputSystem` input actions asset

### Changed

- The slope is planted far more thickly. Tree and rock counts were a
  fraction of what the zone names promise (about one tree per two hectares
  in the "dense forest"); they are now set per hectare
  (`TerrainGenerator.TreesPerHectare`, `RocksPerHectare`) and come out at
  about 3 trees per hectare on the tutorial slope, 10 in the forest and 5
  below 5 km, with up to 2 rocks per hectare. Trees stand in groves with
  glades between them, from noise read in world space so a grove runs across
  chunk edges. Obstacle layouts for a given seed have changed
- Terrain streaming builds one chunk a frame instead of two, now that a
  chunk plants a few dozen trees
- The sky is no longer one flat colour: the camera still clears to the fog
  colour, and the sky dome is drawn over it
- The Settings rows are tighter, to make room for the skin and trail rows
- UI is described as data (`UI/Layout`) and built at runtime by `UiFactory`;
  the scene's four HUD labels are no longer used
- Fog density and colour are driven by the time of day (the scene's fixed
  fog was much thinner than the documented visibility), and the sky is drawn
  in the fog colour
- The pause key is read by the menus while they exist; `PlayerController`
  and `GameStarter` keep their old behaviour only as a fallback for scenes
  without `GameFlowUI`
- One MonoBehaviour per file: `CoinSpinner` and `SasquatchSkinManager` moved
  out of files named after other classes

- The registry ramp prefabs no longer spawn
  (`TerrainGenerator._spawnLegacyRamps`, off by default): Ramp_Medium
  spawned as a blocking cube, Ramp_Large's bonus trigger was unreachable,
  and Ramp_Cliff was a Rock-tagged crash wall. Park kickers replace them
- Jumps leave the ground at full heading speed instead of the
  slope-projected speed
- The grind grab bonus pays once per grind instead of on every grab press
- The grind tutorial prompt now covers riding onto boxes

### Removed

- The unused `SasquatchSkin` ScriptableObject, replaced by `Cosmetics`
- `MainMenuController`, `PauseMenuController`, `GameOverScreen`,
  `TutorialController` and `AchievementNotification`: never in the scene,
  written against TextMeshPro fonts the project does not have, and replaced
  by `GameFlowUI`, `TutorialPrompts` and the HUD's toasts
- `AudioPlaceholderGenerator`, replaced by `Shredsquatch.Audio.Synth`

## [0.1.0-alpha] - 2025-01-02

### Added

#### Core Systems
- **GameManager** - Central game state machine with MainMenu, Playing, Paused, and GameOver states
- **Error Recovery System** - Safe execution wrappers and automatic recovery from runtime errors
- **Performance Monitor** - Runtime performance tracking and optimization
- **Constants System** - Centralized tunable values for all game parameters

#### Player Systems
- **PlayerController** - Main player orchestrator coordinating all player subsystems
- **SnowboardPhysics** - Gravity-driven descent with carving, momentum, and powder drag
- **JumpController** - Charge-jump mechanics with ramp height bonuses
- **CrashHandler** - Ragdoll physics with recovery and invincibility frames
- **FirstPersonCamera** - Dynamic FOV and immersive first-person view

#### Trick System
- **TrickController** - 14 base tricks (6 spins, 4 grabs, 4 flips)
- **Combo System** - Chain multipliers up to x3 with 1-second chain window
- **Repetition Penalty** - Diminishing returns for repeated tricks
- **RailGrindController** - 7 rail types with balance mechanics
- **Style Bonuses** - Spin+grab, flip+spin, and triple combinations

#### Terrain Generation
- **TerrainGenerator** - Infinite procedural terrain using Perlin noise
- **TerrainChunk** - 1024x1024m chunk streaming with 2km load distance
- **NoiseGenerator** - Layered noise for slopes, forests, jumps, and chutes
- **Distance-Based Variety** - Tutorial (0-2km), forests (2-5km), extreme (5km+)

#### Sasquatch AI
- **SasquatchAI** - NavMesh-based pathfinding with rubber-band chase mechanics
- **Dynamic Speed Adjustment** - Speeds up when far, slows when close
- **Spawn at 5km** - Dramatic entrance with roar and fog parting
- **Sasquatch Skins** - Classic Yeti and Abominable skins unlockable

#### Powerups & Collectibles
- **Golden Board** - x2 trick points for 10 seconds
- **Nitro Tuck** - +50 km/h instant boost for 5 seconds
- **Repellent Cloud** - Sasquatch slows 50% for 15 seconds
- **Coins** - 50 trick points each with magnetic pull during combos
- **PowerupSpawner** - Distance-based spawn rates

#### UI System
- **HUDController** - Distance, speed, trick combo, and proximity display
- **MainMenuController** - Game mode selection and settings
- **GameOverScreen** - Run stats, personal bests, and unlock notifications
- **TutorialController** - First-run tutorial guidance
- **Proximity Bar** - Color-coded Sasquatch distance (green/yellow/red)

#### Audio System
- **AudioManager** - Centralized audio playback and mixing
- **AudioPlaceholderGenerator** - Procedural audio for development
- **Positional SFX** - Carve squeals, wind, and Sasquatch roars

#### Visual Effects
- 9 Custom URP Shaders:
  - **SnowSparkle** - Dynamic sparkle based on sun angle
  - **SnowTracks** - Board trail displacement
  - **SasquatchFur** - Fur rendering with eye glow
  - **CoinGlow** - Animated collectible effects
  - **PowerupGlow** - Pulsing powerup visuals
  - **TrailFire** - Fire particle trail (15km unlock)
  - **TrailRainbow** - Rainbow cycling trail (20km unlock)
  - **TrailLightning** - Electric blue lightning trail (25km unlock)
  - **AuroraBorealis** - Northern lights for night mode

#### Game Modes
- **Standard Mode** - Endless run with Sasquatch chase
- **Avalanche Mode** - Rolling boulder hazards (15km unlock)
- **Storm Mode** - Blizzard conditions with 50m visibility (20km unlock)
- **Challenger Mode** - Alternate trick-survival gameplay (infrastructure ready)

#### Progression System
- **AchievementManager** - 16 Steam-ready achievements
- **LeaderboardManager** - Distance and trick score tracking
- **Unlock System** - Distance-based skin and trail unlocks
- **Save System** - JSON-based local progression

#### Editor Tools
- **ProjectSetupValidator** - Validates project configuration
- **SceneWiringUtility** - Automates prefab connections
- **ShaderSetupUtility** - Shader property configuration

### Technical Details

- **Engine**: Unity 2023.2
- **Render Pipeline**: Universal Render Pipeline (URP) 16.0.4
- **Input System**: Unity Input System 1.7.0
- **AI Navigation**: com.unity.ai.navigation 1.1.5
- **Code**: ~14,369 lines of C# across 10 assembly definitions
- **Target Platforms**: WebGL (primary), Windows, macOS, Linux

### Known Limitations

- Challenger Mode requires external asset approval for full activation
- macOS and Linux builds are planned but not yet tested
- Some audio assets are placeholder-generated

---

*Shred far. Squatch hard.*
