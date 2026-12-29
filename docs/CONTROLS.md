# Controls: one stick that changes shape

Concept pictures: `docs/concepts/controls/a-stick.jpg` (the stick) and `d-choose.jpg` (the page in the settings).
This file is the exact plan. All sizes are canvas units (the canvas is 720 high, 1280 to 1600 wide; `UIFactory.CreateCanvas`).

## 1. What the player gets

| Vehicle | Left thumb | Right thumb |
|---|---|---|
| Car | Left and right only | Drift, Brake, Item, Boost |
| Bike | Left and right to lean. Pull back = wheelie, push forward = nose down | Slide, Brake, Item, Boost |
| Boat, Speedboat | Left and right to turn. Pull back = bow up and bigger jumps, push forward = stay flat | Drift, Brake, Item, Boost |
| Plane | Full circle: turn, climb, dive. A horizon inside the stick shows bank and climb | Stunt, Slow, Item, Boost |
| Tank | Full circle: push where you want to go, pull back to reverse | Fire (drag to aim, let go to shoot), Item |

* The gas is automatic for car, bike and boat. With "Automatic gas" off, a big Gas button takes the main place and Drift moves to the row around it.
* The stick appears where the left thumb lands. A small push gives a small turn.
* No hidden double taps on the screen any more. (The keyboard keeps its double taps.)
* Three ways to steer, chosen on the Controls page: **Stick** (standard), **Tilt** (turn the phone; plane and tank keep the stick), **Buttons** (arrow buttons as before, in the new look).
* A game controller works by itself: as soon as it is used, the buttons on the screen disappear; one touch brings them back.

## 2. Files

| File | What is in it | Job |
|---|---|---|
| `Core/ControlSettings.cs` (new) | The saved choices | A |
| `Core/ControlDevices.cs` (new) | Which device was used last, is a controller connected | A |
| `Core/Haptics.cs` (new) | Vibration of phone and controller | A |
| `Core/TiltSteer.cs` (new) | Steering by turning the phone | A |
| `Cars/ControlMap.cs` (new) | `DriverIntent` and all formulas from thumb to vehicle, pure functions | A |
| `Cars/PlayerCarController.cs`, `CarController.cs` (only `CarInput`), `CarController.Bike.cs`, `CarController.Water.cs`, `TankVisuals.cs` | Inputs into the driving | A |
| `Editor/ControlsCheck.cs` (new) | Test without a phone | A |
| `UI/ControlArt.cs`, `UI/Glass.cs`, `UI/HorizonDisc.cs`, `UI/ControlStick.cs`, `UI/ControlButton.cs`, `UI/ControlPanel.cs` (new), `UI/TouchControls.cs` (rewritten) | The stick and buttons on the screen | B |
| `UI/UIManager.Hud.cs`, `UI/UIManager.cs`, `UI/HudMinimap.cs`, `Game/GameDirector.cs`, `Game/PromoShot.cs` | The race screen in the same look, pause card, hints | C |
| `UI/ControlsPage.cs` (new), `UI/MenuScreens.cs` | The Controls page | D |

Every job touches only its own files. The four jobs meet only through the interfaces in section 3.

## 3. Interfaces (names and types are fixed)

