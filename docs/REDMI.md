# Redmi frame pacing and Tigris Riverside

**Local release candidate.** No upload or publication. The [pursuit report](PURSUIT.md) records the previous revision, including the 21 races that finished after the phone became available again.

## What changed

The Redmi Note 8 Pro defaults to **Steady 30 FPS**. On a 60 Hz screen the game can present one frame every two refreshes. This sacrifices the higher peak rate on easy tracks to reduce uneven motion on heavy ones. Other Android models keep their existing 60 FPS target. **Settings > Frame rate** saves a 30 or 60 FPS preference independently of graphics quality. The Windows and iOS frame-rate defaults are unchanged.

The automatic graphics monitor accepts a normal 33.3 ms frame at the 30 FPS target. A first Auto test caught a gap in the fixed Medium checks. Croc Creek averaged 28.3 FPS and triggered a drop from 0.70 to 0.50 scale. The next seven courses ran below 0.70. At the 30 FPS target the monitor now tolerates up to 40 ms per frame on average before treating a second as slow. Each new race starts at the tier's normal resolution. Overload protection is still active.

An editor check simulated 180 seconds at 33.3 to 34 ms and 20 seconds at 35.3 to 39 ms. It confirmed the normal render scale throughout and tested a 60 ms overload and the original 60 FPS behaviour separately. A Redmi UI test switched 30 to 60 to 30 and opened both languages. The shorter Arabic label fit on one line in the second check.

**Tigris Riverside.** All 140 racers finished on the pursuit revision. One car stalled for eight seconds near waypoint 46 and reset at 14.60 s. Windows seed 28739 reproduced the stall at the same corner of a bridge support. Its centre was at X 151.05, Z -68.63, inside the 15 m wide straight centred on Z -70. A trace showed the driver reversing twice and encountering the same solid pier.

The shared riverbank curve now follows the full straight from X -250 to 180 at Z -80 before bending inland. The river, bridge, piers, boats and shoreline details use that curve. The race route and rescue rules are unchanged. The Windows world check bounds every solid pier with a horizontal circle and checks it against every road segment. All seven piers cleared the road edge by at least 2.23 m.

## Rendered performance

Each course has equal weight. P95 is the time at or below which 95% of frames in one sample completed. The table averages those values across samples. Lower times indicate steadier delivery. The minimum is the slowest sample average, and the worst frame is a single frame.

| Test | Samples | Mean FPS | Minimum FPS | Mean P95 ms | Worst frame ms | Samples under 25 FPS |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Previous Redmi, first pass | 28 | 40.81 | 14.2 | 41.74 | 100.0 | 7 |
| Previous Redmi, warm pass | 28 | 39.59 | 19.6 | 38.73 | 83.4 | 4 |
| New Redmi default, Medium | 28 | 30.00 | 30.0 | 33.56 | 50.2 | 0 |
| Final Redmi Auto, first pass | 28 | 30.01 | 30.0 | 33.52 | 50.3 | 0 |
| Final Redmi Auto, warm pass | 28 | 30.00 | 30.0 | 33.55 | 35.1 | 0 |
| Previous Redmi, extended samples | 20 | 30.55 | 30.0 | 52.56 | 83.2 | 0 |
| New Redmi, extended samples | 20 | 30.00 | 30.0 | 33.55 | 49.8 | 0 |
| Windows, busy | 28 | 55.21 | 28.19 | 28.22 | 353.87 | 0 |
| Windows, repeat | 28 | 60.06 | 59.93 | 17.54 | 32.22 | 0 |

The Redmi ran an isolated ARM64 IL2CPP test package on the same 2340 x 1080 display, OpenGL ES 3, Medium at 0.70 scale. Each course had six seconds to settle and nine measured seconds. For example, Steel Yard rose from 14.2 to 30.0 FPS. The previous first pass started at 30.9 degrees Celsius and the new pass at 33.6. The new pass ended at 37.3. The phone was on external power. These are battery temperatures.

The final two Auto passes both chose Medium. All 56 samples reported 0.70 scale. The first pass began at 36.0 degrees Celsius and the second at 37.8, ending at 39.1. The median displayed rate measured by Android was 30.0 FPS on each pass. Croc Creek measured 30.0 FPS in the first pass at 0.70 scale. These samples establish consistent image quality under the measured conditions. More severe sustained overload can still trigger the automatic graphics adjustments.

