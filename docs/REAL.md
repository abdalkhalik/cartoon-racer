# REAL.md: the real-look slice (version 1.4)

Goal: old Baghdad (track "Tigris Riverside", `TrackTheme.Riverside`), the red car (`Machine_roadster`) and Layla look and feel real. Every other world must look and run exactly as in 1.3. Direction and target pictures: `docs/concepts/real-look/`.

Names and signatures in this file are binding. Several people build parts of it at the same time.

## 1. Assets that already exist (never edit them)

`Assets/Resources/CRReal/`
- `RealSurfaces_Color.jpg` 4096x4096, 4 columns x 4 rows of 1024 px photo surfaces. First layer is top left, then left to right, then down. sRGB. Each layer is divided by its own average colour, so its average is 0.36 in LINEAR space: shader albedo = tint * sample.rgb / 0.36.
- `RealSurfaces_Detail.jpg` same layout, LINEAR data: R,G = normal x,y (0.5 = flat, +Y up), B = smoothness.
- `RealSky_Afternoon.jpg` 4096x1024, sRGB, a photo sky. U = compass, V = 0 at the horizon to 1 straight up (elevation / 90 degrees). The sun in the photo is at U = 0.595.

Layers (id = position + 1, 0 = no photo), size of one tile, photo average (sRGB):

| id | name | metres | mean |
|---|---|---|---|
| 1 | YellowBrick | 2.0 | .661 .557 .449 |
| 2 | PaleBrick | 2.0 | .669 .605 .507 |
| 3 | RedBrick | 1.2 | .700 .562 .414 |
| 4 | WornPlaster | 2.6 | .580 .516 .455 |
| 5 | Plaster | 3.0 | .663 .632 .620 |
| 6 | Paving | 2.4 | .569 .546 .507 |
| 7 | StoneBlock | 2.2 | .520 .449 .364 |
| 8 | Planks (boards run along U) | 1.8 | .378 .299 .231 |
| 9 | SandyGround | 3.0 | .576 .432 .309 |
| 10 | PalmBark (rings run along U) | 0.9 | .603 .559 .509 |
| 11 | Linen | 0.5 | .560 .560 .560 |
| 12 | Leather | 0.4 | .307 .173 .063 |
| 13 | RustMetal | 1.0 | .627 .531 .373 |

## 2. `Assets/Scripts/Look/RealLook.cs`

```csharp
namespace CartoonRacer
{
    public static class RealLook
    {
        public const int None = 0, YellowBrick = 1, PaleBrick = 2, RedBrick = 3, WornPlaster = 4, Plaster = 5, Paving = 6,
                         StoneBlock = 7, Planks = 8, SandyGround = 9, PalmBark = 10, Linen = 11, Leather = 12, RustMetal = 13;
        public const int LayerCount = 13;
        public static bool Enabled = true;                       // master switch; command line -realOff turns it off
        public static bool ActiveFor(TrackDefinition def);       // Enabled && Riverside && LookSettings.Current != LookTier.Classic && EnsureLoaded()
        public static bool Active { get; }                       // last value given to Begin
        public static void Begin(TrackDefinition def);           // called first thing when a race world is built, and with null for menus
        public static bool EnsureLoaded();                       // loads both arrays and the sky once, sets the global shader textures; false if missing
        public static Texture2D Sky { get; }
        public static float TileMetres(int layer);
        public static Color PhotoMean(int layer);                // sRGB
        public static string CraftedVariant(string resource);    // "Rider_layla_hi" -> "Rider_layla_real_hi" when Active and Resources/Crafted/<that> exists, else the same string
        public static Material Surface(float worldLayer = 0f);    // shared CR_SceneryReal material (cached per worldLayer)
        public static Material Road();                           // CR_SceneryReal with _RoadMode = 1
        // Puddles (filled by the world builder, read by the road shader and by splash effects)
        public const int MaxPuddles = 8;
        public static void SetPuddles(System.Collections.Generic.List<Vector4> all);  // xyz = centre, w = radius in metres
        public static void UpdatePuddles(Vector3 cameraPos);     // sends the 8 nearest to the shader, no allocations
        public static bool PuddleAt(Vector3 worldPos, out int index, out float depth01);
        public static void SplashPuddle(int index, float strength01);
    }
}
```

Global shader values (outside UnityPerMaterial): `_CRRealColor`, `_CRRealDetail` (2D arrays), `_CRRealSky` (2D), `_CRRealSkyYaw` (0..1 added to U), `_CRPuddles[8]` (xyz centre, w radius), `_CRPuddleHit[8]` (x = seconds since last splash, y = strength), `_CRPuddleCount`.

## 3. Mesh data

Vertex UV0 is a Vector4: xy = photo coordinates (already divided by the tile size), z = layer id (0 = none), w = occlusion (0 = open, 1 = fully dark corner). On the road, w = sand dust amount (0..1).

`SceneryMeshBuilder` gains (all in `SceneryNoise.cs`):
```csharp
public static bool BakeSurfaces;     // off by default. Off = output is byte for byte what it is today, no UV0 at all
public int Surface;                  // RealLook layer used by the following Add calls; 0 = none
public float SurfaceTint = 0.55f;    // 0 = keep the vertex colour, 1 = take the photo's own average colour (brightness of the vertex colour is kept)
public bool SurfaceTurn;             // turns the photo a quarter turn (vertical boards)
public float SurfaceShade;           // added to w
```
Projection per triangle, from its own geometric normal n: if |n.y| > 0.75 then (x, z); else t = normalize(cross(up, n)), u = dot(p, t), v = p.y. Smooth meshes with a Surface are split into separate triangles but keep their smooth normals.

## 4. Rules for everything
- Mobile first: 45 fps or more on a 4 year old mid-range phone. No per-frame allocations. Balanced tier: at most 4 texture samples on walls, 7 on the road. Best tier may add a little.
- Physics results for racing must not change: no change to forces, grip, colliders on the track or AI. `AIRaceAudit` must give the same lines as before.
- No religious buildings, no brands, no readable text, no weapons.
- Everything built at runtime needs its shader pinned by a material in `Assets/Resources/CRMats` so Android builds keep it.

