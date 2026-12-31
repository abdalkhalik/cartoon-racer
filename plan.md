# Cartoonish Car Racing Game Plan

The [Phase 6 roadmap and test plan](docs/PHASE6.md) covers work after version 1.5. The notes below preserve the original design and early test history.

## 1. Core Game Concept

A colorful arcade racing game where the player races against AI competitors on fun tracks filled with obstacles and power-ups.

The goal is to finish first, avoid hazards, collect powers, and use them strategically against opponents.

## 2. Player Car

- WASD or arrow-key movement
- Acceleration, braking, steering, and drifting
- Cartoon squash-and-stretch effects
- Boost meter
- Health or shield system
- Third-person camera following the car

## 3. AI Competitors

Each AI car should:

- Follow track waypoints
- Avoid obstacles
- Chase the player when nearby
- Use power-ups
- Have different personalities: speedy, aggressive, defensive, and beginner
- Make small mistakes so they feel fun instead of perfect

## 4. Power-Ups

- Turbo boost
- Temporary shield
- Homing rocket
- Banana peel trap
- Oil puddle
- Shockwave push
- Freeze opponent
- Magnet for collecting nearby coins
- Giant mode
- Short-distance teleport

Power-ups should appear in colorful floating boxes along the track.

## 5. Obstacles

- Rolling boulders
- Spinning hammers
- Moving walls
- Slippery puddles
- Ramps and jumps
- Falling objects
- Traffic cones
- Breakable barriers
- Speed ramps
- Narrow bridges
- Fans that push cars sideways

Obstacles should be exaggerated, bright, and easy to understand visually.

## 6. Tracks

### Sunny Meadow

Grass, flowers, hills, wooden fences, and simple jumps.

### Candy Canyon

Giant candy decorations, ramps, chocolate rocks, and colorful bridges.

### Robot Factory

Conveyor belts, lasers, moving platforms, and mechanical obstacles.

Each track should include a start line, checkpoints, shortcuts, laps, a finish line, and hidden collectibles.

## 7. Game Modes

### First Version

- Single race
- Three laps
- Four AI competitors
- First-place victory screen
- Restart button

### Later Additions

- Time trial
- Tournament mode
- Split-screen multiplayer
- Car customization
- Boss races

## 8. Visual Style

- Bright saturated colors
- Rounded shapes
- Oversized wheels and headlights
- Simple low-poly models
- Exaggerated particles
- Cartoon sound effects
- Bouncy animations
- Confetti and fireworks at the finish

## 9. Unity Systems

Recommended systems:

- `PlayerCarController`
- `AICarController`
- `WaypointTrack`
- `RaceManager`
- `CheckpointManager`
- `PowerUpManager`
- `ObstacleController`
- `CameraFollow`
- `UIManager`
- `AudioManager`

Suggested scene structure:

```text
Game
├── RaceManager
├── Track
│   ├── Road
│   ├── Checkpoints
│   ├── Obstacles
│   └── PowerUps
├── Cars
│   ├── PlayerCar
│   ├── AI_Car_01
│   ├── AI_Car_02
│   └── AI_Car_03
├── Main Camera
└── UI
```

## 10. Development Milestones

### Phase 1 — Playable Prototype ✅ COMPLETED

- [x] Improve the current car — rebuilt in code (`CarVisualBuilder`): rounded nose/tail caps, oversized headlights, spoiler, exhausts, wobbly antenna, chrome bumpers, oriented forward = +Z. The original hand-placed car is preserved at `Assets/Prefabs/Legacy_CartoonCar.prefab`.
- [x] Add player movement — `CarController` (raycast-spring arcade physics) + `PlayerCarController` (new Input System: WASD/arrows, Space to drift, Shift to fire a power-up, gamepad supported).
- [x] Add camera follow — `CameraFollow`: chase cam that leans out in corners, widens FOV with speed, shakes on impact, orbits on menus.
- [x] Add a finish line and laps — `TrackBuilder` builds a checkered line and arch; `RaceManager` counts three laps.
- [x] Add one AI car — `AICarController` (the field is now four rivals; see Phase 2).

