# Phase 6C through 6J checks

This is a local test candidate. See the [feature guide](PHASE6-GUIDE.md) for the new controls and the [6A and 6B report](PHASE6-RESULTS.md) for the previous hardware, size and timing data.

## Race results

| Test | Observed result |
| --- | --- |
| Campaign | 28 courses, 140 of 140 racers finished. No automatic resets, flips or tank turn timeouts on the final run. |
| Boss battles | 28 of 28 passed. No player or boss resets. The test ran 16 payout checks per course. A pass checks race and reward logic, including losses. |
| Relays | Three of three passed, 30 vehicle changes, no resets and no missed switches on the final runs. |
| World Tour | Eight circuits in two directions. All 80 racers finished across 16 races without a reset. |
| Custom reverse | The test driver completed all 28 campaign tracks in the opposite direction against two rivals. No resets. |
| Practice events | The sprint passed the finish gate. Pursuit showed a loss. High water and Lava rush finished before their deadlines. A deliberately stationary car timed out in High water. |
| Controls | 15 of 15 editor checks passed. |
| Feature audit | 40 of 40 passed. Includes the weekly boundary, shop, pursuit lights, paused viewfinder, firing, warning or arming, contact and recovery for every new gadget, range rejection, a shield block, a single item transfer and unchanged wallet, medals and stars. |

The first campaign run logged one reset at Palm Cove. A grounded driver moving forward while turning back onto the road can now get up to 1.5 more seconds to recover. A stopped or reversing car still gets assistance. Sunset Delta logged three resets when cars slid off the raised start deck. The deck now extends past the rails. Both courses passed isolated retests before the complete campaign and relay reruns.

The full race simulations used the Windows automation player with the AI driving, graphics disabled and a 20 ms simulation step. Standard and Tour runs waited for every driver to cross. Boss and Tour tests used the feature build before the final recovery adjustments. The final campaign test used the updated code in an isolated player with earlier graphics resources. Relay, reverse and event tests ran on the new Windows player before the last shader change. The feature and timing tests were repeated after it. Random traffic and item choices can still produce resets in other races.

All eight new gadgets landed during the final campaign simulation, for 95 recorded contacts. The first scripted pulse attempt was out of range. The test now places a target closer and separately verifies that an out-of-range attempt leaves the item in the driver's inventory.

## Progress and Wi-Fi

- An existing Windows profile showed its prior campaign win and boss trophy. The career test accepted a qualifying result and rejected one for an expired week. A separate Redmi test app restored all five style settings across a process restart. No test replaced the official Android app or the existing test install. An in-place signed upgrade on a production save remains untested.
- A Windows test client using the game's network code joined a Redmi-hosted race on local Wi-Fi. The phone displayed the moving cyan ghost, then continued in solo mode after the peer disconnected. A two-peer loopback test covered the room check, positions, orientation packets, racing states, finish times and timeout. A full competitive finish on two physical phones remains untested.
- Photo mode paused the race and showed the viewfinder. The Redmi test used the Save button and retrieved a PNG from the app files. It shows twin stripes, gold rims and blue underglow with the race and camera controls hidden. The performance readout along the top is specific to the test app.

## Android size

| Metric | 1.5 | 6B | 6J |
| --- | ---: | ---: | ---: |
| Upload bundle | 222.98 MB | 203.23 MB | 203.54 MB |
| ARM64 maximum download | 191.88 MB | 179.16 MB | 179.34 MB |
| ARMv7 maximum download | 190.32 MB | 178.09 MB | 178.26 MB |

The candidate retains **19.45 MB** of bundle savings and approximately **12.54 MB** of ARM64 savings over 1.5. The 145–165 MB ARM64 stretch target remains open. Bundletool 1.17.2 estimates the maximum download by CPU architecture. Decimal MB are used. Installed files and caches have different sizes. This is a local 1.6 (8) test bundle with a debug signature. It cannot be uploaded to Google Play as a production update.

The final bundle matched the 1.5 reference on all 247 checked resource textures and all 156 decoded source models. The editor also checked 75,960 waypoint queries. The changes reuse existing art and keep both ARM targets.

## Redmi Note 8 Pro

The final 28-track mean was **44.45 FPS**. The mean per-track P95 was **33.97 ms** and the worst frame took 83.4 ms. The lowest average was **15.5 FPS on Ember Ridge**. The earlier 6B run measured 46.81 FPS and 32.20 ms. Traffic and item choices vary on the phone. One pass does not establish a performance trend.

