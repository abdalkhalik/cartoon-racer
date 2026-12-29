// Direct meshes for turned parts, tubes and blocks: { P, N, F } with outward counter-clockwise faces.
const sub = (a, b) => a.map((v, i) => v - b[i]), add = (a, b, k = 1) => a.map((v, i) => v + b[i] * k), dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], nrm = (a) => { const l = Math.hypot(...a) || 1; return a.map((v) => v / l); };
export const join = (...g) => { const o = { P: [], N: [], F: [] }; for (const q of g) { const b = o.P.length; for (const v of q.P) o.P.push(v); for (const v of q.N) o.N.push(v); for (const f of q.F) o.F.push(f.map((i) => i + b)); } return o; };
export const move = (g, f, n) => { const o = { P: g.P.map(f), N: n ? g.N.map(n) : g.N, F: g.F }; return n ? fix(o) : o; }; // fix: a mirrored part needs its triangles turned round again
// profile [[x, r], ...] turned round the X axis through c
export function lathe(c, prof, seg = 24, sharp = 38) {
  const o = { P: [], N: [], F: [] }, dirs = prof.slice(1).map((p, i) => { const d = [p[0] - prof[i][0], p[1] - prof[i][1]], l = Math.hypot(...d) || 1; return [-d[1] / l, d[0] / l]; });
  dirs.forEach((d, i) => { const near = (e) => (e && d[0] * e[0] + d[1] * e[1] > Math.cos((sharp * Math.PI) / 180) ? [d[0] + e[0], d[1] + e[1]] : d), n0 = near(dirs[i - 1]), n1 = near(dirs[i + 1]), b = o.P.length; for (const [p, n] of [[prof[i], n0], [prof[i + 1], n1]]) { const l = Math.hypot(...n); for (let s = 0; s < seg; s++) { const a = (s / seg) * Math.PI * 2, C = Math.cos(a), S = Math.sin(a); o.P.push([c[0] + p[0], c[1] + p[1] * C, c[2] + p[1] * S]); o.N.push([n[0] / l, (n[1] / l) * C, (n[1] / l) * S]); } } for (let s = 0; s < seg; s++) { const e = (s + 1) % seg, q = [b + s, b + seg + s, b + seg + e, b + e]; o.F.push([q[0], q[2], q[1]], [q[0], q[3], q[2]]); } });
  return fix(o);
}
function fix(o) { o.F = o.F.filter((t) => { const [a, b, c] = t.map((i) => o.P[i]); return Math.hypot(...cross(sub(b, a), sub(c, a))) > 1e-10; }).map((t) => { const [a, b, c] = t.map((i) => o.P[i]), n = cross(sub(b, a), sub(c, a)), m = add(add(o.N[t[0]], o.N[t[1]]), o.N[t[2]]); return dot(n, m) < 0 ? [t[0], t[2], t[1]] : t; }); return o; }
const cat = (p, i, t) => { const a = p[Math.max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.min(p.length - 1, i + 2)]; return b.map((_, k) => 0.5 * (2 * b[k] + (c[k] - a[k]) * t + (2 * a[k] - 5 * b[k] + 4 * c[k] - d[k]) * t * t + (3 * b[k] - a[k] - 3 * c[k] + d[k]) * t * t * t)); };
export const curve = (pts, n = 5) => { const o = []; for (let i = 0; i < pts.length - 1; i++) for (let j = 0; j < n; j++) o.push(cat(pts, i, j / n)); o.push(pts[pts.length - 1]); return o; };
export function tube(path, r, sides = 8, cap = true) {
  const o = { P: [], N: [], F: [] }, R = (i) => (typeof r === 'function' ? r(i / (path.length - 1)) : r); let u = null;
  path.forEach((p, i) => { const t = nrm(sub(path[Math.min(path.length - 1, i + 1)], path[Math.max(0, i - 1)])); if (!u) u = nrm(cross(t, Math.abs(t[1]) < 0.9 ? [0, 1, 0] : [1, 0, 0])); u = nrm(add(u, t, -dot(u, t))); const v = cross(t, u); for (let s = 0; s < sides; s++) { const a = (s / sides) * Math.PI * 2, n = add(u.map((q) => q * Math.cos(a)), v, Math.sin(a)); o.P.push(add(p, n, R(i))); o.N.push(n); } if (i) for (let s = 0; s < sides; s++) { const b = (i - 1) * sides, e = (s + 1) % sides; o.F.push([b + s, b + sides + e, b + sides + s], [b + s, b + e, b + sides + e]); } });
  if (cap) for (const [i, sgn] of [[0, -1], [path.length - 1, 1]]) { const t = nrm(sub(path[Math.min(path.length - 1, i + 1)], path[Math.max(0, i - 1)])).map((v) => v * sgn), b = o.P.length; o.P.push(path[i]); o.N.push(t); for (let s = 0; s < sides; s++) { o.P.push(o.P[i * sides + s]); o.N.push(t); } for (let s = 0; s < sides; s++) o.F.push([b, b + 1 + s, b + 1 + ((s + 1) % sides)]); }
  return fix(o);
}
export const helix = (a, b, R, r, turns, sides = 6, step = 12) => { const d = nrm(sub(b, a)), u = nrm(cross(d, [1, 0, 0])), v = cross(d, u), L = Math.hypot(...sub(b, a)), p = [], n = Math.round(turns * step); for (let i = 0; i <= n; i++) { const t = i / n, q = t * turns * Math.PI * 2; p.push(add(add(add(a, d, L * t), u, Math.cos(q) * R), v, Math.sin(q) * R)); } return tube(p, r, sides); };
// mudguard: curved strip round axle c, angles from the top (+ = forward); x range lets a stripe sit on top
export function fender(c, R, w, a0, a1, crown, nA = 22, x0 = -1, x1 = 1, lift = 0) {
  const nX = Math.max(2, Math.round(6 * (x1 - x0) / 2)), o = { P: [], N: [], F: [] }, th = lift ? 0 : 0.010, sheet = (s, flip) => { const b = o.P.length; for (let i = 0; i <= nA; i++) for (let j = 0; j <= nX; j++) { const t = i / nA, u = x0 + (x1 - x0) * (j / nX), end = Math.max(0, 1 - Math.min(t, 1 - t) * 14), W = w * Math.sqrt(1 - end * end * 0.45), a = a0 + (a1 - a0) * t, r = R + lift - u * u * crown - s, k = (2 * u * crown) / W, l = Math.hypot(1, k), S = flip ? -1 : 1; o.P.push([c[0] + u * W, c[1] + r * Math.cos(a), c[2] + r * Math.sin(a)]); o.N.push([(S * k) / l, (S * Math.cos(a)) / l, (S * Math.sin(a)) / l]); } for (let i = 0; i < nA; i++) for (let j = 0; j < nX; j++) { const q = b + i * (nX + 1) + j; o.F.push([q, q + 1, q + nX + 2], [q, q + nX + 2, q + nX + 1]); } return b; };
  sheet(0, false); if (lift) return fix(o); const n = (nA + 1) * (nX + 1); sheet(th, true); const rim = []; for (let i = 0; i <= nA; i++) rim.push(i * (nX + 1)); for (let j = 1; j <= nX; j++) rim.push(nA * (nX + 1) + j); for (let i = nA - 1; i >= 0; i--) rim.push(i * (nX + 1) + nX); for (let j = nX - 1; j > 0; j--) rim.push(j);
  const pts = rim.map((i) => o.P[i].map((v, k) => (v + o.P[i + n][k]) / 2)); pts.push(pts[0]); return join(fix(o), tube(pts, 0.0095, 5, false));
}
// block in a frame: centre c, half sizes h, axes ax ay az; top (ay+) shrinks by taper; no bottom face
export function block(c, h, ax, ay, az, taper = 0.8, bottom = false) {
  const o = { P: [], N: [], F: [] }, at = (x, y, z) => { const k = y > 0 ? taper : 1; return add(add(add(c, ax, x * h[0] * k), ay, y * h[1]), az, z * h[2] * k); }, face = (q) => { const p = q.map((v) => at(...v)), n = nrm(cross(sub(p[1], p[0]), sub(p[2], p[0]))), m = dot(n, sub(p[0], c)) < 0 ? n.map((v) => -v) : n, b = o.P.length; p.forEach((v) => { o.P.push(v); o.N.push(m); }); o.F.push([b, b + 1, b + 2], [b, b + 2, b + 3]); };
  face([[-1, 1, -1], [1, 1, -1], [1, 1, 1], [-1, 1, 1]]); face([[-1, -1, 1], [1, -1, 1], [1, 1, 1], [-1, 1, 1]]); face([[-1, -1, -1], [1, -1, -1], [1, 1, -1], [-1, 1, -1]]); face([[1, -1, -1], [1, -1, 1], [1, 1, 1], [1, 1, -1]]); face([[-1, -1, -1], [-1, -1, 1], [-1, 1, 1], [-1, 1, -1]]); if (bottom) face([[-1, -1, -1], [1, -1, -1], [1, -1, 1], [-1, -1, 1]]);
  return fix(o);
}
// box with cut edges that shine like rounded ones, 44 triangles; ax, ay and az turn it
export function bevel(c, h, b = 0.01, ax = [1, 0, 0], ay = [0, 1, 0], az = [0, 0, 1]) {
  const o = { P: [], N: [], F: [] }, A = [ax, ay, az], id = {}, S = [-1, 1]; b = Math.min(b, ...h.map((v) => v * 0.9));
  const at = (q) => q.reduce((p, v, k) => add(p, A[k], v), c), key = (f, q) => f + ':' + q.join();
  for (const f of [0, 1, 2]) for (const x of S) for (const y of S) for (const z of S) { const q = [x, y, z]; id[key(f, q)] = o.P.length; o.P.push(at(q.map((v, k) => v * (k === f ? h[k] : h[k] - b)))); o.N.push(A[f].map((v) => v * q[f])); }
  const g = (f, x, y, z) => id[key(f, [x, y, z])], quad = (a, d, e, k) => o.F.push([a, d, e], [a, e, k]);
  for (const s of S) { quad(g(0, s, -1, -1), g(0, s, 1, -1), g(0, s, 1, 1), g(0, s, -1, 1)); quad(g(1, -1, s, -1), g(1, 1, s, -1), g(1, 1, s, 1), g(1, -1, s, 1)); quad(g(2, -1, -1, s), g(2, 1, -1, s), g(2, 1, 1, s), g(2, -1, 1, s)); }
  for (const s of S) for (const t of S) { quad(g(0, s, t, -1), g(0, s, t, 1), g(1, s, t, 1), g(1, s, t, -1)); quad(g(0, s, -1, t), g(0, s, 1, t), g(2, s, 1, t), g(2, s, -1, t)); quad(g(1, -1, s, t), g(1, 1, s, t), g(2, 1, s, t), g(2, -1, s, t)); }
  for (const x of S) for (const y of S) for (const z of S) o.F.push([g(0, x, y, z), g(1, x, y, z), g(2, x, y, z)]);
  return fix(o);
}
// surface from a function of u, v in 0..1; two sided when both is set
export function sheet(fn, nu, nv, both = true) {
  const o = { P: [], N: [], F: [] }, e = 1e-3; for (const s of both ? [1, -1] : [1]) { const b = o.P.length; for (let i = 0; i <= nu; i++) for (let j = 0; j <= nv; j++) { const u = i / nu, v = j / nv, p = fn(u, v), a = sub(fn(Math.min(1, u + e), v), fn(Math.max(0, u - e), v)), c = sub(fn(u, Math.min(1, v + e)), fn(u, Math.max(0, v - e))), n = nrm(cross(a, c)).map((q) => q * s); o.P.push(add(p, n, both ? 0.003 : 0)); o.N.push(n); } for (let i = 0; i < nu; i++) for (let j = 0; j < nv; j++) { const q = b + i * (nv + 1) + j; o.F.push([q, q + 1, q + nv + 2], [q, q + nv + 2, q + nv + 1]); } } return fix(o);
}
export const spin = (g, n, axis = 2, c = [0, 0, 0]) => join(...Array.from({ length: n }, (_, i) => { const a = (i / n) * Math.PI * 2, C = Math.cos(a), S = Math.sin(a), r = axis === 2 ? (v) => [v[0] * C - v[1] * S, v[0] * S + v[1] * C, v[2]] : (v) => [v[0], v[1] * C - v[2] * S, v[1] * S + v[2] * C]; return { P: g.P.map((p) => add(r(sub(p, c)), c)), N: g.N.map(r), F: g.F }; }));
