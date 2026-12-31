# Cartoon Racer · Phase 6A and 6B

The maximum estimated ARM64 download fell by **12.72 MB (6.63%)**. The Redmi averaged **46.85 FPS before and 46.81 FPS after**. That difference is too small to call a performance change. The proposed 145–165 MB ARM64 target remains unmet. No graphics preset, artwork, track, vehicle, power, physics setting or save format was deliberately reduced or removed.

## Android size

| Measurement | Version 1.5 | Candidate | Saved |
| --- | ---: | ---: | ---: |
| Upload bundle | 222.98 MB | 203.23 MB | 19.76 MB |
| ARM64 maximum download | 191.88 MB | 179.16 MB | 12.72 MB |
| ARMv7 maximum download | 190.32 MB | 178.09 MB | 12.23 MB |
| ARM64 test APK on the Redmi | 194.62 MB | 181.42 MB | 13.21 MB |

Sizes use decimal MB. Savings are calculated before rounding. Local size logs include the minimum and maximum estimated downloads. Bundletool 1.17.2 was run with ABI as the split dimension. Installed app data and caches are outside these figures. The reference is the archived signed 1.5 (7) bundle at revision `ed04e49`. The candidate is a local test build using the debug key. Both include ARMv7 and ARM64 IL2CPP release code. Neither store publishing nor code signing for distribution was part of this run.

### What changed

- Removed an unused inference package and its unused UI dependency. Enabled Medium managed code stripping in the Android bundle build.
- Encoded model triangle indices as differences within each mesh section when Unity imports the asset. This saved 3.90 MB in compressed model entries. The original files and their resource names stay intact. The loader accepts both formats.
- Simplified the AI and camera searches for the nearest track point. Cached track directions and reused each AI vehicle's position and distance along the course when evaluating rivals.
- Consolidated repeated artwork setup in the editor build commands after observing two import passes. This was a build workflow change. The size measurements come from the build already in progress. No build-time improvement was measured.

### Verification

All 247 resource textures matched byte for byte across the two AABs and both test APKs. All 156 original models matched their decoded counterparts, covering 90,116,908 bytes and 7,232,220 triangle indices. The Unity editor also checked the original and optimized waypoint calculations on 75,960 queries, including wraparound, repeated points and ties.

## Redmi Note 8 Pro

The official game stayed installed. A separate ARM64 test app ran the same driving and timing helper as the existing 1.5-test5 app. Both used Medium, a 2340 × 1080 screen and a fixed 0.70 render scale. Each track ran for six seconds before a nine-second timing sample. All 28 tracks ran in campaign order. Battery temperature went from 29.7 to 37.1 °C before and 29.9 to 36.9 °C after.

The average of the 28 per-track 95th-percentile frame times was 32.19 ms before and 32.20 ms after. Lower is better. The longest sampled frames were 49.8 and 50.0 ms. Average reported race loading was 1.03 and 1.08 seconds respectively. Races vary with traffic and items. The test used the same driver logic and timing windows, without a fixed mobile random seed.

