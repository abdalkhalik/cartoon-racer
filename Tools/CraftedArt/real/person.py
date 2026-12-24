"""Realistic drivers for Cartoon Racer: body shape, clothes, face, hair -> CRFT v2 model files and one picture (colour + detail) each.
usage: python person.py <folder with dl/mh and mhx> <parts.json> <layla|sami|nuri|adam|huda>      layla first (she sets the head size the helmets were made for); see docs/REAL.md section 5 and people.py
Everyone is built 1.665 m tall and scaled to the real height when the files are written, so one set of measures fits all."""
import sys, os, json, struct, subprocess
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from body import *
import cv2
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix, diags
WORK, PARTS = sys.argv[1], sys.argv[2]; HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '../../..')
S = 2048; WHO = sys.argv[3]; from people import PEOPLE; ME = PEOPLE[WHO]; MIX = ME['mix']; KIND, STYLE, BULK, BARE, BEARD = ME['outfit'], ME['style'], ME.get('bulk', 0), ME.get('bare'), ME.get('beard', 0); SC = ME['height'] / 1.665
MIX = {k: v for k, v in MIX.items() if os.path.exists(os.path.join(WORK, 'dl/mh/targets', k + '.target')) or print('missing', k)}
nrm = lambda a: a / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-9)
sm = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
hexc = lambda h: np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)]) / 255.0

# ---------- body, pose ----------
b = Body(os.path.join(WORK, 'dl/mh'), MIX, 1.665)
b.V[:, 0] *= -1; b.F = b.F[:, ::-1]; b.FT = b.FT[:, ::-1]            # the game looks along +Z with the right hand at +X
fd = nrm(np.array([.60, -.785, .14])); ad = nrm(np.array([.643, -.766, 0])); m0 = nrm(np.array([-.785, -.60, 0])); m0 = nrm(m0 - fd * (m0 @ fd)); z0 = np.cross(fd, m0); z0 = z0 if z0[2] > 0 else -z0
rot = {}
def side(q, sx):
    X = lambda v: v * [sx, 1, 1]; J = lambda n, e='head': b.J(n + '.' + q, e)
    ua = J('lowerarm01') - J('upperarm01'); R1 = rot_between(ua, X(ad)); rot['upperarm01.' + q] = R1
    fa = J('wrist') - J('lowerarm01'); R2 = rot_between(R1 @ fa, X(fd)); rot['lowerarm01.' + q] = R2; RF = R2 @ R1
    f = nrm(RF @ (J('finger3-1') - J('wrist'))); k = RF @ (J('finger2-1') - J('finger5-1')); k = nrm(k - f * (k @ f)); A = np.stack([f, k, np.cross(f, k)], 1); T = np.stack([X(fd), X(z0), np.cross(X(fd), X(z0))], 1); RW = T @ A.T; rot['wrist.' + q] = RW; RH = RW @ RF
    for i, (spread, bend) in enumerate([(.10, 1.0), (.03, 1.03), (-.05, 1.06), (-.12, 1.1)]):
        R = RH
        for s, a in enumerate((52, 128, 178)):
            n = f'finger{i + 2}-{s + 1}'; d = R @ nrm(J(n, 'tail') - J(n)); a = np.radians(a * (bend if s < 2 else 1)); Q = rot_between(d, X(nrm(np.cos(a) * fd + np.sin(a) * m0 + spread * (1 - s * .4) * z0))); rot[n + '.' + q] = Q; R = Q @ R
    R = RH
    for s, w in enumerate(((.62, .30, .72), (.80, .62, .10), (.35, .95, -.30))):
        n = f'finger1-{s + 1}'; d = R @ nrm(J(n, 'tail') - J(n)); Q = rot_between(d, X(nrm(w[0] * fd + w[1] * m0 + w[2] * z0))); rot[n + '.' + q] = Q; R = Q @ R
    th = J('lowerleg01') - J('upperleg01'); R3 = rot_between(th, X(np.array([.045, -.43, .012]))); rot['upperleg01.' + q] = R3; sh = J('foot') - J('lowerleg01'); R4 = rot_between(R3 @ sh, X(np.array([.018, -.42, -.030]))); rot['lowerleg01.' + q] = R4
    ft = R4 @ R3 @ (J('toe2-1') - J('foot')); g = np.array([ft[0], 0, ft[2]]); rot['foot.' + q] = rot_between(nrm(g), X(nrm(np.array([.07, 0, 1])))) @ rot_between(np.array([0, 1, 0.]), np.array([0, 1, 0.]))
side('R', 1); side('L', -1); b.pose(rot)
ground = b.V[np.unique(b.F[b.G == 'body']), 1].min(); b.V[:, 1] += .016 - ground; b.V[:, 2] -= .018
# ---------- game skeleton ----------
N = 'hips spine chest neck head clavL upArmL foreArmL handL clavR upArmR foreArmR handR thighL shinL footL toeL thighR shinR footR toeR scarf0 scarf1 scarf2'.split()
PAR = [-1, 0, 1, 2, 3, 2, 5, 6, 7, 2, 9, 10, 11, 0, 13, 14, 15, 0, 17, 18, 19, 2, 21, 22]
mid = lambda a, c, t: a + (c - a) * t; JP = {'hips': b.J('spine05') * [0, 1, 1], 'spine': b.J('spine04') * [0, 1, 1], 'chest': b.J('spine02') * [0, 1, 1], 'neck': b.J('neck01') * [0, 1, 1], 'head': mid(b.J('neck03'), b.J('head'), .55) * [0, 1, 1]}
for q, sx in (('L', -1), ('R', 1)):
    for n, m in (('clav', 'clavicle'), ('upArm', 'upperarm01'), ('foreArm', 'lowerarm01'), ('hand', 'wrist'), ('thigh', 'upperleg01'), ('shin', 'lowerleg01'), ('foot', 'foot'), ('toe', 'toe2-1')): JP[n + q] = b.J(m + '.' + q)
    JP['hand' + q] = JP['hand' + q] + m0 * [sx, 1, 1] * .016; JP['foot' + q] = np.array([JP['foot' + q][0], .088, JP['foot' + q][2] - .004])
c = JP['neck']; JP['scarf0'] = c + [0, -.02, -.085]; JP['scarf1'] = c + [0, -.03, -.215]; JP['scarf2'] = c + [0, -.04, -.35]
MAP = [('hips', 'root spine05 pelvis'), ('spine', 'spine04 spine03'), ('chest', 'spine02 spine01 breast'), ('neck', 'neck01 neck02')]
def node_of(n):
    q = n[-1] if n[-2:] in ('.L', '.R') else ''; s = n[:-2] if q else n
    for a, l in MAP:
        if s in l.split(): return N.index(a)
    for a, l in (('clav', 'clavicle shoulder01'), ('upArm', 'upperarm01 upperarm02'), ('foreArm', 'lowerarm01 lowerarm02'), ('thigh', 'upperleg01 upperleg02'), ('shin', 'lowerleg01 lowerleg02'), ('foot', 'foot')):
        if s in l.split(): return N.index(a + q)
    if s.startswith('toe') and q: return N.index('toe' + q)
    if s == 'wrist' or s.startswith('finger') or s.startswith('metacarpal'): return N.index('hand' + q)
    return N.index('head')
W22 = np.zeros((len(b.V), len(N)))
for i, n in enumerate(b.bones): W22[:, node_of(n)] += b.W[:, i]

# ---------- charts ----------
body = b.G == 'body'; F, FT = b.F[body], b.FT[body]; e = np.concatenate([FT[:, [0, 1]], FT[:, [1, 2]], FT[:, [2, 3]]]); from scipy.sparse.csgraph import connected_components
ch = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (len(b.T), len(b.T))), False)[1][FT[:, 0]]
def chart(u, v): # chart that holds this photo coordinate range best
    c = b.T[FT].mean(1); h = (abs(c[:, 0] - u) < .03) & (abs(c[:, 1] - v) < .03); return np.bincount(ch[h]).argmax()
HEAD, TORSO, HA, HB = chart(.82, .48), chart(.38, .7), chart(.46, .1), chart(.66, .1); cen = b.V[F].mean(1)
def tri(q): return np.concatenate([q[:, [0, 1, 2]], q[:, [0, 2, 3]]])
def vnormals(V, T):
    n = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); o = np.zeros_like(V)
    for i in range(3): np.add.at(o, T[:, i], n)
    return nrm(o)
Tall = tri(F); VN = vnormals(b.V, Tall)
def smooth(V, F4, it, lam=.5, mask=None):
    e = np.concatenate([F4[:, [0, 1]], F4[:, [1, 2]], F4[:, [2, 3]], F4[:, [3, 0]]]); n = len(V); A = coo_matrix((np.ones(len(e) * 2), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), (n, n)).tocsr(); A.data[:] = 1; d = np.asarray(A.sum(1)).ravel(); L = diags(1 / np.maximum(d, 1)) @ A; V = V.copy()
    for k in range(it):
        for l in (lam, -lam * 1.03): D = (L @ V - V) * (d > 0)[:, None]; V += D * l * (1 if mask is None else mask[:, None])
    return V
def relax(V, F4, it, mask): # plain smoothing where the mask says so (shrinks)
    e = np.concatenate([F4[:, [0, 1]], F4[:, [1, 2]], F4[:, [2, 3]], F4[:, [3, 0]]]); n = len(V); A = coo_matrix((np.ones(len(e) * 2), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), (n, n)).tocsr(); A.data[:] = 1; d = np.asarray(A.sum(1)).ravel(); L = diags(1 / np.maximum(d, 1)) @ A; V = V.copy()
    for k in range(it): V += (L @ V - V) * (.6 * mask * (d > 0))[:, None]
    return V
