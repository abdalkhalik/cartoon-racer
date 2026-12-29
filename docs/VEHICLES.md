# Garage and vehicle families

The garage has 21 choices. Each family remembers its own selection. The following eight vehicles use the handoff sculptures in `Tools/CraftedArt/fleet.js`. Run `node Tools/CraftedArt/build-fleet.mjs` to rebuild both detail levels and the upgrade parts. Append a key to rebuild one vehicle.

`fleet.js` makes each vehicle in three qualities. Quality 0 is the light model of level Low (5,000 to 11,000 triangles), quality 1 the rivals of the real look (7,000 to 16,000), quality 2 the player's own vehicle (20,000 to 47,000). The function with the vehicle's name holds the shape, `DETAILS` the small real parts: doors, hinges, lamps, plates, cables. Keep the node names, `anchors`, seats and wheel positions: the game finds wheels, steering, brake lights and upgrades through them. The colliders are in `FleetVisual.AddHull` and do not depend on the models.

The real look has its own models and pictures. From `Tools/CraftedArt/real/` run `node rebake.mjs <key>` and then `python skin.py <key>`. Panel gaps, rivets and wear are in `skin_cfg.py`. Look at the result with `render.mjs` and check the surfaces with `node facing.mjs <key>`.

| Vehicle | Family | ID and key | Coins | Ability |
| --- | --- | --- | ---: | --- |
| Tuk-tuk | Car | 5 `tuktuk` | 1,200 | Clear the lane up to 18 m ahead for 1.5 s. Rivals move up to 3 m within the road. Recharge takes 12 s. |
| Monster truck | Car | 6 `monster` | 1,800 | Drive through cones, rocks and crates. Contact slows cars below 1,000 kg to 60% for 0.8 s. |
| Go-kart | Car | 7 `kart` | 1,000 | Charge drift boost at 0.95 per second. |
| Ice-cream van | Car | 8 `icevan` | 1,200 | Throw three scoops behind you every 10 s. A hit obscures vision or impairs AI steering for 2 s. |
| Snowmobile | Bike | 12 `snow` | 1,500 | Use dirt traction on ice and snow. Resist ice attacks. Asphalt reduces top speed by 8%. |
| Swamp airboat | Boat | 22 `airboat` | 1,500 | Cross the exposed sandbank on lap two of Candy Bay with a 10% speed penalty and more slide. |
| River coracle | Boat | 23 `quffa` | 1,000 | Spin while moving on water to earn 400 base stunt points without braking. Recharge takes 5 s. |
| Helicopter | Plane | 32 `heli` | 1,800 | Hold brake to hover and steer sideways at up to 12 m/s. Release to resume flight. |

Press **H** or click the action button for the horn, scoops or spin. On a gamepad press the right stick. On touch screens tap the named button. Hold **Space** to hover on a keyboard.

All racers can follow the same moving rival 4-14 m ahead for 1.2 continuous seconds. Matching direction and a narrow wake prevent activation on adjacent or crossing roads. Wind streaks and a rush of air mark 2 s of increased drive and 12% higher top speed. Losing the wake or changing targets resets the charge.

Frost Peak runs cars and Croc Creek runs bikes in the current level list. These assignments preserve existing family selections. The airboat uses a tidal fork on Candy Bay, a boat course.

### Original vehicles

The original vehicle specifications below describe the starting lineup.

| Family | Old vehicle (free) | New vehicle | Key | Price |
|---|---|---|---|---|
| Car | Roadster, Pip, Cruiser, Buggy | Electric hypercar "Zipspark" | `hypercar` | 1,500 |
| Bike | Scrambler | Superbike "Swerve" | `superbike` | 1,200 |
| Boat | River boat and speedboat (the level decides) | Hydrofoil "Skimfin" | `hydrofoil` | 1,200 |
| Plane | Stunt plane | Sport jet "Zoomwing" | `jet` | 1,500 |
| Tank | Paint tank | Racing tank "Puck" | `racetank` | 1,000 |

