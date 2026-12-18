# Cartoon Racer

A bright cartoon arcade racer for Android, built in Unity 6 — and built entirely in code.
There is not a single imported art asset in this repository: every track, vehicle, driver,
power-up icon, UI sprite and sound effect is generated procedurally at runtime from Unity
primitives and code-rasterised textures.

![app icon](Assets/Icons/AppIcon.png)

## What it is

27 single-player levels against four AI rivals, unlocked one at a time by finishing 1st or 2nd.

**Six vehicle types**, each with its own physics model in `CarController`:

| Vehicle | Feel |
| --- | --- |
| Car | Drifts, boosts, squashes and stretches over bumps |
| Motorbike | Light and flickable, leans hard into corners |
| Plane | Climb/dive with an energy trade — pull up and you bleed airspeed; turns are bank-coupled |
| Boat | Rudder needs prop wash, so you must power through the turn |
| Speedboat | Fastest thing in the game; climbs onto the plane as speed builds |
| Tank | 2.6 t, pivots on its tracks, and its turret fires shells at whoever is ahead |

**Per-surface road physics** (`SurfaceProfile`): ice barely grips and slides forever, sand and
mud scrub speed even under power, rock and gravel hammer the suspension, metal decking is fast
and loose.

**Ten themed worlds** — volcano, forest, desert, farmland, beach, glacier, swamp, mesa, crystal
mine and neon city — plus meadow, candy canyon, robot factory, open sky and open water.

## How it is built

- **Everything procedural.** `TrackBuilder` turns a handful of control points into a Catmull-Rom
  loop, resamples it to uniform 3 m spacing, and extrudes road, curb, edge-line and wall ribbons.
  `EnvironmentDecorator` scatters scenery. `CarVisual`, `VehicleVisuals`, `TankVisuals` and
  `DriverVisuals` assemble every vehicle and its cartoon driver from cubes, spheres and capsules.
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
