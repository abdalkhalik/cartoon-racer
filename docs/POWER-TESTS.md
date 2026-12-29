# Race power checks

Build the Windows player using `CartoonRacerEditor.AndroidBuilder.BuildWindowsShots`. Launch it with `-autoshot` and a writable output folder to enable automatic driving and suppress progression saves. Use a unique log for each run. The checks run locally.

## Full races

From the project root in PowerShell, run the following command for the comparison sample.

```powershell
$player = Join-Path $PWD 'Builds\Win\CartoonRacer.exe'
Start-Process -FilePath $player -WindowStyle Hidden -Wait -ArgumentList @(
    '-batchmode','-nographics','-logFile',"$PWD\Builds\power-races.log",
    '-autoshot',"$PWD\Builds\power-races",'-powerAudit','-autoshotTier','0',
    '-autoshotLevels','0,1,2,3,4,5,6,8,10,23,24,27')
```

Course indices are zero-based. Use `0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,26,27` to cover the campaign. A session sets an initial random seed of 12345 plus the course index. Scene timing, previous races and floating-point physics can still change outcomes.

- Require `AUDIT complete` and one `AUDIT result` per course. Every racer must finish before the 420 second limit. The harness suppresses the normal straggler timeout.
- Count each `AUDIT shot` once per log and ID. A shot succeeds with at least one matching `AUDIT hit` on another racer. Exclude Teleport because a follow-through is beneficial. Do not treat `AUDIT use` as an additional shot.
- The first `AUDIT blocked` reason can coexist with a successful hit on another racer. Only summarize reasons for shots with no hits. A shot can also expire as a race ends.
- Compare the owner and victim grid slots on every hit. Any self-hit fails. Flag attack success below 55% and report sample sizes. The targeted Freeze charge should last at least 0.8 seconds. All other race hits should record `contact=immediate`. Their approach cues can expire without a hit and must never reserve a target.
- Check each oil hit for `CONTACT oil grip=True` and each tornado hit for a matching `CONTACT tornado` line with distance inside the radius and `lifting=True`. Check that a blocked rocket spends the shield without applying a second hit. The shockwave should reach the racer at the visible edge after its charge. A missed peel or a missed projectile must not cause a delayed reaction.
- Review any race with more than two resets or more than five continuous seconds below 7.2 km/h. Resets include monster catches, stalls and out-of-bounds recovery. The sample preceding each reset includes speed, heading and lateral offset.

## Reproduce the 62-race handling check

Run each comma-separated group in its own process using the command above. Add `'-auditSeed','13345'` to the arguments for the second pass. The audit adds the level index to each seed and prints it in `AUDIT seed`.

| Base seed | Groups for `-autoshotLevels` |
| --- | --- |
| 12345 | `0,1,2,3,7,9,11` · `4,5,6,8,12,13,14` · `10,23,24,27,15,16,17` · `18,19,20,21,22,25,26` |
| 13345 | `0,1,2,3,7,9,11,12,13` · `4,5,6,8,14,15,16,17,18` · `10,23,24,27,25,26,19,20,21,22` |
| 14345 | `24,25` |
| 14355 | `25,26` |
| 14365 | `26,24` |

Check for 310 individual `AUDIT racer` finishes. Each `AUDIT handling` line counts car inversions and tank wall turns. A turn succeeds when the tank comes within seven degrees of the inward heading. Review any timeouts at 2.35 seconds. Check the motorcycle levels 2, 9, 20 and 21 and the tank levels 24–26 separately for resets.

## Windows Medium graphics

Use two passes so the simulated race clock never supplies an FPS reading. Each pass uses the PC render pipeline, Medium graphics and five drivers. Keep the graphics device enabled even in batch mode.

```powershell
$player = Join-Path $PWD 'Builds\Windows-Handling\CartoonRacer.exe'
foreach ($mode in @('-pcFps', '-pcAudit')) {
    $out = Join-Path $PWD "Builds\Check$mode"
    Start-Process -FilePath $player -WindowStyle Hidden -Wait -ArgumentList @(
        '-batchmode','-job-worker-count','2','-noaudio','-logFile',"$out.log",
        '-autoshot',$out,'-powerAudit',$mode,'-autoshotTier','medium',
        '-screen-width','1920','-screen-height','1080','-screen-fullscreen','0',
        '-autoshotLevels','0,1,2,3,4,5,6')
}
```

Repeat for the remaining indices with new output paths. The `-pcFps` pass measures six real seconds near the start of each race after at least three seconds of warm-up. It checks that the main camera renders once per measured frame to a 1920 × 1080 target with the HUD and writes a 640 × 360 preview before measurement. Inspect `FPS` lines for the preset, resolution, render scale, mean FPS and frame times in milliseconds. The target is 60 FPS. Offscreen rendering omits Windows presentation and does not measure the entire race. Background scheduling and other applications affect the results.

The `-pcAudit` pass runs each race to completion using a fixed simulation clock. Check the finish, reset, contact and handling logs described above. Do not use the duration of that process to estimate FPS.

## Oil and ice

