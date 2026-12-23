# Next look: build spec

Approved by the owner on 2026-12-23. Targets: `docs/concepts/next-look/` (paintings, look only). Everything stays offline, no ads, no real money.
Rule for everyone working in parallel: touch only the files your brief lists. Unity 6000.5, URP 17, C# 9, namespace `CartoonRacer`, no new packages, no per-frame allocations, no `Shader.Find` for shipping materials (use templates in `Assets/Resources/CRMats`, see `MatFactory` in `Core/Palette.cs`). All randomness in physics must be deterministic (the headless race audit compares runs).

## 1. Shared state: `Assets/Scripts/Cars/RiderState.cs`
Filled once per rendered frame by `CarController.Update`, read by the rider and by effects.
```csharp
public struct RiderState {
  public VehicleType Vehicle;
  public float Steer;        // smoothed -1..1, right positive
  public float Throttle;     // -1..1 (planes: climb/dive input)
  public float SpeedFactor;  // 0..1
  public float LeanDeg;      // real lean or bank of the machine, right positive
  public float PitchDeg;     // wheelie / nose-up positive
  public bool  Airborne;
  public float AirTime;
  public float LandImpact;   // 0..1, set on landing, decays
  public Vector3 HitLocal;   // last knock in vehicle space, decays to zero
  public bool  Drifting;
  public bool  Boosting;
  public bool  Tumbling;     // rider has been thrown (bikes)
  public float TumbleTime;   // seconds since the throw
  public bool  Celebrate;    // race finished on the podium
  public bool  Dejected;     // race finished 4th or 5th
}
```
`CarVisual.UpdateDriver(in RiderState s, float dt)` replaces the old three-argument call.

## 2. Vehicle physics: `CarController` becomes partial
- `CarController.cs` (shared core, cars), `CarController.Bike.cs`, `CarController.Water.cs`, `CarController.Flight.cs`.
- Hooks called from `Step(dt)` for that vehicle only. The four ray springs stay for ground contact on land vehicles.
- Public read-only state: `LeanDeg`, `PitchDeg`, `IsTumbling`, `TumbleTime`, `IsPlaning`, `StallAmount`, `WaterContact` (0..1).
- Assist: `AssistStrength` 0..1 (player setting, rivals 1). Full assist never crashes, never stalls.

### Bikes
Lean is a physical state. Steering asks for a lean; the bike rolls there at a limited rate (quick at low speed, heavy at high speed). Turn rate = g * tan(lean) / v. Maximum lean comes from grip: atan(mu), about 50 degrees on asphalt, 24 on ice. Beyond it the tyres let go: rear steps out, speed scrubs. Throttle shifts load back and lifts the front wheel, brakes dive the fork and can lift the rear; both come back by gravity and rider assist. A big hit or a landing more than 55 degrees off throws the rider: `IsTumbling` for 1.6 s while the bike slides, then upright, rider back on, short protection, no lost lap progress.

### Boats
`WaterSurface` (static, new file `Track/WaterSurface.cs`): sum of four directional waves, `Height(x, z)`, `Normal(x, z)`, `Now` clock (play time, or a manual clock for audits). The same numbers go to the water shader as globals `_CRWave0.._CRWave3` (dir.xy, amplitude, wavelength) and `_CRWaveTime`, so the picture and the physics agree. Local calm factor near start line, docks and shore. Amplitude per level (calm bay 0.15 m, open water 0.45 m, storm 0.9 m).
Hull: 8 float points. Buoyancy from depth, vertical damping, planing lift with speed squared, keel side drag, thrust and rudder only while the stern is wet, slam when the bow lands. Boats leave the water off crests and off other boats' wakes. Water level under a point = course height there + wave height.

### Planes
Lift along the wing's up, induced and parasite drag, thrust, weight. Arrows bank, bank turns the flight path, UP/DOWN pitch. Dive gains speed, climb spends it. Above 16 degrees angle of attack the wing stalls, the nose drops and it recovers. Soft assist keeps the plane inside the flight lane. Double tap an arrow = barrel roll, double tap UP = loop, both physical in speed, both a dodge.

### Cars
The per-wheel tyre model is the default (`PhysicsSettings`), tuned until rivals finish every level and the car is easy at assist 0.7.

## 3. Crafted meshes: `Assets/Resources/Crafted/*.bytes`
Made by `Tools/CraftedArt` (never edit by hand). Little endian:
```
int32 'CRFT' (0x54465243), int32 version = 1
int32 nodeCount   { string name; int32 parent; float3 pos }          // bind positions, model space, no rotation
int32 sectionCount{ string name; int32 vertexCount;
   float3 pos[]; float3 normal[]; byte4 color[] (rgb sRGB albedo, a = smoothness);
   byte4 extra[] (r = metallic, g = paint mask, b = ambient occlusion, a = glow);
   byte skinned; if skinned: byte4 boneIndex[]; byte4 boneWeight[] (sum 255); else int32 node;
   byte glass; int32 indexCount; uint16 or uint32 index[] (byte wide: 1 = uint32) }
```
`string` = byte length + ASCII. Unity axes: +Z forward, +X right, +Y up, metres, clockwise front faces.
Shader `CartoonRacer/Crafted` (template `CRMats/CR_Crafted.mat`): URP lit look with vertex colour albedo, per-vertex metallic, smoothness and occlusion, `_PaintColor` multiplied in where the paint mask is 1, soft rim light, fog, shadows. `CR_CraftedGlass.mat` for glass.

### Riders `Rider_<id>_hi.bytes` / `_lo.bytes`
Ids: `layla`, `sami`, `nuri`, `adam`, `huda`. Standing A-pose, feet at y = 0, about 1.75 m.
Nodes: `hips spine chest neck head clavL upArmL foreArmL handL clavR upArmR foreArmR handR thighL shinL footL toeL thighR shinR footR toeR scarf0 scarf1 scarf2`.
Sections: `body` (always), `face`, `hair`, `helmet`, `goggles`, `flycap`, `vest`, `scarf`. Used per vehicle: car, bike, tank = body, face, helmet, goggles; plane = body, face, flycap, goggles, scarf; boat = body, face, hair, vest; garage and podium = body, face, hair.

## 4. Fun systems
- Stunts (flips, wheelies, long drifts, near misses, wave jumps, rolls, loops) fill a boost bar drawn as a ring around the GAS button. Double tap GAS (or key E) fires it.
- Three stars per level: win, beat the target time, reach the stunt score. Stars unlock riders and cups.
- Cups: four races each, points 10 8 6 4 2, then a podium.
- Upgrades: engine, tyres, springs, body, three steps each, per vehicle type, bought with the existing points, visible on the machine.
- Own best lap as a ghost, four named rivals with habits and duels, one daily challenge made from the date, two held power-ups, a slow-motion finish replay.

## 5. Weather and surfaces
Rain, dust, snow and storm can change during a race: grip, spray, light, wet reflective road with puddles, mud on bodywork. Lighter version below the `Rich` look tier.