## 5. Model files: CRFT version 2
Version 1 files stay valid. Version 2 = the same bytes, but in every section, directly after the `extra` block (vertexCount x 4 bytes), there are two more blocks: UV (vertexCount x 2 float32, u then v, v up) and SURF (vertexCount x 2 bytes: photo id, strength 0..255). Photo id 1..13 = RealLook layer, UV already in tiles; 255 = the model's own picture, UV 0..1; 0 = no photo.
`CraftedSection` gains `Vector2[] Uv` and `byte[] Surf` (null for version 1). Meshes built from version 2 sections carry TEXCOORD1 = (u, v, photo id, strength 0..1). Version 1 meshes carry no TEXCOORD1.
A model's own picture is `Resources/CRReal/<baseName>_Skin` (for `Rider_layla_real_hi` and `_lo`: `Rider_layla_real_Skin`), sRGB, true colours (not normalised).
`Resources/CRReal/<baseName>_SkinN` goes with it (linear data): R,G = tangent normal x,y, B = smoothness. Both pictures are used on photo id 255 vertices. On painted metal (paint mask above 0.5) the colour picture is a white-based multiplier for the paint, so the player's paint colour still works.
Letters and numbers in a model picture are stored mirrored, because the game's axes are left-handed.
Real models: `Rider_layla_real_hi/_lo.bytes`, `Machine_roadster_real_hi/_lo.bytes`. Same node names, same section names, same bind pose rules as today. They are picked only through `RealLook.CraftedVariant`.

## 6. Shared calls between the parts
```csharp
// Palette.cs, MatFactory
public static Material Crafted(Color paint, CraftedAsset asset);   // version 1 asset: same as Crafted(paint). Version 2: cached per paint + picture, _RealDetail = 1, _SkinTex set
// Cars/Crafted/CarGrime.cs (MonoBehaviour on the car root, only when RealLook.Active)
public float Dust01, Mud01, Wet01, Wear01;
public void AddDust(float a); public void AddMud(float a); public void AddWet(float a); public void AddWear(float a);
public static CarGrime Of(CarController car);   // null when the real look is off
// FX/RealStreet.cs
public static void Build(Transform parent, Vector3[] roadLeft, Vector3[] roadRight, int seed);  // loose market things and birds, called by RiversideStylized at its end
```

## 6. How the models and pictures are made (`Tools/CraftedArt/real/`)
- `body.py`, `parts.mjs`, `person.py`, `people.py`, `outfits.py`: the five drivers. The bodies come from the MakeHuman base mesh and system assets (CC0); clothes, helmets, caps, goggles, scarves, vests, hair and all painting are made here. `people.py` holds each driver's height, face mix, skin, hair and outfit.
- `car.mjs`, `car_pic.py`: the red roadster, sculpted from formulas, and its picture (panel gaps, louvres, rivets, chips, tyre wall and tread, number, dials).
- `rebake.mjs`, `tank.mjs`: the other vehicles (also the eight of `fleet.js`), made again from their own shape formulas on a finer grid (into `source/veh/`); the tank has a new shape. `skin.py`, `skin_cfg.py`: unwraps them and paints gaps, rivets, chips, dirt, wood, leather and rubber.
- `decimate.mjs`: triangle reduction that keeps edges and photo borders. `view.html`, `view.js`, `render.mjs`: preview pictures without Unity (letters look mirrored there).
- `layers.py` + `layers.json`, `skies.py` + `skies.json`, `leaves.py`: the photo surfaces (`Surf/`), the skies and the leaf cards. Source: Poly Haven (CC0). `surfaces.py` made the first set of 16 and the afternoon sky.
- No AI-made pictures are used in the game.

Rebuild (from `Tools/CraftedArt/real/`; downloads live in `source/`, which git ignores):
```
python layers.py                        (photo surfaces; photos must lie in source/ph)
python skies.py ; python leaves.py
node parts.mjs source/parts5.json
python person.py source source/parts5.json layla      (first: the others need its head)
python person.py source source/parts5.json sami       (then nuri, adam, huda)
node car.mjs hi ; node car.mjs lo ; python car_pic.py
node rebake.mjs                         (all eight other vehicles)
python skin.py buggy cruiser pip scrambler riverboat speedboat stuntplane tank
python skin.py tuktuk monster kart snow airboat heli quffa icevan
```
`source/` holds `ph/` (Poly Haven), `dl/mh/` (MakeHuman base mesh, rig, targets) and `mhx/` (skins and eyebrows unpacked from `makehuman_system_assets.zip`).

## 7. Checking it
`CartoonRacer.exe -autoshot <folder> -autoshotLevels 27 -autoshotTier 2 -autoshotViews` takes the normal pictures, eight close views and writes a `[AutoShot] PERF` line. Add `-realOff` for the 1.3 look. Tigris Riverside is level index 27. `-realAll` also switches on worlds that are not in the `WorldReady` table yet.

# PART 2: ALL WORLDS

Part 1 built one world. Part 2 brings the same realism to every world, vehicle and driver. Everything in part 1 stays true unless a line here changes it. Tigris Riverside must keep looking as it does now.

## 8. Rules of part 2
- `RealLook.ActiveFor(def)` is now true for every world whose theme is marked ready, on Balanced and Best. The Light tier (`LookTier.Classic`) and `-realOff` must give exactly today's picture, mesh for mesh.
- Racing must not change: no change to colliders, triggers, track points, road width, obstacle places, forces, AI or random sequences used by them. Scenery keeps its places (same layout code, same random calls in the same order). Only meshes, materials, colours, light and small collider-free details change.
- Same meshes, two looks: a mesh function that is cached by a key must add `"|R"` to its key while `SceneryMeshBuilder.BakeSurfaces` is on, so that both versions can live side by side.
- Budget per world on Best: at most the vertex count of 1.3 plus 15 percent, at most plus 20 SetPass calls. Balanced: not more vertices than 1.3. No allocations per frame.
- Real does not mean grey. Worlds keep their own colours and mood, as a good photograph of a real place would show them: rich, sunlit, with dirt, wear, soft shadows and distance haze. No cartoon outlines, no flat plastic colour, no perfectly round or straight shapes where nature would be uneven.
- Never: religious buildings, brands, readable text, weapons in the scenery, alcohol, gambling.