# ---------- suit surface ----------
Y = b.V[:, 1]; V0 = b.V; SF = F[ch == TORSO]; vt = np.unique(SF); armS = lambda P: np.where(P[:, 0] > 0, (P - JP['upArmR']) @ ad, (P * [-1, 1, 1] - JP['upArmR']) @ ad)
armW = W22[:, [N.index(a + q) for a in ('upArm', 'foreArm', 'hand') for q in 'LR']].sum(1); bust = np.exp(-(((np.abs(V0[:, 0]) - .075) / .055) ** 2 + ((Y - 1.225) / .06) ** 2)) * (V0[:, 2] > .02)
Vs = smooth(V0, F, 14, .55)
Vs = relax(Vs, F, 30, np.clip(bust * 1.6, 0, 1))
sleeve = sm(.02, .10, armS(V0)) * sm(.3, .7, armW); trunk = np.zeros(len(V0)); trunk[vt] = 1; trunk *= (1 - sm(.05, .6, armW)) * sm(.84, .93, Y) * sm(1.40, 1.33, Y)
tv = np.where(trunk > 0)[0]; zc = -.005; th = np.arctan2(Vs[tv, 0], Vs[tv, 2] - zc); r = np.hypot(Vs[tv, 0], Vs[tv, 2] - zc); th0 = np.arctan2(V0[tv, 0], V0[tv, 2] - zc); r0 = np.hypot(V0[tv, 0], V0[tv, 2] - zc)
def drape(ty, tt, y0, t0, r0, sy, st, p): w = np.exp(-((ty[:, None] - y0) / sy) ** 2 - (np.angle(np.exp(1j * (tt[:, None] - t0))) / st) ** 2); return ((w * r0[None] ** p).sum(1) / w.sum(1)) ** (1 / p)
rn = drape(Vs[tv, 1], th, V0[tv, 1], th0, r0, .062, .40, 8); rn = drape(Vs[tv, 1], th, Vs[tv, 1], th, rn, .035, .22, 1); f = 1 + (rn / r - 1) * trunk[tv]; Vs[tv, 0] *= f; Vs[tv, 2] = zc + (Vs[tv, 2] - zc) * f # padded cloth spans the hollows of the body
for k in range(16): Vs = smooth(Vs, F, 1, .6, np.clip(trunk * 1.2, 0, 1))
Ns = vnormals(Vs, Tall); leg = sm(.90, .70, Y) * (1 - sleeve) * (np.abs(V0[:, 0]) < .3)
hand_t = np.maximum((V0 - JP['foreArmR']) @ fd, (V0 * [-1, 1, 1] - JP['foreArmR']) @ fd) / np.linalg.norm(JP['handR'] - JP['foreArmR'])
off = .0115 + .0045 * sleeve + .0050 * leg; off = off + .014 * sm(.24, .12, Y) * (Y < .3) + .003 * np.exp(-((armS(V0) - .25) / .05) ** 2) * sleeve + .004 * np.exp(-((Y - .50) / .06) ** 2) * leg
glove = sm(.80, .84, hand_t) * sleeve; cuffw = sm(.62, .80, hand_t) * sleeve; off = off * (1 - cuffw * .55) + .0052 * glove; neckk = sm(1.372, 1.43, Y) * (np.abs(V0[:, 0]) < .11); off = off * (1 - neckk) + .0135 * neckk
top = 1.449 - .20 * V0[:, 2]; over = np.maximum(Y - top, 0) * (np.abs(V0[:, 0]) < .11); off = np.maximum(off - over * 1.3, .0015); off = off * (1 - .85 * sm(.955, 1.0, hand_t) * sleeve)
off = off + BULK * np.maximum(trunk, sleeve * (1 - glove)) * (1 - neckk)
blob = lambda c, r: np.clip(1 - (((np.abs(V0[:, 0]) - c[0]) / r[0]) ** 2 + ((V0[:, 1] - c[1]) / r[1]) ** 2 + ((V0[:, 2] - c[2]) / r[2]) ** 2), 0, 1) ** .5
KNEE = JP['shinR'] + [0, .02, .06]; CHEST = np.array([0, 1.215, .12])
if KIND == 'moto': off = off + .016 * sm(0, .35, np.clip(1 - np.maximum(np.abs(V0[:, 0]) / .115, np.abs(Y - 1.215) / .135), 0, 1)) * (V0[:, 2] > .03) * trunk + .016 * blob(JP['upArmR'] + [-.005, .045, 0], (.075, .05, .075)) + .012 * blob(KNEE, (.07, .085, .07)) + .008 * blob(JP['foreArmR'] + [0, 0, -.04], (.05, .05, .05))
if KIND == 'overall': off = off + .0035 * (np.abs(V0[:, 0]) < .115) * (Y < 1.30) * (Y > .98) * (V0[:, 2] > .02) * trunk
if KIND in ('pilot', 'captain'): off = off + (.006 * sm(1.03, .985, Y) * sm(.93, .965, Y)) * (1 - sleeve)
if BARE is not None: bare = sm(BARE, BARE + .05, hand_t) * sleeve; off = off * (1 - bare) + .0009 * bare + .0075 * np.exp(-((hand_t - BARE + .035) / .05) ** 2) * sleeve; Vs = Vs * (1 - bare[:, None]) + V0 * bare[:, None]
SV = Vs + Ns * off[:, None]; SV[:, 1] -= over * 1.02

# ---------- picture layout (pixels) ----------
CM = {'head': (HEAD, 1.0, 1316 - .641 * S, -(1 - .818) * S), 'suit': (TORSO, .86, 4 - .009 * S * .86, 4 - (1 - .974) * S * .86)}
pix = lambda uv, m: np.stack([uv[..., 0] * S * m[1] + m[2], (1 - uv[..., 1]) * S * m[1] + m[3]], -1)
glv = {}
for name, c, x in (('gR', HA, 1324), ('gL', HB, 1684)):
    uv = b.T[FT[ch == c]]; glv[name] = (c, .82, x - uv[..., 0].min() * S * .82, 1388 - (1 - uv[..., 1].max()) * S * .82)
CM.update(glv); neckF = (ch == TORSO) & (cen[:, 1] > 1.385) & (np.abs(cen[:, 0]) < .1); uv = b.T[FT[neckF]]; CM['neck'] = (TORSO, .8, 880 - uv[..., 0].min() * S * .8, 1490 - (1 - uv[..., 1].max()) * S * .8)
def raster(px, T, vals): # triangle interpolation into the picture, returns maps and mask
    out = np.zeros((S, S, vals.shape[-1]), np.float32); mk = np.zeros((S, S), bool)
    for t in range(len(T)):
        p = px[t]; x0, y0 = np.floor(p.min(0)).astype(int) - 1; x1, y1 = np.ceil(p.max(0)).astype(int) + 1; x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, S - 1), min(y1, S - 1); d = (p[1, 1] - p[2, 1]) * (p[0, 0] - p[2, 0]) + (p[2, 0] - p[1, 0]) * (p[0, 1] - p[2, 1])
        if abs(d) < 1e-9 or x1 < x0 or y1 < y0: continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + .5, np.arange(y0, y1 + 1) + .5); u = ((p[1, 1] - p[2, 1]) * (gx - p[2, 0]) + (p[2, 0] - p[1, 0]) * (gy - p[2, 1])) / d; v = ((p[2, 1] - p[0, 1]) * (gx - p[2, 0]) + (p[0, 0] - p[2, 0]) * (gy - p[2, 1])) / d; q = 1 - u - v; m = (u > -.001) & (v > -.001) & (q > -.001)
        yy, xx = np.where(m); out[yy + y0, xx + x0] = u[m][:, None] * vals[t, 0] + v[m][:, None] * vals[t, 1] + q[m][:, None] * vals[t, 2]; mk[yy + y0, xx + x0] = True
    return out, mk
def bake_pos(key, sel, V, Nn, X=None):
    m = CM[key]; q = F[sel]; t = FT[sel]; T = tri(q); U = tri(t); return raster(pix(b.T[U], m), T, np.concatenate([V[T], Nn[T]] + ([X[T]] if X is not None else []), -1))
rng = np.random.default_rng(7); LAT = rng.random((64, 64, 64)).astype(np.float32)
from concurrent.futures import ThreadPoolExecutor
POOL = ThreadPoolExecutor(3); cv2.setNumThreads(2)
def noise(P):
    if P.size > 300000 and P.ndim == 2: return np.concatenate(list(POOL.map(noise1, np.array_split(P.astype(np.float32), 16))))
    return noise1(P)
def noise1(P):
    i = np.floor(P).astype(int); f = (P - i).astype(np.float32); f = f * f * (3 - 2 * f); r = 0
    for a in (0, 1):
        for c in (0, 1):
            for d in (0, 1): r = r + LAT[(i[..., 0] + a) & 63, (i[..., 1] + c) & 63, (i[..., 2] + d) & 63] * np.abs(1 - a - f[..., 0]) * np.abs(1 - c - f[..., 1]) * np.abs(1 - d - f[..., 2])
    return r
fbm = lambda P, o=3: sum(noise(P * 2.03 ** k + 17.3 * k) * .5 ** k for k in range(o)) / sum(.5 ** k for k in range(o))
def to_normal(h, Pm, mk, k=1.0): # height in metres -> tangent normal (u right, v up)
    gx = lambda a: (np.roll(a, -1, 1) - np.roll(a, 1, 1)) / 2; gy = lambda a: (np.roll(a, 1, 0) - np.roll(a, -1, 0)) / 2
    ok = mk & np.roll(mk, 1, 0) & np.roll(mk, -1, 0) & np.roll(mk, 1, 1) & np.roll(mk, -1, 1); du = np.linalg.norm(gx(Pm), axis=-1) + 1e-6; dv = np.linalg.norm(gy(Pm), axis=-1) + 1e-6
    n = np.stack([-gx(h) / du * k, -gy(h) / dv * k, np.ones_like(h)], -1); n[~ok] = [0, 0, 1]; n[..., :2] = np.clip(n[..., :2], -1.6, 1.6); return nrm(n)
