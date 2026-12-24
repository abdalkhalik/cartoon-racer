"""Clouds, smoke puffs and water spray for the real look, computed as small volumes (no photos, no AI pictures).

python puffs.py clouds <out.png>   2048x2048: rows 0-2 two wide clouds each (1024x512), row 3 four towers (512x512).
                                   R = sun light, G = sky light, B = light from behind (bright rim), A = cover
python puffs.py puffs  <out.png>   1024x1024: rows 0-1 eight dust and smoke puffs, row 2 four water splashes,
                                   row 3 four drop bursts (256x256 each), RGB = shade, A = cover
"""
import sys, numpy as np, cv2
from concurrent.futures import ProcessPoolExecutor
from scipy.ndimage import map_coordinates, gaussian_filter
from scipy.spatial import cKDTree


def worley(n, cells, seed):
    """Tileable billow noise: 1 at cell centres, 0 far away."""
    r = np.random.default_rng(seed)
    g = np.stack(np.meshgrid(*[np.arange(cells)] * 3, indexing='ij'), -1).reshape(-1, 3)
    p = (g + r.random(g.shape)) / cells
    t = cKDTree(p, boxsize=1.0000001)
    c = (np.stack(np.meshgrid(*[np.arange(n)] * 3, indexing='ij'), -1).reshape(-1, 3) + .5) / n
    d, _ = t.query(c, workers=1)
    d = d.reshape(n, n, n) * cells
    return np.clip(1 - d, 0, 1).astype(np.float32)


def sample(noise, x, y, z, scale, off):
    n = noise.shape[0]
    c = [((q * scale + o) % 1.0) * n for q, o in zip((x, y, z), off)]
    return map_coordinates(noise, c, order=1, mode='grid-wrap', prefilter=False).astype(np.float32)


def march(dens, sigma, light, step):
    """Sun light, sky light, back light and cover of a density block [y down, x, z away from the eye]."""
    ny, nx, nz = dens.shape
    lx, ly, lz = light                       # towards the sun; ly up, lz towards the eye
    tau = np.zeros((nx, nz), np.float32); sun = np.zeros_like(dens)
    sx, sz = -lx / ly, lz / ly               # shift per row while walking down
    X, Z = np.meshgrid(np.arange(nx, dtype=np.float32), np.arange(nz, dtype=np.float32), indexing='ij')
    for j in range(ny):                      # from the top row down
        tau = cv2.remap(tau, Z + sz * -1.0 * -1.0, X - sx, cv2.INTER_LINEAR, borderValue=0) + dens[j] * step * sigma / ly
        sun[j] = tau
    # two terms: straight light and softer, many times scattered light
    s = 0.40 * np.exp(-sun * .8) + 0.32 * np.exp(-sun * 0.16) + 0.28 * np.exp(-sun * 0.035)
    s *= 1 - 0.30 * np.exp(-dens * 5.0)      # thin edges scatter less towards the eye
    up = np.cumsum(dens, 0) * step * sigma
    dn = np.cumsum(dens[::-1], 0)[::-1] * step * sigma
    sky = 0.45 * np.exp(-up * 0.10) + 0.25 * np.exp(-up * 0.02) + 0.30 * np.exp(-dn * 0.12)
    back = np.cumsum(dens[:, :, ::-1], 2)[:, :, ::-1] * step * sigma
    bk = np.exp(-back * 0.55)
    a = np.exp(-np.cumsum(dens, 2) * step * sigma)
    t0 = np.concatenate([np.ones((ny, nx, 1), np.float32), a[:, :, :-1]], 2)
    w = t0 - a
    A = w.sum(2); e = np.maximum(A, 1e-4)
    return (s * w).sum(2) / e, (sky * w).sum(2) / e, (bk * w).sum(2) / e, A


