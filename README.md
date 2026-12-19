# Shredsquatch

[![Version](https://img.shields.io/badge/version-0.1.0--alpha-blue.svg)](CHANGELOG.md)
[![License](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)
[![Unity](https://img.shields.io/badge/Unity-2023.2-black.svg)](https://unity.com/)

A 3D first-person snowboarding game and SkiFree spiritual successor—an infinite runner snowboard experience where a relentless Sasquatch pursues you down procedurally generated peaks. This winter sports game combines the nostalgia of the retro ski game with modern 3D graphics and a thrilling yeti chase mechanic. If you're looking for games like SkiFree or a snowboard endless runner, shred the powder, nail tricks, and survive the chase—distance is king.

## Overview

Shredsquatch is an addictive snowboarding infinite runner built in Unity (WebGL/HTML5 playable). You carve down an ever-unfurling, procedurally generated mountain in first-person view, dodging obstacles, chaining tricks, and racking up distance while a hulking Sasquatch emerges from the mist to hunt you.

Unlike the top-down original, this is a full 3D experience with arcade physics, dynamic powder effects, and heart-pounding chase tension. Snowboards replace skis, Sasquatch swaps in for the Yeti (with a nod via hidden Easter eggs), and rubber-banded pursuit ensures you're always on edge. Primary score is distance traveled (in kilometers), with a separate trick score for style points. Top speeds let you pull ahead, but one mistake and those glowing red eyes close in.

**Core Loop:** Accelerate → Steer & trick → Survive → Outrun or get squatched. Never-ending until caught. High-score chases fuel replayability.

**Playtime:** 2-10 minutes per run. Perfect for itch.io and browsers.

## Current Status (v0.1.0-alpha)

**What works:**
- Snowboard physics with slope acceleration, carving, tuck, braking, powder drag
- 14 trick types (6 spins, 4 grabs, 4 flips) with combo multipliers and repetition penalties
- Procedural infinite terrain with seeded generation and chunk streaming
- Terrain features: rollers, halfpipe chutes, cornice drops, and park lines of kickers and boxes
- Sasquatch chase AI with rubber-band distance tracking
- Rail grinding with 7 rail types, 3 park boxes and balance mechanics
- A complete game flow: title screen (mode select, your records, local top runs), pause menu, results screen (new bests, unlocks, achievements, leaderboard rank) and settings (volumes, look sensitivity, rumble, Sasquatch skin, board trail), usable with keyboard, gamepad or mouse
- A HUD built in code: distance and best, trick score and coins, speed, the Sasquatch chase meter with a danger tint, trick and combo popups, a grind balance meter, a jump charge meter, powerup timers, announcements, achievement toasts, hazard warnings and first-run how-to prompts
- Sound: every effect, loop and music track is synthesized at runtime and wired to gameplay (see [Audio](#audio))
- Day/night cycle by distance driving the sun, ambient light and fog, a headlamp at night once unlocked, and snowfall
- A sky: a gradient from the haze at the horizon up to a deeper colour overhead, a sun and moon you can see, stars at night and three layers of far ridges with the summit behind you
- Low-poly models built in code for the trees, rocks, logs, pickups, rails and chairlifts, and drifts, grass tufts, pebbles and twigs scattered on the snow
- A Sasquatch with a face (scowling brow, muzzle, fangs), a crest and beard, a shoulder mane and claws
- Avalanche Mode (waves of boulders from behind) and Storm Mode (blizzard visibility and wind gusts)
- 17 achievements and local leaderboards, recorded for every finished run
- Crash/ragdoll system with recovery and invincibility frames
- Procedural animation: the first-person rider carves, tucks, crouches and pops jumps, absorbs landings, grabs, spins, flips, boardslides, wipes out and gets back up; the Sasquatch runs, roars, swats when repelled and lunges
- Screen shake and controller haptic feedback
- Error recovery system with automatic reset
- Powerups (Golden Board, Nitro, Repellent) and coin collectibles
- A total run score with its multipliers: no-crash streak, average speed and the 10-coin trick bonus
- Unlockable Sasquatch skins (the same body with its fur and eyes recoloured) and board trails (a glowing ribbon behind the board), picked in Settings from the ones your best distance has unlocked

**What doesn't work yet:**
- The 9 custom URP shaders (snow sparkle, fur, glows, trails, aurora) are written, but no object uses them: everything renders with URP Lit
- Platform leaderboard integration (Steam/itch.io — currently local-only)
- Object pooling (terrain uses Instantiate/Destroy — planned optimization)
- Moon phases and the aurora (night has stars, a moon, a moonlit slope and the headlamp)
- Fog that varies with the terrain (forest, chutes, ridges)
- Dynamic LOD for terrain chunks
- Cabin A-frame and log ramps (the ramp types exist, but nothing places them in the world)
- Abandoned chairlifts (the tower and chair models exist, but nothing places them on the slope; the cable grind and night lighting are design only)
- Recorded audio: the WAV files under `Assets/Audio` are silent placeholders and are not used

**Run in Unity, not yet played by hand:** the project opens and compiles in Unity 2023.2.20f1, its Edit Mode (261) and Play Mode (59) suites pass in the Editor, and a scripted Play Mode run from the title screen to the results screen finishes with nothing in the console. Screenshots of that run were taken with software rendering on a machine with no graphics card, so they show what the game draws but not how fast. Nobody has ridden it with a keyboard or controller yet: feel, 3D sound, frame rate on real graphics hardware and the WebGL build are untested, and how the forest rides at speed is the first thing to judge.

### Homages to SkiFree

- Distance-based monster spawn (~5km in)
- Classic obstacles (trees, rocks) with modern flair
- "Get me off this mountain!" achievement unlock
- A Classic Yeti skin for the Sasquatch (unlocked by a 5km run, picked in Settings)

## Features

- **Procedural Infinite World:** Seamless 256 m terrain chunks (load 512 m, unload 768 m) with rollers, halfpipe chutes, cornice drops and park lines—zero loading screens.
- **3D First-Person Physics:** Arcade-style snowboarding with momentum, carve turns, powder drag, and crash recovery.
- **Dynamic Chase System:** Sasquatch rubber-bands to keep 200-800m behind at top speeds. Faster if you slow/crash; lags if you're flawless.
- **Trick System:** 14 base tricks (6 spins, 4 grabs, 4 flips) with 50+ combinations, multipliers, and a dedicated score/counter.
- **Rail Grinding:** 7 rail types including fallen pines, fences, log piles, metal barriers, cabin ridges, pipes, and chairlift cables, plus Fun, Flat and Down park boxes.
- **Visual/SFX Polish:** Snowfall, dynamic lighting (dawn-to-night cycle), and a fully synthesized soundtrack and effects. 9 custom URP shaders are written for later.
- **Collectibles & Powerups:** Golden boards (trick multipliers), speed bursts, and "Yeti Repellent" (temp slow for beast).
- **UI/Meters:** Clean HUD—distance/speed, trick combo/counter/score, grind balance and jump charge meters, powerup timers, and a Sasquatch proximity bar (green >600m, yellow 300-600m, red <300m, pulsing red with a red screen-edge tint <150m).
- **Menus:** Title screen with mode select, records and top runs; pause, results and settings screens.
- **Achievements/Leaderboards:** 17 achievements with local leaderboard tracking. Platform integration (Steam, itch.io) planned.

## Controls

### Keyboard/Mouse (Default)

| Action | Key/Input |
|--------|-----------|
| Steer Left/Right | A/D or Mouse Tilt |
| Accelerate (Tuck) | Hold W |
| Brake/Slow | S |
| Jump | Space |
| Look Around | Mouse Free-Look |
| Spin Left/Right | Q/E or Mouse X (in air) |
| Grab Tricks | 1-4 Keys (Nose/Indy/Melon/Stale) |
| Pause/Menu | Esc or P |

### Xbox 360 Controller (Windows)

| Action | Button |
|--------|--------|
| Steer Left/Right | Left Stick |
| Accelerate (Tuck) | RT (Right Trigger) |
| Brake/Slow | LT (Left Trigger) |
| Jump | A Button |
| Look Around | Right Stick |
| Spin Left/Right | LB/RB (in air) |
| Flip (at ramp) | Left Stick Up/Down + A |
| Grab Tricks | D-Pad (Up/Down/Left/Right) |
| Pause/Menu | Start |

**Windows Setup:** Xbox 360 controllers are natively supported on Windows 10/11. Simply plug in via USB or connect wirelessly with an Xbox 360 Wireless Gaming Receiver. The game auto-detects the controller—no additional drivers needed. For wired controllers, Windows will automatically install the driver. For wireless, ensure the receiver is plugged in and the controller is synced (press the sync button on both receiver and controller).

### Generic Gamepad

| Action | Input |
|--------|-------|
| Steer Left/Right | Left Stick L/R |
| Accelerate (Tuck) | Right Trigger |
| Brake/Slow | Left Trigger |
| Jump | Face Button South (A/Cross) |
| Look Around | Right Stick |
| Spin Left/Right | Left/Right Bumpers (in air) |
| Flip (at ramp) | Left Stick Up/Down + Jump |
| Grab Tricks | D-Pad |
| Pause/Menu | Start/Options |

### Menus

| Action | Keyboard | Gamepad |
|--------|----------|---------|
| Move the cursor | W/S or Up/Down | D-Pad or Left Stick |
| Change a value (mode, volume, sensitivity, skin, trail) | A/D or Left/Right (hold to repeat a volume or the sensitivity) | D-Pad or Left Stick |
| Select | Enter or Space | A / Cross |
| Back, or resume from pause | Esc or P | B / Circle, Start |
| Ride again / menu (results screen) | R / M | A / B |

The mouse works everywhere: hover to move the cursor, click to select.

**Trick Inputs:** In air, combine spins (Q/E or Mouse X) + grabs for multipliers (e.g., 540 Indy = x5).

**Pro Tip:** Tuck + perfect carves = top speed (~120 km/h). Strafe mid-air for style.

## Mechanics

### Snowboarding Physics

- **Gravity-Driven Descent:** Auto-forward on slopes; steeper = faster. Powder slows you (~20% drag).
- **Carving & Momentum:** Lean into turns to build speed (+5 km/h per sustained carve). Over-lean past 45° = edge catch → wipeout.
- **Crashes:** Hit obstacles at >50 km/h = ragdoll spinout. Below 50 km/h = powder spray (minor slow, no fall).

**Speed Curve:**

| State | Speed (km/h) | Notes |
|-------|--------------|-------|
| Cruise | 40-60 | Flat/default |
| Tuck | 80-120 | Hold accelerate; max outrun |
| Carve Boost | +5 per turn | Sustained lean into slope |
| Powder Drag | -20% | Deep snow penalty |
| Wipeout Recovery | 0-30 | Ragdoll → stand-up |

**Carving Details:**
- Lean angle 0-30°: Normal steering, no bonus
- Lean angle 30-45°: Carve zone, +5 km/h per second held
- Lean angle >45°: Edge catch triggers, wipeout begins

### Jump Mechanics

- **Jump Height:** Base 2m from flat ground. Ramps add 1-6.5m depending on ramp type (see table below).
- **Charge Jump:** Hold jump to charge (max 1.5s). Full charge = +50% height/distance.
- **Late Release:** Releasing jump up to 0.12s after leaving the ground still jumps.
- **Airtime Windows:**
  - 0-0.5s: No tricks possible (too short)
  - 0.5-1.5s: Basic tricks (single spin or grab)
  - 1.5-3.0s: Combo tricks (spin + grab)
  - 3.0s+: Full combo potential (multiple spins + grab)
- **Landing:** Must be within 30° of slope angle for clean land. Steeper = stumble. Perpendicular = crash.

**Auto-Launch:** Park kickers and cornice drops pop you at the lip without a button press, as high as an uncharged jump off that ramp type. Hold jump through the lip to add your charge (up to +50%). The pop needs at least 6 m/s (about 22 km/h) and a heading within 30° of the kicker (45° for drops); slower or more sideways riders roll off the lip. Chute walls never auto-launch: press jump on the upper wall for the Half-pipe Lip bonus.

**Ramp Types:**

| Ramp Type | Height Boost | Speed Boost | Where | Notes |
|-----------|--------------|-------------|-------|-------|
| Small Bump | +1m | None | Small park kicker (0-5km) | An ollie off a park box also counts |
| Medium Ramp | +2m | +10 km/h | Medium park kicker (2km+) | Packed snow kickers |
| Large Kicker | +4m | +20 km/h | Large park kicker (5km+) | Biggest air of the park kickers |
| Half-pipe Lip | +3m | Maintains speed | Chute walls, press jump | Found in chutes |
| Cabin A-Frame | +3m | +15 km/h | Planned, not yet in the world | Abandoned cabin roofs, grindable peak |
| Cliff Jump | +6.5m | +25 km/h | Cornice drops (2km+) | Auto-launches off the knuckle |
| Log Ramp | +2m | +5 km/h | Planned, not yet in the world | Fallen trees angled upward |

**Park Kickers:**
- Snow wedges with flared 30° sides, so the only wall is the back face below the lip
- Small: 4m wide, 16° deck, lip about 1.8m above the snow
- Medium: 5m wide, 20° deck, lip about 3m above the snow
- Large: 6m wide, 24° deck, lip about 4.5m above the snow
- An orange stripe marks each lip; the landing zone beyond (long enough for a fully charged launch at top tuck speed, fanning out to cover 30° off-axis takeoffs) is kept clear of trees, rocks, rails and terrain-placed coins
- Kickers pop you even if you hopped just before the ramp: as long as the deck carries you up to the lip, it launches you

**Cabin A-Frames (planned):**
- Spawn in 3km+ zone near ruins
- Approach from downhill side to launch off roof peak
- Can grind the roof ridge (see Rails section)
- Miss the roof = crash through window (full ragdoll)

**Cornice Drops:**
- Snow tables shaped into the slope from 2km: a 72m run-up (100m from 5km), a 10m table, a knuckle at the lip, then a steep landing
- 5m tall (7m from 5km), full height across 24m and shouldering off over 22m either side
- Each 224x320m cell has a 35% chance of holding one (50% from 5km), unless a chute runs close by
- Auto-launch as a Cliff Jump (+6.5m, +25 km/h) when you cross the lip heading within 45° of straight downhill; hold jump through the lip to add your charge
- Orange marker poles stand either side of the lip, and the run-up and landing (out to about 130m past the lip, fanning out at 45° to cover angled takeoffs) are kept clear of trees, rocks, rails and terrain-placed coins

### Rails & Grinds

Grindable surfaces appear throughout the mountain. Approach and jump onto rails to grind for points and speed:

**Rail Types:**

| Rail Type | Length | Points/sec | Spawn Zone | Notes |
|-----------|--------|------------|------------|-------|
| Fallen Pine | 8-15m | 150 | 1km+ | Toppled trees, bark texture |
| Fence Rail | 5-10m | 200 | 2km+ | Wooden fence posts, weathered |
| Log Pile | 3-6m | 250 | 2km+ | Stacked lumber, unstable |
| Metal Barrier | 10-20m | 300 | 4km+ | Highway guardrails, rusted |
| Cabin Ridge | 6-12m | 350 | 3km+ | A-frame roof peaks |
| Pipe Rail | 8-15m | 400 | 5km+ | Industrial pipes, smooth |
| Chairlift Cable | 50-80m | 200-400 | 5km+ | See Chairlift section |

**Fallen Pine Trees:**
- Naturally toppled trees lying across the slope
- Bark provides good grip (no balance wobble)
- Branch stubs act as obstacles—jump over or bail
- Can spawn at angles (diagonal grinds)
- Occasional Y-splits let you choose left or right path

**Fence Rails:**
- Old ski area boundary fences
- Wooden posts every 3m (jump over while grinding)
- Some sections missing—gap jumps required
- Connect multiple fence segments for combo chains

**Log Piles:**
- Stacked cut lumber near abandoned camps
- Short but high-value grinds
- Unstable: wobble increases over time
- Launch bonus when exiting (+1m height)

**Metal Barriers:**
- Highway-style guardrails from mountain roads
- Longest common rail type
- Smooth surface = faster acceleration while grinding
- Rust patches cause micro-stumbles (visual only)

**Grind Mechanics:**

| Action | Effect |
|--------|--------|
| Jump onto rail | Start grind (must be within 0.5m of center) |
| Balance (L/R input) | Keep centered, prevent fall |
| Jump while grinding | Hop over obstacle or gap |
| No input | Gradual wobble, fall after 2s |
| Ollie off end | +200 bonus, extra height |

**Grind Combos:**
- Rail-to-rail transfers (jump from one rail to another): x2 multiplier
- Spin onto rail (180/360 entry): +500 bonus
- Grind + grab: +300 bonus (grab while grinding), once per grind
- Perfect dismount (ollie in last 0.5m): +200 bonus

**Park Boxes:**

Park lines carry three box types. They have solid decks you ride on top of, rather than rails you jump onto:

| Box | Length | Points/sec | Spawn Zone | Notes |
|-----|--------|------------|------------|-------|
| Fun Box | 18m | 400 | 0-5km | Ramp up, 12m flat deck, ramp down |
| Flat Box | 16.5m | 450 | 2km+ | Ramp up onto a 14m flat deck |
| Down Box | 18m | 500 | 2km+ | Ramp up onto a 14m deck that drops 0.8m more than the slope |

- **Entry:** Ride straight on from the lead-in ramp; no jump needed. The slide starts once you are on the deck heading within 50° of the box.
- **Heading Lock:** Within 1.3m of the box's centre line your heading follows the box and you are pulled back to the middle, so A/D only adjusts your grind balance. A BALANCE meter appears while you slide: the marker moves the way you push, drifts on its own, and turns red near either end or when you stop correcting. Keep it near the middle, because 2s without input (or leaning too far one way) makes you fall off and lose the slide.
- **Balance:** A/D balances as on rails, but at half the rail sensitivity, so boxes are more forgiving.
- **Clear Bonus:** +300 for riding at least 90% of the deck's length (landing near the end and riding off doesn't count).
- **Ollie Bonus:** +200 for an ollie off the last 20% of the deck. The ollie counts as a Small Bump ramp launch (+1m of pop, and flips are allowed), including a release just after the board leaves the end of the deck.
- **Grab Bonus:** One +300 grab bonus per grind.
- **Exit:** The slide ends 0.1s after you leave the deck, and slides shorter than 1.5m of deck don't count. Losing your balance forfeits the slide's points.
- Box slides and rail grinds show a HUD popup with the points scored.

### Crash & Recovery

- **Ragdoll Duration:** 2-4 seconds based on impact speed
- **Tumble Distance:** 50m (at 50 km/h) to 100m (at 100+ km/h)
- **Recovery Time:** 1.5 seconds to stand up after ragdoll stops
- **Invincibility:** 2 seconds of invincibility after standing (flashing visual)
- **Speed After Recovery:** Always resets to 30 km/h regardless of pre-crash speed

**Crash Triggers:**

| Cause | Result |
|-------|--------|
| Tree/Rock (>50 km/h) | Full ragdoll |
| Tree/Rock (<50 km/h) | Powder spray, -20 km/h |
| Edge catch (over-lean) | Tumble forward, half ragdoll time |
| Bad landing (>30° off) | Stumble, -30 km/h |
| Cornice drop | No crash: auto-launches at the lip (Cliff Jump); too slow or too sideways and you roll down the landing |

### Collision System

- **Player Hitbox:** Capsule, 0.5m radius around rider center
- **Tree Hitbox:** Cylinder, 0.3-0.8m radius (varies by tree size)
- **Rock Hitbox:** Box/sphere, 0.5-2m (varies by rock size)
- **Grazing:** If overlap <0.1m at <50 km/h, triggers powder spray instead of crash
- **Powerup Collection:** 1.5m radius magnetic pull when in combo

### Day/Night Cycle

The mountain lives through a day as you descend. `SkyModel` turns the distance into a sun (or moon) direction, light colour and strength, ambient light, sky colour and a visibility range, blending smoothly from one phase to the next over the half kilometre either side of each boundary:

| Distance | Time of Day | Visibility | Notes |
|----------|-------------|------------|-------|
| 0-3km | Dawn | 150m | Low warm sun square across the run, long shadows, pink haze |
| 3-6km | Midday | 200m (max) | High sun, clearest view |
| 6-10km | Dusk | 120m | Low golden sun ahead of you, then red, then gone |
| 10km+ | Night | 80m with the headlamp, 40m without | Dim blue moonlight |

A banner announces each new phase. Every run starts again at dawn.

**What is implemented:**
- The sun moves and changes colour with distance, so shadows swing round and lengthen through the day; it fades out completely at sunset before the moon takes over. It is kept where it actually lights the slope you are on (never low behind the hill), and at a level where sunlit snow stays just inside white and keeps its shape
- Ambient light and the sky follow the same curve. The sky is a dome around the camera (`SkyDome`, drawn by `SkyBackdrop`): the fog colour in a band just above the slope's horizon, so the slope still fades into it without a seam, rising to a deeper colour overhead, with a glow around the sun or moon
- The sun and the moon are discs in the sky, in the direction the light actually comes from, each with a soft halo; the sun sinks behind the ridges ahead at dusk
- Three layers of far ridges ring the horizon, each paler than the one in front, with the summit you came from behind you
- In Storm Mode the sun, moon, stars and ridges fade out and the whole sky closes to the fog colour
- Snow falls around you all the time; the flakes stay where they fell, so riding through them reads as speed

**Night:**
- The headlamp is a spot light on the camera. It is the 10km unlock: the first time you reach night you ride it without one (40m of visibility); from then on it switches on by itself as night falls and you can see 80m. The lamp itself lights the snow for about ten metres and picks trees out of the dark at twenty or thirty; the rest of the 80m is the fog lifting, so on a quality tier with additional lights switched off only the visibility changes
- 320 stars come out as the sun goes down
- The headlamp's beam has a soft edge (a 6° bright core widening to the full cone), so it lays a pool of light ahead instead of burning the snow at your feet to white
- Moon phases and the aurora are not implemented yet (the aurora shader exists but nothing uses it)

### Fog System

Fog is what limits how far you can see, so you react rather than plan.

- "Visibility" is the distance at which fog hides half of what is there; at twice that distance almost nothing is left. The scene uses exponential-squared fog and only its density and colour are driven (`SkyModel.FogDensity`)
- The fog colour is the sky colour for the time of day
- Storm Mode caps visibility at 50m whatever the time of day
- Not implemented yet: fog that changes with the terrain (forest, chutes, ridges), rolling fog banks, and limited rear visibility

### Procedural Terrain Generation

**Infinite Heightmap:** 256x256m chunks: a noise base on a steady 0.15 grade (0.15m drop per metre, about 8.5°). Terrain features are added on top as pure world-space height terms (`TerrainFeatures`), so chunk seams line up exactly. They fade in from 320m, leaving the spawn area untouched:
- **Rollers:** 60m-wavelength whoops across the fall line (±1m, up to ±1.6m from 5km), on about a third of the slope
- **Chutes:** Meandering halfpipe channels in lanes every 288m (55% of lanes, along about half their length), 32m wide and 4.5-6.5m deep, with walls no steeper than 34°
- **Drops:** Cornice tables from 2km (see Cornice Drops above)

**Park Lines:** Kickers and boxes laid down the fall line (`ParkFeatureBuilder`), planned per chunk and deterministic for a given seed and chunk coordinate. Every chunk below the spawn row has 1/2/3 line slots (Tutorial/Forest/Extreme), each filled 70% of the time; the first line straight ahead of the spawn (a small kicker, then a fun box, from about 0.2km) always appears where the terrain allows. Lines steer clear of rollers, chutes and drops. Trees, rocks, rails and terrain-placed coin trails are kept out of chutes, drops and park landing zones (the rider-following coin lines from `PowerupSpawner` can still cross them).

**Variety Over Distance:**
- 0-2km: Tutorial slopes, sparse trees (about 3 per hectare)
- 2-5km: Dense forests (about 10 trees per hectare), jumps
- 5km+: Extreme terrain (about 5 trees and up to 2 rocks per hectare), powder fields, abandoned chairlifts

Trees stand in groves some 60-90m across, with open glades between them to ride through.

**Seeding:** Daily global seed for leaderboards + player-custom seeds.

### Abandoned Chairlifts

Derelict ski infrastructure appears in the 5km+ zone, serving as both obstacles and trick opportunities:

**Not in the game yet.** The tower and chair have prefabs and models, and the cable has a rail type with its score, but nothing places chairlifts on the slope. The rest of this section is the design.

**Structure:**
- Towers: 15m tall steel pylons, spaced 50-80m apart
- Cable: Steel cable runs between towers at 8m height
- Chairs: 2-person chairs hang from cable every 10m, swaying slightly

**Cable Grinding:**

Jump onto the cable from a ramp or high point to grind:

| Grind Duration | Points | Speed |
|----------------|--------|-------|
| 0-2 seconds | 500 base | Maintains entry speed |
| 2-5 seconds | +200/sec | Gradual acceleration (+5 km/h/sec) |
| 5+ seconds | +400/sec | Max grind speed (80 km/h) |

- **Entry:** Must hit cable within 1m of center; too far off = miss and fall
- **Balance:** Slight left/right input keeps you centered; no input = slow wobble
- **Exit:** Jump off anytime, or auto-dismount at tower (launches you forward)
- **Chair dodge:** Chairs are obstacles while grinding—jump over or bail before impact

**Night Lighting:**

At night (10km+), chairlifts become beacons:

| Element | Lighting |
|---------|----------|
| Safety bars | Neon glow (pink/cyan alternating per chair) |
| Towers | Red warning lights at top (blink every 2s) |
| Cable | Faint reflective shimmer in moonlight |
| Tower base | Floodlight pools (30m radius, warm yellow) |

- Neon chairs visible at 100m through fog
- Tower lights help navigation in darkness
- Grinding the cable at night leaves a neon trail matching your board trail color

### Sasquatch Chase

- **Spawn:** 5km mark—roar SFX, fog parts, eyes glow in distance.
- **AI Behavior:**
  - Pathfinds via A* on terrain mesh (NavMesh-based)
  - Base speed: 90 km/h (foot bounds + unnatural stamina)
- **Rubber-Banding:** Distance target 400m avg.

| Player Lead Distance | Sasq Speed Mod |
|----------------------|----------------|
| >800m ahead | +30% (bursts) |
| 200-800m ahead | Base (90 km/h) |
| <200m ahead | -20% (tired) |

- **Catches you?** Game Over screen with slow-mo squash.
- **Visuals:** 3m tall, furry beast with snowboard? No—raw primal chase (bounds over powder, smashes trees). Its animated body wears models built in code (`SasquatchArt`): a scowling brow over glowing eyes, a face plate with a muzzle, nose and fangs, a crest and beard, a shoulder mane with tufts down the spine, and claws on its hands and feet. The fur pieces take the colour of the chosen skin.

## Trick System

### Complete Trick List

**Spins (Q/E or Bumpers):**

| Trick | Rotation | Points | Min Airtime |
|-------|----------|--------|-------------|
| 180 | Half rotation | 500 | 0.5s |
| 360 | Full rotation | 1,500 | 1.0s |
| 540 | 1.5 rotations | 3,000 | 1.5s |
| 720 | 2 rotations | 5,000 | 2.0s |
| 900 | 2.5 rotations | 8,000 | 2.5s |
| 1080 | 3 rotations | 12,000 | 3.0s |

**Grabs (1-4 Keys or D-Pad):**

Grab points are based on timing—waiting longer before initiating the grab scores higher:

| Trick | Input | Description |
|-------|-------|-------------|
| Nose Grab | 1 / D-Up | Grab front of board |
| Indy Grab | 2 / D-Right | Grab toe edge, between bindings |
| Melon Grab | 3 / D-Left | Grab heel edge, between bindings |
| Stalefish | 4 / D-Down | Grab heel edge, behind back foot |

**Grab Timing Points:**

| Grab Start | Points | Difficulty |
|------------|--------|------------|
| 0-0.3s into air | 150 | Easy (panic grab) |
| 0.3-0.6s into air | 300 | Standard |
| 0.6-1.0s into air | 450 | Skilled |
| 1.0s+ into air | 600 | Expert (late grab) |

**Grab Hold Bonus:** +50 points per 0.5s held (max 2s hold = +200 bonus)

**Flips (W+Jump or Up+Jump at ramp):** Kickers and drops also pop you at the lip without a jump press. W and S double as tuck and brake, so if you were already holding one when the lip launched you, release it and press it again in the air to flip (the other key flips straight away, and so does holding Jump through the lip).

| Trick | Points | Requirement |
|-------|--------|-------------|
| Frontflip | 2,000 | Any ramp launch (park kicker, cornice drop, chute-wall lip, box ollie) |
| Backflip | 2,000 | Any ramp launch (park kicker, cornice drop, chute-wall lip, box ollie) |
| Double Front | 5,000 | Any ramp launch with about 1.9s of air for two rotations (large kicker, cornice drop, or a charged medium kicker) |
| Double Back | 5,000 | Any ramp launch with about 1.9s of air for two rotations (large kicker, cornice drop, or a charged medium kicker) |

### Combo System

**Chain Rules:**
- Combos chain when you land a trick and immediately jump again within 1 second
- Combo counter resets on: crash, 1+ second ground time, or bad landing
- Each trick in chain adds to multiplier

**Combo Multipliers:**

| Chain Length | Multiplier |
|--------------|------------|
| 1 trick | x1 |
| 2 tricks | x1.5 |
| 3 tricks | x2 |
| 4 tricks | x2.5 |
| 5+ tricks | x3 (max) |

**Repetition Penalty:**

Repeating the same trick consecutively degrades its point value—variety is rewarded:

| Same Trick in a Row | Point Modifier |
|---------------------|----------------|
| 1st-2nd time | 100% (full points) |
| 3rd time | 50% points |
| 4th time | 25% points |
| 5th+ time | 10% points (minimum) |

*Note: The counter resets when you perform a different trick. Spins of different degrees count as different tricks (e.g., 360 → 360 → 540 resets the penalty on the 540).*

**Clean Land Bonus:** +500 points for landing within 15° of slope. Requires completing rotation before touchdown.

**Style Bonuses:**

| Condition | Bonus |
|-----------|-------|
| Spin + Grab same jump | x1.5 to that trick |
| Flip + Spin same jump | x2 to that trick |
| Flip + Spin + Grab | x3 to that trick |
| Grab held until landing (release in last 0.3s) | +100 points |

## Scoring System

- **Primary: Distance** – Real-time km counter. High score = farthest run.
- **Trick Score** – Separate total/this-run counter.

| Trick Type | Base Points | Combo Multiplier |
|------------|-------------|------------------|
| Basic Jump (no trick) | 100 | x1 |
| Single Spin (180-360) | 500-1,500 | x2 (chain 3+) |
| Big Spin (540+) | 3,000-12,000 | x2 (chain 3+) |
| Grab (timing-based) | 150-600 (+hold bonus) | x1.5 airtime |
| Flip | 2,000-5,000 | x2 |
| Full Combo (Spin + Grab + Clean) | Sum + bonuses | x5 max |

**Total Run Score:** Distance x (1 + Tricks/10000) x the run's multipliers – Encourages style without sacrificing survival.

**Multipliers:**
- **No-Crash Streak:** +0.1 for every whole km of the run's longest stretch without a wipeout, up to x2.0 at 10 km (3.5 km clean is x1.3). It is the longest stretch that counts, not the last one, so the wipeout that lets the Sasquatch catch you does not cost you the bonus.
- **Speed:** x1.5 if the run averaged 100 km/h or more down the mountain (distance over time on the board). Runs shorter than 1 km do not count.
- **10 Coins:** from the 10th coin of a run, trick and grind points are doubled for the rest of that run (x4 while a Golden Board is also active). The HUD announces it, and the trick score's caption shows the multiplier in force.

The streak and speed multipliers apply to the total at the end of the run; the results screen lists the ones that applied on its Bonus line.

## Powerups & Collectibles

**Spawn Rates:**

| Distance | Powerup Chance | Coin Density |
|----------|----------------|--------------|
| 0-2km | Every 200m | 10 per 100m |
| 2-5km | Every 300m | 8 per 100m |
| 5km+ | Every 500m | 5 per 100m |

- **Golden Board:** x2 trick and grind points (10s duration).
- **Nitro Tuck:** +50 km/h instant boost (5s duration).
- **Repellent Cloud:** Sasquatch slows 50% (15s duration). Does not stack.
- **Coins:** 50 trick pts each. During active combo, coins within 5m are magnetically pulled toward you. The 10th coin of a run doubles trick and grind points for the rest of it (see [Scoring System](#scoring-system)).

## Game Modes

Pick the mode on the title screen (A/D on the mode row). Locked modes are shown with the distance that unlocks them.

### Standard Mode
The default endless run experience. Survive as long as possible, rack up distance, and escape the Sasquatch.

### Avalanche Mode (15km unlock)
Everything in Standard, plus boulders rolling down the mountain from behind you.

- From 0.4km, waves of 1-3 boulders come down every 4.5-9.5 seconds (faster and bigger the further you get, full strength by 8km)
- Each wave is sent from 75m uphill and gains on you at a fixed 16-22 m/s whatever you do, so it arrives 3.5-4.5 seconds after its warning: an alarm sounds, a rumble builds, and a BOULDER alarm shows on the side of the screen each one will pass. When one is coming down your own line, both sides read BEHIND YOU with arrows pointing the ways out. A boulder on each side shows two BOULDER alarms: the gap between them is the place to be
- Every boulder holds a straight line down the slope. A wave always leaves at least 5m of clear snow between its boulders, so there is always somewhere to go
- Get caught and you wipe out like any other crash, with the Sasquatch still coming. A boulder that misses by less than 2.5m pays a +300 Close Call; being high enough in the air for one to pass under you pays a +2,500 Boulder Hop. Both add to the trick score without counting as tricks landed
- Boulders flatten the trees in their path, then roll on ahead of you

### Storm Mode (20km unlock)
Everything in Standard, in a blizzard.

- Visibility is capped at 50m, the light is flat and grey, and the snowfall is heavy
- Gusts shove you sideways: 3.5-8 seconds of calm, then a GUST COMING warning (with a rising whoosh) on the side you are about to be pushed toward, then 2-3.5 seconds of wind that builds and fades smoothly. Gusts peak at 4 m/s sideways early on and 7.5 m/s by 8km
- Tucking gives the wind less to push on (60% of the shove); in the air it has nothing to push against (140%). On a rail or box it is held to 50% so a grind can still be balanced, and a rider who is down is barely moved (20%). Moving between these is eased over a fraction of a second, so taking off out of a tuck is not a sideways jolt
- The first gust waits 8 seconds, so the run starts calm

## Game Over & Progression

**Defeat:** The Sasquatch reaches you → it lunges, and the results screen fades in. Ending the run from the pause menu shows the same screen ("RUN OVER"); restarting or quitting mid-run still banks the distance.

**Back to the menu:** MENU on the results screen takes the rider back to the top of the mountain, so the title screen always sits over the start line at dawn, the same view the game boots into. The finished run is not recorded a second time, and the powerups and coin lines spawned for it are removed.

**The results screen shows:** distance, trick score, tricks landed, best combo, top speed, coins (and whether the coin bonus kicked in), time, the score multipliers that applied and the total score; whether it was a new best distance or trick score (with the previous best); the run's rank on the local leaderboard; anything it unlocked; and the achievements earned along the way.

**Unlocks (local/savefile):** everything follows your best distance. Modes are picked on the title screen and the headlamp switches itself on; skins and trails are picked in Settings.

| Distance PB | Unlock |
|-------------|--------|
| 5km | Sasquatch skins: Classic Yeti (white fur), Abominable (blue-grey fur, ice-blue eyes) |
| 10km | Headlamp: comes on by itself at night, 80m of visibility instead of 40m |
| 15km | Board trail: Fire (orange) + Avalanche Mode |
| 20km | Board trail: Rainbow (its colour runs round the hues, once every three seconds) + Storm Mode |
| 25km | Board trail: Lightning (thin, bright, pale blue-white) |
| 30km | Golden Sasquatch skin (gold fur with a faint glow, amber eyes) |

**Skins and trails:** the SASQUATCH and BOARD TRAIL rows in Settings step through what you have unlocked (A/D, Enter or a click). Locked ones are skipped; the line under the rows says how many you have and the distance that unlocks the next. The choice is saved with the other settings, and the original brown Sasquatch and no trail are always available.

- A skin is the same Sasquatch with its fur and eyes recoloured: there are no separate models. It changes as soon as you pick it, from the pause menu too.
- A trail is a glowing ribbon laid from the tail of the board while it is on the snow in a run (not in the air, on a rail or box, or during a wipeout) that tapers away behind you. Each landing starts a new stretch, and each run starts with none. There are no particles or sparks. You ride in first person and the trail is behind you: you see it when you look back, or when a flip or a wipeout turns the view. Nothing else in the game reacts to it.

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
| Rail Rider | Grind for 100 total meters |
| Night Owl | Survive past 10km in Night Mode |
| Avalanche Survivor | Survive 5km in Avalanche Mode |
| Storm Chaser | Survive 5km in Storm Mode |
| Speed Demon | Reach 120 km/h |
| Close Call | Escape when proximity bar is pulsing red |
| Old Friend | Unlock the Classic Yeti skin |
| Golden Legend | Unlock the Golden Sasquatch |
| *(hidden)* | One more, for bailing out at the right moment |

Distance achievements unlock as you pass the mark, with a toast on the HUD; the rest unlock when their condition is met. Runs you end, restart or quit from the pause menu count too.

---

## Technical Documentation

### Project Architecture

Shredsquatch uses a modular architecture with assembly definitions for clean dependency management:

```
Assets/
├── Scripts/
│   ├── Core/              # GameManager, GameState, GameSettings, Constants, error handling
│   ├── Player/            # PlayerController, physics, input, camera, crash handling
│   ├── Tricks/            # TrickController, TrickData, RailGrindController, GrindSurface
│   ├── Terrain/           # TerrainGenerator, TerrainChunk, TerrainFeatures, ParkFeatureBuilder, NoiseGenerator
│   ├── Sasquatch/         # SasquatchAI, SasquatchAnimator, SasquatchSkinManager
│   ├── Powerups/          # PowerupBase, individual powerups, spawner
│   ├── Modes/             # Avalanche (AvalancheSim + AvalancheDirector), Storm (WindModel + StormDirector)
│   ├── UI/                # HUDController, GameFlowUI (menus), TutorialPrompts, UiFactory
│   │   └── Layout/        # Engine-free screen layouts (HudLayout, MenuLayout) and their solver
│   ├── Audio/             # AudioManager, GameAudioDirector
│   │   └── Synth/         # Engine-free synthesis of every sound and music track
│   ├── Progression/       # AchievementManager, LeaderboardManager
│   ├── Configuration/     # PrefabRegistry, audio/visual configs
│   ├── Art/               # Engine-free low-poly models: ModelBuilder, ArtLibrary, SasquatchArt, GroundScatter
│   ├── Procedural/        # ArtMeshFactory, ModelArt, GroundDetail, ProceduralAssetFactory, mesh generation
│   ├── Rendering/         # EnvironmentController, SkyModel, SkyDome, SkyBackdrop, ShaderManager
│   └── Editor/            # Editor tools, validators, scene wiring
├── Shaders/               # 9 custom URP shaders
├── Prefabs/               # Prefabs with simple collision shapes; `ModelArt` swaps in their code-built model at runtime
├── Scenes/                # GameScene.unity
├── Audio/                 # Music/ and SFX/ placeholder WAVs (silent, unused)
├── Materials/             # 20+ materials
├── Input/                 # Input action mappings
└── Settings/              # Project configuration
```

### Assembly Definitions

| Assembly | Purpose |
|----------|---------|
| Shredsquatch | All runtime code (Core, Player, Tricks, Terrain, Sasquatch, Powerups, UI, Audio namespaces) |
| Shredsquatch.Editor | Editor-only tools and utilities |
| Shredsquatch.Tests.PlayMode | Play mode tests |
| Shredsquatch.Tests.Editor | Editor tests |

Runtime code is intentionally a single assembly: the gameplay systems are
tightly interconnected (e.g. GameFeedback is called from Player, Tricks, and
Powerups while itself referencing Player types), so per-feature assemblies
would create circular references. Namespaces still separate the modules.

### Custom Shaders

9 custom URP shaders for enhanced visual effects:

| Shader | Description |
|--------|-------------|
| SnowSparkle | Sparkle effect on snow, intensity varies with sun angle |
| SnowTracks | Dynamic snow displacement for board trails |
| SasquatchFur | Fur rendering with eye glow and frost effects |
| CoinGlow | Animated glow effect for collectibles |
| PowerupGlow | Pulsing glow for powerup items |
| TrailFire | Fire particle trail effect |
| TrailRainbow | Rainbow cycling color trail |
| TrailLightning | Electric blue lightning trail with sparks |
| AuroraBorealis | Northern lights sky effect for night mode |

Only the URP Lit materials are in use so far. The custom shaders and `ShaderManager` are written but nothing in the scene uses them yet; the board trails in the game are URP Lit ribbons with emission, not the Trail shaders.

### Audio

The project ships no recorded audio (the WAV files under `Assets/Audio` are silent placeholders). Everything you hear is synthesized when the game starts by `Shredsquatch.Audio.Synth`, an engine-free DSP library:

- **Effects:** jump, soft and hard landings, wipeout, recovery, near miss, grab, trick stingers, a combo pluck that climbs the pentatonic scale a step per link, grind start/end/fail, coin (climbing through a streak in steps that keep it in the music's key), each powerup, powerup expiry, menu sounds, run start, game over, new best, achievement, and the mode hazards
- **Loops mixed to what the rider is doing:** wind by speed (louder in the air and under Nitro), the board on snow by speed, edge angle and braking, the grind scrape (duller on boxes), a low rumble for boulders, and the storm
- **The Sasquatch:** an entrance roar that fills the valley, then footfalls, breathing and snarls placed where it is, so it can be heard closing in from behind, plus a heartbeat that speeds up inside 150m
- **Music:** a menu theme, a riding track and a chase track in the same key; the chase track takes over when the Sasquatch is within 300m and hands back beyond 450m. Music ducks under the pause menu and stops for the results

Clips are generated a few milliseconds per frame behind the title screen: the menu's sounds and theme first, then the loops and the riding track, then the effects (an effect asked for early is rendered on the spot). If a run starts before the riding track is ready, the menu theme carries on until it is. Volumes (master, music, effects) are in Settings.

### Key Systems

**GameManager (`Core/GameManager.cs`)**
- Central game controller and state machine
- Handles game states: MainMenu, Playing, Paused, GameOver
- Manages run statistics and progression
- `OnRunStarted` and `OnReturnedToMenu` are the two moments the world goes back to the start line (rider, terrain, camera, pickups); only the first starts a run
- Singleton pattern for global access

**PlayerController (`Player/PlayerController.cs`)**
- Main player orchestrator
- Coordinates SnowboardPhysics, JumpController, CrashHandler
- Works with PlayerInput for control handling

**TrickController (`Tricks/TrickController.cs`)**
- Trick execution and combo tracking
- Processes spin/grab/flip inputs
- Manages repetition penalties and style bonuses

**RiderAnimator (`Player/RiderAnimator.cs`)**
- Builds the rider's body (legs, boots, arms, gloves; shadow-only torso and head) around the board and first-person camera
- Poses it every frame from physics, jump, trick, rail and crash state via `RiderPoseSolver` (`Player/RiderPose.cs`)
- Flips and wipeouts rotate the view with the body; grabs tip the view down to the hand on the board

**The art kit (`Art/`, `Procedural/ArtMeshFactory.cs`, `Procedural/ModelArt.cs`)**
- `ModelBuilder` assembles flat-shaded low-poly models from tubes, cones, boxes and balls as plain data (`ArtModel`: named parts, each one colour and finish); `ArtLibrary` holds the models, several variants of each kind
- `ArtMeshFactory` turns a model into shared meshes and URP Lit materials; `ModelArt` sits on a prefab, hides its placeholder shapes and shows the model in their place. The colliders, tags and layers on the prefab are untouched, so gameplay is the same
- If a model cannot be built the prefab keeps its placeholder shapes and one warning is logged

**SasquatchAnimator (`Sasquatch/SasquatchAnimator.cs`)**
- Replaces the placeholder capsule with an animated body, then dresses it with the `SasquatchArt` models (head, mane, claws) parented to the bones
- `SasquatchGait`: a loping bound matched to ground speed, plus roar, repelled and lunge actions

**Cosmetics, SasquatchSkinManager and BoardTrail (`Core/Cosmetics.cs`, `Sasquatch/`, `Player/`)**
- `Cosmetics` is the engine-free table of skins and trails: their colours, the best distance that unlocks each, and the rule for stepping through the unlocked ones (what the Settings rows use)
- `SasquatchSkinManager` recolours the body `SasquatchAnimator` builds (a tinted copy of its fur material, and the eye glow) to the chosen skin, and follows the setting live
- `BoardTrail` lays the chosen trail: two `TrailRenderer` ribbons used in turn, so a jump leaves a gap instead of a line through the air

**SasquatchAI (`Sasquatch/SasquatchAI.cs`)**
- Chase AI with rubber-band mechanics
- NavMesh-based pathfinding
- Dynamic speed adjustment based on player distance

**TerrainGenerator (`Terrain/TerrainGenerator.cs`)**
- Infinite procedural terrain with chunking system
- Perlin noise-based height generation plus world-space terrain features (`TerrainFeatures`)
- Park lines of kickers and boxes built in code per chunk (`ParkFeatureBuilder`)
- Ground cover per chunk (`GroundScatter` picks the places, `GroundDetail` shows them): snow drifts, grass tufts, pebbles and twigs, kept off the park lines, chute floors and drop landings, and drawn only within 240 m of the camera
- 512 m load distance, 768 m unload distance (circular, with hysteresis)

**ShaderManager (`Rendering/ShaderManager.cs`)**
- Runtime shader property management
- Not in the scene yet: nothing calls it

**HUDController, GameFlowUI and UiFactory (`UI/`)**
- Every screen is described as plain data in `UI/Layout` (`HudLayout`, `MenuLayout`): nodes placed with anchors, pivots and offsets on a 1920x1080 reference canvas
- `UiFactory` turns a layout into uGUI objects on a runtime canvas, so the scene needs no UI wiring; `UiLayoutSolver` solves the same data without Unity, which is how the layouts are tested for clipping and overlap at several aspect ratios
- `HUDController` drives the in-run HUD; `GameFlowUI` shows the title, pause, results and settings pages from the game state and owns the pause key

**AudioManager and GameAudioDirector (`Audio/`)**
- `AudioManager` synthesizes the clips a few milliseconds per frame, plays one-shots, mixes the looping beds and crossfades the music
- `GameAudioDirector` decides what plays: it listens to the rider, the tricks, the pickups and the Sasquatch

**EnvironmentController and SkyModel (`Rendering/`)**
- `SkyModel` is the day/night curve as pure functions of distance; `EnvironmentController` applies it to the sun, ambient light, fog and sky, runs the headlamp and the snowfall, and applies Storm Mode's visibility
- `SkyDome` is the sky's geometry and colours as pure functions of the sky state (dome gradient, sun and moon disc, stars, ridges), measured from the slope's tilted horizon; `SkyBackdrop` draws it around the camera after the opaque geometry, unlit and behind everything

**AvalancheDirector and StormDirector (`Modes/`)**
- Each mode's rules live in an engine-free core (`AvalancheSim`, `WindModel`) that is deterministic for a seed; the directors give the boulders bodies, push the rider, and drive the warnings and sound

**SceneInitializer (`SceneInitializer.cs`)**
- Wires the scene at boot and creates everything that is built in code: audio, HUD, menus, progression managers, environment and game modes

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
- Ragdoll physics for crashes using configurable joints

### Performance Optimizations

- Chunk-based terrain streaming (load 512 m around the rider, unload beyond 768 m)
- Shader property caching via PropertyToID
- 60 FPS target for WebGL
- Performance monitoring with quality scaling (PerformanceMonitor.cs)

### Export Targets

| Platform | Status |
|----------|--------|
| WebGL | Primary target, 60fps, HTML5/WebGL 2.0 |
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

### Save System

- JSON in PlayerPrefs: bests (distance, trick score, combo), lifetime totals (runs, distance, coins) and unlocks
- Achievement state and the local leaderboard
- Settings (volumes, look sensitivity, rumble, the chosen Sasquatch skin and board trail) and the last mode played

### Testing

- **In Unity:** Window → Testing → Test Runner runs the Edit Mode and Play Mode suites under `Assets/Tests`. From a shell, with `Unity` standing for the Editor binary:

```bash
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults editmode.xml
```

```bash
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults playmode.xml
```

- **Without Unity:** the gameplay rules that do not touch the engine are kept in engine-free classes, and their Edit Mode tests also run on plain .NET:

```bash
dotnet test Tools/LogicTests
```

That covers the UI layouts (every screen stays on the canvas and nothing overlaps at 16:9, 16:10, 21:9 and 4:3), the day/night curve, the sky dome, the models (sound triangles facing outward, sizes that match their colliders, pickups inside their triggers), the ground cover, Avalanche and Storm Mode's rules, progression and unlocks, the run score, which skins and trails can be picked, the terrain feature math and the sound synthesis. CI runs it on pushes and pull requests to the main branches.

---

## Credits

- Inspired by SkiFree (Chris Pirih, 1991)
- Art/SFX: CC0 + custom
- Code: Open-source MIT license

---

*Shred far. Squatch hard.*