```csharp
namespace CartoonRacer
{
    public enum ControlScheme { Stick = 0, Tilt = 1, Buttons = 2 }

    public static class ControlSettings                       // PlayerPrefs, loaded once, saved at once
    {
        public static event System.Action Changed;            // after every change
        public static ControlScheme Scheme { get; set; }      // cr_ctl_scheme    standard Stick
        public static bool AutoGas { get; set; }              // cr_ctl_autogas   standard true
        public static bool LeftHanded { get; set; }           // cr_ctl_left      standard false
        public static bool Vibration { get; set; }            // cr_ctl_vibrate   standard true
        public static bool PullToClimb { get; set; }          // cr_ctl_pullclimb standard false (push up = climb)
        public static float ButtonSize { get; set; }          // cr_ctl_size      0..1, standard 0.5
        public static float Steering { get; set; }            // cr_ctl_steer     0..1 soft to sharp, standard 0.5
        public static float ButtonScale { get; }              // 0 -> 0.80, 0.5 -> 1.00, 1 -> 1.25 (two straight parts)
        public static Vector2 GetOffset(string id);           // own layout, canvas units, (0,0) if never moved
        public static void SetOffset(string id, Vector2 offset);
        public static bool HasOwnLayout { get; }
        public static void ResetLayout();
        public static void ResetAll();                        // everything back to standard, layout too
    }

    public enum ControlDevice { Touch, Keyboard, Controller }
    public static class ControlDevices
    {
        public static ControlDevice Last { get; }             // the device that was used last
        public static bool ControllerConnected { get; }
        public static void Poll();                            // reads the devices once per frame, extra calls cost nothing
    }

    public struct DriverIntent                                // what the player wants, from any device
    {
        public float Steer;          // -1 left .. 1 right
        public float Throttle;       // -1 brake/reverse .. 1 gas; planes: climb
        public float Lean;           // -1 push forward .. 1 pull back (bike, boats)
        public bool UseLean;         // true = Lean decides pitch, not gas and brake
        public bool Handbrake;       // drift, slide; planes: slow
        public bool Fire;            // tanks
        public bool HasAim;          // tanks: the player aims
        public float AimAngle;       // degrees from straight ahead on the screen, right = plus
        public bool UsePower, Boost, Loop, RollLeft, RollRight;   // one press = true for one frame
    }

    public static class ControlMap { /* section 4 */ }

    public static class Haptics
    {
        public static void Tick();                            // very short, light
        public static void Thump(float strength01);           // one push
        public static void Hum(bool on, float strength01);    // light hum while on; call every frame, only changes cost anything
        public static void Stop();
    }

    public static class TiltSteer
    {
        public static bool Available { get; }                 // the phone has the sensor
        public static void SetActive(bool on);                // switches the sensor on and off
        public static float Read();                           // -1..1, already with dead zone, curve and smoothing
    }

    public class TouchControls : MonoBehaviour                // on UIManager's object, one per game
    {
        public static TouchControls Instance;
        public static bool ForceShow;                         // -touchui
        public static bool ShouldShow { get; }                // touch device (as before) and ControlDevices.Last != Controller
        public bool Visible { get; }
        public VehicleType Vehicle { get; }
        public void BuildUI(RectTransform hudPanel);          // builds a child named exactly "TouchControls"
        public void SetVehicle(VehicleType vehicle);
        public void SetVisible(bool visible);
        public void Read(CarController car, ref DriverIntent intent);   // adds what the thumbs want; clears one-press buttons
        public void QueuePowerPress();                        // the HUD's item slot was tapped
        public void SetBoostMeter(float fill01, bool ready, bool boosting);
        public void SetReload(float fraction01, bool ready);  // tanks
        public void PlaceItemSlot(RectTransform slot, RectTransform nextSlot);  // anchors, position and scale of the HUD's item slot
        public void ReleaseAll();                             // pause, focus lost, hidden
    }

    public static class ControlsPage
    {
        public static bool IsOpen { get; }
        public static void Show(RectTransform root, System.Action onClosed);   // fills root, on top of everything
        public static void CloseTop();                        // back key: closes the layout editor first, then the page
    }
}
```

`UIManager` gets `public void SetVehicle(VehicleType vehicle)` (instead of `SetTankMode` / `SetFlightMode`) and `public void OpenControls()`.

`CarInput` gets four new fields: `float Lean; bool UseLean; bool HasAim; float AimYaw;` (`AimYaw` = world direction in degrees). `Clear()` clears them. Computer drivers never set them, so their driving must stay exactly the same.

Test switch: `-ctl "word,word"` with `stick tilt buttons auto manual left right buzz nobuzz push pull size=0.8 steer=0.3`. With `-ctl` or in an automated run nothing is written to PlayerPrefs (same rule as `GhostLap.IsAutomatedRun()`), changes only live in memory.

## 4. From thumb to vehicle (`ControlMap`)

The stick gives `x` and `y` from -1 to 1, right and up are plus.