The separate ARM64 IL2CPP test app used OpenGL ES 3 on a 2340 × 1080 screen, Medium, render scale 0.70. Each sample followed six seconds of driving and lasted nine seconds. The final pass used the current game scripts and shaders, with a separate package name and a driving and timing helper. The mean reported level load was 1.06 seconds. Battery temperature changed from 31.0 to 36.8 °C. Unity reported 164 to 217 MB allocated. This excludes unreported graphics memory and is not total operating-system memory use.

The initial feature build averaged 47.53 FPS and 32.78 ms mean P95. A connection reset interrupted the log reader during that first run. All 28 measurements were recovered from the same running process. On the final build Red Mesa measured 32.7 FPS and Croc Creek measured 28.4 FPS.

**The slowdown extends beyond Ember Ridge.** In campaign order the first 14 tracks averaged 49.89 FPS, close to 49.58 FPS in 6B. The final eight averaged 35.35 FPS, down from 41.75 FPS in 6B. The tests always run these tracks late in the session, so the comparison cannot isolate heat, track complexity or game code as the cause.

**Final build retest.** After a short break and a fresh install of the same test APK, battery temperature started at 36.3 °C and ended at 36.2 °C. Both tracks ran faster in this short session. The cause of the intermittent slowdown remains open. The full-run average and track table retain the original readings.

| Run order | Full pass FPS | Retest FPS | Retest P95 ms | Worst frame ms |
| --- | ---: | ---: | ---: | ---: |
| 1. Ember Ridge | 15.5 | 46.9 | 33.3 | 33.6 |
| 2. Red Mesa | 32.7 | 47.2 | 33.3 | 33.5 |
| 3. Ember Ridge | 15.5 | 48.3 | 33.4 | 33.6 |

**Red Mesa on the earlier feature build** measured 16.8 FPS once with a worst frame of 66.9 ms. On a warmer phone with the custom parts enabled it ran at 33.3 and 34.9 FPS. Croc Creek reached 27.7 FPS on that warm repeat. The comparison below used fresh installs at similar starting battery temperatures and the same three-race order. It did not reproduce the large drop. Temperature, traffic and styling varied between sessions, so no single cause is established.

| Fresh install | Start | Red Mesa | Croc Creek | Red Mesa repeat |
| --- | ---: | ---: | ---: | ---: |
| 6B | 35.0 °C | 45.9 FPS | 38.0 FPS | 47.5 FPS |
| Early 6J test app | 34.8 °C | 48.1 FPS | 38.7 FPS | 47.3 FPS |

## Windows

The i7-11800H and RTX 3070 Laptop GPU ran Direct3D 11 at 1920 × 1080, Medium, render scale 1.00, with a 60 FPS cap. The hidden game used two job workers, below-normal priority and six logical processors. Only one desktop game ran at once. Each measured interval started after three seconds of racing and lasted at least six seconds. The course seed was 12345 plus the zero-based track index.

**First pass** averaged **59.16 FPS** and 18.27 ms for the mean of the per-track P95 values. Unity was also exporting iOS on a separate set of CPU cores. The slowest frame took 1,230.21 ms on Sunny Meadow GP. That timing coincided with compilation. It does not prove causation.

Before the final rendering fix, all three courses with a reading below 59.95 FPS or a frame of at least 30 ms ran again after the build stopped.

| Track | First FPS | First worst ms | Repeat FPS | Repeat worst ms |
| --- | ---: | ---: | ---: | ---: |
| Sunny Meadow GP | 42.35 | 1,230.21 | 60.07 | 23.79 |
| Sky Factory | 53.03 | 218.04 | 60.05 | 19.91 |
| Robot Factory GP | 59.34 | 47.54 | 60.06 | 19.02 |

**Final build** averaged **60.06 FPS** with a mean per-track P95 of **17.44 ms** and a worst frame of **21.30 ms**. The slowest average was 60.05 FPS on Candy Canyon. This pass followed the complete Unity rebuild. The game uses the same Medium preset as before. Slight readings above 60 reflect sampling near a frame cap.

## Per-track results

These are the complete final passes on both devices. P95 measures frame time in milliseconds. Lower is better. Full race finish counts come from separate simulations.