### Phase 2 — Racing Systems ✅ COMPLETED

- [x] Add checkpoints — 12 trigger gates per lap (`Checkpoint`); out-of-order gates are ignored, so shortcutting backwards does not count.
- [x] Add race positions — live sorting every 0.2 s in `RaceManager.UpdatePositions`.
- [x] Add three AI cars — four rivals actually spawn, each with a personality: Speedy, Aggressive, Defensive, Beginner.
- [x] Add a start countdown — animated 3-2-1-GO with synthesised beeps.
- [x] Add win and lose screens — results board with finishing order, per-racer times, "RACE AGAIN" and "MAIN MENU".

### Phase 3 — Powers ✅ COMPLETED

All ten powers from section 4 are implemented in `PowerUpUser` / `PowerUpEffects`:

- [x] Add boost — Turbo, plus a drift-charge mini-boost when you release the handbrake.
- [x] Add shield — absorbs one hit, shows a pulsing bubble.
- [x] Add projectile power — homing rocket with a flame trail and an explosion that knocks cars spinning.
- [x] Add traps — banana peel (spin-out) and oil slick (slither + slow).
- [x] Add power-up pickups — floating, spinning question boxes with position-weighted odds, so back-markers get the spicier powers.
- [x] Also: shockwave, freeze, magnet, giant mode, short-range warp, and collectible coins that nudge your top speed up.

### Phase 4 — Obstacles ✅ COMPLETED

- [x] Add moving obstacles — rolling boulders, spinning hammers, sliding walls, falling crates.
- [x] Add ramps — sunken take-off ramps plus glowing speed ramps that hand out a free boost.
- [x] Add slow zones — slippery puddles, and grass/dirt that costs speed via `OffRoadSurface`.
- [x] Add breakable objects — wooden barriers that burst into physics chunks (giant mode ploughs through them for free).
- [x] Add obstacle warning signs — a diamond sign is placed ahead of every hazard; friendly hazards get a blue sign.
- [x] Also: traffic cones, and sideways-pushing fans.

Note: the big moving hazards use trigger volumes with an impulse rather than solid kinematic colliders, because a swinging solid collider could pin a car against a wall and end its race.

### Phase 5 — Polish ✅ COMPLETED

- [x] Add animations — squash-and-stretch under acceleration and on landing, spinning/steering wheels, wobbling antenna, brake lights, bouncy UI pops.
- [x] Add particles — exhaust puffs, boost flames, drift sparks, landing dust, explosions, pickup sparkles, finish-line confetti (`FX`).
- [x] Add sound effects — every sound is synthesised at runtime in `AudioManager` (no audio files): pickups, coins, boosts, rockets, explosions, freeze, countdown, lap chime, finish fanfare, plus a speed-driven engine loop per car.
- [x] Add menus — main menu, car select, track select, HUD and results, all built from code in `UIManager` / `UIFactory`.
- [x] Add car selection — six cartoon paint jobs with names.
- [x] Add multiple tracks — all three tracks from section 6 are generated procedurally: Sunny Meadow, Candy Canyon, Robot Factory.

## 11. First Playable Version

The first playable version should contain one cartoon track, the current player car, three AI cars, three power-ups, three obstacles, and a complete three-lap race.

**Delivered:** three tracks, six selectable cars, four AI rivals, ten power-ups, ten obstacle types and a full three-lap race. ✅

---

## 12. How to Run It

1. Open the project in Unity 6000.5.2f1.
2. Menu bar → **Cartoon Racer → Build Game Scene** (only needed once; it creates `GameRoot`, the camera and the light, and saves the scene).
3. Press **Play**.

Controls:

| Input | Action |
|---|---|
| `W` / `S` or arrow keys | Accelerate / brake and reverse |
| `A` / `D` or arrow keys | Steer |
| `Space` | Drift — hold through a corner, release for a mini-boost |
| `Shift`, `Ctrl` or `E` | Fire the held power-up |
| `R` | Restart the race |
| `Esc` | Back to the main menu |

A gamepad works too: left stick to steer, triggers for the pedals, south button to drift, west button to fire.

## 13. Code Map

Everything is generated at runtime, so the project needs no art, audio or prefab assets.

| Folder | Contents |
|---|---|
| `Assets/Scripts/Core` | Enums, the cartoon palette, runtime material factory, primitive-building helpers |
| `Assets/Scripts/Cars` | `CarController`, `PlayerCarController`, `AICarController`, `CarVisualBuilder`, `CarStatusFX`, `CarFactory` |
| `Assets/Scripts/Track` | `TrackDefinition` (the three tracks), `TrackBuilder` (road/curb/wall meshes, start line, checkpoints, shortcut), `TrackDecorator`, `WaypointTrack`, `OffRoadSurface` |
| `Assets/Scripts/Race` | `RaceManager`, `RacerProgress`, `Checkpoint` |
| `Assets/Scripts/PowerUps` | `PowerUpUser`, `PowerUpEffects`, `PowerUpBox`, `PowerUpManager`, coins |
| `Assets/Scripts/Obstacles` | `ObstacleManager` and the hazard behaviours |
| `Assets/Scripts/UI` | `UIFactory`, `UIManager` |
| `Assets/Scripts/FX`, `Audio`, `Cameras`, `Game` | Particles, synthesised sound, chase camera, `GameDirector` |
| `Assets/Editor` | `CartoonRacerSetup` — the "Build Game Scene" menu item |

## 13b. Android

The game runs on Android (verified on a Redmi Note 8 Pro, Android 11):

- **Touch controls** — steering arrows under the left thumb, GAS/BRAKE/DRIFT under the right,
  and tapping the power card fires the held power (`TouchControls`, `HoldButton`). They appear
  automatically on mobile; the HUD reshuffles clear of the thumb zones.
- **Build** — headless: `Unity.exe -batchmode -quit -buildTarget Android -executeMethod
  CartoonRacerEditor.AndroidBuilder.BuildAndroid`. Output: `Builds/CartoonRacer.apk`
  (~35 MB, Mono/ARMv7, GLES3, landscape). Install with `adb install -r`.
- **The device-only bug worth remembering**: every material in this game is created at runtime,
  and Unity strips shader variants that no built material asset references — the first APK drew
  the UI over a void. `MaterialTemplates.EnsureTemplates` now creates template materials in
  `Assets/Resources/CRMats/`, and `MatFactory` clones those, which pins the variants into builds.
- Fixed after on-device testing: UI now fits the display cutout via `SafeAreaFitter` and the game
  forces immersive fullscreen (the MIUI navigation bar overlaid the right edge of the HUD and
  `Screen.safeArea` did not report it). The menu help line describes touch controls on mobile.

## 13c. Levels

Six-level campaign (`Levels.cs`): Sunny Meadow → Candy Canyon → Robot Factory, then GP variants
of all three at higher AI skill. Finishing **1st or 2nd** unlocks the next level (stored in
PlayerPrefs). The old track picker is now a level picker with locked cards; the results screen
gains a NEXT LEVEL button and an unlock banner. AI difficulty per level scales rival top speed
and mistake frequency.

Track fix that came out of phone play-testing: on the hairpin, decorator fence rails became
chords that crossed the road (the "roundabout that isn't"), and signs/flowers folded onto the
asphalt. Every scenery placement is now validated against the entire centre line
(`ClearOfRoad`), warning signs flip to the open verge, and Sunny Meadow itself was widened to
17 m with the hairpin re-profiled into a sweeping left-hander.

## 13d. Phase 6 — Vehicles, Points, Monster, Physics

