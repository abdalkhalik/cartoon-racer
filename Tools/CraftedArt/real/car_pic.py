# python car_pic.py   paints Machine_roadster_real_Skin.jpg (colour) and _SkinN.jpg (normal x, y, smoothness)
import cv2, numpy as np, os
S, PX = 2048, 430; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Resources/CRReal'); rng = np.random.default_rng(4)
C = np.ones((S, S, 3), np.float32); H = np.zeros((S, S), np.float32); M = np.full((S, S), .90, np.float32) # colour (sRGB), height in metres, smoothness
def noise(w, h, cell, seed): r = np.random.default_rng(seed); g = r.random((int(h / cell) + 3, int(w / cell) + 3)).astype(np.float32); return cv2.resize(g, None, fx=cell, fy=cell, interpolation=cv2.INTER_CUBIC)[:h, :w]
def dist(mask): return cv2.distanceTransform((mask == 0).astype(np.uint8), cv2.DIST_L2, 5)
AA = 8
def lines(polys, closed=False): # distance in pixels to a set of polylines
    m = np.zeros((S, S), np.uint8)
    for p in polys: cv2.polylines(m, [np.round(np.array(p) * AA).astype(np.int32)], closed, 255, 1, cv2.LINE_8, 3)
    return dist(m)
sd = lambda z, y: (20 + (z + 2.3) * PX, 20 + (1.5 - y) * PX); tp = lambda z, x: (20 + (z + 2.3) * PX, 590 + abs(x) * PX)
def soft(q, n=3):
    q = [np.array(v, float) for v in q]
    for _ in range(n): q = [q[0]] + [v for a, b in zip(q[:-1], q[1:]) for v in (a * .75 + b * .25, a * .25 + b * .75)] + [q[-1]]
    return q
def rr(p0, p1, r, f, n=8): # rounded rectangle in body metres
    (a, b), (c, d) = p0, p1; o = []
    for cx, cy, t in ((c - r, d - r, 0), (a + r, d - r, 90), (a + r, b + r, 180), (c - r, b + r, 270)): o += [f(cx + r * np.cos(np.radians(t + 90 * i / n)), cy + r * np.sin(np.radians(t + 90 * i / n))) for i in range(n + 1)]
    return o + [o[0]]
gaps = [rr((-.70, .47), (.36, 1.30), .07, sd), [sd(-2.3, .425), sd(2.2, .425)], [sd(.62, .5), sd(.62, 1.0)], [sd(-1.0, .5), sd(-1.02, 1.2)]]
gaps += [soft([tp(.60, 0), tp(.60, .20), tp(.56, .47), tp(.70, .49), tp(1.60, .45), tp(1.90, .36), tp(2.00, .18), tp(2.00, 0)]), soft([tp(-1.62, 0), tp(-1.62, .20), tp(-1.64, .29), tp(-2.00, .25), tp(-2.08, .12), tp(-2.08, 0)])]
d = lines(gaps); H -= .0030 * np.exp(-(d / 1.25) ** 4); C *= (1 - .88 * np.exp(-(d / 1.15) ** 4))[..., None]; M -= .6 * np.exp(-(d / 1.4) ** 2); C *= (1 - .10 * np.exp(-(d / 6) ** 2))[..., None]
riv = [sd(z, .46) for z in np.arange(-.9, .75, .075)] + [sd(z, .39) for z in np.arange(-.9, .75, .075)] + [tp(z, .50 + .012) for z in np.arange(.66, 1.55, .09)] + [tp(z, .06 + .0) for z in ()]
yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
for x, y in riv: s = (slice(int(y) - 6, int(y) + 7), slice(int(x) - 6, int(x) + 7)); r = np.hypot(xx[s] - x, yy[s] - y); H[s] += .0016 * np.sqrt(np.clip(1 - (r / 2.6) ** 2, 0, 1)); C[s] *= (1 - .35 * np.exp(-((r - 3.2) / 1.0) ** 2))[..., None]
for i in range(8): # louvres across the bonnet sides
    x, y = tp(.74 + i * .078, .33); s = (slice(int(y) - 44, int(y) + 45), slice(int(x) - 14, int(x) + 15)); u = (xx[s] - x) / 10; v = (yy[s] - y) / 40; e = np.clip(1 - np.maximum(np.abs(u), np.abs(v)) ** 6, 0, 1); H[s] += .0070 * e * np.clip((1 - u) / 2, 0, 1); k = np.exp(-((u + .95) / .28) ** 2) * (np.abs(v) < .93); C[s] *= (1 - .88 * k)[..., None]; M[s] -= .6 * k