| # | Track | Redmi FPS | P95 ms | Windows FPS | P95 ms | Finishers | Resets |
| ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | Sunny Meadow | 50.1 | 33.3 | 60.10 | 17.33 | 5/5 | 0 |
| 2 | Candy Canyon | 49.3 | 33.3 | 60.05 | 17.59 | 5/5 | 0 |
| 3 | Dirt Rally | 43.7 | 33.4 | 60.05 | 17.55 | 5/5 | 0 |
| 4 | Sky Meadow | 60.0 | 17.1 | 60.06 | 17.39 | 5/5 | 0 |
| 5 | Robot Factory | 45.0 | 33.4 | 60.05 | 17.38 | 5/5 | 0 |
| 6 | Candy Bay | 55.5 | 33.3 | 60.07 | 17.60 | 5/5 | 0 |
| 7 | Thunder Bay | 48.6 | 33.3 | 60.05 | 17.48 | 5/5 | 0 |
| 8 | Sunny Meadow GP | 53.7 | 33.3 | 60.06 | 17.39 | 5/5 | 0 |
| 9 | Sky Factory | 60.0 | 16.7 | 60.06 | 17.34 | 5/5 | 0 |
| 10 | Neon Moto GP | 41.8 | 33.4 | 60.08 | 17.39 | 5/5 | 0 |
| 11 | Choco Rapids | 48.5 | 33.3 | 60.07 | 17.62 | 5/5 | 0 |
| 12 | Sugar Sprint | 49.8 | 33.3 | 60.05 | 17.45 | 5/5 | 0 |
| 13 | Candy Canyon GP | 50.9 | 33.3 | 60.07 | 17.49 | 5/5 | 0 |
| 14 | Robot Factory GP | 41.5 | 33.4 | 60.05 | 17.47 | 5/5 | 0 |
| 15 | Ember Ridge | 15.5 | 83.3 | 60.06 | 17.50 | 5/5 | 0 |
| 16 | Pine Hollow | 44.2 | 33.4 | 60.06 | 17.51 | 5/5 | 0 |
| 17 | Sun Dunes | 56.4 | 33.3 | 60.05 | 17.51 | 5/5 | 0 |
| 18 | Harvest Fields | 50.9 | 33.3 | 60.07 | 17.40 | 5/5 | 0 |
| 19 | Palm Cove | 57.3 | 17.0 | 60.06 | 17.40 | 5/5 | 0 |
| 20 | Frost Peak | 39.1 | 33.4 | 60.06 | 17.44 | 5/5 | 0 |
| 21 | Croc Creek | 28.4 | 50.0 | 60.07 | 17.43 | 5/5 | 0 |
| 22 | Red Mesa | 32.7 | 33.4 | 60.08 | 17.35 | 5/5 | 0 |
| 23 | Deep Delve | 33.7 | 33.4 | 60.06 | 17.55 | 5/5 | 0 |
| 24 | Neon Downtown | 31.5 | 33.4 | 60.07 | 17.28 | 5/5 | 0 |
| 25 | Iron Valley | 38.5 | 33.4 | 60.06 | 17.31 | 5/5 | 0 |
| 26 | Steel Yard | 34.1 | 33.4 | 60.05 | 17.43 | 5/5 | 0 |
| 27 | Ash Battalion | 35.7 | 33.4 | 60.08 | 17.41 | 5/5 | 0 |
| 28 | Tigris Riverside | 48.2 | 33.3 | 60.06 | 17.43 | 5/5 | 0 |

## Build details and limits

- Unity 6000.5.2f1 produced the Windows Mono player. A close-up exposed missing stripes in the Medium shader. That path now uses the same decal edges and colours as the detailed graphics path. All three targets were rebuilt. The release folder excludes the external phone driver and socket tester. The prior Windows installation was left alone.
- Unity exported a 1.6 Xcode project with zero build errors, the test identifier `com.cartoonracer.game.test`, iOS 15 deployment target and a local network usage description. The Mac was unreachable. Xcode compilation, signing, installation, thermal checks and live iPhone gameplay remain open.
- Existing diagnostics include a possible uninitialized value warning in the headlight shader and a missing Play Asset Pack Manager class in the standalone Android test APK. All courses loaded. Play-delivered installation remains unverified.
- The Windows game, iOS export, Android test bundle, screenshots, raw logs and CSV are local artifacts under `Builds/Phase6Final`. Current packages and timing data are in the `Final` subfolder. They are excluded from Git. No external artwork or packages were added during 6C through 6J. No store submission was made.
