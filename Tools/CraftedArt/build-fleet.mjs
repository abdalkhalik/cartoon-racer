// Serial by design. Pass vehicle keys to rebuild individual models.
import fs from 'node:fs';
import { CONCEPTS, anchors, rig } from './fleet.js';
import { kit, GOLD, STEEL, CHROME } from './kit.js';
import { bake, pack } from './bake.js';

// Three stages of exhaust tips, traction guards, shock braces and bumper protection.
function upgrades([x,y,z]) {
  y = Math.max(y, .40);
  const K = kit(), nodes = [{name:'body',parent:-1,p:[0,0,0]}];
  for (const kind of ['engine','tyres','springs','body']) {
    for (let step=1; step<=3; ++step) {
      const name = 'up_' + kind + '_' + step;
      nodes.push({name,parent:0,p:[0,0,0]});
      const mat = [null,STEEL,CHROME,GOLD][step];
      for (const side of [-1,1]) {
        const u = side*x, dy = step*.065;
        const rail = (a,b,r) => K.T(name,[a,b],r,mat,1,10);
        if (kind==='engine') {
          const pipe = side*(x-.115*step);
          rail([pipe,y-.145,z+.36],[pipe,y-.145,z-.135],.052);
        }
        if (kind==='tyres') rail([u,y-.11-dy,z+.43],[u,y-.11-dy,z-.03],.031);
        if (kind==='springs') rail([u,y-.23,z+.095*step],[u*.56,y+.12,z+.095*step],.029);
        if (kind==='body') rail([0,y+dy,z-.025],[u,y+dy,z+.04],.033);
      }
    }
  }
  return {rigid:1,nodes,parts:K.parts};
}

const keys = process.argv.slice(2).filter(key => !key.startsWith("--"));
for (const key of Object.keys(CONCEPTS)) {
  if (keys.length && !keys.includes(key)) continue;
  for (const [lod, detail, quality] of [['hi', 1, 2], ['lo', 0.27, 0]]) {
    const parts = bake(upgrades(anchors[key]), quality ? 1 : 0.33);
    fs.writeFileSync(new URL('../../Assets/Resources/Crafted/Machine_' + key + '_up_' + lod + '.bytes', import.meta.url), pack(parts));
    if (process.argv.includes("--parts")) continue;
    const mesh = bake(rig(key, quality), detail);
    if (mesh.sections.some(section => section.node < 0)) throw Error(key + ' has an unbound mesh');
    const file = new URL('../../Assets/Resources/Crafted/Machine_' + key + '_' + lod + '.bytes', import.meta.url);
    const data = pack(mesh);
    fs.writeFileSync(file, data);
    console.log(key, lod, data.length, Object.values(mesh.stats).reduce((a,b)=>a+b,0));
  }
}
