"""Photo surface library for the real look: one colour and one detail picture per surface. See docs/REAL.md.
usage: python layers.py <source folder with ph and ph2> [name ...]     no names = all
Colour: photo divided by its own average (linear), average = 0.36 linear. Detail: R,G = normal, B = smoothness.
Photos: Poly Haven (CC0). Sweets, ice: made here from formulas. Writes Assets/Resources/CRReal/Surf and layers.json."""
import cv2, numpy as np, json, os, sys
from scipy.spatial import cKDTree
from concurrent.futures import ProcessPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '../../../Assets/Resources/CRReal/Surf/'); N = 1024
# id, name, source, tile in metres, how much large blotches are evened out
L = [(1,'YellowBrick','yellow_brick',2.0,.65),(2,'PaleBrick','white_sandstone_bricks_03',2.0,.65),(3,'RedBrick','brown_brick_02',1.2,.65),(4,'WornPlaster','damaged_plaster',2.6,.65),
 (5,'Plaster','painted_plaster_wall',3.0,.65),(6,'Paving','rock_tile_floor',2.4,.65),(7,'StoneBlock','seaworn_sandstone_brick',2.2,.65),(8,'Planks','weathered_brown_planks',1.8,.65),
 (9,'SandyGround','sandy_gravel_02',3.0,.65),(10,'PalmBark','palm_tree_bark',.9,.65),(11,'Linen','rough_linen',.5,.65),(12,'Leather','brown_leather',.4,.65),(13,'RustMetal','rusty_metal_02',1.0,.65),
 (14,'Grass','leafy_grass',2.4,.8),(15,'DryGrass','withered_grass',2.4,.8),(16,'ForestFloor','forrest_ground_01',2.4,.7),(17,'Leaves','forest_leaves_02',2.0,.7),(18,'Mud','brown_mud_03',1.8,.6),
 (19,'DirtRoad','dirt_floor',2.4,.7),(20,'StonyDirt','rocky_trail',2.4,.7),(21,'Rubble','rocks_ground_06',3.0,.5),(22,'BeachSand','coast_sand_01',5.0,.8),(23,'DuneSand','sand_01',3.0,.85),
 (24,'CrackedEarth','mud_cracked_dry_03',2.0,.6),(25,'RedRock','rock_06',2.6,.5),(26,'Sandstone','sandstone_cracks',3.0,.6),(27,'Cliff','rock_face_03',4.0,.6),(28,'MossCliff','aerial_rocks_02',14.0,.4),
 (29,'MossyRock','mossy_rock',3.0,.6),(30,'BurntGround','burned_ground_01',1.8,.6),(31,'Snow','snow_02',3.0,.8),(32,'PatchySnow','snow_03',2.6,.7),(33,'PineBark','pine_bark',1.2,.5),(34,'Bark','bark_brown_02',1.1,.7),
 (35,'Thatch','reed_roof_04',2.0,.6),(36,'Asphalt','asphalt_02',4.0,.6),(37,'OldAsphalt','asphalt_04',4.0,.6),(38,'SmoothAsphalt','clean_asphalt',2.4,.6),(39,'ConcreteFloor','concrete_floor_worn_001',3.0,.5),
 (40,'StainedWall','concrete_wall_003',3.0,.45),(41,'TreadPlate','metal_plate',.8,.8),(42,'PaintedSteel','blue_metal_plate',2.5,.5),(43,'Corrugated','factory_wall',2.4,.5),(44,'Shutter','painted_metal_shutter',2.0,.6),
 (45,'RubberTile','rubber_tiles',2.0,.6),(46,'RoofTile','roof_09',2.6,.5),(47,'Soil','brown_mud_dry',1.8,.6),(48,'Rock','rock_08',2.4,.5),
 (49,'Ice','*',3.0,0),(50,'Chocolate','*',3.0,0),(51,'Sponge','*',2.0,0),(52,'Biscuit','*',2.0,0),(53,'Sugar','*',1.4,0),(54,'Icing','*',3.0,0),(55,'Wafer','*',1.6,0),(56,'HardCandy','*',2.0,0),(57,'Meringue','*',2.4,0)]
