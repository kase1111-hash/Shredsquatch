# Changelog

All notable changes to Shredsquatch will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Weather: most of a run is clear, and now and then snowfall, fog or a short
  snowstorm comes over the mountain. Every run has its own (`WeatherRules`)
- WEATHER and FOG on the display page. WEATHER picks one for the whole run, and
  FOG sets how thick the fog is at least, in every mode. A snowstorm outside
  Storm Mode pushes nobody. In fog the game draws only as far as you can see
- Avalanche Mode on Normal and Hard has a wall of snow that chases you in the
  Sasquatch's place. Fog, heavy snow, powder and snowballs overtake you as it
  gets near (`AvalancheFront`, `SnowWall`)
- Caught by the avalanche, you end up half buried in the snow, and if you wait
  the ski patrol skis down and starts to dig you out (`AvalancheBurial`)
- A night sky to look up at: a bright Milky Way, more than three times as many
  stars, which glimmer slowly, and a moon with a face. It comes up over the
  hills, drifts across and sets, and it changes from night to night (`SkyMoon`,
  `SkyMilkyWay`, `SkyStars`), over the lights of a few far villages
- Small and medium hills in the open ground, from about a metre to six metres
  high. You ride over them like any other snow (`HillLayout`)
- Dogsleds on some of the groomed runs: a musher and a team of huskies, down a
  way marked with orange and blue wands, with points for a close pass or a jump
  over (`DogTeam`)
- Dogsled racing: four teams race down the whole mountain, and every ice river
  you come back to is a lap. Three rival mushers get quicker with every lap,
  there are splits at every part of the mountain, coins for your place, and a
  best lap for every difficulty. The streets are free of cars for it, and a race
  that is cut off goes on in the same lap (`DogRaceDirector`, `DogRaceLine`)
- A dogsled to ride, pulled by a team of huskies, with its own speed, bends, brake,
  tracks and sounds, and a view that shows the whole team (`PlayerDogSled`)
- A sled camp at the head of every ice river (`SledCampScene`)
- A MOUNTAIN GUIDE, on the title and in pause: twenty mountain words with a
  picture of each, how to say it, what it is, where to find it on the way down
  and how to stay safe (`GlossaryText`, `GlossaryShots`)
- The start is a busy mountain top now: a warming hut with guests on its
  terrace, a ski patrol hut, a ski school, a ski rental, a trail map, racks,
  flags, a line of people at a working chairlift and groups that stand and talk,
  on both sides of the belt and behind the title screen too (`SummitLayout`,
  `SummitArt`)
- The lift attendant, the ski patrol, the ski teacher, a kid and a granny have
  tips for you as you set off. You hear up to three a run, and different ones
  next time (`LiftAdvice`, `AdviceClock`)
- Something to land on past every small ramp of the jump gaps: a rail or a log
  to grind, a house, a deck, or a block that runs out into a rail. Come down on
  it and ride on along it, and the gap pays half as much again. A touch is
  enough on Easy, Normal asks for 3 m and Hard for 8 m (`JumpGapLanding`)
- Features of real mountains: a bergschrund at the head of every glacier and a
  moraine at its foot, verglas on the rock slabs, a cornice and fans of scree in
  the couloir, a chimney, a dihedral, an off-width crack and a moat in the purple
  and orange walls, hoarfrost by the frozen lake, and a wind slab below the mine's mountain
- Jump gaps: five in every lane of every section, and more on the drops, cliffs,
  cabin roofs and canyon lips of the open mountain. A quiet sparkle marks the
  take-off, and clearing one shows its name and pays 250, 400 or 600 points by
  its width, once a run. You may miss the far edge by 2 m on Easy, 1 m on Normal
  and half a metre on Hard. Small ramps stand where there was nothing to jump
  from (`JumpGapLayout`, `JumpGapLips`, `JumpGapDirector`)
- A ski jump on the last lip of the cliffs, one in every 512 m lane: a start
  gate, two iced tracks, a table, a red line at 120 m, a judges' tower, flags
  and a small crowd. The tracks bring a board up to about 118 km/h and hold it
  in line, and braking stops the push. A lamp board over the outrun counts the
  metres and shows what the trick paid (`SkiJumpLayout`, `SkiJumpDirector`,
  `SkiJumpBoard`)
- SMOOTH tricks: keep turning through most of a jump of 0.8 s or more, land it
  clean or stomped, and the trick pays a quarter more. A hint says so once
  (`StyleMeter`)
- A moose beside the slope now and then, in every mode but Avalanche Mode. It
  warns you when you come too near, charges once, and knocks you down if it
  touches you. Making it miss pays 300 points, and a throw sends it off
  (`MooseSpecies`, `MooseMind`, `MooseLevel`)
- Brown owls on the trees and snow owls on stumps, logs, stones and mounds. They
  turn their heads after you and glide off when you come near (`OwlSpecies`,
  `OwlBrain`)
- A list of the eight kinds of animal you have seen, kept over all your runs. A
  line tells of each new one (`WildlifeSpotting`, `SpottingBook`)
- Three achievements for high scores in one run (`HighScoreAchievements`):
  100,000 points, 500,000 points and 1,000,000 points
- An achievement for seeing every kind of animal, Wildlife Spotter, which makes
  39 in all
- Blue spruces and tall ponderosas with orange trunks among the evergreens
  (`EvergreenArt`, `ForestLayout`)
- New sounds: the moose's snort, hooves and hit, the owls' hoot and wings, and
  three glass notes for a gap cleared
- The catch is seen before its results: the view goes to the Sasquatch and the
  rider for 2.5 seconds, and any press after the first 0.6 brings the results at
  once. A rider caught in the air comes down first (`CatchShot`, `CatchScene`)
- The Sasquatch gives signs before it comes: a far roar at 1 km, a nearer one at
  3 km, and a line of giant footprints down the snow before each
  (`FirstSigns`, `SignSchedule`, `SignPrints`)
- Look back: hold B, or click the left stick (`LookBackTurn`)
- VIEW and CAMERA MOTION on the display page. The calm camera does not shake,
  tilt, roll, kick or widen, cuts where the view would glide, and keeps the red
  edge of a close chase faint and steady
- A count of 3, 2, 1 before a paused ride goes on, also after a coffee and on
  CONTINUE, when the rider is at 10 km/h or more. The pause key in the count
  leads back to the pause page, and a jump pressed in it and held charges as the
  ride goes on (`CountIn`)
- RAIL TO RAIL!: jump from one rail to a different one and the second grind pays
  twice
- A bail says what went wrong: UPSIDE DOWN, UNDER-TURNED, OVER-TURNED, SPIN CUT
  SHORT, OVER-SPUN or SIDEWAYS (`LandingJudge`)

### Changed

- The far mountains have lit and shaded sides, snow and rock, a glow at sunset
  and mist in their valleys, and the foothills are forests of single trees. The
  sun goes down behind them and comes up again; it used to fade out above them
  (`SkyRanges`, `SkyFoothills`)
- The ice river runs through a thick, dark wood now. Snowy spruces stand on both
  banks, and the river is the way through. From among the trees, slanted chutes
  lead back down to the ice (`IceRiverWood`)
- The giant footprints before the Sasquatch comes lie further apart, and are
  smaller and softer in the snow (`SignPrints`)
- Avalanche Mode's line on the title tells what comes after you on the
  difficulty you picked
- The mine runs through a real mountain instead of a snow mound: 80 to 90 m of
  jagged rock and snow with many peaks, a gorge at either end of the tunnel and
  the winding tower on a ledge over the way in. It is solid: ride through it or
  round it (`MineMountain`)
- On Hard far more rock comes down in the couloir: groups twice as often, two
  more rocks to a group, a leading rock of up to 2.6 m in radius, and one group
  in four off both walls at once with a way down the middle. One warning is over
  before the next one begins. A slow rider meets as many as a fast one, and a
  great rock rolls over the low stones on the gully's floor instead of breaking
  on them. Easy and Normal are as they were (`RockfallLevel`)
- A run kept from before this version is counted instead of offered to ride on,
  as the mountain has changed under it. Records, coins and gear stay
- The couloir's snow tunnels go through the rock into the next gully. A hood of
  snow with two lanterns and a NEXT GULLY board stands at the way in, to one
  side of the gully, and the Sasquatch follows you through. Falling rocks break
  on the hoods, and the steel cables keep clear of them (`SnowTunnelThrough`,
  `SnowTunnelHood`)
- Marshmallows are easier to read and to toast. The needle on the bar is your
  hand alone, and the green is where the heat is right and moves with the fire.
  Eight marks show how golden each side is, one thing is said at a time, and a
  short pull brings a golden one home. The green is wider and the fire calmer
  on every difficulty (`ToastGame`, `ToastLevel`, `ToastText`)
- The HUD has a new look: soft panels, rounded bars, and a coin beside the coins.
  The score panel has a row for the last trick, which flashes gold when it is
  the best of the run. The Sasquatch's head closes in along the chase bar, with
  ticks where the danger rises (`HudLayout`, `LastTrickLine`)
- An achievement comes up as a pop-up that says what it was for, how many you
  have and which one is next (`UnlockPopup`, `AchievementGoals`)
- The lime on the takeoffs is sprayed on with a can, and so is the colour on the
  boxes and the trick park's boards (`SprayPaint`, `SprayBoards`)
- The rider's arms stay low and quiet in a jump. A throw is a full overarm swing,
  on the board and on the snow bike, and the right hand closes round a snowball,
  a cane or the toy rifle (`ThrowSwing`, `HandGrip`)
- Doing the same move over and over pays less and less, flips, rodeos, grabs and
  grinds too: half, a quarter, then a tenth, landing bonus and all, counted among
  the run's last 8.
  Another grab or flip direction is no new link, and the popup says AGAIN.
  Scores already on your boards stay as they are (`TrickMove`, `MoveMemory`)
- Grinds belong to the combo: it waits on a rail, and a completed grind of 9 m
  or more is a link, paid at its multiplier over the first 60 m (`GrindPay`)
- On Easy the Sasquatch no longer catches a rider who stays up and keeps moving:
  it comes close and falls back, and catches one who falls near it, stands,
  brakes or crawls. A gap it leaves by itself does not count as a close call
  (`ChaseRules.Leashed`, `CloseCallWatch`)
- Warnings with an arrow say GO LEFT or GO RIGHT, for crevasses, icicles,
  rockfall and the snow gauntlet, and never flicker between the two
  (`HazardText`, `CrevasseCall`)
- The take-off cue says LET GO! while the jump is held
- The hint to daze the Sasquatch comes when it is near enough to hit, and names
  the look-back key. Everybody gets it once more
- RESTART and END RUN take a second press with keys, mouse and gamepad too once
  the run is past 1 km
- On a phone held upright a run starts behind the rider until the player picks a
  view, and the tip box lies in the sky instead of over the slope
- The total score is shown in whole points, a thousand times the old number
  (90.0 is now 90,000)
- The BALANCE meter's warning flashes three times a second instead of six

### Fixed

- Characters running round two cabins in a row no longer turn back and forth
  between them and into a wall (`AFrameLayout`)
- The signs on the frozen lake no longer flicker. Their words lay too close to
  their boards, and so did the mats' arrows, the shacks' windows, the rink's
  lines, the scoreboard, the slalom banners, the patrol hut's name and the
  town's welcome board: all stand at least 2 cm clear (`PropArt.DecalLift`). And
  kilometres down the course the depth the picture is sorted by was rounded too
  coarsely to tell even that apart: it is drawn finer now (`SteadyDepth`)
- A flip, spin or rodeo pushed together with the jump's release works at once, on
  keys, gamepads and touch. A longer tuck or carve still waits to be let go
  (`TakeoffPresses`)

## [1.0.1] - 2026-12-25

### Fixed

- Marshmallows no longer burn while the bar is in the green. The bar now shows
  the heat where the marshmallow is held: in the green a side turns golden and
  stays golden, below it stays pale, and above it burns. The fire rises and
  sinks, so the stick has to follow it, and a tap moves it only a little
  (`ToastGame`, `ToastLevel`)
- The game needs far less memory in the browser: about 50 MB less on the title
  screen and in a ride. The pieces of the mountain are now built in buffers used
  over and over, where each used to leave megabytes behind (`ArtLists`,
  `ArtMeshFactory`)
- The Sasquatch's breathing no longer goes on for ever after it catches you. It
  is heard cracking and crunching for three seconds instead, and then it is quiet
  (`SasquatchAI`, `CatchMeal`)
- The four legs of a lift station can be ridden between. An unseen wall used to
  stand across them (`LiftArt`, `LiftDirector`)
- The controller rumbles in the browser too, in Chrome and Edge, and in Safari on
  a Mac. Unity itself cannot do that there, so the page does (`PadRumble.jslib`,
  `RumbleMixer`)
- The evening, night and morning tracks can be heard: the chase track used to
  play over them for nearly the whole ride. It now takes turns with the day's
  track (`ChaseMusicRule`)
- A slow rider pushing against a rock or a tree side that leans uphill no longer
  stands there for ever (`TreeBump`)
- String lights were missing on the last row of shops in Hollypine
- A finished run is not lost any more when the browser closes before it has
  written its file: the page keeps a copy, and the run counts at the next start
- In a run started within half a minute of loading the game, the Sasquatch
  hunted as on Normal, whatever the difficulty (`SasquatchAI`)
- The rider leans the same way as the marker of the balance meter on a rail,
  and falls off on that side. The body used to lean the other way (`RiderPose`)
- Slow riders no longer get caught on ledges in the rock faces of the cliff
  section (`RockFaceArt`)
- A boulder in the couloir could lean on the foot of a wall. They all lie on
  the gully floors now (`GroundItemsLayout`)
- The trick park has no nearly level spots left where a slow rider could come
  to a stop (`CourseMap`)
- Coming down on a car, a shop, a lift station, a gondola's cabin, a log
  lodge, a cliff cabin or a shop in the Alpine Lodge's upper hall is a landing
  now, not a crash. Only their sides and walls still crash you (`RoofDeck`,
  `RidableTop`)
- The other riders ride again below the town. They used to stop for good above
  the first glacier (`NpcZones`)
- A run in the browser no longer ends by itself in the boulder field, some
  11.5 km down. The ice ramps had no solid deck in a built game, only in the
  Editor, and the errors logged for them set off the error recovery, which
  went back to the title without a word. The ramps can be ridden now
- An error that is only logged never ends a run. One that keeps coming back
  still does, and the title then says what happened (`RecoveryRule`)
- Snowflakes were drawn as squares. They have shapes of their own now (see
  Changed)

### Added

