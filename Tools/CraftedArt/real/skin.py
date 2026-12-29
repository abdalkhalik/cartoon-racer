"""Gives a crafted vehicle a real surface: unwraps it, paints its own picture and writes the _real model. See docs/REAL.md section 15.
usage: python skin.py buggy [cruiser ...]      reads source/veh/Machine_<name>_hi/_lo.bytes (made by rebake.mjs), writes Machine_<name>_real_hi/_lo.bytes and CRReal/Machine_<name>_real_Skin/_SkinN.jpg
The shape stays as it is. Vertex colour stays the base colour; the picture multiplies it: panel gaps, rivets, chips, grime, leather, wood, rubber."""
import cv2, numpy as np, os, struct, sys
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from concurrent.futures import ProcessPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(HERE, '../../../Assets/Resources/'); S = 2048; PAD = 4
from skin_cfg import CFG
lin = lambda x: np.where(x <= .04045, x / 12.92, ((np.maximum(x, 0) + .055) / 1.055) ** 2.4)
srgb = lambda x: np.where(x <= .0031308, x * 12.92, 1.055 * np.power(np.maximum(x, 1e-9), 1 / 2.4) - .055)
sm = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
# ---------- file format (docs/REAL.md section 5) ----------
def read(path):
    b = open(path, 'rb').read(); o = 0
    def g(f, n=1): nonlocal o; r = np.frombuffer(b, f, n, o); o += r.nbytes; return r
    st = lambda: g('u1', int(g('u1')[0])).tobytes().decode()
    assert g('<i4')[0] == 0x54465243 and g('<i4')[0] == 1; nodes = [dict(name=st(), parent=int(g('<i4')[0]), p=g('<f4', 3).copy()) for _ in range(int(g('<i4')[0]))]; secs = []
    for _ in range(int(g('<i4')[0])):
        s = dict(name=st()); n = int(g('<i4')[0]); s['pos'] = g('<f4', n * 3).reshape(-1, 3).astype(float); s['nor'] = g('<f4', n * 3).reshape(-1, 3).astype(float); s['col'] = g('u1', n * 4).reshape(-1, 4); s['ext'] = g('u1', n * 4).reshape(-1, 4)
        assert g('u1')[0] == 0; s['node'] = int(g('<i4')[0]); s['glass'] = int(g('u1')[0]); c = int(g('<i4')[0]); w = g('u1')[0]; s['idx'] = g('<u4' if w else '<u2', c).astype(np.int64).reshape(-1, 3); secs.append(s)
    assert o == len(b); return nodes, secs
def write(path, nodes, secs):
    B = [struct.pack('<iii', 0x54465243, 2, len(nodes))]; st = lambda t: bytes([len(t)]) + t.encode()
    for n in nodes: B += [st(n['name']), struct.pack('<i3f', n['parent'], *n['p'])]
    B.append(struct.pack('<i', len(secs)))
    for s in secs:
        n = len(s['pos']); big = n > 65535; B += [st(s['name']), struct.pack('<i', n)] + [np.ascontiguousarray(s[k]).astype(t).tobytes() for k, t in (('pos', '<f4'), ('nor', '<f4'), ('col', 'u1'), ('ext', 'u1'), ('uv', '<f4'), ('surf', 'u1'))]
        B += [struct.pack('<BiBiB', 0, s['node'], s['glass'], s['idx'].size, big), s['idx'].astype('<u4' if big else '<u2').tobytes()]
    open(path, 'wb').write(b''.join(B))
# ---------- noise in space ----------
def hsh(i, seed): i = i.astype(np.uint32); h = i[..., 0] * np.uint32(374761393) + i[..., 1] * np.uint32(668265263) + i[..., 2] * np.uint32(2147483647) + np.uint32(seed * 1274126177 & 0xffffffff); h = (h ^ (h >> 13)) * np.uint32(1274126177); return ((h ^ (h >> 16)) & 0xffffff).astype(np.float32) / 0xffffff
def noise(p, f, seed):
    q = (p * f + 100).astype(np.float32); i = np.floor(q); t = q - i; t = t * t * (3 - 2 * t); i = i.astype(np.int64); r = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1): r = r + hsh(i + (dx, dy, dz), seed) * (t[:, 0] if dx else 1 - t[:, 0]) * (t[:, 1] if dy else 1 - t[:, 1]) * (t[:, 2] if dz else 1 - t[:, 2])
    return r