COL = np.zeros((S, S, 3), np.float32); NOR = np.zeros((S, S, 3), np.float32); NOR[..., 2] = 1; SMO = np.full((S, S), .3, np.float32); FILL = np.zeros((S, S), bool)
def put(mk, c, n, s): COL[mk] = c[mk]; NOR[mk] = n[mk]; SMO[mk] = s[mk] if hasattr(s, 'shape') else s; FILL[mk] = True

# ---------- photo skin ----------
import glob
src = cv2.imread(glob.glob(os.path.join(WORK, 'mhx/skins', ME['skin'], '*.png'))[0]).astype(np.float32)[..., ::-1] / 255
def place(key, sel): # copy the photo skin to its place in the picture
    m = CM[key]; A = np.array([[m[1], 0, m[2]], [0, m[1], m[3]]], np.float32); im = cv2.warpAffine(src, A, (S, S), flags=cv2.INTER_AREA if m[1] < 1 else cv2.INTER_LINEAR); D, mk = bake_pos(key, sel, V0, VN); return im, D, mk
lin = lambda c: np.power(np.clip(c, 0, 1), 2.2); srgb = lambda c: np.power(np.clip(c, 0, 1), 1 / 2.2)
hr = hexc(ME['hair']); TONE = hexc(ME['tone']); REF = np.array(ME['ref']) if 'ref' in ME else np.median(src[int(.4656 * S) - 30:int(.4656 * S) + 30, int(.891 * S) - 30:int(.891 * S) + 30].reshape(-1, 3), 0); print('skin reference', REF)
def skin(im, mk, P):
    c = im[mk]; ref = REF; tone = lin(c) / lin(ref); lum = tone.mean(1, keepdims=True); tone = lum + (tone - lum) * .85; c = srgb(lin(TONE) * np.power(np.clip(tone, 0, 3), .92)); return c
# ---------- clothes ----------
sel = ch == TORSO; Sn = vnormals(SV, Tall); D, mk = bake_pos('suit', sel, SV, Sn, armW[:, None]); P = D[mk][:, :3]; NN = nrm(D[mk][:, 3:6]); aW = D[mk][:, 6]; x, y, z = P.T; ax = np.abs(x); PR = np.stack([ax, y, z], 1)
aS = armS(P); fS = (PR - JP['foreArmR']) @ fd; isarm = aW > .5; legm = (y < .86) & ~isarm; front = NN[:, 2] > 0
line = lambda d, w: np.exp(-(d / w) ** 2)
big = np.abs(np.sin(np.pi * (fbm(P * [7, 4.2, 7] + 11, 2) * 5.5))); h = (fbm(P * 12) - .5) * .0060 + (big ** .8 - .6) * .0030 * (fbm(P * 5 + 40, 2) > .42) + (fbm(P * 34 + 5) - .5) * .0012 + (fbm(P * 420, 2) - .5) * .0007
def folds(C, a, lam, wid, amp, inner, tilt=.5, sd=0, on=None):
    q = PR - C; s = q @ a; rd = q - s[:, None] * a; ln = np.linalg.norm(rd, axis=1) + 1e-6; e1 = nrm(np.array(inner) - a * (np.array(inner) @ a)); e2 = np.cross(a, e1); c1 = rd @ e1 / ln; c2 = rd @ e2 / ln; near = np.exp(-(s / wid) ** 2) * (ln < .13) * (on if on is not None else 1)
    ph = s / lam + tilt * c1 + .55 * (fbm(np.stack([s / .07, c1 * 1.1 + sd, c2 * 1.1], 1), 2) - .5) * 3; r = np.abs(np.sin(np.pi * ph)) ** .75; keep = sm(.30, .62, fbm(np.stack([s / .035 + 9, c1 * 1.3, c2 * 1.3 + sd], 1), 2)); return amp * near * (.35 + .65 * (c1 * .5 + .5)) * r * (.35 + .65 * keep)
h = h + folds(JP['foreArmR'], nrm(ad + fd), .024, .080, .0048, [-.6, -.2, 1], .8, 1, aW) + folds(JP['upArmR'] + ad * .05, ad, .030, .060, .0042, [-.6, -.8, 0], .9, 2, sm(.2, .6, aW)) + folds(JP['handR'] - fd * .075, fd, .017, .042, .0034, [0, 0, 1], .3, 3, aW)
dn = np.array([0, -1., 0]); h = h + folds(JP['shinR'], dn, .027, .085, .0048, [0, 0, -1], .7, 4, 1 - aW) + folds(JP['shinR'] + [0, -.31, -.03], dn, .021, .070, .0052, [0, 0, 1], .5, 5, 1 - aW) + folds(JP['thighR'] + [0, -.03, 0], nrm(np.array([.55, -.8, 0])), .030, .060, .0046, [-.3, 0, 1], .7, 6, 1 - aW)
wst = np.exp(-((y - 1.045) / .055) ** 2) * ~isarm; h = h + .0036 * wst * np.abs(np.sin(np.pi * (y / .021 + 1.3 * fbm(np.stack([np.arctan2(x, z) * 2.2, y * 14, y * 0], 1))))) ** .8
hfold = h.copy(); stitch = np.zeros(len(P)); seam = np.zeros(len(P)); torso = ~isarm & (y > .99) & (y < 1.37)
for yy in np.arange(1.02, 1.36, .068): seam = np.maximum(seam, line(y - yy, .0020) * torso)
for xx in (.052, .152): seam = np.maximum(seam, line(ax - xx, .0020) * torso)
for a0 in (.075, .185): seam = np.maximum(seam, line(aS - a0, .003) * isarm * (fS < 0))
for a0 in (.055, .115): seam = np.maximum(seam, line(fS - a0, .003) * isarm)
for y0 in (.62, .43): seam = np.maximum(seam, line(y - y0, .003) * legm)
seam = np.maximum(seam, line(z + .004, .003) * (ax > .1) * legm * .8); armh = line(aS - .012, .0035) * (aW > .12) * (y > 1.2); seam = np.maximum(seam, armh)
flap = (np.abs(x - .004) < .019) & front & (y > .93) & (y < 1.40) & ~isarm; seam = np.maximum(seam, line(np.abs(x - .004) - .0195, .0018) * front * (y > .93) * ~isarm); pad = np.minimum.reduce([np.abs(y - yy) for yy in np.arange(1.02, 1.36, .068)]) * torso; h = h + flap * .0014 - seam * .0022 + torso * .0020 * (1 - np.exp(-(pad / .013) ** 2))
beltc = np.abs(y - .992 - .02 * z) < .017; belt = beltc & ~isarm; h = h + belt * .0016 - line(np.abs(y - .992 - .02 * z) - .0175, .002) * ~isarm * .002
sx = .100 - np.maximum(y - 1.27, 0) * .12 + np.maximum(1.27 - y, 0) * .05; tape = (np.abs(ax - sx) < .0125) & (y > 1.01) & ~isarm; tape |= (np.abs(aS - .132) < .017) & isarm & (fS < 0); edge = np.maximum(line(np.abs(ax - sx) - .0125, .0016) * (y > 1.01) * ~isarm, line(np.abs(aS - .132) - .017, .0016) * isarm * (fS < 0)); h = h + tape * .0007 - edge * .0006
CLO = {}
if KIND != 'race': from outfits import paint; CLO = paint({**globals(), 'h': hfold})