- **Three vehicle types** (`VehicleType`): cars, planes ("flying cars" restyled as cartoon light
  aircraft — fuselage, banked wings, spinning propeller) and boats (chunky speedboat with a wake
  flag). One `CarController` drives all three, retuned per type by `ConfigureVehicle`: planes
  float at ~4.6 m on soft springs with airy grip and banking; boats sit low with a swell bob and
  ploughing turns.
- **Campaign is now 10 levels**: the six ground races interleaved with Sky Meadow / Candy Bay /
  Sky Factory / Choco Rapids. Air/water courses are fully "boarded": planes get 9 m translucent
  fences, boats get high boardwalk planks. Each mode has its own hazards — balloons and boost
  rings in the sky; buoys, drifting logs and whirlpools on the water.
- **Points + garage**: races pay out points (podium bonus, coins ×5, +100 on a first-time
  unlock; `Wallet`). Paint jobs 3–6 cost 200–800 points in the car screen (`Garage`); the first
  two are free. Balances show on the menu, garage and results.
- **The road monster**: a big purple cutie naps beside the halfway point of every ground and
  water level. It telegraphs with a squash, lunges across the road, and any car it catches bursts
  into parts and respawns at its last checkpoint (a shield blocks one grab).
- **Collision + physics pass**: compound colliders that hug each vehicle's silhouette (the old
  single fat box registered hits from empty air), tighter cone colliders, drive forces projected
  along the ground slope, and speed-sensitive steering.
- **Sky races fly in actual sky** (player feedback): plane levels have no ground world — a white
  cloud lane with misty cloud shoulders, floating cloud clusters and big distant clouds. Planes
  auto-cruise; the GAS/BRAKE pedals become UP/DOWN (climb ~4.5 m, dive ~1.5 m; W/S on keyboard),
  and ground traps rolled from boxes are substituted (banana → freeze, oil → shockwave/turbo).
- **QoL from device play-testing**: in-race RESTART button top-centre, glyph icons on the touch
  pedals (chevrons / stop-octagon / skid-arc), out-of-bounds warden ("RETURN TO THE TRACK!" then
  a respawn — also catches ending up underneath elevated track), level-select footer raised.

## 13d. Battle Arenas (levels 11–13)

Three arena levels — Meadow Arena (cars), Bay Brawl (boats), Sky Duel (planes, tall translucent
cage with ~20 m of climb). Every fighter has 100 HP with a floating health bar; nine weapon boxes
(centre + two rings, stacked at three altitudes in the sky arena, 4 s respawn) roll from a combat
arsenal: bullets, arrow, rocket, guided missile, spinning sword guard (slices projectiles),
shockwave, shield, freeze, turbo — no ground traps. Zero HP pops the vehicle into chunks;
last one standing wins, survivors rank by HP when the 2:30 clock expires. Unarmed AI races for
the nearest box, armed AI hunts its nearest living enemy. Top-two finish unlocks the next level
and pays points, same as races (`Battle.cs`, `BattleManager`, `ArenaBuilder`, `VehicleHealth`).

## 13e. Phase 7 — Bicycles & Motorbikes ✅ COMPLETED

- **Two more vehicle types** (`VehicleType.Bike`, `VehicleType.Bicycle`), both fully procedural
  (`TwoWheelVisuals.cs`): the motorbike is a fat-tank cartoon moto with twin exhausts and a
  hunched rider; the bicycle is a step-through frame with a wicker basket, bell, pedals and an
  upright rider. Front wheel steers, both wheels spin.
- **Two-wheeler physics**: springs sit on a narrow diamond (front/rear + small outriggers) so the
  body never tips — the lean is cosmetic via `ApplyBank` (motorbike hangs off 30°, bicycle 18°,
  scaled by speed) with strong self-leveling keeping the physics body upright. Motorbike: fast
  (30 m/s), flickable (TurnSpeed 128, response 14), a touch slidey, 520 kg. Bicycle: slow
  (17 m/s), turns on a dime (TurnSpeed 140), grippy, 340 kg — knocks toss both around more than
  cars, which is the fun.