- Snow tunnels, about 500 m long, on the glacier, in the couloir and in the tree
  line: banked walls that nobody wrecks on, skylights to drop in through, ice
  ribs, lanterns, coins up both walls, and a hump to ride over
  (`SnowTunnelLayout`, `SnowTunnelRide`)
- The ice river, a thirteenth section between the boulder field and the lake,
  2,304 m long: ice with holes to ride on, a wide glowing tunnel under it, logs
  that lead up and down between the two, signs for both ways, and coins on both
  (`IceRiverLayout`)
- The ice tunnel's hanging and falling icicles, icicle showers, and clear blue
  ice to dodge (`IcicleDirector`, `ClearIceLayout`)
- A snow gauntlet on the ice river: a snowball fight between two gates, scored
  and paid at the finish (`YukigassenDirector`, `YukigassenSim`)
- Canyons on the open mountain, the first between 1.3 and 2.5 km down in or
  beside the start's lane, and way-boards to canyons and mine shafts
  (`CanyonShape`, `BigRideSigns`)
- Mine shafts: twin rails through a lantern-lit tunnel, a second chance between
  the rails, walls that wreck at speed, a hillock and winding tower to ride over
  and under (`MineShaft`, `TwinRailRules`)
- A game corner in every Alpine Lodge with darts against the regular, marshmallow
  toasting at the hearth and table shuffleboard, and ice fishing on the frozen
  lake, by keys, gamepad, mouse or touch. The run waits meanwhile
  (`MiniGameDirector`)
- Four more giant rocks: the Spire, up to 130 m high with a snowy path wound up
  it; the Eye, a gate that watches you come; the Organ, a hall of basalt pipes to
  ride through; and the Toadstool, with lit windows and room to ride under its
  brim (`GreatRockLayout`)
- Three sledders among the other riders: a kid on a wooden sled, someone in an
  inflatable tube, and a parent and child on a toboggan
- Sleigh rides with passengers on the groomed runs, and Santa's moving sleigh on
  the light show's drive, behind reindeer (`SleighDirector`)
- Old tracks on every groomed run, from everybody who came before (`OldTracks`)
- The light show's colours fall on whoever rides through it, and on what is after
  them: two soft lights go with the rider (`FestiveLamps`)
- The sides of the light show are filled: fifteen new kinds of lit things from
  the drive's bulbs out to the next lane (`LightShowArt.Edges`)
- A skin tone for the rider: eight of them, on MY GEAR's HAIR & SKIN page.
  Classic, Lost Hiker and Neon Rad wear it (`Gear.SkinTones`)
- Six achievements, and records for the gauntlet and the mini games. Saves from
  before still load
- The title is drawn in letters of its own: hairy, snowed on, with something
  living in the Q (`TitleArt`). Menu buttons and panels are snow-topped slabs, and
  the row you are on grows hair (`RowDress`)
- **A new Sasquatch**: smooth limbs under shaggy fur, hands with fingers, bare
  feet, a face, a mouth that opens, and a painted coat for each of its four skins
  (`SasquatchBodyArt`, `SasquatchCoat`)
- **Goggles, gloves and hair** to pick on MY GEAR, with a page and colours each: six
  choices of goggles (NONE among them), five of gloves, and a ponytail, pigtails or
  long hair that stream back with speed, lift in the air and bounce on landings. The
  Classic, Lost Hiker and Neon Rad outfits wear them (`GoggleArt`, `GloveArt`,
  `HairArt`, `HairSwing`)
- Six more board tops (KOI, DRAGON, TROPIC, YETI, STAINED, COMET) and six more bases
  (SWIRL, SUNBURST, SCALES, TIGER, SHARK, DONUTS)
- **Two outfits**, both free: Yule Grump, a mossy grouch in a red coat, and Scrooge,
  with a top hat, a cane and a cape that flies out behind him. At speed he holds on
  to his hat, on the board and on the snow bike (`RiderCape`, `HatHold`)
- **The mountain resort**, between the Alpine Lodge and the moguls: tall
  apartment houses in four looks with a way straight through the middle, 44
  shops, busy streets with signals, wide pavements with little folding signs to
  dodge or to knock flat with a snowball (150 points), and hot springs with
  steam, bathers and real drag. With planter kickers, handrails and a roof to
  ride (`ResortLayout`, `HotSpringLayout`, `FoldingSigns`)
- **The light show**, between the glacier and the boulder field, always at
  night: a lit drive in every lane, nine hedge figures wrapped in bulbs, three
  tunnels of light, and Santa's North Pole with a toy workshop, a sleigh and a
  29 m tree. Families, elves and Santa have lines of their own, and coins lead
  the way (`LightShowLayout`, `LightShowLamps`)
- A carol over the light show, "Jingle Bells" (1857) in an arrangement of its own
- **Traffic lights** at every crossing in Hollypine, four to a crossing, and
  cars both ways on the cross streets that keep to them: nothing crosses while
  your light is green or yellow. With stop lines, crosswalks and brake lights
  (`StreetPlan`, `CrossTraffic`)
- Six styles of shop front in Hollypine, with icicles, shutters, bays and signs
- Six new shapes of crag (ledges to ride over, slabs that kick you into the air,
  tunnels, basalt pipes, balanced tors and blue seracs) and four huge rocks: the
  Great Table with three decks to hop down, the Bridge, the Narrows and the Prow
  (`CragStyle`, `GreatRockLayout`)
- Four new kinds of crevasse: snakes, forks, ladders of short rungs, and bowls
  with a snow bridge and a line of coins over it. The foot of the ice is no
  longer empty (`CrevasseKind`)
- A fast board skims over a gap too short to fall into (`CrevasseCarry`)
- Twelve kinds of small plants in patches over the open mountain, the banks and
  the shores. They puff and rustle as you ride through; only a tall dwarf pine
  is solid (`PlantLayout`)
- A few clouds that drift in the colours of the hour, and wisps of fog in the
  hollows, over the creeks, along the lake, at the foot of the couloir and by the
  hot springs, blue against the snow of the hour. They come and go gently, can
  always be seen through, and keep clear of thin ice (`SkyClouds`, `FogWisps`)
- The trick park has four more long rails a lane, a line of its own down each
  edge, a snow cat to ride over, a two-tier box, a 40 m box, a stair rail, a
  rail that climbs, and padded barrels to tap in the air (`TrickParkLayout`,
  `BonkBarrel`)
- Tree stumps and broken trunks stand behind the trick park's fences
- A hiker in red and white stripes hides somewhere along the course. There is an
  achievement for tagging him with a snowball, a pellet or your board
  (`HikerLayout`, `HikerAchievements`)
- **Your run is saved while you ride**, every few seconds. Close the page, or
  have it closed for you, and the title says CONTINUE with how far you had
  come: ride on from the same place with your distance, time, score, coins, gold
  skis and the Sasquatch where it was. Start a new run instead and the old one
  still counts (`KeptRun`, `KeptRunKeeper`, `CutOffText`)
- **Progress that follows you** in the web build, where the page around it has
  an account to save to: runs, coins, bests, boards, achievements, unlocks and
  looks. What two devices have is added together and nothing counts twice.
  Board pictures, volumes and display settings stay on each device
  (`AccountSave`, `SaveMerge`)
- **A frozen lake** between the boulder field and the couloir, the first
  12.6 km down: 1.3 km, nearly flat, and most of it ice. Pale ice is thick. Dark
  ice with orange flags is thin: it holds a fast rider and gives way under a
  slow one, below 25, 40 or 50 km/h on Easy, Normal and Hard. It cracks first,
  and a SPLASH! costs time, not the run, except in Ski Rescue with a skier on the
  sled. Blue flags mark the way that is thick all through. The Sasquatch slips
  on the ice and runs a tenth slower there (`LakeLayout`, `ThinIceRules`,
  `ThinIceWatcher`)
- Painted fishing shacks stand in groups on the lake, with fishers by their
  holes who wave and have words of their own (`LakeShackArt`)
- **Ice skaters and a hockey game** on the lake. A class with its teacher, a
  figure skater, a family hand in hand and a small beginner pushing a penguin go
  round on the ice, and red plays blue with goalies and a scoreboard. Glide
  through the whole game without touching anybody for 250 points, or knock the
  puck into a goal with the board for 500, each once a lake. Run into somebody
  at more than 45, 35 or 28 km/h on Easy, Normal and Hard and you both go over;
  slower is only a bump (`LakeLifeDirector`, `SkaterRules`, `HockeySim`)
- **Curling** on every lake, once a run on each: slow down on the snow by the
  mat and the run waits while you play the Keeper of the ice, three stones
  each. Point, hold the button, let go in the green, and hold again to sweep.
  The stones closest to the middle score. A win pays 1,500 points and 25 coins,
  a draw 750 and 15, a loss 300 and 5, and RIDE ON leads out at any time
  (`CurlingDirector`, `CurlingSim`, `CurlingScore`)
- **A snow bike**, for 1,000 coins at its own shop in the Alpine Lodge. Coins
  are saved up from run to run to pay for it. Pick it with RIDE on the title
  page and paint its frame, skis and seat. It is steady and hard to knock over,
  slower to turn, spin and flip than the snowboard, and no faster, with four
  grabs of its own: Ski Grab, Seat Grab, No Hands and Flyer (`BikeShopRules`,
  `RideProfile`, `RideSwitcher`, `SnowBikeArt`)
- **Rails of 250 m** with a "250 M" sign over the ramp: pipes and cables on the
  mountain, ice fins on the glacier, snow fences over the moguls and a rope
  across the frozen lake. One of 250 m pays up to about 8,300 by the metre.
  Riding a long rail from end to end pays 1,000 on top, and a 250 m one 2,500
  (`LongRailSupers`, `RailGateArt`)
- **Snow belts**, moving walkways that point down the hill. Every run starts on
  one and more lie down the mountain, most of them just below the places where
  riders fall. A belt takes a rider up to 90 km/h, three quarters of full speed,
  in a little over two seconds, can be ridden onto from any side and never slows
  anyone down. Hold the brake to stay slow (`SnowBeltLayout`, `SnowBeltRules`)
- **Five more shapes of tall rock** beside the broken ridges: leaning fins,
  hoodoos with snowy caps, stone arches, split boulders and needles up to 28 m
  high, in a different mix for each area, the tree line and the lake's banks
  among them. Ride straight through an arch or a split boulder: six coins lead
  the way (`CragStyle`, `CragMix`)
- **A-frame cabins** in three sizes near the trees, by the start, beside the
  runs, in the tree line and by the lake, with coloured doors, string lights,
  wood piles and smoking chimneys. Their roofs can be landed on (`AFrameLayout`,
  `AFrameArt`)
- **Little grey rabbits.** One to three dash out in front of the rider, zigzag
  ahead for about three seconds, then shoot off to one side and dive into the
  snow. They cost nothing and pay nothing, and you ride straight through them
  (`RabbitSpecies`, `RabbitBrain`)
- Three achievements: Sweeping Victory (win a game of curling), No Wheels Needed
  (get the snow bike) and End to End (ride a 250 m rail from start to finish)
- **Easy, Normal and Hard**, picked beside DROP IN on the title and remembered.
  On Easy no trick can make you wreck: the rider is brought round upright just
  before the snow, and what is met in the air only brushes past. The Sasquatch
  is a tenth slower there. On Hard it starts 400 m back, stays close, never
  gives up and is back within a minute of losing you. The longest run, the
  best trick score and the top runs are kept for each; earlier records are
  Normal's, and unlocks count from any of them (`Difficulty`, `ChaseTuning`,
  `LandingSettle`, `AirMercy`)
- **Ski Rescue**, a mode that is open from the start. Follow the orange smoke
  to a hurt skier, ride by to hook the sled on, and bring them over the line of
  flags by the patrol's hut or the Alpine Lodge. A wreck with a skier on the
  sled ends the run and says how far short it was. Each skier brought in pays
  1,000 points and the last one a share of it, with a best for each
  difficulty. The Sasquatch and the couloir's rocks come on Hard only
  (`RescueDirector`, `RescueRun`, `RescuePlan`, `SledTow`)
- The Safe Hands achievement: bring in three hurt skiers in one Ski Rescue
- **The ski patrol**: orange jackets with PATROL on the back, on skis or on a
  snowmobile with a turning light. One comes by every couple of kilometres,
  one stands above every glacier, couloir and cliff section and warns you, and
  once a chase one near the Sasquatch makes it stop and stare, except on Hard
  (`PatrolRules`)
- Four more riders on the slope: the Ski-School Kid, the Wobbly Beginner, the
  Retro Racer and the Slope Dinosaur. Riders also ride the moguls, the tree
  line, the couloir, the boulder field and the trick park, each with a line to
  follow (`NpcZones`)
- **People** in Hollypine and the Alpine Lodge. They stroll, sit, chat, warm
  their hands at the fires, queue and cross the street, wave and cheer, and hop
  aside or tumble over unhurt when you ride at them. They cost and pay nothing
  (`PeopleDirector`, `PersonMind`, `TownPeopleLayout`, `LodgePeopleLayout`)
- **Back alleys** in Hollypine: dumpsters, barrels with a fire in them, crates,
  pallets, tyres, bins, cardboard, old sofas and parked plows, in a mix of its
  own for each block, with a lane always open down the middle. Some things
  throw you back up when you land on them, some have a ramp (`TownAlley`,
  `TownFires`)
- **Roofs**: a snow ramp with red edges at the top of a block of shops leads up
  to the roofs, which run on from shop to shop. Landing on a car, a van or a
  plow, parked or moving, bounces you up, and a trick off the bounce counts
  (`TownLayout.RoofRampSide`, `BounceRules`)
- **Jackets and pants** for the Classic rider: eight of each on a CLOTHES page
  in MY GEAR, each with a colour and a trim of your own (`RiderClothes`,
  `ClothesArt`, `ClothesPaint`)
- In Avalanche Mode each boulder brings one to three smaller rocks down in its
  track. They cannot hit you (`AvalancheFollowers`)
- The game tells the web page around it what it is doing every two seconds, for
  a crash report (`SessionNotes`)
- Rockfall in the couloir, in Standard runs and in Ski Rescue on Hard
  (`CouloirRockfall`, `RockfallSim`, `RockfallFormation`). From 150 m into a
  couloir, rocks come down in groups, rolling down the rider's gully from
  95-170 m ahead or spilling off its walls: every 9 s in the first couloir,
  down to every 5.5 s from the fourth. Three or four come at once at first and
  up to seven from the fourth couloir (three at most on Easy, one more on
  Hard), one of them clearly the biggest, and there is always a way past.
  ROCKFALL lights the side to go to with an arrow, or without one the side the
  rocks will pass close on. A hit knocks the rider down; a gap threaded pays
  +600, hopping a rock a +2,500 Boulder Hop and a close pass a +300 Close
  Call. The rocks are jagged and pale, with a dusting of snow and a faint glow,
  so they show at night, and they break on the boulders of the floor