lin = lambda x: np.where(x <= .04045, x / 12.92, ((x + .055) / 1.055) ** 2.4)
srgb = lambda x: np.where(x <= .0031308, x * 12.92, 1.055 * np.power(np.maximum(x, 1e-9), 1 / 2.4) - .055)
J = [cv2.IMWRITE_JPEG_QUALITY, 92, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]

# ---------- formula surfaces (all of them tile) ----------
FX = np.fft.fftfreq(N)[:, None] * N; FY = np.fft.fftfreq(N)[None] * N; FR = np.hypot(FX, FY)
def noise(seed, lo, hi, pw=1.0, ax=1.0):                       # band of tiling noise, 0 average, about -1..1
    r = np.random.default_rng(seed); f = np.fft.fft2(r.standard_normal((N, N))); R = np.hypot(FX * ax, FY)
    a = np.real(np.fft.ifft2(f * np.where((R >= lo) & (R <= hi), np.maximum(R, 1) ** -pw, 0))); return (a / a.std() / 2.4).astype(np.float32)
GX, GY = np.meshgrid(np.arange(N) / N, np.arange(N) / N)
def cells(seed, n, k=2, warp=0):                               # distances to the nearest points, wrapped
    r = np.random.default_rng(seed); g = int(np.sqrt(n)); p = (np.stack(np.meshgrid(np.arange(g), np.arange(g)), -1).reshape(-1, 2) + r.random((g * g, 2))) / g % 1
    q = np.stack([GX + warp * noise(seed + 5, 2, 9).astype(np.float64), GY + warp * noise(seed + 6, 2, 9)], -1).reshape(-1, 2) % 1
    d, i = cKDTree(p % 1, boxsize=1).query(np.where(q >= 1, 0, q), k=list(range(1, k + 1))); return [d[:, j].reshape(N, N).astype(np.float32) * g for j in range(k)] + [i[:, 0].reshape(N, N)]