def cloud(job):
    seed, w, h, tower = job
    r = np.random.default_rng(seed); W1 = worley(96, 5, 7); W2 = worley(96, 9, 8)
    q = 2; nx, ny = w // q, h // q; nz = int(ny * .72)
    asp = nx / ny
    y, x, z = np.meshgrid(np.linspace(1, 0, ny, dtype=np.float32), np.linspace(-asp / 2, asp / 2, nx, dtype=np.float32),
                          np.linspace(-.36, .36, nz, dtype=np.float32), indexing='ij')
    f = np.full(x.shape, -9, np.float32); base = .13
    k = 15 if tower else 24
    for i in range(k):
        if tower:
            hh = r.random() ** .8; rad = .235 - .115 * hh + .035 * r.random(); cx = r.normal(0, .12 * (1 - .45 * hh)); cy = base + .06 + hh * .60
        else:
            cx = r.uniform(-.80, .80); m = np.exp(-(cx / .46) ** 2); hh = r.random() * m
            rad = .085 + .115 * m * (1 - .35 * hh) + .03 * r.random(); cy = base + .03 + hh * .46
        cz = r.normal(0, .09)
        cx = np.clip(cx, -asp / 2 + rad + .10, asp / 2 - rad - .10); cy = min(cy, .93 - rad)
        d = 1 - np.sqrt((x - cx) ** 2 + ((y - cy) * 1.06) ** 2 + (z - cz) ** 2) / rad
        f = np.maximum(f, d) + .10 * np.clip(np.minimum(f, d) + .3, 0, .6)
    o = r.random((5, 3))
    wx = sample(W1, x, y, z, .9, o[4]) - .4
    n = (.52 * sample(W1, x + wx * .06, y, z + wx * .05, 1.5, o[0]) + .27 * sample(W2, x, y + wx * .04, z, 1.9, o[1])
         + .14 * sample(W2, x, y, z, 4.1, o[2]) + .09 * sample(W2, x, y, z, 8.7, o[3]))
    f = f + (n - .42) * 1.35
    f -= np.clip((base + .02 * wx - y) / .05, 0, 3) * .8        # flat, slightly ragged base
    edge = np.minimum(asp / 2 - np.abs(x), np.minimum(y, 1 - y)); f -= np.clip((.035 - edge) / .035, 0, 1) * 3
    dens = np.clip(f * 3.4, 0, 1)
    dens *= .35 + .65 * np.clip((y - base) / .10, 0, 1)
    R, G, B, A = march(dens, 34., (-.55, .72, .42), 1. / ny)
    R = np.clip((R - .10) / .66, 0, 1); G = np.clip((G - .10) / .72, 0, 1)
    im = np.stack([B, G, R, A], -1).astype(np.float32)          # BGRA for cv2
    im = cv2.resize(im, (w, h), interpolation=cv2.INTER_CUBIC)
    return np.clip(im, 0, 1)


def puff(seed):
    r = np.random.default_rng(seed); W1 = worley(80, 4, 21); W2 = worley(80, 8, 22)
    n = 176
    y, x, z = np.meshgrid(np.linspace(1, -1, n, dtype=np.float32), np.linspace(-1, 1, n, dtype=np.float32), np.linspace(-1, 1, n, dtype=np.float32), indexing='ij')
    f = np.full(x.shape, -9, np.float32)
    for i in range(9):
        p = r.normal(0, .20, 3) * (1, .8, 1); rad = r.uniform(.20, .40)
        f = np.maximum(f, 1 - np.sqrt((x - p[0]) ** 2 + (y - p[1]) ** 2 + (z - p[2]) ** 2) / rad)
    o = r.random((5, 3)); wx = sample(W1, x, y, z, .35, o[4]) - .4
    nn = .5 * sample(W1, x + wx * .3, y + wx * .2, z, .55, o[0]) + .3 * sample(W2, x, y + wx * .2, z, .75, o[1]) + .2 * sample(W2, x, y, z, 1.8, o[2])
    f = f * .62 + (nn - .47) * 2.3
    rr = np.sqrt(x * x + y * y); f -= np.clip((rr - .45) / .50, 0, 2) * 1.1
    dens = np.clip(f * 1.1 + .05, 0, 1) ** 1.35
    R, G, B, A = march(dens, 4.2, (-.45, .80, .40), 2. / n)
    sh = .42 + .42 * np.clip((R - .15) / .7, 0, 1) + .22 * np.clip((G - .2) / .7, 0, 1)
    A = np.clip(A * 1.06 - .02, 0, 1) * np.clip((.985 - rr[:, :, 0]) / .10, 0, 1)
    im = np.stack([sh, sh, sh, A], -1).astype(np.float32)
    return np.clip(cv2.resize(im, (256, 256), interpolation=cv2.INTER_CUBIC), 0, 1)