red, white, dark = hexc('#a81c18'), hexc('#d8cfbf'), hexc('#2a2320'); C = np.tile(red, (len(P), 1)) * (1 + (fbm(P * 9 + 3) - .5)[:, None] * .26 + (fbm(P * 380, 2) - .5)[:, None] * .22)
C[tape] = white * (.93 + .14 * fbm(P[tape] * 60)[:, None]); C[belt] = C[belt] * .82; C *= (1 - .24 * seam - .16 * edge)[:, None]; dots = (seam > .02) & (seam < .16) & (np.sin((x + y * 1.3 + z) * 2100) > .1); C[dots] = C[dots] * 1.08 + .01
tl = fS / np.linalg.norm(JP['handR'] - JP['foreArmR']); gl = (tl > .815) & isarm; leath = hexc('#4a2b1a'); C[gl] = leath * (.85 + .4 * fbm(P[gl] * 45)[:, None]); h[gl] = h[gl] * .35 + (fbm(P[gl] * 120) - .5) * .0008; rim = line(tl - .83, .010) * isarm; C *= (1 - .35 * rim)[:, None]
clr = (y > 1.445 - .2 * z - .012) & (ax < .1); C[clr] *= .82
if CLO: C, h, gl = CLO['C'], CLO['h'], CLO['gl']
dust = np.clip((fbm(P * 11 + 31) - .45) * 2.2, 0, 1) * (.22 * legm + .16 * isarm + .10 * (y > 1.33)) + .06; C = C * (1 - dust[:, None]) + hexc('#b39a78') * dust[:, None]
H = np.zeros((S, S), np.float32); H[mk] = h; Cm = np.zeros((S, S, 3), np.float32); w = cv2.GaussianBlur(mk.astype(np.float32), (0, 0), 7) + 1e-6; cav = H - cv2.GaussianBlur(H * mk, (0, 0), 7) / w; C *= np.clip(1 + cav[mk][:, None] * 85, .68, 1.14); Cm[mk] = C
Sm = np.full((S, S), .24, np.float32); Sm[mk] = CLO['s'] if CLO else np.where(gl, .46, np.where(tape, .36, .22 + .08 * fbm(P * 70))); Pm = np.zeros((S, S, 3), np.float32); Pm[mk] = P; put(mk, Cm, to_normal(cv2.GaussianBlur(H, (0, 0), .8), Pm, mk, 1.0), Sm); print('suit', mk.sum())
# ---------- gloves ----------
GV = smooth(V0, F, 3, .5); GN = vnormals(GV, Tall); GV = (V0 if KIND == 'captain' else GV) + GN * (.0002 if KIND == 'captain' else .0026); leath = hexc({'race': '#4a2b1a', 'moto': '#4d3020', 'captain': '#4a2b1a', 'pilot': '#37200f', 'overall': '#9a7440'}[KIND])
for key in ('gR', 'gL'):
    if BARE is not None and KIND == 'captain':
        im, D, mk = place(key, ch == CM[key][0]); Cm = np.zeros((S, S, 3), np.float32); Cm[mk] = skin(im, mk, None) * [1.0, .97, .95]; H = np.zeros((S, S), np.float32); g = im.mean(2); H[mk] = np.clip((g - cv2.GaussianBlur(g, (0, 0), 3))[mk], -.05, .05) * .004; Pm = D[..., :3].astype(np.float32); put(mk, Cm, to_normal(H, Pm, mk), .36); continue
    D, mk = bake_pos(key, ch == CM[key][0], GV, GN); P = D[mk][:, :3]; W = JP['handR']; PR = P * [np.sign(P[:, :1].mean()), 1, 1]; f = (PR - W) @ fd; zz = (PR - W) @ z0; mm = (PR - W) @ m0; back = mm < .004
    h = (fbm(P * 160) - .5) * .0007 + (fbm(P * 50) - .5) * .0022; sl = sum(line(zz - q, .0017) * back * (f > .02) * (f < .082) for q in (-.018, .001, .020)); kn = line(f - .078, .004) * back; h = h - sl * .0010 - kn * .0008; C = leath * (.80 + .5 * fbm(P * 40)[:, None]) * (1 - .35 * sl - .25 * kn)[:, None]; wear = sm(.55, .8, fbm(P * 26 + 4)) * .35; C = C * (1 - wear[:, None]) + hexc('#8a5a3a') * wear[:, None]
    H = np.zeros((S, S), np.float32); H[mk] = h; Cm = np.zeros((S, S, 3), np.float32); Cm[mk] = C; Pm = np.zeros((S, S, 3), np.float32); Pm[mk] = P; put(mk, Cm, to_normal(H, Pm, mk), .45)

# ---------- head ----------
def curve(az, pts): return np.interp(az, [p[0] for p in pts], [p[1] for p in pts])
HC = np.array([0, 1.585 + (JP['head'][1] - 1.523), JP['head'][2]])
def hairness(P): # >0 inside the hair, metres from the hairline
    az = np.degrees(np.arctan2(np.abs(P[:, 0]), P[:, 2] - HC[2] + .010)); yl = curve(az, {'pony': [(0, .066), (22, .064), (42, .050), (58, .030), (68, .004), (80, -.012), (92, .012), (112, -.004), (128, -.052), (150, -.082), (180, -.088)], 'bun': [(0, .064), (22, .063), (42, .052), (58, .034), (68, .008), (80, -.002), (92, .014), (112, .000), (128, -.046), (150, -.078), (180, -.084)]}.get(STYLE, [(0, .068), (18, .067), (34, .074 if STYLE == 'swept' else .064), (48, .052), (58, .036), (66, .010), (76, -.022), (86, -.018), (96, .014), (112, .004), (128, -.030), (150, -.052), (180, -.058)])) + HC[1]; return P[:, 1] - yl
sel = ch == HEAD; im, D, mk = place('head', sel); P = D[mk][:, :3]; NN = nrm(D[mk][:, 3:6]); c = skin(im, mk, P); hd = hairness(P); py, pxx = np.where(mk); ear = np.maximum(sm(1.12, .96, np.hypot((pxx - 1740) / 66, (py - 394) / 58)), sm(1.12, .96, np.hypot((pxx - 1740) / 66, (py - 973) / 58)))
K = HC + ([0, .012, -.098] if STYLE == 'pony' else [0, .030, -.098] if STYLE == 'bun' else [.012, .088, -.045]); kd = P - K; az = np.arctan2(kd[:, 0], kd[:, 1]); rad = np.linalg.norm(kd, axis=1); st = .5 * noise(np.stack([az * 38, rad * 9, rad * 0], 1)) + .5 * noise(np.stack([az * 95, rad * 14, rad * 0 + 5], 1))
hm = sm(-.007, .006, hd + (noise(np.stack([az * 120, rad * 20, rad * 0 + 2], 1)) - .5) * .011) * (1 - ear)
lum = c.mean(1); warm = lambda a, r, k: np.exp(-(((np.abs(P[:, 0]) - a[0]) / r[0]) ** 2 + ((P[:, 1] - a[1]) / r[1]) ** 2)) * k * (P[:, 2] > HC[2])
eyeL = b.V[np.unique(b.F[b.G == 'helper-r-eye'])]; ec = eyeL.mean(0); eR = np.abs(ec) * [1, 1, 1]; er = np.linalg.norm(eyeL - ec, axis=1).max(); print('eye', ec, er)
c = c * (1 - warm((.040, eR[1] - .034), (.020, .016), .16)[:, None] * [.0, .55, .6]); c = c * (1 - warm((eR[0], eR[1] + .003), (.017, .010), .20)[:, None]) # cheeks, eyelids
mo = np.array([0, eR[1] - .066]); lip = sm(.0, .12, (im[mk][:, 0] - im[mk][:, 1]) - .24) * (np.abs(P[:, 0]) < .032) * (P[:, 1] < eR[1] - .045) * (P[:, 1] > eR[1] - .095); ll = im[mk].mean(1); c = c * (1 - lip[:, None] * .85) + hexc(ME['lip']) * (.45 + .9 * ll)[:, None] * lip[:, None] * .85
h = np.zeros((S, S), np.float32); g = im.mean(2); dt = g - cv2.GaussianBlur(g, (0, 0), 4); h[mk] = np.clip(dt[mk], -.05, .05) * .0035 * (1 - hm) + (st - .5) * .0016 * hm
beardw = np.zeros(len(P))
if BEARD: # stubble or a full beard, painted
    baz = np.degrees(np.arctan2(np.abs(P[:, 0]), P[:, 2] - HC[2] + .010)); yb = eR[1] + curve(baz, [(0, -.047), (10, -.048), (16, -.056), (24, -.064), (36, -.060), (48, -.048), (58, -.028), (68, -.004), (80, .010)]); lp = np.hypot(P[:, 0] / .0275, (P[:, 1] - eR[1] + .0665) / .0115); fn = noise(P * 700) * .5 + noise(P * [1500, 380, 1500]) * .5; beardw = sm(-.004, .006, yb - P[:, 1] + (fn - .5) * .008) * sm(84, 70, baz) * sm(.85, 1.25, lp) * sm(-.150, -.118, P[:, 1] - eR[1]) * (P[:, 2] > HC[2] - .03) * (1 - ear)
    chinp = np.exp(-(P[:, 0] / .03) ** 2 - ((P[:, 1] - eR[1] + .105) / .03) ** 2); greyb = np.clip(ME.get('grey', 0) * (1 + 2.2 * chinp), 0, .8)[:, None]; bc = (hr * (1 - greyb) + hexc('#8c8580') * greyb) * (.55 + 1.0 * fn[:, None]); wb = beardw * (np.clip(.80 + .3 * fn, 0, 1) if BEARD > .9 else BEARD * sm(.30, .75, fn) * 1.25); c = c * (1 - wb[:, None]) + bc * wb[:, None]
grey = ME.get('grey', 0) * sm(.55, .8, noise(np.stack([az * 60, rad * 6, rad * 0 + 9], 1)))[:, None]; hcol = hr * (1 - grey) + hexc('#9a938d') * grey
c = c * (1 - hm[:, None]) + (hcol * (.55 + 1.1 * st[:, None])) * hm[:, None]; Cm = np.zeros((S, S, 3), np.float32); Cm[mk] = c; Sm = np.zeros((S, S), np.float32); tz = np.exp(-(P[:, 0] / .020) ** 2) * (P[:, 1] > eR[1] - .045) * (P[:, 2] > HC[2]); Sm[mk] = (.40 + .10 * tz + .16 * lip) * (1 - hm) + .52 * hm; Pm = np.zeros((S, S, 3), np.float32); Pm[mk] = P; put(mk, Cm, to_normal(h, Pm, mk, .8), Sm)
im, D, mk = place('neck', neckF); Cm = np.zeros((S, S, 3), np.float32); Cm[mk] = skin(im, mk, None); put(mk, Cm, np.dstack([np.zeros((S, S, 2), np.float32), np.ones((S, S), np.float32)]), .38)
# eyebrows: warp the brow picture through its binding to the face
V2T = np.full(len(b.V), -1); hf = ch == HEAD; V2T[F[hf].ravel()] = FT[hf].ravel()
def bound(folder): # asset vertices -> position in the picture and in space
    o = glob.glob(os.path.join(WORK, 'mhx', folder, '*.obj'))[0]; AV, AT, AF, AFT, _ = load_obj(o); R = []
    on = 0
    for ln in open(glob.glob(os.path.join(WORK, 'mhx', folder, '*.mhclo'))[0], encoding='utf-8', errors='replace'):
        p = ln.split()
        if ln.startswith('verts'): on = 1; continue
        if on and len(p) == 9: R.append([float(v) for v in p])
        elif on and len(p) == 1 and p[0].isdigit(): R.append([float(p[0])] * 3 + [1, 0, 0, 0, 0, 0])
        elif on and p and not p[0][0].isdigit(): break
    R = np.array(R); I = R[:, :3].astype(int); w = R[:, 3:6]; return AT, AF, AFT, I, w