sm = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def made(name):                                                # colour (sRGB 0..1), height (metres-ish), smoothness
    c3 = lambda *c: np.array(c, np.float32)
    def tint(a, b, t): return a + (b - a) * t[..., None]
    if name == 'Ice':
        d = cells(1, 20, 2, .03); e = 1 - sm(0, .07, d[1] - d[0]); d2 = cells(2, 150, 2, .02); e2 = (1 - sm(0, .05, d2[1] - d2[0])) * sm(-.1, .5, noise(3, 1, 5)); w = sm(-.2, 1, noise(4, 2, 40, 1.4)); w = np.maximum(w * .55, np.maximum(cv2.GaussianBlur(e, (0, 0), 3) * .8, e2 * .6))
        return tint(c3(.55, .72, .82), c3(.93, .97, 1.0), w), -.6 * e - .25 * e2 + .15 * noise(5, 4, 60, 1.2), .86 - .42 * w
    if name == 'Chocolate':
        a = noise(11, 1, 6, 1.0, 2.5); s = np.sin((GY * 7 + a * .35) * 2 * np.pi); f = noise(12, 60, 300, .4); crumb = sm(.75, 1.0, noise(13, 40, 120, .3)) * sm(0, .8, noise(14, 2, 8))
        return tint(c3(.30, .165, .095), c3(.40, .235, .145), np.clip(.45 + .22 * s + .25 * a + .10 * f + .4 * crumb, 0, 1)), .30 * s + .25 * a + .05 * f + .45 * crumb, .60 - .10 * f - .30 * crumb
    if name == 'Sponge':
        d = cells(21, 1500, 1); d2 = cells(22, 9000, 1); r = .24 + .20 * noise(23, 3, 30); p = 1 - sm(r * .6, r + .12, d[0]); q = 1 - sm(.18, .42, d2[0]); f = noise(24, 80, 400, .3); b = noise(25, 1, 8)
        return tint(c3(.93, .76, .44), c3(.66, .43, .18), np.clip(.75 * p + .28 * q + .10 * f + .14 * b, 0, 1)), -1.1 * p - .35 * q + .12 * f, .16 + .04 * f
    if name == 'Biscuit':
        g = 7; u, v = (GX * g) % 1 - .5, (GY * g) % 1 - .5; h = 1 - sm(.045, .085, np.hypot(u, v)); rim = np.exp(-((np.hypot(u, v) - .10) / .03) ** 2); f = noise(31, 90, 420, .3); m = noise(32, 8, 60, .8); b = noise(33, 1, 5, 1.2); ck = 1 - sm(0, .03, np.abs(noise(34, 3, 30, 1.2)) + .035 * (1 - sm(.2, .9, noise(35, 2, 7))))
        return tint(c3(.86, .65, .36), c3(.52, .30, .12), np.clip(.28 + .16 * m + .14 * f + .22 * b + .8 * h + .35 * rim + .35 * ck, 0, 1)), .22 * f + .25 * m - 1.4 * h - .5 * ck, .20 + .05 * m
    if name == 'Sugar':
        d = cells(41, 22000, 2); d2 = cells(42, 6000, 2); g = (d[2] * 2654435761 % 997 / 997.).astype(np.float32); e = sm(0, .35, d[1] - d[0]); b = noise(43, 2, 24, 1.1)
        return tint(c3(.86, .84, .82), c3(1, .995, .985), np.clip(.35 + .4 * e + .3 * (g - .5) + .12 * b, 0, 1)), .55 * e + .5 * g + .25 * b, .18 + .62 * sm(.72, .95, g) * e
    if name == 'Icing':
        a = noise(51, 1, 7, 1.2); b = noise(52, 5, 26, 1.0); p = 1 - sm(.10, .22, cells(53, 260, 1)[0]); p = p * sm(.3, .9, noise(54, 2, 10))
        return tint(c3(.93, .92, .91), c3(1, 1, 1), np.clip(.55 + .3 * a + .15 * b - .5 * p, 0, 1)), .7 * a + .25 * b - .35 * p, .66 + .06 * b
    if name == 'Wafer':
        g = 6; u, v = (GX * g) % 1, (GY * g) % 1; e = np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v)); rib = 1 - sm(.05, .13, e); f = noise(61, 80, 400, .3); b = noise(62, 1, 9, 1.0)
        return tint(c3(.84, .60, .30), c3(.95, .76, .48), np.clip(.20 + .55 * rib + .14 * f + .22 * b, 0, 1)), 1.7 * rib + .12 * f, .26 + .05 * f
    if name == 'HardCandy':
        a = noise(71, 1, 6, 1.1); s = np.sin((GX * 4 + GY * 4 + a * .22) * 2 * np.pi); b = 1 - sm(.05, .12, cells(72, 420, 1)[0]); b *= sm(.0, .7, noise(73, 2, 12))
        return tint(c3(.72, .72, .74), c3(1, 1, 1), np.clip(.5 + .28 * s + .25 * a + .5 * b, 0, 1)), .12 * a + .1 * s, .90 - .1 * b
    if name == 'Meringue':
        a = noise(81, 2, 8, 1.2); s = np.abs(np.sin((GY * 5 + a * .5) * np.pi)) ** .7; ck = 1 - sm(0, .035, np.abs(noise(82, 4, 34, 1.2)) + .05 * (1 - sm(0, .8, noise(83, 2, 8)))); f = noise(84, 90, 400, .3)
        return tint(c3(.88, .80, .68), c3(1, .985, .95), np.clip(.35 + .55 * s + .08 * f - .4 * ck, 0, 1)), 1.6 * s + .08 * f - .5 * ck, .24 + .06 * s