def spray(job):
    """A thrown fan of water (kind 0) or a loose burst of drops (kind 1): streaks, drops and fine mist."""
    seed, kind = job; r = np.random.default_rng(seed); q = 4; n = 256 * q
    im = np.zeros((n, n), np.float32); shade = np.zeros((n, n), np.float32)
    N = 5200 if kind == 0 else 1100
    for i in range(N):
        if kind == 0:
            ang = np.deg2rad(r.normal(90, 27)); v = r.uniform(.15, 1.0) ** .75; t = r.uniform(.35, 1.0)
            px = v * np.cos(ang) * t * .62; py = v * np.sin(ang) * t * 1.02 - .32 * t * t
            vx = v * np.cos(ang) * .62; vy = v * np.sin(ang) * 1.02 - .64 * t
            X = n * (.5 + px); Y = n * (.94 - py * 1.05)
        else:
            a = r.uniform(0, 2 * np.pi); v = r.random() ** .6 * .44; X = n * (.5 + v * np.cos(a)); Y = n * (.5 + v * np.sin(a)); vx, vy = np.cos(a) * v, -np.sin(a) * v
        s = (.0007 + .0036 * r.random() ** 7.0) * n * (1.3 if kind else 1.0)
        if not (s * 3 < X < n - s * 3 and s * 3 < Y < n - s * 3): continue
        L = s * r.uniform(1.0, 6.0 if kind == 0 else 2.0); an = np.degrees(np.arctan2(-vy, vx)); al = r.uniform(.35, 1.0)
        m = np.zeros((int(L * 2 + 8) * 2 + 1,) * 2, np.float32); c = m.shape[0] // 2
        cv2.ellipse(m, (c, c), (max(1, int(L)), max(1, int(s))), an, 0, 360, 1.0, -1, cv2.LINE_AA)
        x0, y0 = int(X) - c, int(Y) - c
        a0, b0, a1, b1 = max(0, y0), max(0, x0), min(n, y0 + m.shape[0]), min(n, x0 + m.shape[1])
        if a1 <= a0 or b1 <= b0: continue
        mm = m[a0 - y0:a1 - y0, b0 - x0:b1 - x0] * al
        im[a0:a1, b0:b1] = np.maximum(im[a0:a1, b0:b1], mm); shade[a0:a1, b0:b1] = np.maximum(shade[a0:a1, b0:b1], mm * r.uniform(.75, 1.0))
    im = cv2.resize(im, (256, 256), interpolation=cv2.INTER_AREA); shade = cv2.resize(shade, (256, 256), interpolation=cv2.INTER_AREA)
    m1 = gaussian_filter(im, 5.0); m2 = gaussian_filter(im, 13.0)
    noise = gaussian_filter(r.random((256, 256)), 3.0); noise = (noise - noise.min()) / np.ptp(noise)
    n2 = gaussian_filter(r.random((256, 256)), 9.0); n2 = (n2 - n2.min()) / np.ptp(n2)
    mist = (m1 / max(m1.max(), 1e-5) ** .7 * .80 + (m2 / max(m2.max(), 1e-5)) ** .8 * .60) * np.clip(.10 + .75 * noise + .85 * n2 - .30, 0, 1) * 1.35
    if kind: mist *= .38
    A = np.clip(1 - (1 - im * .95) * (1 - mist * .85), 0, 1)
    g = np.linspace(0, 1, 256); edge = np.minimum(np.minimum(g, g[::-1])[:, None], np.minimum(g, g[::-1])[None, :]); A *= np.clip(edge / .03, 0, 1)
    sh = np.clip(.74 + .26 * shade / np.maximum(im, .05) * (im > .05) + .10 * (1 - np.linspace(0, 1, 256)[:, None]), 0, 1)
    return np.stack([sh, sh, sh, A], -1).astype(np.float32)


def bleed(im):
    """Colour under empty pixels = nearest colour, so that smaller mip maps get no dark rim."""
    a = im[..., 3:4]; c = im[..., :3] * a; w = a.copy(); out = im[..., :3].copy(); done = a > .03
    for s in (2, 4, 8, 16, 32, 64):
        cc = cv2.GaussianBlur(c, (0, 0), s); ww = cv2.GaussianBlur(w, (0, 0), s)
        ww = ww[..., None] if ww.ndim == 2 else ww
        fill = (~done) & (ww > 1e-4); out = np.where(fill, cc / np.maximum(ww, 1e-6), out); done = done | fill
    im[..., :3] = np.where(done, out, .75); return im


if __name__ == '__main__':
    kind, out = sys.argv[1:3]
    if kind == 'clouds':
        jobs = [(11 + i, 1024, 512, False) for i in range(6)] + [(41 + i, 512, 512, True) for i in range(4)]
        with ProcessPoolExecutor(5) as ex: t = [bleed(i) for i in ex.map(cloud, jobs)]
        im = np.vstack([np.hstack(t[0:2]), np.hstack(t[2:4]), np.hstack(t[4:6]), np.hstack(t[6:10])])
    else:
        with ProcessPoolExecutor(6) as ex:
            p = list(ex.map(puff, range(60, 68))); s = list(ex.map(spray, [(i, 0) for i in range(4)] + [(9 + i, 1) for i in range(4)]))
        t = [bleed(i) for i in p + s]
        im = np.vstack([np.hstack(t[i:i + 4]) for i in range(0, 16, 4)])
    cv2.imwrite(out, np.round(np.clip(im, 0, 1) * 255).astype(np.uint8)); print(out, im.shape)
