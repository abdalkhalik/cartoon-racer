# Cartoon Racer · Phase 7 results

Local test builds compared with Phase 6J. Track numbers start at 1. FPS values come from short rendered runs. Finishes and resets come from separate full races.

| Medium graphics | 6J mean FPS | 7 mean FPS | 7 median FPS | 6J mean P95 | 7 mean P95 | Slowest in 7 |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| Windows | 60.06 | 60.06 | 60.06 | 17.44 ms | 17.47 ms | Dirt Rally at 60.03 FPS |
| Redmi | 44.45 | 48.84 | 48.30 | 33.97 ms | 31.60 ms | Croc Creek at 39.40 FPS |

| Full races | All five finished | Finishers | Automatic resets |
| --- | ---: | ---: | ---: |
| Windows | 28/28 | 140/140 | 0 |
| Redmi | 28/28 | 140/140 | 1 |

## How to interpret the numbers

These are equally weighted averages of the 28 course samples. P95 is the frame time at the 95th percentile on each track, averaged across tracks. Lower frame times are better. Repeat runs are listed separately. Race traffic, effects, background activity and device temperature vary.

Windows used a Core i7-11800H and RTX 3070 Laptop GPU with Direct3D 11. A hidden player rendered the camera and HUD into a 1920 × 1080 target at full scale with a 60 FPS cap. Each sample followed a three-second warm-up and measured at least six seconds. The player and Unity build jobs ran one at a time with low priority and six logical processors available to each.

The physical Redmi Note 8 Pro used OpenGL ES 3 at 2340 × 1080 with Medium render scale 0.70. Each timed drive used six seconds of warm-up followed by nine seconds of sampling. The FPS build preceded a text buffer and shop caption fix. The complete race tests and the local bundle include that fix. Android tests used a separate app ID.

The full races used computer control in the player slot and four rivals. Windows used 20 ms steps with rendering disabled. The phone used 40 ms per update, normal fixed physics ticks and a render every tenth update. For tracks 8 through 28 the Android runner also requested a 0.30 render scale to conserve charge during finish checks. The separate FPS pass retained Medium scale 0.70 on all 28 tracks. The test deferred the end screen and skipped the player replay so all five could cross. These accelerated passes measure completion and recovery only.

## Download size

| Decimal MB | Phase 6J | Phase 7 | Saved |
| --- | ---: | ---: | ---: |
| Android App Bundle | 203.54 | 202.47 | 1.07 |
| ARM64 maximum download | 179.34 | 178.66 | 0.67 |
| ARMv7 maximum download | 178.26 | 177.59 | 0.67 |
| Windows ZIP | 391.75 | 390.60 | 1.16 |

Bundletool 1.17.2 estimated maximum download bytes per ABI for local debug-signed IL2CPP release builds. Savings are computed before rounding. App data and caches are excluded. The estimated ARM64 download remains above the earlier 165 MB goal. The decoded bytes of all 156 packed models and the stored bytes of 247 textures matched the original 1.5 bundle. This check covers those resource files, with rendering assessed separately.

## Track results

The four speed columns are FPS. For the last two columns the Windows result comes first, then the Redmi result.

| # | Course | Windows 6J | Windows 7 | Redmi 6J | Redmi 7 | Finishers PC / phone | Resets PC / phone |
| ---: | --- | ---: | ---: | ---: | ---: | --- | --- |
| 1 | Sunny Meadow | 60.10 | 60.11 | 50.1 | 52.5 | 5/5 · 5/5 | 0 · 0 |
| 2 | Candy Canyon | 60.05 | 60.07 | 49.3 | 49.6 | 5/5 · 5/5 | 0 · 0 |
| 3 | Dirt Rally | 60.05 | 60.03 | 43.7 | 43.3 | 5/5 · 5/5 | 0 · 0 |
| 4 | Sky Meadow | 60.06 | 60.07 | 60.0 | 60.1 | 5/5 · 5/5 | 0 · 0 |
| 5 | Robot Factory | 60.05 | 60.06 | 45.0 | 43.5 | 5/5 · 5/5 | 0 · 0 |
| 6 | Candy Bay | 60.07 | 60.07 | 55.5 | 54.0 | 5/5 · 5/5 | 0 · 0 |
| 7 | Thunder Bay | 60.05 | 60.06 | 48.6 | 46.5 | 5/5 · 5/5 | 0 · 0 |
| 8 | Sunny Meadow GP | 60.06 | 60.06 | 53.7 | 52.1 | 5/5 · 5/5 | 0 · 0 |
| 9 | Sky Factory | 60.06 | 60.06 | 60.0 | 60.0 | 5/5 · 5/5 | 0 · 0 |
| 10 | Neon Moto GP | 60.08 | 60.07 | 41.8 | 42.3 | 5/5 · 5/5 | 0 · 0 |
| 11 | Choco Rapids | 60.07 | 60.07 | 48.5 | 48.8 | 5/5 · 5/5 | 0 · 0 |
| 12 | Sugar Sprint | 60.05 | 60.06 | 49.8 | 51.0 | 5/5 · 5/5 | 0 · 0 |
| 13 | Candy Canyon GP | 60.07 | 60.06 | 50.9 | 51.9 | 5/5 · 5/5 | 0 · 0 |
| 14 | Robot Factory GP | 60.05 | 60.06 | 41.5 | 42.5 | 5/5 · 5/5 | 0 · 0 |
| 15 | Ember Ridge | 60.06 | 60.06 | 15.5 | 44.4 | 5/5 · 5/5 | 0 · 0 |
| 16 | Pine Hollow | 60.06 | 60.05 | 44.2 | 45.2 | 5/5 · 5/5 | 0 · 0 |
| 17 | Sun Dunes | 60.05 | 60.06 | 56.4 | 54.1 | 5/5 · 5/5 | 0 · 0 |
| 18 | Harvest Fields | 60.07 | 60.07 | 50.9 | 53.7 | 5/5 · 5/5 | 0 · 0 |
| 19 | Palm Cove | 60.06 | 60.05 | 57.3 | 52.4 | 5/5 · 5/5 | 0 · 0 |
| 20 | Frost Peak | 60.06 | 60.06 | 39.1 | 39.8 | 5/5 · 5/5 | 0 · 0 |
| 21 | Croc Creek | 60.07 | 60.07 | 28.4 | 39.4 | 5/5 · 5/5 | 0 · 0 |
| 22 | Red Mesa | 60.08 | 60.06 | 32.7 | 45.9 | 5/5 · 5/5 | 0 · 0 |
| 23 | Deep Delve | 60.06 | 60.07 | 33.7 | 45.8 | 5/5 · 5/5 | 0 · 0 |
| 24 | Neon Downtown | 60.07 | 60.07 | 31.5 | 43.0 | 5/5 · 5/5 | 0 · 0 |
| 25 | Iron Valley | 60.06 | 60.08 | 38.5 | 50.8 | 5/5 · 5/5 | 0 · 0 |
| 26 | Steel Yard | 60.05 | 60.06 | 34.1 | 47.0 | 5/5 · 5/5 | 0 · 0 |
| 27 | Ash Battalion | 60.08 | 60.05 | 35.7 | 47.8 | 5/5 · 5/5 | 0 · 0 |
| 28 | Tigris Riverside | 60.06 | 60.08 | 48.2 | 60.0 | 5/5 · 5/5 | 0 · 1 |