def brow(folder, col, k):
    AT, AF, AFT, I, w = bound(folder); png = cv2.imread(glob.glob(os.path.join(WORK, 'mhx', folder, '*0?.png'))[0], cv2.IMREAD_UNCHANGED); print('brow', png.shape, len(I), len(AF)); uvp = (b.T[V2T[I]] * w[..., None]).sum(1); bad = (V2T[I] < 0).any(1); px = pix(uvp, CM['head']); al = np.zeros((S, S), np.float32)
    A4 = cv2.GaussianBlur(cv2.dilate(png[..., 3], np.ones((9, 9), np.uint8)), (0, 0), 3).astype(np.float32) / 255 * .34 + png[..., 3].astype(np.float32) / 255 * .6 if png.shape[2] == 4 else 1 - png.mean(2) / 255
    for f, t in zip(AF, AFT):
        if bad[f].any(): continue
        for tr in ((0, 1, 2), (0, 2, 3)):
            s3 = (AT[t[list(tr)]] * [1, -1] + [0, 1]) * [png.shape[1], png.shape[0]]; d3 = px[f[list(tr)]]
            if abs(np.cross(d3[1] - d3[0], d3[2] - d3[0])) < 1e-3: continue
            x0, y0 = np.floor(d3.min(0)).astype(int) - 1; x1, y1 = np.ceil(d3.max(0)).astype(int) + 2; W_ = cv2.warpAffine(A4, cv2.getAffineTransform(s3.astype(np.float32), (d3 - [x0, y0]).astype(np.float32)), (int(x1 - x0), int(y1 - y0)), flags=cv2.INTER_LINEAR); m = np.zeros(W_.shape, np.uint8); cv2.fillConvexPoly(m, np.round(d3 - [x0, y0]).astype(np.int32), 1); al[y0:y1, x0:x1] = np.maximum(al[y0:y1, x0:x1], W_ * m)
    a = np.clip(al * k, 0, 1)[..., None]; COL[:] = COL * (1 - a) + col * a; return al
brow('eyebrows/' + ME['brow'][0], hexc(ME['brow'][1]), ME['brow'][2])
# eye picture: sclera, iris with fibres, pupil, dark rim
E0 = (1330, 1720, 256); yy, xx = np.mgrid[0:256, 0:256]; ex = (xx - 127.5) / 127.5; ey = -(yy - 127.5) / 127.5; rr = np.hypot(ex, ey); an = np.arctan2(ey, ex); fib = noise(np.stack([an * 14, rr * 3, rr * 0], -1)) * .6 + noise(np.stack([an * 34, rr * 5, rr * 0 + 3], -1)) * .4; ir = .43
eye = np.ones((256, 256, 3)) * hexc('#d9cec4') * (1 - .30 * sm(.5, .95, rr))[..., None]; eye = eye * (1 - .10 * sm(.5, .95, rr)[..., None] * [0, 1, 1]); iris = hexc(ME['iris']) * (.55 + 1.15 * fib)[..., None] * (1.25 - .5 * sm(.2, .43, rr))[..., None]; a = sm(ir + .02, ir - .02, rr)[..., None]; eye = eye * (1 - a) + iris * a; eye *= (1 - .75 * line(rr - ir, .030))[..., None]; a = sm(.185, .155, rr)[..., None]; eye = eye * (1 - a) + .012 * a
COL[E0[1]:E0[1] + 256, E0[0]:E0[0] + 256] = eye; SMO[E0[1]:E0[1] + 256, E0[0]:E0[0] + 256] = .93; FILL[E0[1]:E0[1] + 256, E0[0]:E0[0] + 256] = True
# hair strands tile
x0, y0, w_, h_ = 8, 1500, 860, 530; yy, xx = np.mgrid[0:h_, 0:w_]; q = np.stack([yy / 13., xx / 260., xx * 0.], -1); st2 = .45 * noise(q) + .35 * noise(q * [3.1, 1.6, 1] + 4) + .2 * noise(q * [7.3, 2.2, 1] + 9); COL[y0:y0 + h_, x0:x0 + w_] = hr * (.5 + 1.25 * st2[..., None]); SMO[y0:y0 + h_, x0:x0 + w_] = .50; gy = (np.roll(st2, 1, 0) - np.roll(st2, -1, 0)) * 1.4; NOR[y0:y0 + h_, x0:x0 + w_] = nrm(np.stack([gy * 0, -gy, np.ones_like(gy)], -1)); FILL[y0:y0 + h_, x0:x0 + w_] = True
HT = (x0, y0, w_, h_)
# grow colours past the chart borders so nothing dark bleeds in
idx = cv2.distanceTransformWithLabels((~FILL).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL); d, lab = idx; ys, xs = np.where(FILL); look = np.zeros(lab.max() + 1, int); look[lab[ys, xs]] = np.arange(len(ys)); q = look[lab]; near = (~FILL) & (d < 24); COL[near] = COL[ys[q[near]], xs[q[near]]]; SMO[near] = SMO[ys[q[near]], xs[q[near]]]; COL[~FILL & ~near] = COL[FILL].mean(0)

np.savez(os.path.join(WORK, WHO + '_pic.npz'), COL=COL, NOR=NOR, SMO=SMO)
# ---------- meshes ----------
def ao_of(P, Nn, tree, ts=((.012, 1), (.03, .7), (.065, .45), (.12, .25))):
    o = 0
    for t, w in ts: d = tree.query(P + Nn * t)[0]; o = o + w * np.clip((t - d) / t, 0, 1)
    return np.clip(1 - o * .50, .30, 1)
class Sec:
    def __init__(s, name, glass=0): s.name, s.glass = name, glass; s.d = {k: [] for k in ('P', 'N', 'C', 'X', 'BI', 'BW', 'UV', 'SF')}; s.idx = []; s.n = 0
    def add(s, P, Nn, C, X, W, UV, SF, T):
        n = len(P); o = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, o, 1); w = w / w.sum(1, keepdims=True); q = np.round(w * 255).astype(int); q[:, 0] += 255 - q.sum(1)
        for k, v in zip(('P', 'N', 'C', 'X', 'BI', 'BW', 'UV', 'SF'), (P, Nn, C, X, o, q, UV, SF)): s.d[k].append(np.asarray(v))
        s.idx.append(np.asarray(T) + s.n); s.n += n
def u8(a): return np.clip(np.round(a), 0, 255).astype(np.uint8)
def write(path, secs):
    B = struct.pack('<iii', 0x54465243, 2, len(N))
    for n, p in zip(N, PAR): B += bytes([len(n)]) + n.encode() + struct.pack('<i3f', p, *(JP[n] * SC))
    B += struct.pack('<i', len(secs))
    for s in secs:
        d = {k: np.concatenate(v) for k, v in s.d.items()}; T = np.concatenate(s.idx); B += bytes([len(s.name)]) + s.name.encode() + struct.pack('<i', s.n) + (d['P'] * SC).astype('<f4').tobytes() + d['N'].astype('<f4').tobytes() + u8(d['C']).tobytes() + u8(d['X']).tobytes() + d['UV'].astype('<f4').tobytes() + u8(d['SF']).tobytes() + b'\x01' + u8(d['BI']).tobytes() + u8(d['BW']).tobytes() + bytes([s.glass]) + struct.pack('<i', T.size) + b'\x00' + T.astype('<u2').tobytes()
    open(path, 'wb').write(B); return len(B)
dense = lambda V, T, k=3: np.concatenate([V[T].mean(1)] + [V[T[:, i]] for i in range(3)] + [(V[T[:, i]] + V[T[:, (i + 1) % 3]]) / 2 for i in range(3)])
def weld_uv(px, T, U): # split vertices where the picture has a seam
    key = T.ravel().astype(np.int64) * 100000 + U.ravel(); u, inv = np.unique(key, return_inverse=True); return u // 100000, u % 100000, inv.reshape(-1, 3)
jobs, info = [], []
def lod(P, T, R, target): jobs.append({'P': P.tolist(), 'F': T.tolist(), 'R': R.tolist(), 'target': int(target)}); return len(jobs) - 1
def closest(P, V, T, near=12): # closest point on a triangle net: triangle index and weights
    c = V[T].mean(1); idx = cKDTree(c).query(P, near)[1]; best = np.full(len(P), 1e9); bt = np.zeros(len(P), int); bw = np.zeros((len(P), 3))
    for k in range(near):
        t = idx[:, k]; A, B_, C_ = V[T[t, 0]], V[T[t, 1]], V[T[t, 2]]; v0, v1, v2 = B_ - A, C_ - A, P - A; d00, d01, d11, d20, d21 = [(a * b_).sum(1) for a, b_ in ((v0, v0), (v0, v1), (v1, v1), (v2, v0), (v2, v1))]; den = d00 * d11 - d01 * d01 + 1e-20; v = (d11 * d20 - d01 * d21) / den; w = (d00 * d21 - d01 * d20) / den; W = np.clip(np.stack([1 - v - w, v, w], 1), 0, 1); W /= W.sum(1, keepdims=True); d = np.linalg.norm(A * W[:, :1] + B_ * W[:, 1:2] + C_ * W[:, 2:] - P, axis=1); m = d < best; best[m] = d[m]; bt[m] = t[m]; bw[m] = W[m]
    return bt, bw