Five longer runs measured 45 seconds each on Robot Factory GP, Sunny Meadow GP, Harvest Fields, Neon Downtown and Steel Yard. Each used one nine-second window and three 12-second windows. The earlier run started at 36.4 degrees Celsius and the new run at 37.3. Android display statistics also showed a median of 30.0 presented FPS during the new fixed Medium and extended tests. The data still include occasional frames longer than 33 ms. Performance on other devices and in different thermal conditions can vary.

Windows ran one hidden player at a time at idle priority with six logical processors and two job workers. The graphics test used Direct3D 11, 1920 x 1080, Medium at 1.00 scale and a 60 FPS target. Each sample lasted six seconds after a three-second warm-up. Background CPU and memory use rose during the first pass. The repeat started after three lower-load checks. Both results are included.

## Full races

| Test on the realigned course layout | Races | Finishers | Automatic resets |
| --- | ---: | ---: | ---: |
| Redmi, all tracks | 28 | 140/140 | 0 |
| Windows, all tracks | 28 | 140/140 | 0 |
| Redmi, extra Tigris runs at the default target | 2 | 10/10 | 0 |
| Windows, extra Tigris seeds including 28739 | 8 | 40/40 | 0 |
| Windows, extra Sun Dunes, Palm Cove and Ash Battalion runs | 3 | 15/15 | 0 |

The full races tested completion and rescue behaviour with five automated racers. Windows used headless simulation. The Redmi race suite used a fixed 40 ms simulation step, a 60 FPS lab target, a 0.30 render scale and one rendered frame per ten steps to limit heat. The two extra Tigris runs used the new 30 FPS target with the same accelerated simulation. Only the separate rendered tests above measure playing performance.

The final Auto adjustment affects Android automatic graphics only. The 28 full races on each platform used the corrected bridge with fixed graphics before this adjustment. The two final Redmi tours tested Auto with the new overload tolerance at its normal rendering settings. No race rules or course geometry changed between those builds. Device tests used a separate test app, removed after each batch, and left the installed game and saves intact.

## Local release checks

The signed Android App Bundle for `com.cartoonracer.game` is version 1.6, code 8. The upload certificate matches 1.5 (7). Validation confirmed ARM64 and ARMv7 support, minimum SDK 26 and target SDK 36. The release excludes the QA controller and capture flags. An in-place upgrade of the installed game was not tested.

The verifier matched all 247 packaged textures byte for byte against 1.5 and decoded all 156 packed models to the original data. The editor verified 75,960 waypoint lookups. The Windows archive passed a ZIP integrity check across 191 files.

| Artifact or estimate | Decimal MB |
| --- | ---: |
| Signed AAB | 202.46 |
| Maximum estimated ARM64 download | 178.66 |
| Maximum estimated ARMv7 download | 177.59 |
| Windows ZIP | 374.66 |

Local AAB SHA-256 is `102BD53B05CE993E34FA6235FD8DE8505E07CE74802376E1455CC3D5C4625281`.

## Per-course results

Old and new compare the pursuit revision at the 60 FPS target and the corrected bridge revision at the 30 FPS target on the Redmi, both with fixed Medium graphics. Auto and Warm Auto are the two passes after the automatic resolution adjustment. PC columns are FPS on the same Windows build. Reset counts come from the race simulations.