### Changed

- Darts are harder, on Easy only a little: a steady hand drifts across the
  bullseye, and the regular throws closer to it (`DartsLevel`)
- A lap of the course, and a day, are 15,736 m long. A run kept from before cannot
  be ridden on from; its coins and distance count all the same
- The Sasquatch follows a rider down a canyon's floor, through a snow tunnel, and
  over or under the ice of the river, and changes over through a hole
- In a tunnel the view stays under the roof, the light turns blue in snow and ice
  and warm in a mine, and whoever falls gets up inside
- The hearth's flames in the Alpine Lodge stay in their niche
- Boots, bindings and straps have a page of their own in MY GEAR. A board nobody
  has picked is SUNRISE on top and RACING on the base
- The voices of the Toy Soldier, Spiky Merc, Lost Hiker and Neon Rad moved a
  little apart to make room for two more (`RiderVoices`)
- A lap of the course is 13,432 m with twelve sections, and the day is one lap
  long, so every section keeps its hour. Night Owl unlocks at 13.4 km. A run
  saved before this update is counted but cannot be ridden on
- Nobody comes off a rail without a warning any more: the meter flashes red with
  a large arrow, knocks speed up, the view tips and the pad rumbles for at least
  0.6 s, and steering back in that time works. Bends tip you over a moment
  instead of in one frame, and a sharp one ticks before you reach it (`GrindTilt`,
  `GrindWarning`)
- On Hard, a rider steering against the fall slips off beside the rail up to
  120 km/h instead of 95 (`GrindFallRules`)
- Rodeos turn more slowly: a Rodeo 360 and a Double Rodeo 720 take the places of
  the 540 and the 1080, for the same points (`FlipRules`)
- **Repellent Cloud** lasts 5 seconds (was 15)
- The snow bike pulls away from a stand on flat ground (`RideProfile`)
- The banners of the slalom's arches hang higher, over a full jump
- The CREVASSE warning comes earlier the faster you ride
- Rails and lift cables have to be balanced on Normal and Hard. The rider leans
  further and further until you push the other way, early and a little at a
  time, and an arrow by the meter shows which way. A hop helps only after some
  real riding. Falling off is a slip to the side, but on Hard it can be a
  wipeout. Easy balances as before (`GrindTilt`, `GrindFallRules`)
- Fences and rails are solid. Meet one at a slight angle and you bounce off,
  hop and you are over, but go into it at more than 55, 40 or 35 km/h on Easy,
  Normal and Hard and it is a wipeout. The low end of a rail can still be ridden
  onto, and a high one ridden under (`FenceSolids`, `BounceFenceRules`)
- Storm Mode's wind has to be fought. It blows between the gusts too, turns the
  board as well as pushing it, and the gusts are much stronger. Steer into it,
  tuck or carve. Arrows on the HUD show which way it pushes. It is gentle on
  Easy and hardest on Hard, and always leaves at least two fifths of the
  steering (`WindModel`, `WindTuning`)
- New falling snow: big soft clumps, six-armed stars and small round grains,
  right to the edges of the screen however wide it is. A clear morning has a
  few, the evening a thick flurry, and a storm drives grains sideways
  (`Snowfall`, `SnowfallMix`, the `Snowfall` shader)
- When the Sasquatch gives up after ten minutes, the next one comes after
  exactly one minute. After an escape it is still one to two, or half a minute
  to one on Hard, where it never gives up (`ChaseRules`)
- Chairlifts run up to 2.6 km, up from 1.5 km, the first town's gondola up to
  2 km and the later ones 1.2 km (`LiftLayout`)
- The title's "Coins" is now "Coins saved": what there is left to spend, where
  it used to show every coin ever picked up (`PlayerProgress.Purse`)
- RIDE shares a row with QUIT on the title. On touch, QUIT's second tap reads
  TAP AGAIN
- A jump goes by how long the button is held, off the snow, a box or a rail. A
  tap is a small hop, 1.25 m off the slope at any speed; a longer hold jumps
  higher, up to the full 3 m at 1.5 s. The jump bar is gone: the rider's crouch
  shows the hold and a soft tick says it is full. Hopping a car or a rolling
  rock takes a hold (`JumpRules`)
- JUMP! turns gold while letting go would be a PERFECT POP
- Spins turn at 270° a second and flips at 300°, slower than before, so there
  is time to see where you are (`SpinRules`, `FlipRules`)
- Throws go by how long and how far you pull. A tap tosses a snowball short, a
  full pull held for 0.45 s throws it furthest, and the cone helps at every
  strength (`ThrowCharge`, `QuickAim`)
- A long title on the results is written smaller to stay on one line
- The coffee bar's receipt has rows for the skiers rescued, the rescue score
  and how far short of the lodge the last one was

## [1.0.0] - 2026-12-22

### Fixed

- The mouse turns the view and spins the rider at the same speed however
  finely a browser draws the page (`MouseTravel`, `WebPage.DrawingRatio`)
- The clock and the distance of a run are taken after the rider has moved in
  a frame, not before, so they are of the same moment as what is on the
  screen (`GameManager`, execution order 5)
- The gable ends of the log lodges and the cabins no longer show through
  their roofs (`LodgeArt`, `CabinArt`)
- The mountain no longer shakes far down a long run. Every 4,096 m the whole
  world is moved back under the rider at a quiet moment on the snow, so
  positions keep their precision however long a run lasts (`CourseOrigin`,
  `CourseOriginShifter`)
- The Sasquatch keeps after a rider over steep edges: it throws itself off a
  cliff's lip, leaps up a step it cannot run up, and keeps to the
  rider's gully in the couloir (`SasquatchLeap`, `GullyChase`)
- A rider who gets nowhere for a few seconds without braking, or goes to and
  fro in a closed corner, is put on open ground a little further down, indoors
  or out, and one who has fallen under the snow is put back on top of it
  (`IndoorRescue`, `OutdoorRescue`, `PacingWatch`, `FallGuard`)
- Riding into the upright end of a terrace, a kerb too high to climb or the
  side of a deck turns the board along it. Caught between two rocks, trees or
  walls, the board picks one way out and keeps to it (`WallRules`,
  `CornerSwing`)
- Closing a page with SPACE or (A) no longer makes the rider jump
  (`ReleaseFirst`)
- Falling off a long rail still counts the metres ridden, and "Tricks landed"
  on the results counts tricks in the air only: grinds have their own line
- A car or plow drawing level with the rider between two frames now counts as
  a close call; about one pass in two hundred was missed
- Riding into a tree or a rock too slowly for a wipeout no longer pins the
  rider against it. The board slides round and keeps at least 14 km/h
  (`TreeBump`)
- Hop, hop, hop no longer builds a combo. Any landing that scored used to
  extend the chain, plain jumps included. A link now needs a spin, a grab, a
  flip or a rodeo, a plain jump pays at x1 and leaves the combo alone, and
  the same trick twice in a row adds no link (`ComboRules`)
- Jump pressed in the air and held through the landing now counts: the hold
  starts whenever the board is on the snow with jump held
- The Sasquatch could get stuck or fall off the loaded snow and never come
  back. One that stops making ground is put back on its feet behind the
  rider, and one left a kilometre behind counts as escaped (`StuckWatch`,
  `ChaseCycle`)
- A lift whose top station lay above the loaded snow was never built when
  the rider reached it part way down. It now starts at the first tower in
  reach
- Far from the origin, shop windows had corners cut off by the wall behind.
  They stand further off the wall, and the camera's near plane moved out from
  0.10 m to 0.14 m, which steadies the depth of everything far down the course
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
- On a platform whose default quality level is Low or Medium (the web,
  Android and iOS) the game stopped on its first frame. The Low and Medium
  URP assets did not name the two dithering textures URP reads every frame,
  so URP threw a NullReferenceException each frame, which in a web build
  ends the page. They now point at URP's own blue noise and Bayer matrix
  textures, as the High asset already did. The Editor uses High, which is
  why it never showed
- The HUD's small captions were hard to read on a phone. Phones now get
  their own HUD, with no text under 10 CSS px (see Added)
- A rider who wiped out beside a rock could get up on it, or stay held up
  on something that was not snow. After a wipeout the rider now gets up
  on open snow, 1.5 m clear of rocks and solids, downhill or beside where
  they fell and never uphill (`PlayerController.StandOnOpenSnow`,
  `OpenSnow`, `RiderRelocation`), and a rider held up on something that
  is not snow for a second is slid off onto the snow at 30 km/h
- Snowballs thrown without aiming went to the middle of the screen, which
  in first person while carving could be well off the way the rider was
  going. Quick throws now go forward along the rider's travel (see
  Changed)
- A sound loop or a music track that fell silent kept its last volume
  while stopped, so when it started again it began at that stale level.
  Silent loops and music now stop at a volume of 0
  (`AudioManager`)
- Ground scatter (drifts, grass, pebbles and twigs) was placed on the
  smooth height, which cuts through the drawn triangles, so it could float
  over a mogul's crest. It now sits on the snow as drawn
  (`TerrainChunk.SampleSurfaceHeight`)
- On the touch controls, a speech bubble's edge caption could sit under
  the stick or the buttons. Captions now keep clear of them (see Added)
- An aimed-throw Play Mode test failed now and then: the Input System
  drops key and mouse events stamped between the Editor leaving Edit Mode
  and entering Play Mode, and the test fixture's clock, which starts near
  zero, could put a key press there. The input test fixtures move their
  clock past that window (`InputClock`)

### Added

- **MY GEAR**, a page beside Settings on the title and pause pages, where the
  player puts the board together. Everything on it is free from the start, is
  saved, and shows at once on a turning picture of the rider that goes to the
  board, the feet, the head or the clothes as the cursor does
  (`GameFlowUI.Gear`, `Gear`, `GearSettings`, `GearLook`)
- Designs for the top of the board (SUNRISE, PINES, BIGFOOT, TOPO,
  RETRO, SPLATTER, AURORA, WOODGRAIN, HEARTS) and for its base (RACING, FLAMES,
  DOTS, WAVES, PAWS, PLAID, NIGHT, MELT, BOLT), all painted in
  code (`BoardGraphics`)
- **Your own picture** on the top, the base or both: a JPG or a PNG of up to
  25 MB, or a WebP in a browser, dragged, zoomed, turned and flipped into
  place under the board's outline. It never leaves the device
  (`GearPictures`, `BoardFit`, `PicturePicker`)
- A colour wheel, with bars for keys and gamepads, for the boots, the
  bindings, the straps, the hat and its trim (`ColourWheel`)
- **Hats**: a bobble hat, one with ear flaps and braids, a beanie, a slouch, a
  striped one, a fur trapper and a helmet, in ten pairs of colours or any two
  of your own. Pom-poms and braids swing with the ride (`HatArt`, `HatBounce`)
- A modelled snowboard with a sidecut, turned-up ends and a steel edge,
  bindings with high backs, straps and ratchets, and boots with laces, under
  every outfit but the Toy Soldier's (`BoardArt`, `BindingArt`, `BootArt`)
- **Snow with a surface**: grain and glinting crystals near the rider, wind
  ripples and soft patches further off, and corduroy on the groomed runs. The
  glacier's ice has pale cracks and grain (`SnowGround`, `SnowTile`)
- **Snow dust** behind the board, more in a hard carve or a brake, round every
  landing and over a fall. Powder gives the most, ice none (`SnowDust`,
  `DustCloud`)
- Quiet textures, made in code, for wood, bark, rock, brick, shingles and
  concrete, and for knit, rib, fleece and weave on the clothes
  (`ArtTextureArt`)
- **Crags**: broken ridges of rock 9-22 m high on the mountain from 600 m
  down, on the glacier, in the boulder field and the moguls, behind the trick
  park's fences and beside the Alpine Lodge. They come to a point uphill, so a
  rider heading straight down slides past; only steering into one at more than
  40 km/h is a wipeout. Avalanche Mode's boulders break on them (`CragLayout`,
  `CragArt`)
- **SMOOTH EDGES** on the display page, on by default. In a browser it
  smooths the edges of the view and draws up to two pixels for each CSS px. A
  phone that falls under 28 frames a second steps down by itself
  (`ViewSurface`, `ViewSharpness`, `ViewGuard`)
- **The Alpine Lodge**, near the end of every course cycle: ride in at the
  front doors, through a lobby with a fireplace and down an open hall of shops, and
  out to the slopes on the far side. A garden lane and a lane past two floors
  of guest rooms run beside the hall, and they meet in two courtyards. Ramps lead
  up to roofs with gaps and ridge beams, three shops can be ridden through in
  first person, and there are ledges, benches, stair rails and a 104 m
  handrail to grind. The Sasquatch waits outside, and boulders and gusts stop
  at the door (`LodgePlan`, `LodgeLayout`, `LodgeBuilder`, `IndoorZone`)
- The lodge's coffee bar: ride over the mat with 100 coins to buy a coffee,
  once a visit, and a receipt of all the run has counted so far prints
  (`CoffeeMat`, `CoffeeVisit`, `ReceiptText`). The HUD's coins are the coins held; the coin bonus and the
  lifetime total lose nothing by it
- **A trick park** above the lodge, LOOSE ANTLER: a line of six kickers, a
  rail line with a 100 m steel pipe, and a half pipe with a spine and two
  wallrides, between fences that close in to the lodge's doors
  (`TrickParkLayout`, `TrickParkBuilder`)
- **A cliff section** below the tree line: four lips 15-25 m high, 240 m
  apart, on a 0.45 grade. Marked jump lanes and channels lead between stands
  of trees, cabins and boulders to landings kept clear (`CliffTerraces`,
  `CliffSectionLayout`)
- **A boulder field** below the glacier: creeks of ice 5-8 m wide wind through
  packed boulders, and ramps of ice cross the rocks from one creek to the
  next. There is always a way through without a jump (`BoulderCreeks`,
  `BoulderFieldLayout`)
- **Long rails** of 80-120 m in every section but the frozen lake, paid by the
  metre up to 4,000: fence lines on the open mountain and the cliffs, joined
  garden walls in town, rope lines and fins of ice on the glacier, log lines
  over the boulders, steel cables in the couloir, fallen trees in the tree
  line, the park's steel pipe, the lodge's handrail and snow fences over the
  moguls (`RailLineLayout`, `RailLineLooks`)
- Every 10 km of a run pays 2,000 points: YOU'VE WORKED UP A SWEAT
  (`SweatBonus`)
- A display page in Settings with a frame rate limit of 60 (the default), 120
  or 240 and an FPS counter, off by default (`FrameRateLimiter`, `FpsCounter`)
- Rows of signs and a banner for the boulder field, the cliffs, the trick park
  and the Alpine Lodge, as for the other sections