# hand beaten metal, tiny paint texture, stone chips near the front and low down
body = np.zeros((S, S), np.float32); body[0:1110, :2040] = 1; H += body * ((noise(S, S, 90, 1) - .5) * .0006 + (noise(S, S, 34, 2) - .5) * .00015); C *= (1 + body * (noise(S, S, 60, 3) - .5) * .07 + body * (noise(S, S, 7, 4) - .5) * .03)[..., None]
P = []
for _ in range(150):
    z = 2.15 - abs(rng.normal()) * .30; P.append(sd(z, rng.uniform(.40, 1.0)) if rng.random() < .5 else tp(z if z < 1.85 else rng.uniform(1.2, 1.85), rng.uniform(0, 1.1)))
for _ in range(80): P.append(sd(rng.uniform(-1.05, .6), .42 + abs(rng.normal()) * .07))
for x, y in P: r = rng.uniform(.28, .70); cv2.ellipse(C, (int(x * 8), int(y * 8)), (int(r * 8), int(r * 8 * rng.uniform(.5, 1))), rng.uniform(0, 180), 0, 360, (.30, .30, .31) if rng.random() < .6 else (.46, .43, .41), -1, cv2.LINE_AA, 3); M[int(y), int(x)] = .4
# tyre wall: ribs, raised letters, dusty
cx, cy, rad = 330, 1440, 300; s = (slice(cy - 305, cy + 306), slice(cx - 305, cx + 306)); r = np.hypot(xx[s] - cx, yy[s] - cy) / rad * .62; a = np.arctan2(yy[s] - cy, xx[s] - cx); col = np.full(r.shape + (3,), .165, np.float32) * np.array([1.0, .985, .96], np.float32); h = np.zeros_like(r)
for q in (.450, .462, .566, .574, .582): h += .0014 * np.exp(-((r - q) / .0022) ** 2)
h += .0012 * (np.sin(a * 150) > 0) * ((r > .588) & (r < .604)); txt = np.zeros((90, 1884), np.uint8)
for k, t in enumerate(['SPORT  6.00 - 16', 'TUBE TYPE', 'SPORT  6.00 - 16', 'TUBE TYPE']): (w, _), _b = cv2.getTextSize(t, cv2.FONT_HERSHEY_DUPLEX, 1.55, 4); cv2.putText(txt, t, (int((k + .5) * 471 - w / 2), 66), cv2.FONT_HERSHEY_DUPLEX, 1.55, 255, 4, cv2.LINE_AA)
tx = cv2.remap(cv2.GaussianBlur(txt, (0, 0), 1.0), ((a / (2 * np.pi) + .5) * 1884).astype(np.float32), ((.556 - r) / .066 * 90).astype(np.float32), cv2.INTER_LINEAR, borderValue=0).astype(np.float32) / 255; h += tx * .0016; col *= (1 + tx * .30 + (noise(611, 611, 40, 5) - .5) * .30 + (noise(611, 611, 6, 6) - .5) * .16)[..., None]; col += (np.array([.42, .36, .28], np.float32) * (np.clip((r - .575) / .05, 0, 1) * .30 + .05)[..., None]) * noise(611, 611, 24, 7)[..., None]; k = (r < .632); C[s][k] = col[k]; H[s][k] = h[k]; M[s][k] = .30 + tx[k] * .12
# tread: ribs with sipes, polished centre with road dust in the grooves
x0, y0, w, hh = 680, 1130, 500, 480; s = (slice(y0 - 8, y0 + hh + 8), slice(x0 - 8, x0 + w + 8)); v = (yy[s] - y0) / hh * .31 - .155; u = (xx[s] - x0) / w * .325; g = np.zeros_like(u)
for q in (-.078, -.038, 0, .038, .078): zz = q + .0055 * (2 / np.pi) * np.arcsin(np.sin(u * 2 * np.pi / .0325)); g = np.maximum(g, np.exp(-((v - zz) / .0040) ** 4))
sip = np.exp(-(((u + .35 * np.abs(v)) % .01625 - .008) / .0011) ** 4) * (np.abs(v) > .082); g = np.maximum(g, sip * .9); H[s] = -g * .0060; C[s] = (np.array([.185, .180, .172], np.float32) * (1 + (noise(w + 16, hh + 16, 5, 8) - .5) * .25)[..., None]) * (1 - .55 * g)[..., None] + (g * .06)[..., None] * np.array([1, .85, .65], np.float32); M[s] = .34 - g * .25
# number disc, brushed on by hand and a little scratched
cx, cy, rad = 1420, 1330, 195; s = (slice(cy - 200, cy + 201), slice(cx - 200, cx + 201)); d4 = np.zeros((401, 401), np.uint8)
for a, b in (((235, 72), (92, 246)), ((92, 246), (312, 246)), ((235, 72), (235, 330))): cv2.line(d4, a, b, 255, 40, cv2.LINE_AA)
d4 = cv2.GaussianBlur(d4, (0, 0), 1.2).astype(np.float32) / 255; n = noise(401, 401, 9, 9); scr = np.clip((noise(401, 401, 5, 10) * .6 + noise(401, 401, 26, 11) * .5 - .80) * 9, 0, 1); col = np.array([.905, .885, .835], np.float32) * (1 + (n - .5) * .06)[..., None]; col = col * (1 - d4[..., None]) + np.array([.055, .055, .06], np.float32) * d4[..., None]; col = col * (1 - .75 * scr[..., None]) + np.array([.42, .16, .13], np.float32) * .75 * scr[..., None]; C[s] = col; H[s] = d4 * .0002; M[s] = .74 - scr * .3
# dials
for i, (cx, cy) in enumerate(((1330, 1670), (1540, 1670), (1750, 1670))):
    cv2.circle(C, (cx, cy), 100, (.055, .055, .06), -1, cv2.LINE_AA); H[cy - 100:cy + 101, cx - 100:cx + 101] = 0; M[cy - 100:cy + 101, cx - 100:cx + 101] = .8
    for k in range(41): t = np.radians(135 + 270 * k / 40); big = k % 5 == 0; p = lambda r: (int((cx + r * np.cos(t)) * 8), int((cy + r * np.sin(t)) * 8)); cv2.line(C, p(88), p(70 if big else 79), (.88, .85, .76), 3 if big else 1, cv2.LINE_AA, 3)
    for k in range(9): t = np.radians(135 + 270 * k / 8); lab = str(k * (20 if i == 0 else 1 if i == 1 else 5)); (w, h_), _ = cv2.getTextSize(lab, cv2.FONT_HERSHEY_SIMPLEX, .42, 1); cv2.putText(C, lab, (int(cx + 55 * np.cos(t) - w / 2), int(cy + 55 * np.sin(t) + h_ / 2)), cv2.FONT_HERSHEY_SIMPLEX, .42, (.88, .85, .76), 1, cv2.LINE_AA)
    t = np.radians(135 + 270 * (.12, .20, .55)[i]); cv2.line(C, (int(cx - 16 * np.cos(t)), int(cy - 16 * np.sin(t))), (int(cx + 74 * np.cos(t)), int(cy + 74 * np.sin(t))), (.93, .45, .18), 3, cv2.LINE_AA); cv2.circle(C, (cx, cy), 8, (.3, .3, .3), -1, cv2.LINE_AA)
