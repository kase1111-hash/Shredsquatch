# Shredsquatch

[![Version](https://img.shields.io/badge/version-1.0.1-blue.svg)](CHANGELOG.md)
[![License](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)
[![Unity](https://img.shields.io/badge/Unity-2023.2-black.svg)](https://unity.com/)

![At night the Sasquatch roars after a snowboarder through a village of Christmas lights: a street of glowing candy canes, a lit-up big wheel and falling snow](docs/screenshot-chase.jpg)

A 3D first-person snowboarding game and SkiFree spiritual successor—an infinite runner snowboard experience where a relentless Sasquatch pursues you down procedurally generated peaks. This winter sports game combines the nostalgia of the retro ski game with modern 3D graphics and a thrilling yeti chase mechanic. If you're looking for games like SkiFree or a snowboard endless runner, shred the powder, nail tricks, and survive the chase—distance is king.

## Overview

Shredsquatch is an addictive snowboarding infinite runner built in Unity (WebGL/HTML5 playable). You carve down an ever-unfurling, procedurally generated mountain in first-person view, dodging obstacles, chaining tricks, and racking up distance while a hulking Sasquatch emerges from the mist to hunt you.

Unlike the top-down original, this is a full 3D experience with arcade physics, dynamic powder effects, and heart-pounding chase tension. Snowboards replace skis, Sasquatch swaps in for the Yeti (with a nod via hidden Easter eggs), and rubber-banded pursuit ensures you're always on edge. Primary score is distance traveled (in kilometers), with a separate trick score for style points. Top speeds let you pull ahead, and a lead of a kilometre shakes it off for a while, but one mistake and those glowing red eyes close in.

Along the way you can throw snowballs: snowmen, signs, balloons and decorated Christmas trees react when hit and pay trick points, and a hit on the Sasquatch dazes it for a second. Other skiers and snowboarders share the slope and shout at you, the ski patrol comes by on skis or a snowmobile, people stroll and wave in the town and the lodge, groomed runs and tree runs cut down the mountain, and cliff jumps appear from 2km. Chairlifts run beside the groomed runs with cables you can grind, and slalom courses score you gate by gate. From 9km the course repeats for as long as you last: Hollypine, a ski town lit for the holidays whose streets you ride through the traffic; glacier ice torn by crevasses; a boulder field with icy creeks winding through it; a frozen river you can ride on or, through its holes, under; a frozen lake with thin ice, skaters, a hockey game and a sheet of curling; a couloir of steep gullies where boulders come down; a tree line of tall trees with tunnel runs and tight glades; a stack of cliffs with landings to line up and a ski jump on the last of them; a trick park; the Alpine Lodge, which you ride straight through, shops, roofs and coffee bar included; and a mogul field where a businessman on gold skis rides the bumps ahead of you. Animals share the mountain too: birds burst from the trees, elk herds watch you pass and scatter, snow foxes lie down and blend into the snow, and in Standard runs a bear runs from you down the slope, worth 2,000 points if you ride it down. A moose lets you know when you are too near, and then charges, once. Owls sit on the trees and the stumps and turn their heads after you as you pass. Your board leaves tracks in the snow, as do the other riders, the Sasquatch and every animal but the birds and the owls. A rabbit may run ahead of you for a few seconds, and snow belts give you a push back up to speed where the slope flattens or you have just been held up. Save up your coins and the Alpine Lodge will sell you a snow bike to ride instead of the board. You can ride in one of eight outfits, on a board, in boots and under a hat of your own choosing, the Classic one in a jacket and pants you pick too, in first person or from a chase view behind the rider.

**Core Loop:** Accelerate → Steer & trick → Survive → Outrun or get squatched. Never-ending until caught. High-score chases fuel replayability.

**Playtime:** 2-10 minutes per run. Perfect for itch.io and browsers.

## Current Status (v1.0.1)

**What works:**
- Snowboard physics with slope acceleration, carving, tuck, braking, powder drag, and a top speed that rises a little with the steepness
- A side-on rider: left foot forward, riding switch after a landed half turn, on a smooth, rounded, matte body
- Spins, grabs, flips that count every whole turn, and rodeos on the bumpers, in any air: a jump, a crest, a drop or a deck. Combo multipliers link real tricks only, and every landing is judged: stomped, clean, sketchy or a crash. A trick that keeps turning for most of its air is SMOOTH and pays a quarter more. Grinds are links of the combo too, and doing the same move over and over pays less and less. On Easy no trick can make you wreck
- Easy, Normal and Hard, picked beside DROP IN, with bests of their own (see [Difficulty](#difficulty))
- A course that changes as you go (see [The Course](#the-course)): a bunny slope, a steeper main slope from 1.5km, and from 9km a 15,736m cycle of ski town, glacier, light show, boulder field, ice river, frozen lake, couloir, tree line, cliffs, trick park, Alpine Lodge, mountain resort and moguls
- Procedural infinite terrain with seeded generation and chunk streaming
- Hollypine, a ski town at the head of every cycle: streets that run downhill between painted shops with lit windows and string lights, parked cars whose snow banks are ramps, benches and garden walls to grind, cars and snow plows to dodge or bounce off, snow ramps up to the shop roofs, back alleys full of things to ride over, and people on the sidewalks (see [Hollypine](#hollypine))
- Chairlifts beside the groomed runs and a gondola above each town, with moving chairs and cabins, and cables you can grind (see [Ski Lifts](#ski-lifts))
- Slalom courses of ten flag gates on the groomed runs, with points per gate, a streak, a time bonus and a clean-course bonus (see [Slalom Courses](#slalom-courses))
- Terrain features: rollers, halfpipe chutes, cornice drops, cliff jumps, and park lines of kickers and boxes
- Jump gaps: marked places to jump from, five to a lane in every section of the course and more on the open mountain, with a quiet sparkle at the take-off and points for reaching the far side (see [Jump Gaps](#jump-gaps))
- Cabin drifts from about 3.1km to 8.3km: snowed-in A-frame cabins whose uphill roof is buried in a wind-packed drift, ridden as a ramp to jump off the ridge
- Ski lodges beside the groomed runs from about 0.9km: log halls with a deck facing the run, with solid walls and a roof you can ride
- Log ramps in the park lines from 2km: a kicker with five logs laid up its snow deck
- Sasquatch chase AI with rubber-band distance tracking. It finds another gear every 10km, can be escaped or outlasted for points, and comes back faster. Each 10km also pays you a bonus
- Rail grinding on fence rails, metal barriers, pipes, lift cables, benches and garden walls, 3 park boxes, and balance mechanics
- Long rails, 80-120m of one line, in most sections of the course: fence lines, rope lines, fins of ice, fallen trees, snow fences and more, with now and then one of 250m, and a bonus for riding a whole one (see [Rails & Grinds](#rails--grinds))
- Fences and the sides of rails are solid: ride hard into one and you wreck, more gently and you bounce off along it
- A busy mountain top to start from: huts, a chairlift, skiers and boarders on both sides of the snow belt, and tips from the lift attendant as you pass (see [The Start](#the-start))
- A MOUNTAIN GUIDE on the title and pause pages: twenty mountain words with a picture of each, how to say it, what it is, where to find it on the way down and how to stay safe near a real one (see [The Mountain Guide](#the-mountain-guide))
- Snow belts: moving belts laid in the snow that bring you up to 90 km/h (see [Snow Belts](#snow-belts))
- A snow bike to save up for, 1,000 coins at the Alpine Lodge, with a ride, grabs and colours of its own (see [Snow Bikes](#snow-bikes))
- A title in letters of its own, hairy and snowed on, and menus of snow-topped slabs whose lit row grows hair
- A complete game flow: title screen (mode and difficulty, your records, local top runs), pause menu, results screen (new bests, unlocks, achievements, leaderboard rank) and settings (volumes, look sensitivity, rumble, rider outfit and toy colour with a turning picture of the rider, Sasquatch skin, board trail, and a display page with the view, the camera motion, a frame rate limit, smooth edges and an FPS counter), usable with keyboard, gamepad or mouse
- A MY GEAR page beside Settings: fifteen designs for the top of the board and fifteen for the base, pictures of your own, seven hats, goggles, gloves and long hair, eight jackets and eight pairs of pants for the Classic rider, and a colour wheel for nearly all of it (see [My Gear](#my-gear))
- A HUD built in code: distance and best, trick score, coins and what the last trick was worth, speed, the Sasquatch chase meter with a danger tint and the Sasquatch's head closing in along its bar, a bear meter while a bear runs from you, trick and combo popups, a line for gaps cleared, moose dodged and animals seen for the first time, a grind balance meter, a JUMP! cue at a ramp's lip, powerup timers, announcements, a pop-up for each achievement with the next one to go for, hazard warnings (CREVASSE on the glacier, THIN ICE on the lake and MOOSE among them), arrows that show the wind in Storm Mode, a crosshair with a reload arc and a hit marker, first-run how-to prompts and one-time hints for throwing, for dazing the Sasquatch, for catching the bear, for the snow belts and for smooth tricks. Phones get their own version of it, sideways and upright, with no text under 10 CSS px, and a GOLD SKIS tag shows while a run has the gold skis
- Points that pop up over hit targets and speech bubbles over the other riders, placed in the world on their own canvas under the HUD
- Sound: every effect, loop and music track is synthesized at runtime and wired to gameplay (see [Audio](#audio))
- A day as long as one lap of the course (15.7km), so every section keeps its hour, driving the sun, ambient light and fog, with a headlamp at night once unlocked, and its own music for the morning, midday, evening and night
- A sky: a gradient from the haze at the horizon up to a deeper colour overhead, a sun that sinks behind the hills at dusk, a moon with a face that changes from night to night, a bright Milky Way among some 1,100 slowly glimmering stars, three ranges of far mountains with a sunlit and a shaded side and the summit behind you, and a few clouds that drift in the colours of the hour and are gone in a storm
- Wisps of fog in the hollows, over the creeks, along the lake, at the foot of the couloir and by the hot springs, thickest at dawn, which thin out before you reach them
- Weather: most of a run is clear, and now and then snowfall, fog or a short snowstorm comes over the mountain. Or pick your own on the display page, and how thick the fog is (see [Weather](#weather))
- Snowfall across the whole view, in flakes of three kinds: soft clumps, six-armed stars and small grains, a few on a clear morning and thick flurries toward evening
- Wooded foothills in front of the far mountains, rising out of the haze: two forests of single trees with snowy clearings, green by day, olive at dusk and dark at night, broken peaks of rock and snow above them, and the lights of a few villages after dark
- A light that changes through the day: a peach dawn that turns lilac, a clear blue day under a warm white sun, an amber dusk, and ambient light in three colours (the sky's blue from above, a duller mix of sky and haze from the side, the snow's bounce from below) written straight into Unity's ambient probe
- Low-poly models built in code for the trees, rocks, logs, pickups, rails and chairlifts, and drifts, grass tufts, pebbles and twigs scattered on the snow
- Quiet textures on wood, bark, rock, brick, shingles, concrete and knitted cloth, all made in code
- Snow you can see the grain of: glinting crystals near the board, wind ripples and soft patches further off, and on the groomed runs corduroy crossed by the tracks of everybody who came before
- Snow dust in the air behind the board and round every landing and fall
- Forest bands of three rows of trees down both sides of every groomed run, with glades and saplings, and thickets of 6-12 trees in the thick groves: pines, spruces, firs, silver blue spruces, tall ponderosas with bare orange trunks low on the mountain, and a few bare broadleaf trees
- Ground items: warm grey rock outcrops on skirts of earth and dry grass out on the open mountain, stumps and half-sunk logs on the groomed runs' margins, and split-rail fences along the open runs
- Crags: rocks of twelve shapes, up to 30m high, that stand out of the snow from 600m down: ridges, leaning fins, capped columns, needles, basalt pipes, balanced tors and blue seracs, arches, tunnels and split boulders to ride through, ledges to ride over and slabs that kick you into the air. And eight huge ones: the Great Table, the Bridge, the Narrows, the Prow, the Spire (up to 130m high), the Eye, the Organ and the Toadstool. You ride over, through, under or past them, and a line of coins shows the way (see [Procedural Terrain Generation](#procedural-terrain-generation))
- Canyons and mine shafts on the open mountain, and snow tunnels on the glacier, through the couloir's walls and in the tree line (see [Canyons, Mines & Snow Tunnels](#canyons-mines--snow-tunnels))
- An ice river through a thick dark wood, to ride over or under, with a snowball fight between two teams on top of it (see [The Ice River](#the-ice-river))
- Mini games: ice fishing on the lake, and darts, marshmallow toasting and table shuffleboard in the Alpine Lodge (see [Mini Games](#mini-games))
- Sledges, tubes and toboggans on the slopes, sleigh rides behind reindeer, dogsleds between their own markers, and old tracks pressed into every groomed run (see [Sledges & Sleighs](#sledges--sleighs))
- Twelve kinds of small plants in patches over the open mountain, the banks and the shores: grasses, dogwood, willow, holly, juniper, heather, ferns, cattails and more. They puff and rustle as you ride through; only a tall dwarf pine is solid
- A-frame cabins beside the start, in the glades by the groomed runs, in the clearings of the tree line and on the lake's shore, with lit windows and smoking chimneys
- A tinted ground with more shape to it: earth on steep ground and sharp crests, blue-white hollows, packed snow on the runs and a darker forest floor under the trees, and from about 0.5km spurs, gullies and knolls where there are no rollers
- Small and medium hills all over the open slopes: crest one and the snow behind it drops out of sight for a moment
- A Sasquatch with a real face, hands with fingers and claws, big bare feet and a shaggy painted coat, which opens its mouth to roar
- Avalanche Mode (waves of boulders from behind, and on Normal and Hard a wall of snow that chases you), Storm Mode (blizzard visibility, and a wind to steer against), a Dogsled Race against three other teams (see [Dogsled Race](#dogsled-race)), and Ski Rescue (tow hurt skiers down to the lodge on a sled)
- 39 achievements, and local leaderboards for each difficulty
- Wipeouts: a short sliding tumble down the slope with loose limbs, seen from behind, then an automatic get-up at 35 km/h, with controls back in about 2 seconds and invincibility frames; the rider always gets up on open snow, never on a rock
- Procedural animation: the rider carves, tucks, crouches and pops jumps, absorbs landings, grabs, spins, flips, boardslides, wipes out and gets back up, aims and throws; the arms stay low and quiet in a jump, and a throw is a full overarm swing, on the board and on the snow bike; the Sasquatch runs, roars, swats when repelled, lunges, sits down to its meal when it catches you, and sways about seeing stars when dazed
- Screen shake (the calm camera setting turns it off) and controller rumble, in the browser too (Chrome, Edge, and Safari on a Mac; Firefox and iPhones have none). Switching CONTROLLER RUMBLE on in the settings gives a short buzz to test it
- Error recovery system with automatic reset
- Powerups (Golden Board, Nitro, Repellent) and coin collectibles
- A total run score with its multipliers: no-crash streak, average speed and the 10-coin trick bonus
- Unlockable Sasquatch skins (each with a painted coat, a face and eyes of its own) and board trails (fire, a rainbow or lightning behind the board), picked in Settings from the ones your best distance has unlocked
- A modelled snowboard with bindings and boots under every outfit but the Toy Soldier's
- Eight rider outfits, all available from the start and picked in Settings: Classic, Toy Soldier (in six colours of plastic), Spiky Merc, Snow Bunny, Lost Hiker, Neon Rad, Yule Grump and Scrooge, each with its own voice
- A chase view behind the rider as well as first person (V), remembered between runs; on a phone held upright a run starts in it until you pick a view
- Throwing: snowballs, or plastic pellets for the Toy Soldier, with an aim mode and a crosshair. A tap tosses short and a longer hold throws further. Snowmen, signs, balloons and Christmas trees react and pay trick points once each, and a hit dazes the Sasquatch for a second
- Other riders: fourteen characters who ski, board or sledge near you, overtake you, shout lines in speech bubbles over a babbling voice, cheer your tricks, flee the Sasquatch and get cross when hit, and in every mogul section a business mogul on gold skis to bump into for his skis. The ski patrol rides among them and stands guard above the glacier, the couloir and the cliffs
- People in Hollypine, the Alpine Lodge, the resort and the light show who stroll, sit, chat, warm their hands at the fires, cheer your tricks and jump out of your way
- Groomed runs (open, fenced or lit) and narrow tree runs with trail signs, cliff jumps from 2km, and warning and info signs where they mean something
- The glacier: below the town in every course cycle, first at 10.2km, a field of slippery ice torn by ragged crevasses of five kinds: long slots, winding snakes, forks, ladders of short rungs, and great bowls with a snow bridge over the middle. Fall into one and the run ends (SQUASHED!)
- The light show: a lit drive through tunnels of light, past hedge animals wrapped in bulbs, a big wheel, trains and gingerbread houses, behind Santa's moving sleigh, down to his North Pole, always at night (see [The Light Show](#the-light-show))
- The boulder field: boulders packed too close to ride between, with icy creeks for a way through and ice ramps over the rocks between one creek and the next
- The frozen lake: ice from shore to shore, with fields of thin ice that hold you only while you keep your speed, fishing shacks, ice skaters, a hockey game to ride through and a game of curling to stop for (see [The Frozen Lake](#the-frozen-lake))
- The couloir: steep gullies that zig-zag down between jagged walls of rock, with boulders on the floors and, in Standard runs, groups of falling rocks that knock you down, with always a way past
- The tree line: conifers 18-28m tall in tunnel runs and tight glades, every trunk solid
- The cliffs: four lips of 15-25m one below the other, with marked lanes to land in between trees, cabins and boulders, and on the last one a ski jump in every 512m lane with a lamp board that counts your metres (see [The Cliffs](#the-cliffs))
- The trick park: LOOSE ANTLER, a fenced park with a line of kickers, rail lines, long rails, a half pipe and a snow cat to ride over
- The Alpine Lodge: a building you ride through from the front doors to the slopes on the far side, with a hall of shops, roofs to ride, places to grind and a coffee bar that takes 100 coins
- The mountain resort: tall apartment houses you ride straight through, busy streets, little folding signs to dodge or knock flat, and hot springs that slow you down (see [The Mountain Resort](#the-mountain-resort))
- The moguls: a field of bumps across the whole slope, and a businessman on gold skis to mug for his skis and a small speed boost
- Tracks in the snow: the board's groove, carves with a berm, skids, scratches on the ice, the smear of a sliding body and a sitzmark where a crash stopped you; the other riders' ski and board lines, the Sasquatch's footprints and the animals' prints and hollows. They fade out after a while and are cleared at each run start and at the title
- Wildlife from 0.5km down to the first town, and again in every tree line and mogul field: flocks of birds that burst from the trees, elk herds that watch you and scatter, snow foxes that lie down and blend into the snow, and in Standard runs a bear that runs from you and pays 2,000 points when you ride into it (a throw makes it stumble). Rabbits run ahead of your board for a few seconds and dive into the snow. Moose warn you off, and charge if you come closer. Brown owls on the trees and snow owls on stumps, logs, stones and mounds of snow watch you with their whole head, blink and glide off low over the snow. The game keeps a list of the eight kinds of animal you have seen. Each animal is a low-poly model built and animated in code (elk, foxes, moose and the bear share one four-legged rig), with synthesized calls of its own

**What doesn't work yet:**
- Six custom URP shaders (snow sparkle, snow tracks, fur, coin and powerup glows, aurora) are written, but no object uses them, and builds leave them out
- Platform leaderboard integration (Steam/itch.io — currently local-only)
- Object pooling (terrain uses Instantiate/Destroy — planned optimization)
- The aurora (night has stars, a Milky Way, a moon with phases, a moonlit slope and the headlamp)
- Fog that varies with the terrain (forest, chutes, ridges)
- Dynamic LOD for terrain chunks
- Recorded audio: the WAV files under `Assets/Audio` are silent placeholders and are not used

**Run in Unity, and played by hand in part:** the owner has played the web build in their browser, with a controller too. The controller's rumble works, and the snow tunnels, the ice fishing, the darts (with their harder rules of 1.0.1 too), the marshmallows and the shuffleboard have been played by hand. The marshmallows' new needle, labels and marks have been checked by tests and pictures only. The project opens and compiles in Unity 2023.2.20f1, its Edit Mode (5,654 tests) and Play Mode (982) suites run in the Editor (see [Testing](#testing)), and a scripted Play Mode run from the title screen to the results screen finishes with nothing in the console. Screenshots of that run were taken with software rendering on a machine with no graphics card, so they show what the game draws but not how fast. A second scripted run, staged to show each animal and the tracks by day and at dusk, also finished with nothing in the console, its screenshots taken the same way. A third threw an aimed snowball at a running bear from a rider at 120 km/h some 13-15m behind it, at 13 points from 3.6km to 8.3km down: 10 hit and tripped it; one missed as the bear swerved round a tree, and two passed just over a bear that had dropped out of sight past a brow. The cabins, lodges, log ramps, forest, ground items, ground colour, relief, foothills and new light were checked with Edit Mode and Play Mode tests in Unity, and with screenshots taken in Unity with software rendering at the web build's quality level, at fixed spots from dawn to night. The feel at speed and the 3D sound have not been judged section by section, the frame rate on real graphics hardware has not been measured, and how the forest rides at speed is the first thing to judge. The cabins, lodges and log ramps have had no report from a ride by hand. The owner reports that the web build runs fine on their phone. It now has on-screen touch controls, tried only by a script in a headless browser set up as a phone, upright and sideways: nobody has ridden with them on a real phone, so how they feel under a thumb is untested. The automatic checks of the web build run in a headless browser with software rendering (see [Play in a browser](#play-in-a-browser)). The tracks at night, the animals' calls and how hard the bear is to catch have been checked only by numbers and tests, not by eye, ear or hand. The same goes for the course sections, the rockfall, the business mogul, the side-on rider, spinning in any air, the top speed on steep snow and the new music: they were checked by Edit Mode and Play Mode tests in Unity. The boulder field, the new couloir, the cliffs, the trick park, the Alpine Lodge, the long rails and the Sasquatch's steps too were checked by tests and by numbers, so how they feel at speed, whether the lodge reads clearly at 100 km/h and how fast they draw on a phone are all still to be judged. The same is true of the gear pages, the crags, the new snow, the trails, the snow dust and the smooth edges, and of the difficulties, Ski Rescue, the hop and the throw by how long you hold, the roofs, the alleys, the townspeople, the ski patrol, the rock groups and the clothes: tests, numbers and screenshots have checked them. And it is true of the frozen lake with its thin ice, skaters, hockey and curling, the snow bike, the snow belts, the rabbits, the A-frame cabins, the new rock shapes, the 250m rails, the solid fences, the balance on Normal and Hard, the storm's wind and the new snowfall. And of the canyons, the ice river with its two floors and its snow gauntlet, the mine shafts, and the sleighs and sledders. And of the owls and the moose, the jump gaps and their sparkles, the ski jump, the tunnel through the cliff, the SMOOTH bonus, the new HUD and the rider's new throw. And of the new trick scoring, the gentler Sasquatch on Easy, the first signs, the catch, and flips on a key pressed as the jump goes. And of the busy start, what there is to land on past the gaps, the mine's mountain, the thicker rockfall on Hard, the mountain features and their guide.

### Homages to SkiFree

- Distance-based monster spawn (~5km in)
- Classic obstacles (trees, rocks) with modern flair
- "Get me off this mountain!" achievement unlock
- A Classic Yeti skin for the Sasquatch (unlocked by a 5km run, picked in Settings)

## Play in a browser

The game builds for WebGL 2 and runs in a current Chrome, Edge, Firefox or Safari: on a computer with a keyboard and mouse or a gamepad, or on a phone or tablet with the on-screen [touch controls](#touch-phone-or-tablet).

**Build it.** You need Unity 2023.2.20f1 with WebGL Build Support. In the Editor, **Shredsquatch > Build for Web** writes the game to `Builds/WebGL`. From a terminal (`Unity` is the Editor binary):

```bash
Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod Shredsquatch.Editor.WebBuild.BuildFromCommandLine -buildPath Builds/WebGL
```

Add `-development` for a build that names its functions and logs every exception with its stack trace. It is about twice the size.

**Serve it.** The files are not compressed, so any static web server can host the folder. A browser won't start the game from a file opened straight from the disk.

```bash
python3 -m http.server 8000 --directory Builds/WebGL
```

Then open http://localhost:8000.

`WebBuild` (`Assets/Scripts/Editor/WebBuild.cs`) sets the web player settings on every build, so a build never depends on what the Player Settings window last held:
- Uncompressed files and single-threaded WebAssembly, so the server needs no special headers
- IL2CPP with exceptions on: an error is logged and the game goes on, as in the Editor
- WebGL 2 only, which URP's linear colour needs
- 256 MB of memory to start, growing as needed up to 2 GB

Every two seconds the game leaves a line on the page, `window.shredsquatchState`, saying what it is doing: the mode, how far down, how fast, the picture's size and the memory in use. A page around the game can keep it, so that when a browser closes the tab there is something to go by (`SessionNotes`).

The web build uses the Medium quality level (soft shadows to 50 m, no HDR), where the Editor plays on High, so it looks a little plainer than Editor screenshots. A release build is about 43 MB, or 13 MB with gzip.

**On the web:**
- Progress (bests, coins, unlocks, achievements and settings) is saved in that browser's storage, for the address the game is served from
- A run is written down as you ride, so a page that closes or crashes loses a few seconds at most. The title then offers to [ride on](#save-system) from where you were
- A page around the game can carry the save to the player's account and to their other devices: the game hands it a text and takes one back (`AccountSave`). The play page on claude.ai does that for people who are signed in and may save there. Everybody else keeps their progress in the browser
- Sound starts after your first click or tap. Chrome, Edge and Firefox also start it on a key press; Safari may wait for a click or tap
- Click the game during a run to steer with the mouse. Esc or P pauses. Some browsers keep for themselves the Esc that frees the mouse or leaves fullscreen, so a run also pauses when the mouse comes free or the page leaves fullscreen
- Switching to another tab, window or app pauses a run
- Edges are smoothed and the picture is drawn at more than one pixel for each CSS px, up to two, as far as the screen has them. A phone or tablet that falls under 28 frames a second draws less finely from the next pause or menu on, and stays there until the page closes. SMOOTH EDGES on the display page turns all of it off
- A picture for your board is read by the page itself and kept in the browser's storage. It is sent nowhere
- The title screen has no QUIT button
- On a phone or tablet the touch controls show during a run. They are on from the start where a finger is the browser's main pointer, and on any computer once a finger touches the game; a key, a gamepad, or a mouse click more than a second after the last touch turns them off again. While they are on, the game never captures the mouse pointer, so it needs neither pointer lock nor fullscreen
- The game plays sideways or upright. Upright, the HUD and the menus stack into one column and the view widens so the slope ahead stays in sight. II at the top right pauses
- On a phone the HUD takes its own layout, sideways and upright, with no text under 10 CSS px, and the tree line is drawn lighter, as on the Low quality level
- On a phone the menus take bigger rows, each at least about a fingertip tall, and on touch RESTART and END RUN ask for a second tap within 3 seconds (the row reads TAP AGAIN TO RESTART or TAP AGAIN TO END RUN), so a slip of the finger never throws a run away. With keys, a mouse or a gamepad they ask for a second press too once the run is past 1 km (AGAIN TO RESTART, AGAIN TO END RUN)

The owner reports that the web build runs fine on their phone, and has played it on a computer with a controller. It is also checked by a script, in a headless browser that draws in software at about 11 frames a second. It loads, and the title screen, a run, a jump, the chase view and the pause menu work with nothing in the console. Esc, the browser freeing the mouse, leaving fullscreen, the window losing focus and a tab switch each pause a run, and Esc or P resumes it after a count of 3, 2, 1. In the same browser the first signs' caption and giant footprints, the catch before the results (on a computer and upright), the look over the shoulder, the view and camera motion settings, and RESTART asking twice were looked at in pictures. Its frame rate on real graphics hardware has not been measured. The touch controls were tried the same way, in a headless browser set up as a phone with fake fingers, 844x390 sideways and then turned to 390x844 mid-run: a tap started a run, the stick steered both ways, JUMP charged and jumped, a second finger jumped while the first steered, a drag looked round, II paused and RESUME went on, and upright END RUN asked for a second tap and then ended the run, the results and the title showed in their phone layouts, and the settings changed by tap (two taps on the right of a full volume bar left it full, and one on its left took it down a step). Turned back sideways, the settings showed in their two columns. Nothing appeared in the console. No tap on the game reached the page as a mouse click.

## Features

- **Procedural Infinite World:** Seamless 256 m terrain chunks (load 512 m, unload 768 m) with rollers, halfpipe chutes, cornice drops, park lines, forests, cabins and lodges—zero loading screens. The course has no end: the world is moved back under you every few kilometres, so the far end of a long run is as steady as the start.
- **3D First-Person Physics:** Arcade-style snowboarding with momentum, carve turns, powder drag, and crash recovery.
- **Dynamic Chase System:** The Sasquatch closes in when you slow or crash and finds another gear every 10km. Get 1km clear and it loses you; a faster one comes back a minute or two later, or just a minute later if it gave up. Easy, Normal and Hard set how hard it presses.
- **Trick System:** Spins, grabs, flips and rodeos in any air, with counted rotations, judged landings, multipliers, and a dedicated score/counter. Keep turning all the way through a jump and it is SMOOTH, for a quarter more.
- **Rail Grinding:** Fences, metal barriers, pipes, lift cables, town benches and garden walls, long rails of 80-120m and now and then 250m, plus Fun, Flat and Down park boxes. Ride a long one from end to end for a bonus.
- **Throwing & Targets:** Snowballs (or the Toy Soldier's pellets) knock down snowmen, ring signs, pop balloons and put out Christmas tree lights for trick points, daze the Sasquatch for a second and trip a running bear. Tap to toss short, hold to throw far.
- **Rider Outfits:** Eight looks, from the orange-jacketed classic in chunky knit to a plastic toy soldier in six colours and a Scrooge who holds on to his top hat at speed, seen in first person or from the chase view.
- **Your Own Gear:** Fifteen board tops, fifteen bases, or a picture of your own on either; seven hats, a pom-pom and braids that swing among them; goggles, gloves, and a ponytail, pigtails or long loose hair that streams out behind you; eight jackets and eight pairs of pants for the Classic rider; and any colour you can mix for all of it.
- **Snow Bikes:** Save up 1,000 coins, buy one at the Alpine Lodge, paint it, and ride it instead of the board: steadier on ice, heavier in the air, with four grabs of its own.
- **Other Riders:** Fourteen skiers, snowboarders and sledders who share the slope, shout, cheer your tricks and scatter from the Sasquatch, a business mogul on gold skis in every mogul field, the ski patrol, and people about the town and the lodge.
- **Runs, Cliffs & the Course:** Groomed runs and tree runs with trail signs, cliff jumps from 2km, and from 9km a repeating cycle of a ski town with traffic, glacier ice torn by crevasses, a drive-through light show, a boulder field, an ice river with a tunnel under it, a frozen lake, a rocky couloir with rockfall, a tree line of tunnel runs, a cliff section with a ski jump at its foot, a trick park, the Alpine Lodge to ride through, a mountain resort with hot springs and a mogul field. Every section has five jump gaps a lane to clear.
- **The Ice River:** Ride on the ice or drop through a hole into the great tunnel under it, dodge clear blue ice and falling icicles, grind a fallen log back up, and throw your way through the snow gauntlet.
- **Tunnels, Canyons & Mines:** Snow tunnels whose walls carry you up and back, some of them through the rock into the next gully, canyons to drop into, and mine shafts with two rails and a second chance between them.
- **Mini Games:** Darts, marshmallows and shuffleboard by the lodge's fire, ice fishing and curling on the lake.
- **The Frozen Lake:** Keep your speed over the thin ice, weave through the skaters, ride through the hockey game or put the puck in the net, and stop for three stones of curling against the Keeper of the ice.
- **Ski Town, Lifts & Slalom:** Hollypine's streets, cars, benches, roofs and back alleys; chairlifts and gondolas with cables to grind; and scored courses of ten slalom gates.
- **Tracks in the Snow:** The board cuts a groove, a deeper carve with a berm on hard turns and a wide skid when braking; the other riders leave ski and board lines, the Sasquatch and the animals leave prints, and every mark fades out after a while.
- **Wildlife:** Birds burst from the trees as you pass, elk herds watch you and scatter, snow foxes lie down and vanish into the snow, and in Standard runs a bear runs from you down the slope: ride into it for 2,000 points, and throw to make it stumble. Rabbits run ahead of your board and dive into the snow. A moose warns you, charges once and runs off. Owls watch from the trees and the stumps. See all eight kinds of animal, over as many runs as you like, for Wildlife Spotter.
- **Visual/SFX Polish:** Snowfall, dynamic lighting (dawn-to-night cycle), and a fully synthesized soundtrack and effects. Grain, ripples and corduroy in the snow, dust off the board, and wood, rock and brick you can tell apart.
- **Collectibles & Powerups:** Golden boards (trick multipliers), speed bursts, "Yeti Repellent" (temp slow for beast), and gold skis won from the business mogul.
- **UI/Meters:** Clean HUD—distance/speed, trick combo/counter/score, what the last trick was worth, a grind balance meter, a JUMP! cue on ramps (LET GO! while you hold the jump), powerup timers, a Sasquatch proximity bar (green >600m, yellow 300-600m, red <300m, pulsing red with a red screen-edge tint <150m; on Hard, where it runs closer, >300m, 150-300m, <150m and <80m) with ticks where the danger rises, and a bear meter under it while a bear runs from you.
- **Menus:** Title screen with mode and difficulty, records and top runs; pause, results and settings screens, with a frame rate limit, smooth edges and an FPS counter; a MY GEAR page to put your board together, and a RIDE page for the snow bike.
- **Achievements/Leaderboards:** 39 achievements with local leaderboard tracking. Platform integration (Steam, itch.io) planned.
- **Difficulty & Ski Rescue:** Easy, Normal and Hard keep their own bests, and Ski Rescue has you tow hurt skiers down to the lodge.

## Controls

### Keyboard/Mouse (Default)

| Action | Key/Input |
|--------|-----------|
| Steer Left/Right | A/D or Mouse Tilt |
| Accelerate (Tuck) | Hold W, or hold Space for a jump |
| Brake/Slow | S |
| Jump | Tap Space for a small hop, hold it for a bigger jump; you jump when you let go |
| Deep Carve (on snow) | Hold Q/E |
| Look Around | Mouse Free-Look |
| Spin Left/Right | A/D or Mouse X (in air) |
| Front Flip / Back Flip | W / S (a fresh press in the air) |
| Rodeo | Hold Q or E (in air) |
| Grab Tricks | 1-4 Keys (Nose/Indy/Melon/Stale; on a snow bike Ski Grab/Seat Grab/No Hands/Flyer) |
| Throw | F or Left Click: tap to toss short, hold for a long throw (the Toy Soldier keeps firing while held) |
| Aim | Hold Right Click |
| Crosshair On/Off | C |
| First Person / Chase View | V |
| Look Back (hold) | B |
| Pause/Menu | Esc or P |

### Xbox 360 Controller (Windows)

| Action | Button |
|--------|--------|
| Steer Left/Right | Left Stick |
| Accelerate (Tuck) | Left Stick forward, or hold X, or hold A for a jump |
| Brake/Slow | LT (Left Trigger), or Left Stick back |
| Jump | Tap A for a small hop, hold it for a bigger jump; you jump when you let go |
| Deep Carve (on snow) | Hold LB/RB |
| Look Around | Right Stick |
| Spin Left/Right | Left Stick left/right (in air) |
| Front Flip / Back Flip | Left Stick up/down (a fresh push in the air) |
| Rodeo | Hold LB or RB (in air) |
| Grab Tricks | D-Pad (Up/Down/Left/Right) |
| Throw | RT (Right Trigger): tap to toss short, hold for a long throw (the Toy Soldier keeps firing while held) |
| Aim | Hold Y Button |
| Crosshair On/Off | Right Stick Click |
| First Person / Chase View | Back |
| Look Back (hold) | Left Stick Click |
| Pause/Menu | Start |

**Windows Setup:** Xbox 360 controllers are natively supported on Windows 10/11. Simply plug in via USB or connect wirelessly with an Xbox 360 Wireless Gaming Receiver. The game auto-detects the controller—no additional drivers needed. For wired controllers, Windows will automatically install the driver. For wireless, ensure the receiver is plugged in and the controller is synced (press the sync button on both receiver and controller).

### Generic Gamepad

| Action | Input |
|--------|-------|
| Steer Left/Right | Left Stick L/R |
| Accelerate (Tuck) | Left Stick forward, or hold Face Button West (X/Square), or hold Jump |
| Brake/Slow | Left Trigger, or Left Stick back |
| Jump | Tap Face Button South (A/Cross) for a small hop, hold it for a bigger jump; you jump when you let go |
| Deep Carve (on snow) | Hold a Left/Right Bumper |
| Look Around | Right Stick |
| Spin Left/Right | Left Stick left/right (in air) |
| Front Flip / Back Flip | Left Stick up/down (a fresh push in the air) |
| Rodeo | Hold a Bumper (in air) |
| Grab Tricks | D-Pad |
| Throw | Right Trigger: tap to toss short, hold for a long throw |
| Aim | Hold Face Button North (Y/Triangle) |
| Crosshair On/Off | Right Stick Press |
| First Person / Chase View | Select |
| Look Back (hold) | Left Stick Click |
| Pause/Menu | Start/Options |

**Throw strength:** How far and how long you pull the trigger sets a snowball's throw. A quick tap is the shortest toss; a full pull held for 0.45s is the longest, and goes by itself; half a pull takes twice as long. It goes when you let go. F and a left click count as a full pull. The Toy Soldier's pellets fire while the trigger is past about a third of its travel, at a speed set by the pull.

The title screen lists the throwing keys under the riding keys (F/LMB throw: tap short, hold far; RMB aim; C crosshair; V view). The first run that reaches 0.2km also shows them as a hint, leaving out any line whose keys you have already used, and the first time the Sasquatch is within 110m of you, as far as a held throw reaches, a second hint says how to look back and daze it with a throw (skipped if you already have). The first time a bear runs from you, a third hint follows its announcement while the chase is on: ride into it, and a throw makes it stumble (skipped if you have already tagged one). The first turning trick in a long enough air that is not SMOOTH brings a hint about that: keep turning all the way through a jump (see [Landings](#landings)). Each hint is shown once, ever, to new and old players alike.

### Touch (phone or tablet)

| Action | Touch |
|--------|-------|
| Steer Left/Right | Left thumb: put it down in the lower left and slide it. The stick starts where the thumb lands |
| Accelerate (Tuck) | Push the stick up |
| Brake/Slow | Pull the stick down |
| Jump | Tap JUMP (bottom right) for a small hop, hold it for a bigger jump; you jump when you let go |
| Deep Carve (on snow) | Hold the stick out at its rim, left or right, for about 0.4s. It lasts until you bring the thumb in or lift it |
| Look Around | Drag anywhere away from the controls. The view eases back to straight ahead half a second after you lift your finger |
| Spin Left/Right | Stick left/right (in air) |
| Front Flip / Back Flip | Stick up/down (a fresh push in the air) |
| Rodeo | Not on touch: it needs a bumper or Q/E |
| Grab Tricks | Hold GRAB. Each press takes the next grab in turn: Nose, Indy, Melon, Stale, or the four of a snow bike |
| Throw | Tap THROW to toss short; hold it and lift for a long throw (the Toy Soldier keeps firing while it is held) |
| Aim | Hold THROW and drag; a snowball flies when you let go, as hard as the time you held it |
| Crosshair On/Off | No button: C on a keyboard |
| First Person / Chase View | VIEW (top right) |
| Pause/Menu | II (top right) |

The stick is about the left third of the screen held sideways, and the bottom half upright, left of the buttons. Held sideways, a finger that lands between the stick's third and the middle of the screen looks round instead. The buttons are drawn faintly so the slope shows through, and light up while held; THROW reads AIM while it aims. While the touch controls are on, the title screen, the first runs' hints and the menus' footers name them instead of the keys. In a short free air (a mogul hop or a crest pop) the stick still steers; it spins once the air is a launch or has lasted 0.2s. A speech bubble's edge caption keeps clear of the stick and the buttons (see [NPC Riders](#npc-riders)).

### Curling

Slow down on the snow with the mat, out on [the frozen lake](#the-frozen-lake), to play. The game takes the keys over until you ride on.

| Action | Keyboard/Mouse | Gamepad | Touch |
|--------|----------------|---------|-------|
| Point the stone | A/D or Left/Right | Left Stick or D-Pad, left/right | Drag on the ice |
| Slide the stone | Hold Space, let go with the bar in the green | Hold A / Cross, let go in the green | Hold the big button, let go in the green |
| Sweep (it goes further and straighter) | Hold Space while the stone slides | Hold A / Cross | Hold the big button |
| Change the curl | W/S or Up/Down | X / Square, or LB for left and RB for right | Tap CURLS LEFT or CURLS RIGHT |
| Ride on | Esc or P, or click RIDE ON | B / Circle | Tap RIDE ON |

### Menus

| Action | Keyboard | Gamepad | Touch |
|--------|----------|---------|-------|
| Move the cursor | W/S or Up/Down | D-Pad or Left Stick | - |
| Change a value (mode, difficulty, volume, sensitivity, rider, colour, skin, trail, board, hat style, jacket, pants, ride, view, camera motion, frame rate limit) | A/D or Left/Right (hold to repeat a volume or the sensitivity) | D-Pad or Left Stick | Tap the row's < or >, or a bar's left or right side |
| Select | Enter or Space | A / Cross | Tap it |
| Back, or resume from pause | Esc or P | B / Circle, Start | Tap BACK or RESUME |
| Ride again / menu (results screen) | R / M | A / B | Tap RIDE AGAIN or MENU |

The mouse works everywhere: hover to move the cursor, click to select, and on a row that changes a value click its < or > (or a bar's left or right side). A tap is a click, but on touch RESTART, END RUN and QUIT take a second tap within 3 seconds. Past 1 km into a run, RESTART and END RUN take a second press with keys, mouse and gamepad too.

**Resuming:** When you are moving at 10 km/h or more, the ride goes on after a count of 3, 2, 1, also on CONTINUE and after a coffee. The slope stands still meanwhile, a jump you press and hold in the count charges as the ride goes on, and the pause key leads back to the pause page.

**RIDE:** The button beside QUIT on the title says what you ride, RIDE: BOARD or RIDE: BIKE, and opens a page to change it and to paint the snow bike (see [Snow Bikes](#snow-bikes)). In a browser, where there is no QUIT, it has the row to itself.

**Display settings:** DISPLAY, beside BACK on the settings page, opens a page of seven rows.
- **VIEW:** OWN EYES or BEHIND THE RIDER, the same choice as V on the slope. Until you pick one, a run on a phone held upright starts behind the rider, and any other run in first person
- **CAMERA MOTION:** FULL (the default) or CALM, which keeps the picture steady: no shaking, leaning or widening with speed, and cuts where the view would glide
- **FRAME RATE LIMIT:** 60 (the default), 120 or 240 frames a second. Where the limit fits the screen, frames wait for the screen, so nothing tears. A browser never draws more than the screen shows, whatever the limit
- **SMOOTH EDGES:** on by default. It smooths the edges of everything in the view, and on a screen with small pixels draws the picture more finely too. Turn it off if the game runs slowly
- **FPS COUNTER:** off by default. A small line at the bottom of the screen shows how many frames a second are being drawn, counted over the last half second, over the HUD and the menus alike
- **WEATHER:** NATURAL (the default), CLEAR, SNOWFALL, FOG or SNOWSTORM, for the whole run
- **FOG:** NATURAL (the default), LIGHT, THICK or DENSE: how thick the fog is at least, in every mode. Fog also spares the game the drawing of what it hides, which can help a slow machine (see [Weather](#weather))

**Trick Inputs:** In air, combine spins, flips and grabs for multipliers (a flip, a spin and a grab in one air pay x3).

**Pro Tip:** Tuck + perfect carves = top speed (120 km/h on the bunny slope, about 126 km/h on the main slope, more on steeper snow). Strafe mid-air for style.

## Mechanics

### Snowboarding Physics

- **Gravity-Driven Descent:** Auto-forward on slopes; steeper = faster. Powder slows you (~20% drag).
- **Top Speed and Steepness:** The top speed follows the grade you ride over, smoothed over about a second (`BoardSpeed`): 120 km/h up to the bunny slope's 0.15 grade, about 126 km/h on the main slope's 0.23 and at most about 138 km/h on the steepest snow. Riding across the slope is slower, and an unbraked climb never stalls below 15 km/h. Gold skis add 8% to the top and the cruise; Nitro lifts the top at once and, from its last 1.5s, lets it down 10 km/h a second. The Sasquatch's pace and the bear's path follow the same grade, so a wipeout costs about the same ground on steep snow as on the bunny slope (about 270m of a 500m lead).
- **Stance:** The rider stands side-on. Riding regular the left foot is forward, the chest turned 60° and the hips 80° toward the toe edge, and the boots sit across the board in bindings turned 12°. Land half a turn round and you ride away switch, the mirror image, with no snap back. After a sharp change of heading the body and board keep their place and the first-person view glides round to the new line in about 0.5s.
- **Carving & Momentum:** Lean into turns to build speed (+5 km/h per sustained carve). Over-lean past 45° = edge catch → wipeout, unless a deep carve is holding the edge.
- **Crashes:** Hit obstacles at >50 km/h = a tumbling wipeout. Below 50 km/h = powder spray: a bump costs up to 20 km/h but never stops you (14 km/h is always kept), and the board slides round the trunk on its own (`TreeBump`).

**Speed Curve:**

| State | Speed (km/h) | Notes |
|-------|--------------|-------|
| Cruise | 40-60 | Flat/default |
| Tuck | 80-120 | Hold accelerate; max outrun. The top rises with the grade, to about 138 on the steepest snow |
| Carve Boost | +5 per turn | Sustained lean into slope |
| Powder Drag | -20% | Deep snow penalty |
| Wipeout Recovery | 35 | Slide, get up, ride on |

**Carving Details:**
- Lean angle 0-30°: Normal steering, no bonus
- Lean angle 30-45°: Carve zone, +5 km/h per second held
- Lean angle >45°: Edge catch triggers, wipeout begins (a deep carve holds its edge past this)

**The pull of a carve:** Steer hard one way for about a second and the board wants to keep turning: as you ease off, it carries on up to 20° further round, at up to 25° a second. Steering the other way takes you straight out of it.

**Deep Carve (LB/RB, Q/E):** Presses the edge right into the snow (`CarveRules`).
- It starts at 20 km/h or more and holds a 12m arc for as long as you hold the bumper, leaning up to 56°. The stick can be let go; steering into the arc tightens it. A tap is a small flick
- Let go and the arc runs out within 0.12s, a few degrees further round. Holding the steer against the carve for 0.15s gets you out with the bumper still down. The other bumper switches edges at once
- Braking, a jump, dropping under 16 km/h, ice, a box or a crash end it, and so does being held at the furthest heading for 0.6s
- It costs a little speed and pays no carve boost, cuts a deeper track and throws snow to the outside of the turn
- Bare ice, on the glacier, the creeks or the frozen lake, keeps its own slippery handling: neither the pull nor a deep carve takes hold there

### Jump Mechanics

- **Jump Height:** By how long you hold the button (`JumpRules`). A tap is a small hop, 1.25m off the slope at any speed and on any grade. A longer hold jumps higher, up to 3m at 1.5s, and most of the height comes early in the hold. A ramp has a lift of its own instead, 1-6.5m over a 2m base (see table below), and a cliff's lip adds another 2.5m. The cliff section's lips add nothing: the fall is the air (see [The Cliffs](#the-cliffs)).
- **Holding:** The rider sinks as the jump builds, and a soft tick says it is as big as it gets. No bar is shown. On a ramp a full hold adds 50% to the height. Hold it through a landing and the next jump starts building as the board touches down. Holding jump also tucks.
- **Late Release:** Releasing jump up to 0.12s after leaving the ground still jumps.
- **Any Air Is Trick Air:** Rolling off a deck, a drop or a crest at 45 km/h or more on the mountain's snow (`CrestPop`) gives an air you can spin and grab in, as a jump does; an air under 0.12s does not count. A hop off a crest or an edge never pays the basic jump, a grab in such an air needs 0.5s, and a wipeout in the air pays nothing.
- **Short Free Airs:** In a mogul hop, a crest pop or a roll off an edge, the steer turns you at the carve rate (100° a second, `SpinRules.HopSteerShare`) and the mouse keeps looking round. A launch (a jump or a lip), or any air that has lasted 0.2s (`SpinRules.SteerAirGrace`), gives the full steer and mouse spin. A jump let go during a mogul hop or a crest pop waits up to 0.35s for the board to touch down, then jumps.
- **Airtime Windows:**
  - 0-0.5s: No tricks possible (too short)
  - 0.5-1.5s: Basic tricks (single spin or grab)
  - 1.5-3.0s: Combo tricks (spin + grab)
  - 3.0s+: Full combo potential (multiple spins + grab)
- **Landing:** Every landing is judged by how far the board is off its line and how far the body is off upright; see [Landings](#landings). On Easy a trick is always landed.

**Takeoff Zones:** Park kickers, log ramps, cabin drifts and the town's snow banks do not jump for you. Each has a lime band before its lip, 2-3.5m long: that is where to jump. The band glows a little, so it reads at dusk and at night, and the HUD says JUMP! as you reach it, or LET GO! if you are already holding the jump, turning gold when the moment is perfect. The lime is sprayed on with a can: uneven, ragged at the ends, with specks around it. The orange stripe at the lip stays a clean line.
- Let go of jump within 0.35s of the lip and you pop at the lip with the ramp's full lift, plus what your hold adds
- Let go in the last 0.12s for a **PERFECT POP**: 10% more height and 250 points
- Let go early on the deck and you pop at once, with half the ramp's lift
- Don't jump and you roll off the lip

**Auto-Launch:** Only the mountain's cornice drops and cliffs launch you at the lip without a button press, when you cross it at 6 m/s (about 22 km/h) or more, heading within 45° of straight downhill. Hold jump through the lip to jump higher (up to +50%). On chute walls, press jump on the upper wall for the Half-pipe Lip bonus.

**Ramp Types:**

| Ramp Type | Height Boost | Speed Boost | Where | Notes |
|-----------|--------------|-------------|-------|-------|
| Small Bump | +1m | None | Small park kicker (0-5km) | An ollie off a park box also counts: up to 4.5m high, held all the way |
| Medium Ramp | +2m | +10 km/h | Medium park kicker (2km+) | Packed snow kickers |
| Large Kicker | +4m | +20 km/h | Large park kicker (5km+) | Biggest air of the park kickers. The trick park has kickers of all three sizes |
| Half-pipe Lip | +3m | Maintains speed | Chute walls, press jump | Found in chutes |
| Cabin A-Frame | +3m | +15 km/h | Cabin drifts (about 3.1-8.3km) | A wind-packed drift up a snowed-in cabin's roof; jump at the ridge |
| Cliff Jump | +6.5m | +25 km/h | Cornice drops and cliffs (2km+) | Auto-launches off the knuckle; a cliff's lip adds 2.5m more |
| Log Ramp | +2m | +5 km/h | Log ramp in the park lines (2km+) | A snow kicker with five logs laid up its deck |

**Park Kickers:**
- Snow wedges with flared 30° sides, so the only wall is the back face below the lip
- Small: 4m wide, 16° deck, lip about 1.8m above the snow
- Medium: 5m wide, 20° deck, lip about 3m above the snow
- Large: 6m wide, 24° deck, lip about 4.5m above the snow
- Log ramp: 4.5m wide, 18° deck, lip about 2.4m above the snow. Five logs lie side by side up the deck, 0.9m apart, with a cross log under the lip. The logs are drawn only, so you ride the snow deck beneath them, and they are not a rail. Log ramps make up 15% of the pieces in the park lines from 2km, and launch as a Log Ramp (+2m, +5 km/h)
- An orange stripe marks each lip and a lime band the takeoff zone before it; the landing zone beyond (long enough for a fully charged launch with the gold skis on the main slope's 0.23 grade: 100m past a small kicker, 120m past a medium one, 146m past a large one and 106m past a log ramp, fanning out to cover 30° off-axis takeoffs) is kept clear of trees, rocks, rails and terrain-placed coins. A kicker or log ramp is built only where its landing, plus a margin, stays clear of every cabin's and lodge's solid parts
- Kickers wait for you: jump in the lime band (see Takeoff Zones above)

**Cabin A-Frames:**
- Snowed-in A-frame cabins stand out on the open mountain between the runs, from about 3.1km to 8.3km. That stretch of slope is divided into 288x384m cells centred on the chute lanes, and a cell holds a cabin 75% of the time, provided one of up to four spots it tries (the ridge within 100m of the lane's centre, turned up to 8° off the fall line) keeps the drift clear of the chutes, drops, cliffs, glacier and runs, and a strip 37m wide down the middle of its landing clear of the chutes, drops, cliffs and tree runs. No cabin or its landing comes within 10m of a lodge, and two cabins stand at least 120m apart
- The uphill half of the cabin is buried in a wind-packed drift: 8m wide, a 22° deck 10m long, with flared 30° sides. Its lip is the roof's ridge, about 5m above the snow, marked with an orange stripe and a lime band as on a kicker
- Ride up the drift and jump in the band for a Cabin A-Frame launch (+3m, +15 km/h). Don't jump, or come in too slow or too sideways, and you go over the ridge onto the downhill roof, a 60° slope of snow that you slide off
- The drift and the roof are ridden. The walls and the stone plinth under the downhill half are solid and tagged as rock, so riding into the downhill half crashes you like any rock
- The landing, 115m long (room for a full-charge flight off the roof at the main slope's top speed, about 107m, and 8m more) and fanning out from 14m wide at the lip to about 152m, is kept clear of trees, rocks, rails, props and terrain-placed coins, and so are the drift and the cabin. A groomed run can cross a landing, and the run's lining stops there
- Below the ridge you see the downhill half: a snow roof falling 5.2m to an eave at floor level, two timber half-gables with dark battens and a warm glowing window in each, a steel stovepipe, a woodpile on one side or both, and a stone plinth reaching down to the snow
- The ridge cannot be ground

**Cornice Drops:**
- Snow tables shaped into the slope from 2km: a 72m run-up (100m from 5km), a 10m table, then a sheer step of jagged rock under the lip and a landing on the snow below
- 5m tall (7m from 5km), all of it in the step, full height across 24m and shouldering off over 22m either side
- Each 224x320m cell has a 35% chance of holding one (50% from 5km), unless a chute runs close by
- Auto-launch as a Cliff Jump (+6.5m, +25 km/h) when you cross the lip heading within 45° of straight downhill; hold jump through the lip to go higher
- Orange marker poles stand either side of the lip, and the run-up and landing (out to 156m past the lip, fanning out at 45° to cover angled takeoffs and ending in arcs; 175m for a cliff) are kept clear of trees, rocks, rails and terrain-placed coins

### Rails & Grinds

Grindable surfaces appear throughout the mountain. Approach and jump onto rails to grind for points and speed:

**Rail Types:**

| Rail Type | Length | Points a metre | Where | Most a grind pays |
|-----------|--------|----------------|-------|-------------------|
| Fence Rail | 12m | 40 | Scattered, 2km+ | - |
| Metal Barrier | 16m | 45 | Scattered, 4km+ | - |
| Pipe Rail | 20m | 50 | Scattered, 5km+ | - |
| Lift Cable | The whole line | 30 | Chairlifts and gondolas | 4,000 |
| Bench | 12m rows of three | 60 | Hollypine's sidewalks | 1,000 |
| Ledge | A shop's front, 10-18m | 45 | Hollypine's garden walls | 1,500 |

**Long rails:** One line of 80-120m, straight or bending a little on the way, with a ramp of snow up to its top end. There is about one to every 192m of the slope's width in each 500m of the way down from 0.7km (the town, the tree line and the sections with ground of their own place theirs another way), and its metres pay up to 4,000.

| Long Rail | Where | Points a metre |
|-----------|-------|----------------|
| Fence Line | Split rails down the open mountain and beside the runs, and on the approach to a jump in [the cliffs](#the-cliffs) | 40 |
| Joined garden walls | One side of the street in each of Hollypine's blocks, turn about: the shops' ledges run on as one | 45 |
| Rope Line, Ice Fin | The glacier, between the crevasses | 30, 45 |
| Log Line | Over the boulders of the boulder field | 35 |
| Steel Cable | Beside the middle of a couloir's gully, about one every 700m, between the snow tunnels' hoods | 30 |
| Fallen Trees | Every second lane of the tree line | 30 |
| Long Pipe, Fence Line, Steel Cable, Log Line | The trick park, five to a lane, 91-121m | 50, 40, 30, 35 |
| Hall Handrail | Down the lodge's hall of shops, 104m | 50 |
| Snow Fence | Across the tops of the moguls | 40 |

**250m rails:** About one long rail in four on the open mountain, the glacier and the moguls is a really long one, 235-262m, with a gate over its ramp that says 250 M.

| 250m Rail | Where | Points a metre |
|-----------|-------|----------------|
| Pipeline, Long Cable | The open mountain, half each | 50, 30 |
| Great Ice Fin | The glacier | 45 |
| Long Snow Fence | The moguls | 40 |
| Lake Crossing | A rope on posts across each frozen lake | 30 |

A long grind pays more by the metre: x1.33 after 2s and x2 after 5s. The cap is on those points only, not on the bonuses below. Past 120m the cap grows with the rail, so a 250m one pays up to about 8,300. In a combo its multiplier counts on the first 60m of a grind and on the small bonuses; the metres past that and the whole-rail bonus pay as they are.

**Whole rails:** Ride a long rail from its ramp to its very end in one grind, hops and all, for WHOLE RAIL! and +1,000, or +2,500 on a 250m one. Lift cables do not count.

- The scattered rails are big enough to read from up the slope. Each lies along the slope with a ramp of packed snow up to its near end, so you can ride straight on or jump on
- You ride on top of a rail. Pass under a high one or beside any of them and it does not grab you
- Fences and the sides of rails are solid. Ride into one at more than 40 km/h, measured straight at it, and you wreck (55 on Easy, 35 on Hard). Slower than that you bounce off and are turned to ride along it, for a little speed. Come down on a fence and you clip it and carry on over, 10 km/h slower; a tap of the jump button clears it. A rail that stands higher than about 2.25m can be ridden under
- The lodge has more to grind: the ridge beams of its roofs, stair rails, benches, porches and ledges (see [The Alpine Lodge](#the-alpine-lodge))

**Grind Mechanics:**

| Action | Effect |
|--------|--------|
| Come down on a rail, or ride up its ramp | Start grind (heading within 50° of it) |
| Balance (L/R input) | Keep centered, prevent fall |
| Jump while grinding | Hop: land back on the line and the same grind goes on |
| No input on Easy | Gradual wobble, fall after 2s. On a long rail or a lift cable, a slow lean and a fall after 6-7s |
| A short push the other way every few seconds, on Easy | Holds a long rail to its end |
| Fall off a long rail or a cable | The metres you rode still pay; the bonuses do not |
| Ollie off end | +200 bonus, extra height |

**Balance on Normal and Hard** (`GrindTilt`): A lean feeds itself, so a small push early puts it right and late it takes all you have. Hard leans faster than Normal.
- Your legs tire over the first 8 seconds, a faster rail is harder to hold, and every bend throws you outward
- A crooked landing, or a spin onto the rail, starts you off leaning. A grab wobbles you a quarter more
- A hop that lands back on the rail halves the lean and rests your legs, but it takes 3 seconds of riding between hops to earn all of that: hopping all the way does not help
- Boxes, benches and garden walls lean half as fast, lift cables and roof ridges three quarters
- About to come off, you always get a warning first: for at least 0.6s the whole meter flashes red, three times a second, with a big arrow for the way to push, knocks come faster and faster, your arms go round and the view tips. Push that way in time and you stay on
- A light tick tells you a sharp bend is coming
- Lean too far and you slip off beside the rail and ride on, a little slower. Only on Hard can it be a wipeout: when you were not steering against it, or were going faster than 120 km/h
- In Storm Mode the gusts lean on you too

**Grind Combos:**
- Any completed grind of 9m or more is a link of the combo, by its kind of rail, and is paid at the combo's multiplier. The combo does not run out while you are on a rail
- Rail to rail: jump from one rail to a different one, in one flight or within 1 second, ride it to its end, and it pays x2 (RAIL TO RAIL!). Hopping off and on the same rail, or over to its twin, is no transfer
- Spin onto rail (180/360 entry): +500 bonus
- Grind + grab: +300 bonus (grab while grinding), once per grind
- Perfect dismount (ollie in last 0.5m): +200 bonus

**Park Boxes:**

Park lines carry three box types. They have solid decks you ride on top of, rather than rails you jump onto, spray painted in a colour each, with a clean line along both edges and drips down the ends:

| Box | Length | Points/sec | Spawn Zone | Notes |
|-----|--------|------------|------------|-------|
| Fun Box | 18m | 400 | 0-5km | Ramp up, 12m flat deck, ramp down |
| Flat Box | 16.5m | 450 | 2km+ | Ramp up onto a 14m flat deck |
| Down Box | 18m | 500 | 2km+ | Ramp up onto a 14m deck that drops 0.8m more than the slope |

- **Entry:** Ride straight on from the lead-in ramp; no jump needed. The slide starts once you are on the deck heading within 50° of the box.
- **Heading Lock:** Within 1.3m of the box's centre line your heading follows the box and you are pulled back to the middle, so A/D only adjusts your grind balance. A BALANCE meter appears while you slide: the marker moves the way you push, drifts on its own, and turns red near either end or when you stop correcting. Keep it near the middle, because leaning too far one way (or, on Easy, 2s without input) makes you fall off and lose the slide.
- **Balance:** A/D balances as on rails, but boxes are more forgiving: a lean grows half as fast on Normal and Hard, and on Easy A/D moves you half as far.
- **Clear Bonus:** +300 for riding at least 90% of the deck's length (landing near the end and riding off doesn't count).
- **Ollie Bonus:** +200 for an ollie off the last 20% of the deck. The ollie counts as a Small Bump ramp launch (a full hold goes 4.5m high instead of 3m, and flips are allowed), including a release just after the board leaves the end of the deck.
- **Grab Bonus:** One +300 grab bonus per grind.
- **Exit:** The slide ends 0.1s after you leave the deck, and slides shorter than 1.5m of deck don't count. Losing your balance forfeits the slide's points.
- Box slides and rail grinds show a HUD popup with the points scored: RAIL TO RAIL! for a transfer, and AGAIN when the same kind has been done too often.

### Crash & Recovery

- **Tumble:** 0.9s at 50 km/h to 1.4s at 120 km/h. The body rolls and slides on down the slope, never uphill, with its arms and legs loose; how it goes over depends on what brought you down
- **Slide:** Up to 18 m/s (about 65 km/h) at first. It is steered a little so it ends on open snow, and leaves a hollow where it stops
- **Getting Up:** Automatic, with no button to press: 0.2s lying still, then 0.7s from knees to hands to feet. The controls are back about 1.8-2.3s after the crash
- **Speed After Recovery:** 35 km/h down the slope, whatever you were doing before
- **Invincibility:** 1.5 seconds after getting up (flashing visual)
- **The View:** In first person the camera pulls back behind the body while you are down and glides back into the eyes as you get up
- **Where:** You get up on open snow, 1.5m clear of rocks and solids, downhill or beside where you fell and never uphill: on a gully's floor in the couloir, on a clear line in the tree line, on the floor or the roof you fell on in the lodge (`OpenSnow`, `RiderRelocation`, `IndoorFloor`). Held up on something that is not snow for a second, you are slid off onto the snow at 30 km/h. A rider who gets nowhere for a few seconds without braking, or only goes to and fro in a closed corner, is put on open ground a little further down
- **Falling out of the world:** A rider who has fallen through the snow is set back on top of it (`FallGuard`)

**Crash Triggers:**

| Cause | Result |
|-------|--------|
| Tree/Rock (>50 km/h) | Wipeout |
| Tree/Rock (<50 km/h) | Powder spray, -20 km/h |
| Edge catch (over-lean) | Tumble forward |
| Landing mid-rotation, more than 45° off your line or upright | Wipeout. Closer landings only slow and sway you, and on Easy you are always set down straight (see [Landings](#landings)) |
| Hollypine's traffic | A car, van or snow plow knocks you down. Jump it for a hop bonus, or come down on its roof and bounce off (see [Hollypine](#hollypine)) |
| A chair or cabin while you grind a lift cable | Knocks you off the cable; hop it for points |
| A lift tower, one of a station's four legs, the wall of a shop, the side of a parked car | Solid, so it crashes you like any rock. The roofs of stations, shops and cars can be landed on and ridden |
| Things in Hollypine's back alleys | Riding into the side of one at more than 40 km/h is a wipeout; slower, you slide off it. Their tops can be landed on, and cardboard boxes are ridden straight through |
| A fence beside a run, or the side of a rail | Riding into it at more than 40 km/h, measured straight at it, is a wipeout (55 on Easy, 35 on Hard); slower, you bounce off along it (see [Rails & Grinds](#rails--grinds)) |
| The lodge's walls and the trick park's fences | You slide along them. Only riding into one at more than 40 km/h, measured straight at the wall, is a wipeout |
| Slalom gate | No crash: the pole swings on a spring |
| Cornice drop or cliff | No crash: auto-launches at the lip (Cliff Jump); too slow or too sideways and you drop off the step onto the landing |
| Rock beside a cliff's lip | Solid, so it crashes you like any rock |
| Cabin drift or roof | No crash: jump at the ridge (Cabin A-Frame); too slow or too sideways and you slide down the roof |
| Cabin walls or plinth, a ski lodge's walls or chimney | Solid, so they crash you like any rock. A ski lodge's roof and deck railing are ridden |
| Forest tree of 4m or more, stump, log or outcrop boulder | Solid, so it crashes you like any rock. Saplings and the outcrops' earth and grass are not solid |
| The couloir's rock walls | You slide along them. Only riding into one at more than 40 km/h, measured straight at the wall, is a wipeout |
| A crag | You slide along it, and straight down the slope you slide past it at any speed. Only steering into it at more than 40 km/h, measured straight at the rock, is a wipeout |
| An A-frame cabin, a fishing shack | The same: you slide along the sides, and only riding hard straight at one is a wipeout. An A-frame's roof is ridden |
| Thin ice, ridden too slowly | You go through, get a soaking and are set down on thick ice (see [The Frozen Lake](#the-frozen-lake)) |
| An ice skater or a hockey player | At a closing speed of more than 35 km/h (45 on Easy, 28 on Hard) a wipeout; slower, a bump that costs 12 km/h. You can jump over them |
| A boulder on a gully floor, in the boulder field or in the cliff section, a cliff cabin's walls or the rock of a cliff's face | Solid rock, so it crashes you like any rock. The boulder field's smallest stones are not solid |
| A rock of the couloir's rockfall | A hit knocks you down; hop it for a Boulder Hop (see [The Couloir](#the-couloir)) |
| A tree line trunk | Solid, so every trunk crashes you |
| Snowman, sign or balloons | No crash: they react and pay their points (see [Throwing & Targets](#throwing--targets)) |
| Christmas tree | Its trunk is solid, so it crashes you like any tree |
| Another rider on skis or a board, or the ski patrol | Never a crash: they give way, and have no solid body to hit |
| Somebody in the town or the lodge | Never a crash: they hop aside, or tumble over unhurt and get up again |
| The business mogul | Never a crash: bump into him to mug him (see [The Moguls](#the-moguls)) |
| A moose | It knocks you down when it touches you, charging or not, unless you are 1.8m or more over it or already going down (see [Wildlife](#wildlife)) |
| Any other animal | Never a crash: animals have no solid body. Riding into a running bear tags it (see [Wildlife](#wildlife)) |
| Crevasse | No crash: you fall in and the run ends (see [The Glacier](#the-glacier)) |
| Anything but the snow, met during a trick on Easy | Only a brush that costs up to 20 km/h: in the air, on a rail or box, or within half a second of landing. Riding into a tree on the snow is still a wipeout |

On a snow bike a wall wrecks you from 45 km/h instead of 40, and a bump costs up to 14 km/h instead of 20.

### Collision System

- **Player Hitbox:** Capsule, 0.5m radius around rider center
- **Tree Hitbox:** Cylinder, 0.3-0.8m radius (varies by tree size)
- **Rock Hitbox:** Box/sphere, 0.5-2m (varies by rock size)
- **Grazing:** If overlap <0.1m at <50 km/h, triggers powder spray instead of crash
- **Powerup Collection:** 1.5m radius magnetic pull when in combo

### Day/Night Cycle

The mountain lives through a day as you descend, and the day is one lap of the course long, 15,736m (`DayCycle`). `SkyModel` turns the distance into a sun (or moon) direction, light colour and strength, ambient light from above, from the side and from below, haze and sky colours and a visibility range, blending smoothly from one phase to the next over the half kilometre either side of each boundary:

| Distance | Time of Day | Visibility | Notes |
|----------|-------------|------------|-------|
| 0-3km | Dawn | 150m | Low warm sun square across the run, long shadows; a peach haze that turns lilac by 1km and clear blue by 2km |
| 3-6km | Midday | 200m (max) | Sun 40° up in a warm white light, blue haze, clearest view |
| 6-10km | Dusk | 120m | A lilac haze, then an amber one with a low golden sun ahead of you over blue-violet shade, then red, then gone |
| 10-15.7km | Night | 80m with the headlamp, 40m without | Blue moonlight under a Milky Way. The moon comes up ahead of you soon after 10km. Near 15.2km it sets and the sun comes up ahead. Over the light show the air clears to 220m, headlamp or not |

At 15.7km a new day begins with a DAWN banner ("Day 2. You rode out the night.") and the day runs round again: dawn to 18.7km, midday to 21.7km, and so on. A banner announces each part of the day once per run, waiting up to 8s for the HUD's banner slot so it never covers another announcement. The music and the banners follow the furthest point the run has reached, so a recovery or a teleport back up the slope never switches them back; the sky follows where you are. Every run starts again at dawn.

**What is implemented:**
- The sun moves and changes colour with distance, so shadows swing round and lengthen through the day; it fades out completely at sunset before the moon takes over. It is kept where it actually lights the slope you are on (never low behind the hill), and at a level where sunlit snow stays just inside white and keeps its shape, on grades up to about 0.36 (the two dusk keys' light is 1.35 at 6.25km and 1.62 at 7km); on the steeper couloir and cliff section only its red goes over. Through the morning and the afternoon it is only a little warm, so the snow reads as a warm white. From the start line to 7.5km the sunlit slope gets at least 2.5 times the light of its shade, so a bump turned to the sun stands clear of one turned away
- The ambient light, which is all the light the shade gets, follows the same curve in three colours. From above comes the sky's colour, which keeps the snow's shade a clear sky blue to 7.5km (its blue at least 0.2 over its red) against the warm sun. From the side comes a duller mix of the sky's colour and the haze's, which lights tree sides, trunks and the rider without washing them blue. From below comes the bounce off the snow. `EnvironmentController` writes the three straight into Unity's ambient probe every frame (`AmbientGradient`), so a face turned up gets exactly the sky's colour, one turned sideways the side's and one turned down the bounce, with a smooth curve between them
- The sky follows the same curve. It is a dome around the camera (`SkyDome`, drawn by `SkyBackdrop`): the fog colour in a band just above the slope's horizon, so the slope still fades into it without a seam, rising to a deeper colour overhead, with a glow around the sun or moon. The haze never passes through grey: dawn hands over to the morning, and the afternoon to dusk, through a lilac haze
- The sun and the moon stand where the light comes from, each with a soft halo. The sun sinks behind the hills ahead at dusk and comes up from behind them at dawn. The moon rises, drifts across about 20 degrees up, ahead and to the left, and sets. It is full on the first night and never less than half after that (`SkyMoon`)
- Three ranges of far mountains ring the horizon, each paler than the one in front, with the summit you came from behind you. Their peaks have a lit side and a shaded one, snow above and rock below, mist in the valleys, and glow when the sun is low (`SkyRanges`)
- The backdrop (the dome, the far mountains and the foothills) is pitched to the course's mean grade over the next 400m, so the horizon lies on the slope ahead: level on the bunny slope, about 4.4° on the main slope, about 14° in the couloir and about 16° in the cliff section. The stars, sun and moon are not pitched
- In front of them stand broken crags and two forests, tree by tree, with snowy clearings (`SkyFoothills`). Their foot is the haze colour itself, so they meet the fogged far snow with no edge. They are lit like the land, so they are green by day, olive at dusk and dark at night. A phone or the Low quality level gets about half as many faces
- In Storm Mode the sun, moon, stars, mountains and foothills fade out and the whole sky closes to the fog colour
- Snow falls around you all the time, over the whole width of the view however wide the screen is (`Snowfall`); you ride through it, so it reads as speed. There are three kinds of flake: soft clumps, six-armed stars and small grains. A clear morning has only a few, the evening a thick flurry, the night is quieter, and a storm drives small grains at you. A wide screen gets about 20,000 flakes, a phone or the Low quality level fewer than half as many. Under a roof it thins out

**Night:**
- The headlamp is a spot light on the rider's head. It is the 10km unlock: the first time you reach night you ride it without one (40m of visibility); from then on it switches on by itself as night falls and you can see 80m. The lamp itself lights the snow for about ten metres and picks trees out of the dark at twenty or thirty; the rest of the 80m is the fog lifting, so on a quality tier with additional lights switched off only the visibility changes
- About 1,100 stars and the Milky Way come out as the sun goes down (about 500 on a phone or the Low quality level). The stars glimmer slowly; nothing flashes. A few villages light up in the far hills
- The headlamp's beam has a soft edge (a 6° bright core widening to the full cone), so it lays a pool of light ahead instead of burning the snow at your feet to white. It dips 18° plus the extra fall of the next 10m, so the beam's centre lands 9-10m ahead on any grade
- The aurora is not implemented yet (its shader exists but nothing uses it)

### Fog System

Fog is what limits how far you can see, so you react rather than plan.

- "Visibility" is the distance at which fog hides half of what is there; at twice that distance almost nothing is left. The scene uses exponential-squared fog and only its density and colour are driven (`SkyModel.FogDensity`)
- The fog colour is the sky's haze at the horizon for the time of day. The sky dome shows the same colour just above the slope's horizon and the foothills at their foot, so the fogged far snow meets both without an edge
- Storm Mode caps visibility at 50m whatever the time of day, and so do the weather and the FOG row at their own distances (see [Weather](#weather))
- In fog the camera draws only a little further than you can see
- Not implemented yet: fog that changes with the terrain (forest, chutes, ridges), rolling fog banks, and limited rear visibility

### Weather

The WEATHER row on the display page says what comes over the mountain. None of it pushes you about: wind that has to be steered against belongs to Storm Mode alone. The flakes that always fall go on falling in all of it.

| Weather | You see at most | What it is like |
|---------|-----------------|-----------------|
| NATURAL | 80m to clear | The mountain's own, another each run. The first kilometre is clear and so is most of the way; about every 1,300m there may be a spell of snowfall or fog, or now and then a short snowstorm past 4km |
| CLEAR | As far as the hour lets you | No weather |
| SNOWFALL | 150m | Thick flakes under a half closed sky |
| FOG | 80m | A closed, pale sky, and hills that fade into it |
| SNOWSTORM | 60m | Grey light and driving snow, with no push |

The FOG row lies over whichever weather there is: LIGHT is 110m, THICK 70m and DENSE 45m, and nothing ever takes your sight below 40m. The light show and the ice river keep their clear air in NATURAL weather. The game draws only as far as there is anything to see: at one spot on the open mountain that was 1,272 objects in clear air, 698 in light fog, 252 in thick and 155 in dense. How much faster that is depends on the machine (`WeatherRules`).

### Procedural Terrain Generation

**Infinite Heightmap:** 256x256m chunks: a noise base on the course's grade (`CourseMap`): a 0.15m drop per metre (about 8.5°) on the bunny slope's first 600m, easing up to 0.23 (about 13°) by 1.5km, and each high-country section's own grade (see [The Course](#the-course)). Terrain features are added on top as pure world-space height terms (`TerrainFeatures`), so chunk seams line up exactly. They fade in from 320m, leaving the spawn area untouched:
- **Rollers:** 60m-wavelength whoops across the fall line (±1m, up to ±1.6m from 5km), on about a third of the slope. They grow with the grade (up to 1.53 times) except on and beside drops, cliffs, cabins and lodges, are kept to about a third on the glacier's ice, and fade out of the town and of every section below the ice but the tree line
- **Relief:** From 512m, at full strength by 900m: spurs and gullies down the fall line, up to 5m high or deep and 176m apart, wandering up to 24m either way, with knolls of up to 2m up or down on top. It stands only where the rollers do not, and keeps off the chutes, runs, drops, cliffs, cabins and lodges, coming back in over 30-96m beside each. Above the glacier it fades out over 300m and is gone from 100m above the first ice. A run keeps its snow level, so it lies in a cut or on a shelf with banks of up to about 5m
- **Hills:** Small and medium hills from about a metre to six metres high all over the open ground (`HillLayout`). They are part of the snow, so you ride over them like any other; they never throw you off or stop you. They keep off the start, the chutes, drops, cabins and lodges
- **Chutes:** Meandering halfpipe channels in lanes every 288m (55% of lanes, along about half their length), 32m wide and 4.5-6.5m deep, with walls no steeper than 34°
- **Drops:** Cornice tables from 2km, each ending in a sheer step of rock (see Cornice Drops above)
- **Cliffs:** Bigger drops with higher walls of rock, from 2km, in cells that hold no cornice drop (see Runs, Tree Runs & Cliffs below)
- **Runs:** Groomed runs and tree runs down lines every 288m on the boundaries between the chute lanes, where no chute can reach (see Runs, Tree Runs & Cliffs below)
- **Glacier:** An ice field and crevasses below the town in every course cycle; no drops, cliffs, park lines or runs from 200m above the first ice, and the chutes fill in before it (see The Glacier below)
- **Sections:** The boulder field's creeks, the lake's level ice and its banks, the couloir's walls (stepped faces of rock, with crests some 55-70m over the floor), the four steps of the cliff section, the trick park's landings and half pipe, the lodge's level floors and the moguls (1.2-1.6m from trough to crest) are height terms of their own, so the collider, the tracks and the coins follow them (see The Course below). `TerrainFeatureSettings.Sections` switches the sections off and `RollerGrowth` the rollers' growth
- **Cabins and lodges:** Snowed-in A-frame cabins on the chute lanes from about 3.1km to 8.3km (see Cabin A-Frames above) and log lodges beside the groomed runs (see Ski Lodges below), placed from the seed (`StructureLayout`). Nothing is scattered on a cabin's drift or landing or round a lodge, and the relief keeps off them

**Park Lines:** Kickers, log ramps and boxes laid down the fall line (`ParkFeatureBuilder`), planned per chunk and deterministic for a given seed and chunk coordinate. Every chunk below the spawn row has 1/2/3 line slots (Tutorial/Forest/Extreme), each filled 70% of the time; the first line straight ahead of the spawn (a small kicker, then a fun box, from about 0.2km) always appears where the terrain allows. Lines steer clear of rollers, chutes, drops, a cabin's drift and landing, and the ground within 12m of a lodge. Trees, rocks, rails and terrain-placed coin trails are kept out of chutes, drops and park landing zones (the rider-following coin lines from `PowerupSpawner` can still cross them).

**Variety Over Distance:**
- 0-2km: Tutorial slopes, sparse trees (about 3 per hectare)
- 2-5km: Dense forests (about 10 trees per hectare), jumps
- 5km+: Extreme terrain (about 5 trees and up to 2 rocks per hectare), powder fields
- 9km+: The course's cycle of thirteen sections, from the ski town to the moguls. No scattered trees or rocks stand on the ice, and past it each section places its own trees, rocks, ramps and rails: none are scattered from the light show down to the moguls

Trees stand in groves some 60-90m across, with open glades between them to ride through. These scattered trees are mostly evergreens: 70% evergreens, 20% birches and 10% dead trees to 2km, 75%, 15% and 10% to 5km, and 70%, 8% and 22% beyond, where dead snags in a weathered brown grow commoner toward the tree line. The forest bands and thickets below come in addition to them.

**Forest:** Bands and thickets of trees placed from the seed (`ForestLayout`) and drawn as a few merged meshes per chunk (`ForestArt`):
- **Bands:** Three staggered rows of trees down both sides of every open, fenced and lit run, the trunks 22-37m from the run's centre and the crowns out to about 40m, so a groomed run reads as a lane cut through the forest. Each row has a spot every 5.5-8m, and 80% of the spots hold a tree to 2km, 85% to 5km and 70% beyond, except that 22% of each side's 48m blocks are left as glades, and 22% of the front row are saplings. Before anything is cleared that comes to about 55 trees per 100m of run to 2km, 59 to 5km and 49 beyond
- **Mix:** Pines, spruces, firs and a few bare broadleaf trees: 40%, 22%, 30% and 8% of the band trees to 2km, 42%, 32%, 18% and 8% to 5km, and 34%, 50%, 10% and 6% beyond, the dark spruces growing commoner toward the tree line. Before they are scaled (0.85-1.3 times), spruces stand 10-11.5m tall, pines 7.8-9m, firs 6.7-7.8m and the broadleaf trees 5.4-7m; saplings are young firs under 4m
- **Blue spruces and ponderosas:** Two kinds that stand out, about one band tree in ten each, taken out of those shares: a dense, silver blue spruce, whole to the snow, 8.6-10.2m tall, all the way down the mountain, and a ponderosa of 13-15m with a bare orange trunk and a few round tufts high up, as far down as 5km. They stand in the thickets too, and one single evergreen in eight is the one and one in eight the other
- **Thickets:** Tight clumps of 6-12 trees within 10m of a centre, 45% spruce, 30% pine and 25% fir, with saplings on the rim. They stand in 64m cells where the groves are thick: a quarter of such cells to 2km (60% in the first 600m, so the opening view has trees in it), 45% to 5km and 35% beyond, and never within 22m of a groomed run's centre
- No band or thicket tree stands in the sections from the light show down to the moguls, on a run or its cleared strip, on the ice, on the start lane, on reserved ground (chutes, drops, cliffs, park features, rails, cabins and lodges), on a park line's snow (6m either side of the line, from its first piece through the gaps between pieces to the end of the last one's run-out), on a coin's spot or on a prop's. Trees of 4m or more have a trunk to crash into; saplings have none. The trunks are tagged as rock, so the Sasquatch and avalanche boulders do not knock them down as they do the scattered trees, and birds do not perch in them
- Pines and firs wear yellow greens and spruces a darker green, each tier of boughs closed underneath, with snow only where it shows past the tier above. The art kit's pines among the scattered trees wear the same yellow greens, with snow on the upper half of each tier

**Ground items:** Rock, wood and fences placed from the seed (`GroundItemsLayout`), so the slopes are not all white:
- **Rock outcrops:** Two or three warm grey boulders squashed into the snow, each with a cap of snow, on a skirt of bare earth with clumps of dry grass; the lead boulder is 1.6-2.6m in radius. One may stand in each 64m square of the open mountain: 12% of squares to 2km, 25% to 5km and 45% beyond, more often on a crest, none deep in a grove or in the same square as a thicket, and no more than 8 to a chunk. Each stays inside its square, at least 41m from a groomed run's centre and 12m from a tree run's edge, and none stands in the sections from the light show down to the moguls. The boulders are solid, cast shadows and are drawn out to 400m
- **Couloir boulders:** Bare boulders, with no grass or earth round them, lie on the couloir's gully floors, always clear of each gully's centre line. They are solid
- **Stumps and logs:** On the margins of every groomed run, between its cleared strip and the forest bands (18.5-21m from its centre), there is a spot every 22-40m down each side. 60% of the spots hold one to three stumps 1.6m apart, 25% a half-sunk log lying within 20° of the run's line, and the rest nothing. Stumps and logs are solid
- **Split-rail fences:** Along both edges of every open run, 17.6m from its centre (1.6m outside the edge): a post every 3m, 1.1m tall, carrying split rails at 0.48m and 0.9m, in stretches of 30-90m with gaps of 30-100m. They break where the ground is reserved. They are solid: hit one hard and you wreck, more gently and you bounce off along it (see [Rails & Grinds](#rails--grinds)). A tap of the jump button clears one
- Wood and fences cast no shadows and are drawn out to 240m. Every item keeps off reserved ground (cabins and lodges included), the runs, the ice, the start lane, the park features and the park lines' snow, the rails, the coins and the props

**Crags:** Big rocks of the same grey stone as the cliffs, with snow on their ledges, placed from the seed (`CragLayout`) round everything that was there before them:
- They stand on the open mountain from 600m to 8.76km, few and low at first, more and higher further down; then on the glacier between the crevasses, in the boulder field, on the lake's points and its near bank, in the tree line's clearings, among the moguls, behind the trick park's fences and on the banks beside the Alpine Lodge. None stands in the town, the couloir or the cliff section
- Six shapes (`CragStyle`), a different mix in each place: ridges 35-60m long and 9.5-20m high; leaning fins 13-19m high; hoodoos, columns with a cap or a boulder balanced on top, 8-14m; stone arches 15-18m high; boulders split down the middle, 10-13m; and needles 20-30m tall
- Ride through an arch, whose gap is 13m wide or more, or through a split boulder, 9m or more: a trail of six coins leads through each
- Each comes to a point uphill, so a rider heading straight down is turned aside and slides past. Steer into the flank at more than 40 km/h, measured straight at the rock, and it is a wipeout
- They keep 40m from the middle of a groomed run and 14m from each other, so there is open snow on both sides of every one. Trees, rocks, props, park lines, coins and powerups keep off them, and the Sasquatch, the animals and the other riders go round

**A-frame cabins:** Little cabins that are lived in, with roofs that reach down to the snow (`AFrameLayout`). (The snowed-in ones you jump from are the Cabin A-Frames above.)
- Three stand beside the start, one or two in about half the glades beside the groomed runs, a small one here and there in the tree line, and a row on one of the points of every frozen lake
- Three sizes, from 6m wide and 7m high to 9.2m by 11m, each with a deck, a door in red, teal, mustard, green or plum and a tall window that glows. Some have string lights, a stack of firewood and smoke from the chimney
- The sides are solid: you slide along them, and only riding into one at more than 40 km/h, measured straight at it, is a wipeout. Come down on the roof and you slide off

**Ground colour:** Every chunk's snow is tinted through an 8x4 palette (`GroundTint`), with no extra draw call. Earth and scree start to show where the ground is steeper than 0.30 (about 17°) and lie bare from 0.55 (about 29°), both rising with the course's grade so the steeper slope does not turn brown, which takes in the chute walls, and a little earth shows on sharp crests where the wind strips the snow. Earth shows less in the Tutorial zone and more in the Extreme one, and none on groomed snow or ice. Hollows and troughs are a cool blue-white, and the groomed runs are packed snow of the same cool tone, fading out at their edges. The forest bands stand on a forest floor of darker, cooler snow (never green), and under a thicket that floor shows brown needle litter at its heart. Among the groves' scattered trees the snow is only a little greyer than open snow. The steps of the couloir and the cliffs are snow under faces of bare rock, the trick park is packed snow, and the course's sections get no forest-floor tone. Park pieces and props keep the plain snow material

**The snow's surface:** The ground, the drifts and the caps on the rocks wear a pattern laid on by where they are in the world (`SnowGround.shader`, `SnowTile`): fine grain with crystals that glint in the sun or the headlamp near you, wind ripples and soft patches further off, and on the groomed runs the comb's corduroy, a ridge every 20cm, crossed by old tracks: skis' pairs, carves, sled runners and a few boot prints. It changes only how the light falls and leaves the colour as bright as it was. The pictures are made in code when the game starts. If they cannot be made, the snow is plain and one warning is logged

**The world's surfaces:** Wood, bark, rock, brick, shingles and concrete each have a small, quiet texture made in code (`ArtTextureArt`), never darker than about four fifths of the plain colour, so the low-poly shapes stay what you see. Snow, needles, cars and most signs are plain. Snowmen, balloons and the balls on the marker poles are shaded round

**Seeding:** The scene sets seed 42, so every run is on the same mountain. With the seed at 0 the generator takes one from the date (a new mountain each day), and the Editor's Randomize Seed button picks a random one. The game itself has no seed choice.

### Ski Lifts

**Chairlifts** run beside the groomed runs, 30m from the run's middle (or 60m where something is in the way), from about 0.8km down to the first town. They are anything from 500m to about 2.6km long, and more than half are over 1.2km. **Gondolas** climb above every town, for up to 2km above the first and 1.2km above the later ones, so you ride down beside one into Hollypine.

- Towers stand about 60m apart on a chairlift and 100m on a gondola, with a station at each end. Two-seat chairs and cabins ride round the loop, up one side and down the other
- Masts are solid, and so is each of a station's four legs, but you can ride between them; the cables, chairs and cabins pass overhead. A station's roofs and a cabin's roof hold you up if you come down on one
- By night the stations' lamps are lit and red beacons blink on the towers

**Grinding the cable:**
- Kickers stand under the uphill cable on many lines, up to seven to a line: jump from the band and come down on the cable
- The cable pays 30 points a metre, up to 4,000 a grind, and carries on from one span to the next past every tower
- The chairs come toward you. Hop one and land back on the cable for a **CHAIR HOP** (250) or a **CABIN HOP** (300), and the same grind goes on. Meet one and it knocks you off

### Slalom Courses

About one stretch of groomed run in four carries a slalom course, about one every 1.9km between 1.2km and 7.7km: ten red and blue flag gates 30m apart, between a SLALOM arch and a FINISH arch, whose banners hang 5.75m up, over a full jump.

| Scoring | Points |
|---------|--------|
| Gate passed | 150, plus 25 for each gate already in the streak |
| Clean course (all 10 gates) | 1,500 |
| Time bonus | 100 for every 0.5s under par, up to 1,000 (needs 8 gates or more) |

The points go straight into the trick score. A row on the HUD counts the gates, calls a miss and shows your time, and the course ends with SLALOM CLEAN! or your count. Gates you pass flash and gates you miss go grey. The poles bend out of the way when you brush them.

### The Start

The run starts at the busy top of the mountain, on a snow belt, and the title screen looks at it too (`SummitLayout`).

- On the left stand a trail map, a warming hut with guests on its terrace and the ski patrol's hut; on the right a ski rental, the lift with a line of people waiting for it, and a ski school. Skis lean on racks, flags mark the edges, and groups stand and talk. On light settings there are fewer people
- The SUMMIT LIFT is a working chairlift: it brings people up and takes some down again
- The lift attendant, the ski patrol, the ski teacher, a kid and a granny have tips for you. You hear up to three a run, in the words of the controls you use, and different ones next time (`LiftAdvice`, `AdviceClock`)
- Nothing solid stands within 16m of the middle

### Snow Belts

A snow belt is a moving belt laid flat in the snow, 32m long and 4.4m wide, with an arch over it that says HOP ON!, arrows running down it and its motor in a little cabin at the side. Ride on and it carries you up to 90 km/h in about two seconds.

- It never slows you down or takes the steering away, and it lets go as soon as you brake. If you do not steer, it turns the board straight down the belt. Come on at an angle of more than about 35° (50° on Easy) and it pushes less, and not at all from the side
- One waits at every start. On the mountain there is a row of them across the slope about every 640m from 1km to about 8.2km, mostly just below something that may have stopped you
- In the high country they stand below the town, below the boulders, on the near bank of the frozen lake, before the cliffs, at the way in to the trick park and below the lodge
- With a skier on the sled they bring you up to a little less
- The first one you come near on the mountain shows a hint: "HOP ON! A snow belt gives you a push back up to speed"

### Canyons, Mines & Snow Tunnels

**Canyons:** Between the start and the town, now and then the ground opens. Drop off the lip into a winding slot of layered rock, 560m long and 14 to 18m deep, in one of three palettes. Three bends with narrows, a chamber with a split rock, two logs to hop, rock bridges overhead and falls of ice; then the floor comes back up level with the slope. The first lies between 1.3 and 2.5km down, in or beside the start's lane. The walls are rock: ride hard into one and you wreck. The Sasquatch follows you down the floor.

**Mine shafts:** Timbered tunnels through the foot of a rocky mountain, 80 to 90m of jagged peaks, with two rails side by side, 264m of them, lit by lanterns, with ore carts and crystals in the side pockets.
- Fall off toward the other rail and it catches you: SECOND RAIL!, +250, and the grind goes on. On Easy that works every time, on Normal once and again after three seconds on the rail, on Hard once
- The tunnel is 5.2m wide and its walls do not forgive speed: brush one slowly and you scrape along it, faster and you wreck
- The mountain is solid: miss the way in and you slide along the rock beside it, but hit it hard and you wipe out. The winding tower stands on a ledge over the way in

Red boards marked CANYON and black ones marked MINE show the way from 250 to 400m further up.

**Snow tunnels:** Blue ice and lantern light under the snow: about 500m of it on the glacier and in some lanes of the tree line. In the couloir a tunnel goes through the mountain instead: look for a hood of snow with two lanterns and a NEXT GULLY board at the foot of the wall, ride in, and come out in the gully next door. Ride past it and you stay in your own. The floor curves up into walls that carry you up and drop you back, and nothing in there can wreck you. Coins wind up the walls. On the glacier and in the tree line you can also drop in through a skylight, or ride over the top of the snow.

### Jump Gaps

Jump gaps are marked places to jump from: over a street from roof to roof, a crevasse, a creek, a row of thin ice, a line of moguls (`JumpGapLayout`). Every section of the course has five in each of its lanes, with names of their own such as ROOFTOP GAP, and on the open mountain the drops, cliffs, cabin roofs and canyon lips are gaps too.

- **Finding one:** A few small stars in white and ice blue twinkle slowly over the take-off, seen from about 95m
- **Clearing one:** Leave from the take-off and land past the far edge without a fall. That shows its name with three glass notes and pays once a run: 250 points for a gap under 16m, 400 up to 30m and 600 beyond. Some need no more than speed, others a full jump. The ski jump's is the longest, 90m
- **Falling short:** You may miss the far edge by 2m on Easy, 1m on Normal and half a metre on Hard. A miss costs nothing, but you land where you land: on the lake that can be thin ice
- **Ramps of their own:** Where there was nothing to jump from, a small ramp of snow with a lime band stands: between striped posts in the light show, faced with sawn ice on the lake, wind-packed in the couloir, and on stacked logs in the tree line and above the first cliff. Two thin poles with a pennant mark the far edge
- **Something to land on:** Past each of those small ramps stands a rail or a log to grind, a house, a deck, or a block that runs out into a rail (`JumpGapLanding`). An easy jump at 55 to 60 km/h reaches most of them; the long ones over the lake's thin ice take about 90, or a full charge at 80. Come down on it and ride on along it and the gap pays half as much again, and the note says what it was: ON THE RAIL, ON THE ROOF, ON THE DECK or ON THE BLOCK. Fall short and you ride up its bank of snow, go too fast and you fly right over it, and there is always a way past beside it

### The Mountain Guide

GUIDE, on the title and pause pages, opens twenty mountain words (`GlossaryText`): arete, bergschrund, chimney, col, cornice, couloir, crevasse, dihedral, hoarfrost, massif, moat, moraine, objective hazard, off-width, scree, serac, spur, talus, verglas and wind slab. Each card has a picture taken in the game, how to say the word, what it is, where to meet it, and most a line on staying safe near a real one. Previous and next turn the cards.

Every one of them is on the first lap of the course:

- **Arete, col, massif and spur:** the mountain over a mine shaft, and a **wind slab**, wind-packed snow with a crack across it, on the snow below it
- **Chimney, dihedral, off-width and moat:** cut into the purple and orange walls that stand on the open mountain
- **Bergschrund:** the long flagged crack at the head of every glacier. Jump it or ride round its end. **Crevasses** and **seracs** come after it
- **Moraine:** the low bank of stones across the slope where the ice ends. Ride over it anywhere, and mind the pop at speed
- **Talus:** the boulder field. **Scree:** fans of small stones at the foot of the couloir's walls, to ride over
- **Cornice:** the curl of snow over the left wall of each **couloir**, whose falling rocks are an **objective hazard**
- **Hoarfrost:** feathers of ice on the plants on the frozen lake's shore
- **Verglas:** a sheet of clear ice half way down every rock slab. There is no grip on it, so point the board straight

### Hollypine

From 9km, and at the head of every course cycle, the mountain runs through Hollypine, a ski town dressed for the holidays (`TownLayout`). Its streets run straight down the slope, 96m apart across the whole width, for 1,150m.

- **The look:** Shops painted in six colours and dressed in six styles, with snowy roofs and icicles, lit windows, bays, shutters, shop signs, awnings and wreaths; a garland with red, green and gold bulbs along the eaves; lamps along the sidewalks; a candy-striped HOLLYPINE arch over each street; snowmen, a bandstand and a tall lit tree on the plaza halfway down. The windows and bulbs are soft by day and bright at night. People are out and about (see [Townspeople](#townspeople))
- **Traffic lights:** Every crossing has four, one for each way in. While your light is green or yellow nothing crosses in front of you; on red, watch for cars from both sides. Cars wait at their red lights, queue and pull away again, and the ones on the cross streets can be hopped and bounced on like any other
- **Ramps:** Cars and vans parked at the kerb have snow banked against them. Each bank is a kicker with a lime band: jump over the car, or land on its roof and bounce off
- **Bouncy roofs:** Come down on a car, a van or a plow, parked or moving, and it throws you back up, higher after a harder fall (up to about 0.75m). You slide on across it, and a trick off the bounce counts (`BounceRules`). Riding into its side is still a crash
- **Shop roofs:** At the top of each block of shops, except at the plaza, a snow ramp with red edges leads from the cross street up to the roofs on one side of the street. It is 14.6m long and 7m wide. The roofs run on from shop to shop, their eaves 6.5m over the shop floors, and past the block's end you drop to the street in line with the next ramp. Below the plaza the ramps change sides
- **Benches:** Rows of three along the sidewalks, 12m to grind
- **Garden walls:** Every shop has a terrace a metre above the sidewalk, with tables and umbrellas for eating and drinking outside. The retaining wall in front of it is a ledge to grind. In each block, on one side of the street and then the other, the first shops' walls join into one ledge 80-118m long
- **Traffic:** Cars, vans and snow plows drive both lanes in every mode, with headlights and horns. One that hits you knocks you down
  - **CAR HOP** (750) or **PLOW HOP** (1,500) for jumping clean over one, or for landing on its roof and riding off
  - **CLOSE CALL** (250) for passing within 1.5m of a moving one
- **Back alleys:** The lanes behind the shops are lived in (`TownAlley`), each block with a mix of its own: dumpsters, barrels with a fire in them, crates, pallets, stacks of tyres, bins, cardboard boxes, an old sofa by some of the fires, now and then a snow plow parked for the night, strings of lights overhead, and doors, lit windows and painted shapes on the backs of the shops. A 13m lane down the middle is always open
  - Landing on a dumpster's lid, tyres, a sofa, a plow or a barrel throws you back up. Crates, pallets and bins can be ridden over, and cardboard is ridden straight through
  - Some dumpsters have a snow kicker behind them, and there are ramps of planks. Both carry the orange stripe and the lime band, and launch as a parked car's snow bank does (+1.5m, +5 km/h)
- **Coins** run down the back alleys and over some of the benches

### Townspeople

People live in Hollypine, the Alpine Lodge and the resort, and come to see the light show (`PeopleDirector`). They stroll the sidewalks, sit on the benches and the terraces, chat, queue, warm their hands at the alley fires, soak in the hot tub, and cross the street when no car is coming.

- They wave as you pass, cheer a trick and laugh when a snowball hits them
- Ride at one and they hop out of the way. If there is no time, they tumble over unhurt and get up with something to say
- They pay no points, cost none and are never a crash
- Up to 16 are about at once, or 8 on a phone, a tablet or the Low quality level

### Sasquatch Chase

- **First signs:** Before it comes it can be heard twice, far up the slope at 1km and nearer at 3km, and each time a line of giant footprints runs down the snow in front of you. If you have never met it, the HUD has a word to say about each.
- **Spawn:** 600m behind you at the 5km mark, with a roar and glowing eyes in the distance. The numbers here are Normal's; Easy and Hard change them (see [Difficulty](#difficulty)).
- **Pace** (`ChaseRules`): 92 km/h at 5km, and about 1 km/h faster for every kilometre to 10km. From there it finds another gear every 10km. Its pace follows the grade as yours does.
- **Rubber-Banding:**

| Your lead | Its pace |
|-----------|----------|
| 150m or less | -10% |
| 300m | Base |
| 650-750m | +30% |
| 1,000m | Base again, so a good run can break away |

- **Every 10km:** YOU'VE WORKED UP A SWEAT pays 2,000 points at each 10km of the run, whether or not a Sasquatch is about. Each step makes the Sasquatch 7% faster while you are down and lets it run faster at its fastest (from 158 km/h up to 209 km/h), so a fall costs more and more ground to about 60-70km. While you stay on your feet the difference is small: you notice it at 10km and 20km, and after that each step adds about half a percent, so a clean run can still hold it off a long way down.
- **Escape:** Get more than 1,000m clear and it loses you: ESCAPED! pays 3,000 points, and 1,500 more for each one you have already shaken off in the run.
- **Outlast it:** Keep ahead for 10 minutes and, as long as it is not in the red zone (within 300m), it gives up: IT GAVE UP! pays 2,000, and 1,000 more for each one before.
- **It comes back:** One to two minutes after you shook it off, or one minute after it gave up, a new one drops in 450-600m behind you, 5% faster than the last. It never arrives while you are down.
- **On the frozen lake** it runs a tenth slower for as long as its feet are on the ice.
- **Cliffs, gullies and walls:** It throws itself off a cliff's lip, leaps up a step it cannot run up, and follows the bends of your gully in the couloir.
- **The lodge:** It does not come indoors. It waits outside while you ride through, no escape is paid for the gap, and a second after you ride out it is 450-600m behind you again (see [The Alpine Lodge](#the-alpine-lodge)).
- **Never stuck:** One that is stopped by the terrain or falls behind the loaded snow is put back on its feet behind you, so the chase never quietly ends.
- **Catches you?** Game Over screen with slow-mo squash.
- **Visuals:** 3m tall and furry, bounding over the powder. Its body is built in code (`SasquatchBodyArt`): smooth limbs under locks of shaggy fur, a scowling brow over glowing eyes, a muzzle with tusks and a jaw that opens, ears, a beard and a mane, and hands and bare feet with five clawed fingers and toes each. The chosen skin paints the coat (`SasquatchCoat`), dark down the back and lighter on the chest, and has a face and eyes of its own. When it catches you it sits down and eats, with some cracking and crunching, for about three seconds.
- **Dazed:** Hit it with a snowball or a pellet while it is chasing you and it is knocked off its stride and stops for a second, swaying on sagging knees with its head lolling, its arms hanging limp and three gold stars circling over its head. Each daze pays +500 trick points (DAZED!). It cannot catch you while dazed, and for 3 seconds after it comes round hits do nothing.
- **The ski patrol helps:** Once a chase, a patroller within 40m of the Sasquatch makes it stop and stare for 1.5s. Not on Hard.

### Rider Outfits

Pick the rider on the RIDER row in Settings (A/D, Enter or a click). All eight outfits are available from the start; the choice is saved with the other settings and takes effect at once, from the pause menu too. The line under the rows describes the outfit, and beside the rows the chosen rider turns on a small stage, starting from a three-quarter front view, carving from side to side and throwing every 7 seconds (the Toy Soldier fires a burst), over its name and what it throws. The stage has its own lights, so the rider looks the same there at any hour of the run and at any graphics quality.

| Outfit | Look | Throws |
|--------|------|--------|
| Classic | An orange jacket in chunky knit with ribbed navy collar, hem and cuffs, dark navy trousers (both yours to change, see [My Gear](#my-gear)), a bobble hat, blue-lens goggles, a nose, a smile and a neck gaiter, black knitted gloves, dark brown boots | Snowballs |
| Toy Soldier | Moulded plastic in one colour from helmet to base, a darker shade in the recesses: a round helmet with a chin strap, a belt with four ammo pouches, braces, a canteen on the right hip, laced boots and a rifle slung across the back. The board is hidden under a moulded base | Plastic pellets in its colour |
| Spiky Merc | Tall spiky blond hair, a dark sleeveless top, baggy trousers flaring over brown boots, one big plate on the left shoulder, bracers, and a huge cleaver of a blade strapped flat on the back with its hilt over the right shoulder | Snowballs |
| Snow Bunny | A pink fluffy one-piece with a hood and long upright ears (white fluff inside), a round tail, a fluffy collar, white mitts and white boots | Snowballs |
| Lost Hiker | A white knitted jumper with red stripes and a roll neck, a red-and-white bobble hat, round dark glasses, blue jeans, knitted gloves, brown boots and a rucksack with a walking stick strapped behind it | Snowballs |
| Neon Rad | A one-piece in blocks of magenta, cyan and yellow that glow a little after dark, a bum bag, leg warmers, white boots, big hair with a mullet, a glowing yellow headband and mirrored wraparound shades | Snowballs |
| Yule Grump | Mossy shaggy fur, stubs of horns, tufted ears, an underbite and a crooked smirk, in a red coat with cream fluff, a black belt and a red hat that falls back with a pom | Snowballs |
| Scrooge | A black top hat, round spectacles, grey side-whiskers, a tailcoat over a waistcoat with a watch chain, striped trousers, fingerless gloves, a black cape lined in red and a cane with a gold knob | Snowballs |

- **The body:** Every outfit is worn on the same smooth, rounded body (`RiderBodyArt`: 6,032 triangles in 14 parts), standing side-on to the board (see [Snowboarding Physics](#snowboarding-physics)). Every outfit is matte except lenses, helmets, metal and the board; the toy soldier's plastic has a little sheen. The knit, the fleece and the weave of the cloth show close up.
- **Scrooge's hat, cape and cane:** From 75 km/h he holds on to his hat with his left hand, on the board and on the snow bike, and lets go once he is under 65 or needs the hand for a grab. The cape flies out behind him, and is folded away under the gold skis. The cane goes on his back whenever the right hand is wanted.
- **Board, bindings, boots and hat:** These are yours, not the outfit's, and so are the goggles, the gloves and the hair of three of them and the Classic outfit's jacket and pants. They are picked on their own page (see [My Gear](#my-gear)). Until you pick a colour the boots come in the outfit's own.
- **Gold skis:** While a run holds the business mogul's gold skis, the rider wears them crossed on the back over any outfit; in first person only their shadow shows (see [The Moguls](#the-moguls)).
- **Toy colours:** The Toy Soldier comes in six colours of plastic, picked on the COLOUR row: Green, Tan, Blue, Grey, Red and Black, with a chip of the plastic beside the name. The colour changes at once, and the pellets, the crosshair and the soldier's voice go with it. For any other outfit the row is dimmed and reads TOY SOLDIER ONLY.
- **Aiming:** The Toy Soldier brings the rifle round from its back into both hands, and the pellets leave the muzzle with a short recoil. The other outfits draw the right arm back behind the ear while the left hand points, whip it over and follow through to the far hip, the ball leaving the hand in front of the right shoulder. The snow bike's rider throws the same way, and the right hand closes round what it holds: a snowball, a cane or the toy rifle.
- **First person and chase view:** In first person you see the arms, legs, boots and board; the head, the body and everything worn on them only cast shadows, so they never block the view. The chase view shows the whole rider, and hides the head and body the same way whenever something pulls the camera in to the rider's head.
- Each outfit has its own voice (see [Voices & Sound](#voices--sound)).

### My Gear

MY GEAR, beside SETTINGS on the title and pause pages, is where you put your board together. Everything on it is free from the start, shows at once and is saved. The rider turns beside the rows as in Settings, and the view goes to the board, the feet, the head, the hands or the clothes as the cursor does.

| Row | What it does |
|-----|--------------|
| BOARD TOP | SUNRISE (the first one you ride), PINES, BIGFOOT, TOPO, RETRO, SPLATTER, AURORA, WOODGRAIN, HEARTS, KOI, DRAGON, TROPIC, YETI, STAINED or COMET |
| BOARD BASE | RACING (the first one you ride), FLAMES, DOTS, WAVES, PAWS, PLAID, NIGHT, MELT, BOLT, SWIRL, SUNBURST, SCALES, TIGER, SHARK or DONUTS |
| TOP PICTURE, BASE PICTURE | Put a picture of your own on either face. Once there is one, MY PICTURE stands after the last design on the row above |
| HAT | Opens the hats: OUTFIT'S OWN, BOBBLE, EAR FLAPS, BEANIE, SLOUCH, STRIPED, TRAPPER or HELMET, ten pairs of colours that go together, and a colour of your own for the hat and for its trim |
| HAIR & SKIN | Beside HAT. Opens the hair: OUTFIT'S OWN, PONYTAIL, PIGTAILS or LONG, and its colour. SKIN TONE steps through eight tones for your rider |
| GOGGLES | Opens the goggles: OUTFIT'S OWN, NONE, CLASSIC, WIDE, RETRO, VISOR or SHADES, with a colour for the frame and one for the lens |
| GLOVES | Beside GOGGLES. Opens the gloves: OUTFIT'S OWN, MITTENS, GLOVES, GAUNTLETS, FINGERLESS or PIPE MITTS, with a colour and a trim |
| CLOTHES | Opens the jackets (CLASSIC, PUFFER, ANORAK, BLOCKS, FLANNEL, HOODIE, VARSITY or ZIGZAG) and the pants (CLASSIC, BAGGY, CARGO, BIBS, STRIPES, PATCHES, CAMO or PLAID), each with a colour and a trim of your own |
| BOOTS | Beside CLOTHES. Opens BOOTS, BINDINGS and STRAPS, each with a colour wheel |
| RESET | Puts everything back as it came. It asks twice, and your pictures are kept |

- **The board:** 1.5m long and 30cm wide at its widest, drawn in to 25.6cm at the waist, with nose and tail bent up 6cm and a steel edge between the two faces. The boots stand in bindings with high backs, and a padded strap over the ankle and one over the toes, each on its ladder and ratchet. You see it all in first person too. The other boarders on the mountain ride boards of the same shape.
- **The hats:** Five are knit, the TRAPPER is fur and the HELMET is a shell. The pom-pom on the BOBBLE, the STRIPED and the EAR FLAPS leans out of a carve, squashes on a landing and springs up again; the braids of the EAR FLAPS hang down and stream back with speed. Classic, Lost Hiker and Neon Rad take any hat. The Spiky Merc's hair, the Snow Bunny's hood and the Toy Soldier's helmet are part of the outfit and stay on; your hat waits for the next outfit.
- **Goggles, gloves and hair:** The three outfits that take a hat take these as well; the others keep their own, and the page says so. The ponytail comes out from under the hat, the pigtails stand out to the sides, and the long hair flows free. All three hang, stream back with speed, lift in the air and bounce on a landing, over whatever is on your back. You see your gloves in first person.
- **Skin tone:** Classic, Lost Hiker and Neon Rad wear the one you pick, on the face, the ears and the fingertips in FINGERLESS gloves. The other outfits keep their own, and the page says so.
- **The clothes:** Only the Classic outfit wears them. The others keep their own, and the page says so. The CLASSIC pants are all one colour, so their TRIM does nothing.
- **The Toy Soldier** is moulded in one piece from helmet to base, so he wears none of it.
- **The colour wheel:** Drag a finger or the mouse on it, or use the HUE, STRENGTH and BRIGHTNESS bars with any control. ORIGINAL goes back to the colour the piece came with.
- **Your own picture:** A JPG or a PNG of up to 25 MB, or a WebP in a browser. Drag it, pinch it or use the bars to place it under the board's outline, turn it a quarter, flip it, then USE IT. In a browser CHOOSE A PICTURE opens your files for a tap, a click or ENTER, but not for a gamepad, which browsers do not allow. In a desktop build, put your pictures in the game's `Boards` folder (OPEN FOLDER shows it) and step through them. The picture stays on your device, and the notes a camera leaves in the file, such as where it was taken, are not kept. Where the browser keeps nothing, as in a private window, it lasts until you leave the game.

### Snow Bikes

A snow bike is a little bike with skis for wheels, and two short skis on your boots to steady it. Once it is yours you can ride it instead of the board, in every mode and on every difficulty.

- **Saving up:** It costs 1,000 coins. Every coin you still hold when a run ends is saved, and the title shows the pile as "Coins saved". The shop takes the price from there first, and from the coins you hold only for what is missing
- **The shop:** In the last court of [the Alpine Lodge](#the-alpine-lodge), about 22.6km down the first time. Ride over its mat and the run holds still: BUY IT or NOT NOW, then RIDE IT NOW or KEEP THE BOARD. With too few coins it tells you how many you have saved, and you ride on. Once the bike is yours, stop on the mat to swap rides
- **Picking it:** RIDE on the title (see [Menus](#menus)). The page also has FRAME COLOUR, SKI COLOUR and SEAT COLOUR, each with the colour wheel. Until you own it the bike shows as LOCKED

| | Snowboard | Snow bike |
|---|-----------|-----------|
| Turning on the snow | 100° a second | 88°, and it leans in a moment later |
| Grip on ice | 20% of the snow's | About 32% |
| Biggest jump off the flat | 3m | 2.6m (a tap hops as high) |
| Spins, flips | 270° and 300° a second | 210° and 260° |
| Clean and sketchy landings | Within 25° and 45° | Within 32° and 55° |
| A bump into a tree | Costs up to 20 km/h | Costs up to 14 km/h |
| Straight into a wall or a crag | A wipeout from 40 km/h | From 45 km/h |
| On a rail | | Leans a little more slowly, and is slower to put right |
| Away from a stand on the flat | Not by itself | 0-30 km/h in about 1.9s, 0-50 in about 4.7s, never while braking |
| Top speed | The same | The same |

There is no riding switch on a bike: it lands facing forward. Its grabs are the Ski Grab, the Seat Grab, No Hands and the Flyer (see [Trick System](#trick-system)). It rings its bell as you set off, leaves tracks of its own, and in a wipeout it tumbles down the slope beside you. In first person you look over the handlebars.

### Sledges & Sleighs

A kid on a wooden sled, someone going round in an inflatable tube, and a parent and child on a toboggan ride the slopes with the skiers. Sleds leave the lines of two runners, tubes and toboggans a trough.

Sleigh rides go down some of the groomed runs: two reindeer, a driver and passengers under a blanket, with bells you hear before you see them. Pass one close by for 250 points, or jump right over it for 750, once a ride.

Some of the rides are dogsleds: a musher on the runners behind a team of six huskies in harness, quicker than the sleighs, down a way marked with pairs of small orange and blue wands. They pay the same as the sleighs. The wands are never in your way: you ride straight through them.

### Throwing & Targets

Throw with F, a left click, the right trigger or THROW on a touch screen. You can throw whenever you are riding a run, but not in a wipeout or while getting back up, nor down a crevasse, and the click that starts or resumes a run never throws.

- **Snowballs:** One per press, no more than one every 0.45s. A tap tosses one short at 17 m/s, and the longer you hold the harder it goes, up to 38 m/s on a soft arc that reaches about 120m (`ThrowCharge`). It goes when you let go; at 0.45s it is as hard as it gets and, except on a touch screen, goes by itself.
- **Pellets (Toy Soldier):** 65 m/s and almost flat, one every 0.16s for as long as the button is held.
- **Quick throws:** A throw without aiming (F, a left click, the trigger, or THROW) goes along the way you travel across the snow, not to the middle of the screen, and how far depends on its strength and your speed: from 8m ahead for a tap to 48m for a full throw at rest, and from about 21m to 65m at 60 km/h. Pellets come down 52m ahead at rest and up to 76m at speed, flat about a metre over the snow. A quick throw is lifted just over a lip, a brow or a mogul crest, and held low into walls. Turn the look 60° or more away from straight ahead (to look back at the Sasquatch, say) and it goes the way you look.
- **The cone:** A small cone along a quick throw's line steers it onto a target: 10° and 1.5-8m either side, however hard the throw. A full throw is steered onto things 2-70m out, and onto the Sasquatch out to 120m; a tap reaches 6m past where it would come down. A throw too light for what is in the cone goes towards it and falls short. It takes the Sasquatch first, then whatever is nearest the line (a rider, an animal, a prop), and anything just hit last, and only what the throw can reach and you can see. A throw it steers is steady and leads its target.
- **Where an aimed throw goes:** It lands where the middle of the screen points: on the first thing along the view within 160m, or at the point 160m out. A snowball takes the lowest arc that lands there. At empty sky, or at something out of reach, it flies straight along the aim line (a full throw at 20° lands about 160m out). A lighter throw flies slower and drops sooner. When a throw is aimed or steered onto the Sasquatch, another rider or a running animal, it leads it: it goes where that will be when the throw gets there, going by where its middle goes, so a throw at its back leads it as well as one at its middle. The lead rises and falls with the snow under it. The Sasquatch, a rider, an elk or a fox keeps its pace across the ground, while the bear goes over the snow as your board does: the steeper the snow under it, the more slowly it crosses the ground, and when it angles across the slope, the further its way swings across it. The lead goes the same way, so over rollers, where the slope runs out and down a drop's landing the throw still meets it. Where the slope steepens away from you, a brow can stand between you and the spot it will reach: the throw is then raised only as far as it takes to clear the brow (a pellet, being smaller, goes closer over it than a snowball), so it meets it if it has not dropped too far past the brow and otherwise passes just over it, rather than going into the snow in front of you. Where no throw would get over the snow in between, it is thrown at where it will be all the same. Every throw keeps 40% of your own motion (without the board's press into the slope), so one thrown back up the slope still flies. In first person the ball starts in view, at least 0.6m ahead of your eyes, and it leaves after the rider and the view are placed for the frame, so it goes by that frame's spin and look.
- **Aiming:** Hold right click or the Y button. The view narrows to 58°, the look slows to 0.6x for a steady hand, and the throw steadies: a snowball wobbles by 1.1° on a quick throw the cone did not steer, and not at all aimed or steered; pellets spread 1.6° on such a quick throw and 0.2° aimed or steered.
- **Crosshair:** C or a right stick click shows or hides it, and holding aim always shows it. It marks where an aimed throw goes; a quick throw goes along your travel and does not follow it. It is a ring and a dot in the colour of what you throw (white for snowballs, the soldier's plastic for pellets, lightened when it is too dark to see at night). The ring tightens while you aim, and an arc fills round it as the next throw gets ready. A hit flashes four ticks round the centre for 0.2s, crosshair or not: gold when the target paid points, ice blue for a dazed Sasquatch, white for a hit that paid nothing (another rider, an animal, or a target that has already paid).
- **Chase view:** V or the Back button swaps between the rider's eyes and a camera behind them, 4.5m back and 1.8m up, looking down your line. It follows the way you are going rather than the way you face, so spins and flips do not whirl it round, and trees, rocks, ramps and the slope pull it in. It tilts with the slope of the line you ride and keeps that tilt when you stop; in the air it holds a downhill slope, and an uphill one (off a kicker or a wall) levels out. Looking around swings it round the rider, and it drifts back behind after 1.2s (in first person the look drifts back to straight ahead after 1.5s, and on touch after 0.5s, never while aiming). The view widens with speed up to 180 km/h and stops there, at 82.5°. Aiming moves it over the right shoulder. The view swaps during a run, with a 0.3s glide, or on the display page, and the choice is kept for the next run. Until you pick one, a run on a phone held upright starts in this view.
- **Looking back:** Hold B or click the left stick to look back up the slope, in either view; let go and you look ahead again. It takes 0.18s. A quick throw while you look back goes behind you. In the chase view the camera then stands below you and a little to one side. It does nothing in low rooms, while you fall into a crevasse, or while the crash camera is up.
- **Calm camera:** With CAMERA MOTION on CALM the view does not shake, tilt, roll, kick on a throw or widen with speed, view changes are cuts, and the red round the screen in a close chase is faint and steady.

**Targets:** Each one pays once (the Sasquatch pays for every daze), and only during a run. Its points go straight into the trick score: the combo, Golden Board and coin multipliers do not apply to them, and they do not count as tricks landed. The points pop up over the target in the target's colour (carrot orange for snowmen, yellow for warning signs, sky blue for trail signs and boards, pink for balloons, green for Christmas trees, ice blue for the Sasquatch, honey for a bear, violet for the business mogul) with the word in white, rise 1.2m over 1.2s and fade out over the last 0.4s. A second hit of the same kind within 3m and 0.6s adds to the first popup instead (POP! x3). The results screen counts them on its Targets hit line.

| Target | How to hit it | Points | Popup |
|--------|---------------|--------|-------|
| Balloon | Throw at it or ride through it: it pops in a burst of confetti in its own colour | 100 | POP! |
| Warning sign | Throw at it or ride into it: it clangs, wobbles on its post like a spring and leans back a little further with every hit (after it has paid it still wobbles) | 150 | CLANG! |
| Trail sign or info board | The same, with a wooden knock | 200 | BONK! |
| Snowman | Throw at it or ride into it: it topples away from the hit, its head and hat fly off and the head rolls. It stays down | 250 | TIMBER! |
| Christmas tree | Throw at it: its lights fizz, spark and go out. Its trunk is solid, so riding into it is a crash | 300 | LIGHTS OUT! |
| Sasquatch | Throw at it while it chases you: it is dazed for a second, then shrugs hits off for 3 seconds | 500 | DAZED! |
| Bear | Ride into it while it runs from you, in Standard runs. A throw only trips it (see [Wildlife](#wildlife)) | 2,000 | TAGGED! |
| Business mogul | Bump into him in a mogul section. The first mug of a run also wins his gold skis (see [The Moguls](#the-moguls)) | 1,000 | MUGGED! |

The other riders and the animals react to a hit but pay nothing (see [NPC Riders](#npc-riders) and [Wildlife](#wildlife)).

**Where they stand:**
- Each 64m square of the slope may hold one spot: 28% of them to 2km, 25% to 5km, 24% to 9km, and 22% beyond, where none stand on the ice or the frozen lake, in the town, the couloir, the tree line or the cliffs, or in the trick park or the lodge. A spot is a snowman or a group of two or three, a bunch of three to five balloons, a Christmas tree or an info board. Balloons gather at the tops of runs; snowmen and Christmas trees favour the glades
- Nothing is scattered on or beside the runs, in the chutes, on drops, cliffs or park lines, in the sections listed above, on the ice, in the first 120m, or in a 32m-wide lane straight down from the start for the first 400m
- Signs stand where they mean something: a trail sign at the top of every run (unless the top lies in a drop's or cliff's landing, where nothing may stand), a DROP or CLIFF warning either side of where each run-up begins, a HALFPIPE board just above where each chute opens, a row of GLACIER warnings above each ice field, a row of the section's name (THE COULOIR, FROZEN LAKE, TRICK PARK, ALPINE LODGE) at the top of every section but the glacier, a CREVASSE warning beside the top of every crevasse, and a BUNNY HILL board and a SLOW warning at the start
- Snowmen come in three looks (red scarf and top hat; green scarf and blue bobble hat; carrot-orange scarf and purple bobble hat), with a carrot nose, pebble buttons and twig arms. Balloons are red, yellow, blue, green, pink and purple, never two alike in a bunch, and bob while you are near. Christmas trees carry strings of red, blue and gold bulbs and a star, and the red and blue strings twinkle in turn while you are near
- Warning signs are black-bordered caution-yellow diamonds with a "!" on a steel post, with the word on a yellow plank below, and glow faintly. Info boards stand on two timber posts in lodge green, timber, patrol red, sky blue or park orange and say TRAIL MAP, LODGE 2KM, SKI PATROL, NO YETIS, SLOW ZONE, HOT COCOA, YETI XING or BIG AIR (and BUNNY HILL on the first 600m)

### NPC Riders

Other skiers and snowboarders share the mountain from 300m down: three at a time at first, five from 1.2km and seven from 3km (five at most on a phone). There are fourteen characters, each with its own look and pace, and the slope shows a mix of them:

| Rider | Rides | Look |
|-------|-------|------|
| Neon Hot-Dogger | Skis | Teal one-piece with a hot-pink flash, pink headband, blond mullet, red skis |
| Powder Bro | Snowboard | Baggy red flannel, olive trousers, orange beanie with lime goggles pushed up, lime board |
| Ski Instructor | Skis | Red jacket with a white stripe, white trousers, aviators, mullet and moustache, navy skis |
| Lodge Snob | Skis | Gold jacket, fur hat, collar and cuffs, black stretch pants, shades, white skis, gold poles |
| Team Rival | Snowboard | Blue team suit with a yellow chevron, navy trousers, helmet, orange mirrored goggles, white board |
| Old-Timer | Skis | Cream jumper with red bands, red bobble cap and socks, tweed breeches, white beard, wooden skis |
| Ski Bunny | Snowboard | Pastel pink one-piece, white fluffy trim and earmuffs, mint belt, ponytail, lilac board |
| Ski-School Kid | Skis | Small, with a big lime helmet, pink goggles, a blue suit, an orange bib with a 3 on it and short red skis |
| Wobbly Beginner | Skis | Pink puffy coat, yellow bobble hat, an inflatable duck round the waist, orange mittens and turquoise skis in a snowplow |
| Retro Racer | Skis | Purple and yellow speed suit with the number 7, yellow helmet, white boots, orange skis, always in a tuck |
| Slope Dinosaur | Snowboard | A green dinosaur costume with a snout for a hood, orange spines and a tail, yellow board |
| Sled Kid | Wooden sled | A kid bundled up on a sled with runners |
| Tube Twirler | Inflatable tube | Goes round and round, and not always by choice |
| Toboggan Team | Toboggan | A parent and a child, one behind the other |

- **Joining:** A rider appears 80-300m ahead where you cannot see it yet (outside the view, deep in the fog or behind a rise), or, 35% of the time, 60-110m behind you to overtake. A new rider joins at least 30m from the others, and when a groomed run passes within 70m of you, most (70%) join on it. None is placed in the last 200m above the glacier, and any that ride that far pull up and stop.
- **In the high country:** Riders come back below the town: up to four in the moguls, three in the tree line, two each in the couloir, the boulder field and the trick park (one fewer in each on a phone), and one on the frozen lake, who keeps to the thick ice. The sledders stay on the slopes above the town. They follow the line each section gives them, down a gully or a creek, and pull up 12m before it ends (`NpcZones`).
- **Riding:** Riders ahead go a little slower than you, so you catch them, and ease off more the further ahead they are (up to 35% at 200m); an overtaker comes past at least 12% faster and lines up to pass about 4.5m to one side of you. They carve S-turns, keep to a groomed run when one is near and steer round trees, rocks, crags and the park's kickers, boxes and rails. They have no solid body and give way to you, so they never knock you down. They leave when they are more than 350m away, more than 200m behind, or more than 130m behind and not catching up.
- **Talking:** A line shows in a speech bubble over the rider for 2.5s, over a burst of babble in its voice (see [Voices & Sound](#voices--sound)). Every character has three lines for each of four moods (chatter, cheer, angry and scared), from the Old-Timer's "Back in my day, skis were wood!" to the Lodge Snob's "Out of my way, peasant!". A rider says at most one line every 4.5s, the whole slope one every 1.5s, never the same line twice running, and nothing more than 70m from you.
- **Bubbles:** Up to three show at once (a fourth replaces the oldest). Each has a pale fill tinted by its mood, an edge in the speaker's colour and a tail to the head, and it bobs, hops, shakes or shivers with the mood. While the speaker is out of view, the line shows as a caption at the nearest side of the screen with an arrow. Bubbles show only while you are riding. On a phone, bubbles are drawn 1.3 times as big, edge captions 1.25 times and score popups 1.1 times.
- **Captions on the touch controls:** Edge captions keep clear of the buttons and the stick. Upright, the left side stacks up to two captions above the stick and the right side above the buttons, both below the balance meter; on the shorter upright screens the right side has no room, and a speaker off to the right shows their line once in view. Sideways, there is one caption a side, in from the edge past that side's controls and above the balance meter. The newest caption keeps the room.
- **Reactions:**
  - Ride past within 12m and half the time a rider says something friendly; within 6.5m there is a whoosh as it carves by.
  - Land a trick within 40m and the riders there usually cheer with their arms, and the nearest may shout a cheer line; after a plain jump both are less likely.
  - Hit one with a throw and a puff of snow (or chips of plastic) flies off it with a crump (or a tick); it flinches, swerves off the throw's line with a burst of speed, shakes its fist and shouts at you. It pays nothing and holds a grudge for 25s: pass within 12m again and it shakes its fist, usually with another angry line.
  - When the Sasquatch comes within 60m, a rider shouts in fright, flails its arms and flees, faster and away from it, for 3s.
  - After a run they ride on quietly behind the results screen; a new run or the menu clears them away.
- **The business mogul:** A businessman on gold skis rides the bumps in every mogul section. He is never rolled for the slope like the others: the mogul section places him, and bumping into him mugs him for his skis (see [The Moguls](#the-moguls)).
- **The ski patrol:** Orange jackets with PATROL across the back, white helmets and radios, on black skis or on an orange snowmobile with a turning amber beacon and a flag (`PatrolRules`). The first comes by 1.0-1.2km down and another every 1.6-2.4km, skis and snowmobile in turn. One stands 30m above every glacier, couloir and cliff section, waves when you are 90m away and calls out a warning at 55m. Hitting one with a snowball pays nothing, and once a chase one of them can make the Sasquatch stop and stare (see [Sasquatch Chase](#sasquatch-chase)).

### Runs, Tree Runs & Cliffs

Ski runs follow lines down the mountain every 288m, on the boundaries between the chute lanes where no chute can reach, wandering a few metres either way. Each line is cut into 384m stretches, and from 768m down each stretch is either ordinary mountain or a run:

| Run | Trail sign | Width | Lining |
|-----|------------|-------|--------|
| Open | CRUISER | 32m | A few bamboo marker poles with orange tops down both edges, 40-90m apart, and split-rail fences 1.6m outside both edges in stretches of 30-90m with gaps of 30-100m |
| Fenced | GROOMED | 32m | Orange slope fencing on bamboo poles, in stretches of 40-120m with gaps between, along one edge or both |
| Lit | NIGHT RUN | 32m | Strings of glowing bulbs sagging between green posts, in stretches of 48-128m with gaps between, along one edge or both; most stretches are red, green, blue and warm white, the rest all warm white |
| Tree run | TREE RUN | 10m | A narrow corridor that winds more, lined on both sides by a row of trees every 6-9m |

**Chance of each kind of stretch:**

| Distance | Ordinary mountain | Open | Fenced | Lit | Tree run |
|----------|-------------------|------|--------|-----|----------|
| 0-2km | 30% | 30% | 40% | None | None |
| 2-5km | 30% | 15% | 25% | 10% | 20% |
| 5km+ | 30% | 10% | 15% | 25% | 20% |

A stretch takes the chances of the band its middle falls in, so the first lit runs and tree runs can start a little before 2km.

- **Trail signs:** A white board on two timber posts with the difficulty symbol over the run's word, at the top of every run: on both edges of a groomed run, on one side of a tree run. Difficulty goes by distance: green circle to 2km, blue square to 5km, black diamond to 7.5km, then double black diamond. Tree runs are black diamond at least.
- **Lining:** Stands a metre outside the run's edge, to read the run by, at night too. The orange fencing and the split rails are solid: a gentle touch bounces you off along them, a hard one wrecks you (see [Rails & Grinds](#rails--grinds)). Marker poles and strings of bulbs cannot be hit. The top of each edge is left open for the trail sign.
- **Clear ground:** Scattered trees and rocks keep 2m back from a groomed run's edges and 1.5m from a tree run's. Above a tree run's entry and below its exit the cleared ground flares out by up to 8m a side, so you can find the way in and nothing stands in the way out.
- **Forest bands:** Open, fenced and lit runs pass through forest. Three staggered rows of trees stand down both sides, 22-37m from the run's centre (6-21m outside its edges), broken by glades, with saplings among the front row (see Forest under Procedural Terrain Generation). On the margin between the cleared strip and the first row, 18.5-21m from the centre, lie stumps and half-sunk logs, and these are solid. Tree runs have no band; their own rows of edge trees line them.
- **Tree runs:** Each starts and ends 32m inside its stretch. The rows that line it are real trees, evergreens with a few birches, the first pair standing at the entry like a gate: ride into one and you crash, and the Sasquatch smashes through them. No edge tree stands within 3m of a coin, by a rail or on a prop's spot.
- Runs keep off the glacier: none comes within 200m of its first ice.

**Ski Lodges:**
- Log lodges stand beside the groomed runs from about 0.9km. Each run line is divided into 768m cells of two stretches, and a cell holds a lodge 85% of the time, provided one of its stretches is an open, fenced or lit run with room for one 96-344m below that stretch's top, on either side of the run. A lodge's ground, with a margin, keeps clear of the chutes, drops and cliffs and of every run's cleared strip, and two lodges stand at least 140m apart
- The deck's edge is 22m from the run's centre (6m outside its edge) and the far eave 44.8m out, so a lodge takes up 22.8m across the slope by 13.6m down it
- A log hall 18m long and 12m wide, with walls 4.8m high and dark chinking between the logs every 0.6m, stands under a 35° shingled roof with its ridge 9m above the floor. Snow lies on the upper part of the roof and the shingles show at the eaves. A brick chimney 1.6m square rises to 11m through the far gable
- The gable facing the run has a deck 4m deep and 12.8m wide with a 1m railing round its three open sides, a door with two windows either side and a triangular window high in the gable. Each side wall has four more windows with shutters, and all the windows glow warm. The roof is green with a red door and shutters, red with green ones, or brown with red ones
- The floor sits 0.15m above the highest snow under the lodge, and a stone plinth reaches down to 0.5m below the lowest
- The walls, the chimney, the plinth and the sides of the deck are solid and tagged as rock, so riding into one crashes you. The roof and the top of the railing are ridden: land on them and you slide off the eaves. Trees, rocks, rails, props and terrain-placed coins keep off it and 6m round it, except on the run's side, where the clear ground stops at the deck's edge so the run's lining and trail signs keep their places. Park lines keep 12m from it, and cabins and their landings 10m

**Cliff Jumps:**
- From 2km, a 224x320m cell that holds no cornice drop has a 25% chance of a cliff (35% from about 5km), kept at least 96m across the slope from any chute
- A cliff is a cornice drop's shape, bigger: 10m tall (13m from about 5km), with a 90m run-up (110m), a 12m table and a 40m landing (48m), full height across 28m and shouldering off over 32m either side (34m from about 5km)
- Most of the height is one sheer step at the lip. The edge is jagged, jogging in and out beside the lane, so a cliff looks broken off, not poured
- It auto-launches at the lip like a cornice drop (Cliff Jump), with 2.5m more height
- Banded orange-and-black hazard poles mark the lip (a cornice drop's poles are plain orange), and a CLIFF warning sign stands either side of where the run-up begins
- The step is a wall of grey, faceted rock in layers, capped with snow, with teeth of rock standing along the edge and boulders at its foot. The rock is solid, so it crashes you like any rock. The cliff's own lane is left clear, and the rock is drawn out to 400m so a cliff reads from far off

### The Course

The mountain is laid out as a course (`CourseMap`), the same for every seed. Each part sets the grade of the slope, the drop per metre downhill, and the top speed follows it (see [Snowboarding Physics](#snowboarding-physics)):

| Distance | Section | Grade | What is there |
|----------|---------|-------|---------------|
| 0-600m | Bunny slope | 0.15 (about 8.5°) | The start lane, BUNNY HILL boards and the first park line |
| 600m-1.5km | Main grade | Easing from 0.15 to 0.23 | The slope steepens to the main grade |
| 1.5-9km | Main slope | 0.23 (about 13°) | The forest, the park, the runs, cabins and lodges, and cliffs from 2km |
| From 9km, then every 15,736m | Hollypine, 1,200m | 0.20 | A ski town: streets, traffic, parked cars and benches (see [Hollypine](#hollypine)) |
| Next, first at 10.2km | Glacier, 1,440m | 0.23 | An ice field torn by crevasses, then snow (see [The Glacier](#the-glacier)) |
| 11.64km | Light show, 1,024m | 0.16 (about 9°) | A lit drive and Santa's North Pole (see [The Light Show](#the-light-show)) |
| 12.66km | Boulder field, 1,000m | 0.22 | Packed boulders, icy creeks and ice ramps (see [The Boulder Field](#the-boulder-field)) |
| 13.66km | Ice river, 2,304m | 0.20 | A frozen river to ride over or under (see [The Ice River](#the-ice-river)) |
| 15.97km | Frozen lake, 1,280m | 0.04 (about 2.3°) | Ice with thin places, skaters, hockey and curling (see [The Frozen Lake](#the-frozen-lake)) |
| 17.25km | Couloir, 1,400m | 0.42 (about 23°) | Zig-zag gullies between walls of rock, with rockfall (see [The Couloir](#the-couloir)) |
| 18.65km | Tree line, 1,400m | 0.23 | Tall trees in tunnel runs and tight glades (see [The Tree Line](#the-tree-line)) |
| 20.05km | Cliffs, 1,200m | 0.45 on average | Four lips and the landings below them (see [The Cliffs](#the-cliffs)) |
| 21.25km | Trick park, 800m | 0.20 | Kickers, rails and a half pipe between two fences (see [The Trick Park](#the-trick-park)) |
| 22.05km | Alpine Lodge, 720m | 0.08 on average | A building to ride through (see [The Alpine Lodge](#the-alpine-lodge)) |
| 22.77km | The Resort, 768m | 0.15 (about 8.5°) | Apartment houses, busy streets and hot springs (see [The Mountain Resort](#the-mountain-resort)) |
| 23.54km | Moguls, 1,200m | 0.20 | A field of bumps and the business mogul (see [The Moguls](#the-moguls)) |

From 9km the thirteen sections repeat for ever in a 15,736m cycle, and the town comes round again at 24.74km. Each section spans the whole width of the slope; the ice river, the lake, the trick park and the lodge come once in every 512m of it, side by side. Every section but the glacier comes in and goes out over a short ramp at either end, the longest the couloir's 200m, and the couloir's floor drops 12m further over its entry and 8m further where it runs out into the tree line.

- **Signs and banners:** A row of the section's own signs (HOLLYPINE, LIGHT SHOW, BOULDER FIELD, FROZEN LAKE, THE COULOIR, TREE LINE, THE CLIFFS, TRICK PARK, ALPINE LODGE, THE RESORT, MOGULS) stands at the top of every section but the glacier, spaced like the GLACIER rows. Entering one shows a banner, in every mode, once per entry: BOULDER FIELD ("Follow the icy creeks."), FROZEN LAKE ("Keep moving on thin ice."), THE CLIFFS ("Line up your landing."), ALPINE LODGE ("Ride right on in.") and so on. A banner waits for a free banner slot and never covers the Sasquatch's line
- **Coins:** In the couloir and the tree line the coins run as trails of 8 coins 10m apart, down the gully floors and the tunnels' clear lines. The boulder field, the lake, the cliffs, the trick park and the lodge lay their own: down the creeks, across the ice, along the lanes, over the kickers and across the roofs. The seeded coin lines stay out of all seven
- **What follows the course:** The sky's horizon is pitched to the grade ahead and the headlamp dips with it (see [Day/Night Cycle](#daynight-cycle)). The rollers grow with the grade, the ground's earth tint starts on steeper ground as the grade rises, and rock shows bare on the walls of the couloir and the cliffs (see [Procedural Terrain Generation](#procedural-terrain-generation))

### The Glacier

Below the town, from 10.2km the first time (at night), the mountain turns to glacier (see [The Course](#the-course)): a 1,440m section that is an ice field for its first 1,160-1,300m, then snow down to the light show. The ice spans the whole slope and fades in and out over 64m at either end of a field, along a ragged edge.

- **The ice:** Pale blue and glossy, broken by pale cracks into plates a few metres across, with grain in it and a faint glow so it still reads at night. No trees, loose rocks or ground cover stand on it, only a crag here and there, and the scattered props keep to the snow between the fields. A row of GLACIER warning signs, about one every 96m across the slope, stands on the snow 150m above the first field's ice, and 40m above each later field's, in the town's last stretch.
- **Before it:** No cornice drops, cliffs, park lines or runs from 200m above the first ice, and the chutes fill in between 400m and 100m above it. The other riders stay off it, and a ski patroller stands 30m above it to warn you.
- **Riding on ice:** The edges barely bite. On bare ice the board has 20% of its grip: the slope pulls 30% harder, the brakes keep 35% of their strength, it turns 65% as fast, carving builds speed at 20% of the snow's rate, an untucked board settles at 70 km/h instead of 50 km/h, and top speed is 8% higher. The way the board is going swings round to the way it points only slowly, so turns slide wide. Grip changes smoothly across the edge of a field, and only the slope itself is ice: on a box, a ramp or in the air the board grips as on snow. Bare ice throws up no spray, and the board's hiss turns into a glassy scrape.
- **Crevasses:** Tears in the ice on a grid of 96m columns and 240m rows, with a shorter row at the foot of each field. **Slots** run 152-208m down the slope, 12-24m across, wandering and closing to a crack. **Snakes** swing from side to side. **Forks** part into two arms, always opening downhill. **Ladders** are short rungs across the slope, 40-52m wide and at most 8m deep, by turns left and right. **Bowls** have a 12m wide bridge of snow over the middle, with a line of coins to follow; it grips as snow. The first 96m of a field are always clear. A way 24m wide leads straight down between the columns, there is always a way out of wherever the ice lets you ride, and on some of it there is a rope line or a fin of ice to grind (see [Rails & Grinds](#rails--grinds)).
- **Raised lips:** On four slots in ten one side stands 1.5-4m higher than the other, so from the high side it is a jump down and from the low side a wall of ice across the gap.
- **What they look like:** Torn walls of ice drop 26m in layers, pale at the lip and darkening through blue to black, under broken snow cornices hung with icicles, with the stumps of snow bridges here and there. Bamboo marker wands with glowing tips stand about every 16m, 3m outside both long edges and in a row above rungs and bowls, their pennants flying away from the hole, so a crevasse can be seen coming at night. A CREVASSE warning sign stands beside the top of each group of holes. No coin or powerup is placed over a hole or within 6m of it, but for those on a bridge: they step sideways to clear it, or are left out.
- **The warning:** A crevasse on your line within 25m, or 1.25 seconds ahead when you ride faster (up to 45m), shows GO LEFT or GO RIGHT on the HUD with an arrow the quicker way round; one close beside your line shows CREVASSE on that side instead. The call holds its side for at least half a second. It keeps its side of the HUD over a gust or boulder warning. The ice creaks once for each hole.
- **Skimming:** A gap short enough to cross in a third of a second is skimmed: at 90 km/h or more you ride straight over a ladder's rung. Slower, hop it or go round.
- **The fall:** Sink more than 1.2m below the rim over a crevasse (the lower rim, where one side is raised), or hang on its lip with nothing under the board for 0.35s, and you fall in; a jump across is fine as long as it reaches the far lip. On the way down the view stares into the dark, and the dark closes in over 0.8s but leaves a little light. Your combo is lost, and the Sasquatch cannot reach you. At the bottom (12m down, or 1.3s after the drop at the latest) comes a dead stop, a thump and a hard shake in the last of the light, then the screen goes black within 0.4s, and 2s after the drop the run ends. The results screen's title is SQUASHED! in ice blue, over "Lost in the dark at the bottom of a crevasse" and the distance. The run is recorded like any other.

### The Light Show

Between the glacier and the boulder field, always at night: a groomed drive under a big lit gate, one in every 256m of the slope, through tunnels of running light and past hedge animals wrapped in bulbs. The back half is Santa's North Pole, with its toy workshop, a striped pole, a sleigh and its team, nutcrackers as tall as a house, and a 29m tree you can steer by from far up the hill.

- Nothing on the drive can hurt you. The hedges, the gifts and the nutcrackers burst into snow and sparkles if you ride through them or hit them with a throw. The trunks, the pole, the ticket booths, the stable, the workshop and the sleigh are solid, and all stand off the drive
- Beyond the bulbs the sides are full too: lit figures, a big wheel, trains and leaps that run in lights, wrapped trees, little arcades, gingerbread houses and families of snow people. The soft ones burst when you ride into them
- Santa drives his reindeer down the drive ahead of you. Overtake him close by for 250 points, or jump right over the sleigh for 750
- Coins lead the way down it, and families, elves and Santa have something to say
- It has its own carol, "Jingle Bells" in an arrangement of its own, which fades in as you arrive. The chase music still comes first

### The Boulder Field

Below the glacier's snow lies a kilometre of boulders, too close together to ride between. Follow the icy creeks.

- **Creeks:** Narrow, winding creeks of ice, 5-8m wide, sunk about a metre and a half between snow banks and 88m apart across the slope, are the way through. The ice is the glacier's: the board barely grips, and the banks turn you back in
- **Side creeks:** Some branch off, a little wider, and end at a ramp of ice in front of a belt of rocks. Jump at its lip and you come down at the head of the next creek. These ramps have no lime band and do not jump for you
- **There is always a way without a jump:** the main creeks run from the top of the field to its foot
- **Boulders:** All but the smallest stones are solid and crash you
- **Log lines** cross the boulders in places, 80-120m to grind over the top of them, and short trails of five coins run down the creeks

### The Ice River

Below the boulder field a frozen river as wide as a street runs down the mountain for more than two kilometres, with one in every 512m of the slope's width. Part way down, the water has dropped away from under the ice. At its head OVER and UNDER signs show both ways.

- **On top:** Clear, slippery ice with nine holes in it, each marked by pennants. Fall through one and you land in the tunnel, unhurt
- **Under the ice:** A tunnel 1.8km long, at least 41m wide past its mouth and 12m deep, with room to swing from side to side. Clear blue ice stands about in it: columns, slabs, fins, boulders, crystals, and arches with coins under them. Ride hard into one and you wreck. There is always a way at least 6m wide that winds past
- **Icicles:** Thousands hang from the ceiling, and some rows come down. They crack and shake first, a ring on the ground shows where they will land, and GO LEFT or GO RIGHT on the HUD points to the nearer way past. One that hits you knocks you down; one that just misses pays 300
- **Logs:** Trunks that slid into the holes lead back up on to the ice when you grind them, and one to three a river lead down
- **The Sasquatch** comes the way you went, over the ice or under it, and changes over through a hole if you do
- **The wood:** Both banks are heavily wooded with snowy spruces, and every trunk is solid. Ride the ice, the open snow beside it, or one of the eight slanted chutes that lead back down to it through the trees

**The snow gauntlet:** On top of the ice, some 320m between two gates. Two teams behind sixteen snow forts throw at you. Swerve and they miss (GO LEFT or GO RIGHT on the HUD says which way); a hit turns your board and costs a little speed, but never knocks you down. Throw back: every hit pays 100 points and puts one out for good. The HUD keeps the score, and the finish pays:

| Result | Points | Coins |
|--------|--------|-------|
| More landed than taken | 1,500 | 15 |
| A draw | 750 | 5 |
| More taken | 300 | None |

Nobody wins without throwing. In Avalanche Mode the forts stand empty, and with a skier on the sled nobody throws.

### The Frozen Lake

Below the boulders the slope opens onto a frozen lake with trees and little cabins round its shore. It is nearly flat, so you live off the speed you bring: tuck, and take the snow belt on the near bank. The ice runs for more than a kilometre and about 400m from shore to shore, and the board slides on it as on [the glacier's](#the-glacier).

**Thin ice:** Two fields of darker, cracked ice lie across the lake. Thin ice holds you as long as you are fast (`ThinIceRules`):

| | Easy | Normal | Hard |
|---|------|--------|------|
| It holds from | 25 km/h | 40 km/h | 50 km/h |
| It groans and cracks under | 35 km/h | 52 km/h | 62 km/h |
| Too slow, it breaks after | 2.5s | 1.2s | 0.8s |

- THIN ICE shows on the HUD, then SPEED UP! when you are too slow. Tuck, and you keep your speed
- Break through and it is SPLASH! You bob in the water for a moment and are set down dripping on thick ice, as after a wipeout. It never ends the run, except in Ski Rescue with a skier on the sled. With one aboard, though, the ice is as kind as on Easy
- There is always a way round: gaps of thick ice cross each field, 16m wide and one of them 28m, each between a pair of blue poles. Orange poles stand where the thin ice starts. One trail of 8 coins leads through a gap and another across the thin ice
- Nothing breaks under you in the air or on a rail

**Shacks and rails:** Two villages of fishing shacks and one that stands alone, with fishers sitting at their holes. The shacks are solid, and you slide along them. A rope 250m long runs down the ice to grind, the Lake Crossing, and on the near bank there is a stone arch to ride through.

**Skaters:** A teacher with a string of children, a figure skater, a family hand in hand and a beginner behind a plastic penguin skate about. The HUD calls them out 120m ahead. Bump one gently and both of you wobble on, 12 km/h slower for you. Hit one faster than 35 km/h (45 on Easy, 28 on Hard) and it is a wipeout for you; they get up laughing. Nobody minds, and you can jump over them.

**Hockey:** Red plays blue on a rink with open ends, 26m wide and 56m long, three skaters and a goalie a side. The game goes on around you.
- Ride from one end to the other without touching anybody: THROUGH THE GAME! +250
- Knock the puck into either net with your board: GOAL! +500
- Each pays once a lake

**Curling:** Slow down to 25 km/h or less on the snow with the mat to play three stones each against the Keeper of the ice (keys under [Curling](#curling)). The run holds still while you play.
- Point your stone, hold the button and let go while the bar is in the green. Hold it again to sweep: the stone goes further and straighter. Held on the Keeper's turn it hurries their stone along
- The side with the stone nearest the middle wins
- A win pays 1,500 points and 25 coins, a draw 750 and 15, and a loss still 300 and 5. One game a lake in each run
- Easy has a slower bar and draws where your stone will go; Hard has a fast bar, a short line and a Keeper who seldom misses
- Then it counts 3, 2, 1 and you ride on at 50 km/h. With a skier on the sled the Keeper sends you on: TAKE THE SKIER HOME FIRST

In Avalanche Mode nobody is out skating and the rink is empty. Storm Mode and phones have fewer people on the ice.

### Mini Games

Stop on the rug in the Alpine Lodge's game corner, or on the mat by the lower fishers' village on the lake, and a card comes up. The run holds still while you play, then counts 3, 2, 1 and you ride on. WASD, the arrows, the stick or a drag moves; Space, A or the big button on the screen does the rest; Esc or B leaves.

| Game | Where | How it goes |
|------|-------|-------------|
| Darts | Lodge | Three rounds of three against the regular. Lean the dart, hold to steady your hand, let go to throw. Even a steady hand drifts across the bullseye, so pick your moment, and hold too long and your arm shakes |
| Marshmallows | Lodge | Toast three in 45 seconds. Hold the button to keep turning, and move left or right (or up and down) to keep the needle in the green, which moves with the fire. Eight marks show how golden each side is. Golden all round, a short pull brings it home. A crackle means a flare is coming: be ready to draw back |
| Shuffleboard | Lodge | Four pucks each on a 9m table against Granny, who walks round it to push hers |
| Ice fishing | Lake | Wiggle the bait, press on the bite, reel in and let go while the fish pulls. Six kinds of fish, and one old boot |

A win pays 1,000 points and 15 coins, a draw 500 and 10, and a loss still 200 and 5. Each game can be played once at each lodge and each lake. Harder levels ask more of you: a shakier hand, a more restless fire, a better regular. With a skier on the sled the games are closed.

### The Couloir

Below the lake the slope steepens into a couloir: gullies about 140m apart, their floors 30-40m wide, on a 0.42 grade (about 23°), steeper still where it drops in. The gullies zig-zag, swinging up to 25m either way about every 300m, between walls of layered rock. A bank of snow runs along each foot; above it one face stands 12-24m high, then a ledge of snow, a second face and a fin of rock on the crest, some 55-70m over the floor. The way in is a funnel between prows of rock.

- **The walls:** Brush one and you slide along it. Riding into it at more than 40 km/h, measured straight at the rock, is a wipeout
- **The floor:** Bare, snow-capped boulders lie on it, always clear of each gully's middle line, and in places a steel cable to grind runs down beside it
- **Into the next gully:** Pick a gully, and change it through the rock: about every other bend where a gully swings toward its neighbour has a snow tunnel through the ridge, never two bends in a row, and every gully has its first way out within about 700m (see [Canyons, Mines & Snow Tunnels](#canyons-mines--snow-tunnels)). A hood of snow stands over the way in, to one side, with room to ride past it. The Sasquatch follows you through

**Rockfall (Standard runs, and Ski Rescue on Hard):**
- From 150m into a couloir until 260m before its end, rocks come down in groups: three or four at a time in the first couloir, up to seven from the fourth (`RockfallFormation`). On Easy there are never more than three. On Hard there are two more, they come twice as often, and about one group in four falls off both walls at once, with a way down the middle between them. One rock is clearly the biggest, up to 2.1m in radius (2.6m on Hard), and the smallest 0.4m. Most groups roll down round the bends of your gully from 95-170m ahead, further the faster you ride; about four in ten spill off the edge of its walls, at least 80m ahead, and bound across the floor. They come every 9 seconds in the first couloir, down to every 5.5 seconds from the fourth (half that on Hard, but never so close that two warnings overlap). On Hard riding slowly is no way out: the rocks roll slower for a slow rider, and a great one rolls over the low stones on the floor
- There is always a way past a group, and one near the middle of the gully
- The HUD warns before they reach you. GO LEFT or GO RIGHT with an arrow is the side to go to; ROCKFALL without one means the rocks will pass close on that side. Both sides light with arrows only for a single rock on your own line
- A hit knocks you down like any crash. Riding through a gap in a group pays +600 (Threaded), once a group. Being high enough in the air for one to pass under you pays a +2,500 Boulder Hop, and a close pass a +300 Close Call, both into the trick score
- The rocks are jagged and pale, with a dusting of snow and a faint glow, so they show at night. They break on the boulders of the floor and on the hoods of the snow tunnels
- Avalanche and Storm Mode have no rockfall, nor has Ski Rescue on Easy or Normal

### The Tree Line

After the couloir the course runs into a tree line of tall conifers, 18-28m high, in lanes across the slope. Each lane is a tunnel run or a tight glade for 200m at a time, with a clearing across the whole slope where one stretch meets the next, room to change lanes.

- **Tunnels:** A clear corridor 8-12m wide between rows of the tallest trees, which lean in so their crowns nearly meet overhead, their lowest boughs more than 5m up. Stay in the lane
- **Glades:** Columns of trees about 8m apart to weave through
- **Trunks:** Every trunk is solid and crashes you
- **Fallen trees:** In every second lane a row of fallen trees lies end to end, 80-120m to grind
- **Cost:** A chunk's tree line is up to 24,000 triangles, built over the frames that build no chunk. On the Low quality level, and on a phone or tablet, the tree line uses lighter tree shapes on 16,000 triangles a chunk, is drawn to 224m and casts no canopy shadows; it still keeps every tunnel wall and glade tree

### The Cliffs

Below the tree line the mountain breaks up into cliffs: four lips, one every 240m, across the whole slope, each 15-25m high. Line up your landing.

- **Ways down:** Every 50-70m along a lip there is a marked way down, a jump and a channel by turns. Three pairs of glowing green poles and a trail of coins lead to each one
- **Jumps:** Ride straight off the edge. The landing below is kept clear, 24m wide at the lip and opening to 40m, and eases to a gentle grade for 110m so you can set up for the next one. Nothing launches you: speed and a jump at the lip decide how far you go
- **Channels:** A gap in the wall with a step of 7-9m and a steep chute of snow below it, for the easy way down
- **Between the ways:** Stands of trees, cabins on stone footings and patches of low boulders wait under the lips, all solid but the cabins' roofs, which are ridden. From above, the treetops and roofs show over the edge, so you can see where not to go
- **Fence lines** run down to the edge beside every second jump: 84-102m to grind, and off the end over the cliff
- **The ski jump:** One in every 512m lane, on a jump lane of the last lip. Ride through the start gate, get into the two iced tracks, jump off the table and fly for the red line at 120m; the hill is good for 160m. The tracks bring a board up to about 118 km/h by themselves and hold it in line, and braking stops the push. The rails beside the in-run stand upright and cannot be climbed, and nothing there but the snow and the table is more than a soft wall. It has a judges' tower, flags, a board every 20m and a small crowd, and no fence to grind
- **The lamp board** over the ski jump's outrun counts your metres while you fly and then shows the points of your trick, with a running line for its name, the metres, SMOOTH and the best jump of the run. A fall gets a kind word. The board pays nothing itself: the points are those of the trick, and of the jump gap you cleared
- **The Sasquatch** throws itself off after you
- **Storm Mode** holds its gusts on the approach to a lip, until you have landed

### The Trick Park

LOOSE ANTLER, a snow park between two tall fences. The fences stand 512m apart at the top and close in to 80m at the foot, where the lodge's doors are, so every line ends there. Past an arch of antlers at the top, three gates name the lines:

- **JUMPS (orange):** Six kickers down the middle, small to large, each with a table and a landing marked in blue. They are ordinary kickers: jump in the lime band. Their boards are spray painted, like the boxes. Two small ones off to the sides turn wide riders in
- **RAILS (blue):** Boxes, down rails, a kinked rail and rainbow rails, a second line beside them that ends in a two-tier box, and four long rails: a fence and a cable with a gap to hop between them, a line of logs and a 100m steel pipe
- **PIPE (pink):** A long box, then a half pipe 240m long, 5.5m deep and 32m from lip to lip, then a spine and two wallrides. Jump on the pipe's upper wall for the Half-pipe Lip bonus
- **The outer lines:** Down the left edge a stair rail, a rail that climbs and a box; down the right edge a 40m box and a parked snow cat with ramps to ride over it. A long pipe runs beside the half pipe. Coins lead to them
- **Barrels:** Tap a padded barrel with your board in the air for +200, once each. Ride into one and it just falls over
- The fences are solid but turn you: you slide along them, and only riding hard straight into one is a wipeout
- **Behind the fences:** Jump the fence and you are among tree stumps and broken trunks. There is always a way through at an easy pace; at full speed there hardly ever is

### The Alpine Lodge

At the foot of the park stands the Alpine Lodge. The front doors are open: ride right on in, down through the building and out to the slopes on the far side. It is about 500m from the doors to the arch that says "To the slopes", on floors that step down the hill, so you never quite stop.

- **The way through:** A high lobby with a front desk, a fireplace and stairs, then a hall of shops open to the sky, a courtyard with a fire pit and benches, a second hall, a second courtyard with a fire, a tall tree and ledges, and the coffee court, which every line runs into. A garden lane runs down one side of the building and a lane past the guest rooms, two floors of doors and balconies, down the other. Some lodges are the mirror image of the others, and each has its shops in its own order
- **Three shops to ride through:** The roof is low, so the view goes to first person until you are out again
- **The roofs:** Ramps lead up on to the roofs of the shops and rooms. They have gaps to clear, ridge beams to grind and a ramp down before the coffee court. Every shop roof along the upper hall holds you up if you come down on it
- **Something to grind everywhere:** a 104m handrail down the middle of the hall, stair rails, benches, porches, planters, stone ledges and low pads
- **People** are about in the lodge as in the town (see [Townspeople](#townspeople))
- **Walls:** You slide along them. Only riding into one at more than 40 km/h, measured straight at the wall, is a wipeout. Fall indoors and you get up on the floor or the roof you fell on
- **The snow bike shop:** On one side of the last court, with a mat of its own in front. Ride over the mat to buy one for 1,000 coins, or stop on it to swap rides once you own one (see [Snow Bikes](#snow-bikes))
- **Weather and monsters stay outside:** The Sasquatch waits while you are in there and is behind you again once you leave. Avalanche Mode's boulders and Storm Mode's gusts stop at the door and start again about 3 seconds after you come out
- **The coffee bar:** Ride over the mat along the counter with 100 coins to buy a coffee, once a visit. The run holds still while the till prints a receipt of it so far: the coins, the time, the distance, the trick score, the longest air, how many of your snowballs hit, the bears tagged, the snowmen knocked down and everything else it kept count of. With fewer than 100 coins the HUD says how many you have, and you ride on

### The Mountain Resort

Below the lodge's slopes stand the tall houses of the resort, on streets 128m apart across the whole width.

- **The apartment houses** are built like an H, in four looks, and a breezeway 10m wide leads through the middle of each: ride straight on in and out again. Lanterns light it, and some have a kicker or a handrail on the way
- **The streets** are busy, with two lanes each way and traffic lights at every crossing that work as Hollypine's do. The pavements are wide and nothing is parked on them
- **Folding signs** stand out in front of the shops. Above 50 km/h one puts you down; slower, it is a bump that costs 12 km/h. A snowball or a pellet lays it flat first, for 150 points, and a jump of a metre clears it. There is always 4m of pavement free beside one
- **Hot springs** steam behind the houses, in stepped pools ringed with stone. Ride through one and the water slows you, the faster you go the more, but never below 25 km/h. Guests sit in them up to their shoulders
- The bath house has a roof to ride, and coins lead through the breezeways and past the pools

### The Moguls

The last section of each cycle, below the resort, is a mogul field across the whole width: bumps 1.2-1.6m from trough to crest, 16m apart in rows 12m apart, on a 0.20 grade. At speed a crest pops the board into a short hop, which steers at the carve rate rather than spinning (see [Jump Mechanics](#jump-mechanics)). Snow fences stretched over the bumps are there to grind. Soak up the bumps.

**The business mogul:** In every mogul section (the first at 23.54km, then every 15.74km) a businessman in a dark suit, shades and a tie, with a briefcase, rides the bumps ahead on gold skis, in every mode.
- He appears just beyond the fog, 90-300m ahead, rides at 55-80% of your speed and never over 72 km/h, and waits 12m before the section ends
- Bump into him (within 3m, not while you are down) to mug him for +1,000 points, straight into the trick score like a target, with a violet "MUGGED!" popup and announcement. He shouts, loses his skis, somersaults once, sits in the snow and shakes his fist
- The first mug of a run wins his gold skis for the rest of it: 8% more top and cruise speed (129.6 km/h tucked, 54 km/h cruising). You wear them crossed on your back, and a GOLD SKIS tag shows in the speed panel. Later moguls pay points only, and a new run or the title takes the skis back
- He talks like the other riders, in a voice of his own ("Synergy!", "Do you know what these skis cost?")

### Tracks in the Snow

Whatever moves on the snow leaves a mark in it, and the marks fade away behind you. They lie on the snow exactly as it is drawn, darker than the snow around them, with walls that catch the light on one side and fall into shade on the other.

**Your board:**
- **Groove:** A line the width of the board (0.3m) behind it whenever it rides the snow at 1.5 m/s or more.
- **Carve:** Lean 30° or more into a turn and the line gets narrower and deeper the harder you lean, with a berm of thrown-up snow on the outside of the turn.
- **Skid:** Braking leaves a wide, shallow smear about 1m across, as wide as the board turned across your line.
- **Ice:** Where the snow under the board's nose is drawn as bare ice, the board only scratches a thin, faint line 6-10cm wide, so the scratch starts and stops with the ice's ragged edge.
- **Wipeouts:** After an edge catch your body smears a 0.7m-wide streak for as long as it slides at 2 m/s or more. A crash into a tree, a rock or a boulder leaves a sitzmark, a 1.2m by 0.8m hollow where you went down.
- **The snow underneath:** A groomed run is firm, so the board cuts a little shallower and narrower there; off the runs, in powder, it cuts a little deeper and wider.
- **Breaks:** The line stops in the air, on rails, boxes and kickers and down a crevasse, and starts again where the board lands, reaching its full depth over the first 2.5m. Nothing is drawn over a crevasse.
- **A snow bike** leaves the narrow line of its two skis, with a boot's little ski marked beside it in a turn or when braking.

**Everyone else's:**
- **Other riders:** Skiers leave two thin lines side by side, snowboarders a groove a little narrower than yours, both deeper the harder they turn. The ski patrol's snowmobile leaves the flat belt of its track with a ski's line outside each edge. A rider more than 40m behind you leaves none.
- **The Sasquatch:** A big print (0.56m long) for every foot that comes down while it chases you, but none while it is dazed. On bare ice its feet leave a frosty scratch instead.
- **Animals:** Elk leave hoof prints wherever they step, deeper at a gallop. Foxes leave paw prints and the hollow where one lay hidden, and rabbits their hops and the hole they dived into. A moose leaves hoof prints, bigger than an elk's. The bear leaves paw prints when it gallops, a long streak where it toboggans on its belly and a hollow where it was tagged. Birds and owls leave nothing.

**How long they last:** Your board's lines last 24s (its scratches on the ice 14s), the other riders' 16s, and prints, smears, sitzmarks and hollows 40s, each fading out over its last 6s. Nothing fades while the game is paused. All the marks share 4,096 segments, the oldest written over first: with many riders and animals about at once, the oldest far behind you can go before their time. Every mark is cleared when a run starts and at the title. The marks are separate from the unlockable board trail, which lies over the groove while it burns.

**Snow in the air (`SnowDust`):** The board raises a haze of snow behind it, more the faster you go, and a cloud when it carves hard or brakes. A landing throws up a ring of it, bigger after a long air and bigger still when you stomp it, and so does a fall; a sliding body draws a plume. Powder gives the most and a groomed run about half as much. Ice, rails, boxes and floors give none. The dust drifts with the wind, takes the colour of the light and is gone in about a second. It never covers more than a share of the view, and a phone draws less of it. It is looks only: nothing about the ride changes.

### Wildlife

Animals live on the mountain from 0.5km down to 8.8km, 200m above the first town, and after it in the tree line and the mogul field of every course cycle. None comes on to the ice, or into the sections between, but for the snow owls of the boulder field. Each one turns up where you will not see it arrive (out of view, deep in the fog, behind a rise or too far off to make out), and when and where is rolled from the run's seed. Birds, elk, snow foxes, rabbits and owls come in every mode, the moose in every one but Avalanche Mode, the bear only in Standard runs. No animal but the moose can knock you down, and a throw that hits one pays nothing (the hit marker flashes white). They hold still while the game is paused and carry on quietly behind the results screen; a new run or the title clears them away, and any animal more than 400m from you leaves. Their calls are listed under [Voices & Sound](#voices--sound).

**Birds:**
- Flocks of five to eight slate-grey birds with dark hoods and pale bellies perch in the crowns of the pines, birches and dead trees ahead of you: about a quarter of the trees up to 2km, 12% to 5km and 10% beyond, and 3% of the tree line's. Up to four flocks are out at once, and a flock is only placed where you will not see it arrive: out of sight, or at least 50m away.
- They burst out when you ride within 26m of their tree (or are about to pass within 18m of it), when a throw lands within 10m of it, when the Sasquatch comes within 40m, or when the tree is flattened. With a clatter of wings and alarm chirps they fan out away from whatever startled them, climb out over the trees and are gone within 5 seconds.

**Elk:**
- A herd of three to five elk, a bull with antlers and two to four cows, grazes 3-7m apart on open snow off the groomed runs, 20-60m to one side of your line. The first herd is placed 140-260m ahead of you once you are 0.7-1.1km down, then another every 0.9-1.6km, never more than two at a time. Where the air is clear enough to show a herd that close, it stands 20m past where the fog hides things instead: about 284m out at midday, and 320m at most. A seed gives the same herds whatever your speed.
- Within 110m they lift their heads one after another and watch you go by, and in most herds (60%) the bull turns to face you. Once you have been more than 135m away for 3 seconds they go back to grazing.
- Come within 32m, hit one with a throw or land one within 10m of an elk, or let the Sasquatch come within 70m, and the herd scatters: each elk gallops off at 12-16 m/s (about 43-58 km/h) in a direction of its own, kicking up snow: no more than 85° off straight away from whatever startled it, and never more than 110° from straight downhill, so across or down the slope and never up it. Neighbours run 30-60° apart where that leaves room and closer where it does not, so a herd startled from straight below bunches up and runs across the slope. A tree in the way can turn an elk further for a moment. Each elk is gone once it is out of sight after at least 2 seconds of running, and 10-14 seconds after it set off at the latest.
- They have a warm brown hide, a darker shaggy neck and the pale rump elk are known by. The bull stands about 2.75m to the tips of its antlers and carries one of three sets; the cows are smaller and have none.

**Snow Foxes:**
- A small white fox with black eyes and nose and a big brush of a tail stands about and trots on the snow 8-28m to one side of your line, groomed runs included. The first is placed 90-160m ahead of you once you are 1.2-1.8km down, then one every 0.7-1.3km. One time in five it is a pair, 2-4m apart, and at most two are out at once.
- When you come within 55m it stops and stares with its ears up, then lies down and curls up, its coat taking on the colour of the snow over about a second. Only its dark eyes and nose, and its shadow, give it away.
- A hiding fox stays put until you ride within 6.5m of it (5m if you creep up slower than 2 m/s), a throw hits it or lands within 4m, or the Sasquatch comes within 12m. Then it springs up in a puff of snow and runs at 11-14 m/s (about 40-50 km/h), zig-zagging away and off your line.
- A fox that breaks cover after its coat has blended at least halfway into the snow counts as found, for the Sharp Eyes achievement, if you flushed it: by riding within its 6.5m (or 5m), or with a throw. One the Sasquatch flushes before you come that close does not count.

**Rabbits:**
- A little grey rabbit, or two or three together, sits up near your line, dashes out in front of your board and runs ahead of it. The first comes 650-900m down, then more every 600-1,000m wherever the other animals live.
- They keep 8-14m ahead whatever your speed and zigzag for about three seconds, then shoot off to one side, one after the other, and dive into the snow in a puff, leaving a hole.
- They pay nothing, cost nothing and never trip you; a throw only sends one leaping. None comes while the Sasquatch is within 150m or just after a fall.

**Moose:**
- A moose browses 3-12m beside your line, a bull with broad antlers or a cow without. The first is due 1.3-2.0km down, then one every 1.5-2.5km, never more than one at a time, and none while a bear runs from you.
- From 65m it lifts its head and watches you. Come too near, or ride at it, and it lays its ears back, snorts and stamps, and MOOSE shows on the side of the HUD it stands on. Turn away and it lets you be.
- Ride on and it charges: once, straight at you and not far, and it knocks you down if it touches you. On Easy the warning is longest (1.5s, against 1.15s on Normal and 1s on Hard) and the charge slowest and shortest (13m, against 17m and 20m).
- Make it miss, or jump over it with 1.8m to spare, and MOOSE DODGED pays 300 points. A throw that hits it, or lands within 5m, sends it off. Either way it trots away and does not come back.
- It does not charge a rider who is down, has only just got up, is held or has a sled in tow, nor with the Sasquatch in the red.

**Owls:**
- One is due about every 700m, brown and snow owls by turns, the first 520-800m down. Brown owls sit on trees, snow owls on stumps, logs, stones or a small mound of snow, and only snow owls live in the boulder field.
- They follow you with their whole head, blink, and glide off low when you come within about 15m, when a throw lands within 6m, or when the Sasquatch comes near. They pay nothing.

**Spotting:** The first time a kind of animal is in plain view for 0.4 seconds, near enough and with nothing in the way, a line says so (SNOW OWL SPOTTED 5 OF 8). Riding down a bear, flushing a hidden fox or being warned off by a moose counts too. There are eight kinds: birds, elk, snow fox, bear, rabbit, moose, brown owl and snow owl. The list is kept over all your runs, with your save and your account. The bear comes only in Standard runs.

**The Bear:**

In Standard runs a bear waits ahead of you. The first is due once you are 1.5-2.5km down, then one every 2.5-4km, at most three on the mountain and none after 7.4km. From then on there is one a course cycle, near the top of the tree line. A bear is put off for 200m while the Sasquatch is within 400m of you, while you are down, or while another bear is still out. It is round and brown, about 1.1m at the shoulder, with a pale muzzle and a bare neck.

- **Finding it:** It waits with its nose in the snow, sniffing, just past where the fog hides things (120-335m ahead) and within 30m of your line, facing down the slope. It startles when you come within 85m of it, once it has been in view for 3 seconds while nearer than its escape distance (below), or when a throw hits it: it rears up with a roar for half a second, then runs. The HUD announces BEAR! ("Ride it down. A throw trips it.") and the bear meter comes up.
- **The chase:** It runs down the slope, weaving a little, keeping to a groomed run when one is near, steering round trees and flying off lips. Its weave dies away as you close from 40m to 30m, and nearer than that it stops weaving (it still keeps to a groomed run and steers round trees). Its speed depends on how far ahead of you it is, always a little slower than a tuck at top speed (120 km/h), and it eases from one speed to the next. These are speeds as your speedometer would show them: it goes over the snow the way your board does, so the slope slows it just as it slows you, and on any slope, whichever way it angles, it stays that much slower than a top-speed tuck on its line:

| How far ahead of you it is | Its speed |
|----------------------------|-----------|
| More than 120m | 96 km/h (80% of a top-speed tuck) |
| 30-120m | 108 km/h (90%) |
| Less than 30m | 115 km/h (96%) |
| Any distance, while you are down | 108 km/h (90%) |

At these speeds it drops onto its belly and toboggans, on any slope; it gallops only while it gets going, after a stumble and when it leaves.

- **Catching it:** Ride into it: within 3.5m of it across the snow and no more than 2.5m above or below it, even while it rears or stumbles, but not while you are down. Only a line close to perfect closes the gap on its own: a tuck held at top speed gains on it slowly (from a startle at 85m, about half a minute of the 45 seconds a chase can last), while a run that averages 100 km/h never catches it. Throws make the difference: a throw aimed at it leads it over the snow the way it runs, and once you are within 30m it stops weaving, so such a throw lands unless the bear changes course or pace while the throw is on its way (it swerves round a tree, swings onto a groomed run, flies off a lip, or speeds up in the half second after you close within 30m) or has dropped so far past a brow that the throw passes over it. A snowball or pellet that hits the running bear trips it for 0.6s, with stars circling its head: it keeps half its speed at once and slows further, and a stumble while it sprints gives a rider in a full tuck some 20-30m. It shrugs off hits in its first 2 seconds of running and for 4 seconds after each stumble (they only knock snow off its fur). Throwing whenever a throw can trip it, a rider holding 110 km/h needs about one to four stumbles, and one holding 100 km/h two to eight.
- **The tag:** It pays 2,000 points once (they pop up over it in honey, with TAGGED! in white), straight into the trick score like a target, and the HUD announces BEAR TAGGED! +2,000. The rider cheers, the controller gives a short rumble, and the bear tumbles head over heels into the snow, sits a moment and lumbers off, leaving a hollow where it fell. It wears a tracking collar from then on: an orange band that glows a little, with a box and a stub of aerial.
- **Getting away:** Without a tag the chase ends when the Sasquatch comes within 150m of the bear (it flees off your line), when the bear reaches the end of its stretch of snow (8.7km on the mountain), when you go more than 10m past it, when it gets further ahead than the fog lets you see (its escape distance, 140-200m), or after 45 seconds of running. The meter reads BEAR GOT AWAY for 1.5s while its bar drains, and the bear lopes off and is gone.
- **On the HUD:** The bear meter sits at the top of the screen, just under the Sasquatch chase meter: BEAR, then a honey bar that fills as you close in (empty at the escape distance, full at the tag), then the distance to the bear in metres. While a throw has it down it reads BEAR STUMBLED in ice blue. A line about the bear never covers one about the Sasquatch (SASQUATCH! or WIPEOUT! during the chase); it is dropped instead. The first time a bear runs from you, a one-time hint follows 3 seconds after BEAR!: "Catch the bear: ride into it - a throw makes it stumble" (not if you have already tagged one). It is only up while that chase is on: a tag or a getaway takes it down, and if the chase is over before the hint is due, it waits for the next bear. The results screen says "Tagged a bear!" (or how many) under the leaderboard rank.

### Voices & Sound

All of it is synthesized at runtime like the rest of the game's sound (see [Audio](#audio)).

**The rider's voice:** The rider says a few things during a run, in the voice of the outfit being worn. There is one mouth: a line cuts off only a line that matters less, and after the scream down a crevasse there is nothing more to say until the next run.

| Line | When |
|------|------|
| Small cheer | A trick landed (not a plain jump), or a grind worth 1,000 points or more |
| Big cheer | A trick worth 3,000 points or more, a combo of 3 or more, a grind worth 3,000 points or more, or tagging a bear |
| Gasp | A second after the Sasquatch's entrance roar, and when it first comes within 150m (again only once it has dropped back beyond 300m) |
| Yelp | Every 4.5s while the Sasquatch is within 50m, but not while it is dazed |
| Oof | A wipeout; a cheer that was still waiting is dropped |
| Phew | You daze the Sasquatch within 120m of you |
| Scream | You fall into a crevasse |

Cheers come just after the trick's sting, no more often than every 2.5s; the cheer for tagging a bear comes even straight after another.

| Outfit | Voice | Small cheer | Big cheer |
|--------|-------|-------------|-----------|
| Classic | Neutral | "Yeah!" | "Woo-hoo!" |
| Toy Soldier | Deep and gruff, its own barks through a toy speaker; each plastic colour a little higher or lower | "Hup!" | "Hoo-ah!" |
| Spiky Merc | A little low | "Hyah!" | "Woo-hoo!" |
| Snow Bunny | High and squeaky | A squeaky toy | "Woo-hoo!" |
| Lost Hiker | A little high | "Yeah!" | A yodelled "Yoo-hoo!" |
| Neon Rad | High | "Yeah!" | A breathy "Whooo!" sliding up |
| Yule Grump | Low and grudging | "Yeah!" | "Woo-hoo!" |
| Scrooge | Thin and sharp | "Yeah!" | "Woo-hoo!" |

The gasp, yelp, oof, phew and scream are the same lines for everyone, said at each outfit's pitch. The voices are more than a semitone apart whatever the toy colour, so even those tell the outfits apart.

**The other riders' voices:** They babble rather than speak (the business mogul too, in a voice of his own, with a shout of his own as he is mugged): a burst of gibberish under each speech bubble, in a low or a high voice at one of eight pitches (some characters share one), in the mood's tune (chatter rises then falls, a cheer climbs and holds its last word, an angry line is high, flat and bitten off, a scared one is fast and trembling and rises to a squeak). The voice comes from the rider and moves with it, carries about 90m, and two never babble over each other: a voice within 0.6s of the last is left out.

**The toys:**
- **Throwing:** A whoosh of the arm for a snowball and a plastic pop for a pellet. A snowball bursts with a soft crump and a puff of powder; a pellet ticks off whatever it hits. Bringing the crosshair up clicks like a toy scope, and changing view is a soft swoosh.
- **Targets:** A balloon pops; a snowman goes over with a toy slide whistle, lands and bounces its head; a warning sign clangs and rings on its post; a wooden sign knocks; a Christmas tree's lights fizz, the bulbs pop and the power sags away. The points pop with a rising two-note sound, and hits within 2s of each other climb in pitch, keeping to the music's key, like the coins.
- **The Sasquatch:** A daze is a bonk, a wobbly groan and cartoon birdies circling, from where it stands. It makes no footfalls or snarls while dazed, and no snarl for 2.5s after the hit.
- **Other riders:** An edge swish and a spray of snow when one carves past within 6.5m.
- **The glacier:** The board's scrape on ice; a creak through the ice near a crevasse; the fall (the ice giving way, rushing air, a cartoon falling whistle and scrapes off the walls, echoing), with the rider's scream over it; at the bottom a deep crunch, shards settling, a squashed squeak, then silence. The ride's loops cut out as you drop, the Sasquatch's breathing fades out, the music sinks away and stops at the bottom, and no game-over sting follows.
- **The frozen lake:** Thin ice groans, cracks and gives way with a splash. Skates scrape, sticks tap, the puck knocks and a horn blows for a goal; curling stones rumble over the ice and clack together, with the brooms swishing in front.
- **The snow bike and the belts:** A bell as you set off, a clatter in a wipeout, and the hum of a snow belt as you near it.

**The animals:** They call only during a run, and not once you have fallen into a crevasse.
- **Birds:** A burst of wings and alarm chirps as a flock takes off, following it into the air.
- **Elk:** A snort as a herd looks up, and about one time in three the bull bugles a moment later (no more than once every 20s), heard 400m away. Hooves drum as a herd scatters.
- **Snow foxes:** Two quick yips when one sees you and when it bolts, and a soft fwump of powder once it has lain down to hide.
- **Rabbits:** A thump of a hind foot and a patter as they dash off, and the soft fwump of the dive.
- **Moose:** A deep snort with two stamps of a forefoot as it warns you, few and heavy hooves as it charges or leaves, and a thump when it hits.
- **Owls:** A brown owl's soft hoot now and then, more often in the dark. An owl leaving is all but silent.
- **The bear:** A short roar as it rears (heard 420m away), then huffing breath while it runs, faster and louder the closer you get. A stumble is a bonk, a comic "oof", its belly hitting the snow and a short skid; a tag is a growl, with the rider's big cheer; a bear that gets away gives a last huff. The bear has a voice of its own rather than one of the eight shared by the other sounds on the slope.

Sounds from things on the slope come from where they happen: full volume within a few metres, fading to nothing 55-120m away (a clanging sign and the ice's creak carry furthest; the Sasquatch's daze carries to 420m), up to eight at once (a ninth cuts off the oldest). The animals' calls fade out 40-170m away (an owl's wings at 26m), except the bear's growl, stumble and roar (200-420m) and the bull's bugle (400m). A sound is not restarted within its own short gap (a few hundredths of a second for hits), so a volley does not stack into one blast.

## Trick System

### Complete Trick List

**Spins (the left stick, A/D, or mouse X in the air):**

| Trick | Rotation | Points | Min Airtime |
|-------|----------|--------|-------------|
| 180 | Half rotation | 500 | 0.5s |
| 360 | Full rotation | 1,500 | 1.0s |
| 540 | 1.5 rotations | 3,000 | 1.5s |
| 720 | 2 rotations | 5,000 | 2.0s |
| 900 | 2.5 rotations | 8,000 | 2.5s |
| 1080 | 3 rotations | 12,000 | 3.0s |

Any air can spin, a jump's or not (see [Jump Mechanics](#jump-mechanics)). The body turns at 270° a second: 0.67s for a 180, 1.33s for a 360 (210° a second on a snow bike). A spin's tier is its half turns, 135° or more counting as a 180, and it pays the best tier its airtime met: a 540 with 1.2s of air pays a 360 rather than nothing. A steer pushed with the jump's release, or up to 0.3s before the take-off (0.1s off a rail, where it is your balance), spins at once; one held for longer has to be let go first, and on a desktop mouse X spins as a rate per second, so it feels the same at any frame rate; on the snow it still looks round. Land half a turn round and you ride away switch. A wipeout in the air pays nothing.

**Grabs (1-4 Keys or D-Pad):**

Grab points are based on timing—waiting longer before initiating the grab scores higher:

| Trick | Input | Description |
|-------|-------|-------------|
| Nose Grab | 1 / D-Up | Grab front of board |
| Indy Grab | 2 / D-Right | Grab toe edge, between bindings |
| Melon Grab | 3 / D-Left | Grab heel edge, between bindings |
| Stalefish | 4 / D-Down | Grab heel edge, behind back foot |

On a snow bike the same four are:

| Trick | Input | Description |
|-------|-------|-------------|
| Ski Grab | 1 / D-Up | A hand down to the front ski |
| Seat Grab | 2 / D-Right | A hand behind you on the seat |
| No Hands | 3 / D-Left | Both hands off the bar |
| Flyer | 4 / D-Down | Stretched out flat behind the bike |

They pay the same.

**Grab Timing Points:**

| Grab Start | Points | Difficulty |
|------------|--------|------------|
| 0-0.3s into air | 150 | Easy (panic grab) |
| 0.3-0.6s into air | 300 | Standard |
| 0.6-1.0s into air | 450 | Skilled |
| 1.0s+ into air | 600 | Expert (late grab) |

**Grab Hold Bonus:** +50 points per 0.5s held (max 2s hold = +200 bonus)

**Flips (stick up/down or W/S in the air):** Any air will do, not just a ramp's. A fresh push turns you at 300° a second (1.25s for one flip, 2.45s for two; 260° on a snow bike); hold it to keep turning, and let go and the flip finishes at the next upright. W and S also tuck and brake, so one held for longer than 0.3s as the board leaves the snow has to be let go and pressed again. One pushed together with the jump's release, or while the jump waits for a ramp's lip, flips at once. The bumpers' rodeos follow the same rule.

| Trick | Points |
|-------|--------|
| Front Flip, Back Flip | 2,000 |
| Double Front Flip, Double Back Flip | 5,000 |
| Triple | 9,000 |
| Each one after that | 2,000 plus 1,000 for every flip before it |

Only whole turns count, and each one does. Land part-way round and see [Landings](#landings).

**Rodeos (hold a bumper, or Q/E, in the air):** An off-axis flip, a little slower than a plain one, that spins one whole turn for every flip: RB or E goes backside, LB or Q frontside. The stick adds nothing to it. It finishes upright on a whole half turn, and near the snow it hurries just enough to come round if it can.

| Trick | Points |
|-------|--------|
| Rodeo 360 | 3,500 |
| Double Rodeo 720 | 8,000 |

A rodeo pays its flips plus 750 for each half turn, and counts as a flip with a spin for the style bonus (x2, or x3 with a grab).

### Landings

Every landing is judged on two angles, and the worse one decides: how far the board is off your line of travel (switch counts as straight) and how far your body is off upright (`LandingJudge`).

| Landing | Within | Points | What happens |
|---------|--------|--------|--------------|
| **STOMPED!** | 10° | x1.25 and +750 | A short boost: +6 km/h at once and 8% more top speed for 1.5s |
| Clean | 25° | Full, +500 | You ride away |
| **SKETCHY** | 45° | x0.6 | You lose 15% of your speed and sway for 0.8s |
| **BAIL** | Beyond | Nothing | You were still turning: a wipeout, and the combo is gone. The popup says what went wrong: UPSIDE DOWN, UNDER-TURNED, OVER-TURNED, SPIN CUT SHORT, OVER-SPUN or SIDEWAYS. Not on Easy |

A plain jump with no trick in it gets no bonus and no boost. A snow bike is more forgiving: clean is within 32° and sketchy within 55°.

**SMOOTH:** Keep turning through a jump and it pays a quarter more before the landing's grade (`StyleMeter`). The air has to last 0.8s or more, you have to be turning for at least 70% of it without a stop (the last 0.3s is free), and the landing has to be clean or stomped. One flip alone earns nothing extra: do two, or add a spin of a half turn or more.

**On Easy** a trick is always landed (`LandingSettle`). In the last moments before the snow the rider is turned upright and onto the nearest half turn: half a flip or more counts as a flip, and a quarter turn or more as a 180. No landing wrecks, slows or sways you, and one you had straight by yourself is still a stomp.

### Combo System

**Chain Rules:**
- A link needs a real trick: a spin, a flip, a rodeo, a grab, or a completed grind of 9m or more. Take off again, or be on a rail, within 1 second of the last one and the next adds a link
- A plain jump pays its points at x1. It never starts, extends or refreshes a combo
- The same move twice in a row pays and keeps the combo alive, but adds no link. Another grab, or the flip the other way, is still the same move
- The combo resets on a crash, or after more than 1 second on the snow. On a rail it waits, and the second starts afresh when you leave it

**Combo Multipliers:**

| Chain Length | Multiplier |
|--------------|------------|
| 1 trick | x1 |
| 2 tricks | x1.5 |
| 3 tricks | x2 |
| 4 tricks | x2.5 |
| 5+ tricks | x3 (max) |

**Repetition Penalty:**

Doing the same move over and over pays less and less. The game remembers your last 8 tricks and grinds of the run, whether the combo went on or not, and marks down the whole trick, landing bonus and all:

| Same Move among the Last 8 | You Get |
|----------------------------|---------|
| None or one | 100% |
| Two | 50% |
| Three | 25% |
| Four or more | 10% |

*A move is the spin's size, the number of flips and whether it was a rodeo. Which way a flip goes and which grab you hold do not matter, grabs alone are all one move, and grinds go by the kind of rail (the park's boxes are one kind). A grind too short for a link counts among the last 8 as well. A trick that starts a new combo never pays under 50%. The popup says AGAIN when a trick is marked down.*

**Landing Bonus:** +500 for a clean landing, or +750 and x1.25 for a stomped one (see [Landings](#landings)).

**Style Bonuses:**

| Condition | Bonus |
|-----------|-------|
| Spin + Grab same jump | x1.5 to that trick |
| Flip + Spin same jump | x2 to that trick |
| Flip + Spin + Grab | x3 to that trick |
| SMOOTH: turning for at least 70% of an air of 0.8s or more, without a stop, and landed clean or stomped (see [Landings](#landings)) | x1.25 on the trick |

## Scoring System

- **Primary: Distance** – Real-time km counter. High score = farthest run.
- **Trick Score** – Separate total/this-run counter.
- **Targets** – Snowmen, signs, balloons and Christmas trees pay 100-300 points once each, every daze of the Sasquatch pays 500, mugging the business mogul 1,000 and tagging a bear 2,000, straight into the trick score (see [Throwing & Targets](#throwing--targets) and [Wildlife](#wildlife)). Slalom gates, hops over traffic and lift chairs, close calls and gaps threaded in the rockfall, perfect pops, jump gaps (250-600, see [Jump Gaps](#jump-gaps)), a moose that charged and missed (300), a game of curling (300-1,500), a ride through the hockey game (250), a goal in it (500), shaking off the Sasquatch, and every 10km of the run (2,000 points) pay the same way. The combo, Golden Board and coin multipliers do not apply to them, and they do not count as tricks landed.
- **Grinds** – By the metre or the second (see [Rails & Grinds](#rails--grinds)), with +1,000 for riding a whole long rail and +2,500 for a whole 250m one. A grind of 9m or more is multiplied by the combo, over its first 60m.

| Trick Type | Base Points |
|------------|-------------|
| Basic Jump (no trick) | 100 |
| Single Spin (180-360) | 500-1,500 |
| Big Spin (540+) | 3,000-12,000 |
| Grab (timing-based) | 150-600 (+hold bonus) |
| Flip or rodeo | 2,000 and up |

Every trick, and every completed grind of 9m or more, is multiplied by the combo's x1, x1.5, x2, x2.5 or x3, by how many are linked (see [Combo System](#combo-system)). A plain jump always pays at x1.

**Total Run Score:** Distance in km x (1 + Tricks/10000) x the run's multipliers x 1,000, shown as a whole number – Encourages style without sacrificing survival.

**Multipliers:**
- **No-Crash Streak:** +0.1 for every whole km of the run's longest stretch without a wipeout, up to x2.0 at 10 km (3.5 km clean is x1.3). It is the longest stretch that counts, not the last one, so the wipeout that lets the Sasquatch catch you does not cost you the bonus.
- **Speed:** x1.5 if the run averaged 100 km/h or more down the mountain (distance over time on the board). Runs shorter than 1 km do not count.
- **10 Coins:** from the 10th coin of a run, trick and grind points are doubled for the rest of that run (x4 while a Golden Board is also active). Coins you spend still count toward it. The HUD announces it, and the trick score's caption shows the multiplier in force.

The streak and speed multipliers apply to the total at the end of the run; the results screen lists the ones that applied on its Bonus line. It reads, for example, "x2 no-crash  x1.5 speed".

## Powerups & Collectibles

**Spawn Rates:**

| Distance | Powerup Chance | Coin Density |
|----------|----------------|--------------|
| 0-2km | Every 200m | 10 per 100m |
| 2-5km | Every 300m | 8 per 100m |
| 5km+ | Every 500m | 5 per 100m |

- **Golden Board:** x2 trick and grind points (10s duration).
- **Nitro Tuck:** Raises the top speed to 170 km/h for 5s (180 km/h at most with the gold skis), easing it back to 120 km/h over the last 1.5s; the board sheds the extra speed at 10 km/h a second from the start of that ease, settling about 3.5s after Nitro ends (5s after it starts easing back).
- **Gold Skis:** Won from the business mogul by the first mug of a run (see [The Moguls](#the-moguls)): 8% more top and cruise speed for the rest of the run, with a GOLD SKIS tag in the speed panel.
- **Repellent Cloud:** Sasquatch slows 50% (5s duration). Does not stack.
- **Coins:** 50 trick pts each. They float 0.5m over the snow as it is drawn, moguls included (powerups 1.5m), and in the couloir and the tree line they run as trails of 8 coins 10m apart, with trails of their own in the boulder field, the lake, the cliffs, the trick park and the lodge, and through the arches among the rocks (see [The Course](#the-course)). The HUD shows the coins you hold; 100 of them buy a coffee in [the Alpine Lodge](#the-alpine-lodge). During active combo, coins within 5m are magnetically pulled toward you. The 10th coin of a run doubles trick and grind points for the rest of it (see [Scoring System](#scoring-system)). Coins you still hold when a run ends are saved up toward a snow bike (see [Snow Bikes](#snow-bikes)).
- **Placement:** The powerups and the coin lines laid ahead of the rider (`PowerupSpawner`) are never placed over a crevasse or within 6m of one, inside the solid parts of a cabin or lodge, or within 1.5m of a tree or rock. In the sections with ground of their own they keep to the lanes that are clear to ride. A blocked powerup, or a whole coin line, steps sideways by 8m, 16m or 24m to either side to clear it. A powerup that still cannot clear is left out, and so is any coin of a line that is still blocked.

## Game Modes

Pick the mode on the title screen (A/D on the mode row). Locked modes are shown with the distance that unlocks them.

### Difficulty

EASY, NORMAL and HARD stand beside DROP IN on the title screen. A/D goes across to it, then A/D, Enter or Space steps through them and W/S leaves it. With a mouse or a finger, its left side steps back and its right side on. The choice is remembered, and RESTART and RIDE AGAIN keep it.

| | Easy | Normal | Hard |
|---|------|--------|------|
| Tricks | Always landed. What you meet in the air only brushes you (see [Landings](#landings)) | Land them straight | Land them straight |
| The Sasquatch's pace | A tenth slower, and it comes more slowly at a rider who is down. Stay up, keep moving and do not brake, and it only comes and goes behind you | See [Sasquatch Chase](#sasquatch-chase) | Faster from far back, and it eases off only once it is within 170m of you (300m on Normal) |
| Drops in at 5km | 600m behind | 600m behind | 400m behind |
| Settles behind a fast rider | Further back | About 450m | About 200m |
| Gives up after 10 minutes | Yes, but the time it hangs back behind a rider who just rides along does not count | Yes | Never. More than 1,000m clear still shakes it off |
| The next one | 1-2 minutes after an escape, 1 minute after it gave up, 450-600m behind | The same | 30-60s later, 300-400m behind |
| After the lodge | 450-600m behind | 450-600m behind | 250-300m behind |
| Rocks at once in the couloir | Three at most | 3-7 | One more |
| On a rail | Leans slowly; a push now and then holds it | A lean feeds itself (see [Rails & Grinds](#rails--grinds)) | Leans faster, and a bad fall is a wipeout |
| Straight into a fence or a rail's side | Wrecks over 55 km/h | Over 40 km/h | Over 35 km/h |
| Thin ice holds from | 25 km/h | 40 km/h | 50 km/h |
| Hitting a skater wrecks you from | 45 km/h | 35 km/h | 28 km/h |
| A moose | Warns for 1.5s, charges 13m | 1.15s, 17m | 1s, 20m |
| A jump gap forgives | 2m | 1m | 0.5m |
| A landing past a jump gap asks for | a touch, its bank counts | 3m | 8m |
| Curling | A slow bar, and your stone's stop is shown | A quicker bar, the stop still shown | A fast bar, no stop shown, a Keeper who seldom misses |
| Storm Mode's wind | A light hand holds it | You have to steer against it | More than half your steering in a gust |

Your longest run, best trick score and top runs are kept for each difficulty, and what you had before there were difficulties counts as Normal's. Unlocks count your best on any of them. The HUD, the pause page, the results and the coffee bar's receipt name Easy or Hard; Normal is not named.

### Standard Mode
The default endless run experience. Survive as long as possible, rack up distance, and escape the Sasquatch. It has a bear to chase (see [Wildlife](#wildlife)) and rockfall in the couloir (see [The Couloir](#the-couloir)). The course, its banners and the business mogul come in every mode.

### Avalanche Mode (15km unlock)
Everything in Standard except the bear, the moose and the couloir's rockfall, plus boulders rolling down the mountain from behind you.

- From 0.4km, waves of 1-3 boulders come down every 4.5-9.5 seconds (faster and bigger the further you get, full strength by 8km)
- Each wave is sent from 75m uphill and gains on you at a fixed 16-22 m/s whatever you do, so it arrives 3.5-4.5 seconds after its warning: an alarm sounds, a rumble builds, and a BOULDER alarm shows on the side of the screen each one will pass. When one is coming down your own line, both sides read BEHIND YOU with arrows pointing the ways out. A boulder on each side shows two BOULDER alarms: the gap between them is the place to be
- Every boulder holds a straight line down the slope. A wave always leaves at least 5m of clear snow between its boulders, so there is always somewhere to go
- Get hit by a boulder and you wipe out like any other crash, with the Sasquatch or the wall of snow still coming. One that misses by less than 2.5m pays a +300 Close Call; being high enough in the air for one to pass under you pays a +2,500 Boulder Hop. Both add to the trick score without counting as tricks landed
- Boulders flatten the trees in their path, then roll on ahead of you. One that runs into a crag breaks on it
- Each boulder brings one to three smaller rocks down in its own track. They keep inside the width it sweeps and cannot hit you
- None comes into the Alpine Lodge: the waves stop as you ride in at the doors and start again about 3 seconds after you leave
- **The wall of snow:** On Easy the Sasquatch hunts you as in Standard. On Normal and Hard a wall of snow comes down after you in its place, right across the slope, from 5km on. You cannot shake it off: it is never more than 500m behind on Normal and 300m on Hard. Look back to see it
- As it gets near, the air fills with fog, heavy snow and blown powder, and snowballs bounce past you. They do no harm, and with the wall right behind you no more boulders are sent
- It waits while you are in a building, a tunnel, under the river's ice or down a crevasse
- If it catches you the run ends with you half buried in the snow, waving. Stay on that screen and the ski patrol skis down and starts to dig you out. Any key brings the results

### Storm Mode (20km unlock)
Everything in Standard except the bear and the couloir's rockfall, in a blizzard.

- Visibility is capped at 50m, the light is flat and grey, and the snowfall is heavy
- A steady wind blows across the slope between the gusts too. It pushes you sideways and turns the nose of the board, so you have to steer against it. Arrows beside STORM MODE on the HUD show which way it pushes and how hard, and the first time a line says which way to steer
- Gusts come on top: 4-8 seconds without one, then a GUST COMING warning (with a rising whoosh) on the side you are about to be pushed toward, then 3-5 seconds of hard wind. After two or three gusts the wind dies down and comes back from the other side
- How hard it blows goes by the difficulty. It starts at three quarters of these and reaches them by 8km:

| | Easy | Normal | Hard |
|---|------|--------|------|
| Steady push, and at the height of a gust | 1.2 and 4 m/s | 2.5 and 8 m/s | 3.5 and 10 m/s |
| Steering it takes to hold straight, steady and in a gust | 10% and 22% | 22% and 46% | 30% and 60% |
| The furthest it turns a board let go | 20° | 40° | 50° |

- Tuck and it has less to push on (80%), carve deep and you can lean on it (half), brake and it is less still (40%). In the air it pushes at 60% and does not turn you. On a rail only the gusts matter, and they lean on your balance instead, except on Easy, and a rider who is down is barely moved
- Walls and trees shelter you: the wind is weaker in the town and the couloir, and a little weaker on the glacier, in the tree line and in the trick park
- The first 3 seconds of a run are still, and the wind builds over the next 5
- In the cliff section no gust starts from 120m above a lip until you have landed below it, and one already blowing drops to a fifth of its strength. No wind reaches you inside the Alpine Lodge

### Dogsled Race

Four teams of huskies line up at the head of an ice river and race down the whole mountain. Every ice river you come back to is a lap, once round all the sections of the course (about 15.7km). It is not on the title from the start: how you come by a team is for you to find out.

- **The start:** Your team waits in its column at the gate beside three rivals: Juniper Quill, Bram Thistle and Pip Larkspur. READY, SET, MUSH!
- **The way:** Pairs of orange and blue wands mark it. It runs along the river's bank, over the lake, down a gully of the couloir, between the trees, through the cliffs, the lodge and the towns, and it keeps clear of rails, walls and thin ice
- **Riding a sled:** The team pulls away from a stand and keeps going on the flat. Crouch to go faster (up to about 80 km/h), brake before the tight places, and turn early: the back swings out in a bend. It hops, but it does no tricks. The view is always from behind
- **The HUD:** Your place, the lap clock, your best lap, the split at every part of the mountain and how far off the nearest team is
- **Prizes:** 40, 25, 15 or 5 coins for each lap by your place. The rivals get quicker with every lap, tangle their lines now and then, and go round you if you stop
- **Race day:** No cars in the streets, no stalls, games or snowball fights on the way, the shops keep their signs in, and no Sasquatch comes
- The best lap is kept for each difficulty. A race that is cut off goes on in the same lap with the same times

### Ski Rescue

Hurt skiers are waiting down the mountain, and you have the sled. It is open from the start.

- **Find them:** Follow the orange smoke. The HUD shows the way (SKIER 320 m) with an arrow to the side they are on. Ride by within 6m, at any speed, and the sled is hooked on; there is no button to press
- **Bring them in:** Ride over the line of flags, anywhere across the hill, by the patrol's hut or in front of the Alpine Lodge. LODGE 840 m counts it down and a TO LODGE bar fills. Then find the next one
- **The sled:** It follows your own path 4.6m behind on a rope, and your top speed is 90% while you tow. The view goes behind the rider for the tow; the view button still works
- **Missed one?** They wait 400m further down. Where too little of the way is left for that, it is on to the next skier
- **The frozen lake:** Nobody waits out on the ice, though a tow can cross it. With a skier aboard thin ice is as kind as on Easy, but going through it ends the rescue like any wipeout. The curling waits until you are free
- **Do not wreck:** A wipeout with a skier on the sled ends the run ("340 m SHORT OF THE LODGE"). Without one it only costs time
- **Score:** 1,000 for each skier brought in, and up to 1,000 more for how far the last one got. Three brought in and a fourth lost 340m short on a 2,000m tow make 3,830. The best is kept for each difficulty (BEST 3 SAVED)
- **Difficulty:** On Easy a trick cannot make you wreck, so it cannot hurt your patient. No Sasquatch comes on Easy or Normal. On Hard it does, and rocks fall in the couloir
- It counts toward no other best, no unlock and no leaderboard, and not toward the distance, night or mode achievements. It has one of its own, Safe Hands

## Game Over & Progression

**Defeat:** The Sasquatch reaches you → the view goes to a spot in front of it, and for 2.5 seconds you see it lunge, roar and sit down to its meal under the word SQUATCHED!. Then the results screen fades in; after the first 0.6 seconds any key, click or tap brings it at once. Every other ending shows its results at once. Fall into a crevasse on the glacier and the run ends in the dark at the bottom ("SQUASHED!", see [The Glacier](#the-glacier)). In Ski Rescue a wipeout with a skier on the sled ends the run (see [Ski Rescue](#ski-rescue)). Ending the run from the pause menu shows the same screen ("RUN OVER"); restarting or quitting mid-run still banks the distance.

**Back to the menu:** MENU on the results screen takes the rider back to the top of the mountain, so the title screen always sits over the start line at dawn, the same view the game boots into. The finished run is not recorded a second time, and the powerups and coin lines spawned for it are removed.

**The results screen shows:** distance, trick score, tricks landed (in the air; grinds have a line of their own), best combo, targets hit and the points they paid (only when there were any), top speed, coins (and whether the coin bonus kicked in), time, the score multipliers that applied and the total score; whether it was a new best distance or trick score on its difficulty (with the previous best); the run's rank among the difficulty's top runs; in Ski Rescue the skiers brought in, the rescue score and the best one; how many bears it tagged and how many times it mugged the business mogul (only when there were any); anything it unlocked; and the achievements earned along the way (up to four, one fewer for each bear or mug line, never fewer than two).

**Unlocks (local/savefile):** everything here follows your best distance, on any difficulty. The snow bike is bought with saved-up coins instead (see [Snow Bikes](#snow-bikes)). Modes are picked on the title screen and the headlamp switches itself on; skins and trails are picked in Settings. Rider outfits and toy colours need no unlocking.

| Distance PB | Unlock |
|-------------|--------|
| 5km | Sasquatch skins: Classic Yeti (white fur), Abominable (blue-grey fur, ice-blue eyes) |
| 10km | Headlamp: comes on by itself at night, 80m of visibility instead of 40m |
| 15km | Board trail: Fire (flames off both edges of the board, and embers) + Avalanche Mode |
| 20km | Board trail: Rainbow (a ribbon of six soft bands that floats over the snow) + Storm Mode |
| 25km | Board trail: Lightning (two forked bolts over charged blue snow, with sparks) |
| 30km | Golden Sasquatch skin (gold fur with a faint glow, amber eyes) |

**Skins and trails:** the SASQUATCH and BOARD TRAIL rows in Settings step through what you have unlocked (A/D, Enter or a click). Locked ones are skipped; the line under the rows says how many you have and the distance that unlocks the next. The choice is saved with the other settings, and the original brown Sasquatch and no trail are always available.

- A skin is the same Sasquatch in another painted coat, with a face colour and eyes to go with it: there are no separate models. It changes as soon as you pick it, from the pause menu too.
- A trail starts under the board while it is on the snow in a run (not in the air, on a rail or box, or during a wipeout) and burns out behind it within a second or so. A jump leaves a gap in it, each run starts with none, and it holds still while the game is paused. You can see through it. By day it covers the snow behind it, and at night it glows as well. Nothing else in the game reacts to it.
  - **Fire** licks up off both edges of the board, higher towards the tail, over a scorched strip of orange, and throws embers: more in a carve
  - **Rainbow** is six soft bands that ripple a little over the snow, with a sheen running back along them and glints
  - **Lightning** changes its shape twelve times a second but hardly its brightness, so the screen never flashes

## Achievements

| Achievement | Description |
|-------------|-------------|
| First Run | Complete your first run |
| 5K Club | Reach 5 kilometers |
| 10K Legend | Reach 10 kilometers |
| 20K Master | Reach 20 kilometers |
| 30K Immortal | Reach 30 kilometers |
| Trick Novice | Land 100 tricks |
| Trick Master | Land 1,000 tricks |
| Combo King | Achieve a 10-trick combo |
| Rail Rider | Grind for 1,000 total meters |
| Night Owl | Ride through the night to dawn with the headlamp |
| Avalanche Survivor | Survive 5km in Avalanche Mode |
| Storm Chaser | Survive 5km in Storm Mode |
| Speed Demon | Reach 135 km/h |
| Close Call | Escape when proximity bar is pulsing red |
| Old Friend | Unlock the Classic Yeti skin |
| Golden Legend | Unlock the Golden Sasquatch |
| You're It! | Ride down a running bear and tag it |
| Bear Tracker | Tag 5 bears |
| Birdwatcher | Flush 25 flocks of birds from the trees |
| Sharp Eyes | Find a snow fox hiding in the snow |
| Hostile Takeover | Mug the business mogul |
| Escape Artist | Get 1,000m clear of the Sasquatch |
| Slalom Ace | Pass all 10 gates of a slalom course |
| Safe Hands | Bring in 3 hurt skiers in one Ski Rescue |
| Sweeping Victory | Win a game of curling on the lake |
| No Wheels Needed | Get the snow bike at the Alpine Lodge |
| End to End | Ride a 250m rail from start to finish |
| You're not Waldo! | Tag the hiker in red and white stripes |
| Snowball Champion | Win a snow gauntlet on the ice river |
| Gone Fishing | Land a fish of 5kg or more on the lake |
| Bullseye! | Hit the middle of the dartboard at the lodge |
| House Champion | Win all three games in one lodge |
| Under the Ice | Ride the ice river's tunnel from its head to its foot |
| Second Chance | Fall off one rail in a mine shaft and land on the other |
| Six Figures | Score 100,000 points in one run |
| Half a Million | Score 500,000 points in one run |
| Snow Millionaire | Score 1,000,000 points in one run |
| Wildlife Spotter | See every kind of animal on the mountain |
| *(hidden)* | One more, for bailing out at the right moment |

Distance achievements unlock as you pass the mark; the rest unlock when their condition is met. A pop-up with a medal says what it was for, then turns over to how many you have and the one to go for next, with how far along it is. The high-score achievements come as the points come in, from anything that scores in the run. Ski Rescue does not count. Runs you end, restart or quit from the pause menu count too. Night Owl unlocks on reaching 15.7km, the next dawn, once the headlamp is unlocked, since the night is the last 5.7km of every 15.7km day. Bear Tracker, Birdwatcher and Wildlife Spotter count over all your runs, and any flock that bursts out of its tree during a run counts, whatever startled it. Sharp Eyes needs a fox whose coat had blended at least halfway into the snow when you flushed it (by riding within its bolt range, or with a throw); one that ran before it could hide, or that the Sasquatch flushed on its own, does not count.

---

## Technical Documentation

### Project Architecture

Shredsquatch uses a modular architecture with assembly definitions for clean dependency management:

```
Assets/
├── Scripts/
│   ├── Core/              # GameManager, GameState, GameSettings, Constants, Cosmetics, the gear (Gear, GearSettings, GearFiles, BoardPicture, PicturePicker), TargetScore, ControlScheme (touch or not), WebPage (the browser page), CourseOrigin and CourseOriginShifter (the world moved back under a long run), RunCounter (what a run counts), FrameRateLimiter, error handling
│   │   └── Logic/         # Engine-free origin steps (CourseOriginMath), the difficulties (Difficulty) and what each mode has (GameModes), the frame rate limit (FrameRateRules) and its counter (FpsMeter), what a picture file says of itself (PictureFile), the news the HUD tells as a line (RideNews), and the snow bike's price and who may buy it (BikeShopRules)
│   ├── Player/            # PlayerController, physics, input, camera and chase view, crash handling, rider body and outfits, the gear's look (GearLook, GearPictures), the swing of the hat, the hair and the cape (HatBounce, HairSwing, RiderCape), the throwing arm's swing (ThrowSwing), the board trails (BoardTrail, TrailFx), CrevasseWatcher, the snow bike (RideSwitcher, BikeRig, BikePose), the thin ice (ThinIceWatcher, ThinIceWater), solid fences (BounceFence), OpenSnow (where a fallen rider can stand), the lodge's rooms and floors (IndoorZone, IndoorWatcher, IndoorFloor), walls to slide along (LodgeWall), decks and roofs to ride (SignedDeck, IceDeck, RoofDeck, RidableTop)
│   │   └── Logic/         # Engine-free board grip on glacier ice (IceGrip), the crevasse warning (CrevasseAhead), the dark down a crevasse (CrevasseDark), the chase view's tilt (ChaseSlope), the wider view on an upright screen (ViewFov), what the touch controls ask of the rider (TouchCommands), the top speed by steepness (BoardSpeed), how high a jump goes by how long it is held (JumpRules), Easy's grazes (AirMercy), the bounce off a car's roof (BounceRules), crest pops (CrestPop), the mouse's spin (MouseSpin) and its travel at any drawing sharpness (MouseTravel), the springs in a hat (HatSpring, HatSwing), the trails' path and painting (TrailPath, TrailPainter, TrailLooks), where a fallen rider gets up (RiderRelocation), the view's widening with speed (SpeedFov), sliding along walls (WallRules), bouncing off fences (BounceFenceRules), what a board and a snow bike can do (RideProfile) and how a bike tumbles (BikeThrow), the push of a snow belt (SnowBeltRules), the way out of a corner (CornerSwing), a fall out of the world (FallGuard) and the way out for a rider who is stuck (IndoorRescue, OutdoorRescue, PacingWatch)
│   ├── Tricks/            # TrickController, TrickData, RailGrindController, GrindSurface
│   │   └── Logic/         # Engine-free spin tiers and trick air (SpinRules), flips (FlipRules), the smooth tricks (StyleMeter), the landings' grades (LandingJudge) and Easy's help with them (LandingSettle), what the last trick was (LastTrick), when a direction was pushed (PressClock, TakeoffPresses), what counts as the same move (TrickMove, MoveMemory), what a trick pays (TrickPay) and a grind (GrindPay), and the balance of a grind, Easy's (GrindBalance) and Normal's and Hard's (GrindTilt)
│   ├── Terrain/           # TerrainGenerator (with its Runs, Props, Glacier, Surface, Height, Forest, GroundItems, Tint, Snow, Crags, Course, Sections, Boulders, Couloir, Cliffs, TrickPark, Lodge, RockFaces, RailLines, Lake, AFrames, Belts, Fences, SnowTunnelLids, SkiJump and JumpGaps parts), TerrainChunk, TerrainFeatures, ParkFeatureBuilder, StructureBuilder, TrickParkBuilder, LodgeBuilder, CoffeeMat, RockFaceBuilder, RailLineBuilder, CouloirSight, NoiseGenerator, FenceSolids, AFrameSolid, ChimneySmoke, the ski jump's solids and its board (SkiJumpBodies, SkiJumpBoard), and the snow belts (SnowBeltDeck, SnowBeltScroller, SnowBeltSolid)
│   │   └── Logic/         # Engine-free course (CourseMap, one table of sections with a part for each one's ground), the sections' layouts (SectionLayouts, BoulderFieldLayout, LakeLayout, LakeDressing, CliffTerraces, CliffSectionLayout, TrickParkLayout, LodgePlan, LodgeLayout), the couloir's walls (CouloirProfile, CouloirFaces), rock steps (CliffStep, StepOutline), the town (TownLayout) and its back alleys (TownAlley), long rails (RailLineLayout, RailLineLooks, LongRailSupers), the solid sides of fences and rails (FenceBoxes), thin ice (ThinIceRules), snow belts (SnowBeltLayout), the tunnels through the couloir's ridges (SnowTunnelThrough, SnowTunnelHood, SnowTunnelLid), the ski jump (SkiJumpLayout, SkiJumpSite) and its board (SkiJumpLog, SkiJumpWords, SkiJumpFont, SkiJumpScreen), the jump gaps (JumpGap, JumpGapLayout, JumpGapLips, JumpGapRules, JumpGapWatch), coin trails (TerrainFeatures.CoinTrails), runs (RunLayout), cliffs (TerrainFeatures.Cliffs), relief (TerrainFeatures.Relief), glacier (GlacierLayout, GlacierMesh), cabins and lodges (StructureLayout), the forest (ForestLayout) and the scattered trees' mix (TreeMix), ground items (GroundItemsLayout), the crags (CragLayout, CragStyle, CragMix), the A-frame cabins (AFrameLayout, AFrameCabin, ChimneySmokeRules), the ground's tint (GroundTint), the snow's patterns (SnowTile), the snow as it is drawn (TerrainSurface) and the neighbouring chunks' prop squares (NeighbourPropSquares)
│   ├── Sasquatch/         # SasquatchAI (with its Indoors part), SasquatchAnimator, SasquatchSkinManager, SweatBonus
│   │   └── Logic/         # Engine-free chase (ChaseCycle, ChaseRules) and each difficulty's numbers for it (ChaseTuning), its steps (SweatSteps), cliffs (SasquatchLeap), gullies (GullyChase) and the wait outside the lodge (LodgeVisit)
│   ├── Toys/              # What throwing, the targets, the other riders and the animals share: IShotTarget, IMovingTarget, ShotInfo, ToyEvents
│   ├── Throwing/          # ProjectileThrower
│   │   └── Logic/         # Engine-free Ballistics, QuickAim, ThrowTrigger, ThrowCharge, ThrowTuning, StunWindow
│   ├── Props/             # PropDirector, PropFactory, and the snowman, sign, balloon and Christmas tree props
│   │   └── Logic/         # Engine-free PropLayout, PropMotion
│   ├── Npc/               # NpcDirector, NpcRider, NpcBodyCache, and the people of the town and the lodge (PeopleDirector, PersonActor, PersonBodyCache)
│   │   └── Logic/         # Engine-free archetypes, lines, line gate, spawn rules, steering, pose and rig, the business mogul's rules (MogulRules), where riders ride in the high country (NpcZones), the ski patrol's rules (PatrolRules), and the people's places, looks, lines and minds (TownPeopleLayout, LodgePeopleLayout, PersonLooks, PersonLines, PersonMind, PersonRules)
│   ├── MiniGames/         # MiniGameDirector (every mini game but the curling), MiniGameCatalog, and a folder each for Darts, Fishing, Toast and Shuffle with its set and art
│   │   └── Logic/         # Engine-free: what a mini game is (IMiniGame), everything round one (MiniGameSession), the pay, the places and the wording; each game's rules lie in its own Logic folder
│   ├── Yukigassen/        # The snow gauntlet (YukigassenDirector, YukigassenField, YukigassenActor, YukigassenWall)
│   │   └── Logic/         # Engine-free layout, game (YukigassenSim), levels, looks, lines, score and pay
│   ├── Sleighs/           # The sleigh rides, the dogsleds and Santa (SleighDirector), a sled team for any sled (DogTeam, DogSledBody, DogTeamMarkers), and in Logic where they go (SleighLayout) and how (SleighPath, SleighDrive, SleighRules)
│   ├── Lake/              # The people on the frozen lake (LakeLifeDirector, LakeActor) and the hockey game (HockeyRink)
│   │   ├── Logic/         # Engine-free skaters (SkatersLayout, SkaterGroup, SkaterRules, SkatePath), hockey (HockeySim, HockeyRules), poses and words (RinkPose, LakeLines) and who is out when (LakeLifeRules)
│   │   └── Curling/       # The game of curling (CurlingDirector, CurlingSet, CurlingKeeperBody), and in its own Logic folder the stones (CurlingSim), the game (CurlingGame), the Keeper, the score and the wording
│   ├── Tracks/            # SnowTrackSystem (every mark in the snow, in one mesh), BoardTracks (the rider's board), SnowDust (the snow in the air)
│   │   └── Logic/         # Engine-free line spacing (TrackPen), mark shapes (TrackProfile), colours and fade (TrackPalette, TrackFade), the ring of segments (TrackRing), footfalls (Footfall) and the snow dust (DustCloud, SnowDustRules)
│   ├── Wildlife/          # WildlifeDirector, WildlifeEvents, WildlifeSpotting, the species (BirdSpecies, ElkSpecies, FoxSpecies, BearSpecies, RabbitSpecies, MooseSpecies, OwlSpecies) and what they place (BirdFlock, ElkHerd, SnowFox, BearActor, RabbitActor, MooseActor, OwlActor), CritterBody, RabbitBody, OwlBody
│   │   └── Logic/         # Engine-free schedules, rules and minds (ElkSchedule, ElkMind, FoxSchedule, FoxBrain, BirdRules, BirdFlight, BirdPerch), the bear's chase and path (BearSchedule, BearChase, BearPath), the rabbits (RabbitSchedule, RabbitBrain, RabbitRules, RabbitPose, RabbitRig), the moose (MooseSchedule, MooseMind, MooseRules, MooseLevel), the owls (OwlSchedule, OwlBrain, OwlFlight, OwlPerch, OwlPose, OwlRig, OwlRules), which kinds have been seen (AnimalKind, SpottingRules, SpottingBook), where on the course they live (WildlifeRange), the four-legged rig and its poses (CritterRig, CritterPose)
│   ├── Powerups/          # PowerupBase, individual powerups, spawner
│   │   └── Logic/         # Engine-free gold skis (GoldSkisState) and speed perks (SpeedPerks)
│   ├── Modes/             # Avalanche (AvalancheSim + AvalancheDirector), Storm (WindModel + StormDirector), the couloir's rockfall (CouloirRockfall), the rocks both show (RollingRockBodies, RockChips), the jump gaps (JumpGapDirector), the ski jump (SkiJumpDirector), Ski Rescue (RescueDirector, RescueSled, RescueSite, RescueHut, RescueFigure, RescueSmoke)
│   │   └── Logic/         # Engine-free rockfall (RockfallSim, RockfallBoulder, RockfallFormation, RockfallLevel, RockTumble), the rocks behind an avalanche's boulders (AvalancheFollowers), the avalanche's wall of snow (AvalancheFront, SnowWall, FrontWeather, SnowballFlight) and its end (BurialScene), Ski Rescue (RescuePlan, RescueRun, SledTow, SledRope, FlareSmoke, RescueEvents) and the wind (WindTuning, WindRider) and its shelter (WindShelter, CliffLull)
│   ├── Town/              # TownFires (the fires in the alleys' barrels)
│   │   └── Logic/         # Engine-free fire (BarrelFire) and the town's news (TrafficEvents)
│   ├── UI/                # HUDController, GameFlowUI (menus), TutorialPrompts, UiFactory, UiCanvasFit, WorldLabels, TouchControls, TouchOverlay, CourseAnnouncer, FpsCounter
│   │   ├── Layout/        # Engine-free screen layouts (HudLayout, MenuLayout, WorldLabelLayout, TouchLayout), sideways and upright (UiFormat), and their solver
│   │   └── Logic/         # Engine-free popup and bubble motion, placement, slots and style; run-end, settings, hint and wildlife wording; the bear meter (BearMeter) and the announcement rule (AnnounceRules); the last trick's row (LastTrickLine), the line for gaps, moose and animals (RideNoteLine) and the achievements' pop-up (UnlockPopup); the touch controls' rules (TouchPad) and wording (TouchText); the section banners (CourseBanner), the mogul's wording (MogulText), the display page's (DisplayText), the count before a ride goes on (CountIn), the pause page's second press (PauseText), the way to go past a danger (HazardText), the gear pages' (GearText), the colour wheel (ColourWheel), how a picture lies on the board (BoardFit), the difficulties' (DifficultyText) and Ski Rescue's (RescueText), the chase meter's gaps (ChaseGaps), the coffee bar's receipt (ReceiptText, ReceiptPrinter), the wind's (WindText) and the results' news (ResultsNews); sprites
│   ├── Audio/             # AudioManager, GameAudioDirector (with its Wildlife part), ToyAudio
│   │   ├── Synth/         # Engine-free synthesis of every sound and music track
│   │   └── Logic/         # Engine-free voices (RiderVoices, RiderMood, NpcVoices), toy sounds (ToyCue, ToySounds), the animals' calls (WildlifeSounds, BearPanting), the lake's sounds (LakeSounds, LakeLifeSounds) and the music's choice and fades (MusicChoice)
│   ├── Progression/       # AchievementManager, LeaderboardManager
│   │   └── Logic/         # Engine-free achievement ids (AchievementId), the animals' achievements (WildlifeAchievements), the mogul's (MogulAchievements), Ski Rescue's (RescueAchievements), the curling's (CurlingAchievements) and the high scores' (HighScoreAchievements), the goals the pop-up names (AchievementGoals), and the top runs' order (LeaderboardRules, LeaderboardEntry)
│   ├── Configuration/     # PrefabRegistry, audio/visual configs
│   ├── Art/               # Engine-free low-poly models: ModelBuilder, ArtLibrary, ArtTextureArt (their textures), SasquatchBodyArt and SasquatchCoat, GroundScatter, RiderBodyArt, RiderGearArt, HatArt, GoggleArt, GloveArt, HairArt, CapeArt, SoftSweep, ClothesArt and ClothesPaint (jackets and pants), BoardArt, BindingArt, BootArt, BoardGraphics (the board's pictures), CragArt, CragFinArt, CragHoodooArt, CragArchArt, CragSplitArt, CragNeedleArt, NpcArt, PropArt, ProjectileArt, CliffArt, CrevasseArt, RunLiningArt, WildlifeArt, BirdArt, ForestArt, OutcropArt, MarginWoodArt, RailFenceArt, CabinArt, LodgeArt, LogRampArt, TreeLineArt, RockFaceArt, RailLineArt, BoulderArt, BoulderCreekArt, BoulderRampArt, CouloirCragArt, CliffFieldArt, TrickParkArt, LodgeHallArt, TownArt, CarArt, CarDeck, RollingRockArt, RescueArt, AFrameArt, SnowBeltArt, SnowBikeArt, RailGateArt, LakeIceArt, LakeMarkArt, LakeShackArt, LakeWaterArt, RinkArt, CurlingArt, RabbitArt, OwlArt, SkiJumpArt, JumpGapArt, EvergreenArt (the blue spruces and the ponderosas), NeedleColours (the needles' picture), SprayPaint and SprayBoards (the sprayed lime and the sprayed boards), HandGrip (the closed hand)
│   ├── Procedural/        # ArtMeshFactory, ArtTextureCache, ModelArt, GroundDetail, SkinnedBodyBuilder, NeedleMaterial, SprayPaintMaterial, ProceduralAssetFactory, mesh generation
│   ├── Rendering/         # EnvironmentController, SkyModel, SkyDome, SkyBackdrop, ViewSurface and ViewSharpness (smooth edges), SoftTrailMaterial and SoftMeshView (what the trails and the dust are drawn with), Snowfall (the falling snow), ShaderManager
│   │   └── Logic/         # Engine-free ambient probe (AmbientGradient), the far mountains, foothills, moon, stars and Milky Way (SkyRanges, SkyFoothills, SkyMoon, SkyStars, SkyMilkyWay), the weather (WeatherRules), how finely the view is drawn (ViewPlan, ViewGuard), the soft shapes of the trails and the dust (SoftAtlas, SoftMesh), the falling snow (SnowKind, SnowfallMix, SnowfallRules, SnowfallAir, FlakeAtlas), the stars over a jump gap (JumpGapSparkle), the day's loop (DayCycle, DayProgress) and its banners (PhaseBanners)
│   └── Editor/            # Editor tools, validators, scene wiring
├── Shaders/               # Custom URP shaders (see Custom Shaders)
├── Prefabs/               # Prefabs with simple collision shapes; `ModelArt` swaps in their code-built model at runtime
├── Scenes/                # GameScene.unity
├── Audio/                 # Music/ and SFX/ placeholder WAVs (silent, unused)
├── Materials/             # 14 materials
├── Input/                 # Input action mappings
├── Plugins/WebGL/         # The browser page's part: WebGLBridge.jslib, PicturePicker.jslib (the file window for a board picture), KeptRun.jslib (the page's own copy of the run), AccountSave.jslib (the save's way to an account) and PadRumble.jslib (the controller's rumble)
└── Settings/              # Project configuration
```

### Assembly Definitions

| Assembly | Purpose |
|----------|---------|
| Shredsquatch | All runtime code (Core, Player, Tricks, Terrain, Sasquatch, Powerups, Modes, UI, Audio, Toys, Throwing, Props, Npc, Tracks, Wildlife, Lifts, Slalom, Town, Lake, Lake.Curling, MiniGames, Sleighs and Yukigassen namespaces) |
| Shredsquatch.Editor | Editor-only tools and utilities |
| Shredsquatch.Tests.PlayMode | Play mode tests |
| Shredsquatch.Tests.Editor | Editor tests |

Runtime code is intentionally a single assembly: the gameplay systems are
tightly interconnected (e.g. GameFeedback is called from Player, Tricks, and
Powerups while itself referencing Player types), so per-feature assemblies
would create circular references. Namespaces still separate the modules.

### Custom Shaders

Most of the world is drawn with URP Lit. These shaders draw the rest:

| Shader | Description |
|--------|-------------|
| SnowGround | The snow on the ground and the glacier's ice: URP Lit's own lighting with grain, glints, ripples and the comb's corduroy laid on by world position, and pale cracks and a glow in the ice |
| SoftTrail | The board trails and the snow dust: soft, see-through shapes that cover what is behind them and can add light at night |
| Snowfall | The falling snow: every flake of the view in one mesh, moved, stretched by speed and lit on the graphics card |
| View | Puts the smooth-edged picture of the view on a browser's screen |

These are written, but nothing in the scene uses them yet:

| Shader | Description |
|--------|-------------|
| SnowSparkle | Sparkle effect on snow, intensity varies with sun angle |
| SnowTracks | Sparkling snow that sinks and darkens where a track map marks it. The marks in the snow are drawn by `SnowTrackSystem` with URP Lit instead |
| SasquatchFur | Fur rendering with eye glow and frost effects |
| CoinGlow | Animated glow effect for collectibles |
| PowerupGlow | Pulsing glow for powerup items |
| AuroraBorealis | Northern lights sky effect for night mode |

`ShaderManager`, which was written to drive them, is not in the scene either.

### Audio

The project ships no recorded audio (the WAV files under `Assets/Audio` are silent placeholders). Everything you hear is synthesized when the game starts by `Shredsquatch.Audio.Synth`, an engine-free DSP library:

- **Effects:** jump, soft and hard landings, wipeout, recovery, near miss, grab, trick stingers, a combo pluck that climbs the pentatonic scale a step per link, grind start/end/fail, coin (climbing through a streak in steps that keep it in the music's key), each powerup, powerup expiry, the tick of a full jump, menu sounds, run start, game over, new best, achievement, the mode hazards, the lake's ice, water, skates, puck and curling stones, the snow bike's bell and clatter, the rabbits' thump and dash, and three glass notes for a jump gap cleared
- **Loops mixed to what the rider is doing:** wind by speed (louder in the air and under Nitro), the board on snow by speed, edge angle and braking (crossfading to a glassy scrape on glacier ice), the grind scrape (duller on boxes), a low rumble for boulders, the storm, a snow belt's hum, and a curling stone's rumble and the brooms
- **The Sasquatch:** an entrance roar that fills the valley, then footfalls, breathing and snarls placed where it is, so it can be heard closing in from behind, plus a heartbeat that speeds up inside 150m. A daze is a bonk, a wobbly groan and circling birdies
- **Voices:** the rider's lines in the voice of the outfit worn, and the other riders' babble under their speech bubbles (see [Voices & Sound](#voices--sound))
- **The animals:** a flock's wings and alarm chirps, the elk's snort, the bull's bugle and the herd's hooves, the fox's yips and the fwump of powder as it hides, and the bear's roar, breathing, growl and huff and the bonk, "oof", thump and skid of its stumble, the moose's snort, hooves and hit, and an owl's hoot and wings. They are placed where the animal is, and the bear has a voice of its own
- **The toys:** throws and hits, each target's reaction, the points pop (climbing through a streak of hits in steps that keep it in the music's key), the other riders' carve-by whoosh, and the glacier's creak, fall and squash. Hits, reactions, whooshes and creaks are placed where they happen and fade out 55-120m away, up to eight at once
- **Music:** a menu theme, four tracks for the parts of the day and a chase track, all in A minor, and a carol for the light show: Morning at dawn (112 BPM), the riding track at midday, Evening at dusk (116 BPM) and Night (96 BPM). The music follows the part of the day the run has reached, so going back up the slope never switches it back. The chase track comes on when the Sasquatch is within 200m, plays for about 40s (longer while it is right behind you) and then gives the day's track at least a minute; it goes off beyond 300m. The day's tracks crossfade over 4s; every other change (into or out of the chase, the menu, a new run) takes 1.5s. Music ducks under the pause menu and stops for the results. A fall into a crevasse sinks it away to nothing, and no game-over sting follows. A loop or a track that falls silent stops at a volume of 0, so it never starts again at a stale level

Clips are generated a few milliseconds per frame behind the title screen: the menu's sounds and theme first, then the loops, the dawn's track (Morning) and the riding track, then the effects (an effect asked for early is rendered on the spot). If a run starts before the dawn's track is ready, the menu theme carries on until it is. The three day tracks add about 0.27s of synthesis while loading, spread over frames, and about 9 MiB of audio memory. Volumes (master, music, effects) are in Settings.

### Key Systems

**GameManager (`Core/GameManager.cs`)**
- Central game controller and state machine
- Handles game states: MainMenu, Playing, Paused, GameOver
- Manages run statistics and progression
- `OnRunStarted` and `OnReturnedToMenu` are the two moments the world goes back to the start line (rider, terrain, camera, pickups); only the first starts a run
- `EndRun` takes the reason the run ended (`RunEndReason`: Caught, Quit, Crevasse or PatientHurt), which the results screen and the sound follow
- `ScoreTarget` pays a hit target's points (and a tagged bear's) into the trick score (only during a run), counts it in the run's stats and raises `OnTargetScored` with what it was and where (`TargetScore`), which the popups, the hit marker, the sounds and the hints listen to
- Playing curling and standing in the bike shop pause the run in the same way as the pause menu, with pages of their own (`AtCurling`)
- `RunStats` counts what a run does by where its points came from (`ScoreSource`); the coins held are the coins collected less the coins spent, and the coin bonus and the lifetime total go by the coins collected
- Singleton pattern for global access

**CourseOrigin and CourseOriginShifter (`Core/`)**
- A long run would carry the rider so far from the world's origin that positions lose their precision, so every 4,096 m of the course the whole world is moved back under the rider, at a quiet moment on the snow (forced by 5,376 m). `CourseOrigin` turns course metres into world metres and back, and tells everything that remembers a place when the world has moved
- The course, the placement rules and the run's distance are all in course metres, so nothing in them knows

**PlayerController (`Player/PlayerController.cs`)**
- Main player orchestrator
- Coordinates SnowboardPhysics, JumpController, CrashHandler
- Works with PlayerInput for control handling
- `SnowboardPhysics` sets the top speed by the grade ridden (`BoardSpeed`, with the gold skis' and Nitro's scales that `PowerupManager` sets through `SetSpeedScale`, from `SpeedPerks`) and pops the board off a crest or a mogul at speed (`CrestPop`). `JumpController` takes a jump's height from how long the button was held (`JumpRules`) and lets one released during a mogul hop or a crest pop wait up to 0.35 s for the touchdown
- As a wipeout ends, before the rider gets up, `StandOnOpenSnow` moves a rider who is not on the mountain's own snow, is within 1.5 m of a solid or is on a couloir wall to the nearest open snow downhill or beside them (`OpenSnow`, `RiderRelocation`: a gully floor in the couloir, a clear line in the tree line), else to the last open snow ridden over. In the lodge `IndoorFloor` finds a clear bit of the same floor or roof instead. A watchdog slides a rider held up for a second on something that is not snow off onto the snow at recovery speed, and others free a rider who gets nowhere for a few seconds (`IndoorRescue` in a building, `OutdoorRescue` and `SnowAhead` on the mountain, both with `PacingWatch` for one who only goes to and fro) and one who has fallen under the snow (`FallGuard`)
- `WallRules` decides what a wall does: on anything marked `LodgeWall` (the lodge, the trick park's fences, the couloir's rock) the rider slides along it, and only more than 40 km/h straight into it is a wipeout. A roof is ridden: it carries `RoofDeck`, and a solid whose top may be landed on carries `RidableTop`. `BounceRules` throws a rider back up off a car's, a van's or a plow's
- `BounceFenceRules` decides what a solid fence or a rail's side does (`BounceFence`, on boxes `FenceBoxes` plans): a bounce along it, a clip over the top or a wipeout, by the speed into it and the difficulty. `SnowBeltRules` is a belt's push
- `RideSwitcher` puts the rider on the board or the snow bike. `RideProfile` holds every number the two differ in, and `BikeRig` and `BikePose` build and pose the bike. Its shop is `BikeMat` in the lodge, with `BikeShopRules`, `BikeShopVisit` and `BikeShopText` for the price, the visit and the words, and `GameFlowUI.Shop` for the page
- `ThinIceWatcher` measures the speed over thin ice against `ThinIceRules`, warns on the HUD and dunks a rider who is too slow (`CrashHandler.Dunk`)
- `IndoorZone` marks the rooms of the lodge: under a low roof the view goes to first person, and the Sasquatch, the boulders and the gusts keep out

**TrickController (`Tricks/TrickController.cs`)**
- Trick execution and combo tracking
- Processes spin/grab/flip inputs
- Marks down the same move among the run's last 8 (`MoveMemory`, `ComboRules.RepeatFactor`) and adds the style bonuses (`TrickPay`), `StyleMeter`'s for a smooth trick among them. `LinkGrind` makes a completed grind a link of the combo
- `Last` (`LastTrick`) and `OnTrickScored` tell the HUD, the ski jump's board and the hints what the last trick was and what it paid; grinds report theirs with `NoteGrind`
- Any air is trick air: off the snow after any launch, or once off it for `SpinRules.AirGrace` (0.12 s). A spin pays the best tier its airtime met (`SpinRules`). The steer spins in the air once a steer held through the take-off is let go, unless it was pushed for the jump (`TakeoffPresses`), and on a desktop the mouse does too, as a rate (`MouseSpin`). `FullSpinAir` is true in a launched air at once and in any other air once it has lasted `SpinRules.SteerAirGrace` (0.2 s); before that the steer turns the rider at the carve rate (`SpinRules.HopSteerShare`) and the mouse looks round, and the touch stick steers. Air spins turn the body at `SpinRate`. On Easy `LandingSettle` brings the rider round before the snow, and `CrashHandler` asks `AirMercy` whether a hit is only a graze

**Gear, GearSettings and GearLook (`Core/`, `Player/`)**
- `Gear` is the engine-free table of the board designs, the hats, the jackets and pants, and their colours; `GearSettings` keeps what was picked, with an event of its own (`Changed`), raised every frame while a colour is dragged
- `GearLook` holds one material for each surface of the gear (both board faces, the edge, boots, bindings, straps, metal, hat, jacket, pants), made once and changed in place, and worn by the ridden rider and the menu's rider alike. So a drag on the colour wheel dresses nobody again
- `BoardGraphics` paints the twenty designs in code, 256x1280 pixels each: there are no image files. A design is painted when it is first needed. `BoardFit` lays the player's own picture on a face, `GearPictures` reads it back and `GearFiles` keeps it
- `PicturePicker` finds the picture: the browser's file window on the web (`PicturePicker.jslib`), the `Boards` folder on a desktop
- `HatBounce` swings a hat's pom-pom and braids on two springs (`HatSpring`), stepped after the rider is posed

**RiderAnimator, RiderBody, RiderOutfit and RiderPreview (`Player/`)**
- `RiderBody` is the rider's body (torso, head, limbs, gloves and boots), built from `RiderBodyArt`'s smooth, rounded model (6,032 triangles in 14 parts), with a socket for every place gear is worn; `RiderOutfit` dresses it in the outfit picked in Settings from the `RiderGearArt` models and, unless that is the Toy Soldier, in the player's own board, bindings, boots and hat (`BoardArt`, `BindingArt`, `BootArt`, `HatArt`), three of them in the player's goggles, gloves and hair (`GoggleArt`, `GloveArt`, `HairArt`), the Classic one in the player's jacket and pants (`ClothesArt`, `ClothesPaint`), and switches what shows: while the camera is at the rider's head (`FirstPersonCamera.CameraAtHead`: first person, or the chase view pulled in that close) the head, the torso and everything worn on them only cast shadows, the toy rifle moves between the back and the hands, and a snowball shows while one is held up
- `RiderAnimator` builds the body around the board and camera, follows the outfit setting live, and poses it every frame from physics, jump, trick, rail, crash, crevasse and throwing state via `RiderPoseSolver` (`Player/RiderPose.cs`). A throw follows the keys of `ThrowSwing`, on the board and on the snow bike, and `HandGrip` closes the right hand round what it holds. If an outfit cannot be built, the rider wears the classic one for the rest of the session and throws snowballs
- Flips and wipeouts rotate the first-person view with the body; grabs tip the view down to the hand on the board
- The rider stands side-on: regular with the left foot forward, the chest turned 60° and the hips 80° toward the toe edge, and switch, the mirror image, after a landed half turn. After a heading snap the body and board keep their place and the first-person view glides round to the new line in about 0.5 s. The gold skis are worn crossed on the back while the run holds them (`PowerupManager.OnGoldSkis`, `HasGoldSkis`), and the board trail starts at the board's trailing end
- `RiderPreview` renders a small turntable of the chosen rider to a texture for the settings and gear pages (`PreviewView`: the whole rider, the board, the feet, the head, the clothes, a board face laid flat, or the rider on the snow bike), lit by its own lights alone so it looks the same at any hour and on every quality level, and renders nothing unless the page asks for it. While it draws, the stage's even fill stands in for the world's ambient light, whether that is the run's probe, one flat colour or a scene's trilight, and the world gets its own back afterwards

**FirstPersonCamera (`Player/FirstPersonCamera.cs`)**
- The first-person view in the rider's eyes, and the chase view behind and above the rider: it follows the line ridden rather than the way the board points, tilts with that line's slope (`ChaseSlope`), is pulled in by trees, rocks, ramps and the slope, and orbits with the look
- Aiming narrows the view and slows the look in both; an aimed throw goes from the camera through the middle of the screen. A quick throw follows the rider's travel instead (see ProjectileThrower)
- The look eases back to straight ahead 1.5 s after the mouse or stick is left alone in first person (1.2 s in the chase view, 0.5 s on touch), at the same rate, and never while aiming. `LookYaw` reads the look and `SetLook` sets it
- The view widens with speed as before up to 180 km/h and stops there, at 82.5° (`SpeedFov`), and not at all with the calm camera. `LookBackTurn` is the swing of the look back, and `CatchShot` finds the place a catch is seen from
- Lights hung on the camera (the night headlamp) are moved to the rider's head, so they stay with the rider in the chase view

**The art kit (`Art/`, `Procedural/ArtMeshFactory.cs`, `Procedural/ModelArt.cs`)**
- `ModelBuilder` assembles low-poly models from tubes, cones, boxes and balls as plain data (`ArtModel`: named parts, each one colour and finish, and a texture or rounded shading where it asks for them); `ArtLibrary` holds the models, several variants of each kind
- `ArtMeshFactory` turns a model into shared meshes and URP Lit materials; `ModelArt` sits on a prefab, hides its placeholder shapes and shows the model in their place. The colliders, tags and layers on the prefab are untouched, so gameplay is the same
- `ArtTextureArt` draws the ten textures, for knit, rib, fleece, weave, wood, bark, rock, brick, shingles and concrete, 128x128 pixels each. `ArtProjection` and `ArtGrain` lay them on, so that boards run the long way of a post and bark runs up its trunk, and `ArtTextureCache` keeps one of each
- If a model cannot be built the prefab keeps its placeholder shapes and one warning is logged
- The same kit builds the rider's outfits (`RiderGearArt`), the other riders (`NpcArt`, one model per bone), the animals (`WildlifeArt` and `BirdArt`, one model per bone), the props (`PropArt`), the snowball, the pellet, the puffs and the dazed stars (`ProjectileArt`), and, one model per chunk, the cliff rock (`CliffArt`), the crevasse walls and wands (`CrevasseArt`) and the run lining (`RunLiningArt`). The forest (`ForestArt`) and the ground items (`OutcropArt`, `MarginWoodArt`, `RailFenceArt`) are merged into two models per chunk each, and the cabins (`CabinArt`), the lodges (`LodgeArt`) and the log ramps' logs (`LogRampArt`) share their models, one for each variant

**SasquatchAnimator (`Sasquatch/SasquatchAnimator.cs`)**
- Replaces the placeholder capsule with an animated body of 16 smooth pieces (`SasquatchBodyArt`, just under 11,000 triangles), placed by `SasquatchStance` and shared through `SasquatchLook`
- `SasquatchGait`: a loping bound matched to ground speed, plus roar, repelled and lunge actions
- A daze is layered on top: swaying on sagging knees, the head lolling round, the arms hanging limp, and a ring of gold stars circling over its head
- Each foot that comes down during a run while it chases leaves a print in the snow (`Footfall` reads the moments from the gait's stride), but not while it is dazed

**Cosmetics, SasquatchSkinManager and BoardTrail (`Core/Cosmetics.cs`, `Sasquatch/`, `Player/`)**
- `Cosmetics` is the engine-free table of skins and trails: their colours, the best distance that unlocks each, and the rule for stepping through the unlocked ones (what the Settings rows use). It also lists the rider outfits (whether each fires pellets and takes a toy colour) and the six toy colours, all available from the start
- `SasquatchSkinManager` has the body `SasquatchAnimator` builds wear the chosen skin (`SasquatchCoat`'s painted fur, and the eye glow), and follows the setting live
- `BoardTrail` lays the chosen trail and `TrailFx` draws it, in one draw: `TrailPath` remembers where the board has been, with a gap for a jump, and `TrailPainter` paints flames, bands or bolts along it, facing the camera, every frame

**SasquatchAI (`Sasquatch/SasquatchAI.cs`)**
- Chase AI with rubber-band mechanics
- NavMesh-based pathfinding, with its own way over what the mesh cannot cross: it falls off a cliff's lip and leaps up a step (`SasquatchLeap`), follows the bends of a gully (`GullyChase`) and waits outside the lodge (`LodgeVisit`)
- Dynamic speed adjustment based on player distance
- `Stun` dazes it for 1 s when a throw hits it during the chase, then hits do nothing for 3 s (`StunWindow`); while dazed it stops and cannot catch the rider, and it cannot reach a rider falling into a crevasse
- `SweatBonus` pays the 10 km steps, whether or not a Sasquatch is about

**TerrainGenerator (`Terrain/TerrainGenerator.cs`)**
- Infinite procedural terrain with chunking system
- Perlin noise-based height generation, falling by the course's drop (`CourseMap.Drop`, the integral of its grade), plus world-space terrain features (`TerrainFeatures`, with the cliffs in `TerrainFeatures.Cliffs` and the relief in `TerrainFeatures.Relief`)
- Park lines of kickers, log ramps and boxes built in code per chunk (`ParkFeatureBuilder`), which also places the launch zones and lip poles of the cornice drops and cliffs
- `StructureBuilder` builds the cabins and lodges that `StructureLayout` places, each in the chunk that owns it; `ParkFeatureBuilder` calls it after the drops and before the halfpipes and park lines. A cabin's drift and downhill roof are ridden (Ground layer, untagged), with a takeoff zone at the ridge. A cabin's walls and plinth, and a lodge's hall, deck, chimney and plinth, are boxes tagged Rock on the Obstacles layer; a lodge's roof and railing are ridden (Ground layer, `RoofDeck`). If it throws, the cabins and lodges switch off with one warning and the chunk's halfpipes and park lines are still built
- Ground cover per chunk (`GroundScatter` picks the places, `GroundDetail` shows them): snow drifts, grass tufts, pebbles and twigs, kept off the park lines, chute floors, drop landings, groomed runs, the ice and the ground around each rail and prop, set on the snow as drawn (`SampleSurfaceHeight`), and drawn only within 240 m of the camera
- `TerrainGenerator.Course` dresses the course's sections (`CourseMap`), with one more part for each new one (`Boulders`, `Couloir`, `Cliffs`, `TrickPark`, `Lodge`), all planned by engine-free layouts and built over the frames that build no chunk. The tree line's trees (`TreeLineArt`) have an upright trunk collider (Rock, Obstacles) under each; the coin trails run down the gullies and tunnels (`TerrainFeatures.CoinTrails`) and the other sections lay their own. `LightTreeLine` is true on the Low quality level or in a browser whose main pointer is a finger (`WebPage.TouchFirst`), and then every section uses lighter models on a smaller budget, drawn less far
- `TerrainGenerator.RockFaces` builds the walls of rock on the drops, the cliffs, the couloir and the cliff section: the snow falls in one 4 m cell (`CliffStep`), and a jagged face, a cap of snow and a collider tagged Rock are laid along the edge (`StepOutline`, `RockFaceArt`)
- `TerrainGenerator.RailLines` builds the long rails `RailLineLayout` places: one grind line of 80-120 m each, or about 250 m with a gate over its ramp (`LongRailSupers`), following the snow
- `TerrainGenerator.Crags` builds the crags `CragLayout` places, a crag in two steps on frames that build no chunk: its shape and the solid to ride into, then its look (`CragArt` for the ridges, and a model for each other shape). They are placed as a pure function of the seed that asks every layout before them; only the snow belts, which come last, ask them back
- `TerrainGenerator.AFrames` builds the A-frame cabins (`AFrameLayout`), `TerrainGenerator.Belts` the snow belts (`SnowBeltLayout`), `TerrainGenerator.Lake` the lake's shacks, marks, trees and ice (`LakeLayout`, `LakeDressing`), and `TerrainGenerator.Fences` makes the fences near the rider solid, a few boxes a frame
- `TerrainGenerator.SnowTunnels` and `TerrainGenerator.SnowTunnelLids` build the snow tunnels, the couloir's through the ridges among them (`SnowTunnelThrough`), `TerrainGenerator.SkiJump` the ski jump (`SkiJumpLayout`, `SkiJumpArt`) and `TerrainGenerator.JumpGaps` the small ramps and poles of the jump gaps (`JumpGapLips`, `JumpGapArt`)
- The lime bands and the park's boards are spray painted: `SprayPaint` and `SprayBoards` give the shapes, `SprayPaintMaterial` one shared material for each kind of paint
- `SectionLayouts` is the one place the rest of the terrain asks what a section keeps for itself: its reserved ground, its coins, its rails and whether a spot is open
- `TerrainGenerator.Surface` gives the height of the snow exactly as its triangles are drawn (`TryGetSurfaceHeight`, `TerrainSurface`), for the tracks that lie on it: the smooth height from `TryGetGroundHeight` cuts through those triangles by a few centimetres between grid points
- Three partial files dress each chunk further: `TerrainGenerator.Runs` the trees lining the tree runs (planted up to 16 a frame after the chunk is built) and the run lining (where the runs go is `RunLayout`); `TerrainGenerator.Props` the props (`PropLayout`); `TerrainGenerator.Glacier` the ice and the crevasse holes, cut from the drawn mesh and the collider alike (`GlacierLayout`, `GlacierMesh`), and the crevasse walls and wands
- Three more do the forest and the ground. `TerrainGenerator.Forest` builds the forest bands and thickets (`ForestLayout`) as two merged objects per chunk (`ForestArt`; only the needles and the ponderosas' trunks cast shadows) and one object holding an upright capsule, tagged Rock on the Obstacles layer, for every tree of 4 m or more; it also gives each scattered tree its kind by the zone's mix (`TreeMix`). `TerrainGenerator.GroundItems` builds the outcrops, stumps, logs and fences (`GroundItemsLayout`) as two merged objects, the boulders with shadows to 400 m and the rest without to 240 m, with box colliders tagged Rock for the boulders, stumps and logs. `TerrainGenerator.Tint` gives the ground its own copy of the snow material, with `GroundTint`'s 8x4 palette as its base map, `TerrainGenerator.Snow` gives that material its grain, ripples and corduroy, and each chunk its palette coordinates in UV0, so the park pieces, drifts and props, which are made from the plain material, do not take on the palette
- These parts place everything from hashes of the seed and the world position, never from the shared seeded stream, so a chunk comes out the same however often it is rebuilt. The exception is what keeps off the coins and rails, which do come from that stream: the edge trees, the forest bands and thickets and the ground items keep off the chunk's coins and rails, and the run lining off its rails, so these can differ where a rebuilt chunk's coins and rails do. If one of them throws, it switches itself off with one warning and the slope carries on without it (without the tint, the ground is plain snow)
- 512 m load distance, 768 m unload distance (circular, with hysteresis)

**ProjectileThrower (`Throwing/ProjectileThrower.cs`)**
- The rider's throwing arm: snowballs, or pellets for the Toy Soldier, at the rhythm `ThrowTrigger` keeps and with the numbers in `ThrowTuning`, a snowball as hard as `ThrowCharge` says the button was held; it also owns aiming and the crosshair switch. It throws in `LateUpdate`, after the rider and the view are placed for the frame, from the throwing hand (in first person at least 0.6 m ahead of the eyes, so the ball is in view)
- A quick throw goes along the rider's travel to a mark as far ahead as its strength gives (8 m for a tap to 48 m for a full throw at rest), lifted over a lip, a brow or a mogul crest, or the way the view looks once it is turned 60° or more; a cone along that line steers it onto a target, steady and led (`QuickAim`). An aimed throw is solved to land where the middle of the screen points, or flies along the aim line when nothing in reach is there (`Ballistics.SolveAimed`, `LaunchAlong`). Either leads the Sasquatch, another rider or a running animal (`IMovingTarget`) it is thrown at. `LastThrow` holds the last throw's kind and record (`ThrowKind`, `ThrowRecord`). The physics scene is brought up to date before a frame's first aim or sweep, so a moving target is met where it is drawn. Throws are moved by hand each frame and swept with a sphere cast; they come from a pool of 24 and the puffs and ticks they leave from a pool of 10, so nothing is allocated while riding
- A hit calls the target's `IShotTarget.OnShot` (snowmen, signs, balloons, Christmas trees, the other riders, the people on the lake, the elk, foxes, rabbits and the bear), and the target pays its own points through `GameManager.ScoreTarget`; the Sasquatch is dazed through `SasquatchAI.Stun` instead. Every landing is reported on `ToyEvents` for the hit marker, with whether its target paid, and the birds, elk and foxes hear from it where a throw landed near them

**CrevasseWatcher (`Player/CrevasseWatcher.cs`)**
- Looks ahead along the rider's line for crevasses (`CrevasseAhead`) and raises the CREVASSE warning on the HUD and the creak
- When the rider drops in, it plays out the fall, the dark and the squash, then ends the run with `RunEndReason.Crevasse`
- The board's grip on the ice is `IceGrip`, which `SnowboardPhysics` applies by how icy the ground under it is (`GlacierLayout`)

**PropDirector, PropFactory and the props (`Props/`)**
- `PropFactory` builds what `PropLayout` plans: the model, the colliders and the behaviour (`SnowmanProp`, `SignProp`, `BalloonProp`, `ChristmasTreeProp`). Hit volumes are triggers on Default, except a Christmas tree's trunk, which is solid on the Obstacles layer and tagged Tree like every other tree
- `PropDirector` keeps them cheap: 48 a frame are checked against the rider; within 250 m they may animate (they sleep again beyond 270 m), and beyond 430 m they are not drawn (shown again within 400 m). It also flies the pooled bursts of snow, confetti and sparks (`PropBits`)
- Each prop pays its points once and only during a run. The props are built again with the chunks for every run, so nothing needs resetting

**NpcDirector and NpcRider (`Npc/`)**
- `NpcDirector` keeps up to seven pooled riders near the player (five on a phone): where and when they join and leave (`NpcSpawnRules`), which character each is (`NpcArchetypes`), who may speak when (`NpcLineGate`) and which line they say (`NpcLines`). It moves them all from its own Update, and at quiet moments (the title, a pause, the results, or a stretch where no rider joins, such as the first 300 m of a run) builds each character's body ahead, one a frame
- `NpcRider` carves S-turns and steers round trees, rocks and park pieces (`NpcSteering`), rests its skis or board on the snow as drawn within 45 m of the player, poses its body every frame (`NpcPose` on the `NpcRig` bones), lays its ski or board line in the snow and reacts to throws (`IShotTarget`), the Sasquatch and the player's tricks. It has no physics body: a trigger on Default catches shots and never touches the player
- In each mogul section `NpcDirector` also places the business mogul (`NpcArchetype.BusinessMogul`, never rolled for the slope; `MogulRules`): past the fog, 90-300 m ahead, at 55-80% of the player's speed. A bump mugs him (`GameManager.ScoreTarget`, `ScoreTargetKind.Mogul`, 1,000), and the first mug of a run gives the gold skis (`PowerupManager.AwardGoldSkis`)
- It places the ski patrol as well (`PatrolRules`): one every 1.6-2.4 km on skis or the snowmobile, and one posted above each glacier, couloir and cliff section. In the high country `NpcZones` says where riders ride and which line they follow, and `NpcDetour` takes them round a crag
- `NpcBodyCache` skins each character's `NpcArt` models into one mesh, so a rider is one renderer with a handful of materials, skinned on the CPU in WebGL

**PeopleDirector and PersonActor (`Npc/`)**
- `PeopleDirector` fills the places `TownPeopleLayout` and `LodgePeopleLayout` give near the rider with up to 16 pooled people (8 on phones, tablets and Low). `PersonMind` decides what each does, engine-free: stroll, sit, chat, cross the road when `TrafficSim` says it is clear, cheer, hop aside or tumble
- `PersonLooks` dresses them, `PersonLines` gives them their words, and they share the riders' line gate. `PersonActor` has no solid body: a trigger catches snowballs, and the rider rides through

**LakeLifeDirector and CurlingDirector (`Lake/`)**
- `LakeLifeDirector` puts the skaters and the hockey game out near the rider with up to 10 pooled bodies (6 on phones, tablets, Low and in Storm Mode). `SkaterRules` judges a bump, a wipeout or a jump over, and `HockeySim` plays the game, the puck off the rider's board included
- `CurlingDirector` runs the sheet, the Keeper and the game (`CurlingGame`, with the stones in `CurlingSim`), pauses the run for it and pays it out (`CurlingPay`). `GameFlowUI.Curling` is its page

**SnowTrackSystem and BoardTracks (`Tracks/`)**
- `SnowTrackSystem` draws every mark in the snow as one world-space mesh of 4,096 segments, written over oldest first, with one transparent URP Lit material in one draw call (render queue 2990: after the sky, before the falling snow). The marks cast no shadows but take them. A line is a stroke (opened, marked every frame, closed); a print, a sitzmark or a hollow is a stamp
- `TrackPen` decides when a line lays its next section (every 1.4 m on a straight and as often as every 0.6 m on bends and over folds in the ground; for the other riders every 1.4 m on a straight and every 1 m at most on bends) and breaks the line when the next point is more than 15 m from the last (a teleport); `TrackProfile` gives each kind of mark its cross-section, width, depth and life, and changes them for groomed snow and powder; `TrackPalette` and `TrackFade` colour the marks and fade them with one texture transform a frame, so only the segments laid that frame are uploaded
- Marks lie 2 cm above the snow as its triangles are drawn (`TerrainGenerator.TryGetSurfaceHeight`), and never where no chunk is loaded or over a crevasse
- `BoardTracks` is added to the rider by `SetPlayer` and marks the board each frame after its physics; the other riders, the Sasquatch (`SasquatchAnimator`, a print a footfall) and the animals (through `WildlifeDirector`) call the system themselves. With many riders and animals about, the oldest marks can be written over before they have faded
- `SnowDust` draws the snow in the air as one mesh in one draw. `DustCloud` flies the puffs and `SnowDustRules` holds their numbers; `BoardTracks` and `CrashHandler` raise them
- Every mark is cleared on `OnRunStarted` and `OnReturnedToMenu`. If it throws, it switches itself off with one warning and the slope carries on without marks

**WildlifeDirector and the species (`Wildlife/`)**
- `WildlifeDirector` owns the seven species (`BirdSpecies`, `ElkSpecies`, `FoxSpecies`, `BearSpecies`, `RabbitSpecies`, `MooseSpecies`, `OwlSpecies`) and runs them from its own Update: while a run is on, quietly behind the results after it, and not at all while paused or at the title. Every animal is cleared on `OnRunStarted` and `OnReturnedToMenu`
- It gives them what they share: the rider (where, how fast, whether down), the Sasquatch, the ground and the snow as drawn, whether a spot is open snow clear of trees, whether the camera can see a spot (in view, nearer than the fog hides things, not behind a rise), rolls from the run's seed, puffs of snow, and their prints and hollows (through `SnowTrackSystem`)
- The rules are engine-free and tested without Unity: when and where each kind appears (`BirdRules`, `ElkSchedule`, `FoxSchedule`, `BearSchedule`, `RabbitSchedule`, `MooseSchedule`, `OwlSchedule`), how it reacts (`BirdFlight`, `ElkMind`, `FoxBrain`, `RabbitBrain`, `MooseMind`, `OwlBrain`), the bear's chase (`BearChase`, `BearPath`) and how a four-legged animal is posed (`CritterRig`, `CritterPose`)
- `CritterBody` builds an elk, a fox, a moose or the bear from its `WildlifeArt` models on the shared 19-bone rig, skinned into one mesh by `SkinnedBodyBuilder` (one renderer, skinned on the CPU in WebGL). It shows the bear's dizzy stars, gives a tagged bear its collar, blends a fox's coat toward the snow as it hides and the whole bear (all but its dark eyes, nose and claws) as it fades away, and puts each print under the foot as it comes down. Each flock of birds is one skinned mesh (`BirdArt`, `BirdRig`), and a rabbit and an owl have small rigs of their own (`RabbitRig`, `OwlRig`)
- `WildlifeSpotting` looks for the first sight of each kind by `SpottingRules` and keeps the list with the lifetime counts
- An animal's body is a trigger: throws hit it (`IShotTarget`) and lead it (`IMovingTarget`), and the rider rides through it; only the moose knocks the rider down, through `CrashHandler.Knockdown`. What the animals do is told on `WildlifeEvents` (`WildlifeMoment`), only during a run, and the HUD, the hints, the results screen, the sounds, the achievements and the rumble listen to it
- Bodies are built ahead at quiet moments (the title, a pause, the results or the first 400 m of a run), one step a frame. A species whose code throws is switched off with one warning, and the others carry on

**ShaderManager (`Rendering/ShaderManager.cs`)**
- Runtime shader property management
- Not in the scene yet: nothing calls it

**HUDController, GameFlowUI and UiFactory (`UI/`)**
- Every screen is described as plain data in `UI/Layout` (`HudLayout`, `MenuLayout`): nodes placed with anchors, pivots and offsets on a 1920x1080 reference canvas
- `UiFactory` turns a layout into uGUI objects on a runtime canvas, so the scene needs no UI wiring; `UiLayoutSolver` solves the same data without Unity, which is how the layouts are tested for clipping and overlap at several aspect ratios
- `HUDController` drives the in-run HUD, including the crosshair and its hit marker, the hazard warnings, the JUMP! cue, the last trick's row (`LastTrickLine`), the chase bar with the Sasquatch's head on it, the line for gaps, moose and first sightings (`RideNoteLine`), the achievements' pop-up (`UnlockPopup`), the bear meter (`BearMeter`; `AnnounceRules` keeps an animal's or a section's announcement from covering the Sasquatch's) and the GOLD SKIS tag in the speed panel. Phones get their own HUD in both orientations (`HudLayout.Build(format, phone)`), picked the way the menus pick theirs, with every text 30 units or more; `IsPhoneLayout` says which is up. `CourseAnnouncer` shows the section banners (`CourseBanner`, `AnnounceSource.Course`); `GameFlowUI` shows the title, pause, results and settings pages from the game state and owns the pause key; `FpsCounter` shows the frame rate on a canvas of its own; `TutorialPrompts` shows the how-to prompts of a rider's first few runs and the one-time throwing, Sasquatch, bear, snow belt and smooth trick hints (`ToyHints`)
- `WorldLabels` puts words in the world on its own canvas just under the HUD: 8 pooled points popups and 3 pooled speech bubbles (`WorldLabelLayout`), each placed every frame by projecting its point through the camera. How they move, where bubbles go on the screen, which slot a new one takes and their colours are engine-free (`LabelMotion`, `LabelPlacement`, `LabelSlots`, `LabelStyle`). They follow the HUD's choice of version: on a phone, bubbles are drawn 1.3 times, edge captions 1.25 times and popups 1.1 times. While the touch controls show, edge captions keep to the room `TouchLayout.CaptionRoom` leaves clear of the stick and the buttons (`LabelPlacement.Caption` with an inset), the newest keeping it
- The crosshair, bubble, arrow and colour-chip sprites and the touch controls' rings and discs are drawn as plain pixels in code (`ToySprites`) and turned into textures at runtime
- The HUD, the menus and the touch controls each come in two formats (`UiFormat`): Wide for a screen held sideways or a desktop window, and Tall for one held upright (narrower than 1.25 times its height). The HUD's and the menus' Tall layouts start from the Wide one and move its nodes, so both have the same ids, and they switch format in place when a phone turns (`UiFactory.Relayout`). The touch controls are built afresh in the new format (`TouchOverlay`)
- `UiCanvasFit` keeps every code-built canvas at the scale its layouts are solved for (`UiLayoutSolver.CanvasSize`): the 1920x1080 reference matched half to the screen's width and half to its height, as before, but never shorter than 935 units sideways or narrower than 900 units upright, so a phone's short or narrow screen still fits every layout
- `TouchControls` reads the fingers through the Input System's EnhancedTouch (or Unity's legacy touches where that has none), turns touch mode on and off (`ControlScheme`), and hands what the fingers ask (`TouchCommands`) to `PlayerInput` every frame; the rules (the stick's curve, the tuck and brake thresholds, take-off guards for spins and flips, which let a push made with the jump's release through, the jump, grab, throw and aim buttons and how long each is held, look drags and which finger owns which control) are engine-free (`TouchPad`). `TouchOverlay` draws the controls on a canvas of its own that never takes a tap

**AudioManager, GameAudioDirector and ToyAudio (`Audio/`)**
- `AudioManager` synthesizes the clips a few milliseconds per frame, plays one-shots, mixes the looping beds and crossfades the music (`PlayMusic(track, fadeSeconds)`); a loop or a track that falls silent stops at a volume of 0. It also has eight voices for sounds placed in the world (another cuts off the oldest), four that sounds at a pitch take turns on (so a new pitch never bends one still sounding), the rider's mouth (one line at a time) and one long scripted sound at a time (the crevasse fall, then the squash)
- `GameAudioDirector` decides what plays: the music for the part of the day the run has reached (`MusicChoice`, `DayProgress`), and it listens to the rider, the tricks, the pickups, the targets and the Sasquatch, and gives the rider a voice (`RiderMood` decides when, `RiderVoices` how each outfit says it). Its Wildlife part plays the animals' calls (`WildlifeSounds`) and the chased bear's breathing (`BearPanting`), the bear on two sources of its own rather than the eight world voices
- `ToyAudio` plays what throwing, the props, the other riders and the glacier ask for by name (`ToyCue`), at the level, pitch and carry `ToySounds` gives each cue, and says the other riders' lines in their babble voices (`NpcVoices`)

**EnvironmentController and SkyModel (`Rendering/`)**
- `SkyModel` is the day/night curve as pure functions of distance within a day one lap long (`DayCycle`); the phase banners follow the furthest point the run has reached (`DayProgress`, `PhaseBanners`); `EnvironmentController` applies it to the sun, ambient light, fog and sky, runs the headlamp, and applies Storm Mode's visibility
- `Snowfall` draws the falling snow: one mesh that fills the view at any shape of screen, its flakes painted in code (`FlakeAtlas`) and moved in `Snowfall.shader`. `SnowfallMix` says how much of each kind there is by the time of day and in a storm
- The ambient light is three colours, from above, from the side and from below. `AmbientGradient` turns them into the nine numbers per colour channel of Unity's ambient probe, and `EnvironmentController` writes the probe every frame (`AmbientMode.Custom`), so nothing is baked and each direction gets exactly its colour. With its `_trilightAmbient` setting off, the sky's colour alone lights every side (flat ambient)
- `SkyDome` is the sky's geometry and colours as pure functions of the sky state (dome gradient, sun and moon disc, stars, ridges), measured from the slope's tilted horizon; `SkyBackdrop` draws it around the camera after the opaque geometry, unlit and behind everything. After the ridges it draws the ring of foothills (`SkyFoothills`), recoloured whenever the sky's light changes and turned about the slope's up as the rider crosses the mountain. The dome, ridges and foothills are pitched to the course's mean grade over the next 400 m, and the headlamp dips with the grade ahead

**ViewSurface and ViewSharpness (`Rendering/`)**
- In a browser the engine smooths no edges on the page's own canvas, so `ViewSurface` draws the player's view into a picture with four samples a pixel and lays it on the screen under the HUD. Elsewhere it only sets the camera's own smoothing
- `ViewSharpness` sets how many pixels go to one CSS px, by `ViewPlan`: at most two, and at most 1.4 million pixels on a phone or tablet and 3.7 million on a computer. `ViewGuard` steps it down on a phone that is too slow

**AvalancheDirector, StormDirector, CouloirRockfall, RescueDirector, JumpGapDirector and SkiJumpDirector (`Modes/`)**
- Each mode's rules live in an engine-free core (`AvalancheSim`, `WindModel`) that is deterministic for a seed; the directors give the boulders bodies, push the rider, and drive the warnings and sound
- `CouloirRockfall` runs the couloir's rockfall where `GameModes.HasRockfall` allows it, from the engine-free `RockfallSim`, `RockfallFormation` and `RockfallBoulder` the same way: it rolls the rocks, raises ROCKFALL on the HUD, knocks the rider down on a hit and pays a Boulder Hop, a Close Call or a gap threaded. `RollingRockBodies` shows its rocks and the avalanche's
- `WindTuning` holds the wind of each difficulty; `WindModel` turns it into a push and a turn of the board, by how the rider rides (`WindRider`)
- `WindShelter` and `CliffLull` calm the storm in the lodge and over the cliff section's lips
- `RescueDirector` runs Ski Rescue: `RescuePlan` says where the skiers wait and where the sled goes, `RescueRun` holds the rules and the score, and `SledTow` pulls the sled along the rider's own path. Its news goes out on `RescueEvents`. If only its models fail the rules go on without them; if the rules fail it is a plain run, with one warning
- `JumpGapDirector` watches the rider over the jump gaps and along what stands past them (`JumpGapWatch`), pays a cleared one once a run (`JumpGapRules`) and draws the stars over the take-offs (`JumpGapSparkle`)
- `SkiJumpDirector` pushes a board along the ski jump's iced tracks (`SkiJumpLayout.TracksPush`), holds it in line (`SnowboardPhysics.HoldTrack`) and runs the lamp board (`SkiJumpLog`, `SkiJumpWords`)

**TownBuilder, TownTraffic, TownFires, LiftDirector and SlalomDirector (`Terrain/`, `Modes/`, `Town/`, `Lifts/`, `Slalom/`)**
- `TownLayout`, `LiftLayout` and `SlalomLayout` place everything from the seed without the engine. `TownBuilder` and `LiftDirector` build it near the rider a piece at a time, drawn by `TownArt`, `CarArt` and `LiftArt`; a lift line that is first reached part way down starts at the first tower in reach
- `TrafficSim` drives the cars and `TownTraffic` gives them bodies; `SlalomJudge` scores a course and `SlalomDirector` puts the gates out
- `TownAlley` furnishes the back alleys, and `TownFires` draws the flicker, sparks and smoke of up to six fires near the rider (`BarrelFire`; four on Low, phones and tablets)
- They report on `TrafficEvents`, `LiftEvents` and `SlalomEvents`, which the HUD, the sounds and the achievements listen to

**GrindLineBuilder, GrindLineGate and GrindLineIndex (`Terrain/`, `Tricks/`)**
- A grind line is a run of points with a type and a cap. Rails, long rails, cables, benches and ledges are all made with `GrindLineBuilder.Build`, chained so one grind can cross from one to the next, and `RailGrindController` finds them through the index
- `GrindBalance` balances a grind on Easy, `GrindTilt` on Normal and Hard, and `GrindFallRules` says what a fall off a rail does. `GrindLineRules.WholeRail` pays for a whole one

**ChaseCycle, ChaseRules and ChaseTuning (`Sasquatch/Logic/`)**
- The chase's whole life as an engine-free state machine: hunting, escaped, given up and the wait for the next one, and its pace for the distance, with a step every 10 km. `ChaseTuning` holds what Easy and Hard change

**SceneInitializer (`SceneInitializer.cs`)**
- Wires the scene at boot and creates everything that is built in code: audio, HUD, menus, progression managers, environment and game modes
- Also creates the world labels, the other riders' director, the props' director, the wildlife director, the snow track system, the settings page's rider preview, the touch controls, the couloir's rockfall, the alleys' fires, Ski Rescue, the jump gaps, the ski jump, the town's people, the lake's skaters and curling, the section banners (`CourseAnnouncer`), the course origin's shifter, the 10 km bonus, the frame rate limiter, the FPS counter, the smooth edges and the snow dust, adds the throwing arm, the crevasse watch, the thin ice watch and the ride switcher to the rider, and hands the other riders and the animals the rider, the Sasquatch and the terrain (and the track system the rider and the terrain)

### Engine & Dependencies

- **Engine:** Unity 2023.2
- **Render Pipeline:** Universal Render Pipeline (URP) 16.0.4
- **Input System:** Unity InputSystem 1.7.0
- **AI Navigation:** com.unity.ai.navigation 1.1.5
- **UI:** uGUI 2.0, built in code at runtime with the engine's built-in font (no TextMesh Pro, no font assets)
- **Animation:** Timeline 1.8.5
- **Language:** C# 9+ with namespace organization

### Physics Implementation

- Custom raycast-based carving (no Rigidbody wheels)
- CharacterController + slope normal snapping
- Terrain-following via raycast sampling
- Wipeouts animated in code: a timeline of tumble, settle and get-up, and a slide that follows the snow

### Performance Optimizations

- Chunk-based terrain streaming (load 512 m around the rider, unload beyond 768 m)
- Shader property caching via PropertyToID
- A chunk's forest is two merged meshes with at most five parts and 12,500 triangles between them; a chunk that would go over leaves out the back rows of its bands and the rims of its thickets first. It is drawn within 320 m of the camera, and only the needles of trees of 4 m or more and the ponderosas' trunks cast shadows
- A chunk's ground items are two merged meshes with at most 8 parts and 5,000 triangles between them, filled with the fences first, then the stumps and logs, then the outcrops. The boulders are drawn within 400 m and cast shadows; the rest is drawn within 240 m and casts none
- Each vertex of the ground carries its place in an 8x4 palette in UV0, which a copy of the snow material reads as its base map, so the ground's colour needs no extra draw call
- A town chunk is built over idle frames in small steps and holds at most 31,000 triangles (19,500 on Low, phones and tablets, drawn within 176 m): the streets and everything solid first, the alleys' things included, then the string lights, the shops' backs, the alleys' lights and lamps, and then garden tables, snowmen and signs while there is room
- The first-person camera's near plane is 0.14 m, as far out as the rider's own arms allow. The depth buffer is spread between the near and far planes. The world is moved back under the rider every 4,096 m, so nothing is ever drawn much more than 5 km from the origin, whatever the length of the run; at that distance flat surfaces closer together than some 5 cm would still show through each other
- The foothills are one mesh of 3,462 vertices and 5,760 triangles, drawn in one draw call, and their colours are rewritten only when the sky changes
- A chunk's tree line is at most 24,000 triangles, built over the frames that build no chunk; on the Low quality level and on phones and tablets it is at most 16,000, drawn to 224 m with no canopy shadows. The course's height terms add about 0.2-0.7 ms to a chunk's height pass at the game's resolution on a desktop, mostly the rollers' growth, which `TerrainFeatureSettings.RollerGrowth` switches off; the coin trails take about 0.005 ms a chunk
- A lodge chunk is at most 28,000 triangles (18,000 on the light look), a boulder field chunk 23,000 (14,500), a trick park chunk 20,000 (12,000), and the rock along a drop, a cliff or a lip 6,000 a chunk (3,000)
- A board trail and the snow dust are one draw each. The dust is at most 96 puffs (56 on phones and tablets), drawn smaller where together they would cover more than 0.8 of the view (0.45)
- The falling snow is one draw of about 20,000 flakes at 16:9 (up to 48,000 on the widest screens; 45% of that on phones, tablets and Low, but never under 8,000), and the graphics card moves them
- The fences are solid only within 150 m of the rider: their boxes are made up to six a frame and taken away again beyond 230 m
- A crag is three draws and about 700 triangles on average, and two draws and at most about 450 on the light look
- Where the cabins and lodges stand is worked out once per cell for a seed and its settings and kept, with the structures that can reach each chunk-sized square, so asking whether a point is reserved or blocked costs a few comparisons once its square is known
- `FrameRateLimiter` keeps to the frame rate limit picked in Settings (60, 120 or 240). On a computer it waits for the screen where the limit fits its refresh rate, else it sets a target rate; in a browser the page leaves out frames to keep to it, and never draws more than the screen shows
- `PerformanceMonitor` (a debug overlay) and `WebGLCompatibility` (browser checks and a 60 fps cap) are written, but nothing creates them at runtime

### Export Targets

| Platform | Status |
|----------|--------|
| WebGL | Primary target: builds and runs in a browser with WebGL 2 (see [Play in a browser](#play-in-a-browser)) |
| Windows | Standalone build supported |
| macOS | Planned |
| Linux | Planned |
| Steam | Planned (requires platform leaderboard integration) |
| itch.io | Planned (Free/Pay-What-You-Want) |

### Input Configuration

Uses Unity's new Input System with `ShredsquatchControls.inputactions`:
- Gameplay control scheme
- Menu control scheme
- Supports keyboard/mouse, Xbox, PlayStation, and generic gamepads
- Configurable bindings
- On-screen touch controls for phones and tablets (`TouchControls`), built in code like the HUD and read through the Input System's EnhancedTouch

### Save System

- JSON in PlayerPrefs: bests (distance and trick score for each difficulty, combo, and Ski Rescue's score and skiers for each difficulty), lifetime totals (runs, distance, coins and how many of them are spent), unlocks and whether the snow bike is yours
- Achievement state, with the lifetime counts behind the cumulative ones (tricks, rail metres, bears tagged, flocks flushed and kinds of animal seen), and the local leaderboard of each difficulty
- Settings (volumes, look sensitivity, rumble, the chosen Sasquatch skin and board trail, the rider outfit and toy colour, the frame rate limit, smooth edges, the FPS counter, the camera motion, and first person or chase view once you have picked one) and the last mode and difficulty played; the crosshair switch is not saved
- The gear: board top and base, hat, goggles, gloves, hair, jacket and pants, the board or the snow bike and the bike's three colours, every colour picked, and how each picture lies. Your own pictures are kept as files, `top.jpg` and `base.jpg` in `Boards/Mine` under the game's data folder, which a browser holds in its storage
- Whether the throwing, Sasquatch, bear, snow belt and smooth trick hints have been shown
- **The run you are on**, every 5 seconds and whenever the game is paused or hidden: the place, distance, clock, score, coins, gold skis, the Sasquatch behind you, the skiers you brought in. If the game closes in the middle of it, the title says CONTINUE with how far you had come, for example CONTINUE 8.20 KM. Ride on from there after a count of 3, 2, 1, or start a new run: the old one still counts, with its coins and distance. Powerups that last some seconds are gone after a break, and coins near the place may stand again

**On more than one device:** where the page around the web build has an account to save to, runs, distance, coins, bests, boards, achievements, unlocks and looks travel with you. Two devices that each had progress are added together, and nothing counts twice. It comes in at the title screen, never under a run. Your own board pictures, the volumes and the display settings stay on each device.

### Testing

- **In Unity:** Window → Testing → Test Runner runs the Edit Mode suite (5,654 tests in 507 files) and the Play Mode suite (982 tests in 129 files) under `Assets/Tests`. From a shell, with `Unity` standing for the Editor binary:

```bash
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults editmode.xml
```

```bash
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults playmode.xml
```

- **The guide's pictures** are taken in the game itself. After a change to a place they show, use Shredsquatch > Take Guide Pictures, or run `Unity -batchmode -projectPath . -executeMethod Shredsquatch.Editor.GlossaryShots.RunFromCommandLine [-only Serac,Talus]` without `-quit` or `-nographics`. Look at them, then commit `Assets/Resources/Glossary`
- **Without Unity:** the gameplay rules that do not touch the engine are kept in engine-free classes, and their Edit Mode tests (5,303 of the 5,654) also run on plain .NET:

```bash
dotnet test Tools/LogicTests
```

That covers the UI layouts (every screen stays on the canvas at 16:9, 16:10, 21:9 and 4:3, and at phone and tablet sizes held sideways and upright; the menus never overlap, and neither do the HUD's parts except on a sideways screen narrower than 16:10, such as 4:3 or most tablets, where a toast can reach an announcement; the HUD keeps the sightline clear at 1920x1080 and upright, and upright it keeps what is always on screen out of the bottom, where the thumbs are; upright the menus stack into one column; on a phone the menus' rows are a fingertip tall and their longest texts fit; and the touch controls stay big enough for a thumb and clear of the HUD), the day/night curve, the sky dome, the models (sound triangles facing outward, sizes that match their colliders, pickups inside their triggers), the ground cover, Avalanche and Storm Mode's rules, progression and unlocks, the run score, which skins, trails, outfits and toy colours can be picked, the terrain feature math and the sound synthesis. Every `Logic` folder under `Assets/Scripts`, and every test in `Assets/Tests/Editor/Logic`, is picked up by folder, which adds the throwing (ballistics, the throwing rhythm, the Sasquatch's stun window, the snowball, pellet and star models), what targets pay and how a run counts them, the rider's outfits, where the props stand and their models, the other riders (characters, lines, joining, steering, poses and models), the runs and their lining, the cliffs and their rock, the glacier (layout, chunk meshes with their holes, crevasse walls, the grip on ice, the crevasse warning and the dark down a crevasse), the chase view's tilt, the popups and speech bubbles (motion, placement, pools and colours), the generated sprites, the hint, results and settings wording, the voices and the toy sounds. The touch controls' rules are there too: the stick's curve and thresholds, the take-off guards, each button's press, hold and release (a tap between two frames included), throwing and aiming, look drags, which finger owns which control and what happens to fingers when the controls go off, with the wider view upright (`ViewFov`) and the touch wording's fit. With the tracks and the animals it also covers the marks in the snow (when a line lays its next section and how far each segment sits above the snow over the rollers, the shape of each kind of mark, the fade, the ring of segments, footfalls, the height of the snow as drawn and whether it is drawn as ice), the animals (when and where each kind appears, the birds' perches and flight, the elk herd's mind, the fox's brain, the bear's chase, path and schedule, the four-legged rig, its poses and the animals' models), the animals' calls and the bear's breathing, the bear meter, the announcement rule, the wildlife wording and the animals' achievements. Among the bear's tests, whole chases ridden at a steady speed check that a flawless tuck tags it unaided, that a run averaging 100 km/h never does, and that throws make the difference. With the course it also covers the course map (where each section is, the grade and the drop, the couloir's gullies, the tree line's lanes and the moguls), the coin trails, the section banners and their announcement rule, the rockfall, the tree line's models and budget, the top speed by steepness, crest pops, the spin rules and the mouse's spin, where a fallen rider gets up, the rider's new body, the business mogul's rules, wording and achievement, the gold skis' and Nitro's speed, the day's loop, its banners and the music's choice and fades, quick throws and the cone, and the view's widening with speed. The phone HUD is checked in both orientations, at every listed phone size, for its text sizes and its sightline. CI runs it on pushes and pull requests to the main branches.

The Play Mode suite also throws a snowball at a target in the real physics scene and checks that it gets there, that the target hears of it exactly once, that the landing is reported once as a hit and that a target moved by its transform, as the riders and the Sasquatch are, is met where it is. It rides the board down a generated mountain (with its features turned off) and checks that the groove lies on the snow as drawn (never under it and no more than 3 cm above), breaks in the air and starts again on landing, breaks on a teleport without losing what it laid, that a crash leaves a sitzmark and that a run start and the title clear every mark. It rides a rider put together in code off a deck and checks that a held D spins it, that the landing pays the tier the air met and rides away switch, that the steer spins once a steer held from the take-off is let go, that a short free air steers at the carve rate while the mouse still looks, that mouse X looks on the snow and spins in the air, that a rider who wipes out beside a rock, or stands on something that is not snow, is put down on open snow downhill or beside them and never uphill, and that Nitro lifts the top speed at once and lets it down by 10 km/h a second. It builds tree-line and couloir chunks and checks their trunks and rock, rolls a boulder at a rider in a Standard run (warned, then knocked down), mugs the business mogul once for the points and the skis, shows and clears the HUD's GOLD SKIS tag, puts the gold skis on the rider's back, times the music's crossfades, and throws quick and aimed throws from a rider on a bare mountain in either view. It startles a bear and checks that it runs down the slope, that a throw trips it and that riding into it pays 2,000 points exactly once, and that the HUD announces the bear and its tag, shows GOT AWAY on the meter, starts each run with no meter, never lets a bear's line cover the Sasquatch's and shows no bear news while the game is paused.

With touch, it rides with fingers on the Input System's test touchscreen: a thumb on the stick steers the rider, JUMP presses, holds and releases, a touch turns touch mode on and a key turns it off, a mouse click in touch mode neither throws nor aims, and one well after the last touch turns touch mode off. The pause button pauses a ride and does nothing on a menu; a tap left of the middle of a setting's bar or a choice's words steps it back and one right of it steps it on; and the menus' footers follow the controls in use. The overlay takes no taps, waits at home and then sits under the thumb, lights held buttons, reads AIM while THROW aims, shows nothing while hidden and lays itself out afresh when the screen turns. An Edit Mode test checks that `UiFactory.Relayout` puts a built view where a fresh build would be. The Input System drops key and mouse events stamped between the Editor leaving Edit Mode and entering Play Mode, so the input test fixtures move their test clock past that window (`InputClock`) and a key press a test makes is never lost.

The controls, town and lifts have tests of their own: a jump's height and a throw's strength by how long the button is held, Easy's landings, flips and rodeos counted turn by turn, landings graded at their limits, which landings link a combo, the deep carve's arc and the way out of it, the takeoff window, the wipeout's timeline, whole chases balanced against the rider's pace, where the town, lifts and slalom courses stand and that they keep clear of everything else, the traffic, and the gates' scoring. In Unity they build a town, a lift and a course, grind a cable past a chair, get knocked down by a car, hop it, bounce off its roof, ride the shop roofs and see the alleys' fires burn, and ride the new controls on a simulated gamepad.

The world's tests cover where the cabins and lodges stand (the same for a seed from one thread or many, and clear of the terrain's features, the runs, the start lane and each other), the cabin, lodge and log-ramp models, the forest bands and thickets and their triangle budget, the scattered trees' mix, the outcrops, stumps, logs and fences, the ground's tint and relief, the foothills, the new sky colours (a sky-blue shade and a sunlit slope at least 2.5 times as bright as its shade to 7.5km, and a haze that never goes grey) and the ambient probe's numbers; in Unity they also build cabins, lodges and log ramps and check their colliders, check that Unity reads the probe as `AmbientGradient` writes it, and check that the rider preview is filled from every side and gives the world its ambient light back.

The long course has tests for its table of sections, the origin's steps (a run moved back by them reads the same heights and distances), the crevasses, the boulder field's creeks (there is always a way to the foot without a jump), the couloir's walls and bends, the cliff section's lips and landings, the trick park's lines, the lodge (no spot a rider cannot ride out of, and every way through meets the coffee mat), the long rails' lengths and the ground they keep clear of, the balance of a grind, walls to slide along, the steps of the chase, the coins held and spent, the receipt's wording, the frame rate limit and the FPS counter. In Unity they build each section's chunks and check their colliders, ride a board through the lodge, buy a coffee on the mat, move the world under a run, roll a rider off the cliff section's lips, and leave the Sasquatch waiting outside the lodge.

The gear has tests for the board, binding, boot and hat models, the painted designs (each fills its face and none looks like another), the hat's springs, the colour wheel, how a picture lies on a face, damaged and oversized picture files, and the wording and layout of the gear pages. In Unity they dress every outfit in every hat within its budget of triangles and renderers, check that a new colour or design dresses nobody again, and press through the pages. The rest of the new look is covered too: the textures and the snow's patterns meet themselves at every edge and keep the mean colour, the trails' path and painting, the dust's rules and how much of the view it may cover, how finely the view is drawn and when a slow phone steps down, and that the shaders only code asks for are in every build. The crags' tests check for many seeds that they keep off the runs, the crevasses, the lodge and each other, and ride whole boards at them: straight down, nobody is stopped.

The difficulties have tests for the chase's numbers on each and whole chases ridden against them, their wording, and the bests and top runs kept apart. Ski Rescue has tests for where the skiers wait, the rules and score, the sled's path, its models and its achievement, and in Unity a sled is hooked on, brought over the line and tipped over by a wreck. The rest of the town and the slope are covered too: the alleys' contents and the lane they leave open, the people's looks, places and minds, the ski patrol's times and posts, where riders ride in the high country, the rock groups and the way past each, and the jackets and pants.

The lake, the snow bike and the rest have tests as well: where the ice is thin and that there is always a way round it, the speeds that hold and break it, who skates where and what a bump does, whole hockey games, whole games of curling with the stones' friction and curl, the pay and the wording; the bike's price, purse and shop, its numbers beside the board's, its poses and its tumble; the snow belts' places and push; the A-frames, the six rock shapes and the way through the arches; the 250 m rails and the whole-rail bonus, a lean ridden at many skills on Normal and Hard, and what a fence does at every speed and angle; the wind on each difficulty; the rabbits; and the flakes, their mix and that they fill screens of every shape.

The newest parts are covered too: how much of an air has to turn for a smooth trick; where the jump gaps are, that their ramps can be cleared at a rider's pace and not by a hop, and what clearing one pays; the ski jump's shape, its board's words and lamps; the tunnels through the couloir's ridges and the way past their hoods; the moose's warning, charge and pay on each difficulty; the owls' places, poses and flight; what counts as seeing an animal; the needles' colours and the sprayed paint; the marshmallows' needle and marks; and the HUD's new lines and the achievements' pop-up. In Unity they jump a gap and the ski jump, go through a ridge of the couloir in its tunnel, are charged by a moose, watch an owl leave its seat, and earn a high score.

Saving has tests that cut runs off at random, for hundreds of made-up players, and lose the last writes to the disk: every run counts once. Others play on several devices with and without a connection and add the saves up in every order. In Unity a game is closed in the middle of a run and opened again, and rides on from the same place with the same numbers; the title's CONTINUE row is pressed with keys and fingers; and a page's account is played by a stand-in.

---

## Credits

- Inspired by SkiFree (Chris Pirih, 1991)
- Art/SFX: CC0 + custom
- Code: Open-source MIT license

---

*Shred far. Squatch hard.*