Use the Windows PC commands above with `-autoshotLevels 0`, `-pcAudit -powerTrials -playerTrials -surfaceProof` and the graphics tier of interest. Use `2` for Ultra, `medium` for Medium and `0` for Low. Wait for the previous process to exit before starting each test. Reuse those presets with `-pcFps` to compare rendering at the same screen size. The PC pipeline normally uses render scale 1.0 for Ultra and Medium, 0.8 for Low.

The surface check places the same car on Sunny Meadow and drives through a deployed oil slick followed by a deployed ice patch. The two `PATCH` lines report first affected speed, minimum speed in km/h, peak absolute slip angle in degrees, seconds above eight degrees of slip, total seconds of reduced grip and owner immunity. Check the saved PNGs and watch for `PATCH FAIL`. The flat-road trials follow these checks. They also cover the targeted freeze hit, which differs from crossing leftover ice.

## Vehicle response

Use the Windows player with `-pcAudit -handlingProbe -autoshotLevels 0,2,3,5,6,24` and the same `-powerAudit`, `-autoshot` and batch-mode options above. Repeat with `-coastProbe` for the no-hit control. AI drivers park ahead of the test. The measured vehicle accelerates on the starting straight. After 2.35 seconds, the test passes a side impact to the normal hit handler. It measures the next 1.2 seconds with no steering correction. This test isolates the reaction and skips projectile travel.

Read the six `RESPONSE` lines for entry and minimum speed in km/h, peak heading change, bank and slip in degrees. Bank uses rider lean on the bike. Check that the control stays on the straight. A wall strike in the control invalidates a comparison. Compare the ordinary boat and speedboat individually. Use full races to check stability, respawns, tank pivots and completion.

## Slow frames

Add `-slowFrames 32` to a `-powerAudit -pcFps` run to follow each race for 32 seconds. `-pcAudit` runs the races faster and is not a measurement. Leave the computer alone during the run.

| Line | Meaning |
| --- | --- |
| `SLOW 5 t=2.5 ms=110.0 gc=0 powers= Whirlpool(2) new=T:FX_Foam` | Track 5, race time 2.5 seconds, a frame of 110 ms. `gc` counts memory clean-ups in the frame. `powers` lists the powers used in the last 0.4 seconds. `new` names the textures (T), meshes (M) and sounds (A) made since the last slow frame. Materials also start with M. |
| `Compiled shader: ...` | The graphics driver prepared a shader just before this line. |
| `SLOWSUM 5 frames=1900 slow=7 worst=116.1` | Frames in the run, frames over 24 ms and the longest frame. |

A power or an effect that shows up in `new` during a race belongs in `PowerWarmup`. The first seconds of the first track also hold work of Windows itself, so compare a second run of the same track.

## Controlled checks

Run the command again with `-autoshotLevels 0` and a different log for each extra flag. Keep `-powerAudit` enabled.

| Extra flag | Expected output |
| --- | --- |
| `-powerTrials` | A control, 11 direct hits and four variations on flat asphalt. Each direct hit should cost 1.6–2.4 seconds over 130 m. |
| `-powerTrials -playerTrials` | Use the player steering assist of 0.7 instead of AI assist. |
| `-powerTrials -noAssistTrials` | Use the player steering with assist at zero. |
| `-powerTrials -classicTrials` | Run with classic handling. The overrides do not write saved settings. |
| `-powerTrials -playerTrials -centreTrials` | Apply a centred hit on a straight. A level car should have near-zero yaw after a centred rocket. Oil and the four variations keep their side offsets. |
| `-powerTrials -playerTrials -centreTrials -steerTrials` | Apply 80% steering between 0.12 and 0.60 seconds. Compare heading at 0.72 seconds and speed after one second with the unhit car. Omit `-centreTrials` to test countersteering into a side strike. |
| `-powerProof` | 28 individual `PROOF PASS` lines and `PROOF COMPLETE failures=0`. Covers defenses, queue transfer, draft, gates, traps, paint, tornado near misses, shield consumption, same-tick mine response and protection after a hit. |

The impact test logs minimum speed in km/h, signed peak slip in degrees, peak yaw rate in degrees per second and final slip. Slip measures the angle between travel and the car’s nose. Look for `TRIAL FAIL` and check the 11 direct times separately. OilMirror reverses the impact side. OilCounter steers against the slide from 0.08 to 0.48 seconds. IcePatch simulates 1.7 seconds of contact with the residual ice sheet. BananaSlow starts at half speed. The variations have different inputs and do not share the direct time target. The tornado uses guided travel and records zero speed while carried.

Use the same steering assist for each comparison. The player trials start on a straight under full throttle. They test the car controller, even for powers that normally target a plane, tank or boat. Check those vehicles on their own tracks. A peak slip reading is the largest angle between the nose and the velocity vector during the test. It cannot tell you how far a vehicle moved across the road. Review the contact and the recovery separately in the race footage.

For pictures, omit `-batchmode` and `-nographics` in the proof run. Use `-autoshotTier 1` for the Balanced look. The staged images show the warning, hit banner and twister. They do not measure phone frame rate or vibration.

Validate the Android build separately. Use a test phone for held and tapped item input, vibration, audio, smoothness, background/resume and save continuity before release.

## Pictures of the speed power

`-powerAudit -boostPictures scrambler,superbike -autoshotLevels 2,9 -autoshotTier 2` takes one vehicle for each track: start, middle and end as the player sees them, and the middle from close by on both sides.