# Unity's axes are left-handed, so everything with letters or digits is stored mirrored and reads right in the game (it looks mirrored in view.html)
for x0_, x1_, y0_, y1_ in ((25, 636, 1135, 1746), (1220, 1621, 1130, 1531), (1230, 1431, 1570, 1771), (1440, 1641, 1570, 1771), (1650, 1851, 1570, 1771)):
    for A in (C, H, M): A[y0_:y1_, x0_:x1_] = A[y0_:y1_, x0_:x1_][:, ::-1].copy()
gx = cv2.Sobel(H, cv2.CV_32F, 1, 0, ksize=3) / 8; gy = cv2.Sobel(H, cv2.CV_32F, 0, 1, ksize=3) / 8; sc = np.full((S, S), PX, np.float32); sc[1120:1750, 0:640] = 300 / .62; sc[1120:1640, 660:1200] = 1540; nx, ny = -gx * sc, gy * sc; l = np.sqrt(nx * nx + ny * ny + 1); u8 = lambda a: np.clip(np.round(a * 255), 0, 255).astype(np.uint8); q = [1, 94, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]
cv2.imwrite(os.path.join(OUT, 'Machine_roadster_real_Skin.jpg'), u8(np.clip(C, 0, 1))[..., ::-1], q); cv2.imwrite(os.path.join(OUT, 'Machine_roadster_real_SkinN.jpg'), u8(np.dstack([np.clip(M, 0, 1), ny / l * .5 + .5, nx / l * .5 + .5])), q); print('ok', H.min(), H.max())
