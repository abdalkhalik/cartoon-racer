# Cartoon Racer

A bright cartoon racer for Android, built in Unity 6, and built from code.
Tracks, scenery, water, weather, power-up icons, UI sprites and sound effects are generated at
runtime. The riders and machines are sculpted by our own generator in `Tools/CraftedArt`
(signed-distance shapes turned into meshes) and stored as small binary meshes in
`Assets/Resources/Crafted`. Nothing is bought or downloaded except the Baloo typeface (OFL).

![app icon](Assets/Icons/AppIcon.png)

## What it is

28 single-player levels against four AI rivals, unlocked one at a time by finishing 1st or 2nd.
Each level has three stars (win, beat the time, stunt score). Stunts fill the boost ring, coins
buy visible upgrade parts, seven cups end on a podium, and there is a daily race, a ghost of
your best lap and five named rivals with their own habits. Everything works offline.

**Six vehicle types**, each with its own physics model in `CarController`:

| Vehicle | Feel |
| --- | --- |
| Car | Tyre model with slip and weight transfer; drifts, spins in the air, lands on its springs |
| Motorbike | Really leans, slides and wheelies; the rider shifts their weight and can be thrown |
| Plane | Lift, stall and banked turns; pull up and you lose speed; loops count as stunts |
| Boat | Floats on the same waves you see; rudder needs prop wash, so power through the turn |
| Speedboat | Fastest thing in the game; climbs onto the plane and jumps off the crests |
| Tank | 2.6 t, pivots on its tracks, and its turret fires shells at whoever is ahead |

**Per-surface road physics** (`SurfaceProfile`): ice barely grips and slides forever, sand and
mud scrub speed even under power, rock and gravel hammer the suspension, metal decking is fast
and loose.

**Ten themed worlds** — volcano, forest, desert, farmland, beach, glacier, swamp, mesa, crystal
mine and neon city — plus meadow, candy canyon, robot factory, open sky and open water.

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
- **The app icon is drawn in code** — `Assets/Editor/IconBuilder.cs` rasterises it at 512×512.

## Automated checks

`Assets/Editor/PhysicsAudit.cs` is a headless regression harness. It generates every level and,
per level, verifies: start-grid spawns are clear, scenery that should be solid has colliders, a
car at 40 m/s cannot tunnel through the guard walls, no road ribbon has folded, and — the check
that caught a real bug — a **drivable corridor** exists at every waypoint for that level's
vehicle, sweeping a box the size of the actual vehicle across the road.

```bash
Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod CartoonRacerEditor.PhysicsAudit.Run
```

`HandlingAudit.Run` checks each vehicle's handling, `AIRaceAudit.Run` races the rivals and counts
flips, respawns and wall hits, and `FunSystemsCheck.Run` checks stars, cups, coins and the daily race.
`GraphicsCheck.Run` checks which graphics level a phone gets and how Auto reacts to slow and hot phones.
A build started with `-autoshot <folder> -autoshotLevels 0,2 -autoshotScreens` takes its own screenshots.

## Building

```bash
# fast APK for a test device
Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod CartoonRacerEditor.AndroidBuilder.BuildAndroid

# signed release bundle for Google Play (IL2CPP, arm64 + armv7)
Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod CartoonRacerEditor.AndroidBuilder.BuildPlayBundle
```

The bundle is signed from environment variables (`CR_KEYSTORE`, `CR_KEYSTORE_PASS`,
`CR_KEYALIAS`, `CR_KEYALIAS_PASS`) so no signing material lives in the repository.
`Tools/Build-PlayBundle.ps1 -VersionName 1.2 -VersionCode 3` sets them for you: it asks for the
upload-key password (hidden), checks it before building, and cleans the Gradle files afterwards.

## Privacy

The game has no ads, no in-app purchases, no accounts and no analytics, and collects no data.
Its only network request reads https://car-racer.zaabelworld.com/config.json at startup
(`RemoteFlags.cs`): `{"version":1,"unlockAllLevels":true}` opens every level, e.g. during Google
Play review, without touching real progress. Set it back to `false` on the server afterwards.
Nothing about the player is sent, the server keeps no access log, and the game plays normally
offline. Cloud backup is disabled, so saved progress stays on the device. See
[the privacy policy](docs/index.md).

`plan.md` is the running design document and history of the project.
