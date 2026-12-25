// Bolt-on parts for the five modern vehicles: four kinds, three steps each, same names as in upgrades.js.
// Every place was measured on the finished models, so a changed body needs its parts checked again.
import { M, both, BLACK, CHROME, GOLD, MATT, PAINT, STEEL, WHITE } from './kit.js'; import { box, cut, rot, U } from './sdf.js'; import { block, helix, join } from './raw.js'; import { set } from './upgrades.js';
const BLUE = M('#1f7ad6', 0.85, 0.35), RED = M('#d42a20', 0.8), YEL = M('#ffb81f', 0.75), CARBON = M('#25272d', 0.7, 0.2), LAMP = M('#fff3d6', 0.95, 0, { g: 0.5 }), TAU = Math.PI * 2;
const sub = (a, b) => a.map((v, i) => v - b[i]), cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], nrm = (a) => { const l = Math.hypot(...a) || 1; return a.map((v) => v / l); };
// which way round the file format wants a triangle, read from a known block
const TURN = (() => { const g = block([0, 0, 0], [1, 1, 1], [1, 0, 0], [0, 1, 0], [0, 0, 1], 1, true), [a, b, c] = g.F[0].map((i) => g.P[i]); return Math.sign(dot(cross(sub(b, a), sub(c, a)), g.N[g.F[0][0]])); })();
// flat plate: outline without inward corners in (u, v), half thickness t, put(u, v, w) = its place on the vehicle
const slab = (O, t, put) => { const turns = O.map((a, i) => { const b = O[(i + 1) % O.length], c = O[(i + 2) % O.length]; return (b[0] - a[0]) * (c[1] - b[1]) - (b[1] - a[1]) * (c[0] - b[0]); }); if (Math.min(...turns) < -1e-6 && Math.max(...turns) > 1e-6) throw new Error('plate with an inward corner: ' + JSON.stringify(O)); const o = { P: [], N: [], F: [] }, mid = put(O.reduce((a, p) => a + p[0], 0) / O.length, O.reduce((a, p) => a + p[1], 0) / O.length, 0), face = (q) => { const p = q.map((v) => put(...v)), n0 = nrm(cross(sub(p[1], p[0]), sub(p[2], p[0]))), n = dot(n0, sub(p[0], mid)) < 0 ? n0.map((v) => -v) : n0, b = o.P.length; for (const v of p) { o.P.push(v); o.N.push(n); } for (let i = 1; i < p.length - 1; i++) { const s = dot(cross(sub(p[i], p[0]), sub(p[i + 1], p[0])), n) * TURN; o.F.push(s > 0 ? [b, b + i, b + i + 1] : [b, b + i + 1, b + i]); } };
  face(O.map(([u, v]) => [u, v, t])); face(O.map(([u, v]) => [u, v, -t])); O.forEach((a, i) => { const b = O[(i + 1) % O.length]; face([[...a, t], [...b, t], [...b, -t], [...a, -t]]); }); return o; };
const mirrorX = (g) => ({ P: g.P.map((p) => [-p[0], p[1], p[2]]), N: g.N.map((n) => [-n[0], n[1], n[2]]), F: g.F.map(([a, b, c]) => [a, c, b]) }), two = (g) => join(g, mirrorX(g));
// the same helpers as the old parts plus: plates, rings round the forward axis, spring on a rod
const start = (base) => { const q = set(base); let node; const on = (n, host) => { node = n; q.on(n, host); }, g = (geo, m) => q.K.G(node, geo, m);
  q.g = g; return { ...q, on, g, plate: (O, t, put, m) => g(slab(O, t, put), m), plate2: (O, t, put, m) => g(two(slab(O, t, put)), m),
    ringZ: (c, R, r, m, s = 6, n = 28) => { const L = []; for (let i = 0; i <= n; i++) { const a = (i / n) * TAU; L.push([c[0] + Math.cos(a) * R, c[1] + Math.sin(a) * R, c[2]]); } q.t(L, r, m, 1, s); },
    damper: (a, b, R, r, turns, m, k0 = 0.16, k1 = 0.84) => { const at = (k) => a.map((v, i) => v + (b[i] - v) * k); q.t2([a, b], r * 1.5, STEEL, 1, 9); q.t2([a, at(k0)], R * 0.62, BLACK, 1, 10); q.g(two(helix(at(k0), at(k1), R, r, turns, 6, 12)), m); q.t2([at(k1), at(Math.min(1, k1 + 0.035))], R * 1.06, STEEL, 1, 12); } }; };