- Animals live in the tree line and the mogul field of every course cycle as
  well as on the mountain, with one bear a cycle in the tree line
  (`WildlifeRange`)
- A run counts far more of what it does, by where each point came from
  (`RunStats`, `ScoreSource`)
- **Hollypine**, a ski town that opens every course cycle from 9 km. Its
  streets run down the slope between painted shops with lit windows, wreaths
  and string lights. Snow banks against the parked cars are ramps, bench rows
  and the retaining walls of the shops' gardens are grindable, and cars, vans
  and snow plows drive both lanes: dodge them, or jump one for CAR HOP (750)
  or PLOW HOP (1,500). A near miss is a CLOSE CALL (250)
- **Ski lifts**: chairlifts beside the groomed runs and a gondola above each
  town, with moving chairs and cabins, lamps and beacons. The cables can be
  ground from tower to tower, and hopping a chair or a cabin on the way pays
  250 or 300
- **Slalom courses** on the groomed runs: ten flag gates with points for each,
  a growing streak, a time bonus and 1,500 for a clean course
- **Rodeo flips** on the bumpers (Q/E) in the air, and front and back flips in
  any air at any time. Every whole turn counts: double, triple and on
- **Judged landings**: STOMPED! pays x1.25 and 750 and gives a short speed
  boost, a clean landing pays in full, SKETCHY pays x0.6, slows you and sways
  you, and landing mid-rotation is a wipeout (`LandingJudge`)
- **Takeoff zones**: a glowing lime band before each kicker's lip is where to
  jump. Letting go in the last 0.12 s is a PERFECT POP
- **Deep carve** on the bumpers (Q/E): the edge bites and holds a 12 m arc for
  as long as the bumper is held. Let go and it ends a few degrees further
  round. A hard turn held for about a second also pulls a little further round
  as you ease off. Hard edges throw snow (`CarveSpray`)
- Escaping the Sasquatch pays 3,000 (a kilometre clear), and outlasting it for
  ten minutes pays 2,000. A faster one arrives one to two minutes after an
  escape, and one minute after giving up
- Achievements: Escape Artist and Slalom Ace (28 in all)
- Sounds for the stomp, the perfect pop, the slalom gates, the escape, car
  horns, the plow's scrape and the town's bells
- The course (`CourseMap`). A run starts on the bunny slope, the first
  600 m at a 0.15 grade (about 8.5°), and the grade eases up to the main
  slope's 0.23 (about 13°) by 1.5 km. From 9 km a cycle of four sections
  repeats every 5,080 m: the glacier (1,280 m), the couloir (1,200 m),
  the tree line (1,400 m) and the moguls (1,200 m). Each section sets its
  own grade (the couloir's floor 0.30, the tree line 0.23, the moguls
  0.20), and the couloir's walls and the moguls are part of the terrain
  mesh, so the collider, the tracks and the coins follow them.
  `TerrainFeatureSettings.Sections` switches the sections off
- The couloir: parallel gullies 120-160 m apart, their floors 30-40 m
  wide, between ridges 25-40 m high. The floor drops 12 m further over the
  entry and 8 m further where it runs out into the tree line. The upper
  walls and the ridges are solid rock (one collider tagged `Rock` per
  chunk), so riding into them is a crash. Bare boulders lie on the gully
  floors, always clear of each gully's centre line
- The tree line (`TreeLineArt`): conifers 18-28 m tall in lanes, as
  tunnels and tight glades. A tunnel's edge trees lean in over a clear
  corridor 8-12 m wide with their lowest boughs more than 5 m up, and a
  clearing crosses the slope every 200 m, room to change lanes. Every
  trunk is solid. A chunk's tree line is up to 24,000 triangles, built
  over the frames that build no chunk. On the Low quality level, and in a
  browser whose main pointer is a finger (`TerrainGenerator.LightTreeLine`),
  it uses lighter tree shapes on 16,000 triangles a chunk, is drawn to
  224 m and casts no canopy shadows; it still keeps every tunnel wall and
  glade tree
- The moguls: a field of bumps across the whole width, 1.2-1.6 m from
  trough to crest, 16 m apart along rows 12 m apart
- Rows of THE COULOIR, TREE LINE and MOGULS signs before each section, and
  a banner on entering one, in every mode, once per entry: THE COULOIR
  ("Pick a gully and hold it."), TREE LINE ("Stay in the lanes.") and
  MOGULS ("Soak up the bumps.") (`CourseBanner`, `CourseAnnouncer`). A
  banner waits for a free banner slot and never covers the Sasquatch's
  line (`AnnounceSource.Course`)
- Coin trails in the couloir and the tree line: 8 coins 10 m apart, down
  the gully floors and the tunnels' clear lines
  (`TerrainFeatures.CoinTrails`). The seeded coin lines and the scattered
  props, trees, rocks, ramps and rails stay out of those sections, and the
  trees, rocks, ramps and rails stay out of the moguls too
- The business mogul (`MogulRules`, `NpcArchetype.BusinessMogul`): in
  every mogul section (the first at 19.44 km, then every 11.64 km) a
  businessman in a suit on gold skis rides the bumps ahead. He appears
  just beyond the fog, 90-300 m ahead, rides at 55-80% of the rider's
  speed and never over 72 km/h, and waits 12 m before the section ends.
  Bump him (within 3 m, not while crashed) to mug him for +1,000 points,
  with a "MUGGED!" popup and announcement: he loses his skis, somersaults
  once, sits in the snow and shakes his fist
- Gold skis (`SpeedPerks`, `GoldSkisState`, `PowerupManager.HasGoldSkis`).
  The first mug of a run wins the mogul's gold skis for the rest of it:
  8% more top and cruise speed (129.6 km/h tucked, 54 km/h cruising).
  Later moguls pay points only, and a new run or the title takes the skis
  back. The rider wears them crossed on the back (in first person only
  their shadow shows), and a GOLD SKIS tag shows in the HUD's speed panel
- The Hostile Takeover achievement: mug the business mogul. The results
  screen says "Mugged the business mogul!" (or twice, or how many times)
- Any air is trick air (`SpinRules`, `CrestPop`, `MouseSpin`). Rolling
  off a deck, a drop or a crest at 45 km/h or more can spin and grab; an
  air under 0.12 s does not count. The steer spins in the air too (once a
  steer held through the take-off is let go), and on a desktop so does
  mouse X, as a rate per second, so it feels the same at any frame rate.
  A spin pays the best tier its airtime met (a 540 with 1.2 s of air pays
  a 360), a hop off a crest or an edge never pays the basic jump, a grab
  in such an air needs 0.5 s, and a wipeout in the air pays nothing.
  Landing half a turn round rides away switch
- A short free air (a mogul hop, a crest pop, rolling off an edge) steers
  at the carve rate (`SpinRules.HopSteerShare`, 100 of the 270 degrees a
  second) and the mouse keeps looking round. A launch (a jump or a lip),
  or any air that has lasted 0.2 s (`SpinRules.SteerAirGrace`), gives the
  full steer and mouse spin. A jump released during a mogul hop or a crest
  pop waits up to 0.35 s for the board to touch down, then jumps
  (`JumpController`)
- Three more music tracks, all in A minor: Morning (dawn, 112 BPM),
  Evening (dusk, 116 BPM) and Night (96 BPM). The riding track stays the
  midday's, and the chase track still takes over from all of them. The
  day's tracks crossfade over 4 s; every other change takes 1.5 s
  (`MusicChoice`, `AudioManager.PlayMusic(track, fadeSeconds)`)
- A HUD for phones in both orientations (`HudLayout.Build(format,
  phone)`), picked as the menus pick theirs. Every text on it is 30 units
  or more, which is 10 CSS px or more on the smallest phones (640x360 and
  360x640). Sideways, the announcement, trick name, points and combo close
  up one size smaller under the meters, the powerups move up the left
  edge, the hazard warnings sit 50 units higher, and the toast and speed
  panel take the bottom corners. Upright, distance, speed and score share
  the top row and the powerups and the toast take the lanes under it.
  Desktops, tablets and the Editor keep the standard HUD.
  `HUDController.IsPhoneLayout` says which is up
- On touch controls, world labels' edge captions keep clear of the
  buttons and the stick (`TouchLayout.CaptionRoom`,
  `LabelPlacement.Caption` with an inset). Upright, the left side stacks
  up to two captions above the stick and the right side above the
  buttons, both below the balance meter; on the shorter upright screens
  the right side has no room, and a speaker off to the right shows their
  line once in view. Sideways, one caption a side, in from the edge past
  that side's controls and above the balance meter. The newest
  caption keeps the room
- The engine-free `BoardSpeed`, `CrestPop`, `SpinRules`, `MouseSpin`,
  `RiderRelocation`, `RiderBodyArt`, `TreeLineArt`, `RockfallSim`,
  `CourseBanner`, `MogulRules`, `SpeedPerks`, `DayCycle`, `PhaseBanners`,
  `MusicChoice`, `QuickAim` and `SpeedFov`, with their tests
- On-screen touch controls, so the web build plays on a phone or tablet held
  sideways or upright (`TouchControls`, `TouchPad`, `TouchOverlay`,
  `TouchLayout`). A left-thumb stick that starts where the thumb lands steers,
  tucks when pushed up and brakes when pulled down, and in the air spins and
  flips. JUMP hops on a tap and jumps higher the longer it is held, GRAB holds
  a grab and takes the next one on each press, THROW tosses short on a tap and
  further the longer it is held, and aims while dragged, VIEW swaps the view
  and II pauses. A drag anywhere else looks round, and the view eases back
  half a second after the finger lifts. The rules are engine-free and tested:
  the stick's curve (nothing in its first 12 %, full lock from 62 %), tuck and
  brake past 45 % (let go inside 35 %), take-off guards that keep a stick
  pushed for a carve or a tuck from spinning or flipping the rider off a
  kicker, a tap between two frames, one finger per control, and every held
  control dropped with no release or throw when the controls go off. The
  overlay has a canvas of its own that never takes a tap; the buttons are
  drawn faintly and light up while held
- Touch mode (`ControlScheme`). It is on from the start where a finger is
  the browser's main pointer (`WebPage.TouchFirst`) and whenever a finger
  touches the game, and off on a key, a gamepad, or a mouse click more than
  a second after the last touch. In touch mode the mouse does nothing
  during a run and the camera never locks the cursor, so the game needs
  neither pointer lock nor fullscreen. The tutorial, the throwing hints and
  the menus' footers name the touch controls (`TouchText`)
- Upright screens. The HUD and the menus have upright layouts with the same
  nodes as the sideways ones (`UiFormat`; a canvas narrower than 5:4 is
  upright), and switch in place when a phone turns (`UiFactory.Relayout`).
  Upright, the HUD keeps the sightline and the bottom of the screen clear,
  the menus stack into one column, and the view widens to keep at least
  50° across (`ViewFov`, at most 105° tall)
- Menus by tap. II pauses a ride and nothing else; a tap on a mode's or a
  setting's < or > (or on a bar's left or right side) steps it back or
  on, and a bar stops at either end rather than wrapping round, as a mouse
  click now does too; and a page hidden by switching apps or tabs pauses a
  run (`WebPage.TakeHidden`)
- Menus laid out for phones. Where a finger is the browser's main pointer
  and the screen is phone-sized (`UiFormats.IsPhone`: the canvas is drawn
  at under half the 1920x1080 reference), the title, pause, settings and
  results pages take phone versions (`MenuLayout.BuildTitle(format, phone)`
  and the like). Their rows are at least 40 CSS px tall even on a 360x640
  phone, about a fingertip, and no text on them is under 10 px. The screen
  is measured in CSS px, the page's own pixels (`WebPage.PixelRatio`), so a
  phone gets these pages whether its page draws at a ratio of 1, as the
  play page does, or at the phone's own 2 or 3, as Unity's default page
  does. Sideways,
  the settings sit in two columns of five and the results in two panels
  side by side; upright, the rows take a share of the tall screen. Tablets
  and desktops keep the standard pages, touch or not, and a page switches
  in place when a phone turns
- On touch, RESTART, END RUN and QUIT take a second tap. The first only
  turns the row into TAP AGAIN TO RESTART (or END RUN, or just TAP AGAIN for
  QUIT) for 3 seconds of real time, so a finger that slips off RESUME loses
  nothing. A tap on another row, a key or a gamepad, a page change or the
  controls leaving touch takes it back. A click still acts at once
- A how-to prompt that is up when the rider switches between the keys and
  the touch controls is reworded for the new controls for the time it has
  left; one touch has no words for (the crosshair line) comes down
  (`HUDController.RewordPrompt`)
- Snowed-in A-frame cabins, ridden as ramps (`StructureLayout`,
  `StructureBuilder`, `CabinArt`). The uphill half of each cabin lies
  buried in a wind-packed drift 8 m wide that rises at 22° for 10 m to a
  lip on the roof's ridge. Ridden at 6 m/s or more and within 30° of its
  line, the lip pops the rider as a kicker's does, with 3 m of launch
  height on top of the base jump and 15 km/h more speed
  (`RampType.CabinAFrame`); otherwise the rider goes over the ridge and
  slides off down the roof. The downhill half shows below the lip: a 60°
  roof of snow down to an eave at floor level, two timber half-gables
  with a warm window each, a stovepipe, a woodpile and a stone plinth, in
  three variants. The walls and plinth are solid and tagged `Rock`, so
  riding into them is a crash
- Cabins stand from about 3.1 km, in a column of 384 m cells down each
  chute lane (one every 288 m across the slope). Three cells in four try
  up to four spots for one, its lip within 100 m of the lane's centre and
  its line up to 8° off the fall line, where the drift keeps off the
  chutes, drops, cliffs and runs and its 102 m landing keeps off the
  chute floors, drops, cliffs and tree runs. Cabins stand at least 120 m
  apart, lip to lip, none in another's landing, and every landing ends
  by 8.8 km
- Ski lodges beside the groomed runs (`StructureLayout`,
  `StructureBuilder`, `LodgeArt`): a log hall 12 m by 18 m under a 35°
  metal roof with snow on it, a deck with a railing on the gable that
  faces the run, warm windows, shutters and an 11 m stone chimney. The
  three variants have a green roof with red shutters, a red roof with
  green shutters or a brown roof with red shutters. A lodge's walls, chimney
  and plinth are solid and tagged `Rock`, so riding into them is a crash; its
  roof and the top of its railing are ridden
- Each 768 m of a run's track rolls for a lodge (85%), which stands beside
  an open, fenced or lit stretch on either side, its deck 22 m from the
  run's centre line (6 m outside the run's edge). The floor sits just
  above the highest snow under it, on a stone plinth that reaches below
  the lowest. Lodges stand at least 140 m apart; no cabin or cabin
  landing comes within 10 m of one, and no park line within 12 m