Models: `Tools/CraftedArt/modern.js`, bolt-on parts `modern_up.js` (own shapes, no real brands or marks; the names were checked, the first list had four names of real vehicles in it). Seats, nodes and places are in section 4.

## 1. What does not change

* The physics code and the computer drivers. All colliders stay as they are per vehicle type, so a new vehicle fits through every gap the old one fits through and all race audits keep their numbers.
* Upgrades: four kinds with three steps per family, shared by all vehicles of the family. So their names must fit all of them: the first one of boats and planes is now called "Engine" (it was "Outboard" and "Propeller", and the hydrofoil and the jet have neither). The save keys did not change.
* Paint: six colours, separate from the vehicle. A paint only recolours.
* Prices of paints and upgrades.

**Open boats carry an invisible lid** (`CarVisual.LidOf`): it only writes depth, so the sea does not show inside the hull. It must have the outline of its own boat and lie inside it. Where it sticks out, the water behind it is missing and a pale shape shows: until 29 December 2026 the round coracle and the airboat carried the lid of the long riverboat. A new open boat needs its own outline there, and its own edge (`OpenBoatRim`) for staying above the waves. `MachinesCheck` (`lid_inside_the_hull`) compares it with the model.

## 2. Choosing (`Core/Machines.cs`)

* `enum MachineId`: Roadster 0, Pip 1, Cruiser 2, Buggy 3, Hypercar 4, Scrambler 10, Superbike 11, ClassicBoats 20, Hydrofoil 21, StuntPlane 30, SportJet 31, PaintTank 40, RaceTank 41.
* `static class Machines`: table `All` (id, family, key, name, one line of text, price, traits on road and on rough ground), `Info(id)`, `CountIn(family)`, `At(family, i)`, `Selected(family)`, `Select(id)`, `Owns(id)`, `TryBuy(id)`, `ForPlayer(vehicle, paint)` = the player's vehicle for a level, `ForRival(vehicle, paint, rival, rivals, level)`.
* Saved as text, never as a number: `cr_machine_<family>` (key) and `cr_own_<key>` = 1. A saved key that is unknown or not owned counts as the first free one. Nothing is saved in AutoShot (also while `SuppressSaves` is set), PromoShot or batch runs; those runs use the old vehicles unless the test switch `-machine <key>[,<key>]` is given (memory only). In the editor all keys carry a prefix, like the upgrades. Static caches are cleared when the domain is not reloaded.
* Until now the paint chose the car model (0, 4 Roadster; 1 Pip; 2, 5 Cruiser; 3 Buggy). First start after the update: when `cr_machine_car` is missing it is set to the model of the saved paint, checked the same way as the menu checks it (a paint that is not owned counts as 0). So nobody's car changes, and from then on a paint only recolours. An automated run never does this step.
* Rivals keep the model of their colour. In normal races from the eighth level on (index 7; tanks from their second level) one rival wears the new vehicle of the family, with the handling of its own model. The showcase cycles through paid vehicles in that family. It is a different rival from level to level (`level index % number of rivals`). Battles stay as they are.

## 3. How they drive

Traits are one more `UpgradeEffects`, multiplied with the upgrades when the race starts. Only the player gets them. "Road" = asphalt, metal, water, sky; "rough" = everything else.

| Vehicle | Power | Top speed | Grip | Landing | Knock | On rough ground |
|---|---|---|---|---|---|---|
| Hypercar | 1.10 | 1.04 | 1.04 | 1.00 | 1.10 | power 0.95, top speed 0.97, grip 0.92 |
| Superbike | 1.06 | 1.05 | 1.03 | 1.20 | 1.10 | power 0.96, top speed 0.97, grip 0.90 |
| Hydrofoil | 0.94 | 1.06 | 1.00 | 1.00 | 1.10 | (water only) |
| Sport jet | 1.00 | 1.05 | 1.00 | 1.00 | 1.15 | (sky only) |
| Racing tank | 1.08 | 1.05 | 1.00 | 1.00 | 1.35 | same, turret turns 1.25 times as fast |