def fbm(p, f, seed, k=3): r = 0; a = .5; [(r := r + a * noise(p, f * 2 ** j, seed + j), a := a / 2) for j in range(k)]; return r / (1 - .5 ** k)
PAINT, WHITEP, CHROME, STEEL, RUBBER, LEATHER, WOOD, PLASTIC, LAMP, WEAVE = range(10)
def kinds(col, ext, cfg): # one material kind per vertex, from its colour, smoothness, metal, paint and glow
    c, s, m, p, g = col[:, :3] / 255., col[:, 3] / 255., ext[:, 0] / 255., ext[:, 1] / 255., ext[:, 3] / 255.; mx, mn = c.max(1), c.min(1); k = np.full(len(c), PLASTIC); k[(mx > .55) & (s > .6)] = WHITEP
    brown = (c[:, 0] > 1.35 * c[:, 2]) & (mx > .15) & (mx < .85) & (s < .75) & (c[:, 0] < 3.6 * c[:, 1]); k[brown] = PLASTIC if cfg.get('plain') else WOOD if cfg.get('wood') else LEATHER; k[bool(cfg.get('seat')) & (c[:, 0] > .6) & (c[:, 1] < .2) & (s > .4) & (s < .5)] = LEATHER; k[bool(cfg.get('weave')) & brown & (s < .3)] = WEAVE; k[(mx < .19) & (mx - mn < .05) & (s < .22)] = RUBBER; k[m > .5] = np.where(s[m > .5] > .8, CHROME, STEEL); k[g > .05] = LAMP; k[p > .5] = PAINT; return k
def segd(a, b, P): # distance from 2D points to a polyline
    P = np.array(P, np.float32); d = np.full(len(a), 9., np.float32)
    for (x0, y0), (x1, y1) in zip(P[:-1], P[1:]): dx, dy = x1 - x0, y1 - y0; t = np.clip(((a - x0) * dx + (b - y0) * dy) / (dx * dx + dy * dy + 1e-9), 0, 1); d = np.minimum(d, np.hypot(a - x0 - t * dx, b - y0 - t * dy))
    return d
def photo(name, u, v): # photo surface looked up in metres: colour factor around 1 (linear) and detail
    T = {'Leather': .5, 'Planks': 1.3, 'RustMetal': 1.0, 'PaintedSteel': 1.6, 'Linen': .5}[name]; r = []
    for k in 'CD': i = cv2.resize(cv2.imread(RES + f'CRReal/Surf/{name}_{k}.jpg'), (512, 512), interpolation=cv2.INTER_AREA)[..., ::-1].astype(np.float32) / 255; q = i[(np.floor(-v / T * 512).astype(int)) % 512, np.floor(u / T * 512).astype(int) % 512]; r.append(lin(q) / .36 if k == 'C' else q)
    return r
AX = [(2, 1), (2, 1), (0, 2), (0, 2), (0, 1), (0, 1)] # picture axes for faces that look along +x -x +y -y +z -z
def canon(sec, nodes): # wheels are moved to their own middle and turned outwards; everything else is folded onto the right half
    p, n = sec['pos'].copy(), sec['nor'].copy(); nm = nodes[sec['node']]['name']; wheel = nm.lower().startswith('wheel') and abs(nodes[sec['node']]['p'][0]) > .1
    if wheel: c = nodes[sec['node']]['p']; p = p - c; f = np.sign(c[0]); p[:, 0] *= f; n[:, 0] *= f; return p + (50, 0, 0), n, wheel
    return p, n, False