## Follow-up drives

The extra Redmi runs used the same graphics and timing windows, in this order.

1. Ember Ridge averaged 44.7 FPS with P95 of 33.4 ms and a worst frame of 50.0 ms.
2. Croc Creek averaged 38.3 FPS with P95 of 33.4 ms and a worst frame of 33.6 ms.
3. Red Mesa averaged 47.1 FPS with P95 of 33.4 ms and a worst frame of 33.6 ms.
4. Ember Ridge averaged 46.1 FPS with P95 of 33.3 ms and a worst frame of 33.5 ms.

The last eight phone tracks averaged 35.35 FPS in 6J and 47.46 FPS in Phase 7. The first eight averaged 50.74 and 50.20 FPS respectively. The peak sampled Unity allocation was 219 MiB.

The phone averaged 9.9% more FPS across this set, with higher readings on 20 of 28 tracks. The margin shrinks when excluding the unusually slow 6J Ember Ridge sample. Across the other 27, the phone averaged 45.52 FPS in 6J and 49.00 FPS in Phase 7. Thunder Bay, Sun Dunes and Palm Cove each lost more than 2 FPS. This comparison does not isolate the effect of the rendering changes.

Windows stayed near the cap. The longest Windows frame rose from 21.30 to 26.97 ms on this pass. The 26.97 ms frame occurred on Red Mesa. Two repeat drives there averaged 60.10 and 60.08 FPS, with longest frames of 22.05 and 18.02 ms. The Redmi recorded a 33.8 ms worst frame on the main pass and a 50 ms frame during a repeat. The test APK also logged the same missing Play asset pack manager class at startup as 6J. All 28 courses loaded from local assets.

On Tigris Riverside a single Redmi racer in grid slot 3 reset 18.76 seconds into the full race. All five crossed the finish. An isolated repeat finished 5/5 with no reset. The original reset is retained above. No other course recorded a reset on either device.

## Phase 7 implementation commits

| Change | Local revision |
| --- | --- |
| 7A / Model compression and scenery batching | `ec8793d` |
| 7B / Arabic interface and workshop fix | `68e5fc6`, `528b054` |
| 7C / Point-to-point races | `4ecd379` |
| 7D / Split screen | `a474e2a` |
| 7E / Local Wi-Fi | `74e1460` |

## New modes and interface

- Three point-to-point routes passed the ordered gate and finish checks. The automated driver recorded no resets and finished behind the winner in all three runs.
- All 15 car courses passed split-screen checks for independent controls, both finishes and camera restoration. Two humans playing together and a physical tablet were outside this test.
- All 28 local network course selections passed two-peer loopback checks. Coverage included vehicle eligibility, an incorrect room code, live positions, finish times and timeout handling.
- The rebuilt Windows executable passed the route, split-screen and loopback tests again after the interface fix. It also ran the 28-track Windows performance and completion tests.
- The Windows feature suite recorded 69 passes with Arabic selected. Screenshots were checked separately. These checks do not certify every possible sentence or screen size.

The physical Wi-Fi test paired the Redmi as host with an automated Windows guest on Dirt Rally. Both used the Scrambler. Both devices recorded the Windows rider at 74.176 s and the Redmi rider at 74.527 s. Both recorded Windows as the winner. The guest ran headless using the Phase 7 logic in an isolated Windows test player. The remaining 27 courses have local loopback coverage only.

The Redmi also opened the Arabic menus, split-screen race and Frost descent through the in-game buttons. The Arabic workshop was checked again after the label fix. The phone test overlay is present in the saved screenshots.

See the [Phase 7 guide](PHASE7.md) for controls, event rules and limits.