## 9. Photo surfaces: one file each
`Resources/CRReal/Surf/<Name>_C.jpg` (colour) and `<Name>_D.jpg` (detail), 1024x1024, packed like the sheets of part 1. The two old sheets `RealSurfaces_Color/_Detail` go away. **Global id** = the number below; meshes always store the global id, never a slot. Constants in `RealLook` have these names. `LayerCount` = 57.

| id | name | metres | mean (sRGB) |
|---|---|---|---|
| 1 | YellowBrick | 2 | 0.661 0.557 0.449 |
| 2 | PaleBrick | 2 | 0.669 0.605 0.507 |
| 3 | RedBrick | 1.2 | 0.700 0.562 0.414 |
| 4 | WornPlaster | 2.6 | 0.580 0.516 0.455 |
| 5 | Plaster | 3 | 0.663 0.632 0.620 |
| 6 | Paving | 2.4 | 0.569 0.546 0.507 |
| 7 | StoneBlock | 2.2 | 0.520 0.449 0.364 |
| 8 | Planks | 1.8 | 0.378 0.299 0.231 |
| 9 | SandyGround | 3 | 0.576 0.432 0.309 |
| 10 | PalmBark | 0.9 | 0.603 0.559 0.509 |
| 11 | Linen | 0.5 | 0.560 0.560 0.560 |
| 12 | Leather | 0.4 | 0.307 0.173 0.063 |
| 13 | RustMetal | 1 | 0.627 0.531 0.373 |
| 14 | Grass | 2.4 | 0.553 0.480 0.329 |
| 15 | DryGrass | 2.4 | 0.644 0.553 0.458 |
| 16 | ForestFloor | 2.4 | 0.481 0.444 0.317 |
| 17 | Leaves | 2 | 0.512 0.407 0.233 |
| 18 | Mud | 1.8 | 0.316 0.280 0.226 |
| 19 | DirtRoad | 2.4 | 0.697 0.534 0.382 |
| 20 | StonyDirt | 2.4 | 0.517 0.453 0.377 |
| 21 | Rubble | 3 | 0.538 0.488 0.431 |
| 22 | BeachSand | 5 | 0.505 0.446 0.359 |
| 23 | DuneSand | 3 | 0.625 0.565 0.421 |
| 24 | CrackedEarth | 2 | 0.759 0.619 0.475 |
| 25 | RedRock | 2.6 | 0.517 0.393 0.278 |
| 26 | Sandstone | 3 | 0.751 0.579 0.419 |
| 27 | Cliff | 4 | 0.507 0.407 0.312 |
| 28 | MossCliff | 14 | 0.424 0.360 0.237 |
| 29 | MossyRock | 3 | 0.422 0.413 0.337 |
| 30 | BurntGround | 1.8 | 0.377 0.328 0.278 |
| 31 | Snow | 3 | 0.555 0.554 0.561 |
| 32 | PatchySnow | 2.6 | 0.530 0.525 0.515 |
| 33 | PineBark | 1.2 | 0.391 0.315 0.246 |
| 34 | Bark | 1.1 | 0.346 0.314 0.245 |
| 35 | Thatch | 2 | 0.526 0.455 0.352 |
| 36 | Asphalt | 4 | 0.334 0.332 0.313 |
| 37 | OldAsphalt | 4 | 0.522 0.506 0.493 |
| 38 | SmoothAsphalt | 2.4 | 0.261 0.266 0.267 |
| 39 | ConcreteFloor | 3 | 0.333 0.335 0.326 |
| 40 | StainedWall | 3 | 0.808 0.726 0.625 |
| 41 | TreadPlate | 0.8 | 0.236 0.194 0.109 |
| 42 | PaintedSteel | 2.5 | 0.165 0.246 0.301 |
| 43 | Corrugated | 2.4 | 0.332 0.401 0.262 |
| 44 | Shutter | 2 | 0.486 0.500 0.511 |
| 45 | RubberTile | 2 | 0.124 0.128 0.143 |
| 46 | RoofTile | 2.6 | 0.455 0.393 0.331 |
| 47 | Soil | 1.8 | 0.418 0.333 0.230 |
| 48 | Rock | 2.4 | 0.522 0.458 0.372 |
| 49 | Ice | 3 | 0.628 0.770 0.854 |
| 50 | Chocolate | 3 | 0.346 0.197 0.118 |
| 51 | Sponge | 2 | 0.869 0.687 0.385 |
| 52 | Biscuit | 2 | 0.760 0.548 0.290 |
| 53 | Sugar | 1.4 | 0.944 0.933 0.919 |
| 54 | Icing | 3 | 0.969 0.964 0.959 |
| 55 | Wafer | 1.6 | 0.882 0.663 0.372 |
| 56 | HardCandy | 2 | 0.863 0.863 0.873 |
| 57 | Meringue | 2.4 | 0.968 0.935 0.878 |

49 to 57 are made from formulas (sweets, ice); the rest are photographs.

**Slots.** `RealLook.Begin(def)` works out the list of surfaces a level needs (at most 20), builds one `Texture2DArray` for colour (sRGB) and one for detail (linear) with exactly these slices and all mip levels, copied on the CPU (`GetRawTextureData<byte>`/`GetPixelData` per mip -> `SetPixelData`, `Apply(false, true)`), then unloads the single pictures (`Resources.UnloadAsset`). The arrays are kept until a level with another list starts; the old ones are destroyed first. Global shader values: `_CRRealColor`, `_CRRealDetail` (the arrays) and
```hlsl
float _CRLayerSlot[64];                                                            // global id -> slice, -1 = not loaded
float CRSlot(float id) { return _CRLayerSlot[(int)clamp(id + 0.5, 0.0, 63.0)]; }    // call it in the vertex shader
```
If a loaded picture is not in a block-compressed format (very old phones without ASTC), the real look stays off for the session, because the arrays would be too big.

