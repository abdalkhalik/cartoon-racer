# Phase 6 plan

Start from version 1.5 (7). Preserve existing progress, course IDs, offline play, mystery boxes and vehicle handling. Phases 6C through 6J were authorized together after the first measurements.

## 6A · Smaller downloads

1. Inventory the Android build report and the assets actually included in the player. Separate the upload bundle, delivered download and installed footprint.
2. Remove verified unused payload and investigate lossless packing of model data. Keep all vehicle and track variants, texture detail, meshes, sounds, languages and supported CPU architectures. Retain accessible source art.
3. Check decoded data against the original bytes wherever packing changes. Compare like-for-like release configuration builds with bundletool for both ARM ABIs. A 145–165 MB arm64 download is a stretch goal. Publish the measured result even if it falls short.

## 6B · Smoother races

Look for repeated per-frame work, unnecessary allocations and load stalls. Reuse stable results where possible. Preserve the simulation, draw distances, shadows, particles, resolution and graphics tiers. Keep a change only if its correctness can be checked.

### Measurement and review

- Record the baseline revision, hardware, resolution, graphics preset, frame limit, warm-up and sample length. Repeat the same route and settings on the candidate. Use a single background worker at reduced priority for each run and avoid overlapping builds or games.
- Render every standard track, including the water and flight variants. Report per-track average FPS and 95th percentile frame time, any failures and the slowest tracks. Retest outliers. Distinguish rendered samples from complete race simulations.
- Check representative frames, including night lighting, spray and effects. Keep Android download estimates separate from Windows frame timings. Confirm on physical phones before release.
- The 6B review is complete. Local builds and measurements do not constitute a store release.

The [6A and 6B results](PHASE6-RESULTS.md) include both devices, the full races and the test limitations.

## Follow-up scope

See the [feature guide](PHASE6-GUIDE.md) and [release checks](PHASE6-CHECKS.md) for the implementation choices and outstanding validation.

| Phase | Player experience | First check |
| --- | --- | --- |
| 6C | Customize paint, rims, decals, exhausts, spoilers and underglow in a rotating garage preview. | Save one car design locally and restore it across races. |
| 6D | Add scuffs, damaged lights, suspension movement, sparks and heat. Extend wet and snowy surfaces, mud, boat wakes, turbulence and breakable props. | Prototype a glancing impact and a puddle. Check handling recovery and readability on mobile. |
| 6E | Tie rival stories, trophies, unlocks and rotating weekly challenges into a career. | Migrate a 1.5 save without changing earned rewards. |
| 6F | Try a night police pursuit, rising water or lava survival, custom rules, reverse races, drag events and photo mode. | Build one pursuit using an existing night circuit and a clear escape objective. |
| 6G | Explore Rainforest Ruins, Midnight Highway, Pirate Island, Arctic Expedition, Space Station, Dinosaur Valley, Storm Airport and Mountain Pass. | Prototype one shortcut and check AI routing in both directions. |
| 6H | Keep random boxes. Try EMP, grapple, magnetic pulse, smoke, gravity, oil ignition, water cannon and power theft. | Check warnings, counters, hit timing and vehicle recovery before expanding the set. |
| 6I | Explore optional local Wi-Fi multiplayer. | Check race synchronization, disconnects and uninterrupted offline play. |
| 6J | Run release checks for Android, iOS and Windows. | Recheck standard tracks, relays, bosses, saves, controls, heat, memory, downloads and frame pacing. |

Reuse current assets first. For any external addition, use free commercial-use CC0 assets, save the source and license with the project, and check the import cost. [Kenney Racing Kit](https://kenney.nl/assets/racing-kit) and [Poly Haven](https://polyhaven.com/license) are possible sources. Concept art illustrates a direction and does not represent shipped gameplay.
