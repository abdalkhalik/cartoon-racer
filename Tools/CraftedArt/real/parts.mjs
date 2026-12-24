// node parts.mjs out.json   sculpted extras for realistic people: helmet, goggles, boots (same sculpting tools as the other riders, natural sizes)
import fs from 'node:fs'; import { RIDERS, buildRider } from '../riders.js'; import { bake } from '../bake.js'; import { rot, smax, U, box, cone } from '../sdf.js'; const both = (f) => (x, y, z) => f(Math.abs(x), y, z);
const out = {};
for (const [key, detail] of [['hi', 1], ['lo', 0.4]]) {
  RIDERS.layla_real = { ...RIDERS.layla, head: 0.98, peak: 0, a: '#b5141a', b: '#efe8da', boot: '#23211f', sole: '#c9bfae' };
  const m = buildRider('layla_real'), J = Object.fromEntries(m.nodes.map((n) => [n.name, n.p])), low = (q) => q.sec === 'body' && q.mirror && q.bones.some((b) => b.startsWith('foot'));
  { // round racing goggles: metal rims, leather pads, dark lenses
    const hs = 0.98, H = m.nodes.find((n) => n.name === 'head').p, C = [H[0], H[1] + 0.112 * hs, H[2] + 0.006 * hs], Lp = (x, y, z) => [C[0] + x * hs, C[1] + y * hs, C[2] + z * hs], hd = (f) => (x, y, z) => f((x - C[0]) / hs, (y - C[1]) / hs, (z - C[2]) / hs) * hs, o = [0.0355, 0.004, 0.1035];
    const oval = (x, y) => (Math.pow(Math.pow(Math.abs(x) / 0.0300, 2.5) + Math.pow(Math.abs(y + 0.0008 * 0) / 0.0245, 2.5), 1 / 2.5) - 1) * 0.026, side = (f) => both(rot(f, o, 0, 17, 0)), ringF = side((x, y, z) => smax(Math.abs(oval(x, y)) - 0.0026, Math.abs(z - 0.004) - 0.0042, 0.002)), padF = side((x, y, z) => smax(Math.abs(oval(x, y) - 0.0015) - 0.0055, Math.abs(z + 0.0085) - 0.0098, 0.004)), lensF = side((x, y, z) => smax(oval(x, y) + 0.0010, Math.abs(z - 0.0035 - 0.0035 * (1 - (x * x + y * y) / 0.0009)) - 0.0010, 0.0006)), nose = cone([-0.012, 0.007, 0.1115], [0.012, 0.007, 0.1115], 0.0030, 0.0030), lug = both(rot(box([0, 0, 0], [0.0070, 0.0085, 0.0030], 0.002), [0.0685, 0.004, 0.0890], 0, 52, 0)), M = (c, s, k, g) => ({ c, s, m: k, p: 0, g: 0, ...(g ? { glass: 1 } : {}) });
    m.parts = m.parts.filter((q) => q.sec !== 'goggles'); const add = (f, tris, mat, h) => m.parts.push({ sec: 'goggles', regions: [], f: hd(f), lo: Lp(-0.085, -0.035, 0.055), hi: Lp(0.085, 0.043, 0.125), h, tris, mat, bones: ['head'] });
    add(U(0.002, ringF, nose, lug), 1100, M([0.62, 0.60, 0.56], 0.78, 1), 0.0019); add(padF, 700, M([0.13, 0.08, 0.055], 0.38, 0), 0.0026); add(lensF, 260, M([0.05, 0.045, 0.04], 0.95, 0, 1), 0.0024); }
  m.parts = m.parts.filter((q) => ['helmet', 'goggles'].includes(q.sec) || low(q)); const b = bake(m, detail); out[key] = { J, nodes: m.nodes.map((n) => n.name), sections: b.sections, stats: b.stats };
}
fs.writeFileSync(process.argv[2], JSON.stringify(out)); console.log(JSON.stringify([out.hi.stats, out.lo.stats]), out.hi.J.head, out.hi.J.footR);
