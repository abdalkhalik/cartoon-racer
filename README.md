# Cartoon Racer

A racing game for Android, built in Unity 6, and built from code.
Tracks, scenery, water, weather, power-up icons, UI sprites and sound effects are generated at
runtime. The drivers and machines are sculpted by our own generators in `Tools/CraftedArt` and
stored as small binary meshes in `Assets/Resources/Crafted`. The photo surfaces, skies and leaves
come from Poly Haven and the drivers' bodies from MakeHuman (both CC0, see `docs/REAL.md`), the
typeface is Baloo (OFL). Nothing is bought.

![app icon](Assets/Icons/AppIcon.png)

## The 1.5 game

- 28 courses including reverse layouts and vehicle-specific variants
- Cars, motorcycles, boats, aircraft and specialty rides such as the tuk-tuk, monster truck and helicopter
- Cups, daily races, personal ghosts, knockout races, boss battles and relay races
- Garage upgrades, weather, track hazards and power-ups

## Getting started

Open the repository root with the Unity version in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt). Load `Assets/Scenes/SampleScene.unity` and press Play. Start with [controls](docs/CONTROLS.md) and [vehicle handling](docs/HANDLING.md). The game constructs the race at runtime.

Game code is in `Assets/Scripts`, build entry points are in `Assets/Editor` and local builds go in `Builds`. Keep signing credentials and personal data outside source control.

## Android frame rate and Tigris Riverside

Open **Settings > Frame rate** to choose **Steady 30 FPS** or **Up to 60 FPS**. The Redmi Note 8 Pro starts at 30 FPS. Other Android devices keep the 60 FPS target. The [device and race report](docs/REDMI.md) covers the frame-time measurements and the relocated bridge supports.

## Pursuit update

Open **Events → Night pursuit** for a one-lap escape, or enter **Cups** for four timed chases. Start four seconds ahead and cross the line with health and time left. The [pursuit guide and test results](docs/PURSUIT.md) cover the controls, rules, course times and device checks.

**Career** now shows the weekly course, driver portraits and progress toward gold stripes. **Events** groups the ten modes by activity and explains each goal next to a course picture.

## Phase 10

The [local 1.6 (8) release report](docs/PHASE10.md) covers download sizes, signature checks and the Windows and Redmi results. Phase 9 was skipped. The track builder and course codes work offline.

## Phase 8

Open **Events > Track builder** to create a course, race it and copy a code for a friend. A hard crash can dent a vehicle and break off parts. Watch for floods on Croc Creek, sandstorms on Sun Dunes and avalanches on Frost Peak. See the [Phase 8 guide](docs/PHASE8.md) and [device results](docs/PHASE8-RESULTS.md).

## Phase 7

Open **Settings → العربية** to use the Arabic interface. **Events** now has point-to-point routes and split-screen racing. In **Local Wi-Fi** the host picks a course and both devices use the same stock vehicle. See the [Phase 7 guide](docs/PHASE7.md) and [track results](docs/PHASE7-RESULTS.md).

## Phase 6

The local Phase 6 candidate preserves the 28 campaign slots. It adds a custom shop, career medals, eight new gadgets and eight World Tour circuits in both directions. Open **Events** for the tour, pursuit, survival, drag, custom races and the experimental local Wi-Fi duel. Pause during a race for Photo mode.

Read the [feature guide](docs/PHASE6-GUIDE.md), [plan](docs/PHASE6.md), [size and performance baseline](docs/PHASE6-RESULTS.md) and [release checks](docs/PHASE6-CHECKS.md).

See [courses](docs/COURSES.md), [graphics](docs/GRAPHICS.md), [art direction](docs/REAL.md), [vehicles](docs/VEHICLES.md) and the [original design notes](plan.md).

## What it is

28 single-player levels against four AI rivals. Finishing 1st or 2nd opens the next level; a switch on
the server can open all of them, and it is on at the moment (see Privacy).
Each level has three stars (win, beat the time, stunt score). Stunts fill the boost ring, coins
buy visible upgrade parts and five modern machines (`docs/VEHICLES.md`), seven cups end on a podium,
and there is a daily race, a ghost of your best lap and five named rivals with their own habits.
One stick steers every vehicle; tilting and buttons work too (`docs/CONTROLS.md`). Everything works offline.

**Six vehicle types**, each with its own physics model in `CarController`:

| Vehicle | Feel |
| --- | --- |
| Car | Tyre model with slip and weight transfer; drifts, spins in the air, lands on its springs |
| Motorbike | Really leans, slides and wheelies; the rider shifts their weight and can be thrown |
| Plane | Lift, stall and banked turns; pull up and you lose speed; loops count as stunts |
| Boat | Floats on the same waves you see; rudder needs prop wash, so power through the turn |
| Speedboat | Fastest thing in the game; climbs onto the plane and jumps off the crests |
| Tank | 2.6 t, pivots on its tracks, and its turret fires at whoever is ahead |