- Cabins and lodges are placed from the seed and world position alone, so
  every chunk agrees on them and a rebuilt chunk gets the same ones
  (`TerrainFeatureSettings.Structures`, on by default). The scattered
  trees and rocks, ground cover, edge trees, props, rails, terrain-placed
  coins, animals, the forest and the ground items keep off their ground
  (`TerrainFeatures.IsReserved` includes it). If one cannot be built, a
  warning is logged once and the cabins and lodges stay off for the
  session; the chunk's halfpipes and park lines are still built
- A log ramp in the park lines (`ParkPiece.LogRamp`, `LogRampArt`): a snow
  kicker 4.5 m wide with an 18° deck and a 1.6 m lip, five trunks laid up
  the deck and a cross log under the lip. It launches with 2 m of launch
  height on top of the base jump and 5 km/h (`RampType.LogRamp`). The
  logs have no colliders and are only looked at; nothing grinds on them.
  It is 15% of the pieces in the park lines from 2 km, taken from the
  medium kickers, flat boxes and down boxes, 5% each; the tutorial lines
  have none
- A park kicker, the log ramp among them, is built only if its landing
  area and a margin round it stay clear of every cabin's and lodge's
  solid parts
- Forest down both sides of the groomed runs (`ForestLayout`,
  `ForestArt`): three staggered rows of trees along every open, fenced
  and lit run, the trunks 22-37 m from its centre line, so a run reads as
  a lane cut through the forest. Each row has a station every 5.5-8 m.
  Outside the glades (22% of a row's 48 m blocks), 80% of stations hold a
  tree on the tutorial slope, 85% in the forest and 70% below 5 km. Of
  the front row's trees, 22% are saplings
- The bands are pine, spruce and fir with a few bare broadleaf trees, the
  spruce rising toward the tree line: 40% pine, 22% spruce and 30% fir to
  2 km, 42%, 32% and 18% to 5 km, and 34%, 50% and 10% beyond, the rest
  broadleaf. Saplings are young firs under 4 m
- Thickets of 6-12 trees within 10 m of a centre stand in 64 m cells
  where the groves are thick, in 25% of those cells on the tutorial
  slope, 45% in the forest and 35% below 5 km, and in 60% in the first
  600 m, so the view from the start has green in it. None stands within
  22 m of a groomed run's centre line. A thicket is 45% spruce, 30% pine
  and 25% fir, and 35% of its trees past 7 m from its centre are saplings
- A chunk draws its bands and thickets as two merged models within 320 m
  of the camera: the needles of trees of 4 m or more, which cast shadows,
  and the trunks, branches, saplings and snow, which cast none. A chunk
  keeps within 12,500 triangles, leaving out the back rows first. Every
  tree of 4 m or more has a trunk collider tagged `Rock`, so riding into
  one is a crash; birds do not perch in these trees and avalanche
  boulders do not flatten them. The trees keep off the runs and the
  strips cleared beside them, the ice, the start lane, the park lines
  (the snow 6 m either side of a line, from its first piece through the
  gaps to the end of its last piece's run-out), cabins, lodges, coins
  and props
- The scattered trees follow a mix by zone (`TreeMix`): conifers, birches
  and dead snags 70%, 20% and 10% on the tutorial slope, 75%, 15% and 10%
  in the forest and 70%, 8% and 22% below 5 km, where the snags read
  brown against the snow. They were an even pick over every tree prefab.
  A kind with no prefab hands its share to the others. The kind takes the
  one seeded draw that used to pick the prefab, so every tree stands
  where it stood
- Rock outcrops, stumps, logs and split-rail fences (`GroundItemsLayout`,
  `OutcropArt`, `MarginWoodArt`, `RailFenceArt`), so the slopes are not
  all white. An outcrop is two or three warm grey boulders with caps of
  snow on a skirt of bare earth, with clumps of dry grass round its foot,
  in eight variants, its largest boulder 1.6-2.6 m in radius. A 64 m cell
  holds one at a chance of 12% on the tutorial slope, 25% in the forest
  and 45% below 5 km, and more often on a crest. None stands in a cell
  deep in a grove or in one that holds a thicket, within 41 m of a
  groomed run's centre line or within 12 m of a tree run's edge, and a
  chunk has at most eight
- Down both sides of every groomed run, a station every 22-40 m holds a
  group of one to three stumps (60% of stations) or a half-sunk log
  (25%), in six variants each, with brown bark, a pale cut face and snow
  on top. They lie 18.5-21 m from the centre line, between the strip
  cleared of trees and the forest
- Split-rail fences along both edges of the open runs, 17.6 m from the
  centre line: a post every 3 m and two rails, 0.48 m and 0.90 m above the
  snow, in stretches of 30-90 m with gaps of 30-100 m
- The boulders, stumps and logs are solid and tagged `Rock`, so riding
  into one is a crash. The fences are solid too, but a rider bounces off them
  (see Changed); the earth and grass have no collider. A chunk draws them as
  two merged models: the boulders, which cast shadows and show from 400 m, and
  the rest, with no shadows, from 240 m. Like the forest, they keep off the
  park lines' snow
- The ground has colour (`GroundTint`, `TerrainGenerator.Tint.cs`) with no
  new shader and no extra draw call. Every chunk vertex carries
  coordinates into an 8 by 4 palette in its UV0, which URP Lit samples as
  the `_BaseMap` of the chunks' own copy of the snow material. The park
  pieces, drifts, props and animals keep the plain material, and the
  palette's plain texel is exactly the snow's colour. If the tint cannot
  be built, a warning is logged once and the ground is plain snow
- Earth and scree show through on steep ground from a total slope of
  0.30 and are bare by 0.55, as on chute walls and drop and cliff
  landings, and a little shows on sharp crests. There is less on the
  tutorial slope, more below 5 km and none on groomed snow or ice.
  Hollows and troughs are blue-white, the groomed runs are packed snow,
  and the forest bands and thickets have a forest floor, with brown
  needle litter at a thicket's heart
- Relief, a third style of terrain (`TerrainFeatures.Relief`): spurs and
  gullies down the fall line, 5 m high and 176 m apart across the slope,
  wandering 24 m either way over 1,400 m, with knolls of 2 m on top. It
  starts at 512 m and is full by 900 m, only where the rollers are not,
  and keeps off the chutes, runs, drops, cliffs, cabins and lodges
  (`StructureLayout.ReliefKeep`), the spawn and the glacier. The runs
  keep their snow level, so they run in a cut or on a shelf with banks of
  up to about 5 m. It is added to the height last, so with it off
  (`TerrainFeatureSettings.Relief`, on by default) the slope is exactly
  what it was
- Wooded foothills round the horizon (`SkyFoothills`, drawn by
  `SkyBackdrop`): a ring of low hills between the rider and the far
  ridges, their skyline 1.3-3.7° above the slope's horizon, dark with
  conifers up to a saw-toothed tree line at 2.4°, with bare rock and snow
  on the crests that rise above it. They are lit like the land, by the
  sky and 35% of the sun, and hazed by distance, so they keep green in
  view after the fog has taken the snow: green by day, olive at dusk,
  dark at night, and gone in a storm with the far ridges. They rise out
  of the horizon's haze colour, so their foot meets the fogged far
  terrain with no edge
- They turn about the slope's normal as the rider crosses the mountain,
  about 8° for each 288 m, so they slide against the far ridges and stay
  on the slope's horizon. They are one mesh of 1,734 vertices and 2,880
  triangles, built once, recoloured as the sky changes and drawn in one
  call
- Engine-free rules for the world, tested without Unity
  (1071 engine-free tests in all): where the cabins and
  lodges stand and what they keep off (`StructureLayout`), the cabin,
  lodge and log ramp models and their solids (`CabinArt`, `LodgeArt`,
  `LogRampArt`), the forest (`ForestLayout`, `ForestArt`), the scattered
  tree mix (`TreeMix`), the ground items (`GroundItemsLayout`,
  `OutcropArt`, `MarginWoodArt`, `RailFenceArt`), the ground tint
  (`GroundTint`), the relief (`TerrainFeatures.Relief`), the foothills
  (`SkyFoothills`), the ambient probe (`AmbientGradient`) and the day's
  light (`SkyModel`: the sunlit slope at least 2.5 times its shade, the
  shade sky blue and the haze never grey)
- Edit Mode tests in Unity that a cabin is a drift to ride and boxes to
  crash into, a lodge only boxes and a log ramp a kicker with logs drawn
  on its deck, that their plinths reach the snow over a dip and on a
  cross fall, and that a cabin whose eave lies in the next chunk is
  seated from the height carried past the edge (`StructureBuilderTests`);
  that the log ramp is a kicker of its own size, each tier's piece
  weights sum to one, kickers land clear of cabins and lodges, and the
  forest and ground items keep off the park lines' snow
  (`ParkFeatureBuilderTests`); and that Unity reads
  the probe as `AmbientGradient` writes it, giving each direction its
  colour (`EnvironmentAmbientTests`). Play Mode tests that the rider
  preview is lit from every side under the run's probe and under a
  trilight ambient, and gives the world its light back
  (`RiderPreviewLightingTests`). No one has yet ridden the cabins, lodges
  or log ramps by hand; they were checked by these tests and by
  screenshots taken in Unity with software rendering
- A web build. **Shredsquatch > Build for Web** in the Editor, or
  `-executeMethod Shredsquatch.Editor.WebBuild.BuildFromCommandLine` from a
  terminal (`-buildPath`, `-development`), writes a WebGL 2 build to
  `Builds/WebGL`. `WebBuild` sets the web player settings each time:
  uncompressed files any static server can host, single-threaded
  WebAssembly, IL2CPP with full exception support (an error is logged and
  the game goes on, as in the Editor; a development build adds stack traces
  and function names), WebGL 2 only and 256 MB of memory growing up to
  2 GB. The README's Play in a browser section has the commands
- On the web, a run pauses when the browser frees the mouse or leaves
  fullscreen, and when the page loses focus or its tab is switched. Chrome,
  Edge and Firefox keep for themselves the Esc that frees a locked pointer or
  leaves fullscreen, so the game never saw it and the run rode on with no
  mouse look and no cursor, or carried on outside fullscreen. `Cursor.lockState`
  cannot tell (Unity keeps it Locked so that a click locks the pointer again),
  so the game asks the browser through `IsPointerLocked` and `IsFullscreen` in
  `Assets/Plugins/WebGL/WebGLBridge.jslib`
- On the web, the game marks Esc presses as handled while Esc does something
  in it: during a run and on the pause, settings and results pages
  (`KeepEscapeKey` in the same file). A page that shows the game in a frame, as
  the play page does, takes an unhandled Esc as the player leaving the game
  and moves the focus away, so after Esc on the pause or settings page the
  game's keys stopped working until a click. On the title screen, where Esc
  does nothing, the key and its repeats are still left to the page. Elsewhere
  the repeats of a held Esc reach neither the game nor the page: Chrome and
  Edge keep only the first Esc that frees the mouse or leaves fullscreen, so
  the first repeat resumed the run that Esc had just paused
- Tracks in the snow (`SnowTrackSystem`, `BoardTracks`). The board cuts a
  groove; leaning 30° or more, a narrower, deeper carve with a berm of snow
  on the outside of the turn; braking, a wide, shallow skid; where the
  snow under its nose is drawn as the glacier's ice (cell by cell, along
  the ice's ragged edge), a thin scratch. On a groomed run the line is
  shallower and narrower than in powder
- Wiped out by an edge catch or a bad landing and still sliding at 2 m/s or
  more, the rider's body smears the snow. A crash that stops the rider dead
  (a tree, a rock or a boulder) leaves a 1.2 by 0.8 m sitzmark. It is laid
  on `SnowboardPhysics.OnCrash`, once the board has stopped, not when the
  wipeout starts
- The board lays no line below 1.5 m/s. The line breaks in the air, on
  boxes, rails, kickers and the start box, over a crevasse and on a
  teleport, and starts afresh on landing
- The other riders leave two ski lines or a board's groove, the Sasquatch
  leaves a 0.32 by 0.56 m print at each footfall while it hunts (not while
  dazed), and the animals leave prints, beds and slides. A print where the
  snow is drawn as ice is a frosty scratch, and nothing is marked over a
  crevasse
- A mark lasts 24 s behind the board, 16 s behind the other riders, 14 s
  for the board's scratch on ice and 40 s for a print, bed, slide or
  sitzmark, fading out over its last 6 s, and holds while paused. Every
  mark is cleared when a run starts and at the title
- All the marks are one mesh of 4,096 segments, the oldest written over
  first, drawn in one call with the snow's own URP Lit shader, 2 cm above
  the snow as it is drawn, their walls catching or losing the sun. Every
  line, the other riders' as well as the board's, lays a section at least
  every 1.4 m on a straight, so it stays on the snow over the rollers; on
  the tallest rollers, from about 5 km down, a segment can still dip up to
  about 1 cm into a crest. With many riders and animals about at once the
  oldest marks go before they have faded. The `SnowTracks` shader is still
  unused, and the chosen board trail still draws over the groove
- Animals on the mountain (`WildlifeDirector`): birds in the trees, elk
  herds and snow foxes in every mode, and a bear to chase in Standard runs.
  They are placed from the run's seed between 0.5 and 8.8 km, 200 m above
  the glacier, and none of them can crash into or block the rider. They
  leave once 400 m away or out of sight behind the rider, and go when a run
  starts and at the title. Paused they hold still; once a run ends they
  carry on quietly behind the results
- The elk, the bear and the fox share one four-legged rig built in code,
  with one skinned mesh each (`CritterBody`, `WildlifeArt`). The elk are
  warm brown with a pale rump, and each herd's bull wears one of three sets
  of antlers. The bear is round and brown, in a red knitted scarf that
  glows a little at dusk and streams back as it runs. The fox is white with
  a big brush tail. They walk, trot, gallop, graze, lie down, rear and
  stumble with their hooves and paws flat on the snow, and each print
  lands under the foot as it comes down. Taking on the snow (a fox hiding,
  the bear fading away), every part but the dark eyes, nose and claws goes
  white with the coat
- Flocks of 5-8 slate-grey birds with dark hoods perch in the crowns of
  pines, birches and dead snags ahead of the rider (`BirdSpecies`,
  `BirdFlock`): in 25% of those trees before 2 km, 12% to 5 km and 10%
  beyond, with at most four flocks out. A flock settles only in a tree
  the camera cannot see or that is 50 m or more away
- A flock bursts from its tree in a puff of snow when the rider comes
  within 26 m or will pass within 18 m in the next second, when a throw
  lands within 10 m of the tree, when the Sasquatch comes within 40 m, or
  when the tree goes (an avalanche flattens it). The birds fan out up and
  away from what flushed them and are gone within 5 s
- Elk herds, a bull and two to four cows, graze on open snow off the runs
  (`ElkSpecies`, `ElkHerd`): the first once the rider is 0.7-1.1 km down,
  then one every 0.9-1.6 km, placed 140-260 m ahead and 20-60 m to one side
  of the rider's line, facing it, clear of trees and out of sight. Where the
  fog would show a herd that close it stands 20 m past the fog line instead
  (about 284 m out in clear midday air, 320 m at most). A seed gives the
  same herds whatever the rider's speed or frame rate. At most two herds
  are out
- Within 110 m their heads come up one after another to watch the rider go
  by, and in three herds out of five the bull turns to face it. A herd goes
  back to grazing once the rider has been more than 135 m away for 3 s
- A herd scatters when the rider comes within 32 m, the Sasquatch within
  70 m, or a throw hits an elk or lands within 10 m of one. Each elk
  gallops off at 12-16 m/s on its own heading, within 85° of straight away
  from the threat and 110° of straight downhill, so across or down the
  slope and never up it. The headings fan 30-60° apart where that leaves
  room and closer where it does not: a threat straight below sends the
  herd bunched across the slope. They steer round trees and steep ground,
  which can turn one further for a moment. An elk leaves once it has run
  2 s and is out of sight, or 4 s after its 6-10 s run ends
- Snow foxes, one in five with a partner 2-4 m away (`FoxSpecies`,
  `SnowFox`): the first 1.2-1.8 km down, then one every 0.7-1.3 km, placed
  90-160 m ahead and 8-28 m to one side, on or off the runs, out of sight
  or at least 120 m ahead. At most two are out
- A fox stands or trots about sniffing the snow. At 55 m it stops and
  stares at the rider with its ears up, then over 1-1.5 s lies down and
  curls its tail over its nose while its coat takes on the colour of the
  snow and it sinks 6 cm into a bed. It lies still while the rider goes by,
  and never hides twice
- It bolts when the rider comes within 6.5 m (5 m when slower than 2 m/s),
  when a throw hits it or lands within 4 m, or when the Sasquatch comes
  within 12 m: its white coat comes back in a fifth of a second, and it
  springs up in a puff of snow and zig-zags away at 11-14 m/s, off the
  rider's line
- A bear to chase down the slope, in Standard runs (`BearSpecies`,
  `BearActor`, `BearChase`): the first once the rider is 1.5-2.5 km down,
  then one every 2.5-4 km, at most three a run and none past 7.4 km. A bear
  is put off by 200 m while the Sasquatch is within 400 m, the rider is
  down or the last bear is still out, or when no spot will do
- It waits on open snow 120-335 m ahead, just past the fog line, within
  30 m of the rider's line and out of sight, facing downhill with its nose
  in the snow. When the rider comes within 85 m, or has had it in view for
  3 s, it rears up with a roar for half a second, then races off down the
  fall line
- Against the rider's 120 km/h tuck it runs at 80% (96 km/h) while more
  than 120 m ahead, 90% (108 km/h) from 120 m to 30 m and 96% (about
  115 km/h) closer in, and at 90% while the rider is down. These are
  speedometer speeds: it goes over the snow the way the board does
  (`BearPath.OnSnow`), so the slope takes the same share of its speed as
  of the rider's, and on any slope and at any angle it stays slower than a
  flawless tuck on its line. On a straight line a flawless tuck catches it
  unaided, but only after about 30 s from a startle at 85 m; at 100 km/h it
  never does unaided and takes two to eight trips, and at 110 km/h one to
  four
- It weaves 15° either side of its line, less as the rider closes from
  40 m to 30 m and not at all nearer in, so a throw that leads it lands
  unless it changes course or pace while the throw is on its way (round a
  tree, onto a groomed run, off a lip, or speeding up in the half second
  after the rider closes within 30 m) or drops too far past a brow. It
  keeps to a groomed run within 45 m, steers round trees and rocks and flies off lips. Above
  83 km/h (its speed as the speedometer reads it, so on any slope), which
  is most of a chase, it slides on its belly and leaves a slide in the
  snow; slower, it gallops and leaves prints
- A throw that hits it after its first 2 s of running trips it for 0.6 s
  under circling stars: it drops to half its speed at once and slows
  further, which gives a flawless rider 20-30 m. It cannot be tripped again
  until 4 s after it is back up. A throw at a waiting bear startles it
- Riding into it tags it (within 3.5 m across the snow and 2.5 m in height,
  and not while the rider is down): 2,000 points into the trick score with
  "TAGGED!" over it, once a chase (`Constants.Targets.BearTag`), counted in
  the results' "Targets hit". It tumbles head over heels into a hollow in
  the snow, sits up, lumbers off across the slope and fades into the snow
- Otherwise it gets away: when the Sasquatch comes within 150 m of it, at
  8.7 km, once the rider has gone 10 m past it, once it is further ahead
  than the fog line (held to 140-200 m) or after 45 s. It lopes off at
  13 m/s, 35-60° off the fall line, and fades into the snow if still in
  view 12 s later. A run that ends during a chase lets it lope off quietly
- Throws hit the elk, the foxes and the bear (each an `IShotTarget`): a puff
  of snow and the white hit marker. A hit scatters the herd, makes the fox
  bolt, and startles a waiting bear or trips a running one. Birds have no
  body to hit; a throw that lands within 10 m of their tree flushes them.
  No animal pays points for a hit, and the bear pays only for its tag
- Animal calls (`WildlifeSounds`), synthesized like every other sound and
  heard from where they happen, one per flock or herd: wings and alarm
  chirps as birds burst out, a snort as a herd looks up (about one time in
  three followed by the bull's bugle, at most once in 20 s), hooves as it
  scatters, two quick yips as a fox sees the rider or bolts, and a soft
  fwump as it curls up
- The bear roars as it rears, gives a bonk and an "oof" when it stumbles,
  growls when tagged and huffs as it gets away, on a voice of its own that
  never takes one of the eight world voices. Through the chase it pants: a
  huff every 1 s with the rider 90 m or more behind, quickening to every
  0.6 s and louder as the rider closes to 6 m (`BearPanting`), and stops
  as soon as no chase is on
- A bear tag brings the rider's big cheer, even straight after a trick's
  cheer, and a 0.25 s gamepad rumble. Animal calls play only during a run,
  and none reach the bottom of a crevasse
- A bear meter under the chase meter while a bear runs (`BearMeter`):
  "BEAR" in honey, a bar that fills as the rider closes in, and the gap in
  metres. It reads "BEAR  STUMBLED" while a throw has the bear down, and
  "BEAR  GOT AWAY" for 1.5 s as the bar drains after an escape; a tag takes
  it down at once
- Announcements for the bear (`WildlifeText`): "BEAR!" over
  "Ride it down. A throw trips it." in honey for 3 s as a chase starts, and
  "BEAR TAGGED!" over "+2,000" in gold for 2.5 s. An animal's line never
  covers the Sasquatch's ("SASQUATCH!", or "WIPEOUT!" while the chase meter
  is up): it is dropped, not held back (`AnnounceRules`)
- A one-time hint 3 s after a bear rears up, as "BEAR!" clears: "Catch
  the bear: ride into it - a throw makes it stumble". It is up only while
  that chase is on: a tag or a getaway takes it down, and a chase over
  before it is due leaves it for the next bear. A rider who has tagged a
  bear never gets it. The results add "Tagged a bear!" (or
  "Tagged 2 bears!") after the leaderboard rank
- Four achievements for the animals (`WildlifeAchievements`): "You're It!"
  for tagging a running bear, "Bear Tracker" for tagging 5 bears,
  "Birdwatcher" for flushing 25 flocks of birds and "Sharp Eyes" for
  finding a snow fox hiding in the snow (one the rider or a throw flushes
  after it has blended in, not one the Sasquatch flushes on its own). Bears and flocks count over any number of runs, in two new
  save fields (`TotalBearsTagged`, `TotalFlocksFlushed`) that older saves
  load as 0
- Animals can be placed and set off from code, whether or not the director
  places its own (`WildlifeDirector.Spawning`): `SpawnFlock` and `Flush`,
  `SpawnHerd` and `Scatter`, `SpawnFox` and `Bolt`, `SpawnBear` and
  `Startle`. A scripted flock takes the place of the flock gone longest,
  else the one flying longest, else the one sitting longest
- Engine-free rules for all of it, tested without Unity: 354 new test
  cases
  - Tracks (56): `TrackProfile`, `TrackPalette`, `TrackPen` (with every
    segment's clearance over the rollers), `TrackFade`, `TrackRing`,
    `Footfall`, `TerrainSurface` for the snow as drawn and
    `GlacierMesh.IsIceUnder` for the ice as drawn
  - Bodies (37): `CritterRig`, `CritterPose`, `WildlifeArt`
  - Birds (48): `BirdRules`, `BirdFlight`, `BirdPerch`, `BirdCrowns`,
    `BirdArt`
  - Elk (48): `ElkRules`, `ElkMind`, `ElkSchedule`
  - Foxes (34): `FoxRules`, `FoxBrain`, `FoxSchedule`
  - The bear (50): `BearChase`, `BearPath`, `BearSchedule`
  - Shared (6): `WildlifeRules`
  - Sound (34): `WildlifeSounds`, `BearPanting`
  - HUD (21): `BearMeter`, `AnnounceRules`, `WildlifeText` and the bear
    hint (`ToyHints`)
  - Achievements (9): `WildlifeAchievements`
  - Throws (11): `Ballistics.LeadOverSnow` against a bear run by its own
    steps (`BearPath.OnSnow`): where a steep pitch runs out, at the brow
    of a steeper one, over the rollers, down a drop's landing, angled
    across the slope, aimed at its back and behind a bank no throw gets
    over; a pellet over a ridge it just clears; an elk led at its pace
    onto a flat; even snow; and where it leaves the lead alone, the edge
    of reach and a crease among them
- Play Mode tests that riding lays a groove, that the line breaks in the
  air and on a teleport, that a crash leaves a sitzmark and that a new run
  and the title clear every mark (`SnowTrackTests`); that a startled bear
  runs down the slope, a throw trips it and riding into it tags it once for
  its points (after which it is no longer led as a board), that it stops
  weaving with the rider close behind and that on the real mountain the
  slope takes its share of its speed as of a board's, as its body says it
  goes on (`BearChaseTests`); and for the bear's announcements and meter
  and the Sasquatch's line winning (`UiBearHudTests`). An Edit Mode test in
  Unity checks that a fading bear takes on the snow in every part but its
  dark eyes, nose and claws, and keeps no property block at rest or fully
  hidden (`CritterCamouflageTests`)
- Rider outfits, chosen on a new RIDER row in Settings and all free from the
  start (`RiderSkinType`, `Cosmetics.RiderSkins`, `RiderOutfit`,
  `RiderGearArt`):
  - Classic: the orange jacket, as before
  - Toy Soldier: a toy soldier moulded in one plastic from the round helmet
    to the lumpy base that hides the board, with a belt of ammo pouches,
    laced boots and a rifle slung on the back
  - Spiky Merc: a mercenary with tall spiky blond hair, a sleeveless dark top
    with one shoulder guard, baggy trousers and a broad blade on the back
  - Snow Bunny: a pink, fluffy bunny suit with a hood, long upright ears and
    a round tail, white mitts and round padded boots
  - Lost Hiker: a white jumper with red stripes, a red-and-white bobble hat,
    round dark glasses, jeans, and a rucksack with a walking stick
  - Neon Rad: a magenta, cyan and yellow one-piece that glows a little after
    dark, with big hair, a glowing headband and mirrored shades
- A COLOUR row for the Toy Soldier's plastic: Green, Tan, Blue, Grey, Red or
  Black (`ToyColor`), and its pellets match. For the other outfits the row
  is dimmed and reads "TOY SOLDIER ONLY"
- A preview of the rider beside the Settings rows (`RiderPreview`). It turns
  and carves, throws a snowball (or fires three pellets) every 7 s, and is
  captioned with the outfit and what it throws ("THROWS SNOWBALLS",
  "FIRES TAN PELLETS"). It has its own light, the same at every quality
  level and at any hour of the run, so a colour looks as it will on the slope
- While the camera is at the rider's eyes (in first person, as a switch of
  view leaves or reaches them, or with the chase view pulled right in), the
  rider's head and torso only cast shadows, outfit pieces included
- Throwing (`ProjectileThrower`): F, the left mouse button or the gamepad's
  right trigger throws a snowball at up to 38 m/s, at most one every 0.45 s.
  The Toy Soldier fires pellets in its colour instead, at 65 m/s, every 0.16 s
  while held
- A throw is aimed at whatever is at the centre of the view within 160 m,
  leads the Sasquatch or another rider when the view is on one, and keeps
  40% of the rider's own velocity. Snowballs arc out to about 120 m; pellets
  fly nearly flat
- Holding the right mouse button or the gamepad's Y button aims: the view
  narrows to 58°, the look slows to 60% and throws lose their wobble (a
  pellet keeps 0.2°). The rider holds up a snowball, or raises the rifle
- C or a click of the right stick toggles a crosshair, which also shows while
  aiming: a ring and dot in the ammo colour, tighter while aiming, with an
  arc that fills as the next throw gets ready
- A hit marker shows for 0.2 s, crosshair or not: gold when the hit scored,
  ice blue when it dazed the Sasquatch and white when it scored nothing
- V or the gamepad's Select button switches to a chase view 4.5 m behind and
  1.8 m above the rider's middle. It follows the line ridden rather than the
  spins and leans with that line's slope, holding its lean when the rider
  slows to a stop; in the air it keeps a downhill lean, and an uphill one
  levels out. It is pulled in when something is in the way. The choice is
  saved
- Looking around swings the chase view round the rider, and it drifts back
  behind once the look has been left alone for 1.2 s; aiming moves it over
  the right shoulder. The rider's head turns to look as well
- Throws land in a puff of snow or with a plastic tick. The click that starts
  or resumes a run never throws, and nothing is thrown in a wipeout or a fall
  into a crevasse
- Things to hit (`GameManager.ScoreTarget`, `Constants.Targets`). Each pays
  once in a run, into the trick score, with a popup of a word and the points:
  - Snowmen, alone or in twos and threes, topple when hit or ridden into,
    and their heads and hats bounce off. 250, "TIMBER!"
  - Signs wobble on their posts and lean further with each hit. Warning
    signs pay 150, "CLANG!"; trail signs and info boards 200, "BONK!"
  - Balloons, in bunches of 3-5 in six colours, pop one at a time in a burst
    of confetti, shot or ridden through. 100 each, "POP!"
  - Christmas trees hung with red, blue and gold lights and a star: a hit
    puts every light out with a fizz and sparks. 300, "LIGHTS OUT!". Riding
    into one is a crash, as with any tree, and scores nothing
- The props are placed from the seed (`PropLayout`, `PropFactory`): balloons
  gather at the tops of runs, Christmas trees and snowmen in the glades.
  Scattered props keep off the runs, the ice, chutes, drops, cliffs and the
  spawn
- A throw that hits the Sasquatch dazes it for 1 s (`SasquatchAI.Stun`): it
  staggers to a stop and sways on sagging knees under a ring of gold stars,
  and cannot catch the rider. 500 points, "DAZED!"
- It cannot be dazed again until 3 s after it comes round. The chase bar says
  when it is dazed
- Other riders share the slope (`NpcDirector`, `NpcRider`): eleven kinds of
  skier and boarder, among them the Neon Hot-Dogger, Powder Bro, Ski
  Instructor, Lodge Snob, Team Rival, Old-Timer and Ski Bunny, each with its
  own look and pace
- Three at a time from 300 m, five from 1.2 km and seven from 3 km (five at
  most on a phone), joining 80-300 m ahead or 60-110 m behind to overtake. They
  carve S-turns, keep to a nearby groomed run, steer round trees, rocks, crags
  and park pieces and never touch the rider
- Each kind has twelve lines of its own, shown in speech bubbles: chatter as
  the rider passes, cheers for a trick landed within 40 m, and fright at a
  Sasquatch within 60 m, which sends them fleeing with their arms flailing
- A throw that hits a rider lands with a crump or a tick and knocks off a
  puff of snow or chips of plastic. The rider flinches and shouts, swerves
  off the line of the shot and speeds away, then shakes a fist and keeps a
  grudge for 25 s. Hitting them scores nothing
- When a run ends they ride on quietly behind the results
- The rider has a voice (`RiderMood`, `RiderVoices`): a gasp at the
  Sasquatch's roar and when it comes within 150 m (again only once it has
  dropped back past 300 m), yelps while it is within 50 m, an "oof" at a
  wipeout and a scream down a crevasse
- A cheer for a landed trick (not a plain air) or a grind worth 1,000 points,
  at most every 2.5 s, and a bigger one at 3,000 points or a combo of 3. A
  "phew" when the Sasquatch is dazed within 120 m
- Each outfit speaks at its own pitch, and all but Classic cheer in their own
  way: "hup!" and "hoo-ah!" (Toy Soldier), "hyah!" (Spiky Merc), a squeak
  (Snow Bunny), a yodel (Lost Hiker) and a rising "whooo!" (Neon Rad)
- Each kind of other rider babbles in its own voice, low or high and at its
  own pitch, from where it rides (`NpcVoices`), and whooshes past within
  6.5 m
- Sounds for the toys (`ToyCue`, `ToySounds`): a snowball's throw and crump,
  the pellets' pop-gun "pok" and plastic tick, balloon pops, a slide whistle
  for a toppling snowman, and a clang for metal signs or a knock for wooden
- A fizz of dying bulbs for a Christmas tree, a bonk and circling birdies for
  the dazed Sasquatch, a plastic click to aim and a swoosh to change view.
  The points blip climbs in key through a streak of hits
- On the glacier the board skitters on the ice, and the ice creaks near a
  crevasse. In a fall the ride's sounds cut out, the Sasquatch's breathing
  fades and the music sinks under rushing wind; a crunch at the bottom, then
  silence and no game-over sting
- Ski runs from 768 m (`RunLayout`), in 384 m stretches between the chute
  lanes: 32 m groomed runs cleared of trees and rocks, and narrow 10 m tree
  runs from about 2 km, cut through the forest and lined with trees every
  6-9 m. The edge trees keep 3 m off coins and clear of rails, and are
  planted over the frames after their chunk is built
- Groomed runs are open, fenced or lit (`RunLiningArt`): orange fencing on
  bamboo poles every 4 m, or strings of red, green, blue and warm-white bulbs
  (some all warm white) on posts every 8 m, along stretches of one or both
  edges
- Lit runs start at about 2 km. Open runs are marked by a few leaning bamboo
  poles with orange tips. The fencing is solid (see Changed); the lights and
  poles have no collider
- Runs get harder down the mountain: green before 2 km, blue to 5 km, black
  to 7.5 km and double black beyond. A tree run is black at least
- A trail sign at the top of a run shows its difficulty (green circle, blue
  square, black diamond or double black diamond) and its kind: CRUISER,
  GROOMED, NIGHT RUN or TREE RUN
- DROP or CLIFF warning signs on both sides of each run-up, a HALFPIPE board
  above each chute's opening, a BUNNY HILL board and a SLOW sign at the
  start, and other boards about the slope (TRAIL MAP, HOT COCOA, NO YETIS)
- Cliff jumps from 2 km (`TerrainFeatures`, `CliffArt`), in 25% of the drop
  cells that hold no drop (35% from about 5 km): a 10 m face, 13 m from
  about 5 km, after a long run-up and a 12 m table
- A ridge of grey, faceted rock capped with snow stands either side of the
  lip, with rounded outcrops beside it, shorter bands and boulders on the
  table above, and strata lying flush in the snow of the face below. The
  lane over the lip stays clean snow, and banded orange-and-black poles with
  pennants mark the lip
- The rock above the lip is solid and tagged `Rock`, so riding into it
  beside the lane is a crash, as with any rock. Nothing solid stands below
  the lip, where riders land, and the poles have no collider
- A glacier from 9 km, late in a run at dusk (`GlacierLayout`): every
  1,280 m an ice field of 900-1,150 m, then snow again. Bare ice is drawn
  pale blue, with a faint glow so it still shows at night
- Ice has a fifth of the snow's grip (`IceGrip`): the slope pulls harder,
  braking and turning are weak, turns slide wide and the board runs a little
  faster, without spraying snow. Snow rides exactly as before
- Crevasses well inside each field: slots 8 or 12 m across and 104-128 m
  down the slope, with at least 24 m of ice between them across the slope
  and 32 m along it. They grow commoner further down
- They are real holes, cut from the ground and its collider, with walls that
  drop 26 m from pale ice through blue to black, under a jagged snow overhang
  hung with icicles (`CrevasseArt`)
- Bamboo wands with glowing tips stand every 16 m along both sides of a
  crevasse, and a CREVASSE sign beside its top. A row of GLACIER signs
  crosses the slope 150 m above each field
- A fall into one is the end (`CrevasseWatcher`): the controls lock, the
  rider screams and flails, and the view tips down as the dark closes in.
  The bottom comes with a crunch and a hard shake in the last of the light,
  then the screen goes black and the run ends, 2 s after the drop
- The results read "SQUASHED!" (`RunEndReason.Crevasse`), lost in the dark
  at the bottom of a crevasse. The Sasquatch cannot catch a falling rider
- The results screen has a "Targets hit" row after "Best combo", with the
  points they paid in brackets. It is left out when nothing was hit
- A CREVASSE warning on the HUD when one lies within 25 m ahead along the
  rider's line: with an arrow the quicker way round when it is dead ahead,
  or an alarm on its side when it is close beside the line. It keeps its side
  of the HUD over a gust or boulder warning
- Labels in the world (`WorldLabels`): each target's word over its points,
  rising 1.2 m and fading out by the end of 1.2 s. Hits on the same kind
  within 3 m and 0.6 s add up into one ("POP! x3")
- Speech bubbles for the other riders' lines, tinted by mood and edged in the
  speaker's colour, at most three at a time. The line of a speaker off screen
  shows at the edge of the screen with an arrow
- One-time hints that every rider sees, new or not (`ToyHints`): at 0.2 km,
  for the throw, aim, crosshair and view keys not yet used, and 4 s after
  the Sasquatch first appears, how to daze it
- The title screen lists the new keys: F or left click to throw, right click
  to aim, C for the crosshair and V for the view
- Engine-free tests for the outfits, throwing, targets, props, runs, cliffs,
  the glacier, the other riders, voices, labels and the chase view's slope,
  and an Edit Mode test for the toy events (`ToyEventsTests`)
- Play Mode tests that a snowball thrown at a target hits it once and meets
  a moving one where it is (`ThrowProjectileTests`), that a shot reports
  whether the target it hit paid (`ShotPaidTests`), and for the chase view's
  boom and the hidden head (`ChaseViewTests`), the CREVASSE warning's
  priority (`HudHazardTests`), the preview's light
  (`RiderPreviewLightingTests`) and the Sasquatch's breathing in a fall
  (`SasquatchBreathTests`)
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
  combo popups, a grind balance meter, a JUMP! cue on ramps, powerup timers,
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
- Storm Mode (`WindModel`, `StormDirector`): 50 m visibility, heavy snow and a
  wind with announced gusts that pushes the rider sideways and turns the board
  (less when tucked, and with no turn in the air)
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
  soft-knee stance, edging into carves, tuck, braking skid, jump crouch,
  ollie pop, landing compression scaled by airtime, all four grabs
  (the hand reaches the right spot on a tweaked board and the view tips down
  to it), spin wind-up, flips (body and view rotate with the scored flip, then
  settle upright), boardslides with the board across the rail (up on top of
  it) or across a park box deck, the body wobbling with balance and sinking
  into a held box ollie, a head-over-heels wipeout or a sideways slam for an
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
  full launch at 120 km/h; drop landings fan out at 45°). Lines mix small,
  medium and large snow kickers (with flared, rideable sides) and Fun, Flat
  and Down boxes. Tutorial lines start at about 0.2 km, beginning with a
  kicker and a fun box straight ahead
