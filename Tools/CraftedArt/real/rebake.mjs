// node rebake.mjs [names...]   bakes the vehicle shapes on a finer grid (smooth rims) into source/veh/, the input of skin.py
import { Worker, isMainThread, workerData, parentPort } from 'node:worker_threads'; import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url)), out = path.join(here, 'source/veh');
if (isMainThread) {
  const { MACHINES } = await import('../machines.js'), { CONCEPTS } = await import('../fleet.js'), want = process.argv.slice(2), names = Object.keys({ ...MACHINES, ...CONCEPTS }).filter((n) => n !== 'roadster' && !n.endsWith('_up') && (!want.length || want.includes(n))), jobs = names.flatMap((n) => [[n, 'hi'], [n, 'lo']]); fs.mkdirSync(out, { recursive: true }); let i = 0;
  const next = () => new Promise((ok) => { const j = jobs[i++]; if (!j) return ok(); const w = new Worker(fileURLToPath(import.meta.url), { workerData: j }); w.on('message', (m) => console.log(m)); w.on('error', (e) => { console.log(j.join(' '), 'FAILED', e.stack.split('\n').slice(0, 3).join(' ')); process.exitCode = 1; }); w.on('exit', () => ok(next())); });
  await Promise.all(Array.from({ length: 6 }, next));
} else {
  const [name, q] = workerData, t = Date.now(), { bake, pack } = await import('../bake.js'), { MACHINES } = await import('../machines.js'), { MODERN } = await import('../modern.js'), { CONCEPTS, rig } = await import('../fleet.js'), fleet = !!CONCEPTS[name], modern = !!MODERN[name] || fleet, m = fleet ? rig(name, q === 'hi' ? 2 : 1) : name === 'tank' ? (await import('./tank.mjs')).buildRealTank() : MACHINES[name](), fine = modern ? 1 : q === 'hi' ? 0.62 : 0.75, more = modern ? 1 : { speedboat: 2, riverboat: 2.2, stuntplane: 1.8, tank: 1 }[name] ?? 1.12; // the simple ones may use more triangles
  for (const p of m.parts) if (p.h) { p.h *= fine; p.tris = Math.round(p.tris * more); }
  const b = bake(m, q === 'hi' ? 1 : fleet ? 0.3 : 0.34), d = pack(b); fs.writeFileSync(path.join(out, `Machine_${name}_${q}.bytes`), d); parentPort.postMessage(`${name}_${q} ${(d.length / 1024) | 0} KB, ${Object.values(b.stats).reduce((a, v) => a + v, 0)} triangles, ${((Date.now() - t) / 1000).toFixed(1)} s`);
}