Only numbers that do something are in the table: grip and power are not read in flight, grip not on water, a tank turns on its tracks whatever the grip is, and "landing" only changes how bikes take a jump. A knock number above 1 pushes the vehicle further along the ground, never higher, so that hits do not lift it over the walls. The jet's wide turns come by themselves from its speed. `MachinesCheck` drives every pair and proves that each number that is not 1 changes the drive.

Whoever does land behind a wall (it runs closed round every course, 2 m beside the road) is put back on the road after 2.5 s, also with the gas let go; planes have 8 m of free sky beside the lane and 3.5 s. The rule is `RaceManager.WatchRacer`, for all vehicles, and the race audit uses the same one.

A lap counts by the road, not only by touching its gates. `RacerProgress.RoadIndex` follows every racer along the course (`RaceManager.FollowRoad`, each physics step, 40 waypoints both ways from the last place), and every gate between the last place and the new one counts in its order (`CameBy`). Before, a gate that was never touched cost the whole lap: a Warp jumps 9 waypoints, a rescue 3, a fast plane flies wide of a gate and a car can jump over one. The trigger boxes stay and mostly come first, so the times at the line are the same. Driving backwards counts nothing. A rescue, the Warp, the test for behind the wall and a bike that stands up after a fall all ask `RacerProgress.PlaceOn` where they are: round the last known place, never on another part of the course. (Today no course comes closer to itself than 115 m; a new one may.) (A bike used to look near the place of its last fall: from the second fall on it could stand up hundreds of metres ahead or back.)

The garage says it in words, never in numbers: hypercar "Fastest start on asphalt, slides on sand and dirt"; superbike "Very fast on the road, nervous on dirt"; hydrofoil "Lifts out of the water at speed, slow to start"; jet "Fastest in the sky, loves wide turns"; racing tank "Quick, with a fast turret, easy to push away".

Own engine sounds, made in code like today's: electric whine, high four-cylinder, deep hum with water, turbine, light diesel. A phone speaker plays next to nothing below 450 Hz, so every engine is also measured above that (`MachinesCheck`, about as loud as the classic one).

## 4. Building them (one place for all)

`MachineVisuals.Create(parent, colour, vehicle, machine)` replaces the four switches in `CarFactory`, `GarageStage.RebuildMachine`, `GhostLap.SpawnGhostVisual` and `Podium`. The rider settings (`DriverVisualBuilder.Next...`) stay with the callers.

* Every model has the node `tail` with its red lamps, so braking brightens the lamps and not the headlights and screens.
* Car: `CarArchetype.Hypercar`, own seat (scale 1.30, hips (0, 0.66, -0.44)), steering wheel like the other open cars.
* Bike: `BikeVisualBuilder` gets a spec (mesh name, node places, seat, hands, feet). Superbike: hips (0, 1.50, -0.50), hands (0.45, 1.54, 0.64), feet (0.29, 0.71, -0.32), more lean forward; the helmet stays behind the screen when the rider ducks at speed.
* Boats: hydrofoil = seat and wheel of the speedboat, node `prop` (0, -0.42, -2.64), own hull rim for the water code, no hull lid.
* Plane: jet nodes `prop` (fan inside the pipe, no blur disc), `ailL/ailR`, `rudder`, `elevator`, `gear` (wheels: shown in garage and on the podium, hidden in the race and on the ghost). Own seat: hips (0, 0.95, -0.22), left hand (-0.26, 1.16, 0.085), inside the narrow cockpit.
* Tank: turret (0, 1.30, -0.12), barrel (0, 1.56, 0.66), muzzle 1.10 ahead of the barrel node, own hatch place (the rim is 14 cm lower than on the old tank), turret speed as a field of `TankGun`.
* Pipes, tail lamps and wing tips of all 21 vehicles are listed in one place, `BoostLook.PlanFor`, in the metres of the model. Smoke and flames start there and lean with the vehicle. `CarVisual.SparkAt` holds the place of the sparks. `MachinesCheck` measures that something of the model is right at each place (10 cm for a pipe, 16 cm for a lamp).
* Speed power (`BoostLook`): one short flame at each real pipe, nearly white at the root and orange to red at the tip, with a glow around it, because the player sees it from behind. It jumps at the start, flickers, and coughs in the last 0.3 seconds. The tail lamps leave a streak of less than 0.1 seconds. Longer ones reach the camera and lie across the road like a bar. The scrambler and the superbike have none, because it would cover their rear wheel. The jet has a blue flame, the electric Zipspark glows blue at its coolers, planes leave mist at the wing tips, the airboat pulls short lines of wind behind its fan, also on land, and boats without a pipe throw up a high tail of water (`WheelFX.EmitSternRoosterTail` and, with the Real look, `EmitRealBoatSternSplash`; at Low a white jet). All flames of a vehicle are one mesh of at most 56 points.
* Hydrofoil: the picture (not the body) rises with speed, 0 at 6 m/s to 0.45 m at 16 m/s, eased with 0.5 s; the keel leaves the water, the foils stay in. Spray and wake come from the hull when it swims and get thin when it flies on its foils. The lift is part of `CarVisual.KeepAfloat` (that method resets the place of the picture every frame) and works for the ghost from its own speed. The foils do not count when a height is measured (garage, podium, dirt bands).