- Kickers and drops pop the rider at the lip without a button press
  (`RampZone`). Holding jump through the lip goes higher, and a hop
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

- The lodge at the foot of the trick park is the Alpine Lodge, on its signs
  and its banner too
- The board trails are drawn anew. Fire licks up off both edges of the board
  and throws embers, Rainbow is a floating ribbon of six soft bands, and
  Lightning is two forked bolts over charged snow. They start under the
  board, can be seen through, cover the snow by day and glow at night. What
  unlocks them is as it was (`TrailFx`, `TrailPainter`)
- The Classic rider wears a bobble hat in place of the white helmet, a gaiter,
  and a jacket and gloves in knit, and has a nose and a smile. The Lost Hiker
  is in knit too, and the Snow Bunny in fleece
- Outfits no longer bring a board or boots of their own, the Toy Soldier
  aside: the board is the player's, and the boots take the outfit's colour
  until one is picked
- The other riders' boards have the new board's outline
- The log lodges have shingled roofs and brick chimneys
- The foothills end in broken, pointed peaks, with the trees lower on them
  (`SkyFoothills`), and the sky and its haze have stronger colours
- Shadows have soft edges on the Medium quality level, which the web build
  uses
- The High quality level no longer makes a depth and an opaque texture that
  nothing read
- The course cycle is 10,360 m long with nine sections: town, glacier, boulder
  field, couloir, tree line, cliffs, trick park, Alpine Lodge and moguls. The
  first glacier is at 10.2 km, the first boulder field at 11.64 km, the
  couloir at 12.64 km, the tree line at 14.04 km, the cliffs at 15.44 km, the
  park at 16.64 km, the lodge at 17.44 km and the moguls at 18.16 km. All that
  differs between sections stands in one table (`CourseMap`)
