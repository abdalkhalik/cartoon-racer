# Next look: concept paintings (2026-12-23)

Targets for the look, not game pictures. Painted with an image generator, so never use them in the app, the store page or adverts.
Waiting for the owner's approval before anything here is built.

## What the code does today
- Riders (`DriverVisuals.cs`) are primitives: capsule, spheres, two stub arms. No face, one shape for everyone.
- Cars: a per-wheel tyre model exists but is off by default (`PhysicsSettings.UseTyreModel`, menu button HANDLING).
- Bikes: lean is cosmetic (`CarVisual.ApplyBank`). Water is flat. Boats and planes hover on ray springs (`ConfigureVehicle`).

## Proposed order
1. One finished bike and rider, judged in real captures first.
2. Car tyre model tuned and made the default.
3. Boats on real waves (several float points), planes with lift, stall and banked turns; rivals learn both.
4. The other riders and machines at the quality of step 1.
5. Stunts that fill boost, three stars per level, cups with a podium, visible upgrade parts.
6. Weather and better surfaces, with a lighter version for older phones.

Later ideas: own ghost lap, named rivals, daily challenge made from the date, two held power-ups, finish replay.

## Rules
Original designs only: no real brands or marks on bikes, boots or helmets. No weapons on planes. No religious buildings. All offline, no ads, no real-money buying. Steering help stays on for new players.