- **Their own roads**: narrow bordered paths (~10–11.5 m vs 14–17 m) with dedicated looks —
  packed-dirt rally loop with earth berms, neon-striped factory service road, light-gravel park
  path with a low fence, cookie-crumb candy trail. Two-wheeler levels roll a gentler hazard mix
  (cones, puddles, ramps, rocks, barriers, boost pads — no crushing hammers or moving walls);
  the road monster still naps at halfway.
- **Campaign is now 18 levels**: Park Ride (bicycle, easy) and Dirt Rally (motorbike) early,
  Candy Trail and Neon Moto GP later, plus the Dirt Dome motorbike battle arena. Level select
  reflowed to a five-column grid so everything stays above the footer.

## 13f. More Powers + Arena Ammo ✅ COMPLETED

- **Three new powers** (races and battles): **Mine** — dropped spiky bomb, blinking fuse, arms
  after 1.4 s, big radial boom (30 dmg direct / 15 splash in battle); **Twister** — a spinning
  funnel that marches forward in a serpentine sweep, hugs road slopes, and flings + spins anyone
  it clips (18 dmg in battle); **Ghost** — 4.5 s phased: pass through rivals, traps, rockets,
  bullets and even the monster's paws (body goes translucent). Planes never roll mines — they
  substitute to twisters, which fly fine.
- **Arena ammo**: in battle mode every weapon you have to aim yourself — bullets, arrow, mine,
  twister — now comes with **5 rounds** per pickup box; the HUD slot shows "BULLETS x4" as they
  are spent. Homing/self/area powers (guided missile, rocket, freeze, shockwave, shield, turbo,
  sword guard) stay single-use, and races stay single-use across the board.
- Ghost immunity is checked before shields everywhere, so a shield is never wasted while phased.
  New procedural HUD glyphs: spiked ball with a lit fuse, funnel stack, wavy-hem ghost.

## 13g. Phase 8 — Speedboat, Characters, Ten Worlds, Surface Physics ✅ COMPLETED

