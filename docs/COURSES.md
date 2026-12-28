# Track layouts and checks

The campaign still uses the same 28 indices. Sixteen course methods use authored positions in `CourseLayouts.cs`. Each position uses Unity metres in X, Y, Z order. The last segment joins the first sample automatically. The three GP levels and the nine other variants retain their existing layouts until Phase 3C.

## Starts and crossings

The builder resamples at about three metres. Point zero stays at the supplied start line. Grid rows normally sit nine metres apart. On a short straight the grid uses a six-metre stagger to keep the last car clear of the bend. Frost Peak runs for two laps because the new course measures 3.16 km and three laps exceeded the seven-minute race check.

Candy Canyon and Robot Factory each have one overpass. For these courses, compare samples at least 35 indices apart around the loop. Mark the upper and lower branches where they approach within 30 horizontal metres with more than 3.5 metres of elevation difference. The terrain uses a lowered copy of the deck centreline. The road mesh and driving waypoints retain their original heights.

The deck has short shoulders, two parapets and four supports outside the lower lane. Shorten the lower road's tall collision walls under the deck. Keep using the racer's current road index as the hint when finding a safe reset point.

## Boat logs

The local X axis of each floating log spans the channel. Halving the root scale on that axis shortens the visible cylinder or crafted mesh, trigger and solid collider together. Use the reduced half-width when calculating safe movement. The travel target and log diameter stay unchanged.

## Repeating the tests

Use `CartoonRacerEditor.PhysicsAudit.Run` to check the starting grid, solid obstacles, walls, ribbon folds and driving clearance. The two bridge levels also check the piers, terrain heights, wall clearance and local road searches on both branches.

Use the [Windows race commands](POWER-TESTS.md) with three base seeds of 12345, 13345 and 14345. Run each group in a fresh player, once per seed.

| Group | Zero-based level indices |
| --- | --- |
| New land courses A | 1,4,19,21,16,22,17 |
| Other new courses | 3,6,20,15,0,23,18,14,27 |
| Tank, bike and plane variants | 25,26,24,2,9,8 |
| Water and GP variants | 5,10,11,7,12,13 |

For focused retests use one index per process. Confirm each `AUDIT seed` value equals the base plus the course index. A separate process can change the collision sequence. Keep the full group logs and identify any focused retests in the report.

Check for all five finishes within 420 seconds, at most two resets, no more than five consecutive seconds below 7.2 km/h, no car inversions and no tank turn timeouts. Check every water course for a positive `AUDIT logs` count and a scale of 0.5. The player also checks the world widths of both boxes. Three passes total 84 races and 420 individual finishes.