def normal(h, k):                                              # height -> tangent normal, +Y up
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * k; n = np.dstack([-gx, gy, np.ones_like(gx)]); return n / np.linalg.norm(n, axis=2, keepdims=True) * .5 + .5

def one(a):
    cv2.setNumThreads(1); src, (i, name, f, tile, even) = a; P = lambda *s: next((p for p in s if os.path.exists(p)), None); rd = lambda p: cv2.resize(cv2.imread(p), (N, N), interpolation=cv2.INTER_AREA).astype(np.float32)[..., ::-1] / 255
    if f == '*':
        col, h, s = made(name); nor = normal(h, 5.0); ao = np.ones((N, N, 1), np.float32); sm_ = np.clip(s, 0, 1) * np.ones((N, N), np.float32); even = .3
    else:
        c = P(f'{src}/ph/{f}_col.jpg', f'{src}/ph2/{f}_diff_1k.jpg', f'{src}/ph2/{f}_diffuse_1k.jpg'); col = rd(c); nor = rd(P(f'{src}/ph/{f}_nor.jpg', f'{src}/ph2/{f}_nor_gl_1k.jpg')); arm = rd(P(f'{src}/ph/{f}_arm.jpg', f'{src}/ph2/{f}_arm_1k.jpg'))
        if f == 'palm_tree_bark':
            z = lambda a: cv2.resize(np.hstack([a[:, N // 2:], a[:, N // 2:][:, ::-1]]), (N, N), interpolation=cv2.INTER_AREA)
            m = nor[:, N // 2:][:, ::-1].copy(); m[..., 0] = 1 - m[..., 0]; nor = np.hstack([nor[:, N // 2:], m]); col, arm = z(col), z(arm)
        ao = arm[..., :1]; sm_ = 1 - arm[..., 1]
    l = lin(col) * (.35 + .65 * np.clip(ao, 0, 1)); mean = l.reshape(-1, 3).mean(0); lum = l.mean(2)
    t = cv2.resize(lum, (128, 128), interpolation=cv2.INTER_AREA); big = cv2.resize(cv2.GaussianBlur(np.tile(t, (3, 3)), (0, 0), 128 / 7), (3 * N, 3 * N), interpolation=cv2.INTER_LINEAR)[N:2 * N, N:2 * N]; flat = l * (lum.mean() / np.maximum(big, 1e-4))[..., None] ** even; q = flat / flat.reshape(-1, 3).mean(0) * .36
    cv2.imwrite(OUT + f'{name}_C.jpg', (np.clip(srgb(np.clip(q, 0, 1)), 0, 1) * 255 + .5).astype(np.uint8)[..., ::-1], J)
    cv2.imwrite(OUT + f'{name}_D.jpg', (np.dstack([sm_, nor[..., 1], nor[..., 0]]) * 255 + .5).astype(np.uint8), J)
    return dict(id=i, name=name, tile=tile, mean=[round(float(v), 3) for v in srgb(mean)], smooth=round(float(sm_.mean()), 2), clip=round(float((q > 1).mean()), 3), made=f == '*')
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); want = sys.argv[2:]; T = [(sys.argv[1], x) for x in L if not want or x[1] in want]
    with ProcessPoolExecutor(8) as ex: R = list(ex.map(one, T))
    jp = os.path.join(HERE, 'layers.json'); old = {r['name']: r for r in json.load(open(jp))} if os.path.exists(jp) else {}; old.update({r['name']: r for r in R}); json.dump([old[x[1]] for x in L if x[1] in old], open(jp, 'w'), indent=0)
    print(len(R), 'layers', round(sum(os.path.getsize(OUT + f) for f in os.listdir(OUT) if f.endswith('.jpg')) / 1e6, 1), 'MB'); print('clipped', [(r['name'], r['clip']) for r in R if r['clip'] > .03])