- Crevasses are bigger and look torn: 152-208 m long and 12-24 m across at
  their widest, with ragged edges, layered walls of ice, snow cornices and the
  stumps of snow bridges. On about four in ten one lip stands 1.5-4 m higher
  than the other. The glacier is 1,440 m long
- The couloir is steeper (0.42, about 23°) and 1,400 m long, and its gullies
  zig-zag up to 25 m either way between stepped walls of jagged rock with
  crests some 55-70 m over the floor. Brushing a wall slides you along it;
  only more than 40 km/h straight into it is a wipeout (`CouloirProfile`,
  `WallRules`)
- Cornice drops and cliffs end in a sheer step with a jagged rock face under a
  broken edge, instead of a rounded slope (`CliffStep`, `StepOutline`,
  `RockFaceArt`). They still launch you at the lip
- The Sasquatch finds another gear every 10 km instead of topping out at 22
  km. Each step makes it 7% faster while the rider is down and raises its top
  pace, up to 209 km/h. Behind a rider who stays up the difference is felt at
  10 and 20 km and is about half a percent a step after that (`ChaseRules`)
- On Easy, on long rails and lift cables, the rider leans over slowly, and a
  short push every few seconds holds the line. On every difficulty falling off
  one still pays the metres ridden (`GrindBalance`)
- Storm Mode's gusts hold off on the approach to a lip in the cliff section
  until the rider has landed (`CliffLull`)
- Bears have a bare neck until they are tagged, and wear a tracking collar
  from then on, in place of the red scarf
- The frame rate is held to 60 by default. In a browser it used to follow the
  screen's
- Rail Rider asks for 1,000 metres of grinding, up from 100
- Controls. In the air the left stick (A/D) spins and the bumpers (Q/E) do
  rodeos; on the snow the bumpers carve. The right trigger throws, and how long
  and how far it is pulled sets how hard. Tuck is the stick forward (W), X, or
  holding jump
- Kickers, log ramps and cabin roofs no longer launch you by themselves: jump
  in the band. Cornice drops and cliffs still do
- Rails are 12-20 m long and half as thick again, lie along the slope with a
  packed-snow ramp up to them, and pay by the metre
- The Sasquatch starts 600 m behind on Normal, runs at 92 km/h at 5 km and
  gains about 1 km/h for every kilometre, and closes harder on a long lead
- Crashes are a sliding, tumbling wipeout with loose limbs, seen from behind,
  and an automatic get-up. The controls are back in about 2 seconds instead
  of 3.5-5.5, at 35 km/h
- The course cycle is 6,280 m with the town at its head, so the first glacier
  is at 10.2 km, the first couloir at 11.48 km, the first tree line at
  12.68 km and the first moguls at 14.08 km
- The mountain falls at the course's grade instead of a steady 0.15
  (`CourseMap.Drop`): 0.15 on the bunny slope, 0.23 from 1.5 km and
  steeper in the couloir. The rollers grow with the grade (up to 1.53
  times) except on and beside drops, cliffs, cabins and lodges, and fade
  out of the couloir and the mogul field (`TerrainFeatureSettings.RollerGrowth`
  switches that off). The earth in the ground's tint starts on steeper
  ground as the grade rises, the couloir's rock shows bare, and the
  sections get no forest-floor tone
- Top speed follows the steepness (`BoardSpeed`): 120 km/h up to the
  bunny slope's grade, about 126 km/h on the main grade and at most about
  138 km/h on the steepest snow. Riding across the slope is slower, and an
  unbraked climb never stalls below 15 km/h. The Sasquatch's pace and the
  bear's path follow the same grade, so a wipeout costs about the same
  ground on steep snow as on the bunny slope
