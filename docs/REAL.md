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
- `body.py`, `parts.mjs`, `person.py`: Layla. The body comes from the MakeHuman base mesh and system assets (CC0); suit, helmet, goggles, gloves, boots, hair and all painting are made here. `person.py . parts.json` writes both detail levels and both pictures.
- `car.mjs`, `car_pic.py`: the red roadster, sculpted from formulas, and its picture (panel gaps, louvres, rivets, chips, tyre wall and tread, number, dials).
- `decimate.mjs`: triangle reduction that keeps edges and photo borders. `view.html`, `view.js`, `render.mjs`: preview pictures without Unity (letters look mirrored there).
- `surfaces.py`: packs the photo surfaces and the sky. Source: Poly Haven (CC0).
- No AI-made pictures are used in the game.

Rebuild (from `Tools/CraftedArt/real/`; downloads live in `source/`, which git ignores):
```
python surfaces.py source              (add "get" to download the photos first)
node parts.mjs source/parts.json
python person.py source source/parts.json
node car.mjs hi
node car.mjs lo
python car_pic.py
```
`source/` holds `ph/` (Poly Haven), `dl/mh/` (MakeHuman base mesh, rig, targets) and `mhx/` (skins and eyebrows unpacked from `makehuman_system_assets.zip`).

## 7. Checking it
`CartoonRacer.exe -autoshot <folder> -autoshotLevels 27 -autoshotTier 2 -autoshotViews` takes the normal pictures, eight close views and writes a `[AutoShot] PERF` line. Add `-realOff` for the 1.3 look. Tigris Riverside is level index 27.
