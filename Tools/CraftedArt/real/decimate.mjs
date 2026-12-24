// node decimate.mjs in.json out.json   {P,F,R(region per face),target} -> {P,F,R}; region borders are kept
import fs from 'node:fs'; import { decimate } from '../sdf.js';
const o = JSON.parse(fs.readFileSync(process.argv[2])), res = o.map((q) => { let i = 0; const r = q.R; const d = decimate({ P: q.P, F: q.F }, q.target, () => r[i++ % r.length], q.cap ?? Infinity); return { P: d.P, F: d.F, R: d.R }; }); fs.writeFileSync(process.argv[3], JSON.stringify(res)); console.log(res.map((r) => r.F.length).join(' '));
