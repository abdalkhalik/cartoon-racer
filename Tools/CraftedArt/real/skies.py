"""Photo skies for the real look. Source: Poly Haven (CC0) 4k HDR in <source>/ph and <source>/ph2; the night sky is made from formulas.
usage: python skies.py <source folder>      writes CRReal/RealSky_<name>.jpg (4096 x 1024, U = compass, V = 0 horizon to 1 straight up) and skies.json"""
import cv2, numpy as np, json, os, sys
SRC = sys.argv[1]; HERE = os.path.dirname(os.path.abspath(__file__)); O = os.path.join(HERE, '../../../Assets/Resources/CRReal/')
#        file, exposure, saturation, warm (B,G,R), haze colour (B,G,R), haze strength, haze height in degrees
S = {'Clear': ('ph2/kloofendal_43d_clear_puresky_4k', 1.75, 1.42, (1.04, 1.0, .97), (.95, .92, .86), .50, 11), 'Mist': ('ph2/kloofendal_misty_morning_puresky_4k', 2.0, 1.0, (1.0, 1.02, .99), (.84, .87, .84), .80, 26),
     'Sunset': ('ph2/belfast_sunset_puresky_4k', 1.15, 1.35, (.78, .96, 1.16), (.42, .62, .95), .62, 13), 'Snow': ('ph2/snow_field_puresky_4k', 2.3, 1.35, (1.10, 1.0, .94), (.98, .95, .91), .65, 14), 'Storm': ('ph2/overcast_soil_puresky_4k', .62, .9, (1.10, 1.0, .90), (.56, .53, .48), .50, 14)}
info = {}
for k, (f, ex, sat, warm, hz, ha, hd) in S.items():
    h = cv2.imread(f'{SRC}/{f}.hdr', cv2.IMREAD_UNCHANGED).astype(np.float32); H, W = h.shape[:2]; up = h[:H // 2]; lum = up.mean(2); y, x = np.unravel_index(np.argmax(cv2.GaussianBlur(lum, (0, 0), 6)), lum.shape)
    key = np.median(lum[H // 8:H // 2 - 40]); up = np.minimum(up, 14 * max(key, .05) / .28) * ex * (.28 / max(key, .02)) ** .8; l = up.mean(2, keepdims=True); up = np.maximum(l + (up - l) * sat, 0) * np.array(warm, np.float32)
    s = np.power(np.clip(1 - np.exp(-up * .92), 0, 1), 1 / 2.2); el = np.linspace(90, 0, H // 2)[:, None]; q = (np.clip((hd - el) / hd, 0, 1) ** 1.5 * ha)[..., None]; s = s * (1 - q) + np.array(hz, np.float32) * q
    cv2.imwrite(O + f'RealSky_{k}.jpg', cv2.resize((np.clip(s, 0, 1) * 255).astype(np.uint8), (4096, 1024), interpolation=cv2.INTER_AREA), [1, 93]); m = s[-H // 30:].reshape(-1, 3).mean(0)[::-1]; t = s[:H // 8].reshape(-1, 3).mean(0)[::-1]
    info[k] = dict(sunU=round(float(x / W), 3), sunElevation=round(float(90 - 90 * y / (H // 2)), 1), horizon=[round(float(v), 3) for v in m], top=[round(float(v), 3) for v in t])
# night: deep blue, thin high cloud, stars, city glow at the horizon
r = np.random.default_rng(7); H, W = 1024, 4096; el = np.linspace(1, 0, H)[:, None]; fx = np.fft.fftfreq(H)[:, None] * H; fy = np.fft.fftfreq(W)[None] * W / 4; R = np.maximum(np.hypot(fx * .55, fy * 2.6), 1)
c = np.real(np.fft.ifft2(np.fft.fft2(r.standard_normal((H, W))) * np.where((R > 2) & (R < 300), R ** -1.7, 0))); c = np.clip(c / c.std() * .5 + .1, 0, 1) ** 1.4
base = np.array([.115, .062, .042]) * (1 - el[..., None] ** .6 * .72) ; glow = np.exp(-el / .13)[..., None] * np.array([.30, .20, .22]) + np.exp(-el / .35)[..., None] * np.array([.11, .075, .06]); s = np.broadcast_to(base + glow, (H, W, 3)).copy(); s += c[..., None] * (glow * .55 + np.array([.035, .025, .022]))
n = 2600; yy, xx = r.integers(0, int(H * .88), n), r.integers(0, W, n); b = r.random(n) ** 5 * .85 + .08; st = np.zeros((H, W), np.float32); st[yy, xx] = b; st = st + cv2.GaussianBlur(st, (0, 0), .9) * 1.6; s += (st * (1 - np.clip(c * 1.6, 0, 1)) * np.clip(el * 3, 0, 1))[..., None] * np.array([1.0, .95, .9])
cv2.imwrite(O + 'RealSky_Night.jpg', (np.clip(s, 0, 1) * 255).astype(np.uint8), [1, 94]); info['Night'] = dict(sunU=.6, sunElevation=38, horizon=[.36, .25, .47], top=[.03, .045, .08]); info['Afternoon'] = dict(sunU=.595, sunElevation=48, horizon=[.93, .885, .80], top=[.30, .43, .62])
json.dump(info, open(os.path.join(HERE, 'skies.json'), 'w'), indent=0); [print(k, v) for k, v in info.items()]
