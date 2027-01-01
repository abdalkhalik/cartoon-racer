# Cartoon Racer 1.6 (8) local release checks

Phase 9 was skipped. This build combines Phase 7 and Phase 8 with the Android packaging changes below. No server infrastructure was added. Google Play has not received this build.

## Files and size

Android figures compare this candidate with the archived signed 1.5 (7) release. The Windows comparison measures two ZIP settings for the same tested executable. Sizes are decimal MB.

| File | Before | After | Saved | Reduction |
| --- | ---: | ---: | ---: | ---: |
| Upload bundle | 222.98 MB | 202.42 MB | 20.57 MB | 9.22% |
| arm64-v8a maximum download | 191.88 MB | 178.63 MB | 13.25 MB | 6.91% |
| armeabi-v7a maximum download | 190.32 MB | 177.56 MB | 12.76 MB | 6.70% |
| Windows ZIP, Phase 8 to 10 | 390.61 MB | 374.65 MB | 15.96 MB | 4.09% |

The APK download estimates come from bundletool 1.17.2 with ABI splits. Google Play delivery and installed size can differ. The earlier 165 MB ARM64 stretch target remains unmet.

## Verification

- Bundletool validated the bundle for com.cartoonracer.game, version 1.6 (8), minimum SDK 26, target SDK 36. Both ARM64 and ARMv7 include Unity and IL2CPP. All six packaged ARM64 libraries had load segment alignment of at least 16 KiB. The release has debugging and Android test mode disabled.
- The Java signature verified, and the upload certificate matches the signed 1.5 (7) bundle. The verification script rejected an incorrect version and a separate debug-signed test bundle. Recheck from the repository root with the PowerShell command below.
- The release excludes the command-line screenshot driver and its startup hooks on Android. A development build or the CR_CAPTURE_TOOLS scripting symbol enables it. The QA-only phone controller and capture flags were absent from the final IL2CPP metadata.
- All 156 model payloads decoded to the original bytes. All 247 texture entries checked against version 1.5 were byte-identical. The editor also checked 75,960 waypoint queries against a reference implementation. No graphics preset was reduced.
- All 191 Windows ZIP entries matched the Phase 8 ZIP byte for byte after decompression. The Phase 10 code change applies to Android only. The Windows results below are the tests of this exact executable.

### Recheck the local Android release

~~~powershell
./Tools/Verify-PlayBundle.ps1 -Bundle ./Builds/Phase10/CartoonRacer-1.6-8.aab -PreviousBundle ./Builds/CartoonRacer-1.5-7.aab -VersionName 1.6 -VersionCode 8
~~~

## Device tests

The [Phase 8 race results](PHASE8-RESULTS.md) cover complete five-driver races on both devices. The Phase 10 Android check repeated the rendered Medium benchmark across all 28 courses in a separate ARM64 IL2CPP test package. It used the same game code with a test controller, so the regular Redmi installation and career were preserved. An in-place Play Store update has not been tested.

| Medium | Phase 7 | Phase 8 | Phase 10 | Phase 10 mean P95 |
| --- | ---: | ---: | ---: | ---: |
| Windows | 60.06 FPS | 60.06 FPS | 60.06 FPS | 17.51 ms |
| Redmi | 48.84 FPS | 39.96 FPS | 39.50 FPS | 35.77 ms |

The Phase 10 mean on the Redmi was 19.1% lower than the Phase 7 mean and 1.2% lower than Phase 8. The three slowest measurements shifted between runs. The battery sensor ranged from 26.4 to 33.8 degrees Celsius in Phase 7, 33.1 to 36.8 in Phase 8 and 35.1 to 38.2 in Phase 10. The final run followed a 17-minute idle interval. Battery temperature is only a proxy for how hot the device was.

## Retesting six courses below 20 FPS

These courses fell below 20 FPS in at least one full pass. Each extra run used one fresh launch and the same six courses in the order shown. The test order was Phase 8, the archived Phase 7 benchmark, then Phase 10. These samples are excluded from the 28-course averages.

| Course | 8 original | 10 original | 8 repeat | 7 repeat | 10 repeat |
| --- | ---: | ---: | ---: | ---: | ---: |
| Candy Bay | 19.2 | 56.8 | 39.0 | 54.9 | 56.0 |
| Thunder Bay | 15.6 | 48.9 | 36.3 | 48.4 | 48.3 |
| Sunny Meadow GP | 18.5 | 39.5 | 40.0 | 44.8 | 53.2 |
| Neon Moto GP | 41.0 | 16.2 | 32.2 | 36.9 | 42.0 |
| Choco Rapids | 53.3 | 17.3 | 38.7 | 17.6 | 53.1 |
| Croc Creek | 27.6 | 17.3 | 27.1 | 31.7 | 37.6 |

