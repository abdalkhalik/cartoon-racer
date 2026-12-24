"""Land seen from the air for the two sky levels, drawn by this script (no photos, no AI pictures).

python below.py valley <out.jpg>   fields, hedges, lanes, a river, woods and hamlets, 1240 m wide, tiles by mirroring
python below.py works  <out.jpg>   works seen from above: halls with ridged roofs, tanks, yards, rails, a canal
"""
import sys, numpy as np, cv2
N = 2048; M = 1240.0 / N                      # metres per pixel
R = np.random.default_rng(11)


def noise(cells, seed, octaves=4):
    r = np.random.default_rng(seed); out = np.zeros((N, N), np.float32); a = 1.0; s = 0
    for o in range(octaves):
        c = cells * 2 ** o
        if c > N: break
        g = r.random((c + 3, c + 3), np.float32)
        big = cv2.resize(g, None, fx=N / c, fy=N / c, interpolation=cv2.INTER_CUBIC)[:N, :N]
        out += big * a; s += a; a *= .5
    return out / s


def split(x0, y0, x1, y1, small, large, out, r):
    w, h = x1 - x0, y1 - y0
    if max(w, h) < large and (w * h < small * small * 1.6 or r.random() < .22): out.append((x0, y0, x1, y1)); return
    if min(w, h) < small * .55: out.append((x0, y0, x1, y1)); return
    t = r.uniform(.30, .70)
    if w > h * r.uniform(.8, 1.25): c = x0 + w * t; split(x0, y0, c, y1, small, large, out, r); split(c, y0, x1, y1, small, large, out, r)
    else: c = y0 + h * t; split(x0, y0, x1, c, small, large, out, r); split(x0, c, x1, y1, small, large, out, r)


def warp(img, dx, dy, interp=cv2.INTER_LINEAR):
    y, x = np.mgrid[0:N, 0:N].astype(np.float32)
    return cv2.remap(img, x + dx, y + dy, interp, borderMode=cv2.BORDER_REFLECT)


def shade(col, height, strength=1.0, sun=(-.62, -.45), k=2.2):
    """Sun from the upper left: lit and dark slopes plus short cast shadows of a height map in metres."""
    gx = cv2.Sobel(height, cv2.CV_32F, 1, 0, ksize=3) / 8 / M; gy = cv2.Sobel(height, cv2.CV_32F, 0, 1, ksize=3) / 8 / M
    li = np.clip(1 - (gx * sun[0] + gy * sun[1]) * -.55 * strength, .45, 1.45)
    sh = np.zeros_like(height)
    for i in range(1, 9):
        d = i * 1.4 / M * .5
        m = np.float32([[1, 0, -sun[0] * d], [0, 1, -sun[1] * d]])
        sh = np.maximum(sh, cv2.warpAffine(height, m, (N, N), borderMode=cv2.BORDER_REFLECT) - i * 1.4 * .5 * k * .5 - height)
    s = 1 - .52 * np.clip(sh / 1.2, 0, 1)
    return col * (li * s)[..., None]