| Track | FPS before | FPS after | Change | P95 ms before | P95 ms after |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1. Sunny Meadow | 52.2 | 52.8 | +0.6 | 33.3 | 33.3 |
| 2. Candy Canyon | 50.1 | 50.6 | +0.5 | 33.3 | 33.3 |
| 3. Dirt Rally | 44.9 | 45.4 | +0.5 | 33.4 | 33.4 |
| 4. Sky Meadow | 60.0 | 60.0 | +0.0 | 17.1 | 17.2 |
| 5. Robot Factory | 43.3 | 40.9 | -2.4 | 33.4 | 33.4 |
| 6. Candy Bay | 51.9 | 54.2 | +2.3 | 33.3 | 33.3 |
| 7. Thunder Bay | 46.1 | 46.8 | +0.7 | 33.3 | 33.4 |
| 8. Sunny Meadow GP | 50.4 | 50.0 | -0.4 | 33.3 | 33.3 |
| 9. Sky Factory | 60.0 | 60.0 | +0.0 | 16.7 | 16.9 |
| 10. Neon Moto GP | 41.7 | 42.1 | +0.4 | 33.4 | 33.4 |
| 11. Choco Rapids | 50.1 | 49.8 | -0.3 | 33.3 | 33.3 |
| 12. Sugar Sprint | 47.5 | 49.1 | +1.6 | 33.4 | 33.3 |
| 13. Candy Canyon GP | 50.7 | 50.8 | +0.1 | 33.3 | 33.3 |
| 14. Robot Factory GP | 42.6 | 41.6 | -1.0 | 33.4 | 33.4 |
| 15. Ember Ridge | 45.9 | 41.6 | -4.3 | 33.4 | 33.4 |
| 16. Pine Hollow | 44.0 | 45.5 | +1.5 | 33.4 | 33.4 |
| 17. Sun Dunes | 52.2 | 52.8 | +0.6 | 33.3 | 33.3 |
| 18. Harvest Fields | 51.0 | 48.6 | -2.4 | 33.4 | 33.4 |
| 19. Palm Cove | 50.4 | 55.0 | +4.6 | 33.3 | 33.3 |
| 20. Frost Peak | 37.8 | 39.1 | +1.3 | 33.4 | 33.4 |
| 21. Croc Creek | 37.3 | 37.9 | +0.6 | 33.4 | 33.4 |
| 22. Red Mesa | 46.5 | 46.6 | +0.1 | 33.4 | 33.4 |
| 23. Deep Delve | 45.9 | 45.9 | +0.0 | 33.4 | 33.4 |
| 24. Neon Downtown | 42.0 | 43.7 | +1.7 | 33.4 | 33.4 |
| 25. Iron Valley | 48.2 | 43.1 | -5.1 | 33.4 | 33.4 |
| 26. Steel Yard | 33.6 | 33.7 | +0.1 | 33.4 | 33.4 |
| 27. Ash Battalion | 34.4 | 33.6 | -0.8 | 33.4 | 33.4 |
| 28. Tigris Riverside | 51.1 | 49.5 | -1.6 | 33.4 | 33.3 |

### Phone retests

Tracks that changed by at least 3 FPS received two additional samples per build. The order was candidate, reference, reference, candidate. The second pair ran the tracks in reverse order. The table above keeps the original complete runs.

| Track | Before 1 | Before 2 | After 1 | After 2 |
| --- | ---: | ---: | ---: | ---: |
| Ember Ridge | 36.0 | 36.3 | 47.0 | 36.9 |
| Palm Cove | 40.8 | 44.4 | 53.5 | 45.6 |
| Iron Valley | 40.9 | 39.1 | 39.8 | 38.5 |

The phone continued warming during these extra samples, from 36.8 to 38.1 °C. The original 4.3 FPS drop on Ember Ridge reversed on both repeats. Palm Cove stayed faster and Iron Valley stayed slower, although the Iron Valley gap narrowed to 1.1 and 0.6 FPS. The changing temperatures and traffic limit what we can attribute to the code. Treat the whole-suite FPS as essentially flat. Steel Yard and Ash Battalion remain the first places to investigate sustained frame time on a warm phone.

## Windows checks

Windows ran the 1.5 camera test player and a copy with the candidate game scripts recompiled using the same Unity compiler inputs. Both use the original player data, so Windows isolates the runtime code changes. Android tests cover the new imported assets. No Windows release executable was replaced.

The Intel Core i7-11800H and RTX 3070 Laptop GPU rendered Medium at 1920 × 1080, scale 1.00, Direct3D 11, capped at 60 FPS. The camera and HUD rendered into an offscreen target. Each track used seed 12345 plus the track index, a three-second warm-up and at least six seconds of real-time measurement. The test player had two job workers, six logical processors and below-normal priority. Only one desktop game ran at a time.

| Windows sample | FPS before | FPS after | Mean track P95 before | Mean track P95 after |
| --- | ---: | ---: | ---: | ---: |
| First 28-track run | 58.36 | 59.43 | 21.54 ms | 18.52 ms |
| 10 paired repeats | 59.89 | 60.07 | 18.41 ms | 18.08 ms |
| 28 tracks with repeats used | 60.01 | 60.08 | 18.20 ms | 18.11 ms |

Background CPU load spiked during the first runs. The final two original baseline tracks measured 44.10 and 30.64 FPS. The original candidate run also had stalls, including a 272.38 ms frame on Neon Downtown. Every track where either build fell below 59.95 FPS or recorded a frame of at least 30 ms was retested on both builds. The per-track table uses these repeats (†). The local results archive retains both initial and repeated numbers. Values just above 60 reflect timer precision and frame pacing around the cap. The difference is too small to establish an FPS gain.

The full-race check ran separately without rendering, using fixed 0.02-second simulation steps and five AI drivers per track.

**140/140 racers finished** across 28 standard races. The simulation logged 0 automatic resets, 0 flips and 0 tank-turn timeouts. The longest recorded stop lasted 1.14 s on Choco Rapids. The first headless launch failed before racing because the null graphics device cannot create texture arrays. The successful simulation used the existing `-realOff` flag. All visual samples used normal rendering.

