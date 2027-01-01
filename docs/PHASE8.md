# Cartoon Racer Phase 8

The 28 campaign courses, purchases and saved progress are preserved. Built courses are separate practice races. The player does not need an account or a server to build or load one.

## 8A. Track builder

1. Choose **Events > Track builder**. Tap the green environment button to switch between Sunny Meadow, Sun Dunes and Frost Peak.
2. Select one of eight numbered sections. The yellow section in the preview is the one being edited. Choose Straight, Left, Right, Jump or Bridge. The editor selects the next section after each change. Edit any section again to replace it.
3. **Race track** starts a one-way, 19-gate race against three opponents. The finish comes after the eighth section. Jumps launch each racer once per ramp above 24 km/h. Bridges have raised decks with steel trusses. The editor keeps the most recent design on this device.
4. **Copy code** puts the current course code on the clipboard. Send the text yourself. To use a friend's code, paste it in the white field and choose **Load code**. The preview changes only when the code is valid. Load a pasted code before tapping Race track.

Try these codes on another Phase 8 installation.

| Code | Course |
| --- | --- |
| `CR8-1BLJR-BLSR-L` | Meadow with two bridges, a jump and linked bends |
| `CR8-2LRLR-LRLR-M` | Alternating desert turns |
| `CR8-3BLRJ-JBSL-7` | Two snow jumps and two bridges |

Each section has 90 metres of forward travel. Turns move the racing line 38 metres sideways with a smooth entry and exit. A code stores the environment, eight pieces and a check character for common typing errors. Both devices build the geometry locally. The codes describe the route only. Wallets, progress and multiplayer room details remain separate.

## 8B. Vehicle damage

Hard impacts press in and darken the body near the contact point. A severe impact or repeated hits can break off up to two connected pieces of the existing model. Loose pieces inherit motion from the vehicle, spin, bounce or sink, then disappear. The system modifies only that racer's visible body. The wheels, driver, controls and collision shape stay intact. A respawn or restart restores the original body.

These effects apply to the crafted body meshes. Small impacts, active shields and ghosts do not trigger them. Some parts are small or stay attached when there is no suitable piece near the hit.

## 8C. Changing weather

| Course | What happens | Driving tip |
| --- | --- | --- |
| Croc Creek | From lap two, storm water periodically covers more of the ford. The current pushes a grounded vehicle and the deep lane slows it. | Take the high side on the right as the water rises. The airboat can cross the ford. |
| Frost Peak | A snow front starts behind the pack on the final lap, accelerates along the track and disperses after 13 seconds. | Outrun it or take the clear right side. Each racer can be caught once. |
| Sun Dunes | Gusts and lulls alternate with thicker and thinner blowing sand. | Countersteer during a gust and use the calmer interval to pass. |

The weather follows race time. Drivers can still choose the existing reduced-effects option. Hazard checks use vehicle positions and the strength of the current front.

## 8D. Landmarks

The new scenery includes farm and candy windmills, striped coastal lighthouses, timber chalets, desert lookouts, industrial towers and racing balloons. The game places up to three landmarks per course. It checks the main road and shortcut clearances and reuses the same mesh for repeated structures. The new scenery has no colliders.

The geometry is original. The surface layers use the project's existing Poly Haven CC0 materials, including planks, linen, plaster, roof tiles, stone and metal. The [art notes](REAL.md) describe the asset sources. No new texture downloads or paid licenses were added.

## Testing and scope

See the [Phase 8 results](PHASE8-RESULTS.md) for performance and separate completion tests on both devices. Phase 9 was skipped because no servers are available. The offline features work independently of the local Phase 10 release packaging.