| Track | Old FPS | New FPS | Auto FPS | Warm Auto FPS | Old P95 ms | New P95 ms | PC first | PC repeat | Resets Redmi / PC |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1. Sunny Meadow | 50.8 | 30.0 | 30.0 | 30.0 | 33.3 | 33.5 | 60.11 | 60.11 | 0 / 0 |
| 2. Candy Canyon | 50.1 | 30.1 | 30.0 | 30.0 | 33.3 | 33.6 | 60.07 | 60.05 | 0 / 0 |
| 3. Dirt Rally | 42.3 | 30.0 | 30.0 | 30.0 | 33.4 | 33.5 | 60.09 | 60.07 | 0 / 0 |
| 4. Sky Meadow | 60.0 | 30.0 | 30.0 | 30.0 | 17.1 | 33.8 | 60.07 | 60.05 | 0 / 0 |
| 5. Robot Factory | 42.9 | 30.0 | 30.1 | 30.0 | 33.4 | 33.5 | 60.11 | 60.05 | 0 / 0 |
| 6. Candy Bay | 53.0 | 30.0 | 30.0 | 30.0 | 33.3 | 33.6 | 60.07 | 60.06 | 0 / 0 |
| 7. Thunder Bay | 50.2 | 30.0 | 30.0 | 30.0 | 33.3 | 33.5 | 59.94 | 60.05 | 0 / 0 |
| 8. Sunny Meadow GP | 48.1 | 30.0 | 30.0 | 30.0 | 33.4 | 33.5 | 53.34 | 60.06 | 0 / 0 |
| 9. Sky Factory | 60.0 | 30.0 | 30.0 | 30.0 | 17.1 | 33.8 | 29.31 | 60.05 | 0 / 0 |
| 10. Neon Moto GP | 45.1 | 30.0 | 30.0 | 30.0 | 33.4 | 33.6 | 59.61 | 60.06 | 0 / 0 |
| 11. Choco Rapids | 49.3 | 30.0 | 30.0 | 30.0 | 33.4 | 33.5 | 60.04 | 60.06 | 0 / 0 |
| 12. Sugar Sprint | 50.4 | 30.0 | 30.0 | 30.0 | 33.3 | 33.5 | 59.44 | 60.05 | 0 / 0 |
| 13. Candy Canyon GP | 53.0 | 30.0 | 30.0 | 30.0 | 33.3 | 33.7 | 52.30 | 60.06 | 0 / 0 |
| 14. Robot Factory GP | 41.2 | 30.0 | 30.0 | 30.0 | 33.4 | 33.5 | 59.97 | 60.05 | 0 / 0 |
| 15. Ember Ridge | 14.4 | 30.0 | 30.0 | 30.0 | 83.4 | 33.6 | 58.75 | 60.06 | 0 / 0 |
| 16. Pine Hollow | 15.4 | 30.0 | 30.0 | 30.0 | 66.9 | 33.6 | 60.01 | 60.08 | 0 / 0 |
| 17. Sun Dunes | 18.6 | 30.0 | 30.0 | 30.0 | 66.7 | 33.6 | 60.03 | 60.06 | 0 / 0 |
| 18. Harvest Fields | 53.3 | 30.0 | 30.0 | 30.0 | 33.3 | 33.5 | 60.08 | 60.06 | 0 / 0 |
| 19. Palm Cove | 55.7 | 30.0 | 30.0 | 30.0 | 33.3 | 33.4 | 59.72 | 60.06 | 0 / 0 |
| 20. Frost Peak | 36.7 | 30.0 | 30.0 | 30.0 | 33.4 | 33.7 | 52.47 | 60.04 | 0 / 0 |
| 21. Croc Creek | 37.3 | 30.0 | 30.0 | 30.0 | 33.4 | 33.5 | 51.24 | 60.07 | 0 / 0 |
| 22. Red Mesa | 44.4 | 30.0 | 30.0 | 30.0 | 33.4 | 33.4 | 55.30 | 60.09 | 0 / 0 |
| 23. Deep Delve | 15.6 | 30.0 | 30.0 | 30.0 | 66.7 | 33.5 | 30.63 | 60.07 | 0 / 0 |
| 24. Neon Downtown | 14.8 | 30.0 | 30.1 | 30.0 | 83.3 | 33.5 | 28.19 | 60.10 | 0 / 0 |
| 25. Iron Valley | 19.3 | 30.0 | 30.0 | 30.1 | 66.7 | 33.7 | 59.82 | 60.06 | 0 / 0 |
| 26. Steel Yard | 14.2 | 30.0 | 30.0 | 30.0 | 83.4 | 33.5 | 55.04 | 59.93 | 0 / 0 |
| 27. Ash Battalion | 46.9 | 30.0 | 30.0 | 30.0 | 33.4 | 33.6 | 60.07 | 60.08 | 0 / 0 |
| 28. Tigris Riverside | 59.7 | 30.0 | 30.1 | 30.0 | 17.0 | 33.4 | 60.10 | 60.07 | 0 / 0 |