| Track | FPS before | FPS after | P95 before (ms) | P95 after (ms) | Finishers | Resets |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1. Sunny Meadow | 60.07 | 60.09 | 18.06 | 18.20 | 5/5 | 0 |
| 2. Candy Canyon | 60.08 | 60.09 | 17.89 | 18.01 | 5/5 | 0 |
| 3. Dirt Rally | 60.08 | 60.09 | 18.27 | 18.21 | 5/5 | 0 |
| 4. Sky Meadow | 60.10 | 60.10 | 18.03 | 18.18 | 5/5 | 0 |
| 5. Robot Factory | 60.10 | 60.10 | 17.98 | 18.04 | 5/5 | 0 |
| 6. Candy Bay | 60.07 | 60.08 | 18.29 | 18.17 | 5/5 | 0 |
| 7. Thunder Bay | 60.02 | 60.10 | 18.34 | 17.96 | 5/5 | 0 |
| 8. Sunny Meadow GP | 60.07 | 60.09 | 18.00 | 17.97 | 5/5 | 0 |
| 9. Sky Factory | 60.07 | 60.09 | 17.68 | 17.79 | 5/5 | 0 |
| 10. Neon Moto GP | 60.07 | 60.07 | 17.88 | 18.05 | 5/5 | 0 |
| 11. Choco Rapids | 60.02 | 60.05 | 18.41 | 18.25 | 5/5 | 0 |
| 12. Sugar Sprint | 60.04 | 60.10 | 18.49 | 18.18 | 5/5 | 0 |
| 13. Candy Canyon GP | 60.08 | 60.08 | 18.12 | 18.25 | 5/5 | 0 |
| 14. Robot Factory GP † | 58.27 | 60.07 | 21.38 | 18.34 | 5/5 | 0 |
| 15. Ember Ridge † | 60.07 | 60.08 | 18.03 | 18.01 | 5/5 | 0 |
| 16. Pine Hollow | 60.09 | 60.09 | 18.18 | 18.16 | 5/5 | 0 |
| 17. Sun Dunes | 60.08 | 60.09 | 18.01 | 18.04 | 5/5 | 0 |
| 18. Harvest Fields † | 60.09 | 60.08 | 17.97 | 18.17 | 5/5 | 0 |
| 19. Palm Cove † | 60.10 | 60.08 | 17.95 | 18.15 | 5/5 | 0 |
| 20. Frost Peak † | 59.97 | 60.07 | 18.41 | 18.19 | 5/5 | 0 |
| 21. Croc Creek | 60.10 | 60.08 | 17.69 | 18.27 | 5/5 | 0 |
| 22. Red Mesa | 60.08 | 60.02 | 17.94 | 18.33 | 5/5 | 0 |
| 23. Deep Delve † | 60.06 | 60.06 | 18.16 | 18.16 | 5/5 | 0 |
| 24. Neon Downtown † | 60.09 | 60.08 | 17.98 | 17.85 | 5/5 | 0 |
| 25. Iron Valley | 60.06 | 60.07 | 18.25 | 18.18 | 5/5 | 0 |
| 26. Steel Yard † | 60.10 | 60.06 | 17.97 | 18.09 | 5/5 | 0 |
| 27. Ash Battalion † | 60.07 | 60.08 | 18.16 | 17.86 | 5/5 | 0 |
| 28. Tigris Riverside † | 60.07 | 60.04 | 18.10 | 17.99 | 5/5 | 0 |

## Repeating the checks

After generating new models in `Assets/Resources/Crafted`, use **Cartoon Racer → Art → Pack and verify crafted models**. Commit the importer metadata with the models. Raw CRFT files remain usable. The action verifies index round trips, including 16-bit and 32-bit formats when present. The importer reads the original files and produces CRFD text assets inside Unity.

Run the Windows test player with `-batchmode -force-d3d11 -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -job-worker-count 2 -autoshot <output> -powerAudit -pcFps -autoshotTier medium -autoshotLevels <indices>`. Use a comma-separated list from 0 to 27. For the headless check, replace the screen, graphics API and FPS options with `-nographics -realOff`. The Redmi timing helper exists only in the separate test app.

## Limits and next decision

Both Android test APKs logged the same missing Play AssetPackManager class at startup. Both Windows players logged the same unsupported URP DBufferClear shader. These messages did not block the measured runs. A store-delivered installation and iOS remain untested in this pass.

Phase 6C has not started. The proposed features in the [Phase 6 plan](PHASE6.md) remain subject to review.