def net(sec, V, Nn, sel, key, full, tgt, tree, tint=(255, 255, 255), smo=60, hide=None):
    q = F[sel]; T, U = tri(q), tri(FT[sel])
    if hide is not None: k = ~hide[T].all(1); T, U = T[k], U[k]
    pend.append((sec, V, Nn, T, U, key, full, tgt, tree, tint, smo)); info.append(lod(*compact(V, T), tgt) if tgt < len(T) else -1)
def compact(V, T): u, inv = np.unique(T, return_inverse=True); T2 = inv.reshape(-1, 3); return V[u], T2, np.zeros(len(T2), int)
def flush(pend, info, res):
    for (sec, V, Nn, T, U, key, full, tgt, tree, tint, smo), j in zip(pend, info):
        if j < 0:
            vi, ui, T2 = weld_uv(None, T, U); P, Q, W, uv = V[vi], Nn[vi], W22[vi], pix(b.T[ui], CM[key])
        else:
            P0 = np.array(res[j]['P']); T0 = np.array(res[j]['F']); c = P0[T0].mean(1); pull = P0[T0].reshape(-1, 3) * .995 + np.repeat(c, 3, 0) * .005; bt, bw = closest(pull, V, T)
            uvp = (pix(b.T[U[bt]], CM[key]) * bw[..., None]).sum(1); P = P0[T0].reshape(-1, 3); Q = nrm((Nn[T[bt]] * bw[..., None]).sum(1)); W = (W22[T[bt]] * bw[..., None]).sum(1); k = np.round(np.concatenate([P * 2e4, uvp / 6], 1)).astype(np.int64); _, first, inv = np.unique(k, axis=0, return_index=True, return_inverse=True); P, Q, W, uv, T2 = P[first], Q[first], W[first], uvp[first], inv.reshape(-1, 3)
        n = len(P); ao = ao_of(P, Q, tree); sec.add(P, Q, np.tile([*tint, smo], (n, 1)), np.stack([np.zeros(n), np.zeros(n), ao * 255, np.zeros(n)], 1), W, np.stack([uv[:, 0] / S, 1 - uv[:, 1] / S], 1), np.tile([255, 255], (n, 1)), T2)
FL = -1 if np.einsum('ij,ij->i', np.cross(V0[Tall[:, 1]] - V0[Tall[:, 0]], V0[Tall[:, 2]] - V0[Tall[:, 0]]), VN[Tall[:, 0]]).mean() < 0 else 1
suitT, headT = tri(F[ch == TORSO]), tri(F[ch == HEAD]); TREE = cKDTree(np.concatenate([dense(SV, suitT), dense(V0, headT), dense(GV, tri(F[(ch == HA) | (ch == HB)]))]))
# hair cap and tail
hv = hairness(V0); isear = (np.abs(V0[:, 0]) > .0665) & (np.abs(V0[:, 2] - HC[2] + .012) < .034) & (V0[:, 1] < HC[1] + .016) & (V0[:, 1] > HC[1] - .066); HN = vnormals(smooth(V0, F, 10, .5), Tall); lift = np.where(hv > .004, .0006 + {'pony': .0105, 'bun': .0125, 'curly': .016, 'messy': .020, 'swept': .013}[STYLE] * sm(.006, .045, hv) * (1 - {'pony': .55, 'bun': .45}.get(STYLE, .72) * sm(.045, .068, np.abs(V0[:, 0]))), 0); eH = np.concatenate([F[ch == HEAD][:, [i, (i + 1) % 4]] for i in range(4)]); AH = coo_matrix((np.ones(len(eH) * 2), (np.r_[eH[:, 0], eH[:, 1]], np.r_[eH[:, 1], eH[:, 0]])), (len(V0),) * 2).tocsr(); AH.data[:] = 1; LH = diags(1 / np.maximum(np.asarray(AH.sum(1)).ravel(), 1)) @ AH; edgev = (hv <= .008) | isear
for k in range(14): lift = LH @ lift; lift[edgev] = 0
HP = V0 + HN * (lift + .0004)[:, None]; HP = np.where((hv > .022)[:, None], smooth(HP, F, 4, .5), HP)
hsel = (ch == HEAD) & (hv[F] > .005).all(1) & ~isear[F].any(1)
def tail(n, m):
    c0 = K + [0, .0, .004]; pts = np.array([c0, c0 + [0, .006, -.030], c0 + [.002, -.030, -.058], c0 + [.004, -.085, -.066], c0 + [.004, -.140, -.054], c0 + [.0, -.185, -.036]]); from scipy.interpolate import CubicSpline
    t = np.linspace(0, 1, n); q = CubicSpline(np.linspace(0, 1, len(pts)), pts)(t); d = nrm(np.gradient(q, axis=0)); R = np.interp(t, [0, .08, .16, .45, .8, 1], [.010, .0125, .021, .027, .019, .003]); P, Q, UV, T = [], [], [], []
    for i in range(n):
        s_ = np.array([1., 0, 0]); u_ = np.cross(d[i], s_)
        for k in range(m + 1): a = 2 * np.pi * k / m; wob = 1 + .13 * np.sin(a * 3 + t[i] * 5) + .08 * np.sin(a * 7 - t[i] * 9); v = s_ * np.cos(a) * 1.12 + u_ * np.sin(a) * .85; P.append(q[i] + v * R[i] * wob); Q.append(nrm(v)); UV.append([HT[0] + 10 + (HT[2] - 20) * t[i], HT[1] + 10 + (HT[3] - 20) * k / m])
    for i in range(n - 1):
        for k in range(m): a = i * (m + 1) + k; T += [[a, a + 1, a + m + 1], [a + 1, a + m + 2, a + m + 1]]
    P, Q, UV, T = map(np.array, (P, Q, UV, T)); g = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); T = np.where(((g * Q[T[:, 0]]).sum(1) * FL > 0)[:, None], T, T[:, ::-1]); return P, Q, UV, T
HO0 = np.array([0, HC[1] + .015, HC[2] - .006]); hvtx = np.unique(F[ch == HEAD]); hdir = HP[hvtx] - HO0; hrad = np.linalg.norm(hdir, axis=1); HTREE = cKDTree(hdir / hrad[:, None])
def hug(c, over): # height above the head surface: never below 'over'
    v = c - HO0; r = np.linalg.norm(v); d_, j = HTREE.query(v / r, 6); w = 1 / (d_ + .01) ** 2; rs = (hrad[j] * w).sum() / w.sum(); return HO0 + v / r * (rs + over)
def clumps(roots, nrms, dirs, L, W0, seg, rise, seed, curl=0.0, droop=0.0, lay=0.0): # tapered locks lying on the head: a flat ribbon with a ridge
    r_ = np.random.default_rng(seed); P, Q, UV, T = [], [], [], []
    for p0, n, d in zip(roots, nrms, dirs):
        d = nrm(d - n * (d @ n)); l = L * r_.uniform(.65, 1.25); w = W0 * r_.uniform(.7, 1.3); sd = np.cross(n, d); bend = r_.uniform(-1, 1) * curl; b0 = len(P); v0 = r_.uniform(.05, .85)
        for i in range(seg + 1):
            t = i / seg; a = bend * t * 1.6; dd = d * np.cos(a) + sd * np.sin(a); ss = np.cross(n, dd); c = p0 + dd * l * t + n * (rise * np.sin(np.pi * min(1, t * .85 + .08)) * r_.uniform(.9, 1.1)) + np.array([0, -droop * t * t, 0]); c = c if not lay else c * (1 - lay) + lay * hug(c, .0008 + rise * np.sin(np.pi * min(1, t * .85 + .08))); ww = w * (1 - t ** 2.2) * (.55 + .45 * min(1, t * 4)) + .0004
            for k, (sx, up) in enumerate(((-1, 0), (0, .38), (1, 0))): P.append(c + ss * ww * sx + n * ww * up); Q.append(nrm(n + ss * sx * .75 + dd * (t - .4) * .5)); UV.append([HT[0] + 12 + (HT[2] - 24) * (.05 + .9 * t), HT[1] + (v0 + .10 * (k / 2)) * HT[3]])
            if i:
                for k in (0, 1): a_ = b0 + (i - 1) * 3 + k; T += [[a_, a_ + 1, a_ + 3], [a_ + 1, a_ + 4, a_ + 3]]
    P, Q, UV, T = map(np.array, (P, Q, UV, T)); g = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); T = np.where(((g * Q[T[:, 0]]).sum(1) * FL > 0)[:, None], T, T[:, ::-1]); return P, Q, UV, T
def scatter(V, Nn, faces, n, seed, weight=None): # points spread evenly over some faces
    r_ = np.random.default_rng(seed); t = tri(faces); ar = np.linalg.norm(np.cross(V[t[:, 1]] - V[t[:, 0]], V[t[:, 2]] - V[t[:, 0]]), axis=1); ar = ar * (weight(V[t].mean(1)) if weight else 1); i = r_.choice(len(t), n * 6, p=ar / ar.sum()); a, b2 = np.sqrt(r_.random(n * 6)), r_.random(n * 6); w = np.stack([1 - a, a * (1 - b2), a * b2], 1)[..., None]; p = (V[t[i]] * w).sum(1); q = nrm((Nn[t[i]] * w).sum(1)); keep = [0]; d = np.linalg.norm(p - p[0], axis=1)
    for _ in range(n - 1): j = int(d.argmax()); keep.append(j); d = np.minimum(d, np.linalg.norm(p - p[j], axis=1))
    o = np.argsort(-p[keep, 1]) if False else np.arange(len(keep)); return p[keep][o], q[keep][o]