def valley():
    big = N + 400; parts = []; split(0, 0, big, big, 95, 250, parts, R)
    base = np.zeros((big, big, 3), np.float32); edge = np.zeros((big, big), np.float32); tall = np.zeros((big, big), np.float32)
    pal = np.array([[92, 112, 62], [112, 128, 70], [78, 98, 56], [150, 140, 86], [168, 152, 98], [104, 118, 64], [126, 104, 76], [120, 132, 82], [86, 106, 60]], np.float32)
    yy, xx = np.mgrid[0:big, 0:big].astype(np.float32)
    for (x0, y0, x1, y1) in parts:
        a, b, c, d = int(x0), int(y0), int(x1), int(y1); k = R.integers(len(pal)); col = pal[k] * R.uniform(.90, 1.10)
        lane = xx[b:d, a:c] if R.random() < .5 else yy[b:d, a:c]
        w = R.uniform(5, 11); rows = .035 * np.sin(lane * 6.283 / w) + (.05 * np.sign(np.sin(lane * 6.283 / R.uniform(38, 90))) if R.random() < .35 else 0)
        base[b:d, a:c] = col * (1 + rows[..., None] if isinstance(rows, np.ndarray) else 1)
        kind = R.random()                                     # hedge, bare edge or lane on two sides
        t = 3 if kind < .62 else 2
        v = 1.0 if kind < .62 else .35
        edge[b:b + t, a:c] = np.maximum(edge[b:b + t, a:c], v); edge[b:d, a:a + t] = np.maximum(edge[b:d, a:a + t], v)
    lanes = np.zeros((big, big), np.uint8)
    for (x0, y0, x1, y1) in parts:
        if max(x1 - x0, y1 - y0) > 190 and R.random() < .55: cv2.line(lanes, (int(x0), int(y0)), (int(x1), int(y0)), 255, 4)
        if max(x1 - x0, y1 - y0) > 190 and R.random() < .40: cv2.line(lanes, (int(x0), int(y0)), (int(x0), int(y1)), 255, 4)
    ang = np.deg2rad(17); y, x = np.mgrid[0:N, 0:N].astype(np.float32); cx = x - N / 2; cy = y - N / 2
    wx = (noise(3, 1, 2) - .5) * 330 + (noise(9, 2, 2) - .5) * 60; wy = (noise(3, 3, 2) - .5) * 330 + (noise(9, 4, 2) - .5) * 60
    mx = (cx * np.cos(ang) - cy * np.sin(ang)) * .80 + big / 2 + wx; my = (cx * np.sin(ang) + cy * np.cos(ang)) * .80 + big / 2 + wy
    mx, my = mx.astype(np.float32), my.astype(np.float32)
    f = lambda i: cv2.remap(i, mx, my, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)
    col = f(base); hedge = f(edge); lane = f(lanes.astype(np.float32) / 255)
    fine = noise(256, 5, 3); mid = noise(24, 6, 4); col *= (0.86 + .28 * mid)[..., None] * (.90 + .20 * fine)[..., None]
    gaps = noise(90, 7, 2); hedge = np.clip(hedge * 1.5, 0, 1) * (gaps > .44)
    col = col * (1 - .75 * hedge[..., None]) + np.array([58, 74, 42]) * .75 * hedge[..., None]
    height = hedge * 2.6 * (.6 + .8 * fine)
    lane = np.clip(lane * 1.4, 0, 1) * (1 - hedge * .4); col = col * (1 - .7 * lane[..., None]) + np.array([176, 160, 128]) * .7 * lane[..., None]
    # woods
    wmask = np.clip((noise(6, 8, 4) - .585) * 26, 0, 1); trees = noise(200, 9, 2); wm = np.clip(wmask * 1.6 - (1 - trees) * .9, 0, 1)
    single = (noise(170, 10, 1) > .845).astype(np.float32) * (noise(12, 12, 2) > .45); single = cv2.GaussianBlur(single, (0, 0), 1.1)
    tm = np.clip(wm + np.clip(single * 2, 0, 1), 0, 1)
    tcol = np.array([64, 84, 44]) * (.62 + .75 * trees)[..., None]; col = col * (1 - tm[..., None]) + tcol * tm[..., None]
    height = np.maximum(height, tm * (5 + 7 * trees))
    # river with sandy banks
    t = np.linspace(-.1, 1.1, 260); px = N * (.50 + .13 * np.sin(t * 7.1) + .09 * np.sin(t * 13.7 + 1) + (t - .5) * .42); py = t * N
    line = np.zeros((N, N), np.uint8); cv2.polylines(line, [np.stack([px, py], 1).astype(np.int32)], False, 255, 2)
    dist = cv2.distanceTransform(255 - line, cv2.DIST_L2, 5) * M + (noise(30, 13, 3) - .5) * 9
    bank = np.clip((17 - dist) / 3, 0, 1); riv = np.clip((12.5 - dist) / 1.6, 0, 1)
    col = col * (1 - bank[..., None]) + np.array([158, 146, 112]) * bank[..., None]; height *= 1 - bank
    col = col * (1 - riv[..., None]) + (np.array([92, 124, 142]) * (.86 + .3 * mid)[..., None]) * riv[..., None]
    # hamlets along lanes
    roofs = [(150, 84, 62), (128, 74, 58), (120, 112, 104), (166, 146, 104)]
    for v in range(13):
        for _ in range(60):
            hx, hy = R.uniform(.05, .95, 2) * N
            if dist[int(hy), int(hx)] > 34 and wmask[int(hy), int(hx)] < .1: break
        a0 = R.uniform(0, np.pi)
        for h in range(R.integers(6, 15)):
            q = R.normal(0, 26, 2); ctr = (hx + q[0] * np.cos(a0) * 1.7 - q[1] * np.sin(a0) * .6, hy + q[0] * np.sin(a0) * 1.7 + q[1] * np.cos(a0) * .6)
            sz = (R.uniform(13, 24), R.uniform(9, 13)); an = np.rad2deg(a0) + R.choice([0, 90]) + R.uniform(-8, 8)
            box = cv2.boxPoints((ctr, sz, an)).astype(np.int32); c = np.array(roofs[R.integers(4)]) * R.uniform(.9, 1.1)
            m = np.zeros((N, N), np.uint8); x0, y0 = np.maximum(box.min(0) - 2, 0); x1, y1 = box.max(0) + 3
            sub = m[y0:y1, x0:x1]; cv2.fillPoly(sub, [box - [x0, y0]], 255); s = sub > 0
            if not s.any(): continue
            Y, X = np.mgrid[y0:y0 + sub.shape[0], x0:x0 + sub.shape[1]]; n = (X - ctr[0]) * -np.sin(np.deg2rad(an)) + (Y - ctr[1]) * np.cos(np.deg2rad(an))
            col[y0:y1, x0:x1][s] = (c * np.where(n > 0, .74, 1.12)[..., None])[s]; height[y0:y1, x0:x1][s] = 6
    return shade(col, cv2.GaussianBlur(height, (0, 0), .7))


