// node build.mjs [names...]   bakes riders and machines in parallel into Assets/Resources/Crafted (hi and lo)
import { Worker, isMainThread, workerData, parentPort } from 'node:worker_threads'; import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url)), out = path.join(here, '../../Assets/Resources/Crafted');
if (isMainThread) {
  const { RIDERS } = await import('./riders.js'), { MACHINES } = await import('./machines.js'), { SETS } = await import('./sets.js'), all = [...Object.keys(RIDERS).map((id) => ['Rider_' + id, 'rider', id]), ...Object.keys(MACHINES).map((id) => ['Machine_' + id, 'machine', id]), ...Object.keys(SETS).map((id) => ['Set_' + id, 'set', id])], want = process.argv.slice(2), jobs = all.filter((j) => !want.length || want.includes(j[2])).flatMap((j) => [[...j, 1], [...j, 0.33]]); fs.mkdirSync(out, { recursive: true });
  let i = 0; const next = () => new Promise((ok) => { const j = jobs[i++]; if (!j) return ok(); const w = new Worker(fileURLToPath(import.meta.url), { workerData: j }); w.on('message', (m) => console.log(m)); w.on('error', (e) => { console.log(j[0], 'FAILED', e.stack.split('\n').slice(0, 3).join(' ')); process.exitCode = 1; }); w.on('exit', () => ok(next())); });
  await Promise.all(Array.from({ length: Math.max(2, Math.min(10, os.cpus().length - 4)) }, next));
} else {
  const [name, kind, id, detail] = workerData, t = Date.now(), { bake, pack } = await import('./bake.js'), model = kind === 'rider' ? (await import('./riders.js')).buildRider(id) : kind === 'set' ? (await import('./sets.js')).SETS[id]() : (await import('./machines.js')).MACHINES[id](), b = bake(model, detail), d = pack(b), f = `${name}_${detail < 1 ? 'lo' : 'hi'}.bytes`;
  fs.writeFileSync(path.join(out, f), d); parentPort.postMessage(`${f} ${(d.length / 1024) | 0} KB  tris ${Object.entries(b.stats).map(([k, v]) => k + ' ' + v).join(', ')}  ${((Date.now() - t) / 1000).toFixed(1)}s`);
}