* **Steer(x)**: dead zone 0.05 (rescaled so it starts at 0), then `v = Lerp(x, x*x, Lerp(0.75, 0, Steering))`, times `Lerp(0.92, 1.12, Steering)`, held to 1, sign kept. At the standard 0.5 this is close to today's curve, so `PlayerCarController.ShapeCarSteer` no longer bends analog values a second time (`CarStickNonLinearity` goes; its rates stay).
* **Lean(y)**: pull back is plus: `t = InverseLerp(0.34, 0.92, |y|)`, result `-sign(y) * t`. The wide dead zone keeps a slipping thumb from doing anything.
* **Climb(y)**: dead zone 0.10 (rescaled), curve `Lerp(y, y*|y|, 0.35)`; minus when `PullToClimb`.
* **Pedals(autoGas, gas, brake)**: brake held = -1; otherwise gas held or automatic gas = 1; otherwise 0.
* **Tank(stick, forwardSpeed, ref reversing, out throttle, out steer)**: `m` = length after a dead zone of 0.14 (rescaled, at most 1), `a` = angle from up, right = plus, -180..180. Pull back starts at |a| > 118 and ends at |a| < 106 (`reversing`).
  * Forward: throttle = `m * max(0.40, cos a)`, steer = `clamp(a / 50, -1, 1) * min(1, 1.3 m)`.
  * Backward: `b = 180 - |a|`, throttle = `-m`, steer = `sign(a) * clamp01(b / 45) * m`; until the tank rolls back faster than 0.6 m/s the steer counts only 35 percent (the driving code turns the steering around when it rolls back, so the tail goes where the thumb points).
* **Merge of devices**: steer, lean = the strongest; pedals: if any device brakes (< -0.05) the lowest wins, otherwise the highest; buttons = or.

### Bike (`CarController.Bike.cs`), only when `IsPlayer && Input.UseLean`
* Pulled back on the ground: the rider holds the front wheel at a height that follows the thumb: wanted angle = `Lean * Lerp(34, 18, assist) deg` (15 percent less at top speed, growing from 1.5 to 7.5 m/s), held by a spring (36) and a damper (11). With the standard help (0.7) that is 19 degrees at every speed, up in 0.6 s, down in 0.8 s.
* While the front wheel is up, the rear tyre alone carries the bike (`ApplyWheelieRide`): the four ray springs are taken back, because their damper reads forward speed as sinking when the nose points up and would throw the whole bike into the air. The rear axle stays 0.59 to 0.60 m over the road.
* Pushed forward on the ground: the front gets heavier (300 deg/s2 at full push). With the front wheel up, steering answers less: turning target times `Lerp(1, 0.62, InverseLerp(6, 22, wheelie angle))`.
* In the air: `Lean` takes the place of gas and brake for the pitch (`desiredRate`, `wantsBackflip` = Lean > 0.35 and Slide). The small forward push in the air keeps using the gas.

### Boats (`CarController.Water.cs`), only when `_waterIsHumanPlayer && Input.UseLean`
* Pulled back (more than 0.3) at more than 45 percent of top speed: a small hop off the top of every wave. The top is found from the filtered rise of the water under bow and stern (peak over 0.18 m/s, then under 40 percent of it). Upward speed `Lean * 5.0` (Boat) or `Lean * 4.6` (Speedboat), 65 to 100 percent by the size of the wave, at most one hop every 0.9 s. Measured: 0.2 m high on average, 0.6 m at most, about half a second long; a lap is 1 to 3 percent slower.
* Wave ramp force times `1 + 0.45 * Lean` when pulling, `1 + 0.75 * Lean` when pushing (at -1 only a quarter is left). Highest launch speed when pulling times `1 + 0.45 * Lean` (Boat) or `1 + 0.15 * Lean` (Speedboat, never more: jumps must not clear the walls), `1 + 0.45 * Lean` when pushing.
* On the water a gentle pitch force `-Lean * 2.6 rad/s2` (bow up when pulling) at speeds over 5 m/s, inside the existing clamp.
* In the air: the wanted pitch moves by `Lean * 7 deg`, still held between the existing floor and ceiling. Flip: Drift and |Lean| > 0.35, direction from Lean.

### Stunt points (`StuntTracker.cs`), only when `Input.UseLean`
* Holding a wheelie or jumping every wave must not fill the boost bar by itself: the first wheelie counts as always (300 points, 0.20 boost), while it goes on every further 2.5 s give 200 points and 0.10. Wave jumps give 0.14 and count at most every 2 s.

### Tank gun (`TankGun` in `TankVisuals.cs`)
* `public CarController Target { get; }`: the vehicle it points at now (for the frame on the screen).
* With `Input.HasAim`: the turret turns to `AimYaw`, all the way round if needed. If a vehicle is within 90 m and within 9 degrees of that direction, it points exactly at it. The turret turns 300 degrees a second while the player aims. A shot asked for while the turret is still more than 4 degrees off waits up to 0.8 s for it (half a turn while the hull turns the other way). A shot asked for less than 0.35 s before the gun is loaded is kept and fired as soon as it is loaded.
* Without aim: exactly as today.