Every level has: WornPlaster, StoneBlock, Planks, SandyGround, Linen, Leather, RustMetal (road objects and vehicles use them). In addition:
- SunnyMeadow: Grass DryGrass DirtRoad StonyDirt Asphalt MossyRock Bark MossCliff RoofTile Plaster PaleBrick Thatch RedBrick
- Farm: Grass DryGrass Soil DirtRoad StonyDirt OldAsphalt Bark Thatch Corrugated RedBrick RoofTile MossyRock MossCliff
- Forest: ForestFloor Leaves Grass Soil StonyDirt DirtRoad PineBark Bark MossyRock MossCliff Rock Thatch
- Swamp: Mud ForestFloor Leaves Grass Soil StonyDirt Bark PineBark MossyRock MossCliff Corrugated Thatch
- Dunes: DuneSand Sandstone CrackedEarth YellowBrick PaleBrick Plaster PalmBark RedRock Cliff Paving DirtRoad StonyDirt Thatch
- Beach: BeachSand DuneSand PalmBark Grass MossyRock Rock MossCliff Thatch Plaster RoofTile OldAsphalt Paving PaleBrick
- Mesa: Cliff RedRock Sandstone CrackedEarth StonyDirt DryGrass DirtRoad Bark Rubble Corrugated Asphalt
- Volcano: BurntGround Rubble Rock StonyDirt Cliff RedRock SmoothAsphalt CrackedEarth Bark TreadPlate MossyRock
- Glacier: Snow PatchySnow Ice Rock Cliff MossyRock PineBark Bark Rubble Corrugated StonyDirt Plaster
- Mine: Rock Cliff Rubble StonyDirt DirtRoad Bark TreadPlate ConcreteFloor MossyRock Soil Corrugated
- RobotFactory: ConcreteFloor SmoothAsphalt Asphalt OldAsphalt StainedWall TreadPlate PaintedSteel Corrugated Shutter RubberTile RedBrick Paving Grass
- NeonCity: SmoothAsphalt Asphalt ConcreteFloor StainedWall PaintedSteel Shutter TreadPlate RubberTile Paving RedBrick Corrugated Plaster RoofTile
- CandyCanyon: Chocolate Sponge Biscuit Sugar Icing Wafer HardCandy Meringue Grass
- Riverside: YellowBrick PaleBrick RedBrick Plaster Paving PalmBark
- Boat levels (Boat, Speedboat) also: BeachSand MossyRock MossCliff PalmBark; plane levels also: Grass MossCliff Rock RoofTile (as far as they fit in 20).

## 10. `RealLook` additions
```csharp
public const int YellowBrick = 1 ... Meringue = 57;                        // every name of the table
public static bool WorldReady(TrackDefinition def);                      // a small table by TrackTheme plus "is it a water or plane level"; today only Riverside. Command line -realAll makes every world ready
public static bool ActiveFor(TrackDefinition def);                       // Enabled && WorldReady(def) && not Classic && pictures can be loaded
public static int[] LayersFor(TrackDefinition def);                      // the list above
public static Material Leaves();                                         // shared LeafReal material (template CRMats/CR_LeafReal)
public static Material Glow(Color c, float strength);                    // cached; lamps, neon, lava cracks, crystals: SceneryReal with emission, blooms on Best
public static Texture2D Sky { get; }                                     // the sky of the current level
```
`Surface()`, `Road()`, `TileMetres`, `PhotoMean`, `CraftedVariant` and the puddle calls stay as they are.

## 11. Leaves, grass and trees
`Resources/CRReal/RealLeaves.png`, 2048x2048, sRGB with alpha: 4 x 4 cards of 512 px, card 0 top left, then left to right, then down. True colours. Every plant grows upwards from the middle of the bottom edge of its card.
0 FirBough, 1 FirTip, 2 PineTuft, 3 LargeLeaves (round clump), 4 SmallLeaves (round clump), 5 FeatherLeaves (round clump), 6 DenseLeaves (many tiny leaves, for far trees), 7 Grass, 8 LongGrass, 9 DryGrass, 10 Fern, 11 BroadWeed, 12 Flowers, 13 Reeds, 14 Grain, 15 BareTwigs.

A vertex with **UV0.z >= 100 is a leaf card**: z = 100 + card number, xy = place inside the card (0..1, v up), w = shade 0..1. Vertex colour = tint (white = photo colour), vertex alpha below 0.95 = wind sway as today. Normals of tree cards point away from the middle of the crown, normals of grass point up: soft, round light, no visible flat cards.

`SceneryMeshBuilder` gains:
```csharp
public void AddLeafCard(Vector3 foot, Vector3 up, Vector3 side, int card, Color tint, Vector3 normalCentre, float swayFoot, float swayTop, float shade = 0f, int bend = 0);
// foot = middle of the bottom edge, up = full height vector, side = full width vector, bend = extra rows for a curved card. Only when BakeSurfaces is on, else it does nothing
```
`ToMesh` puts leaf triangles into **submesh 1** and everything else into submesh 0. Meshes without leaves keep one submesh. `RealMesh` (new file `SceneryKit/RealMesh.cs`):
```csharp
public static class RealMesh
{
    public static void SetMaterials(MeshRenderer mr, Mesh mesh, Material solid);          // one or two shared materials, by mesh.subMeshCount; the second is RealLook.Leaves()
    public static bool HasLeaves(Mesh mesh);
}
```
Every place that puts a scenery mesh on a renderer or joins meshes into chunks must handle a second submesh (leaves go into their own chunk mesh) and must carry UV0.