- Nitro is timed: it raises the top speed to 170 km/h for its 5 s, eases
  it back to 120 km/h over the last 1.5 s, and the board then sheds the
  extra speed at 10 km/h a second. With the gold skis it is capped at
  180 km/h
- The rider stands side-on. Riding regular the left foot is forward, the
  chest turned 60° and the hips 80° toward the toe edge, and the boots sit
  across the board in bindings turned 12°; after a landed half turn the
  rider rides switch, the mirror image. After a heading snap the body and
  board keep their place and the first-person view glides round to the
  new line in about 0.5 s. The board trail starts at the board's trailing
  end, and the settings preview opens on a three-quarter front view
- A new smooth, rounded rider body (`RiderBodyArt`): 6,032 triangles
  instead of 9,816, with the same 14 parts and sockets, and every outfit's
  gear refitted to it. The Classic rider wears a white helmet and
  blue-lens goggles over a face, with navy trim and cuffs on the orange
  jacket. Every outfit, and every other rider's clothes and skin, is matte
  except lenses, helmets, metal, skis and boards (and the mogul's gold);
  the toy soldier's plastic has a smoothness of 0.35
- Quick throws (F, left click, the trigger, or THROW without aiming) go along
  the way the rider travels across the snow, not to the middle of the screen,
  and come down 8 m ahead for a tap to 48 m for a full throw at rest, further
  at speed. Pellets come down 52-76 m ahead, flat about a metre over the snow.
  A quick throw is lifted just over a lip, a brow or a mogul crest and held low
  into walls. With the look turned 60° or more from straight ahead, a quick
  throw goes the way the view looks (`QuickAim`)
- A small cone along a quick throw's line steers it onto a target: 10°, 1.5-8
  m either side, 2-70 m out for a full throw (the Sasquatch out to 120 m) and
  6 m past its mark for a tap, the Sasquatch first, then whatever is nearest
  the line, and anything just hit last, only if the throw can reach it and the
  rider can see it. Such a throw is steady and leads its target; other quick
  throws keep the 1.1° wobble
- Aimed throws still go where the middle of the screen points, but at
  empty sky, or at something out of reach, they fly straight along the
  aim line (a full throw at 20° lands about 160 m out) instead of
  a 45° lob (`Ballistics.SolveAimed`, `Ballistics.LaunchAlong`). The
  crosshair marks where an aimed throw goes
- Snowballs leave from the throwing hand in front of the right shoulder.
  In first person the ball starts at least 0.6 m ahead of the eyes, so it
  shows in the frame it leaves, and a throw leaves after the rider and the
  view are placed for the frame, so it goes by that frame's spin and look
  (`ProjectileThrower.LastThrow`). Every throw keeps 40% of the rider's
  own motion, without the board's press into the slope
- The first-person look eases back to straight ahead 1.5 s after the
  mouse or stick is left alone, as the chase view does after 1.2 s and
  touch after 0.5 s, and never while aiming
  (`FirstPersonCamera.LookYaw`, `SetLook`). The view widens with speed as
  before up to 180 km/h, then stops at 82.5° (`SpeedFov`)
- The day loops every 12 km (`DayCycle`): dawn 0-3 km, midday 3-6, dusk
  6-10 and night 10-12. Near 11 km the moon sets and the sun comes up
  ahead, and at 12 km a new day begins with a DAWN banner ("Day N. You
  rode out the night."). `GameManager.GetTimeOfDay` loops too. The music
  and the phase banners follow the furthest point the run has reached, so
  a recovery or a teleport back up the slope never switches them back;
  the sky follows where the rider is. Each part of the day is announced
  once per run, and a banner waits up to 8 s for the HUD's banner slot
- The sky's backdrop (the dome, far ridges and foothills) is pitched to
  the course's mean grade over the next 400 m, so the horizon lies on the
  slope ahead: 0° on the bunny slope, about 4.4° on the main slope and
  about 8.2° on the couloir floor. The stars, sun and moon are not
  pitched. The headlamp dips 18° plus the extra fall of the next 10 m, so
  its beam's centre lands 9-10 m ahead on any grade.
  `SkyModel.SlopeGrade` is replaced by `StartGrade` (0.15) and `MainGrade`
  (0.23)
- The two dusk light keys drop from 1.48 and 1.85 to 1.35 (at 6.25 km)
  and 1.62 (at 7 km), so sunlit snow stays inside white on the couloir's
  steepest snow (a grade of about 0.36)
- The glacier is the first section of every course cycle: an ice field at
  the head of each 5,080 m cycle from 9 km instead of one in every 1,280 m
  band. The crevasse watcher rests between the ice fields, and the GLACIER
  rows after the first stand 40 m above their fields. BUNNY HILL boards
  stand only on the first 600 m
- Landing room is refitted for a full jump with the gold skis on the
  0.23 grade: kickers keep 100, 120 and 146 m clear past their lips, the
  log ramp 106 m, cabins 115 m (`StructureLayout.CabinAfter`), and the
  ground past drops and cliffs is clear to 156 m and 175 m past the lip,
  ending in arcs
- Coins float 0.5 m over the drawn snow (the moguls included) instead of
  1.5 m; powerups stay at 1.5 m. The other riders stand on the snow as
  drawn instead of raycasting for it
- On a phone, speech bubbles are drawn 1.3 times, edge captions 1.25 times
  (instead of 0.9) and score popups 1.1 times; the touch VIEW label is 31
  units on every touch screen; and the standard upright speed panel is 22
  units taller to hold the GOLD SKIS tag. The coin bonus announcement
  reads "10 coins: double trick points for the rest of the run"
- The desktop air hint reads "In the air: steer or Q / E to spin, 1-4 to
  grab"
- Night Owl reads "Ride through the night to dawn with the headlamp" and
  unlocks at 12 km with night mode unlocked, since the night is 10-12 km
  of every 12 km day. Speed Demon needs 135 km/h
- Every code-built canvas is scaled by `UiCanvasFit` instead of
  CanvasScaler's Scale With Screen Size: the same match of half the width
  and half the height, but never shorter than 935 units sideways or
  narrower than 900 upright, so a phone's short screen still fits every
  layout. 16:9, 16:10, 4:3 and 21:9 windows look as before; a wider one
  draws the UI a little smaller instead of clipping it, and a window
  narrower than 5:4 shows the upright layouts
- The day's light is retuned (`SkyModel`). The sun is brighter and the
  light from the sky lower and bluer, so from the start to 7.5 km the
  sunlit slope gets at least 2.5 times the light of its shade (green, in
  linear light), where it got about twice, and the shade is a clear sky
  blue, its blue at least 0.2 over its red. The sun stands at
  24° at dawn (was 18°) and 40° at midday (was 50°). Keys at 1 km and
  6.25 km take dawn to the morning and the afternoon to dusk through a
  lilac haze, so the haze never passes through grey; its saturation stays
  at 0.08 or more to 9.2 km
- From 1 km to 6.25 km, through the morning and the afternoon, the sun is
  only a little warm, so sunlit snow reads as a warm white. It is gold at
  dawn and dusk
- The ambient light's three colours go straight into Unity's ambient
  probe (`AmbientGradient`, `EnvironmentController`), so the shade takes
  the sky's blue. From above comes the sky's colour, the snow's shade;
  from the side a duller mix of sky and haze, for tree sides, trunks and
  the rider; and from below the sunlit snow's bounce (`SkyState.Equator`,
  `SkyState.Ground`). Unity's own trilight mode blurs its three colours
  into one another (in 2023.2 a face looking straight up gets 0.54 of the
  sky colour and 0.46 of the side colour), so under it the shade came out
  lighter and greyer than the sky, by up to 0.11 at dawn. With
  `EnvironmentController._trilightAmbient` off (it is on by default) the
  sky's colour lights every side alike, as before. The rider preview in
  Settings lights its rider with a flat probe of its own and gives the
  world its probe back (`RiderPreview`)
- The forest floor's darker, cooler snow lies only in the forest bands
  beside the groomed runs and under the thickets. Among the groves'
  scattered trees, which stand tens of metres apart, the snow is only a
  little greyer than open snow, so the open fields stay white. The forest
  floor is never green, since under a warm sun a green-grey snow reads as
  a field of grass
- The art kit's pines wear yellow greens in place of blue-greens, and
  carry snow on the top half of each tier only, where it covered the top
  70% (`ArtLibrary`, `ArtLibrary.PineSnowLine`), so every tier shows green
  below its snow; the birds' perches follow the snow (`BirdPerch`). Dead
  trees are a weathered brown in place of grey. The ground cover's grass
  is a drier straw and its twigs a red-brown, and its tufts are bigger,
  six to ten blades up to 85 cm (`GroundScatter`)
- `SkyState` gains `Equator` and `Ground`; `TerrainFeatureSettings` gains
  `Structures`, `Relief`, `CabinChance` and `LodgeChance`; `ParkPiece`
  gains `LogRamp` at its end. `TerrainFeatures.IsReserved` and
  `BlocksPark` include the cabins and lodges, and `IsReservedByTerrain`
  and `BlocksParkByTerrain` give the terrain's own features alone
- Four of the achievements are for the animals. They come after `GetMeOff`
  (ids 17-20), so no saved id changes, and one is hidden as before.
  `AchievementId` moved, unchanged apart from them, to
  `Assets/Scripts/Progression/Logic/AchievementId.cs` (same namespace), and
  `AchievementManager` is an `IAchievementKeeper`
- The ten animal calls are new one-shot `SoundId`s (`BirdFlush` to
  `FoxHide`) after `CrevasseSquash`, before the loops, so only the seven
  loops (`WindLoop` to `StormLoop`) are renumbered, ten higher. Nothing
  saves these numbers
- A throw leads a running animal (`IMovingTarget`) as it leads the
  Sasquatch and the other riders, and whatever it leads on the snow, it
  follows the snow under it (`Ballistics.LeadOverSnow`), going by the way
  the middle of what the view met goes, so a throw at an animal's back is
  led as the animal goes. Its rise or fall over the throw's flight is the
  snow's, read from the terrain's heights every 2 m of the way. The
  Sasquatch, a rider, an elk or a fox keeps its pace across the ground;
  the running bear (`IMovingTarget.GoesLikeABoard`) goes as a board does
  (`BearPath.OnSnow`), so its lead crosses the ground more slowly where
  the snow is steeper and, angled across the slope, swings further across
  it. Its body gives the velocity it goes on with from where it is: its
  heading laid onto the slope under it now, at its speed. Led along the
  line it was on, a throw passed metres over or under the bear over the
  rollers, so most throws there missed, as they did down a drop's
  landing; led at a steady pace across the ground, it still passed up to
  4 m from the bear's middle where a steep pitch ran out. Now it meets it
  there. Where the slope steepens away from the rider, a brow can stand
  between the rider and where the bear will be: the lead is then eased
  back toward its line just far enough for the throw to clear the snow by
  its own radius and 8 cm (0.2 m for a snowball, 0.13 m for a pellet), so
  the throw goes just over the brow, meeting the bear if it has not
  dropped too far past it and otherwise passing just over it, rather than
  into the snow in front of the rider. Where a throw along its line would
  not clear the snow either, it is led to where the bear will be all the
  same. A lead that would put the throw out of reach is left as it was
- When the results name a tagged bear they list three of the run's
  achievements before "...and N more", not four
- `SnowboardPhysics.GroundIsTerrain` (read-only) says whether the board is
  on the mountain's own snow, not a box, rail, kicker or the start box, and
  `SasquatchGait.Phase` (where the stride is) is public, for the prints.
  The terrain gives the height of its snow exactly as drawn
  (`TerrainGenerator.TryGetSurfaceHeight`, `SurfaceSpacing`,
  `TerrainChunk.SampleSurfaceHeight`) and its material
  (`TerrainGenerator.SnowMaterial`)
- `ScoreTargetKind` gains `Bear` at its end, `HUDController` gains
  `IsBearMeterVisible` and `IsAnnouncing`, and `GameAudioDirector` is
  partial, with the animals in `GameAudioDirector.Wildlife.cs`
- `RampZone.ExtraLaunchHeight` adds metres of launch height on top of the
  ramp type's bonus, for the lip's own launch and for a jump pressed on it.
  Cliff lips add 2.5 m (`ParkFeatureBuilder.CliffExtraLaunchHeight`)
- A drop's launch zone and marker poles span the full-height core of its lip
  and a metre either side, instead of a fixed 26 m, and the poles stand on
  the snow instead of at the lip's height
- Above the glacier the chutes fill in between 8.6 and 8.9 km, and drops,
  cliffs, park lines and runs stop 200 m above the first ice
- Scattered trees and rocks are left off the runs, the funnels into and out
  of tree runs, and the ice; ground cover is left off groomed runs, the ice
  and the ground around each rail. Both are skipped after the seeded draws,
  so everything else stays put
- Powerups and coin lines move up to 24 m sideways to stay 6 m clear of a
  crevasse, out of a cabin's or lodge's solid parts
  (`StructureLayout.Blocks`) and 1.5 m clear of any tree or rock; a
  powerup or coin that still cannot is left out (`PowerupSpawner`)
- Mouse look and the right stick are separate input actions, so a fast flick
  of the mouse is never read as a stick. While aiming the mouse only aims
  and no longer spins the rider in the air
- The headlamp hangs from the rider's head instead of the camera, so it stays
  with the rider in the chase view
- `GroundDetail.Build` takes how far away the detail is drawn (240 m by
  default) and whether it casts shadows; a cliff's rock is drawn out to
  400 m, and the ground cover casts no shadows
- The Settings rows are tighter again, to fit the RIDER and COLOUR rows, and
  stand to the left of the rider preview
- `AudioManager` plays sounds at a point in the world, eight at a time (a
  ninth cuts off the oldest), and gives the rider's voice a source of its
  own. Pitched sounds take turns over four sources, so one pitch no longer
  bends another
- The slope is planted far more thickly. Tree and rock counts were a
  fraction of what the zone names promise (about one tree per two hectares
  in the "dense forest"); they are now set per hectare
  (`TerrainGenerator.TreesPerHectare`, `RocksPerHectare`) and come out at
  about 3 scattered trees per hectare on the tutorial slope, 10 in the
  forest and 5 below 5 km, with up to 2 rocks per hectare; the forest
  bands and thickets are in addition to these. Trees stand in groves with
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

- The Trail Fire, Trail Rainbow and Trail Lightning shaders and their
  materials, which no object used, and `ShaderManager`'s fields for them
- Particle fields of `CrashHandler` and `PlayerController` that nothing filled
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