### Player controller
* Smoothing: steer as today (`ShapeCarSteer`), throttle 10 per second, lean 8 per second.
* `AimYaw` = direction of the main camera on the ground + `AimAngle`.
* Controller: left stick x = steer; right trigger = gas, left trigger = brake (car, bike, boats); left stick y = `Lean` for bike and boats (`UseLean` true while the controller is the last used device); plane: left stick y = climb, left trigger = slow, shoulder buttons = roll left and right; tank: left stick = `ControlMap.Tank`, right stick = aim, right trigger or bottom button = fire, left trigger = brake. Bottom button = drift, slide, stunt (plane: with the stick more than 0.4 to a side = roll, otherwise loop) or fire. Left button = item, right button = boost. Start = pause (`UIManager.TogglePause`).
* Keyboard: as today, all of it.
* Vibration, only for the player and only while driving: hum while drifting (0.35), thump on firing a boost (0.6), on firing the gun (0.7), on landing after more than 0.35 s in the air (air time / 1.2). `Haptics.Stop()` when paused, disabled or finished.
* The player is away (a call, the notification shade, another app): on phones the race pauses by itself and waits behind the pause card (`GameDirector.PauseWhileAway`), because the gas is automatic. Not during the finish replay.
* Edges of the screen (`EdgeSwipes`): Android reads a swipe that starts at the left or right edge as "Back". While the driving controls take touches, the lower three quarters of both edges belong to the game; in menus, on the pause card and in the top quarter the gesture works as usual. Android 10 and newer.

### Tilt
Sensor `Accelerometer`. Angle = `atan2(a.x, max(0.45, -a.y))`, right side down = steer right. Full steer at `Lerp(42, 18, Steering)` degrees, dead zone 2.5 degrees, smoothing 12 per second. On devices without the sensor `Available` is false and the stick is used.

## 5. The controls on the screen

### Art
One sheet: `Resources/UI/Controls/atlas.png` and `atlas.txt` (`name x y w h border`, picture points from the top left, 1.75 points = 1 canvas unit; the pieces include their soft shadow, so the piece is bigger than the shape). `ControlArt.Get(name)` cuts sprites from it (full rectangle mesh, border for nine-slice pieces, `pixelsPerUnit` 175). `ControlArt.Size(name)` = size in canvas units including the soft edge. Everything on one texture so the whole layer draws in a few calls. The import settings are in `atlas.png.meta` (no `AssetPostprocessor`: a new one would make Unity import every texture again): no power-of-two change, clamp, bilinear, mip maps on, alpha is transparency, Android ASTC 4x4, others high quality, not readable, max size 2048.

Pieces: `gate_pill` (shape 330x126), `gate_cross` (330x240), `gate_round` (radius 124; for the Fire pad scaled to radius 116), `cap` (radius 52), `edge_pill` (ring radius 62), `edge_round` (ring radius 123), `beam` (100x7, bright end right), `horizon` (268x268), `btn_big` (radius 78), `btn_small` (radius 49), `btn_tiny` (radius 31), `tint` and `fill` (radius 78, scale them for smaller buttons), `glow` (radius 83), `smile_big`, `smile_small` (arc for radius 78 and 49), `meter_track`, `meter_fill` (ring radius 55), `fire_ring` (ring radius 78), `speed_track`, `speed_rail`, `speed_fill` (ring radius 74), nine-slice: `plate`, `plate_pill`, `card`, `card_on`, `slab` (white, round ends, 48 high), `bar` (white, thin line with round ends), single: `knob`, `disc` (radius 16), `halo`, `corner` (top left bracket), `shade` (dark at the top, clear at the bottom), icons `i_*` (white; big ones 70: drift slide carve loop gas fire; small ones 46: brake slow flame box pause wheelie noseDown bowUp bowFlat up down left right back check pad move again flag heart gear; `i_hull` 92, `i_star`, `i_star_off` 28, `i_coin` 30 in its own colours), `art_stick`, `art_tilt`, `art_buttons` (280x124).

Colours: amber `FFB734`, red `FF5A4F`, blue `4CB8FF`, green `6BE08F`, violet `B79BFF`, pink `FF8CC6`, dark text on lit buttons `0B1017`.

### Places (right-handed; left-handed mirrors x)
Buttons are measured from the bottom right corner of the safe area, the stick from the bottom left.

