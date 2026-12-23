import { buildBike } from './bike.js'; import { buildBoat, buildBuggy, buildPlane, buildSpeedboat, buildTank } from './machines2.js'; import { CARS } from './cars.js'; import { UPGRADES } from './upgrades.js';
export const MACHINES = { scrambler: buildBike, buggy: buildBuggy, speedboat: buildSpeedboat, riverboat: buildBoat, stuntplane: buildPlane, tank: buildTank, ...CARS, ...UPGRADES };
