# Pursuit update for Cartoon Racer

**Local candidate only.** The Redmi has 21 full races left to check after the last recovery change. The 28-course FPS tests are complete. The phone still has intermittent slowdowns. Hold publication for review.

## How to escape

**Night pursuit** starts on Neon Downtown. Take the front grid slot and use the first four seconds to build speed. Two patrols then aim for your projected path. They slow down if they pass you and cannot win by crossing the line. You have 130 seconds from the green light, including your head start. Pausing freezes the clock. Use the [usual controls](CONTROLS.md).

**Cups** apply the same rules with four pursuers. Each round starts at 100 HP. A closing hit takes 12 to 32 HP depending on speed. The shield blocks damage. A collision needs a fresh impact and a closing speed of at least 1.45 m/s to count. For 1.5 seconds after a hit, the same attacker cannot hurt you again. The first 0.45 seconds also protect against a pileup.

Escape by completing the required laps before the countdown reaches zero. Zero health or a timeout ends that round in last place. Each championship still has four rounds. First place gives 10 points and last gives 2. The pursuers rank by damage, then proximity. The course picker shows each limit. These are starting values and can be tuned in [PursuitRun](../Assets/Scripts/Race/PursuitRun.cs).

## What changed on screen

- **Career** puts the weekly race and its goal beside the rival guide. The progress bar below the driver portrait tracks the 12-star route to gold stripes. A medal also unlocks the reward.
- **Events** offers five race challenges and five ways to create a race or play with others. Select an illustrated card to open the mode.
- **Chases** show remaining HP, a health bar, the start advantage, a red hit warning and a countdown.

## Recovery and rendering

The AI previously requested an automatic reset as it started a second reversing attempt. It now tries the other steering direction and checks whether it is still trapped. Spins, power hits and stationary tank turns clear stale recovery timers. An aligned tank moving down the road has the same short recovery grace as a car. When a car is pinned, the AI straightens the front wheels before it reverses and can apply a short, speed-limited force to help release the tyres. The out-of-bounds, under-road and prolonged-stall safeguards still operate.

Tyre marks update new and fading vertices. Boat wakes skip expired foam and keep the original order of live quads. Android groups dense scenery into smaller areas for camera and shadow culling and optimizes the triangle index order of cached opaque vehicle meshes. During countdowns and idle menus the Android renderer can draw alternate frames. It restores full-rate rendering when racing or operating a menu. These changes retain the source geometry, textures, effects, draw distances and graphics settings.

## Test method

The Windows tests used a hidden player with idle priority, two job workers and six logical processors on an i7-11800H with an RTX 3070 Laptop GPU. Only one Windows build or game ran at once. The rendered comparison used Direct3D 11 at 1920 x 1080, Medium, scale 1.00, capped at 60 FPS. Each sample covered six seconds after a three-second warm-up. The Windows baseline uses the previous tested executable documented in [Phase 10](PHASE10.md).

The Redmi Note 8 Pro ran a separate ARM64 IL2CPP test package on its 2340 x 1080 display with OpenGL ES 3, Medium, scale 0.70. Each sample covered nine seconds after a six-second warm-up. Each version ran all 28 tracks in order twice. The old build's first warm attempt lost its connection after three tracks and was restarted from scratch. Battery temperature indicates device warmth and does not measure the GPU. Mean FPS and mean P95 frame time weight courses equally. Lower P95 is better.

Full races tested completion independently of the short FPS samples. Windows ran without rendering in 20 ms steps. The phone used 40 ms simulation steps, rendering every tenth frame at a test-only scale of 0.30 to limit heat. The automated driver controlled the player, with saves suppressed. Those accelerated runs do not measure sustained gameplay FPS.

## Race results

| Full race check | Courses | Finishers | Automatic resets |
| --- | ---: | ---: | ---: |
| Windows, final build | 28/28 | 140/140 | 0 |
| Windows, five extra seeds on each of Sun Dunes, Palm Cove and Ash Battalion | 15 runs | 75/75 | 0 |
| Redmi, first revision | 28/28 | 140/140 | 1 |
| Redmi, final revision | 7/28 | 35/35 tested | 0 in completed races |

