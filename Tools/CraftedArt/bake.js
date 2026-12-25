import { mesh, decimate, grad, clamp } from './sdf.js';
const segD = (p, [a, b]) => { const d = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], q = [p[0] - a[0], p[1] - a[1], p[2] - a[2]], t = clamp((q[0] * d[0] + q[1] * d[1] + q[2] * d[2]) / (d[0] ** 2 + d[1] ** 2 + d[2] ** 2 || 1)); return Math.hypot(q[0] - d[0] * t, q[1] - d[1] * t, q[2] - d[2] * t); };
const swap = (n) => (n.endsWith('R') ? n.slice(0, -1) + 'L' : n);
const mir = (p) => [-p[0], p[1], p[2]];
// Turns part descriptions into vertex buffers. detail 1 = hi, about 0.33 = lo. Skinned models group by section, machines by node.
export function bake(model, detail = 1, only = null) {
  const names = model.nodes.map((n) => n.name), out = {}, lo = detail < 1, solid = model.parts.filter((p) => p.f && !p.noAO && !['vest', 'scarf', 'flycap'].includes(p.sec) && !p.mat.glass);
  const occl = (p, n, sec) => { let o = 0; const L = solid.filter((q) => { const m = 0.12; return (model.rigid || q.sec === sec || q.sec === 'body' || q.sec === 'face') && !(sec === 'body' && q.sec === 'helmet') && p[1] > q.lo[1] - m && p[1] < q.hi[1] + m && p[2] > q.lo[2] - m && p[2] < q.hi[2] + m && (q.mirror ? Math.abs(p[0]) : p[0]) < q.hi[0] + m && (q.mirror ? Math.abs(p[0]) : p[0]) > q.lo[0] - m; }); for (const [t, w] of [[0.012, 1], [0.03, 0.7], [0.065, 0.45], [0.12, 0.25]]) { const x = p[0] + n[0] * t, y = p[1] + n[1] * t, z = p[2] + n[2] * t; let d = t; for (const q of L) { const e = q.f(q.mirror ? Math.abs(x) : x, y, z); if (e < d) d = e; } o += w * clamp((t - d) / t); } return clamp(1 - o * 0.52, 0.28, 1); };
  const stats = {};
  for (const [qi, q] of model.parts.entries()) {
    if ((lo && q.hiOnly) || (only && !only.includes(qi))) continue; const sec = q.node ?? q.sec, key = sec + (q.mat?.glass ? '_glass' : ''), S = (out[key] ??= { name: sec, glass: q.mat?.glass ? 1 : 0, pos: [], nor: [], col: [], ext: [], ...(model.rigid ? { node: names.indexOf(sec) } : { bi: [], bw: [] }), idx: [] });
    if (q.eye) { eye(S, q, names, detail); continue; }
    const regs = q.regions ?? [], mats = [q.mat, ...regs.map((g) => g.m)], reg = (p) => { let r = 0; regs.forEach((g, i) => { if (g.g(...p) > 0) r = i + 1; }); return r; }; let d;
    if (q.raw) { const g = lo && q.rawLo ? q.rawLo : q.raw; d = { P: g.P, F: g.F, R: g.F.map((t) => (regs.length ? reg([0, 1, 2].map((i) => (g.P[t[0]][i] + g.P[t[1]][i] + g.P[t[2]][i]) / 3)) : 0)), N: g.N }; }
    else d = decimate(mesh(q.f, q.lo, q.hi, q.h * (lo ? 1.45 : 1), regs.map((g) => g.g)), Math.round(q.tris * detail), reg, (q.cap ?? Infinity) * (lo ? 12 : 1));
    stats[key] = (stats[key] ?? 0) + d.F.length * (q.mirror ? 2 : 1);
    for (const side of q.mirror ? [1, -1] : [1]) { const seen = new Map(), bones = q.bones?.map((b) => (side < 0 ? swap(b) : b)); d.F.forEach((t, fi) => { const R = d.R[fi], v = t.map((vi) => { const k = vi * 64 + R; if (seen.has(k)) return seen.get(k); const p0 = d.P[vi], n0 = d.N ? d.N[vi] : grad(q.f, ...p0), p = side < 0 ? mir(p0) : p0, n = side < 0 ? mir(n0) : n0, M = mats[R], ao = q.noAO ? q.ao ?? 0.9 : occl(p, n, q.sec), id = S.pos.length / 3; S.pos.push(...p); S.nor.push(...n); S.col.push(...M.c.map((c) => Math.round(clamp(c) * 255)), Math.round(M.s * 255)); S.ext.push(Math.round(M.m * 255), Math.round(M.p * 255), Math.round(ao * 255), Math.round(M.g * 255));
      if (S.bi) { let w = bones.map((b) => [names.indexOf(b), 1 / (segD(p, model.seg[b]) + 0.012) ** (q.sharp ?? 4.5)]).sort((a, b) => b[1] - a[1]).slice(0, 4); const T = w.reduce((a, b) => a + b[1], 0); w = w.map(([b, x]) => [b, Math.round((x / T) * 255)]); w[0][1] += 255 - w.reduce((a, b) => a + b[1], 0); while (w.length < 4) w.push([0, 0]); S.bi.push(...w.map((x) => x[0])); S.bw.push(...w.map((x) => x[1])); } seen.set(k, id); return id; }); if (side < 0) S.idx.push(v[0], v[2], v[1]); else S.idx.push(...v); }); }
  }
  return { nodes: model.nodes, sections: Object.values(out), stats };
}
// joins bakes of the same model made with different part lists
export function merge(list) {
  const out = {}, stats = {}; for (const b of list) { for (const [k, v] of Object.entries(b.stats)) stats[k] = (stats[k] ?? 0) + v; for (const s of b.sections) { const o = (out[s.name + s.glass] ??= { ...s, pos: [], nor: [], col: [], ext: [], ...(s.bi ? { bi: [], bw: [] } : {}), idx: [] }), n = o.pos.length / 3; for (const k of ['pos', 'nor', 'col', 'ext', 'bi', 'bw']) if (s[k]) for (const v of s[k]) o[k].push(v); for (const i of s.idx) o.idx.push(i + n); } }
  return { nodes: list[0].nodes, sections: Object.values(out), stats };
}
const hx = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
function eye(S, q, names, detail) { // rings round the forward axis: pupil, iris, white; then a small highlight
  const seg = detail < 1 ? 10 : 20, ir = hx(q.iris), A = [0, 13, 13.01, 27, 27.01, 32, 32.01, 55, 80, 105].map((a) => (a * Math.PI) / 180), col = [[14, 11, 11], [14, 11, 11], ir.map((v) => v * 0.8), ir.map((v) => Math.min(255, v * 1.5)), ir.map((v) => v * 0.4), ir.map((v) => v * 0.4), [248, 246, 242], [246, 243, 238], [232, 222, 216], [205, 180, 170]], b0 = S.pos.length / 3, h = names.indexOf('head'), out = Math.sign(q.c[0]) * 0.03;
  const put = (n, r, c, g) => { const l = Math.hypot(...n); n = n.map((v) => v / l); S.pos.push(...q.c.map((v, j) => v + n[j] * r)); S.nor.push(...n); S.col.push(...c.map(Math.round), 240); S.ext.push(0, 0, 235, g); S.bi.push(h, 0, 0, 0); S.bw.push(255, 0, 0, 0); };
  A.forEach((a, r) => { for (let i = 0; i < seg; i++) { const f = (i / seg) * Math.PI * 2, z = Math.cos(a); put([Math.sin(a) * Math.cos(f) + out * z, Math.sin(a) * Math.sin(f) - 0.02 * z, z], q.r, col[r], 0); } });
  for (let r = 0; r < A.length - 1; r++) for (let i = 0; i < seg; i++) { const a = b0 + r * seg + i, b = b0 + r * seg + ((i + 1) % seg), c = a + seg, d = b + seg; S.idx.push(a, c, b, b, c, d); }
  const h0 = S.pos.length / 3, cx = 0.17 + out, cy = 0.20; put([cx, cy, 0.95], q.r * 1.012, [255, 255, 255], 150); for (let i = 0; i < 8; i++) { const f = (i / 8) * Math.PI * 2; put([cx + Math.cos(f) * 0.085, cy + Math.sin(f) * 0.085, 0.95], q.r * 1.012, [255, 255, 255], 150); } for (let i = 0; i < 8; i++) S.idx.push(h0, h0 + 1 + i, h0 + 1 + ((i + 1) % 8));
}
// ---- file format, see docs/NEXT.md section 3 ----
export function pack(b) {
  const B = [], u8 = (v) => B.push(v & 255), i32 = (v) => { for (let i = 0; i < 4; i++) B.push((v >> (i * 8)) & 255); }, dv = new DataView(new ArrayBuffer(4)), f32 = (v) => { dv.setFloat32(0, v, true); for (let i = 0; i < 4; i++) B.push(dv.getUint8(i)); }, str = (s) => { u8(s.length); for (const c of s) u8(c.charCodeAt(0)); };
  i32(0x54465243); i32(1); i32(b.nodes.length); for (const n of b.nodes) { str(n.name); i32(n.parent); n.p.forEach(f32); } i32(b.sections.length);
  for (const s of b.sections) { const n = s.pos.length / 3; str(s.name); i32(n); s.pos.forEach(f32); s.nor.forEach(f32); s.col.forEach(u8); s.ext.forEach(u8); u8(s.bi ? 1 : 0); if (s.bi) { s.bi.forEach(u8); s.bw.forEach(u8); } else i32(s.node); u8(s.glass); i32(s.idx.length); const w = n > 65535; u8(w ? 1 : 0); for (const i of s.idx) { u8(i); u8(i >> 8); if (w) { u8(i >> 16); u8(i >> 24); } } }
  return Uint8Array.from(B);
}