- **Bicycle removed** (player's call): Park Ride and Candy Trail are gone, `VehicleType.Bicycle`
  and `BicycleVisualBuilder` deleted. The motorbike stays.
- **Speedboat added** — a low planing race hull (wedge bow, spray rails, twin outboard, tail fin)
  and the fastest thing in the game: 38 m/s, engine 30, light 780 kg, rudder that only bites once
  water is flowing (authority scales to 12 m/s), heels 22° into turns, barely bobs at rest and
  climbs onto the plane with speed. Two levels: **Thunder Bay** and **Sugar Sprint**, both with
  22 m channels. `VehicleType.IsWater()` now gates every water-mode site so boat and speedboat
  courses build identically.
- **Real characters in every vehicle** (`DriverVisuals.cs`): a shared cartoon racer — round helmet
  with a stripe, goggles with glass lenses, capsule torso, stubby arms on pivots — posed per
  vehicle (Wheel / Handlebars / Yoke / Helm). They brace against the corner, turn their head into
  it and work the steering wheel (`CarVisual.UpdateDriver`). The **car lost its roof and side
  glass** so the driver is visible, gaining a cockpit tub, seat, chrome roll hoop, dash and a low
  racing screen; the plane got an open cockpit, a pilot and a trailing scarf; the boat got a
  skipper in a captain's cap, a spinning prop and spray rails; the motorbike rider now has a head,
  hands, legs and boots. Driver parts stay out of `BodyRenderers`, so repaint and Ghost never
  recolour a face, and decorations drop their shadow pass to pay for the extra geometry.
- **Ten new worlds, each with its own road surface**: Ember Ridge (volcano/rock), Pine Hollow
  (forest/dirt), Sun Dunes (desert/sand), Harvest Fields (farm/grass), Palm Cove (beach/sand),
  Frost Peak (glacier/ice), Croc Creek (swamp/mud), Red Mesa (mesa/gravel), Deep Delve (mine/rock)
  and Neon Downtown (city/asphalt) — with full scenery sets in `EnvironmentDecorator.cs` (lava
  pools, stacked pines, dunes and cacti, barns and sunflowers, palms and surf, icebergs, mangroves
  and lily pads, buttes, glowing crystals, neon towers). Layouts were generated and numerically
  validated: 1250–1370 m laps, 250–330 m straights, no corner over 31°, no self-approach.
- **Surface physics** (`SurfaceProfile.cs`): every road type carries its own grip, drag, drive
  power, top-speed cap, rumble and drift-ease. Ice is 0.34 grip and slides forever; sand and mud
  scrub speed even under power; rock and gravel hammer the suspension; metal decking is fast and
  loose. Bikes are the most surface-sensitive. The level card shows the surface.
- **Physics pass for every vehicle**: fixed a real bug — `Body.mass = 950f` in `Awake` ran *after*
  the factory's per-vehicle mass, so **every vehicle in the game weighed the same**; mass now lives
  in `ConfigureVehicle` (bike 420, plane 700, car 950, speedboat 780, boat 1050). Added
  speed-scaled downforce (nimble slow, planted fast) and weight transfer — the centre of mass
  shifts back under power, forward under braking and outward through a corner.
- **Level select pages** (20 cards a page, `< >` and PAGE n/m) — the campaign is now **28 levels**.

## 13h. Phase 9 — Tank Division ✅ COMPLETED

- **`VehicleType.Tank`** — a stubby cartoon battle tank: fat tracks with rolling road wheels, a
  sloped glacis, a swivelling turret, a long gun and the commander riding in the hatch.
- **Tank physics**: 2600 kg (it shoves everything it touches), TopSpeed 21, engine 20, grip 14 with
  no drift at all, a wide flat four-point spring base, and track steering — authority starts at
  0.45 even at a standstill, so it pivots on the spot instead of needing speed to turn.
- **Live guns during a race** (`TankGun`): the turret auto-tracks the nearest rival ahead within
  90 m and swings onto it at 130°/s; the trigger fires a shell with a 1.6 s reload and a real
  backwards recoil impulse. A hit knocks the victim sideways, spins them and halves their speed
  for 1.6 s (and does 26 damage in the arena). The drift control becomes the trigger — **FIRE**
  pedal on touch, SPACE on keyboard — since a tank has nothing to drift.
- **Three lanes**: tank courses use the same lane dividers as sky and sea, on 24 m roads.
- **Four levels**: Iron Valley (dirt), Steel Yard (metal decking), Ash Battalion (volcanic rock)
  and the **Tank Duel** arena. Campaign is now **32 levels** across two pages.
- Three defects found by an adversarial review pass and fixed before shipping: `SetTankMode` was
  clobbering the plane's SLOW pedal label (both modes now resolve through one `RefreshPedals`);
  `FindTargetAhead` targeted eliminated fighters, so turrets and every homing weapon aimed at
  wrecks in the arena; and the gun had no reload feedback — the boost bar now doubles as the tank's
  reload gauge, with a per-vehicle HUD hint naming the trigger.

## 13i. The closed-corner bug (and the check that now catches it)

Reported from the phone: a turn on **Steel Yard** was walled off — tanks could not get through.
It turned out to affect **11 of the 32 levels**, cars included.

Two independent causes, both found by a new audit check rather than by eye:

1. **A cusp at the loop seam.** When the three original tracks were made ~3x bigger, Candy Canyon
   and Robot Factory each kept a final control point sitting ~10 m from the *first* one. A closed
   Catmull-Rom through two near-coincident points doubles back on itself, so the local corner
   radius collapsed to nothing and `BuildLateralClamp` — which pulls ribbons inward to stop them
   folding — yanked both guard walls to its 1.5 m floor, i.e. straight across the road. Measured
   minimum clamp went from **1.5 m to 20.2 m (Candy Canyon) and 36.0 m (Robot Factory)** once the
   redundant closing point was removed; lap lengths barely moved (1451 → 1446 m, 1262 → 1256 m).
   Every derived level was fixed at the same time: Sky Factory, Candy Bay, Choco Rapids, Sugar
   Sprint, Steel Yard and both GP variants.
2. **A fixed-size ramp on narrow roads.** `Ramp` built a 10 m slab regardless of course width, so
   on the 11.5 m bike tracks it spanned the road with no way past and no way over. It is now
   `Width * 0.45` (clamped 4.5–10 m).

**New audit check — `corridor`.** `PhysicsAudit` now sweeps a box the size of *that level's*
vehicle across the road at every waypoint of every lap and fails if no lateral offset is clear,
reporting the blocking colliders by name and the narrowest gap on the lap. This is what the fold
check could not see: folds only inspected the road mesh, while the blockers here were walls and
obstacles. Wide vehicles (tanks at 2.5 m, planes at 4.9 m span) fail it long before cars do.

## 13j. Phase 10 — Campaign gating, arenas out, flight and seamanship

- **The ladder is back on.** `Levels.IsUnlocked` gates on `index <= HighestUnlocked` again, so a
  level only opens by finishing **1st or 2nd** on the one before it. Progress still lives in
  PlayerPrefs, and the unlock still pays its points bonus.
- **Battle arenas removed** — all five arena levels are gone; the campaign is **27 races**. The
  battle code itself stays in the project (the weapons and `VehicleHealth` are shared with the
  race power-ups), it simply has no levels pointing at it any more.
- **Plane mechanics reworked.** Climb now has inertia (`_climbRate` eases in and out) instead of
  the altitude snapping to the button, and there is a real **energy trade**: hauling the nose up
  bleeds airspeed, diving converts height back into speed (±22% top speed). Turning is
  **bank-coupled** — the plane rolls into a turn first (`_bankFraction`) and the roll drags the
  nose round, with more authority the faster you are going, so turns must be flown into and out
  of rather than steered flat like a car. The visual bank now reads the real roll state.
- **Boat mechanics reworked.** The rudder needs **prop wash**: steering authority scales with
  throttle, so coasting into a corner leaves you skating wide. Hard turns **scrub speed** as the
  hull shoves water sideways, and boats now **climb onto the plane** — the swell bob eases off and
  the hull lifts as speed builds.
- **Both models rebuilt to actually look the part.** The plane gained a tapered fuselage and tail
  boom, a radial engine cowl, tapered wings with dihedral, ailerons, struts, red/green navigation
  lights, a proper fin/rudder/tailplane/elevator, a three-blade prop and spatted undercarriage
  with a tailwheel. The boat gained a true V-bottom, a pointed bow built from swept panels with a
  stem post, a flat transom, a waterline stripe, gunwale rails round the deck, cleats, fenders,
  a windscreen frame and an outboard with a spinning prop.

## 14. Play-test Notes

A full three-lap race was run in the editor and verified end to end: menu → countdown → three
laps → results board. Sample result — Cactus Kate 03:12.79, Zippy 03:51.35, the rest classified
at the finish window.

Five handling bugs were found by watching the race and fixed:

1. **Cars welded together.** The lateral-velocity scrub that makes the tyres feel grippy also
   cancelled the impulse that separates two touching cars, so rivals glued into a single lump.
   Grip is now relaxed for a moment on car-to-car contact, plus a small separation push.
2. **Puddles trapped cars forever.** `SlowZone.OnTriggerStay` re-applied a spin every physics
   frame, so a car that touched a puddle span on the spot indefinitely and could never drive out.
   Slow zones now cut grip instead of spinning, and a spin-out decays over its duration.
3. **Scenery hazards spun cars out.** Boulders, walls and crates used to spin cars off the road,
   which the pack could not recover from. They now shove without spinning — spinning is reserved
   for weapons a racer deliberately fired.
4. **First hazard was too close to the line.** The pack is still bunched over the opening
   stretch, so one obstacle there wiped out the whole field. Hazards now start further round.
5. **Rescue loop.** A stuck car respawned onto a fixed point that was often the very thing that
   trapped it. Respawns now use the racing line just ahead of the car.

Also added: a 45-second finish window after the winner crosses, so a race always concludes even
if someone cannot complete their last lap.

**Car spawned stuck in the start grid.** The shortcut generator carves its dirt path across the
sharpest corner on the track — and on Sunny Meadow that is the hairpin onto the start straight, so
it laid a solid mesh right through the grid (slots 2.1 m and 2.8 m from its edge). A speed ramp had
also landed 1.2 m from a grid slot. Three fixes:

- A protected start/finish zone (26 waypoints either side of the line) that no obstacle or shortcut
  may be generated inside.
- Shortcuts must save real distance and must not span a big height change, so they can never float
  above the ground or bury themselves and become an invisible wall.
- `CarController.ResolveSpawnOverlap` runs on every car before the countdown: if a grid slot still
  overlaps scenery, the car is nudged to the first clear spot nearby.

**The start line was on a hairpin.** The deeper cause of the above: waypoint 0, where the start
line and grid are built, just happened to land on Sunny Meadow's tightest corner. So the grid
stretched *around* the bend — slot 1 overlapped both the arch pole and the guard wall — and the
shortcut naturally wanted to cut across it. The loop is now rotated so index 0 sits on the
straightest stretch of track, which fixes the grid, the arch and the shortcut together.

Verified after the fix: all five grid slots report an overlap count of zero, cars spawn at their
natural ride height with no nudging, and a full three-lap race completes — Bruiser 02:00.22,
Cactus Kate 02:15.01 (~40 s laps, against nobody finishing at all in six minutes beforehand).

**Breakable barriers could trap a car permanently.** They only broke on a 7 m/s impact, so once a
car had come to rest against one it could never build up the speed to break through. Leaning on a
barrier with the throttle down for half a second now smashes it.

Side effect: Sunny Meadow no longer has a shortcut, because its only genuine hairpin is the one at
the start. Giving that track a second tight corner away from the line would bring it back.

### Review pass (icons, speed, all three tracks)

- **Power-up icons**: the HUD slot used to be a bare coloured square. `PowerUpIcons` now rasterises
  a proper glyph per power at runtime (lightning bolt, shield, rocket, banana crescent, oil drop,
  shockwave rings, snowflake, magnet, grow arrow, warp chevrons) — still zero image assets. All ten
  audited in-editor; the bolt verified on-screen in the HUD.
- **Speed**: base top speed raised 27 → 29 m/s (~97 → ~104 km/h) with a touch more engine power.
  Measured in play: the field cruises at 87–114 km/h and a clean lap of Sunny Meadow takes ~40 s.
  Coin bonuses now stack on each car's own base speed instead of resetting it to a hardcoded value.
- **Tracks**: Candy Canyon (515 m) and Robot Factory (475 m) were generated and raced for the first
  time — both build cleanly, both grids spawn all five cars clear. Robot Factory's start sits on a
  gentle slope; the spawn-overlap resolver handles it. Neither currently rolls a shortcut (their
  corners don't pass the "must save real distance" test), same as Sunny Meadow.

### Note on testing in the editor

Unity throttles play mode to a few frames per second while its window is in the background — a race
left running unfocused looks frozen, and any timing measured that way is meaningless. Keep the
editor focused when play-testing.

## 15. Early wishlist

The original wishlist included time trial, tournament mode, split-screen multiplayer, deeper car customisation and boss races. See the [current overview](README.md) for shipped features.