`FoliageMeshes` keeps all its public functions, sizes and pivots. While `BakeSurfaces` is on they return the real plant: trunk and branches with a bark surface, crowns and bushes from leaf cards (near version about 40 to 90 cards, far version 8 to 14 big cards), so every world gets real trees through the calls it already makes. New: `FoliageMeshes.GrassTuft(int kind, int seed)` (kind = card 7..14, two or three crossed bent cards).

`LeafReal.shader`: same light, fog, wet and snow behaviour as SceneryReal, two-sided, alpha cut at 0.45, some light shining through leaves against the sun, cuts also in shadow and depth passes, wind from vertex alpha.

## 12. Ground and road of all other worlds
`GroundReal.shader` (road and terrain, not used by Riverside) and `Track/RealRoad.cs`.
- Road: a visual mesh over the unchanged road collider (the old renderer is switched off, as Riverside does it), about 9 columns across. UV0 = (metres across / tile, metres along / tile, layer A, dust 0..1), UV1 = (layer B, share of B 0..1, wheel track 0..1, edge 0..1). A and B are mixed by height (the lower one fills the joints), so gravel, mud, snow or leaves creep in from the verges and lie between the wheel tracks. Asphalt: patches, sealed cracks, darker polished wheel lines, worn paint lines, tyre marks before corners. Soft roads: two pressed wheel tracks, loose stuff in the middle and at the sides.
- Terrain: near-road surface, main surface and steep surface per world, mixed by distance to the road, noise and slope, world-space photo coordinates, plus a second, much larger scale so that no repeat is visible. The painted colours of today stay as a soft tint (about 35 percent).
- Samples: Balanced at most 7, Best at most 10.
- Puddles from `RealLook.SetPuddles` with the look of part 1: many in Swamp and Neon, some in Forest, RobotFactory and Dirt Rally, none elsewhere unless it rains.

| world | road A / B | near / main / steep ground |
|---|---|---|
| SunnyMeadow | Asphalt / DryGrass (Dirt Rally, Iron Valley: DirtRoad / StonyDirt) | DryGrass / Grass / MossCliff |
| Farm | DirtRoad / Grass | Soil / Grass / MossCliff |
| Forest | DirtRoad / Leaves | Leaves / ForestFloor / MossCliff |
| Swamp | Mud / Leaves | Mud / ForestFloor / MossyRock |
| Dunes | DirtRoad / DuneSand | DuneSand / DuneSand / Sandstone |
| Beach | BeachSand / DuneSand | BeachSand / BeachSand, Grass inland / MossyRock |
| Mesa | StonyDirt / DirtRoad | DirtRoad / CrackedEarth / Cliff |
| Volcano | SmoothAsphalt / BurntGround | BurntGround / Rubble / Rock |
| Glacier | Snow / Ice | PatchySnow / Snow / Rock |
| Mine | StonyDirt / Rock | Rubble / StonyDirt / Cliff |
| RobotFactory | ConcreteFloor / Asphalt | OldAsphalt / ConcreteFloor / StainedWall |
| NeonCity | SmoothAsphalt / Asphalt | Paving / ConcreteFloor / StainedWall |
| CandyCanyon | Biscuit / Chocolate | Sugar / Sponge, Icing patches / Chocolate |

## 13. Skies and light
`Resources/CRReal/RealSky_<name>.jpg`, 4096x1024, laid out like `RealSky_Afternoon`. The sun in the scene must stand where the photo sun stands (`_CRRealSkyYaw`), and the fog colour must match the horizon.

| sky | sun at U | sun height | horizon colour |
|---|---|---|---|
| Clear | 0.6 | 43.0 | 0.76 0.824 0.878 |
| Mist | 0.618 | 44.1 | 0.774 0.796 0.778 |
| Sunset | 0.605 | 2.4 | 0.76 0.583 0.453 |
| Snow | 0.619 | 17.1 | 0.789 0.815 0.833 |
| Storm | 0.469 | 34.7 | 0.402 0.425 0.44 |
| Night | 0.6 | 38 | 0.36 0.25 0.47 |
| Afternoon | 0.595 | 48 | 0.93 0.885 0.8 |

Night has no sun (moonlight). Clear: SunnyMeadow, Beach, Mesa, Sky Meadow, Candy Bay, Dirt Rally, Iron Valley. Afternoon: Riverside, Farm, CandyCanyon, Dunes, Choco Rapids, Sugar Sprint. Mist: Forest, Swamp. Sunset: Volcano, Ash Battalion, Sky Factory. Snow: Glacier. Storm: Thunder Bay, RobotFactory, Steel Yard. Night: NeonCity, Neon Moto GP; Mine uses Night only for reflections, its background is black rock.
`WorldLook` gets one `WorldMood` per world for the real look (`RealMood(def)`), natural film-like contrast, true sun and sky colours, saturation close to 0, haze that eats far hills. Weather still works on top.

## 14. What each world should look like
- **Sunny Meadow, Dirt Rally, Iron Valley, Sky Meadow islands:** an English country lane in May. Tall grass and flowers moving at the verge, old oaks, hawthorn hedges, dry stone walls with moss, a stone farmhouse with a tiled roof, hay.
- **Harvest Fields:** ripe grain up to the fence, ploughed earth, a wooden barn with a rusty tin roof, straw bales, dust in low sun.
- **Pine Hollow:** tall dark firs, ferns, fallen trunks with moss, needles and leaves on the ground, light through mist.
- **Croc Creek:** brown water, roots, reeds, mud, hanging moss, planks and tin huts on posts.
- **Sun Dunes:** wind ripples, worn sandstone ruins, date palms, a mud-brick village, sand blown over the road.
- **Palm Cove:** pale wet sand, coconut palms, driftwood, wooden beach huts with thatch, black rocks in foam.
- **Red Mesa:** layered red cliffs, dry bushes, cracked earth, a tin petrol shack without text, dust.
- **Ember Ridge, Ash Battalion:** black basalt, glowing cracks with orange light on nearby rock, ash, burnt trees, smoke.
- **Frost Peak:** real snow with blue shadows, firs loaded with snow, blue glacier ice, grey rock faces, a log hut.
- **Deep Delve:** wet rock walls lit by work lamps, timber props, rails, ore carts, clusters of real quartz with a faint glow.
- **Robot Factory, Steel Yard, Sky Factory:** an old working plant. Steel frames, corrugated halls, pipes with rust streaks, painted hazard stripes that are chipped, oil on concrete, sodium lamps, robots as real machines with bolts and cables.
- **Neon Downtown, Neon Moto GP:** a big city on a rainy night. Wet asphalt that mirrors the lights, real house fronts with lit rooms, neon tubes (shapes only, no letters), steam from grates.
- **Candy Canyon, Candy Bay, Choco Rapids, Sugar Sprint:** as if a pastry chef built it and a food photographer lit it. Sponge cliffs with cream between the layers, poured chocolate, crisp biscuit road, sugar crystals, boiled sweets that let light through, icing that has run and set.
- **Water levels:** water with real depth: clear and green over sand, dark far out, small wind waves, sun glitter, white broken foam at rocks and behind boats, the photo sky mirrored in it.
- **Plane levels:** soft real cloud tops lit by the sun with blue shadow sides, farmland or factory far below in haze.