def locks(sec, P, Q, UV, T, tint=(255, 255, 255)): n = len(P); sec.add(P, Q, np.tile([*tint, 120], (n, 1)), np.stack([np.zeros(n), np.zeros(n), np.clip(150 + 90 * (UV[:, 0] - HT[0]) / HT[2], 0, 255), np.zeros(n)], 1), one('head', n), np.stack([UV[:, 0] / S, 1 - UV[:, 1] / S], 1), np.tile([255, 255], (n, 1)), T)
def hairdo(secs, hi):
    k = 1 if hi else .30; sg = 4 if hi else 2; wd = 1 if hi else 1.9; r_ = np.random.default_rng(5); HNn = vnormals(HP, Tall); gsel = F[hsel]; crown = np.array([.012, HC[1] + .098, HC[2] - .040])
    if STYLE in ('curly', 'messy', 'swept'):
        n = int({'curly': 330, 'messy': 230, 'swept': 230}[STYLE] * k); p, q = scatter(HP, HNn, gsel, n, 11); out = p - crown
        if STYLE == 'curly': d = out * .6 + r_.normal(size=p.shape) * .05; g = clumps(p - q * .002, q, d, .026, .0068 * wd, sg, .0085, 3, 1.6)
        if STYLE == 'messy': d = nrm(out) + [.35, -.10, .45] + r_.normal(size=p.shape) * .30; g = clumps(p - q * .002, q, d, .050, .0092 * wd, sg, .0105, 3, .9, .006, .55)
        if STYLE == 'swept': d = np.array([0, -.25, -1.]) + out * [3., 0, 0] + r_.normal(size=p.shape) * .16; g = clumps(p - q * .002, q, d, .052, .0095 * wd, sg, .0060, 3, .4, 0, 1.0)
        locks(secs['hair'], *g)
    if STYLE == 'bun': # hair drawn back into a knot
        n = int(150 * k); p, q = scatter(HP, HNn, gsel, n, 11); locks(secs['hair'], *clumps(p - q * .0015, q, K - p, .062, .0085 * wd, sg, .0030, 3, .10, 0, 1.0)); c = K + [0, .004, -.022]; m1, m2 = ((12, 20) if hi else (6, 9)); P, Q, UV, T = [], [], [], []
        for i in range(m1 + 1):
            for j in range(m2 + 1): a, f = np.pi * i / m1, 2 * np.pi * j / m2; v = np.array([np.sin(a) * np.cos(f), np.sin(a) * np.sin(f), -np.cos(a)]); rr_ = .036 * (1 + .07 * np.sin(f * 4 + a * 5) + .03 * np.sin(f * 9 - a * 7)); P.append(c + v * [1, 1, .72] * rr_); Q.append(v); UV.append([HT[0] + 14 + (HT[2] - 28) * ((f / 6.2832 * .6 + a / np.pi * .4)), HT[1] + 10 + (HT[3] - 20) * i / m1])
        for i in range(m1):
            for j in range(m2): a = i * (m2 + 1) + j; T += [[a, a + 1, a + m2 + 1], [a + 1, a + m2 + 2, a + m2 + 1]]
        P, Q, UV, T = map(np.array, (P, Q, UV, T)); g = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); T = np.where(((g * Q[T[:, 0]]).sum(1) * FL > 0)[:, None], T, T[:, ::-1]); locks(secs['hair'], P, Q, UV, T)
    if BEARD > .9:
        def region(c): baz = np.degrees(np.arctan2(np.abs(c[:, 0]), c[:, 2] - HC[2] + .010)); yb = eR[1] + curve(baz, [(0, -.050), (10, -.051), (16, -.060), (24, -.070), (36, -.066), (48, -.054), (58, -.034), (68, -.010), (80, .004)]); lp = np.hypot(c[:, 0] / .027, (c[:, 1] - eR[1] + .0665) / .0120); return (sm(0, .006, yb - c[:, 1]) * (baz < 55) * (lp > 1.12) * (c[:, 1] > eR[1] - .125) * (c[:, 2] > HC[2] - .02)) + 1e-9
        n = int(300 * k); p, q = scatter(V0, VN, F[ch == HEAD], n, 21, region); chin = np.exp(-(p[:, 0] / .035) ** 2 - ((p[:, 1] - eR[1] + .105) / .035) ** 2)[:, None]; d = np.array([0, -1., .10]) + p * [2.5, 0, 0] + r_.normal(size=p.shape) * .20; must = (p[:, 1] > eR[1] - .068) & (np.abs(p[:, 0]) < .034); d[must] = np.stack([np.sign(p[must, 0]) * 1.0, np.full(must.sum(), -.55), np.zeros(must.sum())], 1)
        for sel_, L_, up_ in ((~must & (chin[:, 0] > .35), .034, .0085), (~must & (chin[:, 0] <= .35), .022, .0055), (must & (np.abs(p[:, 0]) > .020), .013, .0024)):
            if sel_.any(): locks(secs['face'], *clumps(p[sel_] - q[sel_] * .001, q[sel_], d[sel_], L_, .0058 * wd, sg, up_, 4, .7, .003, 0))
def collar(sec, hi, r0, R0, col, bump): # a rolled collar round the neck, open at the front for the jacket
    n, m = ((72, 16) if KIND == 'pilot' else (40, 12)) if hi else (18, 6); P, Q, UV, T = [], [], [], []; neck = V0[np.unique(F[(ch == TORSO) | (ch == HEAD)])]; neck = neck[(np.abs(neck[:, 1] - 1.492 - .10 * neck[:, 2]) < .010) & (np.abs(neck[:, 0]) < .09)]; cx, cz = 0, (neck[:, 2].max() + neck[:, 2].min()) / 2; wx, wz = np.abs(neck[:, 0]).max() + .006, np.ptp(neck[:, 2]) / 2 + .008; print('neck', wx, wz); gap = .30 if KIND == 'pilot' else 0
    for i in range(n + 1):
        f = gap + (2 * np.pi - 2 * gap) * i / n; fade = 1 if not gap else np.sqrt(np.clip(min(i, n - i) / 3.5, .0004, 1)); d = np.array([np.sin(f), 0, np.cos(f)]); c = np.array([cx + d[0] * (wx * .98 + r0 * .30), 1.446 - .20 * d[2] * wz - (.012 if gap else 0) * max(0, d[2]), cz + d[2] * (wz * .98 + r0 * .30)])
        for j in range(m + 1): a = 2 * np.pi * j / m; v = d * np.cos(a) + np.array([0, 1., 0]) * np.sin(a); rr_ = r0 * fade + bump * (float(noise1(np.array([[f * 7, a * 1.6 + 5, 3.]]))[0]) + .8 * float(noise1(np.array([[f * 19, a * 3.5 + 5, 8.]]))[0]) - .9) * 2; P.append(c + v * rr_ * [1, 1.15, 1]); Q.append(v); UV.append([f * .065 / .25, a * r0 / .25])
    for i in range(n):
        for j in range(m): a = i * (m + 1) + j; T += [[a, a + 1, a + m + 1], [a + 1, a + m + 2, a + m + 1]]
    P, Q, UV, T = map(np.array, (P, Q, UV, T)); g = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); T = np.where(((g * Q[T[:, 0]]).sum(1) * FL > 0)[:, None], T, T[:, ::-1]); nn = len(P); W = np.zeros((nn, len(N))); W[:, N.index('neck')] = .5; W[:, N.index('chest')] = .5; sec.add(P, Q, np.tile([*col, 40], (nn, 1)), np.stack([np.zeros(nn), np.zeros(nn), np.clip(200 + 50 * Q[:, 1], 0, 255), np.zeros(nn)], 1), W, UV, np.tile([11, 210], (nn, 1)), T)
def one(node, n): w = np.zeros((n, len(N))); w[:, N.index(node)] = 1; return w
def eyeball(sec, sx, n, m):
    c = ec * [abs(1), 1, 1]; c = np.array([sx * abs(ec[0]), ec[1], ec[2]]); r = er * .985; P, Q, UV, T, A = [], [], [], [], []
    for i in range(n + 1):
        a = np.radians(88) * i / n
        for k in range(m): f = 2 * np.pi * k / m; v = np.array([np.sin(a) * np.cos(f), np.sin(a) * np.sin(f), np.cos(a)]); g = nrm(v + [sx * .05, 0, 0]); cor = 1 + .055 * np.exp(-(a / .33) ** 4); P.append(c + v * r * cor); Q.append(v); UV.append([E0[0] + 128 + 124 * np.sin(a) * np.cos(f), E0[1] + 128 - 124 * np.sin(a) * np.sin(f)]); A.append(np.clip(.92 - .58 * sm(.02, .40, v[1]) - .30 * sm(.35, .75, abs(v[0])), .3, 1))
    for i in range(n):
        for k in range(m): a, a2 = i * m + k, i * m + (k + 1) % m; T += [[a, a2, a + m], [a2, a2 + m, a + m]]
    P, Q, UV, T, A = map(np.array, (P, Q, UV, T, A)); g = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); T = np.where(((g * Q[T[:, 0]]).sum(1) * FL > 0)[:, None], T, T[:, ::-1]); nn = len(P); sec.add(P, Q, np.tile([255, 255, 255, 238], (nn, 1)), np.stack([A * 0, A * 0, A * 255, A * 0], 1), one('head', nn), np.stack([UV[:, 0] / S, 1 - UV[:, 1] / S], 1), np.tile([255, 255], (nn, 1)), T)