def works():
    big = N; parts = []; split(0, 0, big, big, 190, 420, parts, R)
    con = np.array([118, 114, 106], np.float32); col = np.tile(con, (N, N, 1)).astype(np.float32); height = np.zeros((N, N), np.float32)
    col *= (.82 + .36 * noise(20, 21, 5))[..., None]
    roofs = np.array([[126, 122, 116], [146, 142, 134], [118, 78, 62], [92, 112, 116], [104, 100, 98], [138, 118, 92], [84, 92, 98]], np.float32)
    dirt = noise(40, 22, 5)
    for (x0, y0, x1, y1) in parts:
        g = 15; a, b, c, d = int(x0 + g), int(y0 + g), int(x1 - g), int(y1 - g)
        if c - a < 60 or d - b < 60: continue
        col[b:d, a:c] = col[b:d, a:c] * R.uniform(.80, 1.10)
        if R.random() < .16:                                   # tank yard
            s = R.uniform(34, 54)
            for tx in np.arange(a + s, c - s * .6, s * 1.5):
                for ty in np.arange(b + s, d - s * .6, s * 1.5):
                    rr = int(s * .55); cv2.circle(height, (int(tx), int(ty)), rr, 11, -1); cc = R.uniform(150, 186) * np.array([1, .98, .94]); cv2.circle(col, (int(tx), int(ty)), rr, cc.tolist(), -1)
                    cv2.circle(col, (int(tx), int(ty)), int(rr * .82), (cc * .90).tolist(), 2); cv2.circle(col, (int(tx), int(ty)), 4, (cc * .7).tolist(), -1)
            continue
        inner = []; split(a, b, c, d, 95, 260, inner, R)
        for (p, q, r, s) in inner:
            p, q, r, s = int(p + 5), int(q + 5), int(r - 5), int(s - 5)
            if r - p < 24 or s - q < 24: continue
            k = R.random()
            if k < .16:                                        # yard with containers
                for _ in range(int((r - p) * (s - q) / 900)):
                    u, v = R.integers(p, max(p + 1, r - 20)), R.integers(q, max(q + 1, s - 8)); cc = np.array([[138, 82, 66], [84, 102, 116], [146, 130, 92], [104, 114, 98], [146, 144, 138]][R.integers(5)], np.float32)
                    w, h = (20, 7) if R.random() < .7 else (7, 20); col[v:v + h, u:u + w] = cc * R.uniform(.8, 1.05); height[v:v + h, u:u + w] = 2.8
                continue
            hh = R.uniform(7, 15); cc = roofs[R.integers(len(roofs))] * R.uniform(.88, 1.10); H, W = s - q, r - p; Y, X = np.mgrid[0:H, 0:W].astype(np.float32)
            along = X if W > H else Y; bay = R.uniform(17, 30); ph = (along % bay) / bay
            if R.random() < .5: sh = np.where(ph < .72, 1.05 - .16 * ph, .62); z = hh + np.where(ph < .72, ph * 3, 2.2 * (1 - ph) / .28)   # saw-tooth hall, glass on the steep side
            else: sh = 1.08 - .30 * (np.abs(ph - .5) * 2) ** 2; z = hh + 2.2 * (1 - np.abs(ph - .5) * 2)
            img = cc * sh[..., None] * (.80 + .40 * dirt[q:s, p:r])[..., None] * (1 + .03 * np.sin((Y if W > H else X) * 2.1))[..., None]
            glass = (ph > .74) & (ph < .97); img[glass] = img[glass] * .35 + np.array([116, 138, 148]) * .62
            col[q:s, p:r] = img; height[q:s, p:r] = z
            for _ in range(int(W * H / 5200) + 1):             # vents and small plant rooms
                u, v = R.integers(4, max(5, W - 14)), R.integers(4, max(5, H - 14)); e = R.integers(5, 11); col[q + v:q + v + e, p + u:p + u + e] = np.array([150, 148, 142]) * R.uniform(.7, 1.1); height[q + v:q + v + e, p + u:p + u + e] = hh + 4.5
    trees = noise(200, 29, 2); tm = np.clip((noise(10, 27, 3) - .60) * 20, 0, 1) * (height < .5) * np.clip(trees * 2.4 - .9, 0, 1)
    col = col * (1 - tm[..., None]) + np.array([72, 86, 52]) * (.6 + .8 * trees)[..., None] * tm[..., None]; height = np.maximum(height, tm * 7)
    for off in (0, 9, 24, 33):                                 # rails
        pts = np.stack([N * .27 + off + 90 * np.sin(np.linspace(0, 5, 200)), np.linspace(-10, N + 10, 200)], 1).astype(np.int32)
        if off == 0:
            m = np.zeros((N, N), np.uint8); cv2.polylines(m, [pts + [16, 0]], False, 255, 62); s = m > 0; col[s] = np.array([98, 90, 82]) * (.8 + .4 * dirt[s])[..., None]; height[s] = 0
        cv2.polylines(col, [pts], False, (66, 60, 56), 2)
    pts = np.stack([np.linspace(-10, N + 10, 200), N * .66 + 120 * np.sin(np.linspace(1, 5, 200))], 1).astype(np.int32)
    for w, c in ((78, (132, 126, 116)), (58, (74, 92, 98))):
        m = np.zeros((N, N), np.uint8); cv2.polylines(m, [pts], False, 255, w); s = m > 0; col[s] = np.array(c) * (.86 + .28 * dirt[s])[..., None]; height[s] = 0
    return shade(col, cv2.GaussianBlur(height, (0, 0), .7), .8)


if __name__ == '__main__':
    img = {'valley': valley, 'works': works}[sys.argv[1]]()
    cv2.imwrite(sys.argv[2], np.clip(img, 0, 255).astype(np.uint8)[..., ::-1], [cv2.IMWRITE_JPEG_QUALITY, 92])