| Piece | Place | Radius |
|---|---|---|
| Main (Drift, Slide, Stunt) | (-130, 130) | 78 |
| Brake or Slow | (-294, 139) | 49 |
| Item (the HUD's `PowerSlot`) | (-244, 248), next item (-50, +44) from it, radius 27 | 49 |
| Boost, ring radius 55 around it | (-130, 298) | 47 |
| With own Gas: Gas | (-130, 130) | 78 |
| Brake / Drift / Item / Boost | (-295, 147) / (-253, 241) / (-165, 292) / (-62, 282) | 48 / 48 / 48 / 44 |
| The vehicle's own button (Horn, Scoops, Spin), ring radius 47 around it | (-360, 243); taken: (-404, 128), (-330, 345), (-470, 243), (-404, 46) | 40 |
| Tank: Fire pad, button radius 70 inside | (-130, 130) | 116 |
| Tank: Item | (-303, 214) | 49 |
| Stick at rest: car / bike and boats / plane and tank | (216, 154) / (216, 164) / (186, 168) | |
| Buttons scheme: Left, Right (car, bike, boats) | (112, 126), (262, 126) | 66 |
| Buttons scheme: Left, Right, Up, Down (plane, tank) | (92, 168), (288, 168), (190, 256), (190, 80) | 54 |

* Scale = `ControlSettings.ButtonScale` times a factor for the real size of the glass: `clamp(0.095 / mmPerUnit, 0.66, 1.12)`, with `mmPerUnit = 25.4 / Screen.dpi * canvas scale factor`; if the dpi is not between 90 and 700 the factor is 1. The whole side scales from its corner.
* Own layout: `ControlSettings.GetOffset(id)` is added, ids `Main Brake Item Boost Gas Drift Stick` (mirrored in x when left-handed). Every piece stays fully on the screen.
* The layer has its own `Canvas` and `GraphicRaycaster`, so a moving thumb does not rebuild the rest.

### The stick
* The touch zone is the left 45 percent of the screen (up to 200 units past the safe area) and the lower 74 percent. It reacts at once (`useDragThreshold = false`), one finger owns it, other fingers are free for the buttons.
* Finger down: the stick moves so that its middle is under the thumb (held on the screen), full strength in 0.06 s. Finger away more than 1.25 of the way: the stick follows. Finger up: the cap is back in the middle in 0.08 s, after 0.25 s the stick slides back to its resting place and fades to 62 percent.
* Way of the cap to full: 102 units in x for car, bike, boats; 52 in y; circles 70 in every direction. The cap never leaves its shape. On the cross the shown y shrinks when x is large (`y * (1 - 0.45 |x|)`), the value does not.
* Amber: `beam` from the middle to the cap; the rim lights up on the side of the push (pill: ring at that end, half angle `20 + 66 |x|`; circles: around the direction, half angle `14 + 22 m`), built from two filled halves of `edge_pill` / `edge_round`. The arrow on that side turns amber.
* Cross: icons `noseDown` / `wheelie` (bike) or `bowFlat` / `bowUp` (boats) at y +87 / -87, 38 units, 0.92; the active one turns amber.
* Plane: `HorizonDisc`, radius 102, soft edge, tinted to 40 percent: turned by the bank of the plane, moved up to 26 units by the climb. Arrows at the rim.
* Tank: `i_hull` in the middle at 30 percent.
* `Haptics.Tick()` once when the push reaches 98 percent.

### The buttons
* Glass base, coloured edge (`tint`, `smile`), icon, name under it in Baloo (25 on the big one, 19 on small ones; names: Drift, Slide, Stunt, Fire, Brake, Slow, Boost, Gas, Item).
* Touch area = radius + 16. Pressed: `fill` in the button's colour, icon and name dark, soft `glow`, scale 0.94; back in 0.12 s.
* Sliding: a finger that slides from one button onto another lets go of the first and presses the second (not from the Fire pad). Where two touch areas overlap, the nearer button gets the finger.
* The Item button belongs to the same panel, so it moves, grows and mirrors with the others.
* Large buttons never grow past what the screen height allows. While the race is paused the panel takes no touches.
* Boost: ring = meter. Ready: the button lights up amber and breathes a little (1.00 to 1.04, slowly). Boosting: the ring runs down.
* The vehicle's own button: only for the tuk-tuk (Horn), the ice-cream van (Scoops) and the river coracle (Spin), pink, icons `i_horn`, `i_scoops`, `i_spin`. After use it is dimmed until its ring is full again. A finger that slides over from another button does not press it. It cannot be moved by the player; when one of the player's own places is in its way, it takes the next free place of the list. With keyboard or controller a plate at the right edge shows the key instead.
* Fire pad: tap = shot at the target ahead (fires on release). Holding still longer than 0.35 s = keeps firing like today. Dragging more than 14 units = aiming: the button follows the finger up to 34 units, the rim lights up in that direction, `HasAim` with the angle; letting go fires and keeps the aim 0.7 s longer. While loading, `fire_ring` fills up and the button is dimmer.

## 6. The race screen

Glass plates with white text and a soft text shadow (`Glass.Label`), same art sheet. Position from the safe area's corners.

* Top left plate 292x66 at (26, 22): place (56, middle at x 40), small `rd` and `/5` next to it, thin line, `Lap` and `1/2`, three stars, under them a thin line with the progress of the whole race in amber.
* Top right: pause button radius 31, middle at (-58, -55); plate 268x54, right edge at -102, top at 28: coin and number, thin line, time. After a lap a small line `Last 0:32.10` under the time (plate grows to 78). Ghost difference as a small pill under it. The restart button is gone from the race (it is on the pause card).
* Map: no plate. White line with a dark edge, player's dot bigger with a white rim. Twice the picture points of today.
* Speed: middle bottom, arc radius 74 from 22 degrees over the left horizon to 22 degrees over the right one, middle 16 units over the bottom edge, number 47 inside. Amber while boosting. When the screen buttons are not shown, a second thin arc inside shows the boost meter.
* Item slot: glass, violet edge; empty = `i_box` dimmed; with an item = its picture and a tint in its colour. The name shows for 2 s in a small pill beside it. Next item = small disc. Rounds badge stays.
* With keyboard or controller, the item slot at (-108, 110) and the boost or tank fire indicator at (-224, 110) share a baseline. The key labels (`Shift`, `E`, `Space`) or controller dots sit below the buttons with 29 layout units of bottom clearance at rest.
* Tank: four amber corners frame `TankGun.Target`.
* Stunt messages, hints, duel card, banners, countdown, wrong way: same glass, amber accents. The pause card too, with a new button `Controls` that opens the page.
* Battle: the same plates show health, fighters left and the clock.

## 7. The Controls page

As in `d-choose.jpg`, but only what works: three cards (Stick, Tilt, Buttons), then two columns. Left: Automatic gas, Left-handed, Vibration, Pull back to climb. Right: Button size, Steering, Your own layout (Move), Standard settings (Reset). "Controller ready" in the corner while one is connected. Tilt is dimmed with the note "This device has no tilt sensor" where it does not exist.

Opened from Settings (new row "Controls") and from the pause card.

The pause card and the settings card are hidden while the page is open, and the page while the layout is changed, so nothing shines through.

"Your own layout" shows the real controls over a dark picture. Drag a button or the stick, `Reset`, `Done`. The little vehicle row at the top switches between car, bike, boat, plane and tank so every set can be checked; the places are shared by all.

## 8. Tests

* `ControlsCheck.Run`: formulas, settings, bike wheelie (angle, rear tyre on the road, never "in the air") and nose down, boat jumps on Candy Bay and Thunder Bay with the computer steering, tank aim, tilt; no phone needed.
* The computer drivers never set `UseLean` or `HasAim`, so none of the new lines runs for them. Their race lines may still move by a little: a bigger `CarInput` or one more line in a shared method makes the compiler round the last digit of some numbers another way, and over three minutes of racing that becomes another race. Proof (2026-12-25): version 1.3 plus four unused fields in `CarInput`, nothing else, changes 16 of 308 race lines in five levels. So compare averages and the checks inside `AIRaceAudit`; after such a change is proved harmless, take the new lines as the base for the next one.
* A robot thumb drives all 28 levels through the real screen controls (test build).
* Found on the way: a rescue (back to the road after getting stuck) mostly had no effect. The body is drawn with smoothing, and moving only the `transform` was undone in the next frame. `CarController.PlaceAt` now moves the body itself; every jump to another place goes through it. Test: the robot asks for 56 rescues per vehicle and counts how many are lost (before: 36 to 56, now 0).
* Pictures at phone, small phone, tablet and foldable sizes, left-handed, smallest and largest buttons.