def lashes(sec):
    for g in ('helper-l-eyelashes-1', 'helper-r-eyelashes-1', 'helper-l-eyelashes-2', 'helper-r-eyelashes-2'):
        if V0[np.unique(b.F[b.G == g]), 1].mean() < ec[1]: continue
        q = b.F[b.G == g]; vi = np.unique(q); c = np.array([np.sign(V0[vi, 0].mean()) * abs(ec[0]), ec[1], ec[2]]); P = V0[vi].copy(); d = P - c; r = np.linalg.norm(d, axis=1, keepdims=True); P = c + d / r * (er * 1.045 + (r - er) * .30); T = np.searchsorted(vi, tri(q)); T = np.concatenate([T, T[:, ::-1]]); nn = len(P); sec.add(P, nrm(d + [0, 0, .01]), np.tile([22, 14, 10, 70], (nn, 1)), np.tile([0, 0, 200, 0], (nn, 1)), one('head', nn), np.zeros((nn, 2)), np.zeros((nn, 2)), T)
EXTRA = json.load(open(PARTS))[WHO]
def extra(sec, src, lodk, move, ymax=9, leather=0, layer=12, tile=.16):
    e = EXTRA[lodk]; n0 = e['nodes']
    for q in e['sections']:
        if q['name'] != src[0] or q['glass'] != src[1]: continue
        P = np.array(q['pos']).reshape(-1, 3); Q = np.array(q['nor']).reshape(-1, 3); C = np.array(q['col']).reshape(-1, 4); X = np.array(q['ext']).reshape(-1, 4); bi = np.array(q['bi']).reshape(-1, 4); bw = np.array(q['bw']).reshape(-1, 4); T = np.array(q['idx']).reshape(-1, 3); W = np.zeros((len(P), len(N)))
        for k in range(4): np.add.at(W, (np.arange(len(P)), np.array([N.index(n0[i]) for i in bi[:, k]])), bw[:, k])
        P2 = move(P); T = T[~(P2[T][..., 1] > ymax).all(1)]; uv = np.zeros((len(P), 2)); sf = np.zeros((len(P), 2))
        if leather: a = np.abs(Q); uv = np.where((a[:, 1] > .7)[:, None], P2[:, [0, 2]], np.where((a[:, 0] > .6)[:, None], P2[:, [2, 1]], P2[:, [0, 1]])) / tile; sf[:] = [layer, leather]
        sec.add(P2, Q, C, X, W, uv, sf, T)
headC0 = np.array(EXTRA['hi']['J']['head']) + np.array([0, .112, .006]) * .98; hw = np.abs(V0[F[ch == HEAD].ravel()]); skullC = np.array([0, HC[1] + .012, HC[2] - .004])
top_ = V0[F[ch == HEAD].ravel()]; band = (top_[:, 1] > HC[1] + .02) & (top_[:, 1] < HC[1] + .08); own = [float(np.abs(top_[band, 0]).max()), float(np.ptp(top_[band, 2])), float(ec[1] - HC[1]), float(ec[2] - HC[2]), float(top_[band, 2].mean() - HC[2])]; REFF = os.path.join(WORK, 'head_ref.json')
if WHO == 'layla': json.dump(own, open(REFF, 'w'))
ref_ = json.load(open(REFF)); HK = np.array([own[0] / ref_[0], max(own[0] / ref_[0], own[1] / ref_[1]), own[1] / ref_[1]]) if WHO != 'layla' else np.ones(3); HO = np.array([0, own[2] - ref_[2], own[4] - ref_[4]]); print('head against layla', HK, HO)
def mv_head(P): return (P - headC0) * [1, 1.0, 1.02] * HK + skullC + HO
def mv_neck(P): return P - np.array(EXTRA['hi']['J']['neck']) + JP['neck'] + [0, -.004, .004]
def mv_vest(P): # keep the thickness of the sculpted vest, but wrap it round this body
    a = np.arctan2(P[:, 0], P[:, 2]); r = np.hypot(P[:, 0], P[:, 2]); y_ = P[:, 1] / 1.68 * 1.665; tv = np.unique(F[ch == TORSO]); tv = tv[(armW[tv] < .35) & (SV[tv, 1] > .95) & (SV[tv, 1] < 1.44)]; ta, tr_ = np.arctan2(SV[tv, 0], SV[tv, 2]), np.hypot(SV[tv, 0], SV[tv, 2]); emb = lambda a_, y0: np.stack([np.sin(a_) * .14, np.cos(a_) * .14, y0], 1)
    d_, j = cKDTree(emb(ta, SV[tv, 1])).query(emb(a, y_), 8); w = 1 / (d_ + .006) ** 2; rb = (tr_[j] * w).sum(1) / w.sum(1); d2, j2 = cKDTree(emb(a, y_)).query(emb(a, y_), 40); inner = np.where(d2 < .035, r[j2], 9).min(1); d3, j3 = cKDTree(emb(a, y_)).query(emb(a, y_), 14); inner = inner[j3].mean(1); r2 = rb + .003 + (r - inner) * 1.05; lowp = (y_ > 1.20) & (y_ < 1.32); da, ja = cKDTree(np.stack([np.sin(a[lowp]), np.cos(a[lowp])], 1)).query(np.stack([np.sin(a), np.cos(a)], 1), 60); up = sm(1.30, 1.35, y_); r2 = r2 * (1 - up) + r * np.median((r2 / r)[lowp][ja], 1) * up; return np.stack([np.sin(a) * r2, y_, np.cos(a) * r2], 1)
def mv_gog(P): return mv_head(P) - HO + [0, own[2] - ref_[2] - .0125, own[3] - ref_[3] + .0035]
def mv_foot(P): sx = np.sign(P[:, :1]); J0 = np.array(EXTRA['hi']['J']['footR']); return (P - J0 * np.concatenate([sx, sx * 0 + 1, sx * 0 + 1], 1)) * [.98, 1, .98] + np.stack([sx[:, 0] * JP['footR'][0], np.full(len(P), J0[1]), np.full(len(P), JP['footR'][2] + .004)], 1)
OUT = os.path.join(ROOT, 'Assets/Resources/Crafted'); PIC = os.path.join(ROOT, 'Assets/Resources/CRReal'); builds = {}
hideS = (hand_t > 2); builds_p = []
for lodk, tg in (('hi', dict(suit=99999, glove=1000, face=99999, neck=9999, hair=99999)), ('lo', dict(suit=2600, glove=330, face=1700, neck=200, hair=500))):
    pend = []; info = []; secs = {n: Sec(n) for n in ('body', 'face', 'hair', 'helmet', 'goggles', 'flycap', 'scarf', 'vest')}; G = Sec('goggles', 1)
    net(secs['body'], SV, Sn, ch == TORSO, 'suit', 1, tg['suit'], TREE)
    for k in ('gR', 'gL'): net(secs['body'], GV, GN, ch == CM[k][0], k, 1, tg['glove'], TREE)
    net(secs['face'], V0, VN, ch == HEAD, 'head', 1, tg['face'], TREE); net(secs['face'], V0, VN, neckF, 'neck', 1, tg['neck'], TREE); HNn = vnormals(HP, Tall); net(secs['hair'], HP, HNn, hsel, 'head', 1, tg['hair'], TREE); builds_p.append((lodk, pend, info, secs, G))
import tempfile
tmp = os.path.join(WORK, f'dec_{WHO}.json'); json.dump(jobs, open(tmp, 'w')); print(subprocess.run(['node', os.path.join(HERE, 'decimate.mjs'), tmp, tmp + '.out'], capture_output=True, text=True).stdout); res = json.load(open(tmp + '.out'))
for lodk, pend, info, secs, G in builds_p:
    flush(pend, info, res); hi = lodk == 'hi'
    mq = tri(F[ch == chart(.84, .07)]); u_, iv = np.unique(mq, return_inverse=True); nn = len(u_); secs['face'].add(V0[u_], VN[u_], np.tile([44, 16, 14, 90], (nn, 1)), np.tile([0, 0, 120, 0], (nn, 1)), one('head', nn), np.zeros((nn, 2)), np.zeros((nn, 2)), iv.reshape(-1, 3))
    for sx in (1, -1): eyeball(secs['face'], sx, *((9, 22) if hi else (4, 10)))
    if hi: lashes(secs['face'])
    if STYLE == 'pony':
        P, Q, UV, T = tail(*((16, 14) if hi else (8, 8))); secs['hair'].add(P, Q, np.tile([255, 255, 255, 120], (len(P), 1)), np.tile([0, 0, 215, 0], (len(P), 1)), one('head', len(P)), np.stack([UV[:, 0] / S, 1 - UV[:, 1] / S], 1), np.tile([255, 255], (len(P), 1)), T)
    else: hairdo(secs, hi)
    if KIND == 'pilot': collar(secs['body'], hi, .019, .064, (225, 212, 186), .0055)
    extra(secs['body'], ('body', 0), lodk, mv_foot, .128, leather=170); extra(secs['helmet'], ('helmet', 0), lodk, mv_head); extra(secs['goggles'], ('goggles', 0), lodk, mv_gog); extra(G, ('goggles', 1), lodk, mv_gog); extra(secs['flycap'], ('flycap', 0), lodk, mv_head, leather=190); extra(secs['scarf'], ('scarf', 0), lodk, mv_neck, leather=150, layer=11, tile=.30); extra(secs['vest'], ('vest', 0), lodk, mv_vest, leather=130, layer=11, tile=.30)
    f = os.path.join(OUT, f'Rider_{WHO}_real_{lodk}.bytes'); size = write(f, list(secs.values()) + [G]); print(lodk, size // 1024, 'KB', {k: sum(len(t) for t in v.idx) for k, v in secs.items()})
cv2.imwrite(os.path.join(PIC, f'Rider_{WHO}_real_Skin.jpg'), u8(np.clip(COL, 0, 1) * 255)[..., ::-1], [1, 94, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]); cv2.imwrite(os.path.join(PIC, f'Rider_{WHO}_real_SkinN.jpg'), u8(np.dstack([SMO, NOR[..., 1] * .5 + .5, NOR[..., 0] * .5 + .5]) * 255), [1, 94, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444])
