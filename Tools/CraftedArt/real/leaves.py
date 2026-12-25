"""Leaf and grass sheet for the real look: 16 cards (4 x 4, 512 px each, first card top left) composed from photographed leaves. Source: Poly Haven (CC0) pictures in <source>/ph2.
usage: python leaves.py <source folder>     writes CRReal/RealLeaves.png (sRGB + alpha). Every card grows upwards from its bottom centre."""
import cv2, numpy as np, os, sys
P = sys.argv[1] + '/ph2/'; HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '../../../Assets/Resources/CRReal/RealLeaves.png'); Z = 1024; rng = np.random.default_rng(5)
def rd(n, d='diff', dif=None):
    c = cv2.imread(P + (dif or f'{n}_diff_1k.jpg')).astype(np.float32) / 255; a = cv2.imread(P + f'{n}_alpha_1k.png', 0); a = cv2.resize(a, (c.shape[1], c.shape[0])).astype(np.float32) / 255; return np.dstack([c, a])
def cut(im, x0, y0, x1, y1, turn=0):                                 # picture part in 0..1, then turned so that it grows upwards; keeps the largest piece
    h, w = im.shape[:2]; q = im[int(y0 * h):int(y1 * h), int(x0 * w):int(x1 * w)].copy(); m = (q[..., 3] > .35).astype(np.uint8); n, lab, st, _ = cv2.connectedComponentsWithStats(cv2.dilate(m, np.ones((5, 5), np.uint8)))
    if n > 1: k = 1 + np.argmax(st[1:, 4]); q[..., 3] *= lab == k
    q = np.rot90(q, turn).copy(); ys, xs = np.where(q[..., 3] > .35); return q[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
def put(C, im, x, y, size, ang=0, tint=(1, 1, 1), flip=False, dark=1.0):   # base of the piece at x, y (0..1, y down); size = length in card units; ang in degrees, 0 = up
    im = im[:, ::-1] if flip else im; h, w = im.shape[:2]; s = size * Z / h; a = np.deg2rad(ang); c, n = np.cos(a) * s, np.sin(a) * s; bx, by = w / 2, h
    M = np.float32([[c, -n, x * Z - c * bx + n * by], [n, c, y * Z - n * bx - c * by]]); q = M @ np.float32([[0, w, w, 0], [0, 0, h, h], [1, 1, 1, 1]])          # only the area under this piece is touched
    x0, y0 = np.maximum(np.floor(q.min(1)).astype(int) - 2, 0); x1, y1 = np.minimum(np.ceil(q.max(1)).astype(int) + 2, Z)
    if x1 <= x0 or y1 <= y0: return
    pre = im.copy(); pre[..., :3] *= pre[..., 3:]
    if s < .7: k = max(1, int(round(1 / s))); pre = cv2.blur(pre, (k, k))
    M[:, 2] -= (x0, y0); o = cv2.warpAffine(pre, M, (int(x1 - x0), int(y1 - y0)), flags=cv2.INTER_LINEAR); al = o[..., 3:]; R = C[y0:y1, x0:x1]
    R[..., :3] = R[..., :3] * (1 - al) + o[..., :3] * np.array(tint[::-1], np.float32) * dark; R[..., 3:] = R[..., 3:] * (1 - al) + al
def stem(C, pts, w0, w1, col):
    n = len(pts); 
    for i in range(n - 1):
        t = i / max(1, n - 2); p, q = [np.array([v * Z for v in pts[j]]) for j in (i, i + 1)]; w = max(1, int(w0 + (w1 - w0) * t)); x0, y0 = np.clip(np.minimum(p, q).astype(int) - w - 2, 0, Z); x1, y1 = np.clip(np.maximum(p, q).astype(int) + w + 3, 0, Z)
        if x1 <= x0 or y1 <= y0: continue
        m = np.zeros((y1 - y0, x1 - x0), np.uint8); cv2.line(m, *[tuple(int(v) for v in (r - (x0, y0)) * 16) for r in (p, q)], 255, w, cv2.LINE_AA, 4); a = m[..., None] / 255.; R = C[y0:y1, x0:x1]
        R[..., :3] = R[..., :3] * (1 - a) + np.array(col[::-1]) * (.8 + .4 * rng.random()) * a; R[..., 3:] = np.maximum(R[..., 3:], a)
U = rng.uniform; new = lambda: np.zeros((Z, Z, 4), np.float32)
fir, pine, isl, small, jac, g1, g1d, g2, g2d, fern, sor, weed = rd('fir_tree_01_twig'), rd('pine_tree_01_twig'), rd('island_tree_02_leaves'), rd('tree_small_02_leaves'), rd('jacaranda_tree_leaves'), rd('grass_medium_01'), rd('grass_medium_01', dif='grass_medium_01_dry_diff_1k.jpg'), rd('grass_medium_02'), rd('grass_medium_02', dif='grass_medium_02_dry_diff_1k.jpg'), rd('fern_02'), rd('shrub_sorrel_01'), rd('weed_plant_02')
F = [cut(fir, *b) for b in ((.19, .03, .44, .32), (.65, .03, .95, .38), (.30, .39, .66, .79), (.62, .44, .96, .84))]; PN = [cut(pine, .02, .03, .23, .45), cut(pine, .66, .33, .95, .52, 1)]
IL = [cut(isl, *b) for b in ((.0, .02, .15, .42), (.16, .02, .35, .40), (.35, .02, .50, .37), (.50, .04, .66, .37), (.68, .02, .83, .42), (.0, .62, .19, .97), (.20, .57, .37, .99), (.41, .59, .57, .99))]
SM = [cut(small, *b, 1) for b in ((.03, .19, .19, .29), (.03, .32, .20, .42), (.24, .27, .36, .36), (.25, .40, .40, .50), (.04, .58, .20, .69), (.25, .68, .42, .77))]
JC = [cut(jac, .15, .02, 1.0, .48, 1), cut(jac, .26, .58, 1.0, 1.0, 3), cut(jac, .0, .32, .43, .70, 1)]
T1 = [(.20, .74, .50, .89), (.58, .75, .78, .86), (.02, .86, .18, .99), (.23, .88, .50, .995), (.60, .87, .80, .995)]; TG = [cut(g1, *b) for b in T1]; TD = [cut(g1d, *b) for b in T1]; HEAD = [cut(g1d, .82, .0, .90, .17), cut(g1d, .90, .02, .97, .17), cut(g1d, .49, .28, .56, .60)]
BL = [(.02, .02, .16, .97), (.13, .15, .31, .97), (.35, .22, .42, .73), (.63, .16, .82, .90), (.80, .25, .86, .62), (.84, .0, .98, .99)]; BG = [cut(g2, *b) for b in BL]; BD = [cut(g2d, *b) for b in BL]
FN = [cut(fern, *b) for b in ((.08, .10, .25, .95), (.30, .02, .46, .77), (.53, .02, .67, .50), (.50, .50, .64, .98), (.70, .10, .86, .90))]
SR = [cut(sor, .0, .0, .40, .38), cut(sor, .44, .0, .87, .40), cut(sor, .0, .42, .44, .80)]; PET = [cut(sor, .48, .52, .60, .66, 3), cut(sor, .56, .42, .66, .57)]
WD = [cut(weed, .0, .10, .24, .58, 2), cut(weed, .23, .0, .70, .28, 3), cut(weed, .14, .50, .70, .78, 3), cut(weed, .32, .77, .95, 1.0, 3), cut(weed, .74, .15, .99, .52, 0)]
pk = lambda a: a[rng.integers(len(a))]; BR = (.34, .25, .17); cards = []
# 0 fir bough, 1 fir tip, 2 pine tufts
C = new(); stem(C, [(.5, 1), (.5, .5), (.5, .12)], 16, 6, BR)
for y in np.linspace(.97, .20, 13):
    for s in (-1, 1): put(C, pk(F), .5, y + U(-.01, .01), (.30 + .26 * y) * U(.85, 1.1), s * U(52, 74), (1, 1.05, .95), dark=U(.75, 1.15))
for k in range(5): put(C, pk(F), .5, .55 - .1 * k, .32, U(-22, 22), dark=U(.95, 1.2))
cards.append(C); C = new()
for y, z in ((.98, .62), (.80, .55), (.62, .50), (.45, .44)):
    for a in (-48, 48, -20, 20, 0): put(C, pk(F), .5, y, z * U(.85, 1.05), a + U(-8, 8), dark=U(.8, 1.2))
cards.append(C); C = new(); stem(C, [(.5, 1), (.48, .7), (.52, .4)], 18, 8, BR)
for k in range(17): a = U(-75, 75); r = U(.0, .55); put(C, pk(PN), .5 + .4 * r * np.sin(np.deg2rad(a)), .98 - r * 1.05, U(.34, .46), a * .8, dark=U(.8, 1.25))
cards.append(C)
def spray(leaves, n, size, tints, wood=BR, spread=62, reach=.42):        # a full round clump of leaves on twigs, clear of the card edges
    C = new(); ph = rng.random(3) * 6.3
    for k in range(11): a = np.deg2rad(U(-spread, spread)); L_ = U(.4, .8); stem(C, [(.5 + np.sin(a) * L_ * t, .97 - np.cos(a) * L_ * t) for t in np.linspace(0, 1, 7)], 9, 3, wood)
    for i in range(n):
        f = i / n; a = U(0, 2 * np.pi); e = reach * (1 + .10 * np.sin(3 * a + ph[0]) + .07 * np.sin(5 * a + ph[1])) - size * .55; r = e * (np.sqrt(rng.random()) if f < .75 else U(.5, 1)); x, y = .5 + r * np.sin(a), .52 - r * np.cos(a)
        put(C, pk(leaves), x, y + size * .3, size * U(.75, 1.15), np.rad2deg(np.arctan2(x - .5, .95 - y)) * 1.1 + U(-60, 60), pk(tints), rng.random() < .5, (.50 + .55 * f) * (1.12 - .35 * y) + U(-.07, .07))
    return C
gr = [(1, 1.04, .9), (.92, 1, .88), (1.06, 1.05, .85)]
cards.append(spray(IL, 210, .17, gr)); cards.append(spray(SM, 380, .115, [(1, 1.02, .92), (.9, 1, .86), (1.1, 1.08, .8)])); cards.append(spray(JC, 34, .42, gr, spread=70, reach=.47))
# 6 dense far clump, 7 grass, 8 long grass, 9 dry grass
cards.append(spray(SM + IL[:4], 700, .085, [(1, 1, .9), (.88, .98, .85), (1.08, 1.05, .82)], spread=80, reach=.46))
def tuft(parts, n, lo, hi, sp, w, tints=((1, 1, 1),)):
    C = new()
    for i in range(n): x = .5 + U(-w, w); put(C, pk(parts), x, 1.03, U(lo, hi), (x - .5) / w * sp + U(-9, 9), pk(tints), rng.random() < .5, .60 + .5 * i / n)
    return C
C = tuft(TG, 16, .22, .40, 14, .34, gr); D = tuft(BG, 26, .30, .62, 30, .30, gr); a = C[..., 3:]; cards.append(np.dstack([C[..., :3] + D[..., :3] * (1 - a), a + D[..., 3:] * (1 - a)]))
cards.append(tuft(BG, 46, .55, .97, 24, .30, gr)); tuft(BD + TD, 40, .35, .80, 26, .32, [(1.05, 1, .85), (.95, .88, .72), (1.1, 1.02, .8)])      # the old dry card only keeps the random row for the later cards
def dry():                                                              # one loose tuft: thin bleached blades that fan out from a single root and stay clear of the card edges (a card filled from side to side looks like a box)
    thin = [cv2.resize(p, (max(8, int(min(p.shape[1] * .5, p.shape[0] * .05))), p.shape[0]), interpolation=cv2.INTER_AREA) for p in BD]; C = new(); N = 118
    for i in range(N):
        f = i / N; a = U(-1, 1) * (74 - 30 * f); r = abs(np.sin(np.deg2rad(a))); L_ = min(U(.58, .97), .40 / max(r, .05)) * U(.72, 1.0); x = .5 + a / 74 * .09 + U(-.02, .02); d = .58 + .52 * f
        if i % 3: put(C, pk(thin), x, 1.02, L_, a, pk([(1.10, 1.03, .84), (1.0, .92, .72), (1.16, 1.10, .92)]), rng.random() < .5, d)
        else:                                                           # wiry stalk that bends over
            t = np.linspace(0, 1, 14); b = np.deg2rad(a); dr = np.sign(a) * U(.02, .10); m = np.zeros((Z, Z), np.uint8); q = [(int(np.clip(x + np.sin(b) * L_ * u + dr * u * u, .04, .96) * Z), int((1.01 - np.cos(b) * L_ * u + abs(dr) * .7 * u * u) * Z)) for u in t]
            for k in range(13): cv2.line(m, q[k], q[k + 1], 255, 7 if k < 6 else 5, cv2.LINE_AA)
            al = m[..., None] / 255.; C[..., :3] = C[..., :3] * (1 - al) + np.array(pk([(.84, .72, .48), (.76, .63, .41), (.90, .80, .57)]))[::-1] * d * al; C[..., 3:] = np.maximum(C[..., 3:], al)
    return C
state = rng.bit_generator.state; rng = np.random.default_rng(21); U = rng.uniform; C = dry(); rng = np.random.default_rng(5); rng.bit_generator.state = state; U = rng.uniform; cards.append(C)
# 10 fern, 11 broad weed, 12 flowers in clover, 13 reeds, 14 ripe grain, 15 bare twigs
C = new()
for i, a in enumerate(np.concatenate([np.linspace(-78, 78, 11), np.linspace(-46, 46, 7)])): put(C, pk(FN), .5, .99, U(.60, .86) * (1 - .15 * abs(a) / 78), a + U(-5, 5), pk(gr), dark=.62 + .5 * i / 18)
cards.append(C); C = new()
for i, a in enumerate(np.concatenate([np.linspace(-84, 84, 11), np.linspace(-50, 50, 8), [-15, 12]])): put(C, pk(WD[1:]), .5 + a / 700, .99, U(.42, .66), a, pk(gr), dark=.62 + .5 * i / 21)                          # (the old weed card only keeps the random row)
def weedy():                                                            # a low rosette: leaves fan out of one root and stay clear of the card's sides
    C = new(); A = np.concatenate([np.linspace(-84, 84, 11), np.linspace(-62, 62, 9), np.linspace(-36, 36, 6)]); slim = [cv2.resize(p, (int(p.shape[1] * .55), p.shape[0]), interpolation=cv2.INTER_AREA) for p in WD[1:]]
    for i, a in enumerate(A): r = abs(np.sin(np.deg2rad(a))); put(C, pk(slim), .5 + a / 84 * .03, 1.0, min(U(.46, .78), .42 / max(r, .05)) * U(.85, 1), a + U(-6, 6), pk([(1.42, 1.30, 1.10), (1.55, 1.36, 1.05), (1.30, 1.26, 1.12)]), rng.random() < .5, .62 + .5 * i / len(A))
    return C
state = rng.bit_generator.state; rng = np.random.default_rng(33); U = rng.uniform; C = weedy(); rng = np.random.default_rng(5); rng.bit_generator.state = state; U = rng.uniform
cards.append(C); C = tuft(TG, 10, .16, .26, 14, .36, gr)
for i in range(26): x, y = U(.14, .86), U(.62, .95); stem(C, [(x * .8 + .1, 1), (x, y)], 4, 3, (.36, .47, .16)); put(C, pk(SR), x, y + .06, U(.11, .17), U(-40, 40), pk(gr), dark=U(.75, 1.1))
for i in range(17):
    x, y = U(.14, .86), U(.34, .78); stem(C, [(.5 + (x - .5) * .8, 1), (x, y)], 4, 2, (.40, .50, .20))
    for k in range(6): put(C, pk(PET), x, y, U(.055, .075), k * 60 + U(-12, 12), dark=1.1)
cards.append(C); C = tuft(BG, 34, .60, .98, 12, .30, [(.95, 1, .75), (1.1, 1.05, .8)])
for i in range(6): x = .5 + U(-.27, .27); y = U(.05, .25); stem(C, [(.5 + (x - .5) * .8, 1), (x, y + .02)], 7, 5, (.50, .50, .28)); stem(C, [(x, y + .17), (x, y + .02)], 26, 26, (.30, .19, .11))
cards.append(C)
def grain():                                                            # ripe wheat: thin straw, nodding ears of husks (leaf photos in grey, tinted) with bristles
    thin = [cv2.resize(p, (max(6, p.shape[1] // 3), p.shape[0]), interpolation=cv2.INTER_AREA) for p in BD]; husk = []
    for p in IL[3:5]: q = p.copy(); g = q[..., :3].mean(2, keepdims=True); q[..., :3] = .55 + .45 * g / g[q[..., 3] > .5].mean(); husk.append(q)
    C = tuft(thin, 44, .40, .74, 13, .42, [(1.12, 1.02, .80), (.98, .88, .66)])
    for i in range(30):
        x = .5 + U(-.41, .41); y = U(.13, .36); a = U(-16, 16); r = np.deg2rad(a); dx, dy = np.sin(r), -np.cos(r); d = .72 + .42 * i / 30; straw = np.array([(.90, .74, .44), (.84, .67, .37), (.93, .79, .52)][i % 3]) * d
        fx, fy = x - dx * .085, y - dy * .085; stem(C, [(.5 + (x - .5) * .94, 1), (fx - dx * .16, fy + .20), (fx, fy)], 4, 3, straw * .92)
        for k in range(9):
            u = k / 8; px, py = fx + dx * .145 * u, fy + dy * .145 * u
            for s in (-1, 1):
                b = np.deg2rad(a + s * (15 - 8 * u) + U(-4, 4)); L_ = U(.075, .115); stem(C, [(px + np.sin(b) * .02, py - np.cos(b) * .02), (px + np.sin(b) * L_, py - np.cos(b) * L_)], 2, 1, straw * 1.10)
                put(C, pk(husk), px, py, .043 * (1 - .25 * u), a + s * (25 - 8 * u), straw * U(.92, 1.12))
    return C
state = rng.bit_generator.state; rng = np.random.default_rng(14); U = rng.uniform; C = grain(); rng = np.random.default_rng(5); rng.bit_generator.state = state; rng.bit_generator.advance(930); U = rng.uniform   # own random row: the other cards stay as they are
cards.append(C); C = new()
def bare(x, y, a, l, w, d):
    r = np.deg2rad(a); x2, y2 = x + np.sin(r) * l, y - np.cos(r) * l; xm, ym = (x + x2) / 2 + U(-.02, .02), (y + y2) / 2 + U(-.02, .02); stem(C, [(x, y), (xm, ym), (x2, y2)], w, w * .7, (.40, .33, .27))
    if d: [bare(x2, y2, a + s * U(16, 42), l * U(.62, .82), w * .66, d - 1) for s in ((-1, 1) if d < 4 else (-1, 1, .1))]
bare(.5, 1.0, 0, .27, 20, 6); cards.append(C)
O = np.zeros((2048, 2048, 4), np.float32)
for i, C in enumerate(cards):
    C[:6] = 0; C[:, :8] = 0; C[:, -8:] = 0; a = C[..., 3:]; c = C[..., :3] / np.maximum(a, 1e-3); m = (a[..., 0] > .5).astype(np.float32); acc, wt = c * m[..., None], m      # bleed leaf colour outwards so no dark edges
    for k in (3, 9, 27, 81, 243): b, w = cv2.blur(acc, (k, k)), cv2.blur(wt, (k, k)); f = (wt < .5) & (w > 1e-4); acc = np.where(f[..., None], b / np.maximum(w, 1e-4)[..., None], acc); wt = np.where(f, 1, wt).astype(np.float32)
    q = cv2.resize(np.dstack([acc, a]), (512, 512), interpolation=cv2.INTER_AREA); y, x = i // 4 * 512, i % 4 * 512; O[y:y + 512, x:x + 512] = q; print(i, 'cover %.2f' % (q[..., 3] > .45).mean(), end=' | ')
cv2.imwrite(OUT, (np.clip(O, 0, 1) * 255 + .5).astype(np.uint8), [cv2.IMWRITE_PNG_COMPRESSION, 9]); b = np.array([215, 190, 160]) / 255.; pv = O[..., :3] * O[..., 3:] + b * (1 - O[..., 3:]); cv2.imwrite(sys.argv[2] if len(sys.argv) > 2 else os.path.join(sys.argv[1], 'leaves_preview.jpg'), (np.clip(pv, 0, 1) * 255).astype(np.uint8), [1, 88]); print(round(os.path.getsize(OUT) / 1e6, 1), 'MB')
