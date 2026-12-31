# Cartoon Racer · Phase 6 guide

## Garage

Pick a machine and a paint swatch. Paint choices are saved by machine. The former paint preference stays available as the fallback for an unstyled machine. Existing paint purchases and upgrades still apply.

For cars, open **Garage → Style** from the ratings panel. Tap a row to cycle through its options. Drag the preview to inspect the front and rear. Changes save as you tap. The shop works on the nine car-family machines. Other vehicle families keep paint and mechanical upgrades. Body stripes use the crafted paint shader.

| Part | Options |
| --- | --- |
| Rims | Factory, gold, gunmetal |
| Decals | Clean, twin stripes, slashes, gold stripes |
| Exhaust | Factory, chrome, hot tips |
| Rear wing | Factory, sport, GT |
| Underglow | Off, lagoon, berry |

Collect 12 campaign stars or a weekly medal to unlock gold stripes. Cosmetic parts never alter grip, collision geometry or engine power.

## Race feedback

Panel strikes load the body springs. Hard front impacts make the light beam flicker and then dim through the rest of the race. Scuffs, scrape sparks, the hot exhaust after a boost, split wake spray, wingtip trails and surface spray respond to the vehicle. At speed, a cone with a crushable core can break on contact. Damage is temporary. There is no repair bill.

## Career

Open **Career** to see first-place finishes, boss trophies, cups, weekly medals and five rival stories. Use the arrows to change rivals. Win a duel in a campaign race to see the next part of that rival’s story.

Each Monday at 00:00 UTC the offline challenge rotates. Its target cycles between winning, placing in the top two and finishing with three coins. Tap the challenge to race. A qualifying regular race on the same course also counts. The game limits medals to one per week. The device clock supplies the week. Career reads existing 1.5 trophies directly, so opening the screen never reissues rewards.

## Events

These practice races have independent results. They offer no campaign coins, progression, stars or best-lap recordings.

| Event | Objective |
| --- | --- |
| Night pursuit | Beat both patrol cars in Neon Downtown. After the first four seconds, patrols within eight metres build heat. Ten continuous seconds of pressure fills the meter. Pull away to cool down. |
| High water and Lava rush | Finish one lap of Palm Cove or Ember Ridge before the flood clock expires. The clock sets the cutoff. |
| 300 m sprint | Two cars, one straight and a striped finish gate. Beat the rival without items or obstacles. |
| Custom & reverse | Pick an open course, one to five laps, zero to four rivals, direction, boxes and hazards. |
| World tour | Pick a route and direction. Cut through the green arrows on the inside of the marked turn for a short boost once per lap. |
| Local Wi-Fi | Two drivers race a single lap of Sunny Meadow with stock roadsters, no contact and no weapons. |

The tour has eight new layouts with existing scenery assets and new trackside landmarks. Rainforest Ruins, Midnight Highway, Arctic Expedition, Space Station, Dinosaur Valley and Mountain Pass use cars. Pirate Island uses speedboats. Storm Airport uses planes. Both directions keep the original campaign and cup numbering intact.

## Mystery boxes

Random boxes keep the existing items and add a one-in-five chance of a new gadget. For targeted gadgets, get a valid rival in range before using the item. A red ring warns the victim for about 0.8 seconds. Leave range, shield, phase or perform a qualifying evasive manoeuvre to counter the hit. A short protection period prevents repeat hits.

| Gadget | What it does |
| --- | --- |
| EMP | Cuts active boost and reduces drive. |
| Grapple | Slows the car ahead and gives the attacker a short boost. |
| Magnetic pulse | Pushes a nearby rival away and briefly unsettles steering. |
| Smoke | Obscures a following driver's view and reduces steering precision. |
| Gravity well | Adds a downward impulse, compresses the body and slows the target. |
| Oil ignition | Leaves a burning strip for five seconds. It arms after 0.45 seconds and only hits on contact. Water and flight use water cannon instead. |
| Water cannon | Shoves the vehicle off balance and splashes the view. |
| Power theft | Transfers one item from a rival to an available slot. |

## Photo mode

Pause and choose **Photo mode**. Rotate the camera, adjust height or distance and choose **Save**. The shutter hides the controls. PNG files are written to the game's local app files, under Unity's persistent data path. Windows uses the CartoonRacer folder under LocalLow. Photos stay local.

## Local Wi-Fi trial

1. Connect both devices to the same trusted network. Use the same build on each.
2. In **Events → Local Wi-Fi** choose **Host** on one device.
3. Enter the host's private IPv4 address, a slash and the four digits on the second device. For example, enter `192.168.1.20 / 1234`. Choose **Join**. If the host has multiple network adapters, use its Wi-Fi address.
4. Race the cyan ghost. Each device simulates its own car. The finish compares elapsed times, with up to 45 seconds for the other driver to finish. Leaving, suspending the app or losing connectivity can end the duel as a solo run.

The trial exchanges positions, orientations, race state and elapsed times over UDP port 36716. No automatic discovery or cloud service is used. The room number is a pairing aid. Use a trusted LAN. Networks with client isolation may block the connection. A disconnected match permits solo completion. Regular races work without Wi-Fi.
