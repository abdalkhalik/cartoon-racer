"""Clothes of the drivers other than Layla, painted straight onto the body net. paint(g) reads the arrays person.py has ready (positions, folds, helpers) and returns colour, height, gloves, smoothness."""
import numpy as np
def paint(g):
    P, PR, x, y, z, ax, aS, fS, isarm, legm, front, h, fbm, noise, line, sm, hexc, JP, KIND, BARE, fd = (g[k] for k in 'P PR x y z ax aS fS isarm legm front h fbm noise line sm hexc JP KIND BARE fd'.split()); n = len(P); col = lambda c: np.tile(hexc(c), (n, 1)); tl = fS / np.linalg.norm(JP['handR'] - JP['foreArmR'])
    legs = ~isarm & (y < .985); torso = ~isarm & ~legs; seam = np.zeros(n); C = np.zeros((n, 3)); s = np.full(n, .22); fine = fbm(P * 420, 2) - .5; mid = fbm(P * 45, 2) - .5; big = fbm(P * 9 + 3) - .5
    def fill(m, c, sv=None): C[m] = hexc(c); s[m] = s[m] if sv is None else sv
    def stitch(d, m, w=.0018, deep=.0020): nonlocal h; q = line(d, w) * m; seam[:] = np.maximum(seam, q); h = h - q * deep
    def rect(m, u, v, u0, v0, u1, v1, r=.008): a, b = np.maximum(u0 - u, u - u1), np.maximum(v0 - v, v - v1); a2, b2 = np.maximum(a + r, 0), np.maximum(b + r, 0); return np.where(m, np.minimum(np.maximum(a, b) + r, 0) + np.hypot(a2, b2) - r, 9)
    belt = ~isarm & (np.abs(y - .985 - .02 * z) < .018); knee = JP['shinR'][1]; gl = (tl > .815) & isarm; weave = lambda f: np.sin((x + z) * f) * np.sin(y * f)
    if KIND == 'moto':
        fill(torso, '#c25212', .24); fill(isarm, '#d5c9b2', .24); fill(legs, '#26282c', .24); fill(isarm & (tl > .30), '#26282c'); stitch(tl - .30, isarm); stitch(aS - .020, isarm & (fS < 0), .003)
        pd = rect(front & torso & (ax < .2), ax, y, -.2, 1.095, .098, 1.335, .03); m = pd < 0; fill(m, '#d8cdb8', .42); h = h * np.where(m, .25, 1) + m * .003 * sm(0, -.010, pd); stitch(pd, front & torso, .003, .004)
        for y0 in (1.135, 1.170, 1.265): d = np.abs(y - y0 - ax * .35 * (1 if y0 < 1.2 else -1)) - .0045; q = m & (d < 0) & (ax < .078); C[q] = hexc('#1b1b1d'); h = h - q * .004
        sh = np.linalg.norm((PR - JP['upArmR'] - [-.005, .045, 0]) / [.078, .055, .078], axis=1) - 1; m2 = sh < 0; fill(m2, '#d8cdb8', .42); h = np.where(m2, h * .25, h); stitch(sh * .06, y > 1.3, .003, .004)
        kn = np.linalg.norm((PR - JP['shinR'] - [0, .02, .055]) / [.068, .085, .06], axis=1) - 1; m3 = (kn < 0) & legs; fill(m3, '#d8cdb8', .42); h = np.where(m3, h * .25, h); stitch(kn * .06, legs, .003, .004)
        st = legs & (np.abs(z + .01) < .020) & (ax > .1) & (y > .52); fill(st, '#c25212'); h = h + legs * (np.abs(y - knee - .14) < .035) * front * .0014 * (np.sin(y * 520) > 0); stitch(np.abs(x) - .0025, front & torso & (pd > 0), .0016); fill(belt, '#1c1a19', .4)
    elif KIND == 'captain':
        fill(torso | isarm, '#7d9bb0', .12); fill(legs, '#27324a', .16); rib = np.arctan2(PR[:, 0], z) * .15; u = np.where(isarm, np.arctan2(PR[:, 2] - JP['upArmR'][2], PR[:, 1] - JP['upArmR'][1]) * .055, rib); wool = torso | (isarm & (tl < BARE + .02)); h = h * np.where(wool, .8, 1) + wool * (.0011 * np.abs(np.sin(u * 420)) + .0005 * np.sin(np.where(isarm, aS + fS, y) * 900))
        for c0 in (.062,): d = np.abs(ax - c0 - .010 * np.sin(y * 95)); d2 = np.abs(ax - c0 + .010 * np.sin(y * 95)); cb = torso & front; h = h + cb * .0032 * (np.exp(-(d / .007) ** 2) + np.exp(-(d2 / .007) ** 2)); stitch(np.abs(ax - c0) - .024, cb, .002, .0014)
        hem = torso & (y < 1.030); h = h + hem * .0012 * np.sin(rib * 700); stitch(y - 1.030, torso, .003); C[wool] *= (1 + .45 * (h[wool] - h[wool].mean())[:, None] * 100).clip(.72, 1.2)
    elif KIND == 'pilot':
        fill(torso | isarm, '#5b3018', .44); fill(legs, '#94794f', .14); cr = np.abs(np.sin(np.pi * fbm(P * [26, 18, 26] + 7, 3) * 6)); h = h + (torso | isarm) * (cr ** .5 - .7) * .0016; wornl = sm(.62, .85, fbm(P * 20 + 9)) * (torso | isarm) * .30; C += wornl[:, None] * (hexc('#96603a') - C) * (torso | isarm)[:, None]
        zf = front & torso; zp = zf & (np.abs(x) < .0045); C[zp] = hexc('#a5823f') * (.6 + .5 * (np.sin(y[zp] * 1900) > 0))[:, None]; s[zp] = .7; stitch(np.abs(x) - .012, zf, .0018); stitch(np.abs(x) - .0055, zf, .0016, .0030)
        stitch(y - 1.305, torso & (z < 0)); stitch(aS - .012, isarm & (fS < 0), .0035); stitch(tl - .70, isarm); wb = (torso & (y < 1.020)) | (isarm & (tl > .745) & (tl < .82)); fill(wb, '#3f2413', .2); h = h * np.where(wb, .4, 1) + wb * .0016 * np.abs(np.sin(np.where(isarm, np.arctan2(PR[:, 2], PR[:, 1] - 1) * 60, np.arctan2(x, z) * 60)))
        for (a, b, c, d) in ((.050, 1.060, .125, 1.150),): r = rect(zf, ax, y, a, b, c, d); stitch(r, zf & (r < 5), .0018, .0026); stitch(y - 1.128, zf & (r < 0), .0018, .0026)
        r = rect(legs & (ax > .10), z, y, -.055, .600, .055, .740); stitch(r, legs & (r < 5), .002, .0030); h = h + (r < 0) * .0025; stitch(y - .712, legs & (r < 0), .002, .003); stitch(np.linalg.norm((PR - JP['shinR'] - [0, .02, .055]) / [.066, .085, .07], axis=1) * .06 - .06, legs & front, .002)
    else: # overall
        sh = torso | isarm; fill(sh, '#9a9c66', .14); plaid = .5 * (np.sin(np.where(isarm, aS + fS, y) * 210) > .72) + .5 * (np.sin(np.where(isarm, z, x) * 210) > .72); C[sh] = C[sh] * (1 - .30 * plaid[sh, None]); bibt = 1.295; hw = .088 + .10 * np.clip(1.16 - y, 0, .2)
        r = np.where(front, np.maximum(ax - hw, y - bibt), 9.); r = np.where(~front, y - 1.085 - .06 * sm(.10, .0, ax), r); r = np.where(front, np.minimum(r, y - 1.075), r); bib = ~isarm & (r < 0); strap = ~isarm & ~bib & (y > 1.08) & (np.abs(np.where(front, ax - .070, ax - (.018 + np.clip(y - 1.14, 0, 1) * .22))) < .0165); den = legs | bib | strap; fill(den, '#40603c', .14)
        h = h + den * .00035 * np.sin((x + z + y) * 1500) + bib * .0022 * sm(0, -.004, r) + strap * .0016; stitch(r, ~isarm & (np.abs(r) < .02), .0018); stitch(r + .010, bib, .0014, .0010); stitch(np.abs(np.where(front, ax - .070, ax - (.018 + np.clip(y - 1.14, 0, 1) * .22))) - .0165, ~isarm & ~bib & (y > 1.08), .0016)
        pk = rect(front & bib, x, y, -.045, 1.165, .045, 1.255); stitch(pk, front & bib, .0018, .003); h = h + (pk < 0) * .0016
        for bx in (.070,): d = np.hypot(ax - bx, y - 1.276); q = front & (d < .0095) & ~isarm; C[q] = hexc('#a5823f'); s[q] = .75; h = h + q * .002
        r2 = rect(legs & (ax > .06) & front, ax, y, .062, .800, .150, .925); stitch(r2, legs & front & (r2 < 5), .0018, .0022); pt = rect(legs & front, x - .118, y, -.040, knee - .02, .040, knee + .075); q = pt < 0; C[q] = hexc('#5c7a55'); stitch(pt, legs & front & (pt < 5), .0022, .0024); belt = belt & False
    if KIND in ('captain', 'pilot'): fill(belt, '#33201a', .42); b = belt & front & (np.abs(x) < .024); C[b] = hexc('#a9a49a'); s[b] = .72; h = h + belt * .0022; h = np.where(belt, h * .6, h)
    if BARE is None or KIND == 'overall': k = gl; C[k] = g_leath(KIND, hexc) * (.85 + .4 * fbm(P[k] * 45)[:, None]) if k.any() else C[k]; s[k] = .42; C *= (1 - .35 * line(tl - .83, .010) * isarm)[:, None]
    stitch(ax * 0 + z + .004, legs & (ax > .1), .0024); C *= (1 + big * .22 + fine * .20 + mid * .10)[:, None] * (1 - .40 * seam)[:, None]; dots = (seam > .02) & (seam < .2) & (np.sin((x + y * 1.3 + z) * 2100) > .1); C[dots] = C[dots] * 1.25 + .02
    dust = np.clip((fbm(P * 11 + 31) - .45) * 2.2, 0, 1) * (.22 * legs + .12 * isarm) + .035; C = C * (1 - dust[:, None]) + hexc('#b39a78') * dust[:, None]
    if BARE is not None: # rolled sleeves: photo skin below them
        im = g['cv2'].warpAffine(g['src'], np.array([[g['CM']['suit'][1], 0, g['CM']['suit'][2]], [0, g['CM']['suit'][1], g['CM']['suit'][3]]], np.float32), (g['S'], g['S']), flags=g['cv2'].INTER_AREA); sk = g['skin'](im, g['mk'], None); e = BARE + .012; b = isarm & (tl > e) & (True if KIND == 'captain' else ~gl); q = isarm & (tl <= e); h = h - .0030 * line(tl - e, .015) * isarm; roll = isarm & (np.abs(tl - e + .09) < .09); C[roll] *= .93; C[b] = sk[b]; s[b] = .36; h = np.where(b, (fbm(P * 260, 2) - .5) * .0003, h); C *= (1 - .45 * line(tl - e, .014) * isarm)[:, None]
    return dict(C=np.clip(C, 0, 1), h=h, gl=gl & False, s=s + .06 * mid)
def g_leath(kind, hexc): return hexc({'moto': '#4d3020', 'pilot': '#37200f', 'overall': '#9a7440'}[kind])
