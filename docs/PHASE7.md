# Cartoon Racer · Phase 7

The 28 campaign slots, cups, purchases and star requirements stay in place. The new routes and two-player modes are practice events with independent standings.

## 7A · Download and rendering

The model importer groups selected position, normal and UV bytes when this helps compression. It compares unmodified fields, grouped bytes, byte differences and XOR differences. This changes the storage layout only. The editor checks each round trip. The loader also supports the two older model formats.

Low and Medium on mobile use smaller cells for the outer landscape and dense scenery so the renderer can skip groups outside the view. Static scenery meshes with at least 1,024 vertices use index buffer optimization. The graphics presets, resolution, camera distances, texture data and model precision stay the same.

## 7B · Arabic

Open the gear on the main screen and choose **العربية**. Choose **English** in the same place to switch back. The selection is saved locally. The Arabic catalog is in [Arabic.txt](../Assets/Resources/UI/Arabic.txt). The interface shapes joined letters, orders each line from right to left, and preserves clock digits, keyboard keys and network addresses. Driving directions and button positions stay fixed. Keyboard names, device identifiers, filenames and unrecognized phrases can appear in English. The font source and license are in [the art notes](REAL.md).

## 7C · Point to point

Choose **Events → Point to point**. Each race has three computer opponents. Cross all 19 gates in order. The checkered gate ends the race without a return lap. The road continues past the gate for braking and steering guidance. The minimap ends at the finish. Items and hazards are off.

| Race | Vehicle | Route |
| --- | --- | --- |
| Frost descent | Car | A 35 metre drop across the snowy hills |
| Mesa pass | Motorcycle | A rising road with two linked bends through red rock |
| Alpine pass | Car | A wooded climb and a long descent through the pass |

## 7D · Split screen

Open **Events → Split screen**, choose an unlocked car course, then select **Start duel**. Both drivers get a stock roadster. Accelerating is automatic. Each side has independent steering, braking and drift controls. Tap the pause button at the divider to pause both drivers.

| Action | Player 1 · left view | Player 2 · right view |
| --- | --- | --- |
| Steer | Left and right arrows | A and D |
| Brake or reverse | Down arrow | S |
| Drift | Up arrow | W |
| Touch | Buttons in the left half | Buttons in the right half |

Finish one lap. The other driver has 45 seconds to finish. Both players share the same course and can collide. There are no mystery boxes or obstacle spawns. Each camera uses its own viewport. Leaving the race restores the original camera and controls.

## 7E · Local Wi-Fi

Use the same Phase 7 build on both devices and connect them to the same trusted local network. Previous builds use a different packet format.

1. Open **Events → Local Wi-Fi** on the first device. Pick an unlocked track. On car courses, tap the vehicle to cycle through stock car choices.
2. Choose **Host**. Keep this screen open.
3. On the other device enter the host’s local IPv4 address, a slash and the four digits. Choose **Join**. If the displayed address belongs to another adapter, use the Wi-Fi address of the host.
4. Race one lap against the cyan ghost. Each device drives its own vehicle. Finish times decide the result. When a connection drops, the race can continue solo.

The course determines the vehicle type. The two drivers use the same free vehicle and neutral upgrades. The game rejects mismatched course or vehicle selections during a session. This mode uses UDP port 36716 and a room number for pairing. A room number is not authentication. Only use trusted networks. Ordinary single-player races still work offline.

See the [measurements and limits](PHASE7-RESULTS.md) for hardware, timing windows, repeat runs and simulation coverage.
