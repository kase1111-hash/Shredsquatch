# Shredsquatch

A 3D first-person snowboarding infinite runner game built in Unity - a spiritual successor to SkiFree with modern 3D graphics.

## Quick Reference

- **Engine**: Unity 2023.2 LTS with URP
- **Language**: C# 9+
- **Primary Platform**: WebGL/HTML5
- **Version**: 0.1.0-alpha

## Project Structure

```
Assets/
├── Scripts/           # C# source code
│   ├── Core/          # GameManager, state, settings, constants, error handling
│   ├── Player/        # PlayerController, physics, input, camera, rider body and outfits, CrevasseWatcher
│   │   └── Logic/     # Engine-free ice grip, crevasse warning and fall to black, chase-view slope
│   ├── Tricks/        # TrickController, RailGrindController
│   ├── Terrain/       # TerrainGenerator (+ .Props, .Runs, .Glacier, .Surface partials), procedural generation
│   │   └── Logic/     # Engine-free ski runs, cliffs, glacier layout and mesh, neighbours' prop squares,
│   │                  # the height of the snow as the chunks draw it
│   ├── Sasquatch/     # SasquatchAI, chase mechanics
│   ├── Powerups/      # Collectibles, power-ups, spawning
│   ├── Modes/         # Avalanche and Storm: engine-free cores + directors
│   ├── Toys/          # Toy-box contracts: IShotTarget, IMovingTarget, ShotInfo, ToyEvents
│   ├── Throwing/      # ProjectileThrower: snowballs and toy pellets
│   │   └── Logic/     # Engine-free ballistics, fire timing, stun window, ThrowTuning
│   ├── Props/         # PropDirector, PropFactory, snowmen, signs, balloons, Christmas trees
│   │   └── Logic/     # Engine-free prop layout and knock-about motion
│   ├── Npc/           # NpcDirector, NpcRider: the other skiers and boarders
│   │   └── Logic/     # Engine-free archetypes, lines, spawn rules, steering, pose
│   ├── Tracks/        # SnowTrackSystem (every mark in the snow), BoardTracks (the rider's line)
│   │   └── Logic/     # Engine-free pen, mark shapes, palette, fade, segment ring, footfalls
│   ├── Wildlife/      # WildlifeDirector and its species (birds, elk, foxes, the bear), CritterBody
│   │   └── Logic/     # Engine-free animal rules and schedules, rigs and poses, the bear chase
│   ├── UI/            # HUDController, GameFlowUI (menus), UiFactory, WorldLabels
│   │   ├── Layout/    # Engine-free screen layouts and their solver
│   │   └── Logic/     # Engine-free world-label rules; toy hints, settings and results wording;
│   │                  # the bear meter and the animals' wording
│   ├── Audio/         # AudioManager, GameAudioDirector (+ .Wildlife partial), ToyAudio
│   │   ├── Logic/     # Engine-free toy cues, rider and NPC voices, RiderMood, the animals' calls
│   │   └── Synth/     # Engine-free synthesis of every sound
│   ├── Progression/   # Achievements, leaderboards, saves
│   │   └── Logic/     # Engine-free achievement ids and the animals' achievements
│   ├── Configuration/ # PrefabRegistry, configs
│   ├── Art/           # Engine-free low-poly models (ModelBuilder, ArtLibrary, SasquatchArt, GroundScatter,
│   │                  # RiderGearArt, PropArt, NpcArt, ProjectileArt, RunLiningArt, CliffArt, CrevasseArt,
│   │                  # WildlifeArt, BirdArt)
│   ├── Procedural/    # ArtMeshFactory, ModelArt, GroundDetail, ProceduralAssetFactory, mesh generation
│   ├── Rendering/     # EnvironmentController, SkyModel, SkyDome, SkyBackdrop, ShaderManager
│   └── Editor/        # Editor tools, validators
├── Shaders/           # 9 custom URP shaders and their ShredsquatchCommon.hlsl
├── Prefabs/           # Game object prefabs
├── Materials/         # Material assets
├── Scenes/            # GameScene.unity (main scene)
├── Input/             # ShredsquatchControls.inputactions (not assigned; see Input)
└── Tests/             # PlayMode and EditMode tests
    └── Editor/Logic/  # Engine-free tests, compiled by Tools/LogicTests without listing them
Tools/
└── LogicTests/        # .NET project that runs the engine-free EditMode tests without Unity
```

## Building & Testing

### Running in Editor
1. Open Unity 2023.2 LTS
2. Open `Assets/Scenes/GameScene.unity`
3. Press Play

### Building
- **WebGL**: Shredsquatch → Build for Web, or from a shell
  `Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod Shredsquatch.Editor.WebBuild.BuildFromCommandLine`
  (`-buildPath`, `-development`). `WebBuild` sets the web player settings itself; serve
  `Builds/WebGL` with any static server (README: Play in a browser)
- **Standalone**: Build Settings → PC, Mac & Linux Standalone → Build

### Running Tests
- Open Window → Testing → Test Runner
- Select the Play Mode or Edit Mode tab
- Run all tests

Or from a shell (`Unity` is the Editor binary; both suites pass in 2023.2.20f1):
```bash
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults editmode.xml
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults playmode.xml
```
On a machine with no GPU, run under Xvfb with Mesa's software renderer
(`LIBGL_ALWAYS_SOFTWARE=1`) and add `-force-glcore`; do not use `-nographics` for
anything that renders.

### Things Unity Is Strict About
- `Assets/csc.rsp` holds compiler options only. Unity hands every word in it to the
  compiler, so a comment there becomes a list of missing source files and nothing builds.
- Keep shader `[Header(...)]` text to plain words: a hyphen in it is a parse error.
- A URP shadow pass that includes `Shadows.hlsl` needs `CommonMaterial.hlsl` before it.
- Let Unity write `ProjectSettings/TagManager.asset`. Hand-written, it can load with no
  custom layers, and then `LayerMask.NameToLayer("Ground")` is -1 everywhere.
- Every file and folder under `Assets/` needs its `.meta` committed with it, a new `Logic/`
  folder included; CI lists any that are missing.
- Every URP asset needs `m_Textures` (blue noise and Bayer matrix). URP reads them every
  frame; the Editor fills in missing ones but a build does not. The Editor plays on High,
  while the web defaults to Medium and Android and iOS to Low, so check all three.
- A build re-saves the URP assets and `ProjectSettings.asset` in Unity's full format and
  writes Burst JSON files. Keep only the change you meant to make.
- On the web, Chrome, Edge and Firefox keep for themselves the Esc that frees a locked pointer
  or leaves fullscreen, and `Cursor.lockState` stays Locked afterwards (so that a click locks it
  again). `GameFlowUI` asks the browser instead (`IsPointerLocked` and `IsFullscreen` in
  `Assets/Plugins/WebGL/WebGLBridge.jslib`) and pauses a run when the lock or fullscreen goes or
  the page loses focus. A page that shows the game in a frame can take an unhandled Esc as the
  player leaving and move the focus away, so `GameFlowUI` marks Esc presses as handled while Esc
  does something in the game (`KeepEscapeKey`, same file). While it does, that listener also
  stops a held Esc's repeats for every later listener: Chrome and Edge keep only the first Esc
  that frees the pointer or leaves fullscreen, so the first repeat would resume the run it had
  just paused.

### Running Tests Without Unity
```bash
dotnet test Tools/LogicTests
```
Runs the Edit Mode tests that use no Unity types (marked "engine-free" below) on plain
.NET; CI does the same. `Tools/LogicTests/LogicTests.csproj` compiles every `Logic/` folder
under `Assets/Scripts`, all of `Art/`, `Audio/Synth/` and `UI/Layout/`, and every test in
`Assets/Tests/Editor/Logic/`; an engine-free class or test file anywhere else has to be
added to it by hand.

