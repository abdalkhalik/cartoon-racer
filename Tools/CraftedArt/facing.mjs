// node facing.mjs [folder] [name...]   finds surfaces that face the wrong way: the game does not draw the back of a surface,
// so a rim, a disc or a cap whose outline runs the wrong way round leaves a hole or shows its far wall.
// Looks at the finished files (Machine_, Rider_, Set_, both looks) from 40 sides, with and without backs. No name = every file.
// "name+name_up" looks at a vehicle with all its bolt-on parts, "name_real" at the real look.
// Prints the share of the picture that is a back side with the parts behind it, and parts whose normals point the wrong way (they
// are lit from the wrong side). Up to 0.3 % back sides are normal (inside of a tyre, thin edges), more in the simple bolt-on parts
// alone: their tubes are open where they meet the vehicle.
import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url'; import { isMainThread, parentPort, Worker, workerData } from 'node:worker_threads';
const args = isMainThread ? process.argv.slice(2) : [], N = 640, DEEP = 0.004, other = isMainThread ? !!args[0] && /[\\/]/.test(args[0]) : workerData.other, dir = isMainThread ? (other ? args.shift() : path.join(path.dirname(fileURLToPath(import.meta.url)), '../../Assets/Resources/Crafted')) : workerData.dir, fileOf = (n, q) => path.join(dir, `${/^(Rider|Set)_/.test(n) ? '' : 'Machine_'}${n}_${q}.bytes`);
function read(f) {
  const b = fs.readFileSync(f), dv = new DataView(b.buffer, b.byteOffset, b.length); let o = 8; const i32 = () => ((o += 4), dv.getInt32(o - 4, true)), f32 = () => ((o += 4), dv.getFloat32(o - 4, true)), str = () => { const n = b[o++]; o += n; return b.toString('latin1', o - n, o); };
  const v = dv.getInt32(4, true); if (v !== 1 && v !== 2) throw new Error('unknown version of ' + f);
  const nodes = Array.from({ length: i32() }, () => ({ name: str(), parent: i32(), p: [f32(), f32(), f32()] })), secs = Array.from({ length: i32() }, () => { const name = str(), n = i32(), pos = Float32Array.from({ length: n * 3 }, f32), nor = Float32Array.from({ length: n * 3 }, f32), col = b.subarray(o, o + n * 4); o += n * (v === 2 ? 18 : 8); if (b[o++]) o += n * 8; else o += 4; const glass = b[o++], c = i32(), w = b[o++], idx = Array.from({ length: c }, () => ((o += w ? 4 : 2), w ? dv.getUint32(o - 4, true) : dv.getUint16(o - 2, true))); return { name, pos, nor, col, glass, idx }; });
  if (o !== b.length) throw new Error('wrong length of ' + f); return { nodes, secs };
}
const triangles = (s, tag, T) => { for (let k = 0; k < s.idx.length; k += 3) { const v = [0, 1, 2].map((j) => { const i = s.idx[k + j] * 3; return [s.pos[i], s.pos[i + 1], s.pos[i + 2]]; }), u = v[1].map((x, i) => x - v[0][i]), w = v[2].map((x, i) => x - v[0][i]), m = [0, 1, 2].map((a) => s.nor[s.idx[k] * 3 + a] + s.nor[s.idx[k + 1] * 3 + a] + s.nor[s.idx[k + 2] * 3 + a]), n = [u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0]], c = s.idx[k] * 4; T.push({ v, n, area: Math.hypot(...n), s: Math.sign(n[0] * m[0] + n[1] * m[1] + n[2] * m[2]), tag: tag ?? `${s.name} #${[0, 1, 2].map((j) => s.col[c + j].toString(16).padStart(2, '0')).join('')}`, own: tag !== undefined }); } };
async function look(want, q) {
  const { MACHINES } = await import('./machines.js'), { bake } = await import('./bake.js'), T = [], names = want.split('+'); for (const n of names) for (const s of read(fileOf(n, q)).secs) if (!s.glass) triangles(s, undefined, T);
  const sign = Math.sign(T.reduce((a, t) => a + t.s, 0)), lit = {};
  // the raw parts once more, one by one, only to give a hole the number of its part (order of the K.G / K.T calls); not for
  // another folder, which may hold models from other sources (real/source/veh: the real tank)
  if (!other) for (const n of names) if (MACHINES[n]) { const m = MACHINES[n](); m.parts.forEach((p, i) => { if (p.f || p.mat?.glass) return; let b; try { b = bake(m, q === 'hi' ? 1 : 0.33, [i]); } catch { return; } for (const s of b.sections) triangles(s, `${names.length > 1 ? n + ' ' : ''}part ${i} ${p.node ?? p.sec} #${[0, 1, 2].map((j) => s.col[j].toString(16).padStart(2, '0')).join('')}`, T); }); }
  let sum = 0, off = 0; for (const t of T) { const p = (lit[t.tag] ??= [0, 0]); p[0] += t.area; if (t.s * sign < 0) p[1] += t.area; if (!t.own) { sum += t.area; if (t.s * sign < 0) off += t.area; } }
  const wrong = Object.entries(lit).filter(([, p]) => p[1] > p[0] * 0.6 && p[1] > 1e-4).map(([k]) => k); if (off > sum * 0.03) wrong.push(`${(off / sum * 100).toFixed(1)} % of the whole surface`); // a few thin folded plates of the simple versions are normal
  const lo = [9, 9, 9], hi = [-9, -9, -9]; for (const t of T) if (!t.own) for (const v of t.v) for (let i = 0; i < 3; i++) { lo[i] = Math.min(lo[i], v[i]); hi[i] = Math.max(hi[i], v[i]); }
  const mid = lo.map((v, i) => (v + hi[i]) / 2), R = Math.hypot(...hi.map((v, i) => v - lo[i])) / 2, bad = {}, good = {}; let seen = 0, holes = 0;
  for (const el of [4, 22, 50, 80]) for (let h = 0; h < 10; h++) {
    const a = (h + (el === 22 ? 0.5 : 0)) * 36 * Math.PI / 180, e = el * Math.PI / 180, d = [Math.cos(e) * Math.sin(a), Math.sin(e), Math.cos(e) * Math.cos(a)], r = [Math.cos(a), 0, -Math.sin(a)], u = [d[1] * r[2] - d[2] * r[1], d[2] * r[0] - d[0] * r[2], d[0] * r[1] - d[1] * r[0]], all = new Float32Array(N * N).fill(-1e9), drawn = new Float32Array(N * N).fill(-1e9), id = new Int32Array(N * N).fill(-1), S = N / 2 / R;
    T.forEach((t, k) => { // first every triangle of the files, then the raw parts: those only change the name
      t.front = sign * (t.n[0] * d[0] + t.n[1] * d[1] + t.n[2] * d[2]) > 0; const [A, B, C] = t.v.map((v) => { const x = v[0] - mid[0], y = v[1] - mid[1], z = v[2] - mid[2]; return [N / 2 + S * (x * r[0] + y * r[1] + z * r[2]), N / 2 - S * (x * u[0] + y * u[1] + z * u[2]), x * d[0] + y * d[1] + z * d[2]]; }), D = (B[0] - A[0]) * (C[1] - A[1]) - (C[0] - A[0]) * (B[1] - A[1]); if (Math.abs(D) < 1e-6) return;
      const x0 = Math.max(0, Math.ceil(Math.min(A[0], B[0], C[0]))), x1 = Math.min(N - 1, Math.floor(Math.max(A[0], B[0], C[0]))), y0 = Math.max(0, Math.ceil(Math.min(A[1], B[1], C[1]))), y1 = Math.min(N - 1, Math.floor(Math.max(A[1], B[1], C[1])));
      for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const b1 = ((x - A[0]) * (C[1] - A[1]) - (C[0] - A[0]) * (y - A[1])) / D, b2 = ((B[0] - A[0]) * (y - A[1]) - (x - A[0]) * (B[1] - A[1])) / D; if (b1 < 0 || b2 < 0 || b1 + b2 > 1) continue; const z = A[2] + b1 * (B[2] - A[2]) + b2 * (C[2] - A[2]), i = y * N + x; if (t.own) { if (id[i] >= 0 && Math.abs(z - all[i]) < 5e-4 && t.front === T[id[i]].front) id[i] = k; continue; } if (z > all[i]) { all[i] = z; id[i] = k; } if (t.front && z > drawn[i]) drawn[i] = z; }
    });
    for (let i = 0; i < N * N; i++) { if (id[i] < 0) continue; seen++; const t = T[id[i]]; if (t.front) { good[t.tag] = (good[t.tag] ?? 0) + 1; continue; } if (all[i] - drawn[i] < DEEP) continue; holes++; bad[t.tag] = (bad[t.tag] ?? 0) + 1; }
  }
  const top = (o, sum, min) => Object.entries(o).sort((a, b) => b[1] - a[1]).filter(([, n]) => n / sum > min).slice(0, 8).map(([k, n]) => `${k} ${(n / sum * 100).toFixed(2)}`).join('; ');
  return `${(holes / seen * 100).toFixed(2).padStart(5)} %  ${want}_${q}   ${top(bad, seen, 2e-4)}${wrong.length ? `   LIT FROM THE WRONG SIDE: ${wrong.join('; ')}` : ''}`;
}
if (isMainThread) {
  const names = args.length ? args : [...new Set(fs.readdirSync(dir).filter((f) => /^(Machine|Rider|Set)_.*_hi\.bytes$/.test(f)).map((f) => f.replace(/^Machine_/, '').replace(/_hi\.bytes$/, '')))], jobs = names.flatMap((n) => ['hi', 'lo'].map((q) => [n, q])), out = [];
  await Promise.all(Array.from({ length: Math.min(8, jobs.length) }, () => new Promise((ok, no) => { const w = new Worker(fileURLToPath(import.meta.url), { workerData: { dir, other } }), next = () => { const j = jobs.shift(); if (j) w.postMessage(j); else { w.terminate(); ok(); } }; w.on('message', (m) => { out.push(m); next(); }); w.on('error', no); next(); })));
  console.log(out.sort((a, b) => parseFloat(b) - parseFloat(a)).join('\n'));
} else parentPort.on('message', async ([n, q]) => { let r; try { r = await look(n, q); } catch (e) { r = ` 99 %  ${n}_${q} ${e.message}`; } parentPort.postMessage(r); });