## 15. Vehicles and drivers
All vehicles and riders get `_real` models as in section 5 (buggy, cruiser, pip, roadster, scrambler, riverboat, speedboat, stuntplane, tank; layla, sami, nuri, adam, huda). They are picked up through `RealLook.CraftedVariant` as soon as the files exist. Dirt, wet and wear effects of part 1 must work on, or stay off, every vehicle type without errors: no road dust on boats and planes, spray and wet hull instead.

## 16. Pictures for clouds, smoke and spray (computed by Tools/CraftedArt/real/puffs.py)

- `Resources/CRReal/RealClouds.png` (2048x2048, data, sRGB off). Counted from the top: rows 0 to 2 hold two wide cumulus each (1024x512, flat base at 13 percent of the tile height), row 3 holds four towers (512x512). R = sun light (sun up, to the left and in front), G = sky light, B = light from behind (bright rim), A = cover. Drawn by `CartoonRacer/CloudReal` with the template `CRMats/CR_CloudReal`; `RealClouds.cs` builds the cards of a level.
- `Resources/CRReal/RealPuffs.png` (1024x1024, 4 by 4 tiles). From the top: rows 0 and 1 eight dust and smoke puffs, row 2 four water splashes (foot at 6 percent above the lower edge), row 3 four loose bursts of drops. RGB = grey shade, A = cover. Shared through `FXTextures.RealPuffs`, used by `RealSmoke`, `WheelFX`, `AmbientWorldFX`.
- No effect in the real look may be a round soft ball.
- Lamps: `HeadLights.AddLamp(Vector3 pos, Color colour, float radius)` while a level is built; the 8 nearest are drawn (4 on Balanced).
- Smoke and steam: `RealSmoke.Plume(Transform parent, Vector3 pos, float height, float width, Color colour, float speed, int seed)`, at most 10 per level.

## 17. Notes on the finished worlds

**Night and lamps.** `NightGlow.shader` draws lamp heads, lit windows and neon tubes: vertex colour times
`_Glow`, no lighting, very little fog. `LightPools.cs` lays soft pools of light on the ground under lamps and
neon walls. `HeadLights.AddLamp(pos, colour, radius)` gives the nearest lamps to the ground shader. Neon tubes
use a white glow material and carry their colour in the vertices; a coloured material would square the colour.

**Clouds.** `FX/RealClouds.cs` builds the clouds of the sky levels from picture cards in one mesh, lit by the
level's own sun (`CloudReal.shader`). Nothing may reach into the flying lane. The land far below is one drawn
picture per sky level (`RealBelow_Valley`, `RealBelow_Works`, made by `Tools/CraftedArt/real/below.py`).

**Air.** Spray, dust, smoke and exhaust are drawn without lighting. Every such effect multiplies its colour by
`FX.RealAir()`, the brightness of the sun and sky with a little of their colour, so it is dark at night. Puffs
are flat pictures, so the road cuts a straight edge through one that sits in it: dust that rolls along the
ground starts about 0.7 m up and does not sink (`SettleGroundPuffs`, landing ring in `FX.cs`), and the spray of
boats goes through `EmitSplashOnWater`, `EmitDropsOnWater` and `EmitMistOnWater`, which end a card or start it high
enough before its lower edge reaches the sea. Depth fading does not help: phones have no depth texture.
Loose smoke, dust and snow are few, wide and thin puffs that melt into one cloud. The many small dense ones of
1.3 look like popcorn with the real smoke picture, most of all over dark ground, so everything is thinner over
the volcano (`FX.RealThin`). Smoke trails are laid by distance, not by time. The effect pools outlive a level:
set both the real and the 1.3 values before every burst.

**Things on the road.** `RealHazardMeshes`: `BrassCoin(theme)`, `ItemBox()`, `CrateLifter(theme)` (a patched
balloon, or a cargo drone in the factory and the city). They only change the picture; colliders, places and
timing are those of 1.3.

**Trees.** `RealPlants.AddFullCrown` makes every broad-leaved crown: a dark heart and leaf cards spread evenly
over an uneven egg. Do not build crowns from separate clumps at branch ends; they look like umbrellas.

**Grass and weeds.** Every picture in `RealLeaves.png` fans out from one root and stays clear of the left and right
edge of its card. A picture that fills the card from side to side looks like a box on open ground (that was the dry
grass until 2026-12-25). Desert bushes are feathery leaves with straw between them, not broad green leaves.

**Coast.** `WaterSkyMeshes.BuildRealHeadland` makes the islands of the storm bay. Ask
`RealHeadlandHeight(variant, x, z)` for the ground height when something stands on one.