Files per vehicle: `Machine_<key>_hi/_lo` (Light look), `Machine_<key>_real_hi/_real_lo` with `CRReal/Machine_<key>_real_Skin/_SkinN` (Real look), `Machine_<key>_up_hi/_up_lo` (bolt-on parts, all looks) with `up_engine_1..3`, `up_tyres_1..3`, `up_springs_1..3`, `up_body_1..3`.

## 5. Garage

Above the paint bar a plate with left arrow, name and one line of text, right arrow. The arrows go round the vehicles of the family.

* Own vehicle: it is picked at once. Dots under the name show how many there are.
* Not owned: it stands on the turntable to look at, with the player's paint, rider and upgrades. The plate shows a padlock next to the name and a Buy button with the price; above the upgrade cards stands "Upgrades for all cars" (bikes, boats, planes, tanks), because they belong to the family. Buying takes the coins (same count-down and sound as a paint) and picks it. Leaving the screen or the tab without buying goes back to the picked one.
* Boats family: the free one is called "Classic boats" and means river boat and speedboat.
* The plate, the paint bar and the vehicle never cover each other on 4:3, 16:9 and 21:9: the camera moves up where the screen is low.

The menu picture, the race, the ghost and the podium use the picked vehicle.

## 6. Tests

* `MachinesCheck` (editor): every vehicle, all three looks, all four places: nodes there, both hands within 3 cm of the grips and both feet on their places, all twelve upgrade parts, size against the collider, wheels or stand on the floor in garage and podium, effect places inside the model's box, choosing, buying and the first-start rule for the car (also with a broken or not owned save, and with an automated run in between); laps that count over, beside and past the gates; bikes that stand up where they fell; braking leaves the headlights as they are; the jet's wheels only where they belong.
* All old audits: same lines as before (physics untouched), except on the levels where a racer is now put back from behind the wall.
* Robot drive with each new vehicle over all levels of its family (finish, respawns, times against the old vehicle: 1 to 6 percent faster on its good ground, slower than the best old one on rough ground).
* Pictures of every new vehicle in the garage, at the start, at speed and on the podium.
* `Tools/CraftedArt/facing.mjs` after every change to a model: the game does not draw the back of a surface, so a rim, disc or cap that is turned the wrong way round leaves a hole that is easy to miss in a picture. The tool looks at the finished files from 40 sides and names the parts; without a name it checks every vehicle, bolt-on part, rider and stage set in both looks in about 20 seconds. Up to 0.3 % is normal (up to 0.8 % on open wheels, whose inside is open), more only for the simple bolt-on parts looked at without their vehicle. In `lathe` the list of points runs from the left side of the part over its outside to the right side; `move` turns the triangles of a mirrored part round by itself.
* After a change to `Tools/CraftedArt` build everything once more and compare it byte for byte with the files in the project: the build always gives the same bytes, so a file that differs was forgotten.