def build(name):
    cv2.setNumThreads(2); cfg = CFG.get(name, {}); M = {q: read(os.path.join(HERE, f'source/veh/Machine_{name}_{q}.bytes')) for q in ('hi', 'lo')}; F = []
    # ---------- all faces in one list: corner places, normals, direction, kind ----------
    for q in ('hi', 'lo'):
        nodes, secs = M[q]
        for si, s in enumerate(secs):
            if s['glass']: continue
            p, n, wh = canon(s, nodes); k = kinds(s['col'], s['ext'], cfg)[s['idx'][:, 0]]; P, N = p[s['idx']], n[s['idx']]; w_ = cfg.get('weave'); k = np.where(w_(np.hypot(P.mean(1)[:, 0], P.mean(1)[:, 2]), P.mean(1)[:, 1]), WEAVE, k) if w_ and nodes[s['node']]['name'] == 'body' else k; F.append(dict(q=q, si=si, P=P, N=N, k=k, f=np.arange(len(P)), body=not wh))
    P, N, K = (np.concatenate([x[k] for x in F]) for k in 'PNk'); hi = np.concatenate([np.full(len(x['P']), x['q'] == 'hi') for x in F]); wheel = np.concatenate([np.full(len(x['P']), not x['body']) for x in F]); src = np.concatenate([np.full(len(x['P']), i) for i, x in enumerate(F)]); fi = np.concatenate([x['f'] for x in F])
    fn = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); ar = np.linalg.norm(fn, axis=1) / 2; fn /= np.maximum(ar * 2, 1e-12)[:, None]; bad = ar < 1e-9; vn = N.mean(1); fn[bad] = vn[bad]; fn *= np.where((fn * vn).sum(1) < 0, -1, 1)[:, None]; cen = P.mean(1)
    mirrored = ~wheel & (cen[:, 0] < -.002) & (P[..., 0].max(1) < .004); # faces across the middle keep their own place
    PM, NM, FN = P.copy(), N.copy(), fn.copy(); PM[mirrored, :, 0] *= -1; NM[mirrored, :, 0] *= -1; FN[mirrored, 0] *= -1; CM = PM.mean(1)
    g = np.abs(vn.copy()) * 0; g = np.stack([FN[:, 0], -FN[:, 0], FN[:, 1], -FN[:, 1], FN[:, 2], -FN[:, 2]], 1) + cfg.get('lean', 0) * np.array([.12, .12, .05, 0, 0, 0]); D = g.argmax(1)
    # faces that get their own place in the picture: right half and one wheel of each kind; others look theirs up
    ref = hi & ~mirrored; seen = None
    wn = [i for i, x in enumerate(F) if x['q'] == 'hi' and not x['body']]; keep = []
    for i in wn: sig = (len(F[i]['P']), round(float(np.abs(F[i]['P'] - (50, 0, 0)).max()), 2)); ref[src == i] = sig not in keep; keep.append(sig) if sig not in keep else 0
    def lookup(idx, tree_of): t = cKDTree(np.hstack([CM[tree_of], FN[tree_of] * .06])); d, j = t.query(np.hstack([CM[idx], FN[idx] * .06]), k=6, workers=2); jj = np.where(np.isfinite(d), j, 0); R = tree_of[np.minimum(jj, len(tree_of) - 1)]; pen = d + .5 * (D[R] != D[idx][:, None]) + .25 * (K[R] != K[idx][:, None]); b = pen.argmin(1); r = np.arange(len(idx)); return R[r, b], pen[r, b]
    oth = np.where(hi & ~ref & ~bad)[0]; R0 = np.where(ref)[0]
    if len(oth): _, d = lookup(oth, R0); add = oth[(d > .10) & ~wheel[oth]]; ref[add] = True; PM[add], NM[add], FN[add], CM[add] = P[add], N[add], fn[add], cen[add]; D[add] = np.stack([fn[add][:, 0], -fn[add][:, 0], fn[add][:, 1], -fn[add][:, 1], fn[add][:, 2], -fn[add][:, 2]], 1).argmax(1)
    R0 = np.where(ref)[0]; ns = len(R0)
    # smooth the direction choice so that charts do not fray
    key = np.round(PM[R0].reshape(-1, 3) * 4000).astype(np.int64); _, vid = np.unique(key, axis=0, return_inverse=True); vid = vid.reshape(-1, 3); nv = vid.max() + 1; E = np.sort(np.concatenate([vid[:, [0, 1]], vid[:, [1, 2]], vid[:, [2, 0]]]), 1); ek = E[:, 0].astype(np.int64) * nv + E[:, 1]; fo = np.tile(np.arange(ns), 3); o = np.argsort(ek, kind='stable'); same = ek[o][:-1] == ek[o][1:]; A, B = fo[o][:-1][same], fo[o][1:][same]
    dr = D[R0].copy(); G = np.stack([FN[R0][:, 0], -FN[R0][:, 0], FN[R0][:, 1], -FN[R0][:, 1], FN[R0][:, 2], -FN[R0][:, 2]], 1)
    for _ in range(8): v = np.zeros((ns, 6)); np.add.at(v, (A, dr[B]), 1); np.add.at(v, (B, dr[A]), 1); sc = v * .30 + np.where(G > .42, G, -9); dr = np.where(sc.max(1) > -5, sc.argmax(1), dr)
    D[R0] = dr; kr = K[R0]; ok = (dr[A] == dr[B]) & (kr[A] == kr[B]); nc, lab = connected_components(coo_matrix((np.ones(ok.sum()), (A[ok], B[ok])), (ns, ns)), directed=False)
    ax = np.array(AX)[dr]; u = np.take_along_axis(PM[R0], ax[:, None, :1].repeat(3, 1), 2)[..., 0]; v = np.take_along_axis(PM[R0], ax[:, None, 1:].repeat(3, 1), 2)[..., 0]
    lo_, hi_ = np.full((nc, 2), 1e9), np.full((nc, 2), -1e9)
    for t, w in ((u, 0), (v, 1)): np.minimum.at(lo_[:, w], lab, t.min(1)); np.maximum.at(hi_[:, w], lab, t.max(1))
    size = hi_ - lo_; wt = np.ones(nc); under = np.zeros(nc); np.maximum.at(under, lab, (dr == 3).astype(float)); wt[under > 0] = .55; small = size.max(1) < .05; wt[small] = np.minimum(wt[small], .8)
    CELL = 8; Gn = S // CELL; ptsc = [np.where(lab == i)[0] for i in range(nc)] if nc < 9000 else None; area = np.zeros(nc); np.add.at(area, lab, np.abs((u[:, 1] - u[:, 0]) * (v[:, 2] - v[:, 0]) - (u[:, 2] - u[:, 0]) * (v[:, 1] - v[:, 0])) / 2)
    def pack(px): # biggest first, each one into the first free place that fits its real outline
        occ = np.zeros((Gn, Gn), np.float32); w, h = size[:, 0] * px * wt + 2 * PAD, size[:, 1] * px * wt + 2 * PAD; o = np.argsort(-(w * h)); out = np.zeros((nc, 2)); turn = np.zeros(nc, bool); fo = None
        for i in o:
            wc, hc = int(np.ceil(w[i] / CELL)), int(np.ceil(h[i] / CELL)); done = False
            if max(wc, hc) > Gn: return None
            solid_ = wc * hc <= 12 or area[i] * (px * wt[i]) ** 2 > .8 * w[i] * h[i]
            if not solid_:
                f_ = ptsc[i]; T = np.stack([(u[f_] - lo_[i, 0]), (v[f_] - lo_[i, 1])], 2) * px * wt[i] + PAD; m0 = np.zeros((hc, wc), np.uint8)
                for tri in np.round(T / CELL * 16 - 8).astype(np.int32): cv2.fillConvexPoly(m0, tri, 1, cv2.LINE_8, 4)
                m0 = cv2.dilate(m0, np.ones((3, 3), np.uint8)).astype(np.float32)
            for r in (0, 1):
                a_, b_ = (hc, wc) if r else (wc, hc)
                if solid_: J = cv2.integral(occ); free = J[b_:, a_:] - J[:-b_, a_:] - J[b_:, :-a_] + J[:-b_, :-a_] < .5; m = np.ones((b_, a_), np.float32)
                else: m = m0.T if r else m0; free = cv2.matchTemplate(occ, m, cv2.TM_CCORR) < .5
                k_ = np.argmax(free)
                if free.flat[k_]: y, x = divmod(int(k_), free.shape[1]); occ[y:y + b_, x:x + a_] += m; out[i] = x * CELL, y * CELL; turn[i] = r; done = True; break
            if not done: return None
        return out, turn
    px = np.sqrt(S * S * .74 / (area * wt ** 2).sum())
    while (res := pack(px)) is None: px *= .955
    off, rot = res; den = px * wt
    def uvof(chart, Q, d): axx = np.array(AX)[d]; t = np.stack([np.take_along_axis(Q, axx[:, i:i + 1], 1)[:, 0] for i in (0, 1)], 1) - lo_[chart]; t = t * den[chart][:, None]; t = np.where(rot[chart][:, None], t[:, ::-1], t); return off[chart] + PAD + t
    UV = np.stack([uvof(lab, PM[R0][:, i], dr) for i in range(3)], 1) # pixels, y down
    # ---------- which face covers each pixel; empty pixels near a chart continue it ----------
    I = np.full((S, S), -1, np.int32); T8 = np.round((UV - .5) * 16).astype(np.int32)
    for i in range(ns): cv2.fillConvexPoly(I, T8[i], i, cv2.LINE_8, 4)
    dist_, labs = cv2.distanceTransformWithLabels((I < 0).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL); lut = np.zeros(labs.max() + 1, np.int32); lut[labs[I >= 0]] = I[I >= 0]; near = (I < 0) & (dist_ < 9); I[near] = lut[labs[near]]; yy, xx = np.where(I >= 0); t = I[yy, xx]
    q = np.stack([xx + .5, yy + .5], 1); a0, b0, c0 = UV[t, 0], UV[t, 1], UV[t, 2]; e1, e2, e = b0 - a0, c0 - a0, q - a0; det = e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]; det = np.where(np.abs(det) < 1e-6, 1e-6, det); w1 = np.clip((e[:, 0] * e2[:, 1] - e[:, 1] * e2[:, 0]) / det, -1.5, 2.5); w2 = np.clip((e1[:, 0] * e[:, 1] - e1[:, 1] * e[:, 0]) / det, -1.5, 2.5); W = np.stack([1 - w1 - w2, w1, w2], 1)[..., None]
    p = (PM[R0][t] * W).sum(1).astype(np.float32); n = (NM[R0][t] * np.clip(W, 0, 1)).sum(1); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-6); n = n.astype(np.float32); kd = kr[t]; d_ = dr[t]; L = p.copy(); L[p[:, 0] > 40] -= (50, 0, 0); wh = p[:, 0] > 40
    # ---------- how hollow or sharp the surface is, from points spread over the whole model ----------
    rg = np.random.default_rng(3); H = np.where(hi & (ref | ~wheel))[0]; m = 130000; pick = rg.choice(H, m, p=ar[H] / ar[H].sum()); r1, r2 = np.sqrt(rg.random(m)), rg.random(m); bw = np.stack([1 - r1, r1 * (1 - r2), r1 * r2], 1)[..., None]; sp = (P[pick] * bw).sum(1); sn = (N[pick] * bw).sum(1); sn /= np.maximum(np.linalg.norm(sn, axis=1, keepdims=True), 1e-6); tr = cKDTree(sp); dd, jj = tr.query(sp, k=40, workers=2); dv = sp[jj[:, 1:]] - sp[:, None]; ds = np.maximum(dd[:, 1:], 1e-5); h = (dv * sn[:, None]).sum(2) / ds
    sh = ((FN[R0][A] * FN[R0][B]).sum(1) < np.cos(np.radians(24))) & (((CM[R0][B] - CM[R0][A]) * FN[R0][A]).sum(1) < -1e-5); ev = E[o][:-1][same][sh]; vp = np.zeros((nv, 3)); vp[vid.reshape(-1)] = PM[R0].reshape(-1, 3); ea, eb = vp[ev[:, 0]], vp[ev[:, 1]]; cnt = np.maximum(1, np.ceil(np.linalg.norm(eb - ea, axis=1) / .004)).astype(int); rep = np.repeat(np.arange(len(ev)), cnt); fr = (np.arange(len(rep)) - np.repeat(np.cumsum(cnt) - cnt, cnt) + .5) / cnt[rep]; ep = ea[rep] + (eb - ea)[rep] * fr[:, None]
    de = cKDTree(ep).query(p, k=1, workers=2, distance_upper_bound=.06)[0] if len(ep) else np.full(len(p), 9.); de = np.minimum(de, 9.).astype(np.float32)
    def curv(R, r0=.004): w = np.exp(-(ds / R) ** 2) * (ds > r0); return (h * w).sum(1) / np.maximum(w.sum(1), 1e-3)
    cv = np.stack([curv(.022), curv(.06)], 1); dq, jq = tr.query(p, k=4, workers=2); wq = 1 / (dq + .004); wq *= ((sn[jq] * n[:, None]).sum(2) > .3) + 1e-3; cv = (cv[jq] * wq[..., None]).sum(1) / wq.sum(1, keepdims=True); hol = sm(.10, .55, cv[:, 0]) * .6 + sm(.08, .5, cv[:, 1]) * .6; edge = np.exp(-(de / .006) ** 2)
    # ---------- paint ----------
    n1, n2, n3, n4 = fbm(p, 2.2, 1), fbm(p, 9, 5), fbm(p, 38, 9), noise(p, 150, 13); col = np.ones((len(p), 3), np.float32); hgt = np.zeros(len(p), np.float32); smo = np.full(len(p), .5, np.float32); up = n[:, 1]
    A_ = [(0, L[:, 2], L[:, 1], np.abs(n[:, 0]) > .42), (1, L[:, 2], np.abs(L[:, 0]), up > .42), (2, np.abs(L[:, 0]), L[:, 1], np.abs(n[:, 2]) > .5)]; line = np.full(len(p), 9., np.float32); rivet = np.full(len(p), 9., np.float32); body = (~wh) & np.isin(kd, (PAINT, WHITEP))
    for face, pts in cfg.get('gaps', []): fx, uu, vv, mk = A_[face if face < 3 else 2]; z = {3: L[:, 2] > 0, 4: L[:, 2] < 0}.get(face, True); mk = mk & body & z; line[mk] = np.minimum(line[mk], segd(uu[mk], vv[mk], pts))
    for face, pts, step in cfg.get('rivets', []):
        fx, uu, vv, mk = A_[face if face < 3 else 2]; z = {3: L[:, 2] > 0, 4: L[:, 2] < 0}.get(face, True); mk = mk & body & z; Q = []; pts = np.array(pts, float)
        for s0, s1 in zip(pts[:-1], pts[1:]): c = max(1, int(np.hypot(*(s1 - s0)) / step)); Q += [s0 + (s1 - s0) * i / c for i in range(c + 1)]
        rivet[mk] = np.minimum(rivet[mk], cKDTree(np.array(Q)).query(np.stack([uu[mk], vv[mk]], 1))[0])
    age = cfg.get('age', 1.0); drip = noise(np.stack([L[:, 0] * 1.0, L[:, 1] * .10, L[:, 2] * 1.0], 1).astype(np.float32), 34, 21); k = np.isin(kd, (PAINT, WHITEP)); grime = np.array([.42, .36, .29], np.float32)
    def soil(k, a): col[k] *= 1 - np.clip(a, 0, 1)[:, None] * (1 - grime)
    gp = np.exp(-(line / .0022) ** 4); col[k] *= (1 - .90 * gp[k])[:, None]; hgt -= .0030 * gp; hgt += .0012 * np.sqrt(np.clip(1 - (rivet / .0062) ** 2, 0, 1)); col[k] *= (1 - .32 * np.exp(-((rivet[k] - .0072) / .0020) ** 2))[:, None]
    n5 = noise(p, 330, 17); rag = .0010 + .0085 * age * np.clip(n3 * 1.5 - .45, 0, 1) ** 2 * sm(.40, .70, n2); chip = np.clip((rag - de + .0016 * (n5 - .5)) / .0012, 0, 1) * (n5 * .5 + n4 * .5 > .30)
    spot = np.clip((n5 * .55 + n4 * .6 - .93) * 22, 0, 1) * sm(.35, .0, L[:, 1] - cfg.get('low', .5)) * sm(.56, .68, n2) * (n[:, 2] > -.2); chip = np.maximum(chip, spot * .8) * k
    col[k] *= (.95 + .10 * (n1[k] - .5) + .025 * (n3[k] - .5))[:, None]; soil(k, .85 * hol[k] * (.6 + .8 * n2[k]) * age); soil(k, .35 * age * sm(.60, .95, drip[k]) * sm(.1, .7, np.abs(n[k, 0]) + np.abs(n[k, 2])) * n1[k]); soil(k, .30 * age * sm(cfg.get('low', .5) + .28, cfg.get('low', .5) - .1, L[k, 1]) * (.5 + n2[k])); col[k] = col[k] * (1 - chip[k, None]) + chip[k, None] * (np.array([.13, .125, .12]) * (.8 + .5 * n4[k, None])); hgt -= chip * .00035; hgt += k * (.00004 * n4 + .0004 * (n2 - .5)); smo[k] = (.90 - .06 * n3 - .5 * chip - .30 * hol * age - .6 * gp - .10 * sm(.6, .95, drip))[k]
    k = kd == CHROME; soil(k, .75 * hol[k] * (.4 + n2[k])); pit = np.clip((n4 * .7 + n3 * .6 - 1.02) * 9, 0, 1) * (n2 > .5); col[k] *= (1 - .45 * pit[k])[:, None] * (.97 + .06 * (n3[k] - .5))[:, None]; smo[k] = (.93 - .10 * n3 - .35 * pit - .30 * hol)[k]; hgt -= k * pit * .0001
    k = kd == STEEL; br = noise(np.stack([L[:, 0] * .15, L[:, 1], L[:, 2] * .15], 1).astype(np.float32), 420, 31); soil(k, (.95 * hol[k] + .08 * sm(.5, .9, n2[k])) * age); col[k] *= (.96 + .03 * n3[k] + .07 * (br[k] - .5))[:, None]; col[k] = col[k] * (1 - .5 * edge[k, None] * n3[k, None]) + .5 * edge[k, None] * n3[k, None]; smo[k] = (.62 - .12 * n3 + .12 * edge - .30 * hol - .06 * br)[k]; hgt += k * (.00010 * br + .0001 * n3)
    for x0, y0, z0, r0, r1 in cfg.get('discs', []): # brake discs: the pads keep them bright, with fine rings round the axle
        q = np.hypot(L[:, 1] - y0, L[:, 2] - z0); k = (kd == STEEL) & (np.abs(n[:, 0]) > .8) & (np.abs(np.abs(L[:, 0]) - x0) < .007) & (q > r0) & (q < r1); rg_ = noise(np.stack([q, q * 0, q * 0], 1).astype(np.float32), 170, 41); col[k] = (.95 + .055 * (rg_[k] - .5) + .03 * (n3[k] - .5))[:, None] * (.985, .995, 1.01); smo[k] = (.60 - .07 * rg_)[k]; hgt[k] = 0
    k = kd == RUBBER; rr_ = np.hypot(L[:, 1], L[:, 2]); wall = wh & (np.abs(n[:, 0]) > .55); dust = np.clip(.25 + .9 * (n2 - .35) + .6 * hol, 0, 1) * (.55 + .45 * wh); col[k] = np.array([.62, .60, .58]) * (.80 + .35 * n3[k] + .12 * n4[k])[:, None]; col[k] = col[k] * (1 - .55 * dust[k, None]) + .55 * dust[k, None] * np.array([1.0, .90, .76]); R_ = cfg.get('tyre', .62)
    ribs = sum(np.exp(-((rr_ - R_ * q) / .0022) ** 2) for q in (.70, .73, .90, .925)); hgt += k * (wall * (.0014 * ribs + .0012 * (np.sin(np.arctan2(L[:, 1], L[:, 2]) * 150) > 0) * ((rr_ > R_ * .945) & (rr_ < R_ * .97))) + .00025 * n4 + .0004 * n3); smo[k] = (.24 - .10 * dust + .05 * n3 + .05 * edge)[k]
    k = kd == PLASTIC; soil(k, .5 * hol[k]); col[k] *= (.86 + .16 * n3[k] + .08 * n4[k])[:, None]; col[k] = col[k] * (1 - .16 * edge[k, None]) + .16 * edge[k, None]; hgt += k * .00018 * n4; smo[k] = np.nan
    for K_, nm, bump in ((LEATHER, 'Leather', .55), (WOOD, 'Planks', .8)):
        k = kd == K_
        if not k.any(): continue
        uv = np.where(np.isin(d_[k], (0, 1))[:, None], L[k][:, [2, 1]], np.where(np.isin(d_[k], (2, 3))[:, None], L[k][:, [2, 0]], L[k][:, [0, 1]])); c, dt = photo(nm, uv[:, 0], uv[:, 1]); col[k] = np.clip(srgb(np.clip(c.mean(1, keepdims=True) * .55 + .45 * c, 0, 1.7) * .50), 0, 1) if K_ == WOOD else np.clip(srgb(c.mean(1, keepdims=True) * .50), 0, 1)
        soil(k, .8 * hol[k]); col[k] *= (.92 + .16 * (n2[k] - .5))[:, None]; col[k] = col[k] + (1 - col[k]) * .22 * (edge[k] * n3[k])[:, None]; smo[k] = np.clip(dt[:, 2] + (.10 if K_ == LEATHER else .12), 0, .72) - .2 * hol[k]; hgt[k] += (c.mean(1) - 1) * .0011 * bump
    k = kd == WEAVE # basket: rows of reed, each wrapped with slanting strips
    if k.any():
        row = L[k, 1] / (.98 / 13); ri = np.floor(row); f = row - ri; u_ = np.arctan2(L[k, 0], L[k, 2]) * 1.62 / .040 + .5 * f + .37 * ri; si = np.floor(u_); t_ = u_ - si; strip = np.sin(np.pi * t_) ** .6; own = noise(np.stack([si * .731, ri * .917, si * 0], 1).astype(np.float32), 1.0, 51)
        fib = noise(np.stack([u_ * .040, row * .004, u_ * 0], 1).astype(np.float32), 900, 53); groove = np.exp(-(np.minimum(f, 1 - f) / .07) ** 2); col[k] = (.66 + .34 * own + .10 * (fib - .5))[:, None] * (1 - .42 * (1 - strip) - .45 * groove)[:, None] * np.array([1, .98, .94]); soil(k, .35 * hol[k] + .22 * sm(.35, .05, L[k, 1])); hgt[k] += .0016 * strip - .0016 * groove + .0002 * fib; smo[k] = .20 + .10 * strip
    k = kd == LAMP; hgt += k * .0009 * np.abs(np.sin(L[:, 0] * 260)) * cfg.get('ribbed', 1); smo[k] = .92; soil(k, .5 * hol[k])
    # ---------- picture files ----------
    mean = {PAINT: 1, WHITEP: 1, CHROME: 1, STEEL: .82, RUBBER: .62, LEATHER: .735, WOOD: .735, PLASTIC: .88, LAMP: 1, WEAVE: .72}
    C, HH, MM, DN = np.full((S, S, 3), .93, np.float32), np.zeros((S, S), np.float32), np.full((S, S), .5, np.float32), np.full((S, S), px, np.float32); C[yy, xx] = np.clip(col, 0, 1); HH[yy, xx] = hgt; base_s = np.zeros(ns)
    sv = [M['hi'][1][F[src[i]]['si']]['col'][M['hi'][1][F[src[i]]['si']]['idx'][fi[i], 0], 3] / 255. for i in R0]; base_s[:] = sv; smo = np.where(np.isnan(smo), np.clip(base_s[t] * (.80 + .4 * n3) - .15 * hol, .06, .9), smo); MM[yy, xx] = np.clip(smo, .04, .96); DN[yy, xx] = den[lab[t]]
    gx, gy = np.zeros_like(HH), np.zeros_like(HH); gx[:, 1:-1] = (HH[:, 2:] - HH[:, :-2]) / 2; gy[1:-1] = (HH[2:] - HH[:-2]) / 2; v_ = I >= 0; ex = np.zeros_like(v_); ex[1:-1, 1:-1] = v_[1:-1, 2:] & v_[1:-1, :-2] & v_[2:, 1:-1] & v_[:-2, 1:-1]; gx *= ex; gy *= ex; nx, ny = -gx * DN, gy * DN; l = np.sqrt(nx * nx + ny * ny + 1); u8 = lambda a: (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8); jq_ = [1, 91, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]
    cv2.imwrite(RES + f'CRReal/Machine_{name}_real_Skin.jpg', u8(C)[..., ::-1], jq_); cv2.imwrite(RES + f'CRReal/Machine_{name}_real_SkinN.jpg', cv2.resize(u8(np.dstack([MM, ny / l * .5 + .5, nx / l * .5 + .5])), (1024, 1024), interpolation=cv2.INTER_AREA) if cfg.get('halfN') else u8(np.dstack([MM, ny / l * .5 + .5, nx / l * .5 + .5])), jq_)
    # ---------- models: every face takes the chart of its own or of its nearest partner ----------
    ch = np.full(len(P), -1); dd_ = D.copy(); ch[R0] = lab; rest = np.where(~ref)[0]; best, _ = lookup(rest, R0); back = np.full(len(P), -1); back[R0] = lab; ch[rest] = back[best]; dd_[rest] = D[best]
    UVA = np.stack([uvof(ch, PM[:, i], dd_) for i in range(3)], 1); UVA = np.clip(UVA, off[ch][:, None] - 3, None); stat = {}
    for q in ('hi', 'lo'):
        nodes, secs = M[q]
        for i, x in enumerate(F):
            if x['q'] != q: continue
            s = secs[x['si']]; w = src == i; c, uv, idx = ch[w], UVA[w] / S, s['idx']; kk = K[w]; ky = np.stack([idx.reshape(-1), np.repeat(c, 3)], 1); un, first, inv = np.unique(ky, axis=0, return_index=True, return_inverse=True); vi = un[:, 0]; g_ = s['col'][vi].copy(); b = lin(g_[:, :3] / 255.); mk = np.array([lin(np.array(mean[a])) for a in range(10)])[np.repeat(kk, 3)[first]][:, None]; g_[:, :3] = np.clip(srgb(b / mk), 0, 1) * 255
            s.update(pos=s['pos'][vi], nor=s['nor'][vi], ext=s['ext'][vi], col=g_, uv=np.stack([uv.reshape(-1, 2)[first][:, 0], 1 - uv.reshape(-1, 2)[first][:, 1]], 1), surf=np.tile(np.array([255, 255], np.uint8), (len(vi), 1)), idx=inv.reshape(-1, 3))
        for s in secs:
            if s['glass']: s['uv'] = np.zeros((len(s['pos']), 2)); s['surf'] = np.zeros((len(s['pos']), 2), np.uint8)
        write(RES + f'Crafted/Machine_{name}_real_{q}.bytes', nodes, secs); stat[q] = (sum(len(s['idx']) for s in secs), sum(len(s['pos']) for s in secs))
    return name, f'{px:.0f} px/m, {nc} charts, fill {(dist_ == 0).mean():.2f}, tris/verts {stat}, kinds {np.bincount(kr, minlength=10).tolist()}'
if __name__ == '__main__':
    with ProcessPoolExecutor(4) as ex:
        for r in ex.map(build, sys.argv[1:]): print(*r)