The Redmi stopped before course 8 when the device was needed for other use. Courses 8 through 28, including the three recovery targets, await full races on the final revision. The initial Redmi checks do not count toward those final race totals. The latest Android menu test opened Career, advanced to another rival, opened Events and Night pursuit, and checked the English and Arabic pages. Two patrols were present and the test recorded their release after the head start.

The Windows automated driver escaped on 17 Cup courses and ran out of health on 11. All 28 rounds ended normally, with no automatic resets. This checks each course independently and does not write saved Cup standings. The separate Night pursuit test escaped in 98.1 seconds. A contact test reduced health from 100 to 68. Tests also covered release timing, pausing, shield protection, slow contact, hit cooldown, a stopped player reaching the deadline, losing all health in both modes and a patrol crossing all the gates without winning. The broader UI and gameplay suite passed 40 checks in English and 69 in Arabic.

The final Windows pass averaged 60.05 FPS. Its lowest course average was 59.90 on Neon Moto GP and Ash Battalion. The previous Windows build measured 51.37 on Thunder Bay and 60.10 and 60.06 on separate repeats. These earlier samples are excluded from the final values.

The historical Redmi resets were on Sun Dunes (slot 0, 46.76 s) and Ash Battalion (slot 2, 45.28 s). The old logs did not record the cause. In the first new Redmi suite all 140 racers finished, with one automatic reset on Palm Cove (slot 3, 33.12 s). A separate run then reset on Sun Dunes (slot 1, 54.12 s). This prompted the additional changes to reverse steering and rail recovery. The new test records the reason for every rescue.

## Frame timing

| Test | Mean FPS before | Mean FPS after | Mean P95 before | Mean P95 after | Courses below 30 FPS before / after |
| --- | ---: | ---: | ---: | ---: | ---: |
| Windows | 60.07 | 60.05 | 17.51 ms | 17.58 ms | 0 / 0 |
| Redmi first pass | 47.56 | 40.81 | 31.60 ms | 41.74 ms | 0 / 7 |
| Redmi second pass | 38.27 | 39.59 | 33.42 ms | 38.73 ms | 2 / 6 |

**Intermittent Redmi slowdowns remain.** The first pass lost 6.75 FPS and the second gained 1.32. The first pass dipped to 14.2 FPS on Steel Yard. The second dipped to 19.6 on Croc Creek and Red Mesa. The number of slow tracks and the P95 frame times worsened. The older first and second passes started at 28.8 and 36.2 degrees Celsius, respectively. The new passes started at 30.9 and 34.9 and ended at 34.9 and 37.3. The tests were on external power. Conditions varied, so these samples cannot establish that battery temperature or any one change caused the difference.

During the second pass, Android reported a 919 MHz maximum for the high-performance CPU cores on portions of the four consecutive slow tracks from Croc Creek through Neon Downtown. Other samples had limits up to 1986 MHz. GPU clocks were unavailable. There is no conclusive CPU versus GPU attribution.

The earlier implementation averaged 47.83 and 38.40 FPS with the same graphics tier. A separate trial of Unity's Android frame pacing averaged 36.25 FPS and 41.16 ms mean P95. That option remains off. No operating system performance, battery or thermal settings were changed.

## Local builds

The local signed Android bundle for `com.cartoonracer.game` is version 1.6, code 8. Bundle validation passed for ARM64 and ARMv7, with minimum SDK 26 and target SDK 36. The upload certificate matched 1.5 (7). The verifier compared 247 texture entries byte for byte and decoded 156 models to the original data. The editor checked 75,960 waypoint lookups. The test controller and capture flags are absent from the release metadata. Device tests used the separate test package. An in-place update has not been tested.

| File or estimate | Decimal MB |
| --- | ---: |
| Signed AAB | 202.46 |
| Estimated maximum ARM64 download | 178.66 |
| Estimated maximum ARMv7 download | 177.59 |
| Windows ZIP, 191 verified files | 374.66 |

The local AAB SHA-256 is `3F3AC129B86CBA8F1ECFFFCD82349DF2CEA5163C59BC72EE9AB6074E4875EAB3`.

## Per-course results

Redmi FPS columns compare the previous 1.6 test package with the updated one in order. The two reset counts belong to the latest builds. Pending means that a complete Redmi race has yet to be tested on that revision. The Cup result is the automated Windows driver's outcome.