The Phase 8 repeat averaged 35.55 FPS, starting at 38.3 degrees Celsius. The Phase 7 and 10 repeats started at 37.5 and 37.7 degrees and averaged 39.05 and 48.37 FPS, respectively. Choco Rapids dropped to 17.6 FPS in Phase 7 and reached 53.1 FPS in Phase 10. All three sub-20 readings in Phase 10 rose above 37 FPS when sampled again.

The changes between runs are large enough that the short repeat cannot establish a performance gain. The low readings can also occur on the older build. These runs demonstrate intermittent slowdowns and do not establish the cause. The 28-course results above include the slow readings.

## Remaining checks before distribution

Long sessions on the Redmi still show noticeable frame drops. A sustained graphics profile with measured CPU and GPU frame times would help explain them. The benchmarks measure frame intervals but do not isolate either processor.

All three test packages logged a missing Google Play AssetPackManager class at startup and fell back from two antialiasing samples to one on a render surface. The signed bundle contains only a base module. All 28 tracks loaded and finished in the separate Phase 8 race tests. A Play-delivered update and actual Play delivery behavior remain untested.

## Per-course Redmi performance

Each sample followed six seconds of warm-up and measured nine seconds of driving. Averages weight all courses equally. Repeats are separate from these results.

| # | Course | 7 FPS | 8 FPS | 10 FPS | 10 P95 ms |
| ---: | --- | ---: | ---: | ---: | ---: |
| 1 | Sunny Meadow | 52.5 | 51.1 | 53.2 | 33.3 |
| 2 | Candy Canyon | 49.6 | 49.4 | 49.1 | 33.3 |
| 3 | Dirt Rally | 43.3 | 43.2 | 43.0 | 33.4 |
| 4 | Sky Meadow | 60.1 | 60.0 | 60.0 | 17.0 |
| 5 | Robot Factory | 43.5 | 43.5 | 42.9 | 33.4 |
| 6 | Candy Bay | 54.0 | 19.2 | 56.8 | 33.3 |
| 7 | Thunder Bay | 46.5 | 15.6 | 48.9 | 33.4 |
| 8 | Sunny Meadow GP | 52.1 | 18.5 | 39.5 | 33.4 |
| 9 | Sky Factory | 60.0 | 60.0 | 60.0 | 16.7 |
| 10 | Neon Moto GP | 42.3 | 41.0 | 16.2 | 66.7 |
| 11 | Choco Rapids | 48.8 | 53.3 | 17.3 | 66.7 |
| 12 | Sugar Sprint | 51.0 | 52.1 | 37.1 | 33.4 |
| 13 | Candy Canyon GP | 51.9 | 50.2 | 39.5 | 33.4 |
| 14 | Robot Factory GP | 42.5 | 43.0 | 31.8 | 33.4 |
| 15 | Ember Ridge | 44.4 | 46.1 | 34.8 | 33.4 |
| 16 | Pine Hollow | 45.2 | 44.9 | 34.8 | 33.4 |
| 17 | Sun Dunes | 54.1 | 41.5 | 42.2 | 33.4 |
| 18 | Harvest Fields | 53.7 | 39.1 | 42.5 | 33.4 |
| 19 | Palm Cove | 52.4 | 39.7 | 44.1 | 33.4 |
| 20 | Frost Peak | 39.8 | 30.3 | 31.1 | 33.4 |
| 21 | Croc Creek | 39.4 | 27.6 | 17.3 | 66.7 |
| 22 | Red Mesa | 45.9 | 33.8 | 34.0 | 33.4 |
| 23 | Deep Delve | 45.8 | 35.1 | 36.2 | 33.4 |
| 24 | Neon Downtown | 43.0 | 29.9 | 33.0 | 33.4 |
| 25 | Iron Valley | 50.8 | 37.6 | 40.1 | 33.4 |
| 26 | Steel Yard | 47.0 | 33.4 | 35.3 | 33.4 |
| 27 | Ash Battalion | 47.8 | 33.3 | 36.4 | 33.4 |
| 28 | Tigris Riverside | 60.0 | 46.6 | 48.9 | 33.4 |

## SHA-256

~~~text
a2400e52ca445296c484d3b3978e469c883da19bf7f683251aea80f5273c16de  CartoonRacer-1.6-8.aab
b3e314427bfc4dab59a345d8010f150778d39f042d531bf429662a1318e0fccd  CartoonRacer-Windows-10.zip
~~~