Key test files:
- `UiLayoutTests.cs` (Edit Mode, engine-free) - HUD, menu and world-label layouts: on-canvas, no overlap, ids the controllers use
- `UiTextTests.cs` (Edit Mode, engine-free) - How numbers are written on screen: rounding, region-independence
- `SkyModelTests.cs` (Edit Mode, engine-free) - Day/night curve: phase visibility, continuity, fog density, the sun actually lighting the slope without clipping it
- `SkyDomeTests.cs` (Edit Mode, engine-free) - The sky: fog colour at the horizon, the disc where the light comes from, stars only at night, ridges standing clear of the haze, a storm closing it all
- `ArtLibraryTests.cs` (Edit Mode, engine-free) - Every model and variant: sound triangles facing outward, sizes that match the prefab's collider, grind lines kept, pickups inside their triggers, the pinned `ArtKind` order
- `GroundScatterTests.cs` (Edit Mode, engine-free) - Ground cover: the same chunk is the same every time, everything sits on the snow, reserved ground is left bare, triangle budget per chunk
- `GameModeSimTests.cs` (Edit Mode, engine-free) - Avalanche boulders and Storm gusts: fairness, warnings, determinism
- `ProgressTests.cs` (Edit Mode, engine-free) - Bests, totals and unlocks recorded for a run
- `RunScoreTests.cs` (Edit Mode, engine-free) - Total run score and its multipliers: no-crash streak, average speed, ten coins
- `CosmeticsTests.cs` (Edit Mode, engine-free) - Sasquatch skins, board trails, rider outfits and toy colours: unlock distances, stepping through the unlocked ones, fallback for a locked or unknown choice
- `AudioSynthTests.cs` (Edit Mode, engine-free) - Every synthesized sound: level, length, clean ends, seamless loops
- `PitchLadderTests.cs` (Edit Mode, engine-free) - Coin and combo pitch steps stay in key, and match the notes the synth plays
- `TerrainStreamingTests.cs` - Chunk loading/unloading, and the mountain being rebuilt for a new run
- `ErrorRecoveryTests.cs` - Safe execution and recovery
- `MenuReturnTests.cs` - Going back to the title resets the rider to the start line without starting or re-recording a run
- `CosmeticsApplyTests.cs` - The skin and trail picked in Settings reach the Sasquatch and the board; a locked choice shows as the default
- `ThrowProjectileTests.cs` - A snowball thrown at a target in the physics scene reaches it, calls `OnShot` once and is reported once as a hit; a target moved by its transform is met where it is
- `ShotPaidTests.cs` - A landed shot reports whether the target it hit paid, whatever else paid in the same frame
- `ChaseViewTests.cs` - The chase boom pulls in before a solid trunk on Default but not for a trigger or the rider; the head and torso hide exactly while the camera is at the head, through each glide
- `HudHazardTests.cs` - A crevasse warning keeps its side of the HUD against a gust called after it, takes the side from a gust, and gives it up once it lapses
- `RiderPreviewLightingTests.cs` - At night the settings turntable is lit by its own stage, and around its draw the world's lighting is exactly as it was
- `SasquatchBreathTests.cs` - The Sasquatch's breathing fades out once the rider drops into a crevasse
- `SasquatchChaseTests.cs` - Chase AI behavior
- `PlayerTrickScoringTests.cs` - Trick and combo system
- `SnowTrackTests.cs` - On a mountain built in code, the board's groove lies on the snow (no more than 3 cm above its collider) in one draw, breaks in the air and on a teleport and keeps what it laid; a crash leaves a sitzmark; a run start or the title clears every mark
- `BearChaseTests.cs` - A startled bear runs down the slope and the HUD's status follows it; a throw trips it once (a hit, no points); riding into it tags it once, for 2000
- `UiBearHudTests.cs` - "BEAR!" and "BEAR TAGGED!" come from the news, "GOT AWAY" shows on the meter before it goes, a new run starts with no meter, a bear's line never covers the Sasquatch's, nothing shows while paused
- `TerrainFeaturesTests.cs` (Edit Mode, engine-free) - Terrain feature math: spawn area, determinism, slopes, drop/chute footprints stay inside their cell/lane
- `ParkFeatureBuilderTests.cs` (Edit Mode) - Kicker/box builders, grind surface math, reservations
- `ToyEventsTests.cs` (Edit Mode) - Every listener hears a landed shot even when one before it throws, one that unsubscribed hears no more, and raising `ShotLandedAt` and `Shouted` makes no garbage
- `CritterCamouflageTests.cs` (Edit Mode) - A bear built in code takes on the snow in every part but its dark eyes, nose and claws (half-way, then swapped to the snow's material), and its renderer keeps no property block at rest or fully hidden
- `Logic/` (Edit Mode, engine-free) - The toy-box rules, by area: outfits (`RiderGearTests`, `VoiceOutfitTests`), throwing and target points (`Throw*Tests`, `TargetScoringTests`), props and the neighbouring chunks' prop squares (`Prop*Tests`, `NeighbourPropSquaresTests`), NPC riders (`Npc*Tests`), runs, cliffs and the glacier (`Run*Tests`, `Cliff*Tests`, `Glacier*Tests`, `Crevasse*Tests`), the chase view's slope (`ChaseSlopeTests`), voices (`Voice*Tests`), toy sounds (`AudioToyCueTests`), world labels, toy sprites and wording (`UiLabel*Tests`, `UiToy*Tests`), the marks in the snow, the snow as drawn and every segment's clearance over the rollers (`Track*Tests`, `TrackChordTests`, `FootfallTests`, `TerrainSurfaceTests`), the animals' bodies, rules and schedules (`Critter*Tests`, `WildlifeArtTests`, `WildlifeRulesTests`, `Bird*Tests`, `Elk*Tests`, `Fox*Tests`, `Bear*Tests`), their sounds (`AudioWildlifeTests`), the bear meter and the animals' wording (`UiBearMeterTests`, `UiWildlifeWordingTests`) and their achievements (`AchievementWildlifeTests`)

### Validation
- Run `Tools → Shredsquatch → Project Setup Validator` in Unity

## Coding Conventions

### Naming (enforced by .editorconfig)
- Private fields: `_camelCase` (underscore prefix)
- Public members/properties: `PascalCase`
- Constants: `PascalCase`
- Interfaces: `IPascalCase`
- Local variables/parameters: `camelCase`

### Style
- 4 spaces indentation (no tabs)
- LF line endings
- Allman brace style (opening brace on new line)
- No unsafe code

## Architecture

### Assembly Definitions
The codebase uses a small set of assemblies:
- `Shredsquatch` - All runtime code (namespaces still separate the modules:
  Core, Player, Tricks, Terrain, Sasquatch, Powerups, Modes, UI, Audio,
  Configuration, Procedural, Progression, Rendering, Art, Toys, Throwing, Props, Npc,
  Tracks, Wildlife; a `Logic/` folder shares its parent's namespace)
- `Shredsquatch.Editor` - Editor-only tools, depends on Shredsquatch
- `Shredsquatch.Tests.PlayMode` / `Shredsquatch.Tests.Editor` - Tests

Runtime code is deliberately one assembly because the gameplay systems are
mutually dependent (GameFeedback <-> Player/Tricks/Powerups, Player <->
Tricks), which per-feature assemblies cannot express.

### Key Systems
| Class | Purpose |
|-------|---------|
| `GameManager` | Central state machine, run statistics, run recording |
| `SceneInitializer` | Wires the scene and creates the code-built systems (audio, HUD, menus, progression, environment, modes, world labels, NPC riders, props, the animals' `WildlifeDirector` "Wildlife", the `SnowTrackSystem` "SnowTracks", rider preview); adds `ProjectileThrower` and `CrevasseWatcher` to the player; gives the wildlife director and the snow tracks the player and the terrain (`SetPlayer`, `SetTerrain`), and the wildlife director the Sasquatch once it spawns (`SetSasquatch`) |
| `PlayerController` | Orchestrates physics, input, jumping, crashing |
| `SnowboardPhysics` | Gravity-driven descent, carving, momentum |
| `TrickController` | Trick execution, combo tracking |
| `RiderAnimator` | Builds the rider's body, dresses it in the chosen outfit (again on `GameSettings.Changed`) and poses it every frame, aiming and throwing included (owns the board's pose); while the camera is in or right by the head (`FirstPersonCamera.CameraAtHead`), the head and torso only cast shadows |
| `RiderPoseSolver` | Pure pose math for every movement and trick (`RiderPose.cs`) |
| `RiderBody` / `RiderOutfit` | Plain classes: the rider's primitive body with a socket for each piece of gear / dresses it in a `RiderGearArt` outfit; shared by `RiderAnimator` and `RiderPreview` |
| `RiderGearArt` | Engine-free outfits, one per `RiderLook` (the same names and order as `RiderSkinType`): body colours and gear models |
| `RiderPreview` | The settings page's turntable of the chosen outfit, rendered to a texture only while the page shows it; its stage is lit by its own lamps alone at any hour, with a key light that every quality level draws |
| `FirstPersonCamera` | The rider's view: from their eyes, or the chase view behind them (the view key; kept in `GameSettings.ThirdPerson`); aiming narrows it, and in the chase view moves it over the right shoulder. The chase view leans with the slope of the line ridden (`ChaseSlope`), and its boom keeps out of the snow, trees, rocks and ramps |
| `ProjectileThrower` / `ThrowTuning` | The rider's throwing arm (snowballs, or pellets in the toy soldier's colour that keep firing while held): aim (leading the Sasquatch, an NPC rider or a running animal when the view is on one, over the snow ahead: `Ballistics.LeadOverSnow`, which over a brow keeps the throw its own radius and `SnowClearanceMargin` above the snow), crosshair, a fixed pool of throws swept with sphere casts / its numbers |
| `IShotTarget` / `IMovingTarget` / `ShotInfo` / `ToyEvents` | The toy-box contracts in `Toys/`: what a thing that reacts to hits implements, what a moving one adds so the aim leads it (its `Velocity`, how it goes on from where it is, and `GoesLikeABoard` for one the slope slows as it slows a board: the running bear), what a hit carries, and the static `Shouted` and `ShotLandedAt` events |
| `SasquatchAI` | NavMesh pathfinding, rubber-band chase; a throw's hit stuns it for 1 s ("DAZED!", 500), then hits do nothing for 3 s (`Stun`, `StunWindow`, `Constants.Targets`) |
| `SasquatchAnimator` / `SasquatchGait` | Sasquatch body, run cycle, roar, lunge; a print in the snow at each footfall (`SasquatchGait.Phase`) |
| `SasquatchArt` | Engine-free models the Sasquatch's body wears: head and face, mane, claws |
| `ModelBuilder` / `ArtLibrary` | Engine-free low-poly model building / the models for every prefab kind |
| `ArtMeshFactory` / `ModelArt` | Turn a model into shared meshes and materials / swap a prefab's placeholder shapes for its model |
| `GroundScatter` / `GroundDetail` | Where drifts, grass, pebbles and twigs go in a chunk / the objects that show them near the camera |
| `Cosmetics` | Engine-free table of Sasquatch skins, board trails, rider outfits and toy colours: names, colours, unlock distances (outfits and toy colours are free), stepping through the unlocked ones |
| `SasquatchSkinManager` | Recolours the Sasquatch's fur and eyes to the skin chosen in Settings |
| `BoardTrail` | The chosen trail: a glowing ribbon behind the board while it is on the snow (added to the rider by `SceneInitializer`); the groove the board cuts in the snow is `BoardTracks` |
| `TerrainGenerator` | Infinite procedural terrain with chunk streaming |
| `TerrainFeatures` | Pure world-space terrain shape terms (rollers, chutes, drops, cliffs: 10 m from 2 km, 13 m from about 5 km) |
| `ParkFeatureBuilder` | Runtime kickers, boxes and ramp zones |
| `RunLayout` / `TerrainGenerator.Runs` | Ski runs as pure functions of world position: 32 m groomed runs (open, fenced or lit) and 10 m tree runs, in 384 m segments / the tree-run edge trees (planted after their chunk is built, by `PlantEdgeTrees`), the run lining and the cliffs' rock (solid above the lip, tagged `Rock`) |
| `GlacierLayout` / `GlacierMesh` / `CrevasseWatcher` | The glacier from 9000 m: ice fields, and crevasses on a 4 m grid / which cells of a chunk's mesh are snow, ice or a hole / the crevasse warning (it holds its side of the HUD over a gust's or a boulder's), then the fall that ends the run: the view darkens, keeps some light for the squash and goes black (`CrevasseDark`; `RunEndReason.Crevasse`; the results say "SQUASHED!", from `RunEndText`) |
| `PropDirector` / `PropLayout` | Wakes props near the rider, hides them far off and flies their hit bits / where snowmen, signs, balloons and Christmas trees stand (pure function of seed and position) |
| `PropBehaviour` / `PropFactory` | What every prop shares (an `IShotTarget` that pays once, only during a run) / builds a prop's model, colliders and behaviour from its `PropPlan` |
| `SnowmanProp` / `SignProp` / `BalloonProp` / `ChristmasTreeProp` | The props and their points (`Constants.Targets`), added to the trick score: a snowman topples ("TIMBER!", 250), a warning sign clangs ("CLANG!", 150), a trail or info sign knocks ("BONK!", 200) and a balloon pops ("POP!", 100) when shot or ridden into; a shot puts a Christmas tree's lights out ("LIGHTS OUT!", 300) |
| `NpcDirector` / `NpcSpawnRules` | Up to 4 pooled NPC skiers and boarders, all moved from the director's `Update`; their bodies are built ahead, one a frame, while no rider is due (`NpcSpawnRules.CanWarmUp`) / where, when and how fast they join and leave |
| `NpcRider` / `NpcArchetypes` | One NPC rider: carves (leaving two ski lines or a board's groove in the snow), steers round trees, rocks and park pieces, flees the Sasquatch, cheers tricks, shouts lines, and swerves and yells when hit, with a hit sound and a puff of snow or plastic (an `IShotTarget` worth no points) / the seven characters (Neon Hot-Dogger, Powder Bro, Ski Instructor, Lodge Snob, Team Rival, Old-Timer, Ski Bunny) |
| `SnowTrackSystem` / `BoardTracks` | Every mark in the snow (boards, skis, the Sasquatch's feet, the animals' prints, slides and beds) in one world-space mesh drawn in one call: a ring of 4096 segments that fade through a palette texture, cleared on both run events (see Leaving a Mark in the Snow) / the rider's line: a groove, a carve with a berm on the outside of a hard turn, a skid when braking, a scratch where the snow is drawn as glacier ice, a smear after an edge catch and a sitzmark where a crash stopped the rider; it breaks in the air, on boxes, rails and kickers and on a teleport, and is added to the player by `SnowTrackSystem.SetPlayer` |
| `WildlifeDirector` / `WildlifeSpecies` | The animals: one species each for the birds, the elk, the foxes and the bear (`Birds`, `Elk`, `Foxes`, `Bears`), run from the director's `Update` and sharing its view of the rider, the Sasquatch, the ground, the camera, the fog and the seed; with `Spawning` off only scripted spawns appear (see Adding an Animal) / the base class each kind derives from |
| `CritterBody` / `CritterPose` | One elk's, bear's or fox's body: one skinned renderer over the shared 21-bone rig (`CritterRig`, models from `WildlifeArt`), a trigger capsule on `Default`, the feet that came down (for prints), its coat taking on the snow (`SetCamouflage`: a fox hiding, the bear fading away; every surface but `WildlifeArt.DarkPart` goes, `CritterSkin.SnowSurfaces`, and blocks are set only part-way through a blend), and the `Velocity` throws lead it by (`IMovingTarget`: how it goes on from where it is, with `GoesLikeABoard` set while the bear runs or stumbles) / the engine-free gaits and poses |
| `BirdSpecies` / `BirdFlock` | Flocks of 5-8 in the trees ahead of the rider (a pool of 4; each tree rolls once, with a chance of 0.25 before 2000 m, 0.12 to 5000 m and 0.10 beyond): they burst out when the rider comes within 26 m (`BirdRules.FlushRange`) or will pass within 18 m in the next second, when a throw lands within 10 m of the tree, or when the Sasquatch comes within 40 m / one flock: one skinned mesh, three bones a bird, no collider |
| `ElkSpecies` / `ElkHerd` | Herds of 3-5, a bull and his cows, on open snow off the groomed runs (the first 700-1100 m down, then one every 900-1600 m; `ElkSchedule`, its rolls keyed by the scheduled z so a seed gives the same herds at any speed or frame rate; a spot the fog would show moves out to 20 m past the fog line, `ElkSchedule.PastFog`), at most 2 out: they watch the rider from 110 m (`ElkRules.WatchRange`) and scatter at 32 m (`ScatterRange`), at a hit or a throw landing within 10 m, or with the Sasquatch within 70 m, each elk sent within 85° of straight away (`AwayLimit`) and 110° of straight downhill (`UphillLimit`) / one herd, the `IShotTarget` for all its elk |
| `FoxSpecies` / `SnowFox` | Snow foxes (the first 1200-1800 m down, then one every 700-1300 m), at most 2 out, one in five with a partner: at 55 m (`FoxRules.AlertRange`) a fox stops and stares, then lies down and blends into the snow; it bolts at 6.5 m (`BoltRange`), at a hit or a throw landing within 4 m, or with the Sasquatch within 12 m; it counts as found (`FoxBrain.WasHidden`, for Sharp Eyes) only if it had blended in and the rider or a throw flushed it / one fox, an `IShotTarget` |
| `BearSpecies` / `BearActor` / `BearChase` | The bear the rider chases, in Standard runs only (`BearSchedule`: the first between 1500 and 2500 m, then every 2500-4000 m, at most 3 a run and none past 7400 m): it waits ahead and rears up when the rider comes within 85 m (`StartleGap`) or has had it in view for 3 s (`SeenSeconds`) inside the escape gap (140-200 m, where the fog hides it), then after 0.5 s runs at 0.80, 0.90 or 0.96 of the rider's tuck top speed (120 km/h) as the gap closes past 120 m and 30 m, going over the slope the way the board does (`BearPath.OnSnow`: the slope slows it as it slows the rider, so it stays slower than a flawless tuck on any slope and at any angle) and weaving less as the rider closes (`BearPath.WeaveShare`: no weave within 30 m, so a led throw lands unless it changes course or pace on the way, round a tree, onto a run, off a lip or speeding up as the rider closes within 30 m, or drops too far past a brow). While it runs or stumbles its body goes like a board (`IMovingTarget.GoesLikeABoard`) and gives the velocity it goes on with from where it is (its heading laid onto the slope under it now, not its last step over the slope it left), so throws lead it as `BearPath.OnSnow` moves it; tagged or leaving, it keeps its pace across the ground. On its belly above 83 km/h by its chase speed, so on any slope. A throw trips it (half its speed gone at once, slowing for 0.6 s; never in its first 2 s of running), then hits do nothing for 4 s; riding within 3.5 m of it (`TagRadius`) tags it once a chase ("TAGGED!", 2000, `ScoreTargetKind.Bear`). The HUD reads the chase from `WildlifeDirector.Bear` / the bear on the slope, an `IShotTarget` / the engine-free speed bands, stumble, tag and endings |
| `WildlifeEvents` | The static event that tells the rest of the game what the animals did (`WildlifeNews`, one `WildlifeMoment` each). The animals' calls and the chased bear's breathing (`WildlifeSounds`, `BearPanting`, played from `GameAudioDirector.Wildlife.cs`), the HUD's bear meter and announcements, the bear hint, the achievements, the gamepad rumble and the results page (bears tagged) listen; a listener that throws is logged as a warning and the others still hear |
| `RailGrindController` | Rail and park-box grinding with balance mechanics |
| `ErrorRecoveryManager` | Safe execution wrappers |
| `HUDController` | The in-run HUD, built at runtime from `HudLayout`, with the bear meter (`BearMeter`) under the Sasquatch's chase meter. Each announcement records who it is for (`AnnounceSource`), so an animal's line never covers the Sasquatch's (`AnnounceRules`) |
| `GameFlowUI` | Title, pause, results and settings pages; owns the pause key |
| `UiFactory` / `UiLayoutSolver` | Build uGUI from layout data / solve the same data without Unity |
| `WorldLabels` | Points popups over hit targets and speech bubbles over riders who shout; pooled, shown only while riding |
| `AudioManager` | Synthesizes clips over several frames, one-shots, loop mix, music crossfade |
| `GameAudioDirector` | Turns gameplay events into sound and picks the music |
| `SoundSynth` / `MusicRenderer` | Engine-free synthesis of every effect, loop and music track |
| `ToyAudio` / `ToyCue` / `ToySounds` | Plays the toy-box sounds by what happened (`Play`, `PlayAt`, `Shout`; does nothing without an `AudioManager`) / the cues / each cue's clip, level, pitch spread and reach |
| `RiderVoices` / `RiderMood` / `NpcVoices` | Each outfit's voice (clips and pitch; the toy colour tunes the soldier's) / when the rider speaks (gasp, yelp, cheer, oof, phew, the crevasse scream), one line at a time by priority, fed by `GameAudioDirector` / the NPC babble: 8 voices, then the numbers wrap |
| `EnvironmentController` / `SkyModel` | Day/night light, fog, headlamp and snowfall / the curves behind them |
| `SkyDome` / `SkyBackdrop` | The sky's shapes and colours (gradient, sun and moon, stars, ridges) / the camera-following meshes that draw them |
| `AvalancheDirector` / `AvalancheSim` | Avalanche Mode's boulders / their rules |
| `StormDirector` / `WindModel` | Storm Mode's gusts / their rules |
| `ShaderManager` | Runtime shader property management (not in the scene yet) |

### Design Patterns
- **Singleton**: GameManager, ErrorRecoveryManager, AudioManager
- **Observer**: Events (OnStateChanged, OnDistanceChanged, OnGameOver, OnTargetScored; the
  static `ToyEvents` for shouts and landed throws, and `WildlifeEvents` for what the animals
  do). Anything that resets the world for a new run on `OnRunStarted` should do the same on
  `OnReturnedToMenu`, so the title screen shows the top of the mountain (`ProjectileThrower`,
  `NpcDirector`, `PropDirector`, `WildlifeDirector` (every species' `ResetRun`),
  `SnowTrackSystem` (`ClearAll`), `CrevasseWatcher` and `WorldLabels` all do)
- **Static reset**: new code clears its static `Instance`, caches and events in a
  `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` method:
  with domain reload off in the editor, statics outlive the objects they point at. The older
  singletons (`GameManager`, `AudioManager`, `HUDController` and others) do not do this yet.
  A component that subscribes to a static event (`ToyEvents`, `WildlifeEvents`,
  `GameSettings.Changed`) unsubscribes in `OnDestroy`, or in `OnDisable` when it subscribed
  in `OnEnable` (the pooled bird flocks, elk herds and foxes do with `ToyEvents.ShotLandedAt`,
  so they hear landed throws only while they are out)
- **State Machine**: GameState enum (MainMenu, Playing, Paused, GameOver)
- **Object Pooling**: For powerups and obstacles, throws and their splats, NPC riders, prop
  bits, world labels and the animals (bird flocks, elk herds, foxes, the bear)
- **Component**: MonoBehaviour-based composition

### Engine-Free Cores
Rules that do not need the engine live in classes with no `using UnityEngine`
(`TerrainFeatures`, `UI/Layout`, `SkyModel`, `SkyDome`, `Art/`, `AvalancheSim`, `WindModel`,
`Audio/Synth`, `GameState.cs`, `Cosmetics.cs`, every `Logic/` folder), with a thin
MonoBehaviour applying them. That is what makes them testable outside Unity; keep it that
way when extending them.

The toy-box rules (throwing, props, NPC riders, voices, runs, cliffs and the glacier), the
marks in the snow, the animals and their achievements sit in a `Logic/` folder beside the
code that applies them, in the same namespace; the outfits are in `Cosmetics.cs` and
`Art/RiderGearArt.cs`:
- `Terrain/Logic` - `RunLayout`, the cliffs (`TerrainFeatures.Cliffs.cs`), `GlacierLayout`, `GlacierMesh`, `NeighbourPropSquares`, `TerrainSurface` (the height of the snow as the chunks draw it)
- `Props/Logic` - `PropLayout`, `PropMotion`
- `Npc/Logic` - `NpcArchetypes`, `NpcLines`, `NpcLineGate`, `NpcSpawnRules`, `NpcSteering`, `NpcPose`, `NpcRig`
- `Throwing/Logic` - `Ballistics` (with its own `Float3`), `ThrowTrigger`, `StunWindow`, `ThrowTuning`
- `Audio/Logic` - `ToyCue`, `ToySounds`, `RiderVoices`, `NpcVoices`, `RiderMood`, `WildlifeSounds` (the animals' calls), `BearPanting` (the chased bear's breathing)
- `Player/Logic` - `IceGrip`, `CrevasseAhead`, `CrevasseDark`, `ChaseSlope`
- `UI/Logic` - world-label placement, motion, slots and style; toy sprites; hint, settings and results wording; the bear meter (`BearMeter`), which announcement may replace another (`AnnounceRules`) and the animals' words (`WildlifeText`)
- `Tracks/Logic` - `TrackPen` (where a moving mark lays its segments), `TrackProfile` (each mark's cross-section, width, strength and life, as a `TrackLook`), `TrackPalette`, `TrackFade`, `TrackRing`, `TrackKind`, `Footfall`
- `Wildlife/Logic` - `WildlifeRules` (where animals may be, and their salts), `WildlifeMoment`, `BearStatus`; the bodies (`CritterKind`, `CritterSize`, `CritterMotion`, `CritterRig`, `CritterPose`, `CritterSkin`); the birds (`BirdRules`, `BirdPerch`, `BirdCrowns`, `BirdFlight`, `BirdRig`, `BirdTreeRing`, `BirdState`); the elk (`ElkRules`, `ElkMind`, `ElkSchedule`, `ElkState`); the foxes (`FoxRules`, `FoxBrain`, `FoxSchedule`, `FoxState`); the bear (`BearChase`, `BearSchedule`, `BearPath`, `BearState`)
- `Progression/Logic` - `AchievementId` (saved by number: new ones go at the end), `WildlifeAchievements` (with `IAchievementKeeper`)

`Tools/LogicTests` compiles every file in a `Logic/` folder without listing it, so nothing
there may use the engine.

### Deterministic Placement
A chunk must come out the same however often it is rebuilt, and neighbouring chunks must agree:
- Place things from `TerrainFeatures.Hash` / `U01(seed, a, b, salt)` of the seed and a world
  cell, with salts of their own, named as constants. Taken: chute lanes 21-24, drops 31-33,
  cliffs 41-49, runs 51-59, glacier 61-69, props 71-79, NPC riders 81-89, wildlife 101-119
  (`WildlifeRules`: elk 101-105, foxes 106-110, birds 111-113, the bear 114-117, with 118 and
  119 spare; `WildlifeRulesTests` keeps them unique and inside the block), and 0xB0 and
  0x5A17-0x5A1C
- Never draw from `_seededRandom` in new code: the trees, rocks, ramps, coins and rails share
  that one stream, so one more draw moves everything drawn after it
- A thing belongs to the chunk (or cell) its position is in, so neighbours never both build it
- `SpawnObstacles` places park features, then props (`SpawnChunkProps`), then trees, rocks,
  ramps, coins and rails, and `SpawnRunFeatures` last; ground detail, run lining and glacier
  detail follow while the chunk's reservations are still in place. `SpawnRunFeatures` settles
  where the tree-run edge trees stand, and `PlantEdgeTrees` plants them later: 16 in each frame
  that builds no chunk, or all at once in `GenerateInitialChunks`
- Props reserve their ground: each adds a chunk-local `ParkReservation` square of side
  2 × `PropLayout.ReserveRadius` to `_reservations`, so the trees, rocks, coins and rails keep
  off it; props in turn keep off the park features' reservations (`PropBlocked`)
- Each rail reserves its ground too (`ReserveRail`), and no edge tree stands within 3 m of a
  coin (`ReserveCoin`). Coins and rails come from `_seededRandom`, so what keeps off them can
  differ where a rebuilt chunk's coins and rails do. The edge trees and the run lining reach
  over the chunk's edges, so they also keep off the neighbouring chunks' prop squares
  (`NeighbourPropSquares`)

### Code-Built Systems
The HUD, the menus, audio, the environment, the game modes, the world labels, the NPC
riders, the prop director, the wildlife director ("Wildlife"), the snow tracks
("SnowTracks") and the rider preview are created by `SceneInitializer.EnsureSystems` and
build their own objects; `ProjectileThrower` and `CrevasseWatcher` are added to the player
in `WirePlayerInstance`, and `BoardTracks` by `SnowTrackSystem.SetPlayer`. Nothing for them
is wired in `GameScene.unity`. One MonoBehaviour per file, named after the class (several in
one file can break player builds); a large one is split into `partial` files
(`TerrainGenerator.Props.cs`, `.Runs.cs`, `.Glacier.cs`, `.Surface.cs`;
`GameAudioDirector.Wildlife.cs`), and helpers that need no Unity callbacks are plain classes
(`RiderBody`, `RiderOutfit`, the wildlife species).

### Error Handling
- `ErrorRecoveryManager` counts every logged error and resets the run after 5 in 10 s,
  so nothing may throw or `Debug.LogError` every frame
- Use `ErrorRecoveryManager.SafeExecute()` for critical operations
- Implement `IRecoverable` interface for components that can recover from errors
- Try-catch patterns in critical systems
- Optional systems (props, run lining, cliff rock, crevasse walls, NPC riders, throws, the
  marks in the snow, each animal species) catch their own failure, log one
  `Debug.LogWarning` (warnings are not counted) and switch themselves off with a latch such
  as `_propsFailed`; the run goes on without them. An outfit that fails to build falls back
  to the classic one, which throws snowballs (`RiderAnimator.OutfitFailed`)

## Key Configuration

### Constants
Most tunable game values are in `Assets/Scripts/Core/Constants.cs`:
- Physics settings (gravity, carving, momentum)
- Trick scoring and combo multipliers
- Terrain generation parameters
- Sasquatch AI behavior
- Target points and the Sasquatch's stun (`Constants.Targets`)

The toy-box systems keep their numbers beside their rules: `ThrowTuning`, `NpcSpawnRules`,
`PropLayout`, `RunLayout`, `GlacierLayout`, `RiderMood`. So do the marks in the snow
(`TrackProfile`, `TrackPen`, `TrackFade`) and the animals (`WildlifeRules`, `BirdRules`,
`ElkRules`, `ElkSchedule`, `FoxRules`, `BearChase`, `BearPath`, `BearSchedule`); the bear's
tag pays `Constants.Targets.BearTag`.

### Input
`PlayerInput` builds its actions in code (`CreateDefaultInputActions`). The asset
`Assets/Input/ShredsquatchControls.inputactions` is assigned nowhere and lacks the newer
actions (Throw, Aim, Crosshair, View, SpinMouse, LookStick); if it is ever assigned, its
`Gameplay` map replaces the built-in actions and any action missing from it does nothing.
- Keyboard and mouse: A/D steer, W tuck, S brake, Space jump, Q/E spin (so does the mouse,
  except while aiming), W/S flip in the air, 1-4 grab, Esc or P pause, the mouse looks around
- Throwing: F or left click throws (pellets keep firing while held), hold right click to aim,
  C toggles the crosshair, V toggles the chase view (saved in settings)
- Gamepad: left stick steers and flips, right stick looks, right/left trigger tuck/brake,
  south button jumps, bumpers spin, d-pad grabs, Start pauses; west button throws, hold north
  to aim, right stick press toggles the crosshair, Select toggles the chase view

## Performance Guidelines

- Use object pooling for frequently spawned objects
- Cache GetComponent calls in Awake/Start
- Use PropertyToID for shader property access
- Avoid FindObjectOfType in gameplay code
- Target 60 FPS for WebGL builds
- Terrain chunks: load 512 m, unload 768 m, one chunk built per frame
- Planting is set per hectare in `TerrainGenerator` (`TreesPerHectare`, `RocksPerHectare`,
  scaled by the zone's density). Each tree is its own object with a collider: the forest
  zone holds about 770 trees in the loaded area and the Editor reports about 1,300 draw
  calls a frame there. Raise the numbers with that in mind
- Allocate nothing per frame while riding: throws and their splats, prop bits, NPC riders,
  world labels and the animals come from fixed pools, and physics queries that return several
  hits use the `NonAlloc` calls with buffers made once
- Physics auto-sync is off, so a ray or sweep meets what moves by its transform (the
  Sasquatch, NPC riders, the animals) where the last physics step left it. A query that must
  hit them calls `Physics.SyncTransforms` first, once a frame (`ProjectileThrower.SyncPhysics`)
- Model meshes and materials come from `ArtMeshFactory` (NPC bodies from `NpcBodyCache`, the
  animals' from `CritterBody`'s cache and `BirdFlock`'s one mesh), built once and shared.
  What is only looked at (ground detail, run lining, crevasse walls) is one collider-free
  object per chunk; cliff rock is one object per chunk too, with a box collider (tagged
  `Rock`, on `Obstacles`) for each solid piece
- Glow comes from emissive parts (run bulbs, Christmas tree lights, crevasse wand tips, the
  bear's scarf), not `Light` components; the code adds only the headlamp and the settings
  preview's two lamps
- Props animate from 250 m of the rider until they are 270 m away, and are hidden past 430 m
  until they are back within 400 m (`PropDirector`); each NPC rider is one skinned renderer
  (`NpcBodyCache`), and so is each animal and each bird flock (`CritterBody`, `BirdFlock`).
  Every mark in the snow is in one mesh drawn in one call (`SnowTrackSystem`)

## Common Tasks

### Adding a New Trick
1. Add trick definition in `TrickController.cs`
2. Update scoring in `Constants.cs`
3. Add input mapping if needed in `PlayerInput.CreateDefaultInputActions`
4. Give it a pose in `RiderPoseSolver` (`Player/RiderPose.cs`; grabs are a
   `GrabStyle` entry) and cover it in `Tests/Editor/ProceduralAnimationTests.cs`

### Adding a HUD Element or Menu Row
1. Declare the node in `HudLayout` / `MenuLayout` (ids are constants there; menu rows
   also go in the page's item list)
2. Drive it from `HUDController` / `GameFlowUI` through the `UiView` setters
3. Run `dotnet test Tools/LogicTests`: `UiLayoutTests` fails if it leaves the canvas or
   overlaps another top-level HUD element at any tested aspect ratio

### Adding a Sound
1. Add the id to `SoundId` (one-shots before the loops, a new loop just before `StormLoop`)
   and render it in `SoundSynth` (loops must be seamless)
2. Add its row to the table in `AudioSynthTests`. `AudioWildlifeTests` pins the animals'
   sounds as the last one-shots (`BirdFlush` right after `CrevasseSquash`, `FoxHide` right
   before `WindLoop`), so a one-shot added after `FoxHide` takes its place in that test's
   last check
3. Play it from `GameAudioDirector` (`AudioManager.Play`, `PlayPitched`, `PlayUi`, or
   `SetLoop` for a bed)

### Animation
Characters are animated procedurally; there are no Animator controllers or clips.
`RiderAnimator` and `SasquatchAnimator` build primitive bodies at runtime (the Sasquatch's
is then dressed with the `SasquatchArt` models, parented to its bones) and pose
them from pure solvers (`RiderPoseSolver`, `SasquatchGait`) using the shared
two-bone IK and damping in `Procedural/ProceduralAnimation.cs`. NPC riders are posed by
the engine-free `NpcPose` (`Npc/Logic`), with its own two-bone IK (`NpcMath` in
`NpcRig.cs`), onto one skinned mesh per archetype (`NpcBodyCache`). The elk, the bear and
the foxes are posed by the engine-free `CritterPose` (`Wildlife/Logic`) on one shared 21-bone
rig (`CritterRig`), each animal one skinned mesh (`CritterBody`, built by `SkinnedBodyBuilder`
from `WildlifeArt`); a bird flock is one skinned mesh from `BirdArt`, its birds seated on the
crown by `BirdPerch` and flown by `BirdFlight`.
Keep the solvers free of scene access so they stay unit-testable.

### Creating a New Obstacle
1. Create prefab in `Assets/Prefabs/Obstacles/`
2. Register in `PrefabRegistry.cs`
3. Add spawn logic in `TerrainGenerator.SpawnObstacles`

### Adding or Changing a Model
Models are code, not assets. `ArtLibrary.Build(kind, variant)` returns an `ArtModel` made
with `ModelBuilder`; a prefab shows one through its `ModelArt` component.
1. Add the kind at the END of `ArtKind` (prefabs store the number) and its variant count
2. Build it in metres, origin where the prefab's origin is, inside the prefab's collider.
   Triangles face outward when the normal is `cross(b - a, c - a)`; transform calls nest
   like a hierarchy (`Translate` then `Rotate` then `Scale`, then the shape)
3. Give parts that should be recoloured or glow their own part name and finish
4. Put `ModelArt` on the prefab root with that kind; leave the placeholder renderers in
   place (they are the fallback and are hidden at runtime)
5. `ArtLibraryTests` checks every kind and variant; pin the new kind's number there

### Adding a Park Feature
1. Terrain shapes go in `TerrainFeatures.HeightOffset`: world XZ only (no chunk
   indices or RNG state), exactly zero outside a footprint that stays inside
   its cell or lane, and faces under 40°
2. Rideable solids go on layer `Ground` with root rotation pitch/yaw only and
   unit scale; parent them with `TerrainChunk.AdoptObject`, not `SpawnObject`
3. Launch volumes are trigger BoxColliders on `Ignore Raycast` with a `RampZone`
4. Grindable boxes get a `GrindSurface` and a `RailType` value appended at the
   END of the enum
5. Never tag them Tree or Rock
6. Add no `_seededRandom` draws; use `TerrainFeatures.Hash`

### Adding a Shootable Target
1. Implement `IShotTarget` (`Toys/IShotTarget.cs`) on the object with the collider or on a
   parent: the thrower finds it with `GetComponentInParent`. Use a trigger collider on
   `Default`; throws pass through `Player`, `Ignore Raycast` and `UI`. A target that moves
   also implements `IMovingTarget` the same way and keeps its `Velocity` current, so the aim
   leads it (the animals' `CritterBody` does): how it goes on from where it is, which is not
   its last frame's step where its way depends on the slope under it. For one on the snow the aim follows the way the
   middle of the collider the view met goes (`bounds.center`), and takes its rise and fall from
   the terrain ahead (`Ballistics.LeadOverSnow`). Return false from `GoesLikeABoard` for one
   that keeps its pace across the ground, true while it is moved as a board is
   (`BearPath.OnSnow`), whose pace across the ground the slope sets
2. Return true from `OnShot` only when the target reacted (it shows the hit marker), false
   when it ignores the shot (already knocked down, already popped). On true the thrower leaves
   no splat and plays no hit sound, so the target shows and sounds its own hit
3. Pay points with `GameManager.ScoreTarget(kind, points, position, label)` and count the
   object as paid only when it returns true (it returns false outside a run), so each object
   pays once (`PropBehaviour.PayOnce` does this). Pay for a shot inside `OnShot`: the hit
   marker turns gold only when the target paid while the shot landed (`ShotLanded.Paid`), and
   white when it reacted without paying. The points go into the trick score through
   the same path as every target, and `OnTargetScored` brings the popup and the score sound:
   play only the hit's own `ToyCue`, and do not also call `HUDController.ShowBonus`
4. A new kind goes at the END of `ScoreTargetKind` (`Core/GameState.cs`), with its points in
   `Constants.Targets` and a popup colour of its own in `LabelStyle.KindColor`
   (`UiLabelStyleTests`)
5. A prop derives from `PropBehaviour` (it registers with `PropDirector` and reacts only
   during a run); give its `PropKind` a place in `PropLayout`, a `ReserveRadius` no larger
   than `NeighbourPropSquares.Reach` (4 m; `NeighbourPropSquaresTests`) and a build in
   `PropFactory`

### Adding an Outfit or Toy Colour
The outfits are Classic, Toy Soldier, Spiky Merc, Snow Bunny, Lost Hiker and Neon Rad; the
toy colours (the toy soldier's plastic and pellets) are Green, Tan, Blue, Grey, Red and Black.
Outfits and toy colours are saved by number, so their enums only grow at the END.
1. Append the outfit to `RiderSkinType` (`Core/Cosmetics.cs`) and to `RiderLook`
   (`Art/RiderGearArt.cs`) under the same name (`RiderOutfit.LookOf` matches them by
   number), and add its row to `Cosmetics.RiderSkins`: free (`UnlockKm` 0), a one-line
   blurb, and only the toy soldier shoots pellets. Names in the game are original: the
   homages are in the look, never in the words
2. Build its look in `RiderGearArt.Outfit`: a colour for every `RiderSlot`, gear on the
   sockets within `TriangleBudget` (1500), and for a thrower a snowball
   (`RiderGearShow.Snowball`) on `HandRight`. A pellet shooter's rifle is `RiderGearShow.Drawn`
   gear on `Weapon`: the rider poses by the rifle it wears (`RiderOutfit.HasRifle`), while the
   thrower picks pellets by `ShootsPellets`
3. Give it a voice: a `RiderVoices.Profiles` row in outfit order (pitch, small and big
   cheer); a cheer of its own is a new `SoundId` rendered in `SoundSynth.Voices.cs` (see
   Adding a Sound). Its pitch must sit at least a semitone from every other outfit's, whatever
   the toy colour, above the toy soldier's and below the snow bunny's
4. A toy colour goes at the end of `ToyColor`, with its plastic and shade in
   `Cosmetics.ToyColors` and a pitch in `RiderVoices.ColorPitches` more than 1% from every
   other that still keeps the toy soldier a semitone from every other outfit
5. `CosmeticsTests`, `RiderGearTests` and `VoiceOutfitTests` check the order, the slots, the
   budget and the voices

### Adding an NPC Archetype
1. Append it to `NpcArchetype` (the order is the voice number and the table order), raise
   `NpcArchetypes.Count` and the count pinned in `NpcArchetypesTests`, and add its
   `NpcArchetypeInfo` row: a plain descriptive title (never a real person's or a film's
   name), skier or boarder, voice = its index, bubble colour, pace, swing and crouch
2. Add its lines to `NpcLines` in the same place: at least 2 for each mood (Chatter, Cheer,
   Angry, Scared), 8 to 12 in all, at most 40 characters each, original and family-friendly
   (`NpcLinesTests`)
3. Dress it in `NpcArt.OutfitFor` with at most `NpcArt.MaxParts` (8) surfaces (`NpcArtTests`)
4. `NpcVoices` has 8 voices; voice numbers past 7 wrap round onto them

### Leaving a Mark in the Snow
Every mark goes through the one `SnowTrackSystem` (`SnowTrackSystem.Instance`). Its marks
share one world-space mesh drawn in one call: a ring of 4096 segments of ten vertices each
(`TrackRing`), written over oldest first, so the mark to go is the one long behind the rider
(with four NPC riders at speed it wraps in about 30 s, so a 40 s print or slide about 1 km
behind goes before it has faded).
Each vertex keeps the time it is gone, and a mark fades over its last 6 s through a small
palette texture (`TrackPalette`, `TrackFade`) without its vertices being touched. Every mark
is cleared when a run starts and at the title (`ClearAll`).
1. A line is a stroke. `OpenStroke` gives one of 32 (-1 when none is free; `Mark` and `Lift`
   then do nothing); `Mark` it every frame its owner moves (`contact` false, in the air,
   breaks the line); `Lift` breaks it on a teleport or when the owner hides; `CloseStroke`
   gives it back when the owner is done (what it laid stays and fades). By default its pen
   (`TrackPen`) lays a section every 1.4 m, or sooner where the line bends 4° or the snow
   folds 3°, but never within 0.6 m of the last; a step of more than 15 m is a teleport and
   starts a new line. One print or patch is a stamp:
   `Stamp(position, yawRad, length, width, kind, strength, lifeSeconds)`, two segments
2. An animal's trail is a stroke too: open it with `OpenStroke(minSpacing, maxSpacing)`,
   spaced for how far off it is seen (the NPC riders use `TrackProfile.NpcMinSpacing` and
   `NpcMaxSpacing`, 1 to 1.4 m: no further apart than the board's on a straight, as the crease
   rule cannot see the drawn snow's folds over the rollers and a longer segment sags into
   them, `TrackChordTests`), and mark it with the `Mark` overload that takes a `TrackLook`
   (kind, width, strength, berm, life). The animals reach the tracks through the director, so
   a failure switches only their tracks off, and its `OpenStroke` and `MarkStroke` (the bear's
   belly slide) pass only the default spacing and the eight-argument `Mark`: give them
   overloads that pass these on
3. Only a position's x and z count: the system lays every mark on the snow exactly as the
   chunks' triangles draw it (`TerrainGenerator.TryGetSurfaceHeight`, from
   `TerrainSurface.PlanarHeight`), 2 cm above it (`TrackProfile.SurfaceLift`; over the tallest
   rollers, from about 5 km, a 1.4 m segment can still sag up to about 1 cm into a crest).
   Anything else that must lie flat on the
   snow takes its height from there too (or `SnowTrackSystem.TryGetSurface`), never from the
   smooth `TryGetGroundHeight` / `TerrainChunk.SampleHeight`, which cuts through the triangles
   by a few centimetres between grid points. Nothing is laid where no snow is loaded or over a
   crevasse, and a `Print` where the snow is drawn as the glacier's ice becomes a `Scratch`
   (`SnowTrackSystem.IsIceAt`: the chunk mesh's cell under it, judged at its centre as
   `GlacierMesh.Plan` does). The board's line turns to a scratch by the same test; its grip,
   spray and sound follow `IceAmount`, which changes only down the slope
4. Headings and yaws are radians about +Y from +Z. Lifetimes are seconds (`TrackProfile`): the
   rider's board 24, other riders 16, a scratch on ice 14, prints and slides 40
5. `TrackKind` is not saved, so a kind may go anywhere in it, but keep `Print` and `Slide` (the
   animals use them). A new kind needs its pair of palette rows (`TrackPalette` has 16 rows
   and uses 0-10: a clear row from 11 up, its case in `ClearRow`, its core's colour in
   `RowColour`, and the clear-row check there, which now stops at `SlideClear`, widened to
   take it; `Carve` and `Skis` share the groove's), its cross-section in `TrackProfile`, and a
   colour that still reads against the snow (`TrackProfileTests.ThePalette_ReadsAgainstTheSnow`)
6. `SegmentCount` and `CountOf` look through the whole ring: they are for tests and
   screenshot scripts, not for code that runs every frame

### Adding an Animal
The `WildlifeDirector` owns one `WildlifeSpecies` per kind of animal (`Birds`, `Elk`,
`Foxes`, `Bears`) and calls them from its own `Update`: `Tick` while a run is on (dt at most
0.1 s), `Coast` while the results are up (the animals carry on quietly: place nothing, pay
nothing, raise nothing), nothing while paused or at the title, `ResetRun` on both run
events, and `WarmUp` one species at a time at quiet moments (`WildlifeRules.CanWarmUp`). A
species that throws is switched off with one warning and its animals cleared away; the
others carry on.
1. Derive from `WildlifeSpecies` with an `internal` constructor that takes the director,
   create it in `WildlifeDirector.Awake` with the other four (in `_species`, with a public
   property such as `Birds` for scripts and tests), and override `Name`, `ActiveCount`, `Tick`
   and `DespawnAll`. As needed, override `Coast`, `ResetRun` (reset the run's own state and
   call the base, which despawns everything) and `WarmUp` (build one thing a call; true when
   nothing is left). Pool the animals and allocate nothing per frame
2. Place by distance down the slope with `Director.Roll(a, b, salt)` (the run's seed) and
   salts from `WildlifeRules`: 118 and 119 are spare, and a new salt goes in
   `WildlifeRules.Salts` too, where `WildlifeRulesTests` keeps them unique and within 101-119.
   Animals stay between `WildlifeRules.StartZ` (500 m) and `LimitZ` (8800 m, 200 m short of
   the glacier), on `Director.IsOpenSnow` (off reserved ground, and off the groomed runs unless
   allowed) with room to stand (`Director.IsClear`: no tree, rock or park piece), and appear
   only where nobody sees them pop in (`Director.OutOfSight`: out of view, in the fog or behind
   a rise). Take them away once they are out of sight behind the rider, or beyond
   `WildlifeRules.DespawnDistance` (400 m). With `Director.Spawning` off, place nothing:
   only scripted spawns appear
3. A four-legged body is a `CritterBody`: `CritterBody.Create(kind, parent, template, snow)`,
   with `Director.Template()` and `Director.SnowMaterial()`. Stand it with
   `Director.TryGetGround`, and on the drawn snow (`Director.TryGetSnow`) near the rider; move
   and turn its root, set `Velocity` every frame, then `Animate` it with a `CritterMotion`. Its
   footfalls (`FootfallCount`, `FootfallPosition`, `FootfallYaw`) go to `Director.Print`, and
   where it lay or fell to `Director.Bed`. A new body kind goes at the end of `CritterKind`
   with its row in `CritterSize.Of`, its `CritterRig.Shape` and its `WildlifeArt.BuildBody`
   model (each gives a kind it does not name the fox's), and joins the `Kinds` lists in
   `CritterRigTests`, `CritterPoseTests` and `WildlifeArtTests`
4. Never call the audio, the HUD or the achievements: raise news with
   `Director.Tell(new WildlifeNews(...))`, which says nothing once the run is over, and let
   them listen to `WildlifeEvents.Happened` (a listener never raises news itself). A new
   `WildlifeMoment` goes at the end, with its call at the same place in `WildlifeSounds`
   (`AudioWildlifeTests`)
5. The animal's root (the body's parent) implements `IShotTarget`; the body's trigger capsule
   is on `Default`, untagged, so throws hit it and the rider rides through. A hit startles the
   animal (a running bear stumbles), throws up snow with `Director.Puff` and returns true, for
   no points: the bear's tag is the only thing an animal pays. `CritterBody` is the
   `IMovingTarget` the aim leads. An animal that runs from a near miss subscribes to
   `ToyEvents.ShotLandedAt` in `OnEnable` and unsubscribes in `OnDisable`
6. Give it a public scripted spawn that works with `Spawning` off, as the others have on
   `WildlifeDirector.Instance`: `Birds.SpawnFlock(Collider tree)`,
   `Elk.SpawnHerd(Vector3 at, int count, float facingYaw)`,
   `Foxes.SpawnFox(Vector3 at, float facingYaw)` and
   `Bears.SpawnBear(Vector3 at, float headingYaw)`. `BearChaseTests` and screenshot scripts
   kept outside the project call these by name, so keep their names and signatures. Their
   yaws are degrees about +Y from +Z (0 faces down the slope, 180 up it); the tracks'
   `headingRad` and `yawRad` and `CritterBody.FootfallYaw` are radians. `SpawnFlock` takes
   the slot of the flock gone longest, else flying longest, else sitting longest
   (`BirdRules.Stamp`). `SpawnBear` over a chased bear ends that chase with no news, so a
   listener that follows a chase also watches `WildlifeDirector.Bear.Active`, as the
   breathing (`GameAudioDirector.Wildlife`) and the bear hint (`TutorialPrompts`) do; which
   news ends a chase is `BearChase.EndedBy`
7. Statics that hold objects or delegates are reset in a `SubsystemRegistration` method, as in
   `WildlifeDirector`, `WildlifeEvents`, `CritterBody` and `BirdFlock`. Rules go in
   `Wildlife/Logic` with no engine types, and their tests in `Assets/Tests/Editor/Logic/`

### Adding a Toy Sound Cue
1. Append the cue to `ToyCue` (`Audio/Logic/ToyCue.cs`)
2. Add a one-shot `SoundId` of the same name before the loops (see Adding a Sound), render it
   in `SoundSynth` (a case in `Render`, the recipe in `SoundSynth.Toys.cs`) and add its row to
   `AudioSynthTests`.
   The one cue that plays a sound of another name is `PelletShot` (`ToyGunPop`)
3. Add its `CueSound` at the same place in `ToySounds`: clip, level, pitch spread, near and
   far distance, and the gap before it may restart
4. Play it with `ToyAudio.PlayAt` where it happens, or `ToyAudio.Play` at the listener
5. `AudioToyCueTests` checks that every cue plays the one-shot named after it (`PelletShot`
   excepted) and that its level, pitch spread and reach are in range

### Adding a New Shader
1. Create shader in `Assets/Shaders/`
2. Include `ShredsquatchCommon.hlsl` for shared utilities
3. Register in `ShaderManager.cs`

## CI/CD

GitHub Actions workflow in `.github/workflows/ci.yml`:
- Engine-free logic tests (`dotnet test Tools/LogicTests`)
- EditorConfig compliance checking
- Unity project structure validation
- Code analysis and pattern detection
- Security scanning
