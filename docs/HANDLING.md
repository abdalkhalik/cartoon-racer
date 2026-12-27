# Vehicle handling

CarFactory applies MachineHandling after vehicle setup and before rival variation. The race and arena directors combine the surface, preferred course and upgrades for each machine. The 4% bonus changes top speed only. The garage bars compare base vehicles in the same family. They do not include purchases or a course bonus.

Roadster, Pip, Cruiser, Buggy and Zipspark have playable car profiles. The tuk-tuk, monster truck, go-kart and ice-cream van are benchmark profiles on a shared chassis. They have no garage entries or save IDs yet. Zipspark and the van use base speed limits of 30.91 and 30.37 m/s to keep the calculated lap times close.

## Flat-road measurements

Run the Unity editor with the project closed or use an isolated project copy. Use an empty scene so other colliders stay off the test floor.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.5.2f1\Editor\Unity.exe'
Start-Process -FilePath $editor -WindowStyle Hidden -Wait -ArgumentList @(
    '-batchmode','-nographics','-projectPath',('"' + $PWD.Path + '"'),
    '-executeMethod','CartoonRacerEditor.MachineHandlingAudit.Run',
    '-logFile',('"' + $PWD.Path + '\handling-test.log"'),'-quit')
```

Look for `HANDLING MEASURED 81` and a successful editor exit. The test writes `Builds/handling.csv` and `Builds/curves.csv`. It uses 20 ms physics steps, the tyre model, 70% assist and neutral upgrades. The 25 m bend estimate uses steady lateral acceleration. It is a derived speed, not a timed lap.

The test checks five targets per car within 5% of the brief. It also checks boost duration, spawn settings, finite speed and upright motion across nine surfaces. Lap projections on the proposed track points are a separate estimate.

## Campaign checks

Use the [race checks](POWER-TESTS.md) for full races. Keep the level order and base seed per process when comparing results. The power audit includes alternate rival machines. A standalone group of tank races can produce different encounters from a tank race after other levels. Keep those results separate.

Count every reset, including hazards. Report the completed tank turns and timeouts separately. A reset alone cannot identify a steering failure. Trace the caller of `CarController.RespawnAtLastSafePoint` in a test copy if the cause is unclear.