const wheels = (q, W, o) => { for (const [n, [x, y, z]] of Object.entries(W)) { const s = Math.sign(x); q.on('up_tyres_1_' + n, n); q.ring([x + o.a[0] * s, y, z], o.a[1], o.a[2], YEL); q.on('up_tyres_2_' + n, n); q.ring([x + o.b[0] * s, y, z], o.b[1], o.b[2], WHITE); } };

function hypercar() { // electric: cooling and power cells instead of pipes
  const W = { wheelFL: [-0.88, 0.62, 1.30], wheelFR: [0.88, 0.62, 1.30], wheelRL: [-0.92, 0.62, -1.34], wheelRR: [0.92, 0.62, -1.34] }, q = start({ body: [0, 0, 0], ...W });
  q.on('up_engine_1'); for (const m of [1, -1]) q.scoop([0.335 * m, 1.135, -1.22], 0.080, 0.044, 0.14);
  q.on('up_engine_2'); for (let i = 0; i < 5; i++) q.plate2([[-1.80, 1.04], [-1.56, 1.04], [-1.59, 1.150], [-1.77, 1.142]], 0.0065, (z, y, w) => [0.505 + i * 0.030 + w, y - i * 0.006, z], GOLD); q.t2([[0.495, 1.105, -1.68], [0.635, 1.085, -1.68]], 0.012, CHROME, 1, 8);
  q.on('up_engine_3'); for (const m of [1, -1]) q.bottle([0.315 * m, 1.128, -1.44], [0.315 * m, 1.120, -1.80], 0.050);
  wheels(q, W, { a: [0.173, 0.548, 0.0115], b: [0.180, 0.470, 0.0095] });
  for (const [n, [x, y, z]] of Object.entries(W)) { const s = Math.sign(x); q.on('up_tyres_3_' + n, n); q.ring([x + 0.150 * s, y, z], 0.392, 0.0160, GOLD); q.t([[x + 0.165 * s, y, z], [x + 0.222 * s, y, z]], (k) => 0.064 - k * 0.010, GOLD, 1, 6); }
  q.on('up_springs_1'); q.damper([0.30, 1.040, 0.67], [0.535, 0.985, 1.00], 0.040, 0.0110, 6, RED);
  q.on('up_springs_2'); q.damper([0.50, 1.105, -0.98], [0.590, 1.080, -1.40], 0.040, 0.0110, 7, RED);
  q.on('up_springs_3'); q.t([[-0.84, 1.150, 0.585], [-0.66, 1.062, 0.625], [-0.30, 1.046, 0.640], [0.30, 1.046, 0.640], [0.66, 1.062, 0.625], [0.84, 1.150, 0.585]], 0.021, GOLD, 5, 10);
  q.on('up_body_1'); for (const [y, z0, z1, x0, out] of [[0.585, 1.90, 2.27, 0.99, 0.165], [0.735, 1.92, 2.17, 1.01, 0.140]]) { q.plate2([[z0, x0], [z1, x0], [z1 - 0.10, x0 + out], [z0 + 0.02, x0 + out]], 0.0065, (z, x, w) => [x, y - (z - 2.08) * 0.30 + w, z], CARBON); q.plate2([[z0 + 0.00, -0.030], [z1 - 0.08, -0.030], [z1 - 0.11, 0.050], [z0 + 0.02, 0.050]], 0.0065, (z, h, w) => [x0 + out + w, y - (z - 2.08) * 0.30 + h, z], PAINT); }
  q.on('up_body_2'); q.plate2([[-0.54, 0.300], [0.52, 0.300], [0.40, 0.450], [-0.44, 0.505]], 0.0095, (z, y, w) => [1.035 + w, y, z], PAINT); q.t2([[1.035, 0.455, 0.40], [1.035, 0.510, -0.44]], 0.0135, CHROME, 1, 8); for (const z of [-0.36, 0.02, 0.36]) q.t2([[0.90, 0.325, z], [1.035, 0.345, z]], 0.014, STEEL, 1, 7);
  q.on('up_body_3'); q.plate([[-1.08, 1.46], [-1.40, 1.84], [-2.30, 1.90], [-2.38, 1.68], [-1.92, 1.06]], 0.0110, (z, y, w) => [w, y, z], PAINT); q.plate([[-1.343, 1.772], [-1.40, 1.84], [-2.30, 1.90], [-2.326, 1.828]], 0.0125, (z, y, w) => [w, y, z], WHITE);
  return q.done();
}
function superbike() {
  const q = start({ body: [0, 0, 0], fork: [0, 1.40, 0.885], wheelF: [0, 0.62, 1.28], swing: [0, 0.56, -0.24], wheelR: [0, 0.62, -1.18] }), leg = (k, x = 0.135) => [x, 0.62 + k * Math.cos(27.5 * TAU / 360), 1.31 - k * Math.sin(27.5 * TAU / 360)];
  q.on('up_engine_1'); q.t([[0.141, 0.4125, -0.375], [0.188, 0.4400, -0.548]], (k) => 0.0665 + k * 0.0060, CHROME, 1, 18);
  q.on('up_engine_2'); q.t([[0.2155, 0.4590, -0.690], [0.2320, 0.4730, -0.815]], (k) => 0.054 + k * 0.012, GOLD, 1, 18); q.t([[0.2317, 0.4727, -0.8125], [0.2325, 0.4735, -0.8190]], 0.0545, MATT, 1, 18);
  q.on('up_engine_3'); q.bottle([-0.215, 1.165, -0.50], [-0.205, 1.310, -0.82], 0.050);
  for (const [n, z, xs, xt, xd] of [['a', 1.28, 0.101, 0.0985, 0.113], ['b', -1.18, 0.1450, 0.1405, 0]]) { const h = n === 'a' ? 'wheelF' : 'wheelR'; q.on('up_tyres_1_' + n, h); for (const m of [1, -1]) q.ring([xs * m, 0.62, z], 0.452, 0.0100, YEL); q.on('up_tyres_2_' + n, h); for (const m of [1, -1]) q.ring([xt * m, 0.62, z], 0.520, 0.0082, WHITE); q.on('up_tyres_3_' + n, h); if (xd) for (const m of [1, -1]) q.ring([xd * m, 0.62, z], 0.284, 0.0095, GOLD); else { q.ring([0.131, 0.62, z], 0.208, 0.0110, GOLD); q.t2([[0.205, 0.62, z], [0.250, 0.62, z]], 0.043, GOLD, 1, 6); } }
  q.on('up_springs_1', 'swing'); q.coil([0, 0.660, -0.430], [0, 1.110, -0.330], 0.0560, 0.0135, 7.5, RED); q.on('up_springs_2', 'swing'); q.t([[0.105, 0.850, -0.400], [0.105, 1.030, -0.362]], 0.036, GOLD, 1, 14); q.t([[0.105, 1.030, -0.362], [0.105, 1.045, -0.359]], 0.027, MATT, 1, 12); q.t([[0.105, 0.870, -0.395], [0.060, 0.810, -0.410], [0.012, 0.790, -0.402]], 0.010, STEEL, 4, 7);
  q.on('up_springs_3', 'fork'); for (const k of [0.480, 0.560, 0.640]) q.t2([leg(k), leg(k + 0.030)], 0.0550, RED, 1, 16); q.t2([leg(1.088), leg(1.112)], 0.036, RED, 1, 12);
  q.on('up_body_1'); q.t2([[0.285, 0.925, 0.425], [0.440, 0.925, 0.425]], (k) => 0.041 - k * 0.006, BLACK, 1, 14); q.t2([[0.322, 0.925, 0.425], [0.338, 0.925, 0.425]], 0.050, GOLD, 1, 14); q.t2([[0.4395, 0.925, 0.425], [0.4430, 0.925, 0.425]], 0.022, CHROME, 1, 12);
  q.on('up_body_2', 'fork'); q.t2([[0.556, 1.517, 0.570], [0.600, 1.522, 0.640], [0.590, 1.540, 0.735], [0.500, 1.560, 0.800], [0.400, 1.572, 0.815]], (k) => 0.0145 + 0.0060 * Math.sin(Math.PI * k), PAINT, 5, 10);
  q.on('up_body_3'); q.plate([[-0.215, -1.360], [0.215, -1.360], [0.200, -1.215], [-0.200, -1.215]], 0.0065, (x, z, w) => [x, 1.930 - (z + 1.28) * 0.22 + w, z], PAINT); q.plate2([[-1.385, 1.890], [-1.195, 1.880], [-1.215, 1.960], [-1.385, 1.995]], 0.0065, (z, y, w) => [0.212 + w, y, z], WHITE); q.t2([[0.040, 1.785, -1.24], [0.052, 1.930, -1.285]], 0.0120, STEEL, 1, 8);
  return q.done();
}
function hydrofoil() {
  const q = start({ body: [0, 0, 0], prop: [0, -0.420, -2.640], steer: [0, 1.150, -0.130] }), SIDE = [[-2.30, 0.632], [-1.94, 0.665], [-1.58, 0.697], [-1.22, 0.714], [-0.85, 0.726], [-0.49, 0.730], [-0.13, 0.716], [0.23, 0.681], [0.59, 0.636], [0.95, 0.561], [1.32, 0.469], [1.68, 0.368], [2.04, 0.259], [2.40, 0.149]];
  q.on('up_engine_1'); for (const m of [1, -1]) q.scoop([0.340 * m, 1.158, -1.50], 0.078, 0.052, 0.16);
  q.on('up_engine_2'); q.t2([[0.285, 0.585, -2.40], [0.290, 0.572, -2.64]], (k) => 0.054 + k * 0.016, GOLD, 1, 18); q.t2([[0.2899, 0.5722, -2.636], [0.2901, 0.5718, -2.645]], 0.0585, MATT, 1, 18);
  q.on('up_engine_3'); for (const m of [1, -1]) q.bottle([0.520 * m, 1.085, -1.24], [0.500 * m, 1.022, -1.68], 0.050);
  q.on('up_tyres_1'); q.t2(SIDE.map(([z, x]) => [x + 0.003, 0.858, z]), 0.0145, YEL, 3, 8);
  q.on('up_tyres_2'); for (const [x, y, z, l] of [[1.107, 0.205, 0.228, 0.215], [1.101, 0.375, 0.246, 0.235]]) q.plate2([[-0.052, -0.55 * l], [0, -l], [0.052, -0.55 * l], [0.052, 0.45 * l], [0, l * 0.88], [-0.052, 0.45 * l]], 0.0065, (a, b, w) => [x + a, y + w, z + b], CHROME); q.plate([[-0.062, -0.12], [0, -0.205], [0.062, -0.12], [0.062, 0.10], [0, 0.185], [-0.062, 0.10]], 0.0070, (a, b, w) => [a, 0.200 + w, -2.255 + b], CHROME);
  q.on('up_tyres_3'); q.ringZ([0, -0.420, -2.640], 0.172, 0.0130, GOLD); for (const a of [0.6, 2.54, 4.71]) q.t([[Math.cos(a) * 0.050, -0.420 + Math.sin(a) * 0.050, -2.590], [Math.cos(a) * 0.168, -0.420 + Math.sin(a) * 0.168, -2.640]], 0.0095, GOLD, 1, 6);
  q.on('up_springs_1'); q.damper([0.600, 0.520, 0.25], [1.075, 0.330, 0.25], 0.036, 0.0100, 7, RED);
  q.on('up_springs_2'); q.damper([0.270, 0.440, -1.96], [0.020, 0.060, -2.20], 0.036, 0.0100, 6, RED);
  q.on('up_springs_3'); q.p({ f: both(rot(box([0, 0, 0], [0.040, 0.016, 0.215], 0.014), [0.690, 0.788, 0.335], 0, -7, 18)), lo: [-0.78, 0.74, 0.08], hi: [0.78, 0.84, 0.59], h: 0.0090, tris: 260, mat: GOLD }); for (const z of [0.19, 0.335, 0.48]) q.t2([[0.686, 0.795, z], [0.680, 0.815, z]], 0.019, STEEL, 1, 6);
  q.on('up_body_1'); q.t([[-0.455, 1.130, -0.98], [-0.420, 1.520, -0.99], [-0.300, 1.790, -1.00], [-0.120, 1.880, -1.00], [0.120, 1.880, -1.00], [0.300, 1.790, -1.00], [0.420, 1.520, -0.99], [0.455, 1.130, -0.98]], 0.026, CHROME, 5, 11);
  q.on('up_body_2'); q.wing(1.700, -2.18, 0.72, 0.150, 0.905, 0.50);
  q.on('up_body_3'); q.plate2([[1.36, 0.440], [2.06, 0.235], [2.00, 0.400], [1.62, 0.600], [1.42, 0.610]], 0.0085, (z, x, w) => [x, 0.835 + (z - 1.4) * 0.05 - (x - 0.4) * 0.22 + w, z], PAINT); for (const O of [[[1.42, 0.575], [1.62, 0.565], [1.62, 0.600], [1.42, 0.610]], [[1.62, 0.565], [2.00, 0.368], [2.00, 0.400], [1.62, 0.600]]]) q.plate2(O, 0.0100, (z, x, w) => [x, 0.835 + (z - 1.4) * 0.05 - (x - 0.4) * 0.22 + w, z], WHITE);
  return q.done();
}
function jet() {
  const q = start({ body: [0, 0, 0] }), lip = [[0.645, 0.915], [0.652, 1.050], [0.650, 1.200], [0.634, 1.320], [0.590, 1.405], [0.505, 1.425], [0.452, 1.360], [0.440, 1.150], [0.448, 0.950], [0.505, 0.868], [0.590, 0.862]].map(([x, y]) => [x, y, 0.372 + (y - 0.9) * 0.40]);
  q.on('up_engine_1'); q.t2([...lip, lip[0]], 0.0165, CHROME, 3, 9);
  q.on('up_engine_2'); q.ringZ([0, 1.125, -2.650], 0.192, 0.0200, GOLD, 9, 32); q.ringZ([0, 1.125, -2.530], 0.214, 0.0130, GOLD, 8, 32);
  q.on('up_engine_3'); for (const m of [1, -1]) q.bottle([0.505 * m, 1.430, -0.06], [0.470 * m, 1.398, -0.58], 0.050); // on the air trunks: nothing may hang under the wings, that reads as a weapon
  q.on('up_tyres_1'); q.plate2([[-0.480, 0.866], [-0.150, 0.872], [-0.260, 0.985], [-0.475, 0.985]], 0.0085, (z, y, w) => [1.42 + w, y, z], YEL); // ends in front of the aileron
  q.on('up_tyres_2'); for (const x of [0.80, 0.94, 1.08, 1.22, 1.62, 1.76, 1.90, 2.04]) q.plate2([[-0.300, 0], [-0.195, 0], [-0.265, 0.052], [-0.300, 0.052]], 0.0060, (z, h, w) => [x + w + (z + 0.25) * 0.28, 0.868 + x * 0.012 + h, z - (x - 1.4) * 0.17], CHROME);
  q.on('up_tyres_3'); q.plate2([[-1.72, -0.03], [-2.20, -0.03], [-2.30, 0.27], [-2.06, 0.27]], 0.0085, (z, s, w) => [0.175 + s * 0.52 + w * 0.86, 0.915 - s * 0.85 + w * 0.52, z], GOLD);
  q.on('up_springs_1'); q.t([[0, 0.820, -1.50], [0, 0.690, -1.72], [0, 0.680, -1.98], [0, 0.750, -2.18], [0, 0.880, -2.28]], 0.0220, RED, 5, 10); q.t([[0, 0.850, -1.86], [0, 0.690, -1.86]], 0.0170, STEEL, 1, 8);
  q.on('up_springs_2'); q.t2([[0.300, 0.740, -0.30], [1.360, 0.830, -0.38]], 0.0220, RED, 1, 10); q.on('up_springs_3'); q.t2([[0.615, 1.130, -0.34], [1.240, 0.880, -0.40]], 0.0190, GOLD, 1, 10); q.t2([[1.215, 0.892, -0.398], [1.250, 0.876, -0.402]], 0.034, GOLD, 1, 10);
  q.on('up_body_1'); q.plate([[-1.02, 1.700], [-1.66, 2.020], [-1.88, 2.020], [-1.88, 1.420], [-1.10, 1.560]], 0.0140, (z, y, w) => [w, y, z], PAINT); for (const O of [[[-1.170, 1.775], [-1.66, 2.020], [-1.675, 1.962], [-1.250, 1.750]], [[-1.66, 2.020], [-1.88, 2.020], [-1.88, 1.962], [-1.675, 1.962]]]) q.plate(O, 0.0155, (z, y, w) => [w, y, z], WHITE);
  q.on('up_body_2'); q.plate2([[0.250, 1.38], [0.250, 1.80], [0.800, 1.420], [0.800, 1.250]], 0.0085, (x, z, w) => [x, 1.135 + (x - 0.25) * 0.10 + w, z], PAINT); q.plate2([[0.690, 1.276], [0.690, 1.496], [0.800, 1.420], [0.800, 1.250]], 0.0100, (x, z, w) => [x, 1.135 + (x - 0.25) * 0.10 + w, z], WHITE);
  q.on('up_body_3'); q.plate2([[-0.790, 0.925], [-0.440, 0.925], [-0.700, 0.690], [-0.860, 0.690]], 0.0085, (z, y, w) => [2.205 + (0.925 - y) * 0.25 + w, y, z], PAINT);
  return q.done();
}
function racetank() {
  const W = { w0: [0, 0.690, 1.460], w1: [0, 0.345, 0.900], w2: [0, 0.345, 0.300], w3: [0, 0.345, -0.300], w4: [0, 0.345, -0.900], w5: [0, 0.690, -1.460] }, q = start({ body: [0, 0, 0], turret: [0, 1.300, -0.120], barrel: [0, 1.560, 0.660], ...W });
  q.on('up_engine_1'); { const E = [[0.215, 0.732], [0.445, 0.732], [0.470, 0.757], [0.470, 0.823], [0.445, 0.848], [0.215, 0.848], [0.190, 0.823], [0.190, 0.757]].map(([x, y]) => [x, y, -2.092]); q.t2([...E, E[0]], 0.0165, GOLD, 1, 9); for (const x of [0.275, 0.330, 0.385]) q.t2([[x, 0.735, -2.100], [x, 0.845, -2.100]], 0.0085, GOLD, 1, 7); }
  q.on('up_engine_2'); for (const m of [1, -1]) q.scoop([0.605 * m, 1.150, -1.50], 0.082, 0.050, 0.17);
  q.on('up_engine_3'); for (const m of [1, -1]) q.bottle([0.440 * m, 1.178, -1.32], [0.440 * m, 1.150, -1.76], 0.050);
  for (const n of ['w0', 'w5']) { q.on('up_tyres_1_' + n, n); for (const m of [1, -1]) q.ring([1.206 * m, W[n][1], W[n][2]], 0.262, 0.0125, YEL); } for (const n of ['w1', 'w2', 'w3', 'w4']) { q.on('up_tyres_2_' + n, n); for (const m of [1, -1]) q.ring([1.206 * m, W[n][1], W[n][2]], 0.236, 0.0120, WHITE); }
  for (const n of Object.keys(W)) { q.on('up_tyres_3_' + n, n); q.t2([[1.170, W[n][1], W[n][2]], [1.232, W[n][1], W[n][2]]], (k) => 0.076 - k * 0.018, GOLD, 1, 6); }
  const arm = (z) => { q.t2([[1.238, 0.345, z], [1.250, 0.650, z - 0.235]], 0.0230, RED, 1, 9); q.t2([[1.215, 0.345, z], [1.262, 0.345, z]], 0.040, RED, 1, 12); }; q.on('up_springs_1'); for (const z of [0.90, -0.90]) arm(z); q.on('up_springs_2'); for (const z of [0.30, -0.30]) arm(z);
  q.on('up_springs_3'); q.t2([[1.300, 0.700, 1.62], [1.314, 0.700, 1.20], [1.316, 0.700, 0.0], [1.314, 0.700, -1.20], [1.300, 0.700, -1.62]], 0.0190, GOLD, 5, 9);
  q.on('up_body_1'); q.t([[-0.640, 0.600, 1.94], [-0.620, 0.600, 2.17], [-0.470, 0.905, 2.185], [0.470, 0.905, 2.185], [0.620, 0.600, 2.17], [0.640, 0.600, 1.94]], 0.0290, CHROME, 5, 11); q.t([[-0.560, 0.725, 2.18], [0.560, 0.725, 2.18]], 0.0210, CHROME, 1, 9); q.t2([[0.330, 0.900, 2.185], [0.330, 0.900, 1.95]], 0.0190, CHROME, 1, 8);
  q.on('up_body_2', 'turret'); { const rim = (a, o) => [Math.sin(a) * (0.735 + o), 1.452, Math.cos(a) > 0 ? -0.200 + Math.cos(a) * (0.925 + o) : -0.200 + Math.cos(a) * (0.905 + o)]; const L = []; for (let i = 0; i <= 30; i++) { const a = (38 + (i / 30) * 284) * TAU / 360; L.push(rim(a, 0.012)); } q.t(L, 0.0300, BLACK, 1, 10); for (const a of [70, 125, 235, 290]) { const r = a * TAU / 360; q.t([rim(r, -0.040), rim(r, 0.052)], 0.024, GOLD, 1, 8); } }
  q.on('up_body_3'); q.t([[-0.460, 1.020, 1.50], [-0.440, 1.150, 1.50], [0.440, 1.150, 1.50], [0.460, 1.020, 1.50]], 0.0190, STEEL, 4, 8); for (const x of [-0.330, -0.110, 0.110, 0.330]) { q.t([[x, 1.180, 1.455], [x, 1.180, 1.560]], (k) => 0.055 + k * 0.024, BLACK, 1, 16); q.t([[x, 1.180, 1.559], [x, 1.180, 1.566]], 0.067, LAMP, 1, 16); }
  return q.done();
}
export const MODERN_UP = { hypercar_up: hypercar, superbike_up: superbike, hydrofoil_up: hydrofoil, jet_up: jet, racetank_up: racetank };