**Still water.** Puddles use surface id 200 in TEXCOORD1.z (`RealHazardMeshes.WaterMirror`): `Crafted.shader`
then mirrors the whole sky from the side and shows the mud when looking straight down. In the night levels
(`_CRHeadPos.w` > 0) it mirrors the lit city as well. `ObstacleManager.LayOnRoad` bends rim and water to the
height of the road, so a puddle in a bend is not cut off, and `CutPaint` removes the painted lines inside it.
The rim takes the colour of the road of that world (`RealHazardMeshes.PuddleRoadColor`), darker where it is wet.

**Waves.** Never build waves from cosine trains: one train looks like corduroy and crossing trains look like a
woven net, above all from far away. `_RealWater` in `CRWater.shader` picks the code: 0 is the 1.3 look, 1 the sea
and the chocolate (`EvalRealWaterNormals`), 0.25 (`WaterSkyDecorator.RealRipples`) rivers, ponds, swamps and
lagoons (`EvalRealRipples`). Both real versions use short crests made of noise, rough and smooth patches, and fade
ripples that are smaller than a pixel. Rivers and ponds also carry two finer trains of ripples close to the camera
(under about 0.5 m long): without them near water shows big smooth patches and looks like oil. `_BankMirror` is the
colour of the banks and trees that calm water mirrors low down; its alpha is their height (0 = none). Without it a pond
looks like a flat blue disc.
Foam is a see-through lace: within about 35 m of the camera the soft patches are cut by bubbles of two sizes
(`FoamBubble`), dense near the bank and only strands and a thin film further out. Smooth white patches look like paint.

**Walls.** Blocks in a row need upright ends (`AddStoneBlock(..., uprightEnds: true)`): the taper of 1.3 also shortens
a block, which leaves a V between every two barriers. An overhanging top course needs an underside, or the sky shows
through the slot. Avoid ledges narrower than about 3 cm: they break up into a dotted bright line. Whatever stands on a
wall starts on top of it; hidden feet poke through the face.

**Standing on the ground.** 1.3 places most things by the height under their middle, so on a slope one side hung in the
air. `RealGround.cs` repairs that at the end of the layout, by object name (`MakeRules`) and by model name (`MakeModels`,
which has the last word). Buildings, trunks and posts reach down into the ground (`Root`), boulders grow out of it
(`Rock`), bales and logs lean with the slope (`Lean`), upright small things follow it (`Skew`), dunes, drifts and tracks
lie on it (`Drape`). A thing with a collider keeps its transform, only its picture changes. A new thing needs a name in one
of the two tables. The height is always `TrackTerrain.SampleHeight`, which is exactly the drawn triangles.
On the water levels a thing may only change in height, never on the map: the sizes seen from above decide where the sea
is calm, and boats feel that.

**Boulders at cliffs.** They lie at the foot, half sunk. On the steep slope above it their dark undersides look like
holes. The cliffs of Red Mesa are drawn about twice as high as wide, so boulders inside the model are flat and level.
`RealGround` sinks such a loose stone as a whole (`WithStones`, `FindStones`). Pulling its lower points down one by one,
as for the foot of the cliff itself, turns every boulder into an upright block.

**Falling water.** `RealFalls.cs` builds every waterfall: a rounded sheet, loose strands and an end that frays out in
the air or runs into a pool. `CRWater.shader` draws it with `_FallAmount` = 1. Water in the mine uses
`RealFalls.CavePoolMaterial`. Never paint glowing bars on water as reflections.

**Trees in flower.** The last value of `AddLeafCard` (`bloom`) turns green leaves into pale petals. Never tint green
leaves pink, that gives brown. A far tree needs at least 12 pairs of cards, or its black heart shows.

**Icing.** A drip is one solid tongue that starts on top of the cake and ends inside its side (`AddIcingDrip`).
Open strips in front of the cake hang in the air as soon as somebody looks from the side.

**Signs.** The corner sign carries one bent arrow and nothing else, as in 1.3.

**Boats.** The body that takes part in the race still cuts through wave crests as in 1.3, and that used to put the sea
inside the open boat. Now only the picture is lifted (`CarVisual.KeepAfloat`) until the whole rim is 0.30 m clear of the
water, and an invisible lid in the open hull (`AddHullLid`) keeps any water out of it. The sea is therefore drawn after
the lid (`renderQueue` Geometry + 20). Both looks have this; the physics are untouched.

**Ice.** The ice around a frozen car is frosted (smoothness 0.52). Smooth as a mirror, one of its flat faces threw the
whole sun back and showed as a white triangle.

**Tyre marks.** Their strips are drawn without lighting and their numbers count as linear light, so `WheelFX.RealMarkColor`
converts the colour and dims it with the daylight. Rubber must never be lighter than the road, at night too. Only
furrows in dry sand, earth and snow are a little lighter than the ground.
A tyre leaves no mark on a puddle: `RealHazardMeshes.OverPool` knows the outline of every puddle on the road.

**Wheat.** Leaf cards must keep their shape: a card is about as wide as it is high. One card stretched over a whole
field cell turns every ear into a plank. `AddWheatStrip` sets several cards side by side.

**Contact shadows.** `FX/ContactShadow.cs` lays a soft dark spot under every tyre or track and a wide faint one
under the body. The shadow map only shows the shadow the sun throws to the side; without the spots a car
seems to hover over a bright road.

**No cross shapes.** Nothing in the game may look like a religious sign: a mast has a slanted boom and stays
instead of a crossbeam, a telegraph pole carries one arm at the very top and an equal one below it, an antenna
has four short arms, a street lamp has no ladder bar under its lantern, and the chin strap of a helmet is dark
leather (a light strap over the light stripe made a white cross on the back of every helmet, also in 1.3). The star
on the power-up boxes has five points and no dots around it (both looks), and the hoops of the steel ball are all
parallel: two hoops at right angles are a cross.

**Level cards.** The menu shows `Resources/UI/Levels/l<nn>_real.jpg` (640x360, real game pictures from the
driving camera without buttons) when the real look is on, else the 1.3 card `l<nn>.jpg`.

**Sun on dry ground.** `_SunGloss` in `GroundReal.shader` sets how strongly dry ground throws the sun back
(`RealRoad.SunGlossFor`). The factory yard uses 0.30; with 1 it looks like snow under its cloudy sky.

