# Track layouts and checks

The campaign still uses the same 28 indices. Sixteen course methods use authored positions in `CourseLayouts.cs`. Each position uses Unity metres in X, Y, Z order. The last segment joins the first sample automatically. The 12 variants derive their paths from fresh copies of these positions. Reversal keeps sample zero in place and reverses the rest of the loop. Boat variants use a flat water surface.

## Phase 3C variants

| Course | Source | Changes |
| --- | --- | --- |
| Sunny Meadow GP | Sunny Meadow | Reverse direction and six-metre rows with the same five racers |
| Candy Canyon GP | Candy Canyon | Reverse direction with both bridge branches |
| Robot Factory GP | Robot Factory | Night lighting and three fast conveyors |
| Dirt Rally | Pine Hollow | 11.5 m dirt course for bikes in the meadow |
| Neon Moto GP | Neon Downtown | Reverse direction on an 11.5 m road |
| Sky Factory | Sky Meadow | Reverse direction with five pairs of cooling towers |
| Candy Bay | Palm Cove | Scale the horizontal coordinates to 90% |
| Choco Rapids | Croc Creek | A current that tapers off near the banks |
| Sugar Sprint | Thunder Bay | Reverse direction |
| Iron Valley | Harvest Fields | 20 m dirt road |
| Steel Yard | Robot Factory | Two rounded connections replace the crossing, keeping the route at ground level |
| Ash Battalion | Ember Ridge | Outer rim with a sloped return in place of the inner spiral |

In Robot Factory GP, the centre eight metres of each 36 m conveyor accelerate grounded vehicles along the road at 7 m/s². In Choco Rapids, the current accelerates boats at up to 2.8 m/s² along the channel. Both effects stop for finished racers. The features use the racer's current road index to distinguish nearby track sections.

## Starts and crossings

The builder resamples at about three metres. Point zero stays at the supplied start line. Grid rows normally sit nine metres apart. On a short straight the grid uses a six-metre stagger to keep the last car clear of the bend. Frost Peak runs for two laps because the new course measures 3.16 km and three laps exceeded the seven-minute race check.

Candy Canyon, Robot Factory and their GP variants each have one overpass. For these courses, compare samples at least 35 indices apart around the loop. Mark the upper and lower branches where they approach within 30 horizontal metres with more than 3.5 metres of elevation difference. The terrain uses a lowered copy of the deck centreline. The road mesh and driving waypoints retain their original heights.

The deck has short shoulders, two parapets and four supports outside the lower lane. Shorten the lower road's tall collision walls under the deck. Keep using the racer's current road index as the hint when finding a safe reset point.

## Boat logs

The local X axis of each floating log spans the channel. Halving the root scale on that axis shortens the visible cylinder or crafted mesh, trigger and solid collider together. Use the reduced half-width when calculating safe movement. The travel target and log diameter stay unchanged.

## Repeating the tests

Use `CartoonRacerEditor.PhysicsAudit.Run` to check the starting grid, solid obstacles, walls, ribbon folds and driving clearance. The four bridge levels also check the piers, terrain heights, wall clearance and local road searches on both branches.

Use the [Windows race commands](POWER-TESTS.md) with three base seeds of 12345, 13345 and 14345. Run each group in a fresh player, once per seed.

| Group | Zero-based level indices |
| --- | --- |
| New land courses A | 1,4,19,21,16,22,17 |
| Other new courses | 3,6,20,15,0,23,18,14,27 |
| Tank, bike and plane variants | 25,26,24,2,9,8 |
| Water and GP variants | 13,10,7,12,5,11 |

Add `-auditRoute` to log the sampled route and variant settings. Check for 10 towers on Sky Factory, the night flag and three active conveyors on Robot Factory GP, a 24 m grid span on Sunny Meadow GP and a positive current step count on Choco Rapids.

For focused retests use one index per process. Confirm each `AUDIT seed` value equals the base plus the course index. A separate process can change the collision sequence. Keep the full group logs and identify any focused retests in the report.

Check for all five finishes within 420 seconds, at most two resets, no more than five consecutive seconds below 7.2 km/h, no car inversions and no tank turn timeouts. Check every water course for a positive `AUDIT logs` count and a scale of 0.5. The player also checks the world widths of both boxes. Three passes total 84 races and 420 individual finishes.
