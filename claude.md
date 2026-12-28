# Shredsquatch

A 3D first-person snowboarding infinite runner game built in Unity - a spiritual successor to SkiFree with modern 3D graphics.

## Quick Reference

- **Engine**: Unity 2023.2 LTS with URP
- **Language**: C# 9+
- **Primary Platform**: WebGL/HTML5
- **Version**: 1.0.1 (`Constants.Version.Number`, `bundleVersion` in ProjectSettings, the README's badge and the CHANGELOG's heading go together)

## Project Structure

```
Assets/
├── Scripts/           # C# source code
│   ├── Core/          # GameManager, state, settings, constants, error handling; ControlScheme (touch
│   │                  # mode), WebPage (what the browser page knows); CourseOrigin and CourseOriginShifter (the world's
│   │                  # origin moving with a long run), WorldShift, RunCounter, FrameRateLimiter; the gear (Gear, GearSettings,
│   │                  # GearFiles, BoardPicture, PicturePicker), GhostTapeStore
│   │   └── Logic/     # Engine-free origin steps (CourseOriginMath), frame limit (FrameRateRules, FramePlan),
│   │                  # FPS count (FpsMeter), the coffee and the end of the game (CoffeeRules), what a picture file is
│   │                  # (PictureFile), what each mode has (GameModes), Difficulty, the ghost's tape (GhostTape, GhostCodec).
│   │                  # What the snow bike costs (BikeShopRules)
│   ├── Player/        # PlayerController, physics, input, camera, rider body and outfits, CrevasseWatcher,
│   │                  # OpenSnow (where a fallen rider can stand), IndoorZone, IndoorFloor and IndoorWatcher (what
│   │                  # building the rider is in), LodgeWall, SignedDeck, IceDeck, RoofDeck, RidableTop, BounceFence (markers on colliders); GearLook, GearPictures, HatBounce, HairSwing, RiderCape, BoardTrail, GlitterTrail, TrailFx;
│   │                  # RideSwitcher, BikePose and BikeRig (the snow bike), ThinIceWatcher and ThinIceWater (the lake), ThrowSwing (the overarm throw)
│   │   └── Logic/     # Engine-free ice grip, crevasse warning and fall to black, chase-view slope,
│   │                  # the wider view upright (ViewFov), what touch asks of the rider (TouchCommands),
│   │                  # top speed by grade (BoardSpeed), crest pops (CrestPop), the mouse's spin
│   │                  # (MouseSpin), getting up on open snow (RiderRelocation), FOV by speed (SpeedFov), walls to slide along
│   │                  # (WallRules), riders held or fallen through (IndoorRescue, FallGuard), a visit
│   │                  # indoors (IndoorKind, IndoorHold, IndoorView), a hat's springs (HatSpring, HatSwing), hair's (HairSpring), a cape's (CapeSwing), holding the hat on (HatHold), the trails
│   │                  # (TrailPath, TrailPainter, TrailLooks), mouse travel (MouseTravel), how high a jump goes
│   │                  # (JumpRules), a car's bounce (BounceRules), Easy's soft touches (AirMercy), how each ride rides (RideProfile),
│   │                  # a thrown bike (BikeThrow), running into a fence (BounceFenceRules), a belt's push (SnowBeltRules)
│   ├── Tricks/        # TrickController, RailGrindController
│   │   └── Logic/     # Engine-free spin tiers and trick air (SpinRules), flips, landings, combos, grind lines and
│   │                  # their balance (GrindBalance on Easy, GrindTilt and its falls above it), Easy's turn upright (LandingSettle),
│   │                  # smooth tricks (StyleMeter), the last trick (LastTrick)
│   ├── Terrain/       # TerrainGenerator (+ .Props, .Runs, .Glacier, .Surface, .Tint, .Forest, .GroundItems,
│   │                  # .Course, .Sections, .Boulders, .Couloir, .Cliffs, .TrickPark, .Lodge, .RockFaces, .RailLines, .Height, .Snow, .Crags,
│   │                  # .Lake, .AFrames, .Belts, .Fences, .SnowTunnelLids, .SkiJump, .JumpGaps partials), StructureBuilder (cabins and lodges), RockFaceBuilder, RailLineBuilder, TrickParkBuilder,
│   │                  # LodgeBuilder, CoffeeMat, BikeMat, CouloirSight, CliffFieldSolid, FenceSolids, AFrameSolid, ChimneySmoke,
│   │                  # SnowBeltSolid, SnowBeltDeck, SnowBeltScroller, SkiJumpBodies, SkiJumpBoard, procedural generation
│   │   └── Logic/     # Engine-free course (CourseMap + .Boulders, .Lake, .Couloir, .CouloirWalls, .TreeLine, .Cliffs, .TrickPark,
│   │                  # .Lodge, .Moguls; SectionLayouts, BoulderCreeks, BoulderFieldLayout, CouloirProfile, CliffTerraces,
│   │                  # CliffSectionLayout, TrickParkLayout, LodgePlan, LodgeLayout, RailLineLayout, TownLayout, TownAlley), its coin trails
│   │                  # (TerrainFeatures.CoinTrails.cs), ski runs, cliffs, glacier layout and mesh, neighbours' prop squares,
│   │                  # the height of the snow as the chunks draw it, cabins and lodges (StructureLayout),
│   │                  # forest bands and thickets (ForestLayout), the scattered trees' kinds (TreeMix),
│   │                  # ground items (GroundItemsLayout), the ground's tint (GroundTint), sheer steps (CliffStep, StepOutline),
│   │                  # relief (TerrainFeatures.Relief.cs), the crags (Crag, CragLayout, CragPlace, CragStyle, CragMix), the snow's patterns (SnowTile),
│   │                  # the frozen lake (LakeLayout + .Plan, LakeDressing, ThinIceRules), the 250 m rails (LongRailSupers), solid
│   │                  # fences (FenceBoxes), the A-frame cabins (AFrameLayout, AFrameCabin, ChimneySmokeRules), the snow belts
│   │                  # (SnowBeltLayout), the bike shop's mat (BikeShopVisit), the late layouts' memo key (LayoutKey),
│   │                  # the tunnels through the couloir's ridges (SnowTunnelThrough, SnowTunnelHood, SnowTunnelLid),
│   │                  # the ski jump (SkiJump*), the jump gaps (JumpGap*), the start (SummitLayout),
│   │                  # the moraine and the scree (MoraineLayout, ScreeLayout), a mine's mountain (MineMountain)
│   ├── Sasquatch/     # SasquatchAI (+ .Indoors partial), chase mechanics, SweatBonus, FirstSigns
│   │   └── Logic/     # Engine-free chase cycle, pace, stuck watch and events, its leaps (SasquatchLeap), its way
│   │                  # down a gully (GullyChase), waiting outside (LodgeVisit), the 10 km steps (SweatSteps), the
│   │                  # chase on each difficulty (ChaseTuning)
│   ├── Powerups/      # Collectibles, power-ups, spawning
│   │   └── Logic/     # Engine-free gold skis (GoldSkisState) and speed scales (SpeedPerks)
│   ├── Modes/         # Avalanche and Storm: engine-free cores + directors; the couloir's rockfall (CouloirRockfall), the rolling
│   │                  # rocks' bodies (RollingRockBodies, RockChips); Ski Rescue (RescueDirector, Rescue*);
│   │                  # the town's traffic (TownTraffic); the race with the ghost (GhostRace, GhostRider, GhostBeacon);
│   │                  # SkiJumpDirector, JumpGapDirector
│   │   └── Logic/     # Engine-free rockfall (RockfallSim, RockfallLevel, RockfallFormation, RockfallGroup, RockfallBoulder, RockTumble), the
│   │                  # rocks behind an avalanche's boulders (AvalancheFollowers), traffic (TrafficSim), the wind by difficulty
│   │                  # (WindTuning, WindRider) and its lulls (WindShelter, CliffLull), the rescue (RescuePlan, RescueRun, SledTow, SledRope, FlareSmoke), where the ghost is and
│   │                  # how it stands (Ghost*)
│   ├── Lake/          # LakeLifeDirector (+ .Sounds), LakeActor, HockeyRink: the skaters and the hockey game
│   │   ├── Logic/     # Engine-free sets (LakeLifeRules, SkatersLayout, SkaterGroup, SkatePath), touches (SkaterRules), the
│   │   │              # game (HockeyRules, HockeySim), bodies and poses (RinkLooks, RinkPose, SkateBody), words (LakeLines)
│   │   └── Curling/   # CurlingDirector, CurlingSet, CurlingKeeperBody, and a Logic/ of its own (Curling*)
│   ├── Lifts/         # LiftDirector: chairlifts and gondolas
│   │   └── Logic/     # Engine-free line path, events, ground sampling
│   ├── Slalom/        # SlalomDirector
│   │   └── Logic/     # Engine-free judge, results, flag spring
│   ├── Town/          # TownFires: the barrel fires in the alleys
│   │   └── Logic/     # TrafficEvents: what the town's traffic reports; the flames (BarrelFire)
│   ├── Toys/          # Toy-box contracts: IShotTarget, IMovingTarget, ShotInfo, ToyEvents
│   ├── Throwing/      # ProjectileThrower: snowballs and toy pellets
│   │   └── Logic/     # Engine-free ballistics, quick aim (QuickAim), fire timing (ThrowTrigger), the hold and the pull of a
│   │                  # throw (ThrowCharge, TriggerPull), stun window, ThrowTuning
│   ├── Props/         # PropDirector, PropFactory, snowmen, signs, balloons, Christmas trees
│   │   └── Logic/     # Engine-free prop layout and knock-about motion
│   ├── Npc/           # NpcDirector, NpcRider: the other skiers and boarders and the ski patrol; PeopleDirector,
│   │                  # PersonActor: the people in town and in the lodge
│   │   └── Logic/     # Engine-free archetypes, lines, spawn rules, steering, pose (on skates too: NpcPose.Skate), the business mogul (MogulRules),
│   │                  # the high country (NpcZones, NpcDetour), the patrol (PatrolRules), the people (Person*,
│   │                  # TownPeopleLayout, LodgePeopleLayout)
│   ├── Tracks/        # SnowTrackSystem (every mark in the snow), BoardTracks (the rider's line), SnowDust (snow in the air)
│   │   └── Logic/     # Engine-free pen, mark shapes, palette, fade, segment ring, footfalls, the dust (DustCloud, SnowDustRules)
│   ├── Wildlife/      # WildlifeDirector and its species (birds, elk, foxes, the bear, rabbits, moose, owls), CritterBody,
│   │                  # RabbitBody, OwlBody, WildlifeSpotting (the kinds seen)
│   │   └── Logic/     # Engine-free animal rules and schedules, rigs and poses, the bear chase, the rabbits (Rabbit*), the
│   │                  # moose (Moose*), the owls (Owl*), the kinds seen (AnimalKind, Spotting*)
│   ├── UI/            # HUDController, GameFlowUI (menus), UiFactory, UiCanvasFit, WorldLabels,
│   │                  # TouchControls and TouchOverlay (the on-screen touch controls), CourseAnnouncer, FpsCounter
│   │   ├── Layout/    # Engine-free screen layouts, sideways and upright (UiFormat), the touch
│   │                  # controls' (TouchLayout), and their solver
│   │   └── Logic/     # Engine-free world-label rules; toy hints, settings and results wording;
│   │                  # the bear meter and the animals' wording; the touch controls' rules
│   │                  # (TouchPad) and wording (TouchText); section banners (CourseBanner), the
│   │                  # mogul's wording (MogulText), the results' news (ResultsNews), the coffee, its receipt and the credits
│   │                  # (CoffeeText, ReceiptText, ReceiptPrinter, CreditRoll, CreditsText, CreditsCast), DisplayText, the gear
│   │                  # pages (GearText, ColourWheel, BoardFit), the difficulties (DifficultyText, ChaseGaps), RescueText, GhostText,
│   │                  # the wind's arrows (WindText). The snow bike's shop (BikeShopText). The last trick's
│   │                  # row (LastTrickLine), the ride's news (RideNoteLine), the achievements' pop-up (UnlockPopup)
│   ├── Audio/         # AudioManager, GameAudioDirector (+ .Wildlife partial), ToyAudio
│   │   ├── Logic/     # Engine-free toy cues, rider and NPC voices, RiderMood, the animals' calls, the lake's sounds,
│   │   │              # which music track plays and how fast it fades (MusicChoice)
│   │   └── Synth/     # Engine-free synthesis of every sound
│   ├── Progression/   # Achievements, leaderboards, saves
│   │   └── Logic/     # Engine-free achievement ids, the animals' achievements, the mogul's, the rescue's and curling's, the high scores'
│   │                  # (HighScoreAchievements), the pop-up's next goal (AchievementGoals), the top runs (LeaderboardRules)
│   ├── Configuration/ # PrefabRegistry, configs
│   ├── Art/           # Engine-free low-poly models (ModelBuilder, ArtLibrary, SasquatchBodyArt, SasquatchCoat, GroundScatter,
│   │                  # RiderBodyArt, RiderGearArt, TreeLineArt, PropArt, NpcArt, ProjectileArt, RunLiningArt, CliffArt, CrevasseArt,
│   │                  # WildlifeArt, BirdArt, CabinArt, LodgeArt, LogRampArt, ForestArt, OutcropArt,
│   │                  # MarginWoodArt, RailFenceArt, TownArt, CarArt, LiftArt, RailArt, SlalomArt, RockFaceArt, RailLineArt,
│   │                  # BoulderArt, BoulderCreekArt, BoulderRampArt, CouloirCragArt, CliffFieldArt, TrickParkArt, LodgeHallArt,
│   │                  # CragArt, BoardArt, BindingArt, BootArt, HatArt, GoggleArt, GloveArt, HairArt, CapeArt, SoftSweep (bent lofts), BoardGraphics (board faces),
│   │                  # ArtTextureArt (textures), RiderExtras (goggles, gloves and hair worn), PeelArt,
│   │                  # RiderClothes, ClothesArt and ClothesPaint (jackets and pants), CarDeck, RollingRockArt, RescueArt, NpcKit,
│   │                  # CragParts and Crag*Art (the crags' styles), AFrameArt, Lake*Art, RinkArt, CurlingArt, RabbitArt,
│   │                  # RailGateArt, SnowBeltArt, SnowBikeArt, EvergreenArt (blue spruce and ponderosa), NeedleColours (the needles'
│   │                  # picture), SprayPaint and SprayBoards, HandGrip (closed hands), SkiJumpArt, JumpGapArt, OwlArt)
│   ├── Procedural/    # ArtMeshFactory, ArtTextureCache, ModelArt, GroundDetail, NeedleMaterial, SprayPaintMaterial, ProceduralAssetFactory, mesh generation
│   ├── Rendering/     # EnvironmentController, SkyModel, SkyDome, SkyBackdrop, ViewSurface, ViewSharpness, SoftTrailMaterial,
│   │                  # SoftMeshView, Snowfall, ShaderManager
│   │   └── Logic/     # Engine-free far mountains (SkyRanges), foothills (SkyFoothills), how land far off is lit (SkyFacets), moon (SkyMoon), stars (SkyStars), Milky Way (SkyMilkyWay), village lights (SkyVillageLights), weather (WeatherRules), ambient probe (AmbientGradient), the
│   │                  # day's loop (DayCycle, DayProgress) and its banners (PhaseBanners), drawing sharpness
│   │                  # (ViewPlan, ViewGuard), soft shapes (SoftAtlas, SoftMesh), the falling snow (SnowKind,
│   │                  # SnowfallRules, SnowfallAir, SnowfallMix, SnowfallVertex, FlakeAtlas), the stars over a jump gap (JumpGapSparkle)
│   └── Editor/        # Editor tools, validators
├── Shaders/           # Custom URP shaders and their ShredsquatchCommon.hlsl (see Adding a New Shader)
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

Or from a shell (`Unity` is the Editor binary; 2023.2.20f1):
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
- In the Editor the Input System drops key and mouse events stamped between leaving Edit Mode
  and entering Play Mode, on its own clock. An `InputTestFixture`'s clock starts near zero, so
  a Play Mode test that presses keys calls `InputClock.PastPlayModeEntry(this)` in its set-up
  to move the clock past that window; otherwise a press several seconds in can vanish now and
  then (it did, for the aimed throw in `ThrowAimTests`).

- A Play Mode test that wants the rider far down the course calls
  `CourseOriginShifter.Instance.MoveCourseTo(courseZ)` after `GameManager.StartRun`: the origin
  moves, the chunks there are built and the rider stands on open snow. Chunks a test builds with a
  bare `TerrainGenerator` stand on the `Default` layer, so its rays use the mask `~0`, not `Ground`.
- Every run starts on a snow belt (its top at course z -4) that brings the rider to 90 km/h with no hands.
  A test with a `TerrainGenerator` whose rider has to stand still, start slowly or count on plain snow at
  the start sets `Features.SnowBelts = false` before the chunks are built, and many switch `AFrames`,
  `RailLines` or `Crags` off as well, so that nothing stands in the way of what they measure.
- A game of curling is `GameState.Paused` with `GameManager.AtCurling` set, and it runs on unscaled time: a
  test steps it by real frames, not by game time (`CurlingPlayTests`).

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
- `CourseMapTests.cs`, `BoulderFieldLayoutTests.cs`, `CliffSectionLayoutTests.cs`, `TrickParkLayoutTests.cs`, `LodgeLayoutTests.cs`, `RailLine*Tests.cs`, `SaltRegistryTests.cs` (Edit Mode, engine-free) - The sections: placement, ways through, clear landings, budgets, and one table of every salt block; `BoulderFieldTests.cs`, `CliffSectionTests.cs`, `RockFaceTests.cs`, `TrickParkTests.cs`, `LodgeTests.cs`, `LongRailTests.cs` (Play Mode) build and ride them
- `ChaseLongRunTests.cs` (Edit Mode, engine-free) - Plays the chase out over a long run, so a change to `ChaseRules` that makes 100 km impossible, or free, fails here first. It rides Easy and Hard as well; `ChaseTuningTests.cs` holds what sets them apart
- `LakeLayoutTests.cs`, `LakeGroundTests.cs`, `LakeRideTests.cs`, `LakeDressingTests.cs`, `ThinIceRulesTests.cs` (Edit Mode, engine-free), `LakeTests.cs` (Play Mode) - The frozen lake: a safe line from bank to bank, thin patches short enough to ride over fast, its ground, its dressing and budgets; a rider who goes through and is up again on thick ice
- `SkaterTests.cs`, `SkatePoseTests.cs`, `HockeySimTests.cs`, `LakeLifeLooksTests.cs` (Edit Mode, engine-free), `LakeLifeTests.cs` (Play Mode) - The skaters and the hockey game: where they go, what a touch comes to, the game's own play, poses, looks and words
- `CurlingSimTests.cs`, `CurlingGameTests.cs`, `CurlingPlaceTests.cs`, `CurlingStageTests.cs`, `CurlingPageLayoutTests.cs` (Edit Mode, engine-free), `CurlingPlayTests.cs` (Play Mode) - Curling: the ice, a whole game and who wins it on each difficulty, its place on every lake, the picture, the page; from the mat and back, with the run standing still meanwhile
- `RideProfileTests.cs`, `BikeThrowTests.cs`, `BikeTrackTests.cs`, `SnowBikeArtTests.cs`, `BikeShopRulesTests.cs`, `BikeShopTextTests.cs`, `BikeShopVisitTests.cs`, `LodgeBikeShopTests.cs` (Edit Mode, engine-free), `BikePoseTests.cs` (Edit Mode), `BikeRideTests.cs`, `BikeShopTests.cs`, `UiRidePageTests.cs` (Play Mode) - The snow bike and its shop. `RideProfileTests` fails if the board's own numbers move at all
- `GrindTiltTests.cs`, `FenceBoxesTests.cs`, `FenceWaysTests.cs`, `BounceFenceRulesTests.cs` (Edit Mode, engine-free; `FenceWalk.cs` is their rider), `FenceBounceTests.cs` (Play Mode) - Staying on a rail on Normal and Hard; solid fences and rails, and a way down past all of them
- `AFrameLayoutTests.cs`, `AFrameArtTests.cs`, `SnowBeltLayoutTests.cs`, `SnowBeltRulesTests.cs`, `SnowBeltArtTests.cs` (Edit Mode, engine-free), `AFrameTests.cs`, `SnowBeltTests.cs` (Play Mode) - The A-frame cabins and the snow belts: places, budgets, landing on one and being carried by the other
- `WindFightTests.cs` (with `WindRide.cs`), `WindTextTests.cs`, `SnowfallRulesTests.cs`, `SnowfallMixTests.cs`, `FlakeAtlasTests.cs` (Edit Mode, engine-free), `WindTurnTests.cs`, `SnowfallTests.cs` (Play Mode) - A storm wind that has to be fought and can be; falling snow that fills every part of every screen at any speed
- `RabbitRulesTests.cs`, `RabbitBrainTests.cs`, `RabbitScheduleTests.cs`, `RabbitPoseTests.cs`, `RabbitArtTests.cs` (Edit Mode, engine-free), `RabbitTests.cs` (Play Mode) - The rabbits
- `CourseOriginMathTests.cs` (Edit Mode, engine-free), `CourseOriginTests.cs` (Play Mode) - The origin's steps; the course and a ride are the same wherever the origin is, and everything that remembers a place moves with it
- `IndoorTests.cs`, `IndoorChaseTests.cs` (Play Mode) - The camera, the walls and the rescue indoors; the Sasquatch, boulders and gusts staying out
- `KeptRunRulesTests.cs`, `KeptRunOrderTests.cs`, `KeptSystemsLogicTests.cs`, `CutOffTextTests.cs`, `RunStatsCopyTests.cs`, `GhostRecorderRestoreTests.cs` (Edit Mode, engine-free), `KeptRunStoreTests.cs` (Edit Mode), `KeptRunTests.cs`, `KeptSystemsTests.cs`, `UiContinueTests.cs` (Play Mode) - A run that is cut off: which copy counts, that it counts once whatever write was lost, what everybody takes back up, and the title's CONTINUE row
- `SaveMergeTests.cs`, `SaveTextTests.cs`, `AccountCopyTests.cs` (Edit Mode, engine-free), `AccountShelfTests.cs` (Edit Mode), `AccountSaveTests.cs` (Play Mode) - The account's copy: two saves added up in any order, a damaged or newer text, random devices with and without a connection, and a stand-in page
- `CreditsCastTests.cs`, `CreditsCastStageTests.cs` (Play Mode) - The people on the credits: everybody is there with a line of their own, their words fit every version, their pictures freeze in sight / each rides in and freezes whole in the picture, textures are used again and let go
- `CoffeeSaleTests.cs`, `SweatBonusTests.cs`, `FrameRateLimitTests.cs`, `UiDisplayPageTests.cs` (Play Mode) - A sale, its receipt and the coffee that ends the game; the 10 km bonus; the frame limit; the display page
- `TownLayoutTests.cs`, `TrafficSimTests.cs`, `TownArtTests.cs`, `LiftLayoutTests.cs`, `LiftPathTests.cs`, `Slalom*Tests.cs` (Edit Mode, engine-free) - The town, its traffic, the lifts and the slalom: placement, budgets, scoring; `TownAlleyTests.cs`, `TownRoofTests.cs`, `CarDeckTests.cs`, `BarrelFireTests.cs` - The alleys, the way up to the roofs and over them, the cars' tops, the fires; `TownBuilderTests.cs`, `LiftBuildTests.cs` (Edit Mode), `TownDressingTests.cs`, `TownTrafficTests.cs`, `TownFiresTests.cs`, `RoofRideTests.cs`, `SlalomAndLiftTests.cs` (Play Mode) build and ride them. `RoofRideTests` lands on every kind of roof: a new one belongs in it
- `FlipRulesTests.cs`, `LandingJudgeTests.cs`, `ComboRulesTests.cs`, `CarveRulesTests.cs`, `TakeoffRulesTests.cs`, `WipeoutRulesTests.cs`, `ChaseBalanceTests.cs` (Edit Mode, engine-free) - The riding, landing, crash and chase rules; `TakeoffPressesTests.cs` a push made for the jump, `TrickSequenceTests.cs` what whole sequences of tricks pay (open it before changing a number of the scoring), `ChaseLeashTests.cs` Easy's leash; `JumpRulesTests.cs`, `BounceRulesTests.cs`, `AirMercyTests.cs`, `LandingSettleTests.cs` the hop, the bounce and Easy; `WipeoutTests.cs`, `GamepadControlsTests.cs`, `DeepCarveTests.cs` and `HopAndEasyLandingTests.cs` (Play Mode) ride them
- `CatchViewTests.cs`, `LookBackTests.cs`, `CountInRideTests.cs`, `FirstSignsTests.cs`, `DazeHintTests.cs` (Play Mode), `CatchShotTests.cs`, `LookBackTurnTests.cs`, `CountInTests.cs`, `ViewDefaultTests.cs`, `SignScheduleTests.cs`, `HazardWarningTests.cs`, `CloseCallWatchTests.cs` (Edit Mode) - The view of a catch, the look back, the count before a ride goes on, the signs before the first Sasquatch, the ways to go, and what a close call is
- `UiLayoutTests.cs` (Edit Mode, engine-free) - HUD, menu and world-label layouts: on-canvas, no overlap, ids the controllers use
- `UiTextTests.cs` (Edit Mode, engine-free) - How numbers are written on screen: rounding, region-independence
- `SkyModelTests.cs` (Edit Mode, engine-free) - Day/night curve: phase visibility, continuity, fog density, the sun actually lighting the slope without clipping it, sunlit snow with at least 2.5 times the light of its shade all day, a shade that stays sky-blue (blue at least 0.2 over red), a haze that never goes grey, the ambient from the side and from below changing smoothly, the moonlit slope never darker than under the old high moon, the moon's rise, drift and set
- `SkyDomeTests.cs` (Edit Mode, engine-free) - The sky: fog colour at the horizon, the disc where the light comes from, stars only at night, the disc moving without a jump and going down behind the mountains, a storm closing it all
- `ArtLibraryTests.cs` (Edit Mode, engine-free) - Every model and variant: sound triangles facing outward, sizes that match the prefab's collider, grind lines kept, pickups inside their triggers, the pinned `ArtKind` order
- `GroundScatterTests.cs` (Edit Mode, engine-free) - Ground cover: the same chunk is the same every time, everything sits on the snow, reserved ground is left bare, triangle budget per chunk
- `Logic/ArtListsTests.cs` (Edit Mode, engine-free) - The lists a chunk's models borrow: the same ground comes out of used lists, two models never share one, and what waits stays within its limits
- `GameModeSimTests.cs` (Edit Mode, engine-free) - Avalanche boulders and Storm gusts: fairness, warnings, determinism
- `ProgressTests.cs` (Edit Mode, engine-free) - Bests, totals and unlocks recorded for a run; `DifficultyTests.cs`, `DifficultyTextTests.cs`, `LeaderboardRulesTests.cs`, `GameModesTests.cs` - what is kept for each difficulty and what a mode has
- `RunScoreTests.cs` (Edit Mode, engine-free) - Total run score and its multipliers: no-crash streak, average speed, ten coins
- `CosmeticsTests.cs` (Edit Mode, engine-free) - Sasquatch skins, board trails, rider outfits and toy colours: unlock distances, stepping through the unlocked ones, fallback for a locked or unknown choice
- `AudioSynthTests.cs` (Edit Mode, engine-free) - Every synthesized sound: level, length, clean ends, seamless loops
- `PitchLadderTests.cs` (Edit Mode, engine-free) - Coin and combo pitch steps stay in key, and match the notes the synth plays
- `TerrainStreamingTests.cs` - Chunk loading/unloading, and the mountain being rebuilt for a new run
- `ErrorRecoveryTests.cs` - Safe execution and recovery
- `ColliderMeshTests.cs` - Every collider mesh down a whole cycle is one a built player can use
- `MenuReturnTests.cs` - Going back to the title resets the rider to the start line without starting or re-recording a run
- `CosmeticsApplyTests.cs` - The skin and trail picked in Settings reach the Sasquatch and the board; a locked choice shows as the default
- `ThrowProjectileTests.cs` - A snowball thrown at a target in the physics scene reaches it, calls `OnShot` once and is reported once as a hit; a target moved by its transform is met where it is
- `ShotPaidTests.cs` - A landed shot reports whether the target it hit paid, whatever else paid in the same frame
- `ChaseViewTests.cs` - The chase boom pulls in before a solid trunk on Default but not for a trigger or the rider; the head and torso hide exactly while the camera is at the head, through each glide
- `HudHazardTests.cs` - A crevasse warning keeps its side of the HUD against a gust called after it, takes the side from a gust, and gives it up once it lapses
- `RiderPreviewLightingTests.cs` - At night the settings turntable is lit by its own stage, and around its draw the world's lighting is exactly as it was; under a trilight ambient or the runs' ambient probe the preview is filled from every side, and the world gets its three colours or its probe back
- `SasquatchBreathTests.cs` - The Sasquatch's breathing fades out once the rider drops into a crevasse, and stops for good at a catch, which is followed by one meal (`CatchMealTests.cs`, engine-free: the bites)
- `ButtonSequenceTests.cs`, `SecretSoundsTests.cs`, `SecretsSecrecyTests.cs`, `PeelRulesTests.cs`, `SlipRulesTests.cs` (Edit Mode, engine-free), `SecretCodeInputTests.cs`, `SecretThrowTests.cs`, `PeelTests.cs` (Play Mode) - What the sequence brings, and that no text a player reads tells of it
- `SasquatchChaseTests.cs` - Chase AI behavior
- `RescuePlanTests.cs`, `RescueRunTests.cs`, `SledTowTests.cs`, `RescueTextTests.cs`, `RescueProgressTests.cs`, `RescueArtTests.cs` (Edit Mode, engine-free), `RescueModeTests.cs` (Play Mode) - Ski Rescue: where each skier lies and is taken, the rules of a run, the sled's path, the words, the bests, the models; a run in a scene
- `NpcZonesTests.cs`, `PatrolRulesTests.cs`, `PersonLooksTests.cs`, `PersonMindTests.cs`, `TownPeopleLayoutTests.cs`, `LodgePeopleLayoutTests.cs` (Edit Mode, engine-free), `SkiPatrolTests.cs`, `PeopleTests.cs` (Play Mode) - The riders in the high country, the patrol, and the people in town and in the lodge
- `RockfallFormationTests.cs`, `RockTumbleTests.cs`, `RollingRockArtTests.cs`, `AvalancheFollowersTests.cs` (Edit Mode, engine-free), `RollingRockBodiesTests.cs` (Play Mode) - The groups of rocks and the way past each, how they turn and look, and their pooled bodies
- `UiDifficultyTests.cs` (Play Mode) - Easy, Normal and Hard on the title, and the board and records that go with each
- `PlayerTrickScoringTests.cs` - Trick and combo system
- `SnowTrackTests.cs` - On a mountain built in code, the board's groove lies on the snow (no more than 3 cm above its collider) in one draw, breaks in the air and on a teleport and keeps what it laid; a crash leaves a sitzmark; a run start or the title clears every mark
- `BearChaseTests.cs` - A startled bear runs down the slope and the HUD's status follows it; a throw trips it once (a hit, no points); riding into it tags it once, for 2000
- `UiBearHudTests.cs` - "BEAR!" and "BEAR TAGGED!" come from the news, "GOT AWAY" shows on the meter before it goes, a new run starts with no meter, a bear's line never covers the Sasquatch's, nothing shows while paused
- `CourseMapTests.cs` (Edit Mode, engine-free) - The course: each section's span in its 15,736 m cycle, the grade and its exact integral (`Drop`), presence over the ramps, the couloir's gullies, walls and rock, the moguls on the grid's vertices, the tree line's lanes and trees, and salts that keep off each other's
- `SpinRulesTests.cs`, `BoardSpeedTests.cs`, `CrestPopTests.cs`, `MouseSpinTests.cs`, `RiderRelocationTests.cs`, `SpeedPerksTests.cs` (Edit Mode, engine-free) - Trick air, spin tiers and the short free air's carve-rate steer; top speed by grade; crest pops; the mouse's spin rate; where a fallen rider may stand; the gold skis' and Nitro's speed
- `TrickRulesTests.cs`, `RiderStanceTests.cs`, `BoardTrailTailTests.cs`, `PowerupHeightTests.cs`, `SkyPitchTests.cs`, `ThrowFrameOrderTests.cs`, `NpcBodyCacheTests.cs` (Edit Mode) - The trick data agrees with `SpinRules`, and the prefab and the scene with `SpinRate` and `FlipRate` (`TrickRatesTests.cs`); the side-on stance, switch and the throw's release point; the trail from the trailing end; coins 0.5 m and powerups 1.5 m over the drawn snow; `SkyDome.Pitch` turns as `Quaternion.Euler` does; a throw leaves in `LateUpdate` by the frame as drawn; the mugged mogul's body
- `AirAndRecoveryTests.cs` - On a simulated keyboard and mouse: any air spins and pays the tier it met and lands switch, a short free air steers at the carve rate while the mouse still looks, the steer spins once a take-off steer is let go, mouse X looks on the snow and spins in the air, a rider who wipes out beside a rock or is held up on something that is not snow is put on open snow and never uphill, and Nitro lets the top speed down by 10 km/h a second
- `CourseDressingTests.cs` / `CourseSceneTests.cs` - A tree-line chunk gets its trees and a trunk under each over the frames that build no chunk, a couloir chunk its rock, and a rock rolling at a rider in a Standard run is warned of and knocks them down / a scene built by `SceneInitializer` has the rockfall and the section banners, both handed the rider
- `MogulMugTests.cs`, `HudGoldSkisTests.cs`, `RiderGoldSkisTests.cs` - Riding into the business mogul mugs him once for the points and the skis (not passing high over him or far to one side), and he sits without skis; the HUD's GOLD SKIS tag shows with the skis and goes with the run or at the title; the skis are on the rider's back through a change of outfit
- `MusicFadeTests.cs` - A time-of-day change fades over 4 s, the chase over 1.5 s, and asking every frame for the same track never hurries a fade
- `ThrowAimTests.cs` (with `ViewProbe`) - With the F key from a rider on a bare mountain: a quick throw goes along the travel and lands where its strength says in either view, a look turned well away throws the way it looks, the cone picks and leads a runner but not one behind a wall, an aimed throw into the sky goes along the aim line, the ball shows in its first frame, and a look round drifts back
- `TerrainFeaturesTests.cs` (Edit Mode, engine-free) - Terrain feature math: spawn area, determinism, slopes, drop/chute footprints stay inside their cell/lane
- `ParkFeatureBuilderTests.cs` (Edit Mode) - Kicker/box builders, grind surface math, reservations, the log ramp built to its own size, piece weights summing to 1 in every tier, kickers landing clear of cabins and lodges, the forest and ground items keeping off the snow a park line is ridden along
- `StructureBuilderTests.cs` (Edit Mode) - A cabin is a drift to ride and boxes to crash into, a lodge only boxes to crash into, a log ramp a kicker with logs drawn on its deck; a lodge's plinth reaches the snow on a cross-fall and a cabin's over a dip under its eave, and a cabin whose eave reaches into the next chunk is seated from the height carried over the rollers
- `EnvironmentAmbientTests.cs` (Edit Mode) - The ambient probe gives each direction its colour, Unity's own `Evaluate` reads it as `AmbientGradient` does, and the flat probe is one colour from every side
- `ToyEventsTests.cs` (Edit Mode) - Every listener hears a landed shot even when one before it throws, one that unsubscribed hears no more, and raising `ShotLandedAt` and `Shouted` makes no garbage
- `GearLookTests.cs`, `GearPicturesTests.cs`, `GearSettingsTests.cs`, `RiderWardrobeTests.cs`, `HatBounceTests.cs` (Edit Mode) - One material a surface, changed in place; pictures kept, and held in memory where they cannot be; every outfit in every hat, and the Classic rider in all 64 pairs of jacket and pants, within 54 renderers and 11,700 triangles, goggles, gloves and hair included (`ClothesArtTests.cs`, `ClothesPaintTests.cs` have the clothes themselves); a hat still after a relocation
- `UiGearPageTests.cs`, `RiderPreviewViewsTests.cs` - The gear pages by keys, pad and finger, the picture button's arming, fingers lost with the focus / the preview's views
- `IncludedShadersTests.cs`, `SnowGroundTests.cs`, `SnowLightTests.cs`, `RunClockOrderTests.cs`, `GhostRiderTests.cs` (Edit Mode); `ViewSurfaceTests.cs`, `SnowDustTests.cs`, `CragTests.cs`, `GhostRaceTests.cs` - The shaders only code asks for are in the build with one variant; the snow's material and its light; the clock runs after the rider; the ghost's mesh and the light over it; the view's surface, the dust, the crags and the race in a scene
- `StyleMeterTests.cs`, `HighScoreAchievementsTests.cs`, `AchievementGoalsTests.cs`, `HudLinesTests.cs` (Edit Mode, engine-free), `HighScoreTests.cs`, `HudNewsTests.cs` (Play Mode) - Smooth tricks; the high scores; a goal for every achievement; the last trick's row, the ride's news and the pop-up
- `JumpGapLayoutTests.cs`, `JumpGapLookTests.cs`, `JumpGapWatchTests.cs` (Edit Mode, engine-free), `JumpGapTests.cs` (Play Mode) - The gaps and their ramps, how they look, what counts as cleared, and one jumped in a scene
- `JumpGapLandingTests.cs`, `MineMountainTests.cs`, `SummitLayoutTests.cs`, `SummitArtTests.cs`, `SummitPeopleLayoutTests.cs`, `LiftAdviceTests.cs`, `AdviceClockTests.cs`, `SchrundTests.cs`, `MoraineTests.cs`, `ScreeLayoutTests.cs`, `MountainTermArtTests.cs`, `VerglasTests.cs`, `Glossary*Tests.cs`, `SteadyDepthTests.cs` (Edit Mode), `SummitTests.cs`, `SteadyDepthPlayTests.cs`, `UiGlossaryPageTests.cs` (Play Mode) - The start, the landings, the mine's mountain, the mountain features, the guide and the depth
- `SignGapTests.cs` (Edit Mode, engine-free) - Lettering and marks stand `PropArt.DecalLift` off what is behind them: a new kind of sign belongs in its lists (`ArtProbe.LeastGap` does the measuring)
- `SkiJumpLayoutTests.cs`, `SkiJumpArtTests.cs`, `SkiJumpBoardTests.cs` (Edit Mode, engine-free), `SkiJumpTests.cs` (Play Mode) - The ski jump's place and shape, models, and the board's words and lamps; the tracks, the rails and a jump in a scene
- `SnowTunnelThroughTests.cs` (Edit Mode, engine-free) - The tunnels through the couloir's ridges: where they are, the hollow free of snow and rock, the lid, the hoods, what keeps clear, and the chase through
- `MooseMindTests.cs`, `MooseRulesTests.cs`, `MooseScheduleTests.cs`, `OwlLogicTests.cs`, `OwlArtTests.cs`, `SpottingTests.cs` (Edit Mode, engine-free), `MooseTests.cs`, `OwlTests.cs` (Play Mode) - The moose, the owls, and which kinds of animal count as seen
- `SnowWritingTests.cs`, `SnowTunnelDotTests.cs`, `DogRulesTests.cs` (Edit Mode, engine-free), `SnowWritingSceneTests.cs` (Play Mode) - A secret (`SnowWriting`): where the two thanks lie and that nothing grows on them, the dot and its name, the dog; and each of them on real chunks. `DogStoryTests.cs` (engine-free): Chris and his rug in every lodge, what he says and when
- `SprayPaintTests.cs`, `SprayBoardsTests.cs`, `NeedleColoursTests.cs` (Edit Mode, engine-free), `NeedleMaterialTests.cs`, `RiderArmsTests.cs` (Edit Mode) - The sprayed lime and boards, the needles' picture and material, and the rider's arms in the air and in a throw
- `CritterCamouflageTests.cs` (Edit Mode) - A bear built in code takes on the snow in every part but its dark eyes, nose and claws (half-way, then swapped to the snow's material), and its renderer keeps no property block at rest or fully hidden
- `Logic/` (Edit Mode, engine-free) - The toy-box rules, by area: outfits (`RiderGearTests`, `VoiceOutfitTests`), throwing and target points (`Throw*Tests`, `TargetScoringTests`), props and the neighbouring chunks' prop squares (`Prop*Tests`, `NeighbourPropSquaresTests`), NPC riders (`Npc*Tests`), runs, cliffs and the glacier (`Run*Tests`, `Cliff*Tests`, `Glacier*Tests`, `Crevasse*Tests`), the cabins, lodges and log ramp (`StructureLayoutTests`, `StructureArtTests`), the forest bands, thickets and scattered trees' kinds (`ForestLayoutTests`, `ForestArtTests`, `TreeMixTests`), the ground items (`GroundItemsLayoutTests`, `GroundItemsArtTests`), the ground's tint and relief (`GroundTintTests`, `ReliefTests`), the foothills (`SkyFoothillsTests`), the far mountains (`SkyRangesTests`), the moon (`SkyMoonTests`), stars, Milky Way and villages (`SkyNightLightsTests`), the weather (`WeatherRulesTests`; `WeatherTests` in Play Mode), the hills (`HillLayoutTests`), the river's wood (`IceRiverWoodTests`), the avalanche's wall and burial (`AvalancheFrontTests`, `SnowWallTests`, `SnowballFlightTests`, `BurialSceneTests`, `AvalancheTextTests`; `AvalancheWallTests` in Play Mode), the ambient probe (`AmbientGradientTests`), the chase view's slope (`ChaseSlopeTests`), voices (`Voice*Tests`), toy sounds (`AudioToyCueTests`), world labels, toy sprites and wording (`UiLabel*Tests`, `UiToy*Tests`), the marks in the snow, the snow as drawn and every segment's clearance over the rollers (`Track*Tests`, `TrackChordTests`, `FootfallTests`, `TerrainSurfaceTests`), the animals' bodies, rules and schedules (`Critter*Tests`, `WildlifeArtTests`, `WildlifeRulesTests`, `Bird*Tests`, `Elk*Tests`, `Fox*Tests`, `Bear*Tests`), their sounds (`AudioWildlifeTests`), the bear meter and the animals' wording (`UiBearMeterTests`, `UiWildlifeWordingTests`) and their achievements (`AchievementWildlifeTests`); the course's coin trails, banners, rockfall and tree line (`CoinTrailsTests`, `CourseBannerTests`, `AnnounceRulesTests`, `RockfallSimTests`, `TreeLineArtTests`), the rider's body (`RiderBodyArtTests`), the business mogul (`MogulRulesTests`, `UiMogulWordingTests`, `MogulAchievementsTests`), the day's loop and music (`DayCycleTests`, `PhaseBannerTests`, `MusicChoiceTests`), quick throws and the view (`QuickAimTests`, `ThrowChargeTests`, `SpeedFovTests`), the chase's balance on steep snow (`ChaseBalanceTests`) and the phone HUD (`PhoneLayoutTests`)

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
  Configuration, Procedural, Progression, Rendering, Art, Toys, Throwing, Props, Npc, Town,
  Tracks, Wildlife, Lake, Lake.Curling; a `Logic/` folder shares its parent's namespace)
- `Shredsquatch.Editor` - Editor-only tools, depends on Shredsquatch
- `Shredsquatch.Tests.PlayMode` / `Shredsquatch.Tests.Editor` - Tests

Runtime code is deliberately one assembly because the gameplay systems are
mutually dependent (GameFeedback <-> Player/Tricks/Powerups, Player <->
Tricks), which per-feature assemblies cannot express.

### Key Systems
| Class | Purpose |
|-------|---------|
| `GameManager` | Central state machine, run statistics, run recording. Runs at order 5, after everything that moves the rider: whatever moves the rider must run below 5, and `RunMetres` in `LateUpdate` is then this frame's. `StartRun(mode, difficulty)`; `CurrentDifficulty` is set before `OnRunStarted` |
| `SceneInitializer` | Wires the scene and creates the code-built systems (audio, HUD, menus, progression, environment, modes, world labels, NPC riders, props, the animals' `WildlifeDirector` "Wildlife", the `SnowTrackSystem` "SnowTracks", rider preview, the couloir's `CouloirRockfall` and the section banners' `CourseAnnouncer`, both handed the player, the `CourseOriginShifter`, the `FrameRateLimiter`, the `FpsCounter`, the `SweatBonus`, `ViewSurface`, `SnowDust`, `GhostRace`, `RescueDirector`, `TownFires`, the `PeopleDirector` "People", the `LakeLifeDirector` "LakeLife" and the `CurlingDirector`, the last two handed the player and the terrain); adds `ProjectileThrower`, `CrevasseWatcher`, `RideSwitcher` and `ThinIceWatcher` to the player; gives the wildlife director and the snow tracks the player and the terrain (`SetPlayer`, `SetTerrain`), and the wildlife director and the lake's skaters the Sasquatch once it spawns (`SetSasquatch`) |
| `PlayerController` | Orchestrates physics, input, jumping, crashing. As a wipeout ends, `StandOnOpenSnow` moves a rider who is off the mountain's own snow, within `RiderRelocation.Reach` (1.5 m) of a solid or on a couloir wall to open snow downhill or beside them, never uphill (`OpenSnow.TryFind`: a gully floor in the couloir, a clear line in the tree line), else to the last open snow ridden over; a watchdog does the same, at recovery speed, for a rider held up on something that is not snow for `HeldUpSeconds` (1 s). In a building `IndoorRescue` watches instead (less than 1 m of the way in 4 s) and on the mountain `OutdoorRescue` (less than 1 m in 3 s while the board shows speed or pushes on something; the spot comes from `SnowAhead`, always further down), both with `PacingWatch` for one who goes to and fro and gets no further down; `FallGuard` puts back one who is 150 m below the last ground ridden and under the snow (depth alone would catch a long flight off a cliff). `RelocateTo` moves the rider without a motion reset |
| `SnowboardPhysics` | Gravity-driven descent, carving, momentum. The top speed follows the grade ridden (`BoardSpeed`: 120 km/h to the 0.15 grade, about 126 on 0.23, at most 1.15 times), times the speed scales `PowerupManager` sets (`SetSpeedScale`, `SpeedSource.GoldSkis` and `Nitro`, from `SpeedPerks`), never past 1.5 times (180 km/h), falling at most 10 km/h a second (`SpeedSource.Tow` is the rescue sled's 0.9); a crest or a mogul at 45 km/h or more pops the board off the snow (`CrestPop`, `PoppedFlight`). `Launched` is true from a jump or a lip to the landing. A jump leaves by the height it should reach over the slope (`ApplyJumpForce(force, slopeFall)`, `SlopeRise`, which casts a ray, so read it once a launch), so `IsRising` can be true with the velocity's y below zero. On a `RoofDeck` with a bounce it lands and goes up again (`BounceRules`). `Ride` is what is ridden (`RideProfile`). The storm works on it through `ExternalVelocity` (a push) and `ExternalTurn` (a share of the board's full-steer turn that swings the nose, with no lean); a snow belt adds speed of its own (`OnBelt`, `BeltPush`), which is no `SpeedSource`; `BounceOff`, `HopOver`, `Shove` and `SlipOff` are what a fence, somebody on skates or a lost rail does to the rider |
| `TrickController` | Trick execution, combo tracking. Any air is trick air (`SpinRules`: off the snow after a launch, or for `AirGrace`, 0.12 s); a spin pays the best tier its airtime met. The steer spins in the air once a take-off steer is let go, unless it was pushed for the jump (`TakeoffPresses`, `JumpWasLetGo`; off a rail only with the release itself), and the mouse too on a desktop (`MouseSpin`, a rate). `FullSpinAir` is true in a launched air at once and in any other air from `SpinRules.SteerAirGrace` (0.2 s); before that the steer turns the rider at `HopSteerShare` (the carve rate, 100 of 270° a second), the mouse looks round and the touch stick steers (`PlayerInput.MouseSpinning`, `TouchControls`). Air spins turn the body at `SpinRate` (270° a second), flips at `FlipRate` (300°); the prefab and the scene carry both numbers (`TrickRatesTests`). Flips and rodeos run through `FlipRules.Step`, `LandingJudge` grades every landing (`OnLanded(LandingResult)`, `LastGrade`); on Easy `LandingSettle` turns the rider upright over the last 0.35 s and no grade is a wipeout and `ComboRules` decides what links. `StyleMeter` is fed the real yaw and pitch of every frame and rests while Easy settles the rider: any new start or end of an air must reset it. `Last` and `OnTrickScored` tell of a trick (`LastTrick`) once its points are in the run's score; `RailGrindController` reports grinds through `NoteGrind`, and `LinkGrind` makes one of 9 m or more a link of the combo. `MoveMemory` holds the run's last 8 moves (`TrickMove`), whatever the combo did |
| `JumpController` / `JumpRules` | Jumps, by how long the button is held, and ramp launches / how high: a hop of 1.25 m over the slope up to 0.15 s, then rising to 3 m at 1.5 s (4.5 m off a box), measured from the slope, so the grade ridden makes no difference. `ChargeProgress` is `JumpRules.Share`, `OnChargeFull` the soft tick; no bar shows it, the rider's crouch does. A jump released during a mogul hop or a crest pop (`SnowboardPhysics.PoppedFlight`) waits up to `HopJumpWait` (0.35 s) for the board to touch down, then jumps; a hold may start in such an air, and on the snow whenever jump is held and none is running. In a takeoff zone (`RampZone`, `TakeoffRules`) a release waits for the lip, and the HUD's JUMP! turns gold while letting go would be a PERFECT POP |
| `AirMercy` / `RoofDeck` / `RidableTop` | What is met in the air on Easy brushes past instead of crashing (`SnowboardPhysics.GlancePast`) / marks a collider as a roof to land on, with its bounce / marks the solid under one, whose top is a landing and whose sides crash |
| `RiderAnimator` | Builds the rider's body, dresses it in the chosen outfit (again on `GameSettings.Changed`) and poses it every frame, aiming and throwing included (owns the board's pose); while the camera is in or right by the head (`FirstPersonCamera.CameraAtHead`), the head and torso only cast shadows. Hangs the gold skis on the back while the run holds them (`PowerupManager.OnGoldSkis`, `HasGoldSkis`; in first person only their shadow) |
| `RiderPoseSolver` | Pure pose math for every movement and trick (`RiderPose.cs`). The rider stands side-on: regular with the left foot forward, the chest turned 60° and the hips 80° toward the toe edge, boots in bindings turned 12°; switch, after a landed half turn, is the mirror image. After a heading snap the body and board keep their place and the first-person view glides round in about 0.5 s. `RiderPose.ElbowHintLeft`/`Right` say which way the elbows bend (`ElbowHint`: a low hand's hangs behind it, a raised one's stands out at the side): whatever moves a hand afterwards sets the hint too. First person lifts the air, brake and rail hands into view (`_inView`) |
| `ThrowSwing` | The overarm throw's path for `RiderPoseSolver` and `BikePoseSolver`: `Ready` (drawn, or in view in first person), `Hand`, `Lean`, `Pull`. The ball leaves at the start of the swing, so the whip must stay within 2-3 frames, and `Duration` under `ThrowTuning.SnowballInterval` |
| `RiderBody` / `RiderOutfit` | Plain classes: the rider's body, built from `RiderBodyArt`, with a socket for each piece of gear / dresses it in a `RiderGearArt` outfit and the player's board, bindings, boots and hat, by layer (`RiderLayer`: Body, Face, Hat, Clothes, Eyewear, Hair); picked goggles, gloves and hair (`RiderExtras`) go on where `TakesExtras`, and gloves hide the body's mittens (`SetHandsVisible`); the Classic outfit also wears the picked jacket and pants (`RiderBody.SetGarment`). `RiderOutfit.GearChanged` says whether there is something to put on; shared by `RiderAnimator` and `RiderPreview` |
| `RideProfile` / `RideSwitcher` | What sets one ride apart from the other, as shares of the board's numbers. The board is 1 everywhere; the snow bike turns at 0.88, leans less, jumps 0.88 as high (a tap's hop is the same), spins 210° and flips 260° a second, forgives more in a landing, a bump (14 km/h) and against a wall (45 km/h), has no switch, and is never faster / puts the rider on it: `Swap()` before a run, at the title and in the shop. `GearSettings.Ride` is only what the player picked, which `Gear.ResolveRide` checks against what is owned: ask `SnowboardPhysics.Ride` |
| `SnowBikeArt` / `BikePoseSolver` / `BikeRig` / `BikeThrow` | The bike's model (`BikeRig` turns its bars and skis) / the rider's pose on it, in `BikePose.cs`, where + leans right and a rail's `Balance` is + to the left / how it is thrown in a wipeout and comes back. `BoardTracks` draws its narrow line and a second stroke for the boot's little ski (`TrackProfile.Bike`, `FootSki`), and `PreviewView.Bike` shows it on the RIDE page |
| `BikeMat` / `BikeShopRules` / `BikeShopVisit` | The bike shop's mat in the lodge's court, which asks `GameManager.VisitBikeShop` / the price (1,000 coins) and who can pay it / when it speaks up: once a visit to a rider without the bike, and to an owner only when they stop on the mat. See What Is Ridden |
| `RiderBodyArt` | Engine-free smooth, rounded rider body: 6,032 triangles in the same 14 parts and sockets as before (`RiderBodyArtTests`). Every outfit's gear is fitted to it; outfits are matte except lenses, helmets, metal and the board, and the toy plastic's smoothness is 0.35 |
| `RiderGearArt` | Engine-free outfits, one per `RiderLook` (the same names and order as `RiderSkinType`): body colours and gear models |
| `RiderClothes` / `ClothesArt` / `ClothesPaint` | Engine-free jackets and pants of the Classic rider: which body parts a `RiderGarment` replaces / their shapes (at most 4,700 triangles for a jacket and pants together) / their patterns, a mask that is dyed with the two picked colours |
| `RiderPreview` | The settings and gear pages' turntable of the chosen outfit (`PreviewView`: Rider, Board, Feet, Head, Face, Clothes, Bike, Hair, Hands; the close views show Classic for the Toy Soldier, and Clothes always does), rendered to a texture only while the page shows it; its stage is lit by its own lamps alone at any hour, with a key light that every quality level draws. For its draw it swaps the runs' ambient probe for a flat one of its own (`EnvironmentController.FlatProbe`) and then puts the world's back |
| `StageLighting` | Plain class: the light of a small stage far under the world (key, rim, daylight fill) for its own camera's draws only; shared by `RiderPreview` and `CastStage` |
| `CastStage` | Takes the snapshots of the credits' cast, one figure at a time, with a camera, bodies and textures of its own that go with it |
| `FirstPersonCamera` | The rider's view: from their eyes, or the chase view behind them (the view key; kept in `GameSettings.ThirdPerson`); aiming narrows it, and in the chase view moves it over the right shoulder. `SetTowing` goes to the chase view for as long as a sled is behind the rider and leaves the saved setting alone; the view key still works. `SetStage` and `ClearStage` lend the camera to a scene of its own (the curling). The chase view leans with the slope of the line ridden (`ChaseSlope`), and its boom keeps out of the snow, trees, rocks and ramps. The look drifts back to straight ahead after `FirstPersonRecentreDelay` (1.5 s) without look input in first person, 1.2 s in the chase view and 0.5 s on touch, at the same rate, never while aiming (`LookYaw`, `SetLook`). The view widens with speed up to 180 km/h and no further, 82.5° (`SpeedFov`). `.LookBack.cs`: the look-back key (`LookBackTurn`) and what the calm camera (`GameSettings.CalmCamera`) leaves out. `.Catch.cs`: `BeginCatch` stages the shot of a catch (`CatchShot`), ended by `ClearStage` or `ResetRotation`; meanwhile `SnowboardPhysics.ComeDown` and `CrashHandler.FinishFall` bring the rider to rest. Until the player picks a view, `GameSettings.DefaultThirdPerson` decides (an upright phone starts in chase) |
| `ProjectileThrower` / `ThrowTuning` | The rider's throwing arm (snowballs, or pellets in the toy soldier's colour that keep firing while held). A snowball leaves on the release (`ThrowCharge`: the button and THROW by how long they are held, full after 0.45 s; the trigger by its pull too), or by itself at full, from 17 to 38 m/s. A quick throw goes along the rider's travel to a mark by its strength (`QuickAim.SnowballMark`: 8 m ahead for a tap, 48 m for a full one at rest, further at speed; pellets `PelletMark`, 1 m over the snow), or the way the view looks once it is turned `QuickAim.LookAwayDegrees` (60°) away, and a cone along that line (10° and 1.5-8 m either side, 2-70 m, the Sasquatch to 120 m, and no further than 6 m past the mark for a weak throw) steers it onto a target, steady and led (`QuickAim`). An aimed throw goes through the middle of the screen, along the aim line when nothing in reach is there (`Ballistics.SolveAimed`, `LaunchAlong`; `SolveLaunch` keeps its 45° fallback for `ThrowAt`). Either leads the Sasquatch, an NPC rider or a running animal over the snow ahead (`Ballistics.LeadOverSnow`, which over a brow keeps the throw its own radius and `SnowClearanceMargin` above the snow). Throws leave in `LateUpdate`, after the rider and the view are placed, from the hand (in first person at least 0.6 m ahead of the eyes); `LastThrow` records the last (`ThrowKind`, `ThrowRecord`). Crosshair, a fixed pool of throws swept with sphere casts / its numbers |
| `IShotTarget` / `IMovingTarget` / `ShotInfo` / `ToyEvents` | The toy-box contracts in `Toys/`: what a thing that reacts to hits implements, what a moving one adds so the aim leads it (its `Velocity`, how it goes on from where it is, and `GoesLikeABoard` for one the slope slows as it slows a board: the running bear), what a hit carries, and the static `Shouted` and `ShotLandedAt` events |
| `SasquatchAI` / `ChaseCycle` / `ChaseRules` | NavMesh pathfinding, rubber-band chase; its pace grows with the distance and with each new one. `ChaseCycle` is the engine-free cycle: hunting, escaped (1000 m clear), given up (10 minutes), waiting for the next: always 60 s after it gave up (`ChaseRules.GiveUpRestSeconds`), 60-120 s after an escape (30-60 on Hard). On the lake's ice it runs at 0.9 of its pace (`ChaseRules.Footing`). `ChaseTuning.For(difficulty)` holds what differs on Easy and Hard (paces, how near it starts and comes back, when it lets go), and `ChaseRules`, `ChaseCycle`, `LodgeVisit` and `StuckWatch` take one; Normal is the plain rules. On Easy `ChaseRules.Leashed` (`ChaseTuning.LeashGap`) holds it 60 to 340 m behind a rider who is up, not braking and going at least 8 m/s down the course; it never makes it faster, and that time counts neither toward a give-up nor as a close call (`IsLeashed`, `CloseCallWatch`). Hard never gives up, is quicker further back and a little slower right behind the rider, and `ChaseGaps` gives its bar other marks; `StuckWatch` puts a stuck one back behind the rider; news goes out on `ChaseEvents`. Every 10 km (`KmPerStep`) is a step: its own pace grows 7% (`StepScale`, all of it felt only when the rider is down), the ceiling on its pace behind a rider who is up grows 0.5% (`CeilingStep`), and its top pace goes from 44 to 58 m/s (`TopPace(km)`). A flawless tuck has only about a tenth to spare, so change the ceiling with `ChaseLongRunTests` open. It leaps off lips and up steps it cannot climb (`SasquatchLeap`), keeps to the rider's gully (`GullyChase`), and waits outside a building and comes back 450-600 m behind the way out (250-300 on Hard) (`LodgeVisit`, `SasquatchAI.Indoors.cs`). It goes round crags, A-frames and fishing shacks (`TryWayRound` of each layout), and `HoldAtLeast(gap)` sends it back up the hill after a game of curling. A throw's hit stuns it for 1 s ("DAZED!", 500), then hits do nothing for 3 s (`Stun`, `StunWindow`, `Constants.Targets`) |
| `CrashHandler` / `WipeoutTimeline` / `WipeoutRules` / `WallRules` | The wipeout: a sliding tumble (`SnowboardPhysics` carries the body), a beat lying still, an automatic get-up, then 35 km/h and 1.5 s invincible. `Knockdown`, `LandingCrash`, `HitFence` and `Dunk` (through thin ice, `WipeoutCause.Dunk`: the rider sinks and comes up elsewhere) are the ways in; `Bump` only takes speed, and `Shield` gives the 1.5 s without a fall. A solid marked `LodgeWall` is judged by the speed straight into it alone (`WallRules`): over 40 km/h (45 on the snow bike) is a wipeout, less slides the rider along it, and up to 20 km/h into it costs no speed. On a solid marked `RidableTop` the top is a landing |
| `FenceSolids` / `FenceBoxes` / `BounceFence` / `BounceFenceRules` | The one way a fence or a rail's side becomes solid: box colliders under a root marked `BounceFence` / where the boxes go under a line / the marker, with its `FenceMaterial` / what a hit comes to, by the speed straight into it alone: a wreck from 55, 40 or 35 km/h (Easy, Normal, Hard), a bounce off below that, and under 4 km/h the rider only leans on it. A rider who comes down on one clips it and goes over (10 km/h off), and one who meets its end below the wreck speed is sent past it on the nearer side |
| `CarveRules` | The deep carve, for as long as the bumper is held (`CarveHeld`; a tap still carves a moment, and letting go eases out: `CarveEnd.Released`), and the pull of a long hard turn, stepped by `SnowboardPhysics` (`CarveDepth`, `DeepCarving`) |
| `TownLayout` / `TownBuilder` / `TownArt` / `CarArt` | Hollypine: placement from the seed, built over idle frames in tiers under a triangle budget, and its models. `TownTraffic` with `TrafficSim` drives the cars, vans and plows; news on `TrafficEvents`. A `RoofRamp` at the top of a block leads up to the shops' roofs (`TownLayout.RoofRampSide`). The cars' tops are ridden, parked (`CarDeck`, in "TownCars") or moving |
| `TownAlley` / `BarrelFire` / `TownFires` | What stands in the back alleys, with a 13 m lane always clear, planned block by block / the flames, one soft mesh / draws the nearest 6 fires (4 light) within 90 m. `TownArt.Alley.cs` holds one description of each thing for drawing it, landing on it and running into it (`AlleyPart`) |
| `LiftLayout` / `LiftDirector` / `LiftPath` / `LiftArt` | Chairlifts and gondolas: placement, building tower by tower near the rider (from the first tower in reach), the cable's curve, the models; news on `LiftEvents`. A chairlift is 500 m to 2.6 km long, in run segments 2 to 17, in pieces of up to 7 segments with spans of at most 150 m and never over a snowed-in cabin; a gondola comes down up to 2,000 m to the first town and 1,200 m to the others. The director takes down, a few at a time, what is over 600 m behind |
| `SlalomLayout` / `SlalomDirector` / `SlalomJudge` | Slalom courses: placement, gates, scoring; news on `SlalomEvents` |
| `SasquatchAnimator` / `SasquatchGait` | Sasquatch body, run cycle, roar, lunge; a print in the snow at each footfall (`SasquatchGait.Phase`) |
| `SasquatchBodyArt` / `SasquatchCoat` | Engine-free: the Sasquatch's body (16 pieces, at most 11,000 triangles) and a painted coat for each skin. `SasquatchLook` caches them, `SasquatchStance` places the pieces, `SasquatchFury` is how its anger looks |
| `ModelBuilder` / `ArtLibrary` | Engine-free low-poly model building / the models for every prefab kind |
| `ArtMeshFactory` / `ModelArt` | Turn a model into shared meshes and materials / swap a prefab's placeholder shapes for its model |
| `GroundScatter` / `GroundDetail` | Where drifts, grass, pebbles and twigs go in a chunk / the objects that show them near the camera |
| `Cosmetics` | Engine-free table of Sasquatch skins, board trails, rider outfits and toy colours: names, colours, unlock distances (outfits and toy colours are free), stepping through the unlocked ones |
| `SasquatchSkinManager` | Has the Sasquatch wear the skin chosen in Settings (`SasquatchAnimator.Wear`) |
| `Gear` / `GearSettings` / `GearLook` | The table of board designs, hats and colours / what is picked, saved by number, with its own `Changed` (raised every frame of a colour drag, so do no work there that dresses anybody) / one owned material a surface, shared by the rider and the preview and changed in place. `TryGetSurface` finds the surface from a part's name, and only for `BoardArt`, `BindingArt`, `BootArt`, `HatArt`, `ClothesArt`, `GoggleArt`, `GloveArt` and `HairArt`; `SetCloth` gives the last three the cloth of the model worn. Boards are stepped with `Gear.Step` (ALIBI is out of sight: the third left in a row at the first design), everything else with `Next` |
| `BoardGraphics` / `BoardPicture` / `GearPictures` / `BoardFit` | Paints a design on a face, 256 x 1280, no image files / decodes the player's picture / keeps it (`GearFiles`: `Boards/Mine/top.jpg`, `base.jpg`) / how it lies on the face |
| `PicturePicker` / `PicturePicker.jslib` | Finds a picture (`IPictureSource`: the browser; the `Boards` folder in other builds; a file window in the Editor). A browser opens its file window only inside the press itself, so the page is told beforehand where the button is (`PictureArm`); re-arm it when the layout moves, and disarm it on leaving the page |
| `HatArt` / `HatBounce` / `HatSpring` | The hats / swings the pom and the braids after the pose; reset it when the rider is put down elsewhere, or it whips / the spring |
| `GoggleArt` / `GloveArt` / `HairArt` | 320, 420 (a hand) and 640 triangles; hair has at most 6 strands, parents first, one list a style |
| `HandGrip` | A right hand closed round something across the palm, its middle at `HeldY`, `HeldZ`. `GloveArt.Build(style, false, true)` and `RiderBodyArt.ClosedMitten` are the closed hands, `HandGrip.Close` rolls an outfit's own hand gear over, and `RiderOutfit.CloseHand` swaps them. A new held thing lies along X there; a new glove needs a closed form within the 420 triangles |
| `HairSwing` / `HairSpring` | Swings the strands / the springs. Step it after the pose with head and torso; call `OverTheBack` when clothes or skis change; reset it when the rider is put down elsewhere |
| `CapeArt` / `RiderCape` / `CapeSwing` | Scrooge's cape: the cloth / the one skinned mesh and where legs, seat and snow are / its four hinged panels |
| `HatHold` | When a rider whose hat would blow off holds it: from 75 km/h, until under 65 |
| `SecretCode` / `ButtonSequence` | The old button sequence is on until the game is closed, never saved / the matcher, fed by `GameFlowUI.Sequence.cs` before a page reads its own presses. While it is on `ProjectileThrower` throws `AmmoKind.Banana`, one on the snow calls `ToyEvents.DropPeel`, `SasquatchAI.Anger()` takes the daze's place, `BoardTrail` draws `GlitterTrail` (type 100, not in `Cosmetics.Trails`) and `WipeoutRules.Hasten` halves every wipeout. Nothing a player reads may tell of any of it: name objects neutrally |
| `PeelDirector` / `PeelRules` / `SlipRules` | Peels on the snow, three at most: whoever goes over one is sent into a `Slip` of their own (`CrashHandler`, `NpcDirector`, `LakeLifeDirector`, `TownTraffic`, `SasquatchAI`, the animals), which returns false when it does nothing to them, and the peel stays. The rider is let over one for `RiderAfter` (1.2 s), as a light throw that misses lands on their own way |
| `BoardTrail` / `TrailFx` / `TrailPath` / `TrailPainter` | Which trail, laid from under the board's nose while it is on the snow in a run above 10 km/h (added to the rider by `SceneInitializer`) / draws it, one mesh in one draw / where the board has been, never bridged over a jump / paints fire, bands or bolts along it. Lightning changes shape 12 times a second and its brightness by 12% at most: nothing may flash. The groove the board cuts in the snow is `BoardTracks` |
| `SnowDust` / `DustCloud` / `SnowDustRules` | The snow in the air, one mesh of 96 puffs (56 light) / their flight / the numbers. Raised by `BoardTracks` and `CrashHandler`; 60% while a trail is laid, and shrunk where it would cover too much of the view |
| `SoftTrailMaterial` / `SoftMeshView` | The material and the mesh the trails and the dust share (`Shredsquatch/Soft Trail`: covers and adds in one draw; without it they fall back to Sprites/Default) |
| `ViewSurface` / `ViewSharpness` / `ViewPlan` / `ViewGuard` | SMOOTH EDGES. In a browser the main camera draws into a 4-sample picture that `Shredsquatch/View` puts on the screen, as the page's own canvas is never smoothed; elsewhere only `allowMSAA` / sets the page's drawing ratio / how fine, 1 to 2 by pixel count / steps a slow phone down, never back up, and only outside a ride with no finger down |
| `TerrainGenerator` | Infinite procedural terrain with chunk streaming. The base noise falls by `CourseMap.Drop` and settles round the lodge (`CourseMap.SettleNoise`); ground scatter sits on the drawn snow (`SampleSurfaceHeight`). Its public heights (`GroundHeightAt` and the like) take and give world positions, `GroundSampler` takes a course z and gives a course height |
| `CourseMap` | The course as pure functions of course z (and the seed for the shapes): the bunny slope (to 600 m, grade 0.15), the main grade (0.23 from 1500 m), and from 9000 m a 15,736 m cycle of thirteen sections: `CourseSection.Town` (1200 m, 0.20), `Glacier` (1440 m, 0.23), `LightShow` (1024 m, 0.16), `Boulders` (1000 m, 0.22), `IceRiver` (2304 m, 0.20), `Lake` (1280 m, 0.04), `Couloir` (1400 m, 0.42), `TreeLine` (1400 m, 0.23), `Cliffs` (1200 m, 0.45), `TrickPark` (800 m, 0.20), `Lodge` (720 m, 0.08), `Resort` (768 m, 0.15) and `Moguls` (1200 m, 0.20). On the first lap the light show starts at 11,640 m, the ice river at 13,664, the lake at 15,968, the couloir at 17,248, the lodge at 22,048, the resort at 22,768 and the second town at 24,736. The day is one lap long (`DayCycle.DayKm`), so a section always has the same hour. All that is only a number, a name or a yes or no about a section stands in one table (`Rows`, a `SectionRow` with `SectionFlags` such as `NoScatter`, `NoProps`, `OwnGround`, `Treeless`): ask `HasFlag`, `HasFlagAt` or `AnyHasFlag`, never list sections by name. `OrderOf` gives the ride order; `SectionAt`, `SpanAt`, `Presence` (smoothstep ramps), `Grade` and its exact integral `Drop`, `SectionHeight` (the sections' own shapes) and `CellHole` (cells left out of the snow) the rest. Doubles throughout, so chunk edges agree bit for bit. `TerrainFeatureSettings.Sections` switches it off, `RollerGrowth` the rollers' growth with the grade (up to 1.53 times) The ground of a section settles to `NoiseMid`, so anything placed from the layouts alone (the river's ice) stands on `TerrainGenerator.SettledHeight` - `Drop`, never on -`Drop` |
| `CourseOrigin` / `CourseOriginShifter` / `CourseOriginMath` | How far the world has been moved back under the rider (`CourseZ`, `WorldZ`, `CourseY`, `WorldY`, `Shifted`) / moves it by steps of 4096 m once the rider is 4352 m out and riding quietly on the snow (`IsQuiet`), at 5376 m whatever they are doing / the engine-free steps. See World Space and Course Space |
| `SectionLayouts` | The sections that dress their own ground (`LightShowLayout`, `ResortLayout`, `BoulderFieldLayout`, `IceRiverLayout`, `LakeLayout`, `CliffSectionLayout`, `TrickParkLayout`, `LodgeLayout`), asked at once by `TerrainFeatures.IsReserved` and `BlocksPark`, the lifts, the pickups (`Blocks`), `OpenSnow` (`BlocksRider`) and `RailLineLayout` (`RailLines`, with the couloir's) |
| `BoulderCreeks` / `BoulderFieldLayout` / `BoulderRamp` | The boulder field: the narrow ice creeks between the rocks, some all the way down and some that end in a ramp / its rocks, ramps, log lines and coins / the ice ramps over the rocks. The creeks' banks are skinned over the 4 m grid (`BoulderCreekArt`); an `IceDeck` counts as full ice underfoot |
| `LakeLayout` / `LakeDressing` / `TerrainGenerator.Lake` | The frozen lake: where the thin ice, the safe line and everybody's places are / what is drawn about it / the builder. See The Frozen Lake |
| `ThinIceRules` / `ThinIceWatcher` / `ThinIceWater` | How long thin ice bears a rider: for ever from 25, 40 or 50 km/h (Easy, Normal, Hard, and 25 with a sled in tow), and below that 2.5, 1.2 or 0.8 s, with cracks in warning / asks it, and calls `CrashHandler.Dunk` when it goes / the hole and the splash |
| `LakeLifeDirector` / `LakeActor` / `HockeySim` / `HockeyRink` | The skaters and the hockey game, one set out at a time from the same ten bodies (six light) / one body / the game itself, engine-free and the same every time on one course / its rink |
| `CurlingDirector` / `CurlingGame` / `CurlingSim` / `CurlingSet` | The game of curling: finds the mat, pauses the run, moves the cameras and pays / its turns / its ice / its sheet and stones. See Curling |
| `CouloirProfile` / `CouloirFaces` / `CouloirSight` | A gully's cross-section: a zig-zag floor 30-40 m wide, stepped faces and a crest 55-72 m up / the rock hung on the faces, solid through a smooth guide wall 1.2 m in front of it, marked `LodgeWall` / hides the gullies the rider cannot see over the crests |
| `CliffTerraces` / `CliffSectionLayout` / `CliffField` | The cliff section's four lips (15-25 m high, 240 m apart, gentle landings below) / the lanes, channels, stands and coins between them / the solids beside the lanes |
| `SkiJumpLayout` / `SkiJumpSite` / `SkiJumpArt` / `SkiJumpBodies` / `TerrainGenerator.SkiJump` | One ski jump in every 512 m lane, on the jump lane of the cliffs' last lip, pure in seed, settings and place. Ask `TryNear` for its lip, table, K-point, board and outrun. `CliffTerraces` takes the hill's cut in through `SkiJumpLayout.Snow`; `CliffSectionLayout` answers for its reservation / what stands there and what is solid / the models / the colliders: the table is a deck, all else one `SoftWall`, the rails upright so that nobody climbs them / builds it with the cliffs' chunks |
| `SkiJumpDirector` / `SkiJumpLog` / `SkiJumpWords` / `SkiJumpScreen` / `SkiJumpFont` / `SkiJumpBoard` | Follows the rider; between the rails its iced tracks bring a board up to 118 km/h (`SkiJumpLayout.TracksPush`, `InTracks`; none while braking) and keep it in line (`SnowboardPhysics.HoldTrack`) / keeps the jump / the text / the lamps / the texture: all boards share one pair of pictures. The board only shows points, it never pays any |
| `JumpGapLayout` / `JumpGapLips` / `JumpGapArt` / `TerrainGenerator.JumpGaps` | Five gaps a lane and section, with names, and the open mountain's: it asks all the other layouts, so no placement may ask it / the few ramps built where there was nothing to jump from: `TerrainFeatures.IsReserved`, `IsReservedApartFromWalls` and `BlocksPark` ask it, so it must never ask those back / their models / the builder. Coin trails ask `IsReservedApartFromGaps` and `KeepsTrailOff`, as they run on over a ramp's run-in and landing; everything else scattered asks `IsReserved` |
| `JumpGapDirector` / `JumpGapWatch` / `JumpGapRules` / `JumpGapSparkle` | Looks for gaps every half second, seats the stars by raycast, pays through `AddBonusScore(ScoreSource.JumpGap)` and tells `RideNews` / follows one flight / points and forgiveness by difficulty / the stars, one `SoftMeshView` with no light |
| `JumpGapLanding` / `JumpGapLandingArt` | What stands past a ramp, placed by `JumpGapLips.Landings` / its shape. `JumpGapLandingKind` is append only, and what comes after Rail is solid. Who places something asks `JumpGapLips.BlocksLanding`; who steers past one asks `PastLanding` or `TryWayRound` (`NpcZones.TryGetLine` only with the course's settings); a rolling rock asks `StopsRock`. `JumpGapWatch.Step` gives `landedOn`, `JumpGap.LandingBonus` what it pays, `JumpGapRules.LandingRide` how far it must be ridden |
| `CliffStep` / `StepOutline` / `RockFaceArt` / `RockFaceBuilder` | The sheer step, one 4 m cell long, at the foot of every mountain cliff (88% of its height) and cornice drop (all of it) / the outline of a stepped edge in the snow / the jagged rock and snow cap hung on it / puts them in the scene over several frames |
| `TrickParkLayout` / `TrickParkShapes` / `TrickParkBuilder` / `TrickParkArt` | The trick park: every item's place from the course / the kickers', half pipe's and wallrides' shapes / their solids and zones / the models. Its long rails are one table (`LongRailAt`). The stumps behind the fences are laid for the wedge between two lanes; `BlocksStump` is for the avalanche and `TryWayRound` for the Sasquatch. `BonkBarrel` (Props) is the barrel. A chunk may have 240 colliders |
| `LodgePlan` / `LodgeLayout` / `LodgeFloor` / `LodgeBoxes` / `LodgeBuilder` / `LodgeHallArt` | The Alpine Lodge (the types and `CourseSection.Lodge` keep the short name): one building's parts in its own frame (mirrored left to right for some, `Side`; only the plan's add methods flip x) / the lodges in the course and what they reserve / the floor's height / its solids as boxes / the colliders, zones, decks and grind lines / the models |
| `IndoorZone` / `IndoorWatcher` / `IndoorFloor` | A box of a building with what is overhead (`IndoorKind`: open air, a high hall, a low room) / the one caller of `IndoorZone.Refresh`, once a frame / a clear bit of the same floor for a rider put back indoors. In a low room the view goes to first person: ask `FirstPersonCamera.ShowsChase` for the view as it is and `ThirdPerson` for the player's choice |
| `CoffeeMat` / `CoffeeRules` | The mat in front of the coffee bar, which asks `GameManager.BuyCoffee` once a visit / what a coffee costs and which one ends the game. See The Coffee and the Ending |
| `RailLineLayout` / `LongRailSupers` / `RailLineLooks` / `RailLineBuilder` | The long rails (80-120 m): where they run, a pure function of seed and position / which of them are about 250 m (235-262): 0.30 of the mountain's, 0.35 on the glacier and in the moguls, and one on every lane of the lake (`LakeLayout.RailLines`), each under a "250 M" gate (`RailGateArt`) / each look's height, bend, name and points (`CapFor(length)`) / a line's colliders, solid sides, grind line and model, drawn in two halves over 150 m. A whole rail in one grind pays 1,000 more, a 250 m one 2,500 and the achievement `WholeRail` (`RailGrindController.OnWholeRail`) |
| `RunStats` / `ScoreSource` / `RunCounter` | What a run has done / where each point came from / counts what the animals and the slaloms report. `GameManager.LiveRun` is the run while it is being ridden, else null: count into that |
| `FrameRateLimiter` / `FpsMeter` / `FpsCounter` | The only writer of `vSyncCount` and `targetFrameRate` (60, 120 or 240, `FrameRateRules`; in a browser through `WebPage.LimitFrames`, as Unity ignores both there) / counts frames over half a second / shows the count, bottom centre, on its own canvas (sorting order 40) |
| `SweatBonus` / `SweatSteps` | 2,000 points at every 10 km, with its announcement |
| `FirstSigns` / `SignSchedule` / `SignPrints` | The roars at 1/5 and 3/5 of `ChaseTuning.SpawnKm` and the footprints before each, laid where `SignAim` has the rider pass; the lines go through `TutorialPrompts.Tell` |
| `TerrainGenerator.Course` / `TreeLineArt` | Dresses a chunk's sections: the couloir's bare floor boulders (its rock walls are in `TerrainGenerator.Couloir.cs`), the tree line's trees with an upright trunk capsule under each (`Rock`, `Obstacles`), built over the frames that build no chunk, and the coin trails (`TerrainFeatures.CoinTrails`: 8 coins 10 m apart down the gullies and tunnels). `LightTreeLine` (the Low quality level, or `WebPage.TouchFirst`) takes the light tree line: 16,000 triangles a chunk instead of 24,000, drawn to 224 m, no canopy shadows / the tree line's conifers (18-28 m) and their light versions |
| `TerrainFeatures` | Pure world-space terrain shape terms (rollers, chutes, drops and cliffs that end in a sheer step; relief; the course's own sections). `IsReserved` and `BlocksPark` take in the cabins and lodges (`StructureLayout`), the sections' layouts (`SectionLayouts`), the long rails, the crags, the A-frames and the snow belts, and `HeightOffset` adds the relief last, with none on their ground (`StructureLayout.ReliefKeep`) |
| `TerrainFeatures.Relief` | The third terrain style, on the half of the slope the rollers leave: fall-line spurs and gullies (up to 5 m high, 176 m apart, wandering up to 24 m either way over 1400 m) and 2 m knolls, from 512 m down and at full strength by 900 m. Kept off the runs, chutes, drops, cliffs, cabins and lodges, the spawn and the glacier (`ReliefRoom`); a run keeps its snow level and ends up in a cut or on a shelf. With `TerrainFeatureSettings.Relief` off every other height is exactly what it was |
| `ParkFeatureBuilder` | Runtime kickers, boxes and ramp zones. The log ramp (`ParkPiece.LogRamp`) is a kicker 4.5 m wide at 18° with logs drawn up its deck (`RampType.LogRamp`: +2 m, +5 km/h). Each chunk's cabins and lodges are built here (`StructureBuilder`), after its drop zones and before its halfpipes and park lines |
| `StructureLayout` / `StructureBuilder` | Where the snowed-in A-frame cabins and the ski lodges stand, a pure function of seed, settings and position, safe from any thread / builds a chunk's (`CabinRamp_<i>_<j>`, `Lodge_<track>_<cell>`). A cabin's uphill half is buried in a drift that is a 22° kicker 8 m wide with its lip on the roof's ridge (`RampType.CabinAFrame`: +3 m, +15 km/h); a rider too slow to launch slides off the roof. Each cell, a chute lane's 288 m column by a 384 m row, rolls for one with a chance of 0.75 (`CabinChance`) and tries up to 4 spots for it, in rows from 3000 m down with every landing ended by 8800 m; no two cabins stand closer than 120 m, lip to lip. A lodge stands beside an open, fenced or lit groomed run, its deck 22 m from the centre line and facing the run. Each 768 m of a run rolls for one with a chance of 0.85 (`LodgeChance`), and no two lodges stand closer than 140 m. No cabin's body or landing comes within 10 m of a lodge. The drift and the roof are on `Ground`; so is a lodge's ("LodgeRoof", from `LodgeArt.Roofs`, with a `RoofDeck`); the cabin's walls and plinth and the lodge's boxes and plinth are crash solids (`Rock`, on `Obstacles`), the lodge's hall ending 0.4 m under its roof. `IsReserved` holds a cabin's body and 102 m landing fan and a lodge's footprint with 6 m round it on all but the run's side, `BlocksPark` the same for a cabin and 12 m round a lodge, `Blocks` their solid parts alone, and `MeetsSolid` whether a convex polygon comes within a margin of those solid parts (a park kicker is built only if its whole landing stays `CabinLandingMargin`, 3 m, off them) |
| `CabinArt` / `LodgeArt` / `LogRampArt` | Engine-free models, 3 variants of each building: the A-frame's downhill half (60° roof down to an eave at floor level, a warm window in each half-gable, stovepipe, woodpile, a stone plinth that `StructureBuilder` scales down to the snow) / a 12 m by 18 m log hall with a 35° shingled roof, a deck and railing facing the run, a brick chimney and a plinth / the log ramp's logs. The windows glow in a material no other model shares |
| `RunLayout` / `TerrainGenerator.Runs` | Ski runs as pure functions of world position: 32 m groomed runs (open, fenced or lit) and 10 m tree runs, in 384 m segments / the tree-run edge trees (planted after their chunk is built, by `PlantEdgeTrees`), the run lining and the cliffs' rock (solid above the lip, tagged `Rock`) |
| `GlacierLayout` / `GlacierMesh` / `CrevasseWatcher` | The glacier at the head of every course cycle from 9000 m (`BandOf` and `FieldStart` follow `CourseMap`): ice fields, and crevasses on a 4 m grid in five kinds (`CrevasseKind`, `GlacierLayout.Kinds.cs`); `PiecesOf(seed, s, column, row)` gives a cell's holes, a shared array never to be written to, and `FootRow + band` is the short row at a field's foot; `IceAmount` is the same right across a field, `IceUnderfoot` is 0 on a bowl's bridge (`OnBridge`); the watcher rests between fields (`CrevassesNear`) / which cells of a chunk's mesh are snow, ice or a hole / the crevasse warning (it holds its side of the HUD over a gust's or a boulder's), then the fall that ends the run: the view darkens, keeps some light for the squash and goes black (`CrevasseDark`; `RunEndReason.Crevasse`; the results say "SQUASHED!", from `RunEndText`) |
| `ForestLayout` / `ForestArt` / `TerrainGenerator.Forest` | The forest, a pure function of seed and position: bands of three staggered rows down both sides of every open, fenced and lit run segment, trunks 22-37 m from its centre line, a station every 5.5-8 m with glades in 48 m blocks, saplings in front and the zone's mix of pine, spruce, fir and bare broadleaf, with blue spruces and ponderosas taken out of the evergreens' shares in the same draw (no ponderosa past 5,000 m or on a thicket's rim); and thickets of 6-12 trees in 64 m cells where the groves' cover is 0.6 or more (more of them in the first 600 m), none within 22 m of a groomed run's centre. Trees keep off the runs and the strips cleared beside them, the ice, the start lane, reserved ground (park features, props, the cabins and lodges) and coins / each species built once per variant and copied into a chunk's parts / a chunk's forest as three objects: the canopy (the needles of the trees 4 m or taller as one part coloured out of `NeedleColours`, and the ponderosas' orange trunks; casts shadows) and the understorey (bark, saplings, snow; no shadows), both shown to 320 m, and `ForestTrunks`, a capsule collider for each tree 4 m or taller (tagged `Rock`, on `Obstacles`) |
| `TreeMix` | The scattered trees' kind by zone (conifer, birch, dead: 0.70/0.20/0.10 in Tutorial, 0.75/0.15/0.10 in Forest, 0.70/0.08/0.22 in Extreme), from the one `_seededRandom` draw that used to pick the prefab; which prefab of that kind comes from a hash |
| `GroundItemsLayout` / `OutcropArt` / `MarginWoodArt` / `RailFenceArt` / `TerrainGenerator.GroundItems` | What lies on the ground, a pure function of seed and position: rock outcrops with earth skirts and grass (none in a section flagged `NoForest`; the couloir's floor boulders are `Item.Bare`, with no skirt or grass), at most one in each 64 m cell (chance 0.12, 0.25 or 0.45 by zone, 0.35 more on a crest, none deep in a grove) and never in a cell with a thicket, at least 41 m from a groomed run's centre and 12 m from a tree run's edge; stumps (groups of 1-3) and logs 18.5-21 m from a groomed run's centre, a station every 22-40 m; split-rail fences 17.6 m out along open runs, in stretches of 30-90 m with gaps of 30-100 m / their models / a chunk's items as two objects, the outcrops' boulders (cast shadows, shown to 400 m) and the rest (no shadows, 240 m), with box colliders for the boulders, stumps and logs (tagged `Rock`, on `Obstacles`); skirts and grass have none. The split-rail fences, like the runs' orange ones, are solid through `FenceSolids`, and `TerrainGenerator.Fences` gives a fence its boxes only within 150 m of the rider (gone past 230 m, 6 boxes a frame) |
| `GroundTint` / `TerrainGenerator.Tint` | The ground's colour with no extra draw call: each chunk vertex carries UV0 coordinates into an 8 × 4 palette. Across is how much earth shows (from a total slope of 0.30, bare by 0.55, a little on sharp crests, more in the Extreme zone and less in Tutorial, none on groomed snow or ice); down is the snow's tone (packed on the groomed runs and blue-white in hollows, open snow, the forest's edge, and the forest floor in the bands and under the thickets, darker and cooler with brown needle litter at a thicket's heart). Neighbouring chunks agree exactly on their shared edge / the chunks draw with a copy of the snow material with the palette (`SnowGroundPalette`) as its `_BaseMap` |
| `SnowGround.shader` / `SnowTile` / `TerrainGenerator.Snow` | URP Lit's lighting with the snow's grain, glints, ripples and corduroy laid on by world position (`_SnowPattern`), so it stays put when the world moves / the two tiles, which must keep their mean or the snow and the ski tracks (plain Lit) stop matching / `SnowMaterial` for what lies still; anything that moves, or has painted parts, takes `PlainMaterial`. The glacier's ice is the same shader with `_ClearCoatMask` 1 (cracks and glow; the cracks are in the Wind tile's alpha) |
| `Crag` / `CragLayout` / `CragPlace` / `CragArt` / `TerrainGenerator.Crags` | The tall rocks, in twelve styles: one crag's shape, pointed uphill (`NoseSpread` 0.22) so that a straight-down rider slides past / where they stand: on the mountain, the glacier, the boulder field, the moguls, beside the trick park, by the lodge, between the tree line's tunnels and on the lake's points, with one arch on its near bank / which of those a place is, for `CragMix` / the model, and the smooth solid (`LodgeWall`) that stands outside all the rock / the builder. The solid is only a skin: a sphere inside it touches nothing, so ask `CragLayout.Blocks`. Whatever is asked of `CragLayout` (Blocks, IsReserved, BlocksPark, Meets, TryWayRound, TryDeck) it answers for the great rocks too. A ridden deck is a `CragDeck`: on Ground, `RoofDeck` and `SignedDeck` |
| `GreatRock` / `GreatRockLayout` / `GreatRockArt` | The eight huge rocks: the Great Table, the Bridge, the Narrows, the Prow, the Spire, the Eye, the Organ and the Toadstool, at most one in a 512 m cell, the kinds in turn (`KindOf`). `Brim` is how far the Toadstool's cap reaches past its foot: things that stand on the snow keep off that too. Shared pieces are in `GreatRockParts`; one art file for each new kind. A test that measures something else sets `TerrainFeatureSettings.GreatRocks = false` |
| `BigRideLayout` / `CanyonShape` / `CanyonLayout` / `CanyonArt` / `BigRideSigns` | Where canyons and mine shafts lie (switch `TerrainFeatureSettings.BigRides`) / a canyon's cut and dressing in strip space (u across, v down) / course-space lookups / its rock (`CanyonFaces`) / the way-boards. Behind a canyon's rock the snow is as low as its floor: place things through `CanyonLayout.NearestFloorX`. `CanyonRider` (tests) is the ride simulation; run it after any change to shape or solids |
| `MineShaftShape` / `MineShaft` / `MineShaftArt` / `MineShaftBuilder` / `TwinRailRules` | A mine shaft's numbers / solids, zones and rails / models / builder / the second chance: `GrindSurface.Twin` joins two rails. `LodgeWall.CrashKmh` is a wall's own wreck speed |
| `MineMountain` / `MineMountainArt` / `WindSlabArt` | The mountain over a mine: its outline (a `Crag`), ridge and lesser peaks / its solid (`Body`) and its model (`Look`), made in steps by `TerrainGenerator.Mines` / the snow slab below it. Solid, not ridden on; everything about its ground goes through `BigRideLayout` |
| `SummitLayout` / `SummitArt` / `TerrainGenerator.Summit` | The start: where everything stands, the same on every seed, nothing solid within 16 m of the middle / one model that follows the snow, with its still crowds, the lift's board and the pairs on its chairs / built with chunk 0,0, for the title does none of the later steps. Its lift is a `LiftLine` with `IsSummit`, found through `LiftLayout.LinesInRect`. `LiftX` stays 28: further out its chairs pass through the A-frames' roofs. A test that wants bare snow above z 316 sets `Features.Summit` = false |
| `SummitPeopleLayout` / `LiftAdvice` / `AdviceClock` | The 16 living people up there (8 light), through `PeopleDirector` and on the title too, where nobody speaks / the tips: at most `NpcLines.MaxLength` ASCII letters, with a touch version if they name a key, and `AdviceNeeds` for what is not true in every mode / when, and whose turn |
| `MoraineLayout` / `ScreeLayout` / `MountainTermArt` / `TerrainGenerator.MountainTerms` | The bank below a glacier and the fans in the couloir (neither may ask `TerrainFeatures.IsReserved` nor `BlocksPark`; the scree is only colour and art, high only behind the couloir's smooth wall; no snow drifts against the rock there: `DriftShare`) / cornices, scree and stones, one model each a chunk, on frames that built no chunk: no colliders, no shadows |
| `SnowTunnelLayout` / `SnowTunnelShape` / `SnowTunnelArt` / `SnowTunnelRoom` / `SnowTunnelRide` | Snow tunnels: where (must never ask `TerrainFeatures.IsReserved` or `BlocksPark`) / cross section / solids and look on shared 4 m stations / indoor boxes / the banks turn the nose. Switch: `TerrainFeatureSettings.SnowTunnels`; tree-line trees and the course's coin rows leave the gap even when it is off |
| `SnowTunnelThrough` / `SnowTunnelHood` / `SnowTunnelLid` | The couloir's tunnels through the ridges into the next gully: which bends, the slot and who follows them / the hood outside and how high the rock's foot is lifted over it / the ridge's snow put back over the slot, built by `TerrainGenerator.SnowTunnelLids`. `TerrainFeatures.HeightOffset` asks `InSlot`, so none of them may ask for heights or reservations. The snow's height in the slot is the tunnel's floor: for the mountain as it looks add `SnowTunnelThrough.CutAt` |
| `IceRiverLayout` / `IceRiverArt` / `TerrainGenerator.IceRiver` / `IceRiverPiece` / `IceRiverSheet` | The ice river: `.Plan` holes, logs, slides, bed coins, `.Built` walls, `LineX`, shade, coins above / one mesh that is both drawn and collided with, welded by `RiverWeld` / the steps / a chunk's meshes / marks the top. Built ice is `TopUnder` below the layout so the banks always win |
| `RideLevels` / `RiverFloors` / `RiverChase` | Ask `RideLevels.TryFloor(x, y, z)` for the floor somebody is on; `TryGetGroundHeight` on the river is the bed. Things always out in the open use `TryOpen`. After moving the rider by code call `RideLevels.Follow(feet)` (`RelocateTo` and `MoveCourseTo` do) |
| `IcicleLayout` / `ClearIceLayout` / `IcicleSim` / `IcicleDirector` | What hangs and which rows fall / the clear ice (`Way` is always clear, `Blocks`) / the rules / the acts. Anything placed on the river's bed asks `ClearIceLayout.Blocks` |
| `SoftWall` / `TunnelShadeRules` / `IndoorZone` | A wall that never wrecks (Ground layer, untagged; banks to ride on go in a collider without it) / tunnel light, applied in `EnvironmentController` after the storm / a tunnel is a row of passages with `Under` and `CeilingGrade`: ask `RoofAt`, not `RoofOver`, for the roof over a place. `Current` is buildings only, `Overhead` includes passages, `Tunnel` is the kind |
| `YukigassenDirector` (+ `.Game`) / `YukigassenSim` / `YukigassenField` / `YukigassenActor` | The snow gauntlet: builds the set a piece a frame, hands bodies out bay by bay, turns the game's beats into swerves, points, words and noise / the game, engine-free, in the gauntlet's own measure (u across, w down from the start line, h over the ice) / gates, forts, lane and balls in the light show's one material; its models are baked already turned and leaned with the hill, because glow sources are moved, never rotated / one thrower |
| `MiniGameDirector` / `MiniGameSession` / `MiniGameCatalog` / `LodgeGamePlace` / `LakeGamePlace` | Every mini game but the curling / everything round an `IMiniGame` / each game and its set (null = not offered) / where. `GameManager.AtGame` says which one has paused the run, `NoteMiniGame` keeps, `FinishMiniGame` pays once. Rules are engine-free in `MiniGames/<Game>/Logic` with a fixed time step; difficulty is a table in `<Game>Level`. After changing a number there run `MiniGameOdds` through the game's tests. Headlines have at most 25 characters, buttons 17, side names 11 |
| `ToastGame` / `ToastLevel` / `ToastText` | The marshmallows. The bar's needle is `Near` (the player's hand only), the green `GreenFrom`/`GreenTo` (the fire). `Say` picks the one line and holds it for `SaysSeconds`. A game that fills `MiniGameView.LowLabel`/`HighLabel` gets the row over the bar and the arrows (`Lean`, `Pips`, `PipNow`); `HeadlineKeys` is the line for keys and gamepad where it names a button, `ButtonLit` how the big button is lit. `MiniGameInput.HeldOver` is a button still down from before the game. After changing `ToastLevel` run `ToastGameTests`, whose hands play with drags and with keys |
| `SleighLayout` / `SleighPath` / `SleighDrive` / `SleighRules` / `SleighDirector` | Where sleigh rides go, pure / the ride, no engine / meeting one / the one that is out. Finding rides is slow, so in play always go through a `SleighFinder`, one stretch a frame |
| `DogTeam` / `DogSledBody` / `DogTeamMarkers` / `DogTeamBodies` | A dogsled's team, sled and wands for any owner: a look (`DogTeamLook`), an `IDogTrail` (`DogLineTrail` along a function of course z, `DogBendTrail` for one that is steered or stands), then `Step` each frame. `Warm` the meshes a piece a frame, `Clear` them at the end. The owner calls `Shift` on team and `DogBendTrail` when the origin moves; the markers do it themselves |
| `DogRaceLine` / `DogRaceWay` / `DogRaceGround` | The race's way, columns -1 to 2, 3.6 m apart, in course metres / one lap of it, which takes seconds to work out: `PrepareAhead` in small steps, and ask `IsReady` before `XAt` or `KeepsClear` wherever a wait would hurt / what a sled must not touch. Anything new that is solid on the snow past z 13,664 goes into `DogRaceGround`, or the way runs through it (`DogRaceLineTests`). `KeepsClear` is for the generator during a race only, never for a layout |
| `DogRaceDirector` (+ `.Race`, `.Rivals`, `.Camp`, `.Clear`, `.Team`) | Runs the race and the camp. `DogRaceRivals`, `DogRaceRules`, `DogRaceClock` and `DogRaceStart` hold the rest without the engine, `DogRaceText` every word. `GameModes.HasStops` and `HasTraffic` say whether shops, games and cars are out: ask them in anything that invites a rider to stop. A race cut off is `KeptRun.Race`. How the mode opens is a secret: keep it out of README and CHANGELOG |
| `PlayerDogSled` / `DogSledRules` / `DogSledPath` / `DogSledPoseSolver` | The rider's own team (LateUpdate order -5; `RiderAnimator` 0 stands the rider on it, the camera 20 follows). `RideProfile.IsSled` is the switch in physics, jumps, tricks, camera and tracks. `RideKind.DogSled` is never saved: `RideSwitcher.Force`, and `Force(null)` gives the player's own ride back. `Prepare` ahead of time and wait for `Warm` |
| `HUDController.DogRace` / `GameFlowUI.SledCamp` / `RecordsText` | The race on the HUD, in the places of the chase, best, mode and score / the camp's card / the title's records, always seven lines |
| `SleighOutfit` | Base of what `SleighDirector` has out: `ReindeerOutfit` or `DogSledOutfit`; sizes for meeting one come from `SleighShape.Of(kind)` |
| `TitleArt` / `TitlePicture` / `RowDress` / `UiDress` | The name as flat shapes, `Paint` for the game and `ToSvg` for the page / its texture over the `titleLogo` text, whose box still takes the finger / where the snow, rim and hair lie on a menu row or panel / the component that keeps them at its size. Light a row through `UiView.SetColor`, not `Image.color` |
| `PlantLayout` / `PlantArt` / `TerrainGenerator.Plants` / `PlantBrush` | The small plants: twelve kinds in patches by the kind of ground, at most 6 meshes and 6,000 triangles a chunk (3,000 light) / their models / the builder / the puff and rustle of riding through one. Only a tall dwarf pine is solid |
| `FogWispLayout` / `FogWispRules` / `FogWisps` | Fog in hollows, over creeks, along the lake, at the couloir's foot and by the lowest springs: where it gathers / how strong, by the hour and the distance / one mesh in one draw. Thickness (`Shown`) and size (`Size`) are continuous functions of where the wisps stand, so that none blinks: no on/off choices in `FogWispRules.Draw`. Wisps behind one another share the thickness of one, and too much fog for `FillLimit` is drawn smaller, not left out. None within 60 m up the slope of thin ice. A new section needs a row in `FogWispLayout.Sections` and in `PlantLayout.Sections`; nothing `TerrainFeatures.IsReserved` asks may ask either |
| `LightShowLayout` / `LightShowArt` / `LightShowPalette` / `LightShowLamps` / `LightShowHedge` | The light show: what stands where / its models / the one 16x16 picture of its colours and lights / what rewrites that picture and draws the glow (no Light components) / what bursts. A new thing needs a `LightShowKind`, a footprint in `LightShowItem`, a model in `LightShowArt.Build` and a place in the plan |
| `ResortLayout` / `ResortStreetPlan` / `HotSpringLayout` / `ResortArt` / `ResortBuilder` | The mountain resort: houses, shops, signs and coins / its streets for the traffic / its pools / one sheet, one material, 26,000 triangles a chunk (16,000 light), nearly used up / its solids and decks. `FoldingSigns` pools the signs, `HotSpringWatcher` with `HotSpringRules` does the water (`SpeedSource.Water`), and `IndoorKind`'s passage is a roof that is not indoors |
| `StreetPlan` / `CrossTraffic` / `StreetSignalLamps` | A place with traffic is a `StreetPlan` in `StreetPlans.All`. Signals and cross cars are functions of `CurrentRun.RunSeconds`, so nothing about them is saved |
| `CragStyle` / `CragMix` / `CragParts` | The six shapes: Ridge (4.6, 6.2 or 8.0 m half wide), Fins, Hoodoos, Arch, Split and Needles, each with its model in `Crag*Art.cs` / which stands where / what the models share. Arch and Split are two legs with a way through and six coins down it: `CragLayout.Blocks` is the rock alone, `BlocksWithGap` the way through as well, and `IsReserved` and `BlocksPark` keep the way clear |
| `AFrameLayout` / `AFrameCabin` / `AFrameArt` / `AFrameSolid` / `ChimneySmoke` | The cosy A-frame cabins, not to be confused with `StructureLayout`'s snowed-in ones: three by the start, glades beside the runs, between the tree line's tunnels, and a row on a point of the lake / one cabin, in three sizes / its model / its solids: roofs and decks on `Ground` with a `RoofDeck`, sides `Rock` with `LodgeWall` and `RidableTop` / smoke over the nearest five stovepipes (two light) in one draw |
| `SnowBeltLayout` / `SnowBeltRules` / `SnowBeltSolid` / `SnowBeltDeck` / `SnowBeltScroller` | The snow belts, moving walkways 32 m long: one under the start line, at most one in each 144 m lane every 640 m or so down the mountain (z 1050 to 8300), and in the high country below the town, at the foot of the boulder field, on the lake's near bank, at the top of the cliffs, at the trick park's entrance and below the lodge / the push, 12 m/s² up to 90 km/h, none while the rider brakes / the deck, the arch and the motor's cabin / the marker on the deck / the one material that runs. The deck is `Ground` with a `SignedDeck` but no `TerrainChunk`: code that asks "is this snow?" by `TerrainChunk` must take a `SnowBeltDeck` too |
| `PropDirector` / `PropLayout` | Wakes props near the rider, hides them far off and flies their hit bits / where snowmen, signs, balloons and Christmas trees stand (pure function of seed and position) |
| `PropBehaviour` / `PropFactory` | What every prop shares (an `IShotTarget` that pays once, only during a run) / builds a prop's model, colliders and behaviour from its `PropPlan` |
| `SnowmanProp` / `SignProp` / `BalloonProp` / `ChristmasTreeProp` | The props and their points (`Constants.Targets`), added to the trick score: a snowman topples ("TIMBER!", 250), a warning sign clangs ("CLANG!", 150), a trail or info sign knocks ("BONK!", 200) and a balloon pops ("POP!", 100) when shot or ridden into; a shot puts a Christmas tree's lights out ("LIGHTS OUT!", 300) |
| `NpcDirector` / `NpcSpawnRules` / `NpcZones` | Up to 7 pooled riders (5 light), all moved from the director's `Update`, with one slot kept for the mogul and two (one light) for the patrol; their bodies are built ahead, one a frame, while no rider is due (`NpcSpawnRules.CanWarmUp`) / where, when and how fast they join and leave: 3 out from 300 m, 5 from 1200 m, 7 from 3000 m, up to 300 m ahead, and one well ahead waits a little for the player (`WaitFactor`) / how many ride a section of the high country, the line each keeps there and its top speed. NPC riders stand on the snow as drawn |
| `PatrolRules` | The ski patrol (`PatrolSkier`, `PatrolSled`): one passes every 1600-2400 m, one is posted 30 m above every glacier, couloir and cliff section and calls out, and once a chase one near the Sasquatch stops it for 1.5 s (`Distracts`, never on Hard). Salts 400-401 |
| `PeopleDirector` / `PersonActor` / `PersonMind` | The people in Hollypine, the Alpine Lodge, the resort and the light show: up to 16 pooled actors (8 light) from 22 m behind the rider to 115 m ahead, bodies from `PersonBodyCache` (one mesh a look) / one of them, an `IShotTarget` that pays nothing / what they do and when they hop aside or tumble (`PersonStage`). `TownPeopleLayout` and `LodgePeopleLayout` plan their places as `PersonSpot`s from the seed, `PersonLooks` has the looks and `PersonLines` the words. `TownPeopleLayout.AlleyFires` is set in `PeopleDirector.Awake`, so some stand round the barrels; they cross the street only when `TrafficSim.CrossingClear`. The lake's fishers are people too (`PersonSpot.Fishing`, `PersonLines.Fishers`), with their places from `LakeLayout`; its skaters are not (`LakeLifeDirector`). The hiker (`PersonSpot.Hiker`) has his places from `HikerLayout`, joined last in `AskAround`: he takes over somebody's place and gets a body first; `HikerEvents.OnTagged` tells of him once a place a run. New rows in `HikerLayout.Grounds` go last, since a row's number is part of its rolls, and no layout may call `HikerLayout`. Part of the secret below: Chris (`PersonSpot.Story`, `PersonLooks.Chris`) stands in every lodge's hall and tells whoever stops on the old rug before him (`DogStory`, `DogStoryTeller`); a stop is slow enough by `CurlingMatRules.Ask` |
| `MogulRules` | The business mogul (`NpcArchetype.BusinessMogul`, past `NpcArchetypes.RoamingCount`, so never rolled): placed by `NpcDirector` while the player is within 400 m of a mogul section's start, 90-300 m ahead past the fog; rides at 0.55-0.80 of the player's speed, never over 20 m/s, and stops 12 m short of the section's end. A bump (within 3 m, not while down) mugs him: `GameManager.ScoreTarget(ScoreTargetKind.Mogul, 1000)`, "MUGGED!", his own mugged line, a somersault into a sit, and the gold skis on the first mug of a run (`PowerupManager.AwardGoldSkis`). Salt 89. `MogulText` words it, `MogulAchievements` gives Hostile Takeover |
| `NpcRider` / `NpcArchetypes` | One NPC rider: carves (leaving two ski lines or a board's groove in the snow), steers round trees, rocks, crags and A-frames (`NpcDetour`) and park pieces, rides over the snow belts, flees the Sasquatch, cheers tricks, shouts lines, and swerves and yells when hit, with a hit sound and a puff of snow or plastic (an `IShotTarget` worth no points) / the eleven who roam (Neon Hot-Dogger, Powder Bro, Ski Instructor, Lodge Snob, Team Rival, Old-Timer, Ski Bunny, Ski-School Kid, Wobbly Beginner, Retro Racer, Slope Dinosaur), then the mogul and the two of the patrol |
| `SnowTrackSystem` / `BoardTracks` | Every mark in the snow (boards, skis, the Sasquatch's feet, the animals' prints, slides and beds) in one world-space mesh drawn in one call: a ring of 4096 segments that fade through a palette texture, cleared on both run events (see Leaving a Mark in the Snow) / the rider's line: a groove, a carve with a berm on the outside of a hard turn, a skid when braking, a scratch where the snow is drawn as glacier ice, a smear after an edge catch and a sitzmark where a crash stopped the rider; it breaks in the air, on boxes, rails and kickers and on a teleport, and is added to the player by `SnowTrackSystem.SetPlayer` |
| `WildlifeDirector` / `WildlifeSpecies` | The animals: one species each for the birds, the elk, the foxes, the bear, the rabbits, the moose and the owls (`Birds`, `Elk`, `Foxes`, `Bears`, `Rabbits`, `Moose`, `Owls`), run from the director's `Update` and sharing its view of the rider, the Sasquatch, the ground, the camera, the fog and the seed; with `Spawning` off only scripted spawns appear (see Adding an Animal) / the base class each kind derives from |
| `CritterBody` / `CritterPose` | One elk's, bear's or fox's body: one skinned renderer over the shared 19-bone rig (`CritterRig`, models from `WildlifeArt`), a trigger capsule on `Default`, the feet that came down (for prints), its coat taking on the snow (`SetCamouflage`: a fox hiding, the bear fading away; every surface but `WildlifeArt.DarkPart` goes, `CritterSkin.SnowSurfaces`, and blocks are set only part-way through a blend), and the `Velocity` throws lead it by (`IMovingTarget`: how it goes on from where it is, with `GoesLikeABoard` set while the bear runs or stumbles) / the engine-free gaits and poses |
| `BirdSpecies` / `BirdFlock` | Flocks of 5-8 in the trees ahead of the rider (a pool of 4; each tree rolls once, with a chance of 0.25 before 2000 m, 0.12 to 5000 m and 0.10 beyond): they burst out when the rider comes within 26 m (`BirdRules.FlushRange`) or will pass within 18 m in the next second, when a throw lands within 10 m of the tree, or when the Sasquatch comes within 40 m / one flock: one skinned mesh, three bones a bird, no collider |
| `ElkSpecies` / `ElkHerd` | Herds of 3-5, a bull and his cows, on open snow off the groomed runs (the first 700-1100 m down, then one every 900-1600 m; `ElkSchedule`, its rolls keyed by the scheduled z so a seed gives the same herds at any speed or frame rate; a spot the fog would show moves out to 20 m past the fog line, `ElkSchedule.PastFog`), at most 2 out: they watch the rider from 110 m (`ElkRules.WatchRange`) and scatter at 32 m (`ScatterRange`), at a hit or a throw landing within 10 m, or with the Sasquatch within 70 m, each elk sent within 85° of straight away (`AwayLimit`) and 110° of straight downhill (`UphillLimit`) / one herd, the `IShotTarget` for all its elk |
| `FoxSpecies` / `SnowFox` | Snow foxes (the first 1200-1800 m down, then one every 700-1300 m), at most 2 out, one in five with a partner: at 55 m (`FoxRules.AlertRange`) a fox stops and stares, then lies down and blends into the snow; it bolts at 6.5 m (`BoltRange`), at a hit or a throw landing within 4 m, or with the Sasquatch within 12 m; it counts as found (`FoxBrain.WasHidden`, for Sharp Eyes) only if it had blended in and the rider or a throw flushed it / one fox, an `IShotTarget` |
| `BearSpecies` / `BearActor` / `BearChase` | The bear the rider chases, in Standard runs only (`BearSchedule`: the first between 1500 and 2500 m, then every 2500-4000 m, at most 3 on the mountain and none past 7400 m; then one in the tree line of every cycle; its neck is bare until it is tagged, and from then on it wears a tracking collar, `WildlifeArt.CollaredBear`): it waits ahead and rears up when the rider comes within 85 m (`StartleGap`) or has had it in view for 3 s (`SeenSeconds`) inside the escape gap (140-200 m, where the fog hides it), then after 0.5 s runs at 0.80, 0.90 or 0.96 of the rider's tuck top speed (120 km/h) as the gap closes past 120 m and 30 m, going over the slope the way the board does (`BearPath.OnSnow`: the slope slows it as it slows the rider, so it stays slower than a flawless tuck on any slope and at any angle) and weaving less as the rider closes (`BearPath.WeaveShare`: no weave within 30 m, so a led throw lands unless it changes course or pace on the way, round a tree, onto a run, off a lip or speeding up as the rider closes within 30 m, or drops too far past a brow). While it runs or stumbles its body goes like a board (`IMovingTarget.GoesLikeABoard`) and gives the velocity it goes on with from where it is (its heading laid onto the slope under it now, not its last step over the slope it left), so throws lead it as `BearPath.OnSnow` moves it; tagged or leaving, it keeps its pace across the ground. On its belly above 83 km/h by its chase speed, so on any slope. A throw trips it (half its speed gone at once, slowing for 0.6 s; never in its first 2 s of running), then hits do nothing for 4 s; riding within 3.5 m of it (`TagRadius`) tags it once a chase ("TAGGED!", 2000, `ScoreTargetKind.Bear`). The HUD reads the chase from `WildlifeDirector.Bear` / the bear on the slope, an `IShotTarget` / the engine-free speed bands, stumble, tag and endings |
| `RabbitSpecies` / `RabbitActor` / `RabbitBrain` / `RabbitBody` | One to three grey rabbits that sit up by the rider's line, dash out ahead of the board for about three seconds and dive aside into the snow (the first at 650-900 m, then every 600-1000 m of the stretches animals live on; `RabbitSchedule`), a pool of 4 / one of them, an `IShotTarget` for no points that quick throws do not steer onto (a throw that hits or lands near sends it off) / the engine-free mind, which sets its velocity / a skinned body on a rig of its own (`RabbitRig`), no `CritterBody` |
| `MooseSpecies` / `MooseActor` / `MooseMind` / `MooseRules` / `MooseLevel` | One moose at a time 3-12 m beside the rider's line (`MooseSchedule`: the first at 1300-2000 m, then every 1500-2500 m), none in Avalanche Mode or during a bear chase; it charges only when `MayCharge` says so (not down, held, protected or towing, nor with the Sasquatch in its red) / one of them, a `CritterBody`, which knocks the rider down (`CrashHandler.Knockdown`): the only animal that does / browse, watch, warn, charge once, leave / geometry and points / the table by difficulty. The warning's range is a time, not a distance: `MooseRules.WarnRange` grows with speed so that the whole warning is over before it can charge. `CritterMotion.EarsBack`, `Threat` and `Stamp` are the moose's only; its ears hang on the TailMid and TailTip bones, and `MooseSnort`'s stamps are timed by `CritterPose.StampSeconds` and `StampDown` |
| `OwlSpecies` / `OwlActor` / `OwlBrain` / `OwlBody` | Brown and snow owls by turns, one about every 700 m, on trees, or on stumps, logs, stones and mounds (`OwlPerch`, `OwlSchedule`) / one of them, worth no points and left out of the quick aim / the engine-free mind / a skinned body on a rig of its own (`OwlRig`) |
| `SnowWriting` / `SnowWritingArt` / `SnowLetters` / `SoakedSnow` | **A secret, like the button sequence: no paper, page, toast, commit or pull request tells of it (`SecretsSecrecyTests`).** Two thanks in yellow in the snow below every lodge, on the middle of the lane: `Thanks` at 634 m of the section and `Makers` at 709 m, each laid by the chunk its middle is on; the lodge's plan keeps its lower grounds free there, and nothing is reserved on the open mountain / ribbons of the stroke font `SnowLetters`, stretched down the slope to be read by who rides up / the picture they are drawn with (`SprayKind.Soaked`). `TerrainGenerator.SnowWriting.cs` lays it |
| `DogSpecies` / `SnowDog` / `DogRules` | The dog beside `Thanks`, part of the same secret: just below the lodge's lower stairs, met once a run at each lodge; woofs (`WildlifeMoment.DogWoofed`), hops and trots off. Met while `Progress.DogStory` is Told and no sled is in tow, it is found (`GameManager.TellDogStory`): `TutorialPrompts` says so and it runs beside the rider for 6 s (`DogState.Running`). Pays nothing, counts for no achievement or spotting. `CritterShape.Dog` is the fox's frame with a shorter tail that wags (`CritterPose.SolveTail`) |
| `SnowTunnelDot` / `SnowTunnelDotSpot` / `SnowTunnelNameArt` | The same secret's other half: one grey dot over the bank in every tunnel of the glacier; a rider who comes within 1.75 m of it lights a name further on, for as long as the chunk stays |
| `WildlifeSpotting` / `SpottingRules` / `SpottingBook` | Looks for the first sight of each `AnimalKind`, in plain view for 0.4 s / each kind's range, save key and name, and which moments are a meeting (`Met`) / the list. The keys are in people's saves: never rename one. `AccountShelf` takes them from `SpottingRules.Keys` |
| `WildlifeEvents` | The static event that tells the rest of the game what the animals did (`WildlifeNews`, one `WildlifeMoment` each). The animals' calls and the chased bear's breathing (`WildlifeSounds`, `BearPanting`, played from `GameAudioDirector.Wildlife.cs`), the HUD's bear meter and announcements, the bear hint, the achievements, the gamepad rumble and the results page (bears tagged) listen; a listener that throws is logged as a warning and the others still hear |
| `RailGrindController` / `GrindLineBuilder` / `GrindLineIndex` | Rail, grind-line and park-box grinding with balance mechanics. Rails, cables, benches and ledges are grind lines paid by the metre (`GrindLineRules`), chained so one grind crosses from one to the next. On Easy the balance is `GrindBalance`: on a line of 40 m or more (`GrindLineRules.LongLine`) it is slower, left alone the rider falls after 6-7 s, and a short push holds it. From Normal up it is `GrindTilt` (past `HelpFrom` the rider teeters for `Feel.Warn` seconds and cannot fall: `Teetering`, `WarnLeft`, `PushSide`, `OnTeeterKnock` and `OnBendAhead` drive the HUD, sound, camera and rumble, with the beat in `GrindWarning`): a tilt feeds itself, the rail's own bends throw the rider, a hop steadies the rider, but less the sooner it follows the last (all of it after 3 s), and the storm (`WindLean`, + to the right) and the snow bike (`OnBike`) come into it. `Balance` is + when the rider leans left, and steering right brings it back; a box tilts half as much and a cable three quarters. `GrindFallRules` says what tilting too far does: off to that side and on down the slope, and on Hard a wreck for one who was not steering against it, or was over 95 km/h. A fall still pays the metres ridden (`LastFailPoints`) and counts them (`RunStats.RecordGrindMetres`) |
| `ErrorRecoveryManager` | Safe execution wrappers |
| `HUDController` | The in-run HUD, built at runtime from `HudLayout`, with the bear meter (`BearMeter`) under the Sasquatch's chase meter. Each announcement records who it is for (`AnnounceSource`), so an animal's or a section's line (`AnnounceSource.Course`) never covers the Sasquatch's (`AnnounceRules`). Phones get their own HUD (`HudLayout.Build(format, phone)`, chosen as the menus choose theirs; `IsPhoneLayout`), every text 30 units or more. `ShowWind(n)` puts Storm Mode's arrows on the line under the distance (`WindText`), and near a fall from a rail an arrow says which way to push. There is no jump bar: `JumpCue` is the JUMP! of a takeoff zone, LET GO! while the jump is held. `ShowHazard` never shows two ways to go (`HazardText.IsWay`) at once. Upright, `HudLayout.PlaceOf` picks the prompt's place by the canvas height, and `FitPrompt` fits its panel to the words. The speed panel's GOLD SKIS tag shows while the run has the gold skis. The achievements' pop-up keeps its timing in `UnlockPopup`, and `AchievementGoals` picks the goal it names next: every `AchievementId` needs a row there, and Ease 0 means it is never named (hidden ones and surprises). Short lines during a ride go through `RideNews`, which only the HUD shows (`RideNoteLine`: one at a time, up to 3 waiting). Panels are made with `HudLayout.Plate` and bars with the pill sprites (`ToySprites.Hud.cs`); `KeepPlaces()` must run after every build or relayout, as the pop-up and the chase marks are placed off the layout |
| `SprayPaint` / `SprayBoards` / `SprayPaintMaterial` | The takeoffs' lime as a generated picture: paint a part with `SprayPaint.Paint` and give every triangle a place with `At(across, back)` (`Along` for lips longer than one picture); a new takeoff that draws its own band uses this, never a flat lime / the solid sheet for the boxes and the park's boards (strips Dust, Coat, Drip and a plain spot a colour; `ModelBuilder.Spot` sets where triangles without UVs lie, until the next Paint) / one shared material for each `SprayKind`, handed out by `ArtMeshFactory.GetMaterial` when `ArtPart.Spray` is set: never dim, recolour or destroy it |
| `EvergreenArt` / `NeedleColours` / `NeedleMaterial` | The blue spruce and the ponderosa, for the forest and for the scattered pines' variants 6 and 7 / the 32x16 picture of all needles, a 4 px column a kind / the one material with that picture, given to every part with `ArtPart.Needles`. For needles of a new colour append to `NeedleTone` and give them their colours there (room for 8, 7 used): a species must not become a part of its own |
| `GameFlowUI` | Title (with the difficulty beside DROP IN: `SelectedDifficulty`), pause, results, settings and display pages, the gear pages (`.Gear.cs`, `.Picture.cs`; gear is saved 0.5 s after the last change), the coffee's receipt and the credits (`GameFlowUI.Ending.cs`) and the curling's page (`.Curling.cs`). `.Catch.cs`: `Page.Catch`, the 2.5 s before a catch's results (`CatchScene`). `.CountIn.cs`: `Page.CountIn`, the 3, 2, 1 before a ride goes on (`RideOn`). RIDE off the title and the bike shop's page are in `.Shop.cs`. Owns the pause key, and pauses a ride for the touch pause button (`ControlScheme.PauseRequested`) and when the page is hidden (`WebPage.TakeHidden`). A tap on a stepping row steps back left of the middle of its value (a level's bar, a choice's words as drawn) and on right of it. On touch, RESTART, END RUN and QUIT take a second tap (`Arm`/`Disarm`: 3 s of real time; another row, a key, a page change or leaving touch takes it back). Takes the phone pages (`MenuLayout.BuildTitle(format, phone)` and the like) where `UiFormats.IsPhone` (a finger is the main pointer and the canvas, measured in CSS px with `WebPage.PixelRatio`, is drawn at under half the reference), re-laid out in place when that or the format changes |
| `GlossaryText` / `GlossaryGrid` / `MenuLayout.Glossary` / `GameFlowUI.Glossary` / `GlossaryShots` | The guide's 20 cards in the order of `MountainTerm`, with the longest each text may be / the cursor's steps / the page of words and the card / opens, turns and closes them, one picture in memory only while a card is up (`CardPictureFile` is for tests) / the Editor's tool that takes `Assets/Resources/Glossary/<Term>.bytes` (JPG data). `GlossarySpotsTests` reads its `new Shot(...)` lines, so keep each on one line with plain numbers |
| `SteadyDepth` | On the player's camera, added by `SceneInitializer`: draws with the far plane at infinity (a pass before the first one), as depth is rounded away kilometres from the world's origin. The camera's own matrix, culling and shadows are not touched. `Shredsquatch.asmdef` references the two URP assemblies for it |
| `UiFactory` / `UiLayoutSolver` | Build uGUI from layout data / solve the same data without Unity. `UiFactory.Relayout` re-places a built view for another format (a phone turned) |
| `UiFormat` / `UiCanvasFit` | Wide (sideways, desktop) or Tall (a canvas narrower than 5:4) layouts; the HUD's and the menus' Tall ones are the Wide build with nodes moved (`UiScreen.Move`), so the ids match, and `TouchLayout` places each node for the format in one build / keeps each `UiFactory.CreateCanvas` canvas at the scale `UiLayoutSolver.CanvasSize` solves (half width, half height, never shorter than 935 units sideways or narrower than 900 upright); the scaler stays at Constant Pixel Size |
| `ControlScheme` / `WebPage` | Whether the touch controls are in use (`Touch`, `Changed`) and the touch pause button's request / what the browser page knows: a finger is its main pointer (`TouchFirst`), it was hidden (`TakeHidden`), how many drawing pixels make a CSS px (`PixelRatio`) and how finely the game draws (`DrawingRatio`: mouse deltas come in drawn pixels, so `MouseTravel` divides them by it), from `WebGLBridge.jslib`; false (a ratio of 1) off the web. `PlayRumble` and `StopRumble` shake a pad through `PadRumble.jslib` |
| `GameFeedback` / `RumbleMixer` | The controller's rumble: every shake goes through the one mixer, which sends it to Unity or, in a browser, to the page. Never call `SetMotorSpeeds` elsewhere |
| `TouchControls` / `TouchPad` | Reads fingers (EnhancedTouch, or the legacy touches), switches touch mode (on at start where `WebPage.TouchFirst`, or on a finger; off on a key, a gamepad, or a mouse click more than 1 s after the last touch), and hands `TouchCommands` to `PlayerInput` each frame (order -110, before `PlayerInput`'s -100) / the engine-free rules: stick, buttons, look and aim drags, take-off guards, a throw by the hold (`ThrowCharge`), a carve for as long as the thumb stays at the rim, one finger per control, everything dropped without a release when the controls go off |
| `TouchOverlay` | Draws the touch controls from `TouchLayout` on a canvas of its own (sorting order 12) with no raycaster, so it never takes a tap; lays itself out afresh when the format changes |
| `ViewFov` | Widens the camera's field of view on an upright screen to keep at least 50° across (at most 105° tall); aiming still zooms |
| `WorldLabels` | Points popups over hit targets and speech bubbles over riders who shout; pooled, shown only while riding. On a phone HUD bubbles are 1.3 times, edge captions 1.25 and popups 1.1. With the touch controls showing, each side's edge captions keep to `TouchLayout.CaptionRoom` (upright: above the stick or the buttons, below the balance meter; sideways: one, in past the side's controls, above the meters), placed by `LabelPlacement.Caption` with an inset, the newest keeping the room |
| `AudioManager` | Synthesizes clips over several frames, one-shots, nine loops (`AudioLoop`, `LoopCount`), music crossfade (`PlayMusic(track, fadeSeconds)`). The town's, the lake's and the skaters' clips are made when the rider first comes near (`PrepareTownClips`, `PrepareLakeClips`, `PrepareLakeLifeClips`). A loop or track that falls silent is set to volume 0 as it stops |
| `GameAudioDirector` | Turns gameplay events into sound and picks the music: the track for the part of the day the run has reached (`MusicChoice.ForRide`, `DayProgress`: Morning, Ride, Evening, Night, and Carol over the light show; Chase while `ChaseMusicRule` gives it, which always leaves the day's track a minute between). The carol is made on the way there, not at start-up (`MusicChoice.IsMadeOnTheWay`, `AudioManager.PrepareCarol`), 4 s between the day's tracks and 1.5 s otherwise (`MusicChoice.FadeFor`) |
| `SoundSynth` / `MusicRenderer` | Engine-free synthesis of every effect, loop and music track |
| `ToyAudio` / `ToyCue` / `ToySounds` | Plays the toy-box sounds by what happened (`Play`, `PlayAt`, `Shout`; does nothing without an `AudioManager`) / the cues / each cue's clip, level, pitch spread and reach |
| `RiderVoices` / `RiderMood` / `NpcVoices` | Each outfit's voice (clips and pitch; the toy colour tunes the soldier's) / when the rider speaks (gasp, yelp, cheer, oof, phew, the crevasse scream), one line at a time by priority, fed by `GameAudioDirector` / the NPC babble: 8 voices, then the numbers wrap |
| `DayCycle` / `DayProgress` / `PhaseBanners` | The day, one lap of the course long (`DayKm`, 15.736 km: dawn 0-3, midday 3-6, dusk 6-10, night 10 km to its end, then round again) / the furthest the run has come, which the music and banners follow / the phase banners, DAWN's "Day N. You rode out the night." among them, each waiting up to 8 s for the banner slot |
| `EnvironmentController` / `SkyModel` | Day/night light, fog, headlamp (dipped 18° plus the next 10 m's extra fall) and the ambient light; it also makes the `Snowfall` / the curves behind them over the day (`StartGrade` 0.15, `MainGrade` 0.23; the dusk keys' light 1.35 at 6.25 km and 1.62 at 7 km keeps sunlit snow inside white up to a grade of 0.36, and all but its red on the couloir's 0.46 drop-in), the ambient's three colours among them (`Ambient` from above, `Equator` from the side, `Ground` from below). Every frame the ambient is written as a probe from those colours (`RenderSettings.ambientMode` Custom, `GradientProbe`), so each direction gets exactly its colour; with `_trilightAmbient` off the sky's colour lights every side alike (Flat). `FlatProbe` gives a probe of one colour |
| `Snowfall` / `SnowfallRules` / `SnowfallMix` / `FlakeAtlas` | The falling snow: one mesh that never changes, in one draw, which `Shredsquatch/Snowfall` wraps round the eye, so a moved world needs no handler / its sums: three kinds of flake (clumps, stars, grains), 20,000 quads on a 16:9 screen and 8,000 to 48,000 on others, 0.45 of that on Low or a phone / how much of each kind falls, by the hour and the storm / their pictures. None falls under a roof. It stands still in a pause unless `RunsWhilePaused` is set (the curling does), and its boxes are made for the camera's widest view, so a wider one needs `SnowfallRules` changed too |
| `SkyDome` / `SkyBackdrop` | The sky's shapes and colours (gradient, sun and moon, stars, ridges) / the camera-following meshes that draw them, at render queues dome 2501, Milky Way 2502, stars 2503, sun and moon 2504, clouds 2505, far mountains 2506, foothills 2507, village lights 2508. Dome and clouds, mountains, and foothills are recoloured in three following frames; the night's layers only change their material's strength. `SkyDome.TowardDisc` is where the disc is seen, `TowardLight` where the light comes from. The dome, ridges and foothills are pitched to the course's mean grade over the next 400 m (`SkyDome.Pitch`); stars, sun and moon are not |
| `SkyFoothills` / `SkyRanges` / `SkyFacets` | Crags 1.3-5.5° high in front of the far mountains, then a far and a near forest of single two-sided trees with clearings; `Build(light)` gives about half the faces. Points at the horizon line are exactly `sky.Horizon`, so the foot meets the fogged far terrain with no edge / three ranges of peaks / `Paint` lights every face of both. A storm hides them in the fog's colour. `SkyBackdrop` turns them about the slope's normal as the rider crosses the mountain, as if they stood 2 km away (`ParallaxDegrees`). The new sky classes use a private hash (`SkyHash`), so there are no salts to register |
| `WeatherRules` / `WeatherNow` / `WeatherChoice` | What each weather and fog looks like, the mountain's own spells by run distance and seed, and how far is drawn: pure / its result / the two rows of the display page. `EnvironmentController` applies them: `OvercastShare` (sky closed by cloud, fog or storm) is what the sky's layers fade by, `StormShare` is only the storm's look, `WindX` is for looks only (what pushes the rider is `StormDirector`'s). `SetHaze`/`ClearHaze` add a passing haze, the thicker counts. The camera's `farClipPlane` is driven in fog: never cache it. `KeptRun.WeatherSeed`: a run ridden on has the weather it had. Tests and screenshots that need clear air past 1 km set `GameSettings.Weather = WeatherChoice.Clear` and put it back |
| `HillLayout` | The small and medium hills of the open ground: whole mounds, one try to a grid cell, kept by 64 m tile without locks; exactly 0 on the start, in NoRollers sections, on chutes, drops, big rides, cabins and lodges. `TerrainFeatures.HeightOffset` adds it before the relief. `TerrainFeatureSettings.Hills` switches it and is in each hand-packed key (`LayoutKey`, `RailLineLayout`, `StructureLayout`, `SlalomLayout`, `LiftLayout`). It may ask only the terrain's own features, `BigRideLayout.GroundKeep` and `StructureLayout.ReliefKeep`, never anything that asks for a height. A test that measures another feature's height alone switches `Hills` off |
| `IceRiverWood` | The wood on the ice river's banks (salts 672-677). No trunk within 57 m of a river's middle, none above v 60 or below v 2165; 8 slanted chutes; a trunk-free line between every two rows. Ask `NearTrunk` / `Covers` / `NearestOpenX`: `IceRiverLayout.IsReserved` and `SectionLayouts` do not know about it. The shoulder 44-57 m beside the ice is kept free of anything solid for riders (`NpcZones.RiverBank`) and races. Planned, drawn and given trunks by `TerrainGenerator.Course` like the tree line. `TreeLineArt.Build` borrows its lists: release both models once they are meshes |
| `AmbientGradient` | The nine numbers per colour channel of an ambient probe that is exactly one colour from above, another from every level direction and a third from below, with a smooth curve between. Unity's own trilight mode blurs its three colours (measured in 2023.2, a face looking straight up gets 0.543 of the sky's colour and 0.458 of the equator's) |
| `AvalancheDirector` / `AvalancheSim` | Avalanche Mode's boulders, each with 1-3 smaller rocks in its track that hit nobody (`AvalancheFollowers`), gone while the rider is indoors and for 3 s after (`IndoorHold`) / their rules. One that meets a crag, an A-frame or a belt's cabin breaks (`Blocked`, `Broken`) |
| `AvalancheFront` / `AvalancheDirector.Wall.cs` / `AvalancheWall` / `SnowWall` | The wall of snow on every difficulty but Easy (`GameModes.HasWall`): where it is, its cap and its holds / tells it about the rider, sets the haze (`FrontWeather`), ends the run / draws it, its snowballs (`SnowballFlight`) and its powder on a root object of its own, never under the director (its children are counted as boulders) / the billows, one `SoftMesh`, not drawn while the view is down the hill. Ask `AvalancheDirector.Wall` for the chaser: null while there is none |
| `AvalancheBurial` / `BurialScene` | The end under it: white, the mound, two of the ski patrol with shovels / its times. Begun before `EndRun(RunEndReason.Buried)`, so that `GameFlowUI.Catch` finds its `Focus` |
| `StormDirector` / `WindModel` / `WindTuning` | Storm Mode's wind: a steady one with gusts over it, which pushes the rider and turns the board's nose away until they steer into it. It is weaker between houses, walls and trees and gone indoors (`WindShelter`), and there are no gusts above a lip of the cliff section (`CliffLull`) / its rules: 4-8 s between gusts, 1.5 s of warning, 3-5 s of blowing, and the other side after two or three; a tuck, a deep edge and the brakes each give it less to push on, and on a rail it only leans the rider (`WindLean`) / its strength: steady 1.2, 2.5 or 3.5 m/s and gusts to 4, 8 or 10 m/s (Easy, Normal, Hard), the nose never turned past 20°, 40° or 50°, three quarters of it at the start and all of it from 8 km |
| `AvalancheStops` | What an avalanche's boulders break on: a new solid thing on the course belongs in its list |
| `CouloirRockfall` / `RockfallSim` | The couloir's rockfall, where `GameModes.HasRockfall` allows it: from 150 m into a couloir until 260 m before its end, groups of rocks (`RockfallGroup`), 95-170 m ahead in the rider's gully by the speed or 80 m and more ahead off its walls, every 9 s in the first couloir down to 5.5 s from the fourth; ROCKFALL on the HUD (with an arrow, the side to go to: `RockfallWarning`), a knock-down on a hit, Threaded (600), Boulder Hop (2500) and Close Call (300), once a group / the engine-free schedule and rolls. `RockfallFormation` places 3-8 rocks with one leader and always a way past, and `RockfallLevel.For(difficulty)` says how many, how often, how great and whether off both walls (from Hard on, where groups also keep `Apart` seconds from one another as the rider meets them, roll at no more than `OfRider` of the rider's speed so that a slow rider meets them too, and roll over low stones) |
| `RollingRockBodies` / `RollingRockArt` / `RockChips` | The rolling rocks' pooled bodies for both directors: each frame `Begin`, `Put` for every rock, `End`, and one not put is gone; `Warm` at a run's start, `Clear` when it leaves. No colliders: the sims decide the hits / their jagged shapes / the splinters |
| `RescueDirector` / `RescueRun` / `RescuePlan` / `SledTow` | Ski Rescue (see below): the places, the sled and the HUD, built one part a frame / the rules / where each skier lies and is taken / the sled along the rider's own path, in course space |
| `CourseAnnouncer` / `CourseBanner` | The section banners, in every mode, once per entry (every section with `SectionFlags.Banner`) / their words and when they are due |
| `PowerupManager` / `SpeedPerks` / `GoldSkisState` | Powerups, Nitro's timed top speed (170 km/h, easing back over its last 1.5 s) and the gold skis (`AwardGoldSkis`, `HasGoldSkis`, `OnGoldSkis`; cleared by a new run or the title) / the speed scales (gold skis 1.08) / whether the run holds the skis |
| `ShaderManager` | Runtime shader property management (not in the scene yet) |

### Design Patterns
- **Singleton**: GameManager, ErrorRecoveryManager, AudioManager
- **Observer**: Events (OnStateChanged, OnDistanceChanged, OnGameOver, OnTargetScored; the
  static `ToyEvents` for shouts and landed throws, and `WildlifeEvents` for what the animals
  do). Anything that resets the world for a new run on `OnRunStarted` should do the same on
  `OnReturnedToMenu`, so the title screen shows the top of the mountain (`ProjectileThrower`,
  `NpcDirector`, `PeopleDirector`, `PropDirector`, `WildlifeDirector` (every species' `ResetRun`),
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
- **Object Pooling**: For powerups and obstacles, throws and their splats, NPC riders, the
  people, rolling rocks, prop bits, world labels and the animals (bird flocks, elk herds, foxes, the bear, rabbits, moose, owls), and the lake's skaters
- **Component**: MonoBehaviour-based composition

### Engine-Free Cores
Rules that do not need the engine live in classes with no `using UnityEngine`
(`TerrainFeatures`, `UI/Layout`, `SkyModel`, `SkyDome`, `Art/`, `AvalancheSim`, `WindModel`,
`Audio/Synth`, `GameState.cs`, `Cosmetics.cs`, every `Logic/` folder), with a thin
MonoBehaviour applying them. That is what makes them testable outside Unity; keep it that
way when extending them.

The toy-box rules (throwing, props, NPC riders, voices, runs, cliffs and the glacier), the
marks in the snow, the animals and their achievements, the cabins and lodges, the forest, the
ground items, the ground's tint and relief, and the sky's foothills and ambient probe sit in a
`Logic/` folder beside the code that applies them, in the same namespace; the outfits are in
`Cosmetics.cs` and `Art/RiderGearArt.cs`, the gear in `Core/Gear.cs`:
- `Terrain/Logic` - `CourseMap` (with a part for each section that shapes its snow: `CourseMap.Boulders.cs`, `.Lake.cs`, `.Couloir.cs` and `.CouloirWalls.cs`, `.TreeLine.cs`, `.Cliffs.cs`, `.TrickPark.cs`, `.Lodge.cs`, `.Moguls.cs`), `SectionFlags`, `SectionLayouts`, the boulder field (`BoulderCreeks`, `BoulderCrossing`, `BoulderRamp`, `BoulderRock`, `BoulderFieldLayout`), the couloir (`CouloirProfile`, `CouloirFaces`, `CouloirRails`), the cliff section (`CliffTerraces`, `CliffWay`, `CliffField`, `CliffSectionLayout`), sheer steps (`CliffStep`, `StepOutline`, `SnowEdge`, and `DrawnSnow`, the snow the rock hangs on, kept in course heights as the world may move while a wall is built), the trick park (`TrickPark*`), the lodge (`LodgeFloor`, `LodgePlan`, `LodgeLayout`, `LodgeBoxes`, `CoffeeVisit`), the town (`TownLayout`, `TownAlley`), the long rails (`RailLine*`), `Crevasse`, the coin trails (`TerrainFeatures.CoinTrails.cs`), `RunLayout`, the cliffs (`TerrainFeatures.Cliffs.cs`), `GlacierLayout`, `GlacierMesh`, `NeighbourPropSquares`, `TerrainSurface` (the height of the snow as the chunks draw it), `StructureLayout` (the cabins and lodges), `ForestLayout` (the forest bands and thickets), `TreeMix` (the scattered trees' kinds), `GroundItemsLayout` (outcrops, stumps and logs, fences), `GroundTint` (the ground's palette coordinates), the relief (`TerrainFeatures.Relief.cs`), the frozen lake (`LakeLayout`, `LakeDressing`, `ThinIceRules`), the crags (`Crag`, `CragLayout`, `CragPlace`, `CragStyle`, `CragMix`), the 250 m rails (`LongRailSupers`), `FenceBoxes`, the A-frame cabins (`AFrameLayout`, `AFrameCabin`, `ChimneySmokeRules`), the snow belts (`SnowBeltLayout`), `BikeShopVisit`, `LayoutKey`
- `Terrain/Logic`, the newest - the tunnels through the couloir's ridges (`SnowTunnelThrough`, `SnowTunnelHood`, `SnowTunnelLid`), the ski jump (`SkiJumpLayout`, `SkiJumpSite`, `SkiJumpLog`, `SkiJumpWords`, `SkiJumpFont`, `SkiJumpScreen`), the jump gaps (`JumpGap`, `JumpGapLayout` with `.Sections`, `JumpGapLips`, `JumpGapRules`, `JumpGapWatch`)
- `Lake/Logic` - the skaters (`LakeLifeRules`, `SkatersLayout`, `SkaterGroup`, `SkatePath`, `SkateBody`, `SkaterRules`), the hockey game (`HockeyRules`, `HockeySim`, `RinkLooks`, `RinkPose`), `LakeLines`; `Lake/Curling/Logic` - `CurlingRink` (the measures and the place), `CurlingSim`, `CurlingScore`, `CurlingLevel`, `CurlingKeeper`, `CurlingKeeperPose`, `CurlingGame`, `CurlingVisit`, `CurlingStage`, `CurlingText`
- `Rendering/Logic` - `SkyFoothills` (the foothills' shape and colours), `AmbientGradient` (the ambient probe from three colours), `DayCycle` (the day, one lap long), `LightShowSight` (how far one sees over the light show), `FestiveGlow` (what the light show throws on its rider: `FestiveLamps`, two point lights that leave the snow alone), `DayProgress` (the furthest the run has come), `PhaseBanners`, `ViewPlan`, `ViewGuard`, `SoftAtlas`, `SoftMesh`, `TrailLight`, the falling snow (`SnowKind`, `SnowfallRules`, `SnowfallAir`, `SnowfallMix`, `SnowfallVertex`, `FlakeAtlas`), `JumpGapSparkle`, `SkyRanges`, `SkyFacets`, `SkyMoon`, `SkyStars`, `SkyMilkyWay`, `SkyVillageLights`, `SkyHash`, `WeatherRules`, `WeatherNow`
- `Props/Logic` - `PropLayout`, `PropMotion`
- `Npc/Logic` - `NpcArchetypes`, `NpcLines`, `NpcLineGate`, `NpcSpawnRules`, `NpcSteering`, `NpcPose` (with `NpcPose.Skate.cs`), `NpcRig`, `MogulRules` (the business mogul), `NpcZones` and `NpcDetour` (the high country), `PatrolRules`, and the people: `PersonRules`, `PersonMind`, `PersonSpot`, `PersonLooks`, `PersonLines`, `TownPeopleLayout`, `LodgePeopleLayout`, `DogStory`
- `Throwing/Logic` - `Ballistics` (with its own `Float3`), `QuickAim`, `ThrowTrigger`, `ThrowCharge`, `TriggerPull`, `StunWindow`, `ThrowTuning`
- `Audio/Logic` - `ToyCue`, `ToySounds`, `RiderVoices`, `NpcVoices`, `RiderMood`, `WildlifeSounds` (the animals' calls), `BearPanting` (the chased bear's breathing), `MusicChoice` (which track plays, and its fade), `LakeSounds`, `LakeLifeSounds`
- `Player/Logic` - `IceGrip`, `CrevasseAhead`, `CrevasseCarry` (skimming a short gap), `CrevasseRoom` (the room between the walls in a fall), `CrevasseDark`, `ChaseSlope`, `CatchShot`, `LookBackTurn`, `CrevasseCall`, `ViewFov`, `TouchCommands`, `BoardSpeed`, `SpeedSource`, `CrestPop`, `MouseSpin`, `RiderRelocation`, `SpeedFov`, `WallRules`, `CornerSwing`, `FallGuard`, `IndoorKind`, `IndoorHold`, `IndoorRescue`, `OutdoorRescue`, `PacingWatch`, `IndoorView`, `ReleaseFirst`, `MouseTravel`, `HatSpring`, `HatSwing`, `Trail*`, `JumpRules`, `AirMercy`, `BounceRules`, `RideProfile`, `BikeThrow`, `BounceFenceRules`, `SnowBeltRules`
- `Core/Logic` - `GameModes`, `Difficulty`, `CourseOriginMath`, `CoffeeRules`, `FrameRateRules`, `FramePlan`, `FpsMeter`, `PictureFile`, `GhostTape`, `GhostCodec`, `BikeShopRules`, `RideNews`
- `Sasquatch/Logic` - `ChaseCycle`, `ChaseRules`, `ChaseTuning`, `StuckWatch`, `SweatSteps`, `SasquatchLeap`, `GullyChase`, `LodgeVisit`, `SignSchedule`, `SignPrints` (and `SignAim`)
- `Tricks/Logic` - `SpinRules` (trick air, spin tiers, the short free air's steer), `GrindBalance` (Easy's lean on short and long lines), `GrindTilt` and `GrindFallRules` (Normal's and Hard's), `LandingSettle` (Easy's turn upright), `StyleMeter` (smooth tricks), `LastTrick`, `PressClock` and `TakeoffPresses` (what was pushed for the jump), `TrickMove` and `MoveMemory` (the same move again), `TrickPay`, `GrindPay`
- `Town/Logic` - `BarrelFire`, `TrafficEvents`
- `Modes/Logic` - `RockfallSim`, `RockfallLevel`, `RockfallFormation`, `RockfallGroup`, `RockfallBoulder` (the couloir's rockfall), `RockTumble`, `AvalancheFollowers`, the rescue (`RescuePlan`, `RescueRun`, `SledTow`, `SledRope`, `FlareSmoke`, `RescueEvents`), `WindTuning` (the wind by difficulty), `WindRider` (what the wind has to know of the rider), `WindShelter` (less wind between walls, none indoors), `CliffLull` (no gusts above a lip), `Ghost*` (see The Coffee and the Ending), the avalanche's wall (`AvalancheFront`, `SnowWall`, `FrontWeather`, `SnowballFlight`, `BurialScene`)
- `Powerups/Logic` - `SpeedPerks` (the gold skis' and Nitro's speed scales), `GoldSkisState`
- `UI/Logic` - world-label placement, motion, slots and style; toy sprites; hint, settings and results wording; the touch controls (`TouchPad`, `TouchPadView`, `TouchText`); the bear meter (`BearMeter`), which announcement may replace another (`AnnounceRules`) and the animals' words (`WildlifeText`); the section banners (`CourseBanner`), the mogul's words (`MogulText`), the results' news (`ResultsNews`), the display page (`DisplayText`), the difficulties (`DifficultyText`, `ChaseGaps`), the rescue (`RescueText`), the wind's arrows (`WindText`), and the coffee: `CoffeeText`, `ReceiptText`, `ReceiptPrinter`, `CreditRoll`, `CreditsText`. The bike shop's words are in `BikeShopText`; the last trick's row in `LastTrickLine`, the ride's news in `RideNoteLine`, the achievements' pop-up in `UnlockPopup`
- `Tracks/Logic` - `TrackPen` (where a moving mark lays its segments), `TrackProfile` (each mark's cross-section, width, strength and life, as a `TrackLook`), `TrackPalette`, `TrackFade`, `TrackRing`, `TrackKind`, `Footfall`, `DustCloud`, `SnowDustRules`, `DustGround`, `DustSurface`
- `Wildlife/Logic` - `WildlifeRules` (where animals may be, and their salts), `WildlifeRange` (the stretches they live on), `WildlifeMoment`, `BearStatus`; the bodies (`CritterKind`, `CritterSize`, `CritterMotion`, `CritterRig`, `CritterPose`, `CritterSkin`); the birds (`BirdRules`, `BirdPerch`, `BirdCrowns`, `BirdFlight`, `BirdRig`, `BirdTreeRing`, `BirdState`); the elk (`ElkRules`, `ElkMind`, `ElkSchedule`, `ElkState`); the foxes (`FoxRules`, `FoxBrain`, `FoxSchedule`, `FoxState`); the bear (`BearChase`, `BearSchedule`, `BearPath`, `BearState`); the rabbits (`RabbitRules`, `RabbitBrain`, `RabbitSchedule`, `RabbitState`, `RabbitRig`, `RabbitPose`); the moose (`MooseMind`, `MooseRules`, `MooseLevel`, `MooseSchedule`); the owls (`OwlKind`, `OwlRig`, `OwlPose`, `OwlRules`, `OwlSchedule`, `OwlBrain`, `OwlFlight`, `OwlPerch`); the seeing (`AnimalKind`, `SpottingRules`, `SpottingBook`)
- `Progression/Logic` - `AchievementId` (saved by number: new ones go at the end; `WildlifeSpotter` = 38 is the last), `WildlifeAchievements` (with `IAchievementKeeper`), `MogulAchievements`, `RescueAchievements`, `CurlingAchievements`, `HighScoreAchievements`, `AchievementGoals`, `LeaderboardRules`

`Tools/LogicTests` compiles every file in a `Logic/` folder without listing it, so nothing
there may use the engine.

### Deterministic Placement
A chunk must come out the same however often it is rebuilt, and neighbouring chunks must agree:
- Place things from `TerrainFeatures.Hash` / `U01(seed, a, b, salt)` of the seed and a world
  cell, with salts of their own, named as constants. Taken: chute lanes 21-24, drops 31-33,
  cliffs 41-49, runs 51-59, glacier 61-69, props 71-79, NPC riders 81-89, the cabins and lodges
  91-99 (`StructureLayout`, all nine), wildlife 101-119 (`WildlifeRules`: elk 101-105, foxes
  106-110, birds 111-113, the bear 114-117, with 118 and 119 spare; `WildlifeRulesTests` keeps
  them unique and inside the block), the scattered trees' prefabs 121 (`TreeMix`) and the forest
  122-129 (`ForestLayout`), the ground items 131-138 with 139 spare (`GroundItemsLayout`), the
  rollers 0xB0, the relief 0xB1-0xB3 and 0x5A17-0x5A1C, the course (`CourseMap`: the couloir
  141-144, the tree line 146-154, the moguls 155-157; 145 spare), the couloir's floor boulders
  160-163 (`GroundItemsLayout`), the coin trails 164-165 (`TerrainFeatures.CoinTrails`), the town
  180-189 with its traffic 190 (`TownLayout`, `TrafficSim`), its alleys 191-195 (`TownAlley`) and its people
  199 (`TownPeopleLayout`), the lifts 200-208 (`LiftLayout`), the
  slalom 210-212 (`SlalomLayout`), the long rails 235-239 (`RailLineLayout`, `RailLineLooks`), the
  sheer steps 260-261 (`CliffStep`), the animals past the mountain 280-281 (`WildlifeRules`; 282-284
  free), the glacier and the boulder field 290-301, the couloir 310-318, the cliff section 320-334,
  the trick park 340, the lodge 355-358 and 360-362 with its people 379 (`LodgePeopleLayout`), the crags
  380-393 (`CragLayout`, `CragMix` 385, their models from 386), the ski patrol 400-401 (`PatrolRules`, in the riders' second
  block 400-409), and the business mogul 89 (`MogulRules`, the last of the NPC riders' block). From 410 on: the frozen lake
  410-429 (`LakeLayout` 410-420, `LakeDressing` 421-425, its ice's picture 426), the skaters and the hockey game 430-444 (430 and 435
  taken), curling 445-449, the snow bike 450-459 and the weather 470-474 (nothing in these three yet), the 250 m rails and the fences 460-469
  (`LongRailSupers` 460-463), the A-frames 475-494 (`AFrameLayout` 475-478), the snow belts 495-499 (`SnowBeltLayout` 495-497), the
  rabbits 500-509 (`RabbitRules` 500-505), the plants 510-529 (510-515), the fog's wisps 530-539 (530-533), the great rocks
  540-549 (550-559 are free), the resort 560-589 (`ResortLayout` 560-575), the hot springs 590-591, the light show 600-639
  (600-617), `CrossTraffic` 640-642 `Film` 650-659 (650-657), the ice river 660-669 (660-664), the big rides 680-699 (canyons 686-691, mine 692, its mountain 693), the
  sleighs 700-704 (704: which rides are dogsleds), the snow gauntlet 710-712, the snow tunnels 730-739 (730 and 732-739), the icicles 740-749, the moose 750-754 and the owls 755-759 (`MooseRules`, `OwlRules`, all
  used), the ski jump 760-769 (`SkiJumpSite` 760-762) and the jump gaps 770-779 (`JumpGapLips`, `JumpGapLayout` 770-774), `MountainTermArt` 790-791, `MoraineLayout` 305, 780-789 are free, the weather 470-474 (470-472), the river's wood 672-677, the hills 800-809 (800-801), the dogsled race 810-819 (`DogRaceRivals` 810-814); the hiker has 250-255 and the crags' new styles 394-399. `SaltRegistryTests` finds every
  `const int Salt*` in the code, fails on a number used twice or outside its owner's block, and
  holds the table of blocks (from 180 up): raise `NewLast` (799) and add a row for a new owner. The first row whose name fits a
  class wins, so a new owner whose name starts like an older one's stands above it. `StructureLayoutTests`,
  `ForestLayoutTests`, `GroundItemsLayoutTests`, `ReliefTests` and `CourseMapTests` keep theirs
  unique and inside their blocks
- Four layouts come after all the others, in this order: `GreatRockLayout`, `AFrameLayout`, `CragLayout`, then
  `SnowBeltLayout`. Each asks every layout before it, one by one, and none of those asks it. Never call
  `TerrainFeatures.IsReserved` or `BlocksPark` from them (those ask them back, without end; `IsReservedByTerrain` is
  safe). A new layout that takes ground is added to the questions of all four (each has its
  own `Free`), or something will stand in it
- They keep their answers under a `LayoutKey`, the seed with the switches of `TerrainFeatureSettings` that move
  what they ask. A new switch of that kind goes into the key, or one world's answers are given for another's
- Never draw from `_seededRandom` in new code: the trees, rocks, ramps, coins and rails share
  that one stream, so one more draw moves everything drawn after it. `SpawnTrees` still makes
  the same six draws per tree; the one that picked the prefab now picks the tree's kind (`TreeMix`),
  and the prefab of that kind comes from a hash
- A thing belongs to the chunk (or cell) its position is in, so neighbours never both build it.
  A cabin belongs to the chunk that holds its drift's entry, a lodge to the one that holds its
  footprint's centre
- `SpawnObstacles` places park features (the cabins and lodges among them, after the drop
  zones), then props (`SpawnChunkProps`), then trees, rocks, ramps, coins and rails, and
  `SpawnRunFeatures` last; ground detail, the forest bands and thickets, the ground items, run
  lining and glacier detail follow while the chunk's reservations and coins are still in place.
  `SpawnRunFeatures` settles where the tree-run edge trees stand, and `PlantEdgeTrees` plants
  them later: 16 in each frame that builds no chunk, or all at once in `GenerateInitialChunks`
- A solid fence or rail leaves a way down: `FenceWaysTests` sends riders who never hop past all of them, for the mountain
  and the first cycle
- The cabins and lodges reserve their ground through `TerrainFeatures.IsReserved` and
  `BlocksPark` themselves, which every chunk asks, so whatever keeps off reserved ground
  keeps off the neighbouring chunks' buildings as well as its own. `StructureLayout` tests
  the ground with `IsReservedByTerrain` and `BlocksParkByTerrain`, since the public calls ask
  the structures and would recurse from inside it
- Props reserve their ground: each adds a chunk-local `ParkReservation` square of side
  2 × `PropLayout.ReserveRadius` to `_reservations`, so the trees, rocks, coins and rails keep
  off it; props in turn keep off the park features' reservations (`PropBlocked`)
- Each park line also notes the snow it is ridden along, 6 m either side of its axis from its
  first piece's entry through the gaps to its last piece's run-out, in a list of its own
  (`_parkLines`, read through `OnParkLine`). Only the forest and the ground items keep off it
  (`ForestBlocked`, `ItemsBlocked`): in `_reservations` it would turn later lines' pieces away
  and move the props, trees, rocks, coins and rails
- Each rail reserves its ground too (`SpawnRails`), and no edge tree stands within 3 m of a
  coin (`ReserveCoin`). Coins and rails come from `_seededRandom`, so what keeps off them can
  differ where a rebuilt chunk's coins and rails do. The edge trees, the run lining, the forest
  and the ground items reach over the chunk's edges, so they also keep off the neighbouring
  chunks' prop squares (`NeighbourPropSquares`)

### Code-Built Systems
The HUD, the menus, audio, the environment, the game modes, the world labels, the NPC
riders, the prop director, the wildlife director ("Wildlife"), the snow tracks
("SnowTracks"), the rider preview, the touch controls, the couloir's rockfall (`CouloirRockfall`),
the section banners (`CourseAnnouncer`), the origin (`CourseOriginShifter`), the 10 km bonus (`SweatBonus`),
the frame limit (`FrameRateLimiter`), the FPS counter (`FpsCounter`), the smooth edges (`ViewSurface`), the
snow dust (`SnowDust`), the race (`GhostRace`), the rescue (`RescueDirector`), the barrel fires (`TownFires`),
the people (`PeopleDirector`), the lake's skaters (`LakeLifeDirector`) and the curling (`CurlingDirector`) are created by
`SceneInitializer.EnsureSystems` and build their own objects; `ProjectileThrower`, `CrevasseWatcher`, `RideSwitcher` and
`ThinIceWatcher` are added to the player in `WirePlayerInstance`, and `BoardTracks` by `SnowTrackSystem.SetPlayer`. The
falling snow is made by `EnvironmentController`. Nothing for them
is wired in `GameScene.unity`. One MonoBehaviour per file, named after the class (several in
one file can break player builds); a large one is split into `partial` files
(`TerrainGenerator.Props.cs`, `.Runs.cs`, `.Glacier.cs`, `.Surface.cs`, `.Tint.cs`,
`.Forest.cs`, `.GroundItems.cs`, `.Course.cs`, `.AFrames.cs`, `.Belts.cs`, `.Fences.cs`, `.Sections.cs` and one for each section it calls; `GameAudioDirector.Wildlife.cs`), and helpers that need no
Unity callbacks are plain or static classes (`RiderBody`, `RiderOutfit`, the wildlife species,
`StructureBuilder`).

Order in a frame matters to them: `CourseOriginShifter` -500, `ViewSurface` -300, the physics 0,
`GameManager` 5, `GhostRace` 10, `RescueDirector` 12, the camera 20, `BoardTrail` 50, `BoardTracks` 60,
`SnowTrackSystem` 900, `Snowfall` 940, `SnowDust`, `RescueSmoke`, `TownFires`, `ChimneySmoke` and `JumpGapDirector` 950, `WorldLabels` 1000. See-through
things are drawn in this order of queue: the sky 2501-2506, the yellow and the sprayed lime 2988 and 2989 (`SprayPaintMaterial`), the marks in the snow 2990, the fog's wisps 2994 (`SoftTrailMaterial.FogQueue`), the trail 2995,
the dust 2996, falling snow 3000.

### World Space and Course Space
Unity's floats get coarse a few kilometres from the origin, so the whole world moves back under the
rider about every 4 km (`CourseOriginShifter`, execution order -500, before anything else in the
frame). A position in the scene is **world space**. The course, its sections, the chunks' grid and
every engine-free layout are in **course space**, in doubles. x is the same in both.
- Convert with `CourseOrigin.CourseZ` / `WorldZ` and `CourseY` / `WorldY`, at the edge where a layout
  meets the scene. `transform.position.z` is never the distance down the course.
- Anything that remembers a world position either hangs under a terrain chunk (chunks are moved),
  remembers course space, or adds the delta it gets from `CourseOrigin.Shifted`; unsubscribe in
  `OnDestroy`. Trails and world-space particles go through `WorldShift.Move`. The world must be moved in
  full when the handlers are done, as physics is synced once after them.
- Never keep a world height, or the step between two, from one frame to the next in work that is
  spread over frames: a move in between leaves it hundreds of metres out. Keep course heights and convert
  as the thing is placed. Chunk vertices hold course heights already.
- A new hold on the rider (a line, a lift, a cutscene) joins `CourseOriginShifter.IsQuiet`, or the
  world may move in the middle of it.
- Only `GameManager` calls `CourseOrigin.Reset`, on a run start, at the title and in recovery.
- `CourseOriginTests.AMove_TakesEveryRememberedPlaceWithIt` is where a new system that remembers a
  place is added.

### The Coffee and the Ending
The game can be finished, and the player is never told how. **Nothing a player reads may say or hint
that there is an ending**: not the README, the changelog, a sign, a hint, an achievement, a speech
bubble or a commit message shown in the game. This file is the one place that explains it.
- `CoffeeMat` calls `GameManager.BuyCoffee` once a visit (`CoffeeVisit`: the same lodge does not sell twice in a run). `CoffeeRules.Judge` answers `TooPoor` (under 100
  coins: the HUD says so and the ride goes on), `Sold`, or `SoldAndDone` when the run is past 100 km
  (`FinishKm`) with 100,000 trick points or more, 1,000,000 from Hard on (`FinishScoreOn`). `RunStats.BuyCoffee(mayFinish)` turns the last into
  `Sold` in a run without a Sasquatch (`GameModes.HasSasquatch`: Ski Rescue below Hard), which could be ridden for ever.
- A sale takes the coins, raises `OnCoffeeSale` and pauses, and `GameFlowUI.PausedPage` shows the
  receipt in place of the pause page. After `Sold`, CONTINUE resumes the ride. After `SoldAndDone` it
  calls `EndRun(RunEndReason.Coffee)`, and the credits, the results and the title follow. That run is
  saved at the sale, so closing the page on the receipt loses nothing.
- Both receipts are the same: nothing in `ReceiptText` may read `GameManager.LastSale`.
- The high-score achievements (`HighScoreAchievements`) use the same numbers as the ending on purpose. Nothing a player sees,
  and nothing in the README or the changelog, may connect the two: `ExtremeSecrecyTests` lets through only the README's row and
  the changelog's line, whole and once each.
- `ReceiptText.Build` prints fixed lines, then every other count above zero (`BuildCounts`): a new `RunStats`
  field goes in there, and `EndingTextTests` fails until it does or is named as an exception. A slip longer
  than its window slides (`ReceiptSlide`).
- The receipt and the credits show what `RunStats` counted; the credits list the points source by
  source, with the streak and speed bonuses, down to the run's total. A new `ScoreSource` goes in with
  its name in `CreditsText.LabelOf` (`EndingTextTests` fails without one), or the sum does not add up.
- The credits open with everybody on the slope (`CreditsCast`, one `CastMember` for each `NpcArchetype` and the
  Sasquatch last): a card each, `BlockLines` of the roll apart, on lines `CreditsText` leaves empty. Where a card is on
  the roll says how long ago its picture froze (`SecondsSinceFreeze`), and everything on it goes by that: the
  ride in, the flash, the bubble, the epilogue. The caption must be one of their own `NpcLines`. The epilogues are
  original, corny and kind, with no real names or film lines, and know nothing of the coffee.
- `GameFlowUI.Cast.cs` builds the cards from `MenuLayout.BuildCastCard` under the credits' page the first time it
  opens, and `CastStage` is made when the first picture is due and destroyed as the page closes.
- `RunStats.CoinsHeld` is `CoinsCollected - CoinsSpent - CoinsSpentOnGear`. The HUD and the till use what is held; the
  coin bonus and the lifetime total go by what was collected, so a coffee never costs score. `RunStats.CoinsSpent` is
  the coffee's alone; what is bought elsewhere goes in `CoinsSpentOnGear` (see What Is Ridden).
- Both pages run on unscaled time. A press that closes a page must not reach the rider as a jump:
  `JumpController` ignores the button until it has been let go once (`ReleaseFirst`).

**What finishing opens.** `PlayerProgress.BeatenHard` and `BeatenExtreme` are set by a finish on that difficulty. The
first lists Extreme on the title (`Difficulties.IsListed`, `ResolveListed`, `Next` with the progress); a Hard win from
before the million was asked is not known and does not count. After a finish on Hard or Extreme the credits lead
through a note from the Sasquatch (`CreditsText.NoteFor`), and after Extreme into the closing film
(`GameState.Film`, `SasquatchFilmGate`, `Scripts/Film`), which also gets a row on the title from then on. All of it is as
secret as the ending: `ExtremeSecrecyTests` reads the README, the changelog and every string for it.
- The film is ridden on the real slope by puppets: `SasquatchFilmScript` deals the beats, `SasquatchFilmScout` finds
  clear ground against every layout (`SasquatchFilmGround`, which no layout may ask), `SasquatchFilmBelt` moves the
  terrain between reels under a white card. `EnvironmentController.DayKm` overrides the run's hour meanwhile.
- `Restore()` gives back everything it borrowed. A new director that clears up on `GameState.MainMenu` does so on `Film` too.

**The ghost.** A run that ends with the coffee, in any mode with a Sasquatch, opens Ghost Mode for good
(`PlayerProgress.RecordRun` sets `GhostModeUnlocked` on `RunEndReason.Coffee`). The results page says so
once, and until then the title does not list the mode (`GameModes.IsListed`, `Next`). It is as secret as the
ending: `GhostSecrecyTests` fails if the README or the changelog names it, but cannot catch a hint.
- It is a Standard run beside your best one. Only Standard and Ghost runs (`GameModes.IsMountain`) are
  recorded: `GhostRecorder` marks the distance every 0.5 s into a `GhostTape`, and the tape that
  `Beats` the last is kept by `GhostTapeStore` (PlayerPrefs, one for each difficulty: "RunTape" for Normal,
  "RunTapeEasy", "RunTapeHard"; about 10 KB an hour, packed by `GhostCodec` with a version and a checksum; a
  damaged one counts as none). With no tape there is no ghost that run. `Beats` means further by more than
  `SameEnd` (30 m, or 1% of a run under 3 km), or else quicker to the last place both runs reached.
- Only the pace is raced. The tape holds no path, so `GhostRace` finds one on this run's own ground:
  `GhostStanding` has the true gap (the HUD's line), and it is always drawn at that gap, up to 850 m ahead,
  so one look says who is quicker. `GhostGap` holds what is shown at each gap: the figure from 60 m behind to
  300 m ahead, up to 2.2 times life size as it gets further off, and the light over it from 25 m on.
  `GhostSide`, `GhostView` and `GhostPlace` choose only where it is across the slope, in sight and never on
  top of the rider; its distance down the slope is never changed for that. `GhostFlight` has its jumps. It
  passes through everything but keeps out of crags.
- `GhostRider` is one mesh drawn by three materials of `Shredsquatch/Ghost Rider` (queue 2996 the tone where it is
  hidden, 2997 depth, 2998 colour). `GhostBeacon`, the tall light over it, wears the same shader with two
  materials of its own (2996 hidden, 2998 colour); `_MostFog` keeps the haze from hiding it.
- `GhostCue` decides the HUD's mark at a side edge when it is level or behind and out of view
  (`GhostCueKind`), and `HUDController` draws it on `HudLayout.GhostCueLeft` and `GhostCueRight`.
- `GhostRace` pairs `GameManager.RunMetres` with the rider's position in `LateUpdate`. Were `GameManager` to
  run before the rider moves, the ghost would shake by a frame's travel (`RunClockOrderTests`).

### The Frozen Lake
`CourseSection.Lake` is 1,280 m of nearly level ice (grade 0.04) between two snowy banks, with a lake in every lane.
- `LakeLayout` answers every question of place, as pure functions of the seed and course space: `ThinAt`, `SafeX` (the
  thick way from bank to bank), `NearestOpenX`, `AreasInRect` (`LakeAreaKind`: the skaters, the rink, the curling, the shacks...),
  `TryOutOfWater`, `TryWayRound`. Ask `On(settings)` first: most of them do not look at the settings. A new thing on the
  ice is an area of its own on thick ice, clear of the safe line (`LakeLayoutTests`)
- The ice is drawn by the glacier's own means: `GlacierLayout.IceAmount` answers for the lake too, and thin ice is
  `GlacierCell.Thin`, a third material on the same one collider
- A dunk is a wipeout, not the end of the run: the rider comes up on thick ice further on. With a hurt skier on the
  sled it ends the rescue, as any wreck does
- The skaters and hockey players have no solid bodies. `SkaterRules` judges a touch by how fast the two close in: from
  45, 35 or 28 km/h (Easy, Normal, Hard, and 45 with a sled) both go down, and below that it is a bump that takes 12 km/h
- The hockey game (`HockeySim`) is worked out in the rink's own metres and has a seed for each lake. Riding right through it pays
  250 (`ScoreSource.HockeyPass`) and the puck in a goal 500 (`HockeyGoal`), each once a lake
- Nobody skates or plays in Avalanche Mode

### Curling
A rider who slows to 25 km/h on the mat gets one game to a lake (`CurlingVisit`) against the Keeper of the ice.
- `GameManager.StartCurling` pauses the run: the state is `GameState.Paused` with `AtCurling` true, no state of its own, so
  everything that stands still in a pause does. `FinishCurling(result)` counts and pays (`CurlingPay`: 1,500 points and 25 coins
  for a win, 750 and 15 for a draw, 300 and 5 for a loss), and `ResumeGame` goes on after 3, 2, 1. A game that is left pays nothing
- The game therefore runs on **unscaled time**, all of it from `CurlingDirector`. Whatever is to move meanwhile must do so
  as well (`Snowfall.RunsWhilePaused`), and whatever checks for `Paused` to show a pause page checks `AtCurling` first
- `GameFlowUI.Curling` only shows what the game says and hands on what the player holds: one direction and one button. A page that
  loses the focus calls `LookAway`, and nothing is thrown until the player is back
- The camera is given back for the count (`ClearStage`). As the ride goes on, at 50 km/h, the Sasquatch is held off (`HoldAtLeast`), the
  slope is cleared of boulders (`AvalancheDirector.ClearSlope`) and the rider is shielded for a moment (`CrashHandler.Shield`)
- The measures are in `CurlingRink`, the Keeper's skill and the player's help in `CurlingLevel`, the words in `CurlingText`

### What Is Ridden
The board, or the snow bike that is sold at the Alpine Lodge.
- `RideProfile` holds all that differs. Anything about the ride asks `SnowboardPhysics.Ride`, and a new number goes in there with the
  board's own value unchanged. `RideKind` is saved by number
- `GameManager.VisitBikeShop` answers `TooPoor` (the HUD says how far off it is and the ride goes on), `CanBuy` or `Owned`, and for the last two
  pauses for the shop's page. `BuySnowBike` takes the savings first and then what the run holds, and saves at once
- `PlayerProgress.TotalCoins` is a count that never goes down. What can be spent is `Purse` (`TotalCoins - CoinsPaid`), which the title shows as
  "Coins saved". `RunStats.BikePrice` is only for the receipt and the credits
- The RIDE page, off the title, picks the ride and the bike's colours. A bike not bought yet can be looked at there, and leaving
  the page puts the board back

### Difficulty and Modes
- `Difficulty` is saved by number (Normal 0, Easy 1, Hard 2, Extreme 3) and picked on the title
  (`GameFlowUI.SelectedDifficulty`, kept as `LastDifficulty`). `GameManager.CurrentDifficulty` is set before
  `OnRunStarted`, so a listener may read it there. What it changes: the chase (`ChaseTuning`, `ChaseGaps`),
  Easy's landings and touches (`Difficulties.TricksCannotWreck`, `LandingSettle`, `AirMercy`), staying on a rail
  (`GrindTilt`), how hard a fence may be hit (`BounceFenceRules.WreckKmh`), the thin ice (`ThinIceRules`), a touch on the lake
  (`SkaterRules`), the curling (`CurlingLevel`), the storm's wind (`WindTuning`), how straight a belt has to be ridden, the size of
  the rockfall's groups, the patrol's help, and who comes in Ski Rescue.
  Ask `Difficulties.IsHardOrMore`, never `== Difficulty.Hard` (`DifficultyReachTests`).
- The best distance, the best trick score, the rescue's bests and the top runs are kept for each
  (`PlayerProgress.BestDistanceOn`, `LeaderboardManager.GetTopEntries(type, count, difficulty)`, 100 entries
  each). The fields and keys from before belong to Normal, so nothing was migrated. Unlocks go by the best of
  them all.
- `GameModes` answers what a mode has: `HasSasquatch`, `HasRockfall`, `CountsForBests`, `IsMountain`,
  `IsListed`. Ask it rather than comparing modes. A mode's name for the player is `DifficultyText.Name(mode)`,
  never `mode.ToString()`.

### Ski Rescue
- `RescueDirector` finds the ground, moves the sled and tells the HUD; `RescueRun` holds the rules,
  `RescuePlan` the places (four on the upper mountain, then three on every lap of the course, the second of them from the
  lake's near bank and the last to the Alpine Lodge, all others to a patrol hut; nobody lies on the ice) and `SledTow` the sled's way. All of them work in
  course space.
- A skier is picked up within 6 m, and one left 12 m behind is missed: they wait 400 m further on while
  500 m are left to tow them, else it is on to the next one. The sled follows
  the rider's own path 4.6 m behind and takes a tenth off the top speed (`SpeedSource.Tow`). The view goes
  behind the rider for the tow (`FirstPersonCamera.SetTowing`), and the view key still works.
- A wreck with a skier aboard ends the run with `RunEndReason.PatientHurt`; `RunStats.RescueMetresLeft` is
  what was left to ride. One brought in pays 1,000, and the
  last one a share of it for how far they got (`ScoreSource.Rescue`).
- If only the drawing fails, the rules and the HUD go on without a sled; if the rules fail, the ride goes on as
  a plain run. One warning each.
- The patrol wears the word PATROL and no other sign.

### Saving

Three things are saved, each by its own rules:

- **The progress**: `PlayerProgress`, achievements, boards, looks and tapes, JSON in PlayerPrefs. In a browser PlayerPrefs is a file that reaches the disk some time after `Save()`, so a closing page can lose the last write.
- **The run** (`KeptRun`, `GameManager.Kept.cs`): `KeptRunKeeper` has it written down every 5 s, on pause, when the page is hidden and after a purchase. PlayerPrefs `KeptRun`, and in a browser also localStorage `shred.run`, which is written at once. `KeptRunRules.Pick` takes the newer. Every run has a name; as it is recorded its name goes into `LastBankedRun` (the last 8) in the same write as the progress, so it counts once. An ended run stays in the page's copy, marked `Over`, until the next one.
  - Whoever holds run state outside `CurrentRun` writes it in `OnRunKept` and takes it back in `OnRunContinued`. The rules are `Keep`/`Restore` methods on the engine-free class. Whatever pays once per place needs a `KeptRun` field, or it pays again after a reload.
  - `OnRunFound` comes once per run left behind, a few frames after the start, before it is counted or ridden on. Nothing from elsewhere may come into the progress before that (`CutOffWaits`).
  - Raise `KeptRun.CurrentVersion` when old runs can no longer be ridden on. They are then counted instead.
- **The account's copy** (`AccountSave`, web only): the page hands the game a text and is handed one back. `AccountCopy` decides, `SaveMerge` adds two saves up, `SaveText` writes and reads the text. Counts are kept for each device (`DeviceCounts`), so the sum never counts a run twice. It is taken over at the title only.
  - A new field in `PlayerProgress`, `LeaderboardEntry`, `LocalLeaderboardData` or `DeviceCounts` needs a rule in `SaveMerge` and a higher `SaveText.Version`; two tests fail until both are done. A new look goes into `SaveLooks.Keys`, a new hint into `AccountShelf.HintKeys`.
  - A build that meets a newer version leaves the account alone.
  - Page to game: `SendMessage('AccountSave', 'Take', text)`, empty when the account has nothing. Game to page: `shredsquatchSaveReady()`, `shredsquatchSave(text)`, `shredsquatchSaveAgreed()`.
  - Board pictures never leave the device.

`NoKeptRuns` turns the keeping of runs off for every test; tests of it turn it on and off again themselves.

### Error Handling
- `ErrorRecoveryManager` counts exceptions, and when they go on (5 or more in 10 s, at least 2 s from the
  first to the last: `RecoveryRule`) it ends the run and goes back to the title, which then says so
  (`GameManager.RunCutShort`). At most once a minute and three times a session. An error that is only
  logged, the engine's own included, never ends a run
- A mesh for a `MeshCollider` must stay readable: `ArtMeshFactory.BuildMesh(..., forCollider: true)`.
  Without it the Editor works and a built player has no collider and logs an error, so only a browser
  run or `ColliderMeshTests` shows it
- `SessionNotes` leaves a line on the web page every two seconds saying what the game is doing, for the
  play page's crash log
- Use `ErrorRecoveryManager.TryExecute()` for critical operations
- Implement `IRecoverable` interface for components that can recover from errors
- Try-catch patterns in critical systems
- Optional systems (props, run lining, cliff rock, crevasse walls, NPC riders, throws, the
  marks in the snow, each animal species, the forest bands and thickets, the ground items,
  the cabins and lodges, the A-frames, the snow belts, the lake's dressing, its skaters and the curling, the falling snow, the
  course's dressing and its coin trails) catch their own failure, log one `Debug.LogWarning` (warnings are
  not counted) and switch themselves off with a latch such as `_propsFailed`; the run goes on
  without them. Without `StructureBuilder` a chunk still gets its halfpipes and park lines.
  The ground's tint does the same for its material and for the chunks' palette coordinates
  (`_tintMaterialFailed`, `_tintFailed`), and the chunks then draw plain snow. An outfit that
  fails to build falls back to the classic one, which throws snowballs
  (`RiderAnimator.OutfitFailed`)

## Key Configuration

### Constants
Most tunable game values are in `Assets/Scripts/Core/Constants.cs`:
- Physics settings (gravity, carving, momentum)
- Trick scoring and combo multipliers
- Terrain generation parameters
- Sasquatch AI behavior
- Target points and the Sasquatch's stun (`Constants.Targets`)

The toy-box systems keep their numbers beside their rules: `ThrowTuning`, `NpcSpawnRules`, `PropLayout`,
`RunLayout`, `GlacierLayout`, `RiderMood`. The sections keep theirs in their layouts (`BoulderCreeks`,
`LakeLayout`, `CouloirProfile`, `CliffTerraces`, `TrickParkLayout`, `LodgePlan`), the long rails in `RailLineLayout`,
`LongRailSupers` and `RailLineLooks`, the price of a coffee and the end of the game in `CoffeeRules`, the frame limits in
`FrameRateRules`. So do the marks in the snow (`TrackProfile`, `TrackPen`, `TrackFade`) and the animals
(`WildlifeRules`, `BirdRules`, `ElkRules`, `ElkSchedule`, `FoxRules`, `BearChase`, `BearPath`,
`BearSchedule`, `RabbitRules`); the bear's tag pays `Constants.Targets.BearTag`. The world's dressing keeps its numbers
in `StructureLayout`, `ForestLayout`, `TreeMix`, `GroundItemsLayout`, `GroundTint`,
`TerrainFeatures.Relief.cs` and `SkyFoothills`. `TerrainFeatureSettings` turns the cabins and lodges
(`Structures`), the relief (`Relief`), the course's sections (`Sections`) and the rollers' growth with the
grade (`RollerGrowth`) on and off, and holds the cabins' and lodges' chances (`CabinChance` 0.75,
`LodgeChance` 0.85). The course keeps its numbers in `CourseMap` and its parts,
`TerrainFeatures.CoinTrails.cs`, `RockfallSim` and `MogulRules`; the riding in `BoardSpeed`, `CrestPop`,
`SpinRules`, `RiderRelocation`, `JumpRules`, `BounceRules` and `SpeedPerks`; the day in `DayCycle` and
`MusicChoice`; quick throws in `QuickAim` and how a throw is held in `ThrowCharge`. Flips, landings and
combos are in `FlipRules`, `LandingJudge`, `ComboRules`, `TrickMove`, `TrickPay` and `GrindPay`; the deep carve in `CarveRules`; kicker timing
in `TakeoffRules`; wipeouts in `WipeoutRules`, slow bumps in `TreeBump`; the chase in `ChaseRules` and, by
difficulty, `ChaseTuning`; grind lines in `GrindLineRules`; the town, lifts and slalom in `TownLayout`,
`TrafficSim`, `LiftLayout`, `SlalomLayout` and `SlalomJudge`, its alleys in `TownAlley`; the riders in the
high country in `NpcZones`, the patrol in `PatrolRules`, the people in `PersonRules`; the rescue in
`RescuePlan` and `RescueRun`. The lake's are in `ThinIceRules`, `SkaterRules`, `LakeLifeRules` and `HockeyRules`, the curling's in
`CurlingRink`, `CurlingLevel` and `CurlingPay`; the snow bike's in `RideProfile` and `BikeShopRules`; staying on a rail in `GrindTilt`;
fences in `BounceFenceRules`; the crags' mix in `CragMix`; the A-frames in `AFrameLayout` and `AFrameCabin`; the snow belts in
`SnowBeltLayout` and `SnowBeltRules`; the wind in `WindModel` and `WindTuning`; the falling snow in `SnowfallRules` and `SnowfallMix`. Smooth tricks are in
`StyleMeter`, the high scores in `HighScoreAchievements`, the jump gaps in `JumpGapRules`, the ski jump in `SkiJumpLayout`, the
moose in `MooseRules` and `MooseLevel`, the owls in `OwlRules`, the seeing in `SpottingRules`.
`TerrainFeatureSettings.Lifts`, `.Slalom`, `.RailLines`, `.Crags`, `.AFrames`, `.SnowBelts` and `.JumpGaps` (the gaps and their ramps) switch those off; a test that switches every layout off needs them all.

### Input
`PlayerInput` builds its actions in code (`CreateDefaultInputActions`). The asset
`Assets/Input/ShredsquatchControls.inputactions` is assigned nowhere and lacks the newer
actions (Throw, Aim, Crosshair, View, SpinMouse, LookStick; it has LookBack); if it is ever assigned, its
`Gameplay` map replaces the built-in actions and any action missing from it does nothing.
- Keyboard and mouse: A/D steer, W tuck, S brake, Space jump (a tap hops; held it jumps higher and tucks),
  Q/E deep carve on the snow for as long as they are held and rodeo in the air, A/D spin in the air (once
  a steer held through the take-off is let go; so does the mouse, except while aiming), W/S flip in the
  air on a fresh press, 1-4 grab, Esc or P pause, the mouse looks around (on the snow, and in a short free
  air until `SpinRules.SteerAirGrace`)
- Throwing: F or left click throws, further the longer it is held (`ThrowCharge`: it goes when let go, or
  by itself after 0.45 s; `PlayerInput.ThrowPressed` is the frame it goes; pellets keep firing while
  held), hold right click to aim, C toggles the crosshair, V toggles the chase view (saved in settings)
- Gamepad: left stick steers, tucks (forward) and brakes (back), and spins and flips in the air; right
  stick looks, left trigger brakes, south button jumps, west tucks, bumpers deep carve on the snow and
  rodeo in the air, d-pad grabs, Start pauses; the right trigger throws by how long and how far it is
  pulled (`TriggerPull` sets the pellets'), hold north to aim, right stick press toggles the crosshair,
  Select toggles the chase view
- Touch (`TouchControls`): a left-thumb stick where the thumb lands (steer; up tucks, down brakes; held at
  the rim 0.4 s it deep carves until it comes in from there; in the air it steers until
  `TrickController.FullSpinAir`, then spins and flips; no rodeos), JUMP, GRAB (each press the next grab),
  THROW (a tap tosses short, a longer hold throws further when let go; dragged it aims), VIEW, II pause,
  and a drag anywhere else looks. While `ControlScheme.Touch` is on, `PlayerInput` ignores the mouse and
  the camera never locks the cursor; keys and gamepads still work, and the first key or button turns touch
  off

## Performance Guidelines

- Use object pooling for frequently spawned objects
- Cache GetComponent calls in Awake/Start
- Use PropertyToID for shader property access
- Avoid FindObjectOfType in gameplay code
- Target 60 FPS for WebGL builds. The limit in Settings is 60, 120 or 240 (`FrameRateRules`), so nothing
  may count frames for time: background work that takes a share of each frame scales it as
  `SynthBudget` does
- Terrain chunks: load 512 m, unload 768 m, one chunk built per frame
- Planting is set per hectare in `TerrainGenerator` (`TreesPerHectare`, `RocksPerHectare`,
  scaled by the zone's density). Each scattered tree is its own object with a collider: the
  forest zone held about 770 of them in the loaded area and the Editor reported about 1,300
  draw calls a frame there, measured before the forest bands, ground items and buildings were
  added. Raise the numbers with that in mind
- The forest bands and thickets cost a chunk at most 5 meshes, 2 of them casting shadows, and
  12,500 triangles (`ForestArt.MaxTriangles`; past that the trees `ForestLayout` keeps last, a
  band's back row first, are left out), drawn to 320 m, plus one object holding a capsule for
  each trunk 4 m or taller. The ground items cost a chunk at most 8 meshes and 5,000 triangles
  between their two objects (`GroundItemsLayout.MaxParts`, `MaxTriangles`; the fences go in
  first, then the stumps and logs, then the outcrops) and at most 8 outcrops; the outcrops'
  boulders cast shadows and show to 400 m, the rest casts none and shows to 240 m, and box
  colliders that turn the same way share one object
- A chunk's tree line is at most 24,000 triangles (16,000 with `TerrainGenerator.LightTreeLine`, on the Low quality level or a phone,
  drawn to 224 m with no canopy shadows), built over the frames that build no chunk. The course's height
  terms add about 0.2-0.7 ms to a chunk's height pass on a desktop, mostly `RollerGrowth`, which
  can be switched off to recover it; the coin trails about 0.005 ms a chunk. The three day music
  tracks add about 0.27 s of synthesis while loading (spread over frames) and about 9 MiB of audio
- A town chunk is at most 31,000 triangles (19,500 light: `TownArt.MaxTriangles`), built over idle frames.
  The street and everything solid, the alleys' things included, always goes in, then the string lights,
  the shops' backs, the alleys' lights and lamps, then gardens and the rest while there is room, so a new
  street-side extra belongs in `TownArt.Tier1Order`
- Limits for the built sections, triangles a chunk (light in brackets): boulder field 23,000 (14,500),
  trick park 20,000 (12,000), lodge 28,000 (18,000), sheer rock faces 6,000 (3,000), one long rail
  4,000, and a 250 m one 7,000 in its two halves (`RailLineArtTests`), the lake's trees 12,000 (6,000) and one of its shacks 320
  (200). The lake's dressing shows to 288 m, small things to 220 m (light: 200 and 140 m). Solids go in before anything that is only looked at, so nobody rides through a wall that is
  still to come
- Flat faces closer than about 0.1 m can show through each other from afar. Keep decals at least 0.15 m off a wall (`TownArt.WindowGap`), and leave
  `FirstPersonCamera.NearClip` at 0.14 m (the rider's arms come to 0.147 m)
- A cabin is at most 8 draw calls and under 3,000 triangles, a lodge at most 10 and under
  6,000, a log ramp at most 5 and under 2,500 (`StructureArtTests`). The ground's tint adds no
  draw call (`GroundTint`). The foothills are one mesh of 3,462 vertices and
  5,760 triangles, built once and recoloured with the dome and ridges only when the sky has
  changed enough to show
- A crag is 3 draws and under 1,300 triangles, drawn to 560 m (light: 2 draws, under 470, or 600 for a pair of legs, 400 m;
  `CragArtTests`). At most one stands in a 128 m cell. An A-frame cabin shows to 320 m (light 200 m), a snow belt, under 1,200
  triangles (light 900), to 340 m (240 m). A dressed rider is at most 43 renderers
- A rider's or a person's body is one skinned mesh of 500-1,800 triangles. The people are 16 actors at most (8 on
  the Low level or a phone), shared by the town and the lodge
- The board's designs are painted when first shown, one face at a time: keep a `Canvas` method cheap, as the
  menu waits for it
- Allocate nothing per frame while riding: throws and their splats, prop bits, NPC riders,
  world labels and the animals come from fixed pools, and physics queries that return several
  hits use the `NonAlloc` calls with buffers made once
- In a browser garbage is cleared only when a frame is over, and the managed heap never shrinks: whatever one frame
  makes is memory the page keeps. So a model that is only made into a mesh draws into borrowed lists
  (`new ModelBuilder(name, true)`, `ArtPart.Borrow`) and is given back (`ArtModel.Release`) once it is one
- Physics auto-sync is off, so a ray or sweep meets what moves by its transform (the
  Sasquatch, NPC riders, the animals) where the last physics step left it. A query that must
  hit them calls `Physics.SyncTransforms` first, once a frame (`ProjectileThrower.SyncPhysics`)
- Model meshes and materials come from `ArtMeshFactory` (NPC bodies from `NpcBodyCache`, the
  animals' from `CritterBody`'s cache and `BirdFlock`'s one mesh), built once and shared.
  What is only looked at (ground detail, run lining, crevasse walls) is one collider-free
  object per chunk; cliff rock is one object per chunk too, with a box collider (tagged
  `Rock`, on `Obstacles`) for each solid piece
- Glow comes from emissive parts (run bulbs, Christmas tree lights, crevasse wand tips, the
  bear's collar, the windows of the cabins and lodges), not `Light` components; the code adds only
  the headlamp and the settings preview's two lamps
- Props animate from 250 m of the rider until they are 270 m away, and are hidden past 430 m
  until they are back within 400 m (`PropDirector`); each NPC rider is one skinned renderer
  (`NpcBodyCache`), and so is each animal and each bird flock (`CritterBody`, `BirdFlock`).
  Every mark in the snow is in one mesh drawn in one call (`SnowTrackSystem`), and so are all the falling flakes
  (`Snowfall`, whose mesh is only built again for another screen shape or quality level)
- What is on the lake is shared: ten bodies for the skaters and the hockey players (six light), one draw each, and one curling
  set that goes from lake to lake

## Common Tasks

### Adding a Course Section
1. Append it to `CourseSection` (the numbers are used in props' ids, so never reorder them) and give
   it a row in `CourseMap.Rows` where it is ridden, with its offset, length, grade, ramps, title and
   `SectionFlags`. Every later section moves, and so do the starts written in the README
2. Its own shape goes in a `CourseMap.<Section>.cs` part called from `SectionHeight` (flag
   `OwnGround`): a pure function of the seed, the cycle, x and v (metres into the section), exactly 0 on
   its first and last row, or a cliff opens at the seam. The snow is a 4 m grid: a rise of 2.5-7 m in
   one cell is drawn as a slope too steep to ride and too low to hang rock on. Nowhere a rider
   can stop may fall by less than 0.04 a metre, or a stopped rider stays there
3. Place what stands on it in an engine-free layout with `IsReserved`, `BlocksPark`, `Blocks`, `BlocksRider` and
   `RailLines`, and add it to all five in `SectionLayouts`. The layout must never ask
   `TerrainFeatures.IsReserved` or `BlocksPark`, `LiftLayout` or `RailLineLayout`: they ask it, some with a
   lock held, so that recurses or deadlocks. `Blocks` keeps pickups off, `BlocksRider`
   says where a fallen rider may not be put down: only what really stands there, or they are sent far
   up the hill to find open snow
4. Dress the chunks from a `TerrainGenerator.<Section>.cs` part through three seams in
   `TerrainGenerator.Sections.cs`: `X_AddChunk` (the chunk's own frame: only plan), `X_Continue` (one
   piece of work on a frame that built no chunk, solids first) and `X_ForgetChunk`. A chunk can go while its
   work waits. A seam that throws is logged once and switched off
5. Upright rock goes through `RockFaces_Queue` with an outline from `StepOutline`: the snow slopes
   across a whole cell where the rock is sheer, so every lip needs its snow cap. Give long walls blocks
   at least 6 m wide, or the triangles run out
6. Give it a banner subtitle (`CourseBanner`), a sign row (`PropLayout.SectionRowZ`), a long rail and a
   block of salts in `SaltRegistryTests`
7. The day's length follows the lap. Use `CourseRows` in tests, add the section to `LaysOwnCoins` if its layout lays
   coins on reserved ground, give it a row in `PlantLayout.Sections` and `FogWispLayout.Sections`, and raise
   `KeptRun.CurrentVersion`, since the sections below it move
8. Test that a rider let go anywhere at the top comes out at the foot, and that every landing is
   clear, for many seeds (`LodgeLayoutTests` and `CliffSectionLayoutTests` show how)

### Adding to the Alpine Lodge or the Trick Park
- Work in the plan's own frame (x from the lane's centre, v metres into the section). `LodgePlan`'s
  add methods flip x for a mirrored lodge, and nothing else may
- Anything solid is tagged `Rock` on `Obstacles` and marked `LodgeWall`, or a touch at speed is a wipeout.
  Floors and roofs to ride are on `Ground` and marked `SignedDeck`, so they pull like snow; other decks
  speed a board up both ways (a shop's roof in the upper hall has a `RoofDeck` instead). A wall under a
  deck stops 0.65 m below it, or the rider catches on it at the edge
- The `IndoorZone`s tile the whole footprint, courtyards and roofs included (`IndoorKind.OpenAir`), as
  they also keep the Sasquatch, the boulders and the rescue right. Only `IndoorWatcher` refreshes them
- `LodgeLayoutTests` prove that there is no spot a rider cannot ride out of and that every way
  through meets the coffee mat
- The shop's `BikeMat` lies in the same court, a second mat well away from the first (`LodgeBikeShopTests`): keep both clear

### Adding a New Trick
1. Add trick definition in `TrickController.cs`
2. Update scoring in `Constants.cs`
3. Add input mapping if needed in `PlayerInput.CreateDefaultInputActions`
4. Give it a pose in `RiderPoseSolver` (`Player/RiderPose.cs`; grabs are a
   `GrabStyle` entry) and cover it in `Tests/Editor/ProceduralAnimationTests.cs`

### Adding a HUD Element or Menu Row
1. Declare the node in `HudLayout` / `MenuLayout` (ids are constants there; menu rows
   also go in the page's item list)
   Keep the bottom centre clear: the FPS counter stands there on its own canvas
   (`UiDisplayPageTests`). `AnnounceRules.TitleSize` shrinks a long announcement to fit its box
2. Drive it from `HUDController` / `GameFlowUI` through the `UiView` setters
3. Place it for upright screens too if it needs another spot there: the Tall build
   (`HudLayout.Build(UiFormat)`, `MenuLayout.BuildTitle(UiFormat)` and the like) moves
   the Wide nodes with `UiScreen.Move`, never adds or renames one. A menu row or text
   also needs a spot in the pages' phone versions (`MenuLayout.BuildTitle(format, true)`
   and the like), which move the same nodes again and resize them for a finger
4. Run `dotnet test Tools/LogicTests`: `UiLayoutTests` fails if it leaves the canvas at
   any tested aspect ratio, or overlaps another top-level HUD element at 16:10 or wider,
   and `PhoneLayoutTests` does the same at phone and tablet sizes, sideways and upright.
   It also checks that upright the HUD keeps the sightline clear and keeps what is always
   on screen out of the lower 45 %, where the thumbs are, and that the phone menus' rows
   are a fingertip tall and their longest texts fit

### Adding a Sound
1. Add the id to `SoundId` (one-shots before the loops, a new loop just before `StormLoop`)
   and render it in `SoundSynth` (loops must be seamless). One for the loop mix also needs a value at the end of
   `AudioLoop`, and `AudioManager.LoopCount` (9) goes up with it
2. Add its row to the table in `AudioSynthTests`. `AudioWildlifeTests` pins the animals'
   sounds as one block (`BirdFlush` right after `CrevasseSquash`, `FoxHide` right
   before `EscapeRoar`) and checks that the last one-shot of all, `DogBark`, stands right before
   `WindLoop`: a new one-shot goes after `DogBark` and takes its place in that check. After `ChargeFull` come the lake's (from
   `IceGroan`), the skaters' and the hockey game's (from `SkateScrape`), curling's (`StoneClack`, `StonePush`), the bike's (`BikeBell`,
   `BikeClatter`), `BeltOn`, the rabbits' two, `PlantRustle`, `SpringSplash`, `SasquatchMunch` (its bites are `CatchMeal`'s table, which the gait reads too) and the three of `SecretSounds`, made only once `SecretCode` is on. Then `SleighBells`, the icicles' two, the mini games' (from `DartThrow` to `PuckKnock`), `GauntletHorn`, `GapCleared`, the moose's three, the owls' two, `DogBark` (made with the sleighs' clips, since the dogsleds bark too) and `AvalancheRush`. The loops are Wind, Snow, Grind, Breath, Rumble, Ice, Stone, Sweep, Belt, Storm
3. Play it from `GameAudioDirector` (`AudioManager.Play`, `PlayPitched`, `PlayUi`, or
   `SetLoop` for a bed)

### Animation
Characters are animated procedurally; there are no Animator controllers or clips.
`RiderAnimator` and `SasquatchAnimator` build their bodies at runtime (`RiderBodyArt`, `SasquatchBodyArt`) and pose
them from pure solvers (`RiderPoseSolver`, `SasquatchGait`) using the shared
two-bone IK and damping in `Procedural/ProceduralAnimation.cs`. NPC riders are posed by
the engine-free `NpcPose` (`Npc/Logic`), with its own two-bone IK (`NpcMath` in
`NpcRig.cs`), onto one skinned mesh per archetype (`NpcBodyCache`); it also poses the patrol's
snowmobile rider and the people on foot (`NpcKit` in `Art/`: Riding, NoSkis, OnFoot). The elk, the bear and
the foxes are posed by the engine-free `CritterPose` (`Wildlife/Logic`) on one shared 19-bone
rig (`CritterRig`), each animal one skinned mesh (`CritterBody`, built by `SkinnedBodyBuilder`
from `WildlifeArt`); a bird flock is one skinned mesh from `BirdArt`, its birds seated on the
crown by `BirdPerch` and flown by `BirdFlight`.
Keep the solvers free of scene access so they stay unit-testable.

### Creating a New Obstacle
1. Create prefab in `Assets/Prefabs/Obstacles/`
2. Register in `PrefabRegistry.cs`
3. Add spawn logic in `TerrainGenerator.SpawnObstacles`

The rider crashes into a collider only if its object, or that object's parent, is tagged `Tree` or `Rock`
(`CrashHandler.IsObstacle`); nothing further up is looked at. Above 50 km/h
(`Constants.Speed.CrashThreshold`) that is a full crash, and slower it is a graze: a spray of powder and
20 km/h off, at most once in 0.75 s. Solids built in code are tagged `Rock` on the `Obstacles` layer (10):
the cliff rock, the forest's trunks (`ForestTrunks`; the scattered prefab trees keep `Tree`), the ground
items' boulders, stumps and logs, the cabins' walls and plinths, and the lodges' boxes and plinths. Give a
new one the same. A long wall the rider is meant to brush past also gets a `LodgeWall` (the couloir's
rock, the trick park, the Alpine Lodge, the crags, the A-frames, the lake's shacks and the snow belts' cabins and arches have it).
A fence, or the side of a rail, is none of this: build it with `FenceSolids` (`Span`, or `Root` and `AddBox`), which puts boxes on
`Obstacles`, **untagged**, under a root marked `BounceFence`, and never tag it `Rock`, or a touch at speed is a wipeout again. A
rail's solid side opens while the rider rides it or has just come off (`GrindLineGate`), so hand its boxes to the
line (`GrindSurface.SideColliders`). A roof to land on is a separate object on
`Ground`, untagged, with a `RoofDeck` on the collider's own object. The solid under it is `Rock` with a
`RidableTop` and stops at least 0.2 m below it, so the board meets the roof first. A deck with a spring crashes a
rider who goes straight into its side (`CrashHandler.HitsVehicle`), as the solid does: a board stepping
up meets the deck first. Put no `SignedDeck` on
a roof with a valley: other decks pull a board both ways, so nobody gets stuck in one. Whatever looks for
the snow uses `RoofDeck.TryGround`, not a bare ray, or it finds a roof. The Sasquatch knocks over or
destroys what is tagged `Tree` when it runs into it, and Avalanche Mode's boulders destroy it, so a shared
object such as a chunk's trunks would go all at once; bird flocks perch only in the art kit's trees tagged
`Tree` (`BirdSpecies`).

`PowerupSpawner` keeps coins and powerups 1.5 m from any collider tagged `Tree` or `Rock` on
`Default` or `Obstacles`, and out of the cabins' and lodges' solid parts
(`StructureLayout.Blocks`), and off fences, the long rails' ground, the A-frames and the snow belts. It steps a coin line or a powerup up to 24 m sideways to clear
them and leaves out what is still blocked.

### Adding or Changing a Model
Models are code, not assets. `ArtLibrary.Build(kind, variant)` returns an `ArtModel` made
with `ModelBuilder`; a prefab shows one through its `ModelArt` component.
1. Add the kind at the END of `ArtKind` (prefabs store the number) and its variant count
2. Build it in metres, origin where the prefab's origin is, inside the prefab's collider.
   Triangles face outward when the normal is `cross(b - a, c - a)`; transform calls nest
   like a hierarchy (`Translate` then `Rotate` then `Scale`, then the shape)
3. Give parts that should be recoloured or glow their own part name and finish. A part can wear one of
   the made textures (`Texture(ArtTexture.Wood)`; merged parts of one name need the same one), with
   `Grain(x, y, z)` for the way the wood runs, and be shaded round with `Soft(creaseDegrees)`. The textures are
   greys that only darken a little and give the colour back (`ArtTextureArtTests`), so pick colours as before
4. Put `ModelArt` on the prefab root with that kind; leave the placeholder renderers in
   place (they are the fallback and are hidden at runtime)
5. `ArtLibraryTests` checks every kind and variant; pin the new kind's number there

### Adding a Park Feature
1. Terrain shapes go in `TerrainFeatures.HeightOffset`: world XZ only (no chunk
   indices or RNG state), exactly zero outside a footprint that stays inside
   its cell or lane, and faces under 40°, or a sheer step of one 4 m cell with rock hung on it (`CliffStep`).
   `HeightOffset` adds the relief on top, so
   give the new shape its own fade in `ReliefRoom`, as the chutes (40 m), runs (30 m
   beside, 64 m past the ends) and drops and cliffs (48 m across, 64 m along) have
2. Rideable solids go on layer `Ground` with root rotation pitch/yaw only and
   unit scale; parent them with `TerrainChunk.AdoptObject`, not `SpawnObject`
3. Launch volumes are trigger BoxColliders on `Ignore Raycast` with a `RampZone`. A ramp the rider
   jumps from gets its band, lip stripe and zone from `ParkFeatureBuilder.AddTakeoffZone`; only
   drops and cliffs auto-launch. A rail-like thing to grind comes from `GrindLineBuilder.Build`
4. Grindable boxes get a `GrindSurface` and a `RailType` value appended at the
   END of the enum
5. Never tag them Tree or Rock. A model drawn on a rideable piece, such as the log
   ramp's logs, has no colliders and is never tagged `Rail`
6. Add no `_seededRandom` draws; use `TerrainFeatures.Hash`
7. Keep off the cabins and lodges: test the piece's body and landing against
   `TerrainFeatures.BlocksPark`, which holds a cabin's body and landing fan and a lodge's
   footprint with 12 m round it, as `FootprintClear` does at three points across six
   stations from 8 m above the entry to the end of the landing. A kicker, the log ramp
   included, is only built where its landing area plus a margin stays clear of every
   cabin's and lodge's solid parts
8. A new `ParkPiece` goes at the end, with its entry in each per-piece table
   (`KickerWidth`, `KickerAngle`, `KickerSlopeLength` and `KickerRamp`, which keep places
   for the boxes, then `Footprint`, `After`, `Gap`, `BodyHalfWidth`; keep the kicker tables
   first, as `Footprint` and `BodyHalfWidth` are built from them; a new kicker also needs a case in `IsKicker` and `KickerIndex` and a slot in `_kickerMeshes`, and a new box a case in `BoxIndex` and an entry in `BoxProfiles`) and a weight in each tier of `PieceWeights`.
   Each tier's weights sum to 1 (`ParkFeatureBuilderTests`)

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
3. Pay points with `GameManager.ScoreTarget(kind, points, position, label)` (anything else that
   pays goes through `AddBonusScore(points, source)`, never `ScoreSource.Other` for something with a name) and count the
   object as paid only when it returns true (it returns false outside a run), so each object
   pays once (`PropBehaviour.PayOnce` does this). Pay for a shot inside `OnShot`: the hit
   marker turns gold only when the target paid while the shot landed (`ShotLanded.Paid`), and
   white when it reacted without paying. The points go into the trick score through
   the same path as every target, and `OnTargetScored` brings the popup and the score sound:
   play only the hit's own `ToyCue`, and do not also call `HUDController.ShowBonus`
4. A new kind goes at the END of `ScoreTargetKind` (`Core/GameState.cs`), with a `ScoreSource` at the end of that enum. From
   `Snowman` to `SlalomGate` the two run in step, and `RunStats.SourceOf` counts on it; after them come `Curling`, `HockeyPass` and
   `HockeyGoal` (26-28), so a new kind needs a case of its own in `SourceOf`, or its points are booked as curling.
   What is paid with no target (`AddBonusScore`) has a source alone; the last are `JumpGap` 37 and `MooseDodge` 38.
   Add that source's name in `CreditsText.LabelOf`, its points in `Constants.Targets` and a popup colour of its own in `LabelStyle.KindColor`
   (`UiLabelStyleTests`)
5. A prop derives from `PropBehaviour` (it registers with `PropDirector` and reacts only
   during a run); give its `PropKind` a place in `PropLayout`, a `ReserveRadius` no larger
   than `NeighbourPropSquares.Reach` (4 m; `NeighbourPropSquaresTests`) and a build in
   `PropFactory`

### Adding an Outfit or Toy Colour
The outfits are Classic, Toy Soldier, Spiky Merc, Snow Bunny, Lost Hiker, Neon Rad, Yule Grump and
Scrooge; the toy colours (the toy soldier's plastic and pellets) are Green, Tan, Blue, Grey, Red and Black.
Outfits and toy colours are saved by number, so their enums only grow at the END.
1. Append the outfit to `RiderSkinType` (`Core/Cosmetics.cs`) and to `RiderLook`
   (`Art/RiderGearArt.cs`) under the same name (`RiderOutfit.LookOf` matches them by
   number), and add its row to `Cosmetics.RiderSkins`: free (`UnlockKm` 0), a one-line
   blurb, and only the toy soldier shoots pellets. Names in the game are original: the
   homages are in the look, never in the words
2. Build its look in `RiderGearArt.Outfit`: a colour for every `RiderSlot`, gear on the
   sockets within `TriangleBudget` (2500, the hat not counted, a cape and a cane counted; 2,900 triangles and 22 renderers with the hat), a cloth for each slot that has one
   (`ArtTexture`), and for a thrower a snowball
   (`RiderGearShow.Snowball`) on `HandRight`. A pellet shooter's rifle is `RiderGearShow.Drawn`
   gear on `Weapon`: the rider poses by the rifle it wears (`RiderOutfit.HasRifle`), while the
   thrower picks pellets by `ShootsPellets`. `RiderGearShow.InHand` gear is in the right hand while
   `RiderPose.RightHandFree`, and the same thing as `Slung` on `Torso` is on the back otherwise. `HoldsHat` makes the
   left hand hold the brim at speed (`HatHold.Grip` must lie on it). `HasCape` hangs `CapeArt`'s cloth from the torso
   Head gear goes in `RiderLayer.Face` or `RiderLayer.Hat` (`RiderGearArt.Heads.cs`), and `TakesHat` says
   whether the player's hat may take the place of its own; `TakesExtras` follows it, for goggles, gloves and hair: eyewear and
   hair are then gear in `RiderLayer.Eyewear` and `RiderLayer.Hair`, and the face needs eyes. Model no board and no boots: `BoardArt`, `BindingArt`
   and `BootArt` are every outfit's, and `BootColor` is the boots' colour until the player picks one
3. Give it a voice: a `RiderVoices.Profiles` row in outfit order (pitch, small and big
   cheer); a cheer of its own is a new `SoundId` rendered in `SoundSynth.Voices.cs` (see
   Adding a Sound). Its pitch must sit at least a semitone from every other outfit's, whatever
   the toy colour, above the toy soldier's and below the snow bunny's
4. A toy colour goes at the end of `ToyColor`, with its plastic and shade in
   `Cosmetics.ToyColors` and a pitch in `RiderVoices.ColorPitches` more than 1% from every
   other that still keeps the toy soldier a semitone from every other outfit
5. `CosmeticsTests`, `RiderGearTests` and `VoiceOutfitTests` check the order, the slots, the
   budget and the voices

### Adding a Board Design or a Hat
1. A design is a `Canvas` method in `BoardGraphics.*.cs` and a line in `PaintTop` or `PaintBase`. x runs 0-1
   across the board and y 0-5 from nose to tail; paint edge to edge, at any size
2. Append it to its enum in `Core/Gear.cs`, below `Picture` (100): they are saved by number. Add its row to
   the table there, with a name of at most 10 letters
3. A hat is a `HatStyle` with its shape in `HatArt.Styles.cs`, within `HatArt.TriangleBudget` (900, pom and braids
   included), and its row in `Gear`
4. Goggles, gloves and hair go the same way, in `GoggleArt`, `GloveArt` and `HairArt` (a name of at most 12 letters)
5. `BoardGraphicsTests`, `HatArtTests`, `GearTests` and `GearTextTests` check the rest. No brands and no real
   people in a design or a name, but for ALIBI, which the owner asked for

### Adding a Jacket or Pants
1. Append it to its enum in `Core/Gear.cs` (saved by number) and its row to `Gear.Jackets` or `Gear.Pants`: a
   name of at most 10 letters and a blurb of at most 92 characters. The Classic rider alone wears them, and
   they are free
2. Its shape goes in `ClothesArt.Jackets.cs` or `ClothesArt.Pants.cs`, its pattern in
   `ClothesPaint.Patterns.cs`: a mask that the two picked colours dye. A shape that depends on the other garment
   says so in its `RiderGarment` key, as the same key is always the same mesh
3. `ClothesArtTests` (4,700 triangles for a pair), `ClothesPaintTests`, `GearTests`, `GearTextTests` and
   `RiderWardrobeTests` (all pairs) check the rest

### Adding a Mode
1. A new value goes last in `GameMode` (runs are saved with it) and in `GameFlowUI.Modes`, where it stands on
   the title. Answer for it in every rule of `GameModes`
2. Give it its words in `DifficultyText`, and a best of its own in `PlayerProgress` if `CountsForBests` says no
3. Its rules go in `Modes/Logic`, with a director created in `SceneInitializer` that does nothing in the other
   modes. New `RunStats` fields go on the receipt (`EndingTextTests`)

### Adding an NPC Archetype
1. Append it to `NpcArchetype`, raise `NpcArchetypes.Count` and the count pinned in `NpcArchetypesTests`,
   and add its `NpcArchetypeInfo` row: a plain descriptive title (never a real person's or a film's
   name), its style (`NpcStyle`: skier, boarder, snowmobile, on foot), a voice of the eight (0-7, which may be
   shared), bubble colour, pace, swing and crouch, and if it needs them a size and a wobble.
   The business mogul and the two of the patrol are last and are never rolled: `NpcArchetypes.Pick` rolls only
   the first `RoamingCount` (14), and `MogulRules` and `PatrolRules` place the others. A new roaming character
   goes before the mogul and raises `RoamingCount` as well as `Count`. A new `NpcStyle` needs its case in `NpcPose.Solve`,
   `NpcRig.RestReach`, `NpcArt.BuildBone` and `NpcRider.MarkTrack`
2. Add its lines to `NpcLines` in the same place: at least 2 for each mood (Chatter, Cheer,
   Angry, Scared), 8 to 12 in all, at most 40 characters each, original and family-friendly
   (`NpcLinesTests`)
3. Dress it in `NpcArt.OutfitFor` with at most `NpcArt.MaxParts` (8) surfaces and 500-1,800 triangles,
   inside `NpcRider.BodyBounds` (`NpcArtTests`)
4. Give it a caption (one of its own lines), a pose and an epilogue in `CreditsCast`, in the same place
   (`CreditsCastTests`; `CreditsCastStageTests` fails if it does not fit its picture)
5. How it rides a section of the high country is up to `NpcZones`, not the archetype

### Adding a Person or a Line for One
1. A look is a row in `PersonLooks` (a shape, tones and who they are cast as); the palette has room for 64 rows
   and 39 are taken. A new shape is a `PersonShape` with its case in `NpcArt.People.cs`
2. A line goes in `PersonLines` under its `PersonMoment`, at most 40 characters, and nothing about the coffee
3. A place to stand is a `PersonSpot` planned in `TownPeopleLayout` or `LodgePeopleLayout`, off the ways riders
   take. A ground check asks for the snow with `RoofDeck.TryGround`

### Adding a Thing to the Alleys
1. Append its kind to `TownItemKind` and describe it once in `TownArt.Alley.cs` (`AlleyPartOf`): what is drawn, what
   is landed on and what is run into all come from that
2. Place it in `TownAlley`, which keeps a lane 13 m wide clear, and let `TownAlleyTests` and `RoofRideTests` ride it

### Leaving a Mark in the Snow
Every mark goes through the one `SnowTrackSystem` (`SnowTrackSystem.Instance`). Its marks
share one world-space mesh drawn in one call: a ring of 4096 segments of ten vertices each
(`TrackRing`), written over oldest first, so the mark to go is the one long behind the rider
(with several riders at speed it wraps before a 40 s print or slide has faded; `NpcRider.TrackBehind` keeps
riders more than 40 m behind from laying any).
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
   take it; `Carve`, `Skis` and `Snowmobile` share the groove's), its cross-section in `TrackProfile`, and a
   colour that still reads against the snow (`TrackProfileTests.ThePalette_ReadsAgainstTheSnow`)
6. `SegmentCount` and `CountOf` look through the whole ring: they are for tests and
   screenshot scripts, not for code that runs every frame

### Adding an Animal
The `WildlifeDirector` owns one `WildlifeSpecies` per kind of animal (`Birds`, `Elk`,
`Foxes`, `Bears`, `Rabbits`, `Moose`, `Owls`) and calls them from its own `Update`: `Tick` while a run is on (dt at most
0.1 s), `Coast` while the results are up (the animals carry on quietly: place nothing, pay
nothing, raise nothing), nothing while paused or at the title, `ResetRun` on both run
events, and `WarmUp` one species at a time at quiet moments (`WildlifeRules.CanWarmUp`). A
species that throws is switched off with one warning and its animals cleared away; the
others carry on.
1. Derive from `WildlifeSpecies` with an `internal` constructor that takes the director,
   create it in `WildlifeDirector.Awake` with the other seven (in `_species`, with a public
   property such as `Birds` for scripts and tests), and override `Name`, `ActiveCount`, `Tick`,
   `DespawnAll` and `Shift` (the world has moved: add the delta to every world position it keeps). As needed, override `Coast`, `ResetRun` (reset the run's own state and
   call the base, which despawns everything) and `WarmUp` (build one thing a call; true when
   nothing is left). Pool the animals and allocate nothing per frame
2. Place by distance down the slope with `Director.Roll(a, b, salt)` (the run's seed) and
   salts from `WildlifeRules`: 118, 119 and 282-284 are spare (`WildlifeRulesTests`,
   `SaltRegistryTests`; the rabbits, the moose and the owls have blocks of their own, `RabbitRules`, `MooseRules` and `OwlRules`).
   Animals stay on the stretches of `WildlifeRange` (the mountain from `WildlifeRules.StartZ`, 500 m, to
   `LimitZ`, 8800 m, and the tree line and the moguls of every cycle), in course z, on `Director.IsOpenSnow` (off reserved ground, and off the groomed runs unless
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
   `CritterRigTests`, `CritterPoseTests` and `WildlifeArtTests`. An animal that moves in a way of its own can have its own rig, as the
   rabbits and the owls do (`RabbitRig`, `RabbitPose`, `RabbitBody`; `OwlRig`, `OwlPose`, `OwlBody`)
4. Never call the audio, the HUD or the achievements: raise news with
   `Director.Tell(new WildlifeNews(...))`, which says nothing once the run is over, and let
   them listen to `WildlifeEvents.Happened` (a listener never raises news itself). A new
   `WildlifeMoment` goes at the end, with its call at the same place in `WildlifeSounds`
   (`AudioWildlifeTests`); `TryGet` is false for a moment without a call. An owl's news says which owl it was in
   `WildlifeNews.Animal`
5. The animal's root (the body's parent) implements `IShotTarget`; the body's trigger capsule
   is on `Default`, untagged, so throws hit it and the rider rides through. A hit startles the
   animal (a running bear stumbles), throws up snow with `Director.Puff` and returns true, for
   no points: the bear's tag and the moose's missed charge are the only things an animal pays (`ProjectileThrower` leaves the
   rabbits and the owls out of the quick aim, as they are right in front of what the rider means to hit). `CritterBody` is the
   `IMovingTarget` the aim leads. An animal that runs from a near miss subscribes to
   `ToyEvents.ShotLandedAt` in `OnEnable` and unsubscribes in `OnDisable`
6. Give it a public scripted spawn that works with `Spawning` off, as the others have on
   `WildlifeDirector.Instance`: `Birds.SpawnFlock(Collider tree)`,
   `Elk.SpawnHerd(Vector3 at, int count, float facingYaw)`,
   `Foxes.SpawnFox(Vector3 at, float facingYaw)`,
   `Bears.SpawnBear(Vector3 at, float headingYaw)`, `Rabbits.SpawnRabbits(Vector3 at, int count, float facingYaw)`,
   `Moose.SpawnMoose(at, yaw, look)` (look 0 full palms, 1 young bull, 2 cow), `Owls.SpawnOwl(OwlKind kind, Vector3 seat, float facingYaw)`
   and `Owls.SpawnOnMound(Vector3 at, float facingYaw)`. `BearChaseTests` and screenshot scripts
   kept outside the project call these by name, so keep their names and signatures. Their
   yaws are degrees about +Y from +Z (0 faces down the slope, 180 up it); the tracks'
   `headingRad` and `yawRad` and `CritterBody.FootfallYaw` are radians. `SpawnFlock` takes
   the slot of the flock gone longest, else flying longest, else sitting longest
   (`BirdRules.Stamp`). `SpawnBear` over a chased bear ends that chase with no news, so a
   listener that follows a chase also watches `WildlifeDirector.Bear.Active`, as the
   breathing (`GameAudioDirector.Wildlife`) and the bear hint (`TutorialPrompts`) do; which
   news ends a chase is `BearChase.EndedBy`
7. To be seen, a species overrides `Show(WildlifeSpotting eyes)` and calls `eyes.Look(kind, head)` for every animal that is
   out. A new kind goes at the end of `AnimalKind` with its range, key and name in `SpottingRules`; if meeting it is
   seeing it, its moment gets a case in `SpottingRules.Met`
8. Statics that hold objects or delegates are reset in a `SubsystemRegistration` method, as in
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
3. A shader that only code asks for (`Shader.Find`) is left out of a build unless a material in the scene uses it.
   Add it to the always-included list in `ProjectSettings/GraphicsSettings.asset` and to `IncludedShadersTests`, and give
   it one variant (no `multi_compile`, no `shader_feature`), or the web build carries every one of them. Soft Trail,
   View, Ghost Rider and Snowfall are there; Snow Ground is reached through its material on `TerrainGenerator`
4. Have a fallback for when it is missing or does not run, with one warning
5. SnowSparkle, SnowTracks, SasquatchFur, CoinGlow, PowerupGlow and AuroraBorealis are used by nothing, and
   `ShaderManager`, which would drive them, is not in the scene

## CI/CD

GitHub Actions workflow in `.github/workflows/ci.yml`:
- Engine-free logic tests (`dotnet test Tools/LogicTests`)
- EditorConfig compliance checking
- Unity project structure validation
- Code analysis and pattern detection
- Security scanning