**Giant power-up.** Fault of 1.3, fixed in both looks: `ForceMode.Acceleration` ignores the inertia of the body,
so the longer levers of a grown vehicle turned it too hard and a giant tank shook itself up into the sky.
`CarController.SpringPushPoint` divides the lever by the square of the scale, and the springs grow with the
vehicle so that its wheels stand on the road. At normal size nothing is different.

**Checking the scenery.** Three checks found most of the faults that the race pictures did not show, so repeat them after
a change to models or places: (1) for every thing the gap between its lowest points and the drawn ground, (2) for every
model the parts that touch no other part, (3) close pictures of the worst places of both lists from two or three sides.
Most entries of the second list are glow halves of models in two pieces or crumbs on the ground and are fine.

**The race is that of 1.3.** Every collider of every level is the same in both looks: when the picture of a thing turns
or grows, its collision box keeps the old place and direction on a child object (`CollisionPart`). Checked for all 28
levels by writing down every collider in both looks. The only difference left: some house boxes of Neon Downtown are a
little taller or lower than before, high above the road. Race results still differ a little late in a race, because the physics engine
rounds differently as soon as anything in the scene changes: the 1.3 look differs from itself just as much
(65 of 308 result lines) when a few boxes are put far outside the track.

**Phones.** The Android version draws with OpenGL ES 3 only and uses the quality level "Mobile". After a shader change,
build a Windows test version with `GraphicsDeviceType.OpenGLES3` and with this quality level only (leave "PC" out of the
build), then start it with `-force-gles`: it holds the same shader versions as the phone app, while a normal Windows build
has more of them and hides a missing one. All 28 levels were checked this way in Light, Standard and Best on 2026-12-25, the
garage and the five modern vehicles too. A phone allows 16 textures and 15 outputs per vertex in one shader, and 224 single
values (vectors) per pixel shader; the most used are 9, 8 and 134. Positions, photo coordinates and time stay in `float`,
because phones calculate `half` with 16 bits. The sun highlight of every lit shader comes from `SunGlint.hlsl` for the same
reason: where a glossy surface shines, `half` has no digits left and the highlight would show rings; a PC never shows that.
Compared with 1.3 on the same PC, Balanced needs about the same processor time and 30 to 70 percent more graphics time.
Since 2026-12-26 the settings offer Low, Medium, High and Ultra (`docs/GRAPHICS.md`): Low is what this document calls
Light, Medium and High are Standard, Ultra is Best.

**Right in front of the camera.** Smoke, dust, rings and shields are made from the template `CR_ParticleFade` and fade out
there, otherwise a shockwave ring lies over the road as a flat sheet. A shader keyword that is only switched on while the
game runs needs a template material like this one, or the build leaves its version out without a word. Smoke, dust and spray
come from `MatFactory.Puffs`, which fades between 0.5 and 1.5 m only: at full speed the smoke of the player's own drift is
seen about 2 m from the camera, and a longer fade makes it disappear. What surrounds a vehicle (shield, frost, magnet) fades
between 0.8 and 2.0 m, because at a wall the camera comes close behind the vehicle. Fading against the ground ("soft
particles") is not used: it needs a depth picture that phones do not make here.

**Memory.** A mesh made with `new Mesh()` stays in memory when its level is destroyed, about 30 MB per level.
`GameDirector.RebuildTrack` therefore calls `Resources.UnloadUnusedAssets()` once for every new level. Measured over one
tour through all 28 levels (2026-12-25): the meshes grew from 63 to 906 MB of graphics memory without it and stay between
41 and 103 MB with it.
So everything that must outlive a level needs a C# field that holds it (a static store is fine); a shader global or a
material property block alone does not count. Model files are given back as soon as they are read.

**Size.** From Google Play, 1.4 is a download of 166 MB (1.3: 60 MB), measured with `bundletool get-size total` for 64-bit phones.
Google allows 500 MB for the base part of a bundle; above 200 MB it warns players who are on mobile data. What fills the app before
it is packed: pictures 128 MB (surfaces 53 MB of it), sculpted models 65 MB, shaders 7 MB.
On phones the skies, the land below and the paint of machines and riders are stored as ASTC 8x8. In close-up renders at phone size
nobody can tell them from 6x6 (50 to 61 dB), and they take half the space: 21 MB less to download. The surface colours stay at 6x6:
8x8 would make ground and walls visibly softer (27 to 32 dB against the original) to save about 15 MB more.

**Loading.** The real look builds more than 1.3 did, so the big calculations are shared among the processor cores with
`RowWork.For` (`Core/RowWork.cs`): ground heights, normals and colours, the smoothed track field, the calm grid and the
vertex colours of the water, and the far hills. A shared row reads what it likes but writes only to its own array places;
it never touches Unity objects, `UnityEngine.Random`, `LightWorldHelper` counters or the `RiversideMeshes` cache. `ToMesh`
joins equal corner points with a table that is used again for every mesh and given back after the level is built. With the
finished scenery (2026-12-25, a PC half busy with other work) a level shows after 0.48 s the first time and 0.42 s later;
the 1.3 look needs 0.23 and 0.19 s. So the real look takes about twice as long to load, and as long as 1.3 to start a race.
A change to these parts must leave every mesh bit for bit the same: compare a fingerprint of all meshes, places and
materials of the 28 levels in both looks before and after.

**Limits.** At most 1.2 million vertices in the scene of one level on Best (count of all mesh renderers),
and no level slower than 1.3 on the Light tier, which never shows the real look.

## Arabic interface font

Racer Arabic is a renamed subset of [Noto Sans Arabic](https://github.com/google/fonts/tree/main/ofl/notosansarabic) by The Noto Project Authors. The game embeds a static weight of 700 at normal width with Arabic presentation forms for Unity's legacy text renderer. See the [SIL Open Font License](../Assets/Resources/UI/Fonts/OFL-Arabic.txt) distributed with the font.