| Course | Windows FPS | Redmi cool FPS | Redmi warm FPS | Final resets Windows / Redmi | Cup |
| --- | ---: | ---: | ---: | ---: | --- |
| 1. Sunny Meadow | 60.12 | 51.9 to 50.8 | 51.6 to 50.0 | 0 / 0 | Wrecked |
| 2. Candy Canyon | 60.08 | 49.5 to 50.1 | 37.0 to 48.4 | 0 / 0 | Escaped |
| 3. Dirt Rally | 60.08 | 45.8 to 42.3 | 33.9 to 43.2 | 0 / 0 | Escaped |
| 4. Sky Meadow | 60.06 | 60.0 to 60.0 | 60.1 to 60.0 | 0 / 0 | Escaped |
| 5. Robot Factory | 60.05 | 42.5 to 42.9 | 31.8 to 45.4 | 0 / 0 | Wrecked |
| 6. Candy Bay | 60.01 | 57.3 to 53.0 | 40.3 to 55.9 | 0 / 0 | Escaped |
| 7. Thunder Bay | 60.05 | 50.5 to 50.2 | 35.2 to 46.5 | 0 / 0 | Escaped |
| 8. Sunny Meadow GP | 60.07 | 53.2 to 48.1 | 38.7 to 48.2 | 0 / pending | Wrecked |
| 9. Sky Factory | 60.05 | 60.0 to 60.0 | 60.1 to 60.0 | 0 / pending | Escaped |
| 10. Neon Moto GP | 59.90 | 42.3 to 45.1 | 30.8 to 31.5 | 0 / pending | Escaped |
| 11. Choco Rapids | 60.06 | 50.2 to 49.3 | 38.2 to 34.9 | 0 / pending | Escaped |
| 12. Sugar Sprint | 60.05 | 51.0 to 50.4 | 36.4 to 36.4 | 0 / pending | Escaped |
| 13. Candy Canyon GP | 60.07 | 52.1 to 53.0 | 38.0 to 39.4 | 0 / pending | Escaped |
| 14. Robot Factory GP | 60.06 | 41.0 to 41.2 | 31.1 to 30.2 | 0 / pending | Wrecked |
| 15. Ember Ridge | 60.07 | 44.3 to 14.4 | 34.4 to 27.0 | 0 / pending | Escaped |
| 16. Pine Hollow | 60.07 | 44.5 to 15.4 | 34.1 to 33.8 | 0 / pending | Wrecked |
| 17. Sun Dunes | 60.06 | 54.0 to 18.6 | 41.8 to 41.5 | 0 / pending | Escaped |
| 18. Harvest Fields | 60.06 | 49.4 to 53.3 | 40.8 to 39.7 | 0 / pending | Escaped |
| 19. Palm Cove | 60.06 | 55.9 to 55.7 | 42.9 to 42.7 | 0 / pending | Wrecked |
| 20. Frost Peak | 60.05 | 39.1 to 36.7 | 28.9 to 29.5 | 0 / pending | Wrecked |
| 21. Croc Creek | 60.08 | 39.8 to 37.3 | 26.7 to 19.6 | 0 / pending | Escaped |
| 22. Red Mesa | 60.07 | 46.7 to 44.4 | 35.3 to 19.6 | 0 / pending | Wrecked |
| 23. Deep Delve | 60.07 | 46.6 to 15.6 | 34.5 to 19.7 | 0 / pending | Escaped |
| 24. Neon Downtown | 60.08 | 44.0 to 14.8 | 31.7 to 19.7 | 0 / pending | Wrecked |
| 25. Iron Valley | 60.06 | 37.2 to 19.3 | 37.5 to 51.7 | 0 / pending | Escaped |
| 26. Steel Yard | 60.06 | 36.6 to 14.2 | 36.0 to 43.1 | 0 / pending | Escaped |
| 27. Ash Battalion | 59.90 | 34.8 to 46.9 | 34.8 to 38.4 | 0 / pending | Wrecked |
| 28. Tigris Riverside | 60.06 | 51.5 to 59.7 | 48.9 to 52.6 | 0 / pending | Wrecked |