**Per-surface road physics** (`SurfaceProfile`): ice barely grips and slides forever, sand and
mud scrub speed even under power, rock and gravel hammer the suspension, metal decking is fast
and loose.

**Themed worlds**: volcano, forest, desert, farmland, beach, glacier, swamp, mesa, crystal mine,
neon city, meadow, candy canyon, robot factory, open sky, open water, and old Baghdad by the Tigris.

## How it is built

- **Everything procedural.** `TrackBuilder` turns a handful of control points into a Catmull-Rom
  loop, resamples it to uniform 3 m spacing, and extrudes road, curb, edge-line and wall ribbons.
  `Track/SceneryKit` builds each world's scenery. `Cars/Crafted` loads the sculpted riders and
  machines, paints them, poses the rider (`RiderRig`) and adds upgrade parts, mud and dents.
- **Graphics levels** (`Look/LookSettings`, `Look/GraphicsQuality`, `Look/DeviceTier`): Low, Medium, High and Ultra. Auto
  picks one for the phone, High when it does not know the phone, and is the default. See `docs/GRAPHICS.md`.
- **Materials come from templates.** Runtime `new Material(Shader.Find(...))` renders as nothing
  in an Android build because the shader variants get stripped, so `MatFactory` clones template
  assets in `Assets/Resources/CRMats/` instead.
- **The Rivals launcher icon** uses the artwork in `Assets/Icons`. The square icon is
  512×512. Android adaptive icons use two 432×432 layers, with the cars centered in
  the foreground. Android builds apply these assets automatically. To reapply them
  in the editor, select Android and choose **Cartoon Racer → Apply App Icon**.

## Automated checks

`Assets/Editor/PhysicsAudit.cs` is a headless regression harness. It generates every level and,
per level, verifies: start-grid spawns are clear, scenery that should be solid has colliders, a
car at 40 m/s cannot tunnel through the guard walls, no road ribbon has folded, and a **drivable
corridor** exists at every waypoint for that level's vehicle, sweeping a box the size of the actual
vehicle across the road. The last check caught a real bug.

```bash
Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod CartoonRacerEditor.PhysicsAudit.Run
```

`HandlingAudit.Run` checks each vehicle's handling, `AIRaceAudit.Run` races the rivals and counts
flips, respawns and wall hits, and `FunSystemsCheck.Run` checks stars, cups, coins and the daily race.
`GraphicsCheck.Run` checks which graphics level a phone gets and how Auto reacts to slow and hot phones.
Start a Windows build with `-autoshot <folder> -autoshotLevels 0,2 -autoshotScreens` to take screenshots. On Android, use a development build or enable the `CR_CAPTURE_TOOLS` scripting symbol for a dedicated capture build. Leave it off for release builds.

## Building

```bash
# fast APK for a test device
Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod CartoonRacerEditor.AndroidBuilder.BuildAndroid

# signed release bundle for Google Play (IL2CPP, arm64 + armv7)
Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod CartoonRacerEditor.AndroidBuilder.BuildPlayBundle
```

The bundle is signed from environment variables (`CR_KEYSTORE`, `CR_KEYSTORE_PASS`,
`CR_KEYALIAS`, `CR_KEYALIAS_PASS`) so no signing material lives in the repository.
`Tools/Build-PlayBundle.ps1 -VersionName 1.4 -VersionCode 5` sets them for you: it asks for the
upload-key password (hidden), checks it before building, and cleans the Gradle files afterwards.

For a test on an iPhone, Unity writes the Xcode project to `Builds/iOS` (also on Windows, best in a copy of the project,
because it switches the platform). A Mac with Xcode then compiles, signs and installs it, with the team of the Apple
account given as `DEVELOPMENT_TEAM`:

```bash
Unity.exe -batchmode -nographics -quit -buildTarget iOS -projectPath . -executeMethod CartoonRacerEditor.IosBuilder.BuildXcodeProject
```

The app id ends in `.test`, so that the real one stays free for the App Store. Signed with a free Apple account, the app
stops after 7 days and has to be installed again. The game has no vibration on iPhones.

## Privacy

The game has no ads, no in-app purchases, no accounts and no analytics, and collects no data.
Its only network request reads https://car-racer.zaabelworld.com/config.json at startup
(`RemoteFlags.cs`): `{"version":1,"unlockAllLevels":true}` opens every level without touching real
progress. It was made for Google Play reviews and stays on for everybody since 2026-12-24. The game
remembers the last answer; a phone that has never been online starts with the first level open.
Nothing about the player is sent, the server keeps no access log, and the game plays normally
offline. Cloud backup is disabled, so saved progress stays on the device. See
[the privacy policy](docs/index.md).

`plan.md` is the running design document and history of the project.
