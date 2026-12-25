# New controls: concept pictures (2026-12-25)

Asked for: controls that look better and work better, for example a stick like on a console, fitted to each vehicle. Pictures only, nothing is built yet.

The race pictures behind the controls are real captures of the new look. The round buttons and sticks are drawn with plain shapes only (no blur), so the game can draw them exactly like this. The cockpit parts (wheel, pedals, grip, levers) and the game controller are paintings by agy's image generator: a target only, they must be modelled before they go into the game. Never use these pictures in the app, the store page or adverts.

## What is wrong today (read in `UI/TouchControls.cs`)
- Steering is all or nothing: the arrows give -1, 0 or 1. The driving code accepts every value in between.
- The thumb must be lifted to change from left to right; sliding across does not switch.
- Gas must be held all the time, so Drift, Brake and the item mean letting go of Gas.
- Boost, loops and rolls are hidden double taps.
- Flat white, green, red and blue squares that do not fit the real look.

## Pictures
- `a-stick.jpg`: **A, one stick that changes shape** (recommended as the standard). It appears where the left thumb lands.
  - Car: left and right only. Bike: also back for a wheelie, forward for nose down. Boat: also back to jump, forward to stay flat. Plane: full circle, climb and dive. Tank: full circle, push where you want to go; Fire is a second stick that aims, letting go shoots.
  - Right thumb: one big button and up to three around it. Gas is automatic, with a switch for a gas button.
- `b-two-thumbs.jpg`: **B, empty screen**. The controls open around the thumbs. Cleanest picture, but it has to be learned.
- `c-cockpit.jpg`: **C, real cockpit**. The most beautiful one and the most work; covers the most of the picture.
- `d-choose.jpg`: **D, a settings page** with all kinds of control, tilt and a real game controller included.

## What the game already has
- Smooth steering in all driving code, and smooth climbing in planes (gas and brake are the climb input there).
- A connected game controller is read (`PlayerCarController.cs`): left stick, triggers, three buttons. Loops and rolls are missing, and it was never tried on a phone.

## What would be new
- Leaning the bike back or forward on its own (today that only follows gas, brake and boost), trimming the boat, aiming the tank by hand (today the turret aims by itself at whoever is ahead).
- Automatic gas for cars, bikes and boats; tanks drive with the stick. On the bike it must let go in the air, because gas lifts the nose there. The race must stay fair: check the rivals' speed and the handling audits.
- Tilt steering.

## Order
1. A for all vehicles, with automatic gas and the settings page (Stick and Buttons).
2. Tilt and the full controller support.
3. B as another choice on the settings page.
4. C, one vehicle at a time.
