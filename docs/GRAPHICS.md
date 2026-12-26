# Graphics levels

Settings has five buttons: **Auto, Low, Medium, High, Ultra**. Auto is the default. It picks a level for the phone and
shows which one; a phone whose graphics chip the game does not know gets **High**. The player's own choice always wins.

| Level | World | How it is drawn | Picture on a phone |
|---|---|---|---|
| Low | the 1.3 cartoon look | light shaders, no shadows, no effects on the picture | 1.2 million pixels, at most x0.80 |
| Medium | real look | short shaders (`_CR_MID`), hard shadows up to 45 m, light last step | 1.25 million |
| High | real look | full shaders, soft shadows, on phones the light last step | 1.65 million |
| Ultra | real look with extras (`_CR_RICH`) | full shaders, ambient occlusion, URP's post-processing | 3 million, on most phones the full screen |

Medium and High are the same world, so a change between them takes effect at once. Low and Ultra build the world
differently: a change there waits for the next race.

## Measured (Redmi Note 8 Pro, Mali-G76 MC4, 2340 x 1080, 60 Hz, cool, 2026-12-26)

Mean frame time while driving, release build:

| Track | Low | Medium | High | Ultra |
|---|---|---|---|---|
| Sunny Meadow | 16.7 ms (60 fps) | 19.2 ms (52) | 51.7 ms (19) | 109 ms (9) |
| Robot Factory | | 21.5 ms (47) | 69.0 ms (15) | |
| Neon Downtown | 17.0 ms (59) | 22.9 ms (44) | 69.6 ms (14) | 141 ms (7) |
| Tigris Riverside | | 17.1 ms (59) | | |

These are fixed levels (Medium at x0.70). With Auto the phone settles at Medium x0.60 after about 10 seconds: Sunny Meadow
then runs at 53 to 60 fps, most of the time 60, and Neon Downtown, the heaviest track, at 43 to 55, on average 50.

Before this work the phone started at today's High, with 88 ms a picture (11 fps) and 18 fps in the menu. The menu now
runs at 60 fps. A phone that has been busy for an hour gets hot and needs more than twice as long for everything:
compare only cool with cool.

## Measured (iPhone 16 Pro, Apple A18 Pro, 2026-12-27)

Auto picks Ultra. Sunny Meadow, Candy Bay, Neon Moto GP and Neon Downtown all run at 60.0 pictures a second; 1 picture of
100 takes longer than 20 ms, none longer than 25 ms, and the phone stays cool (15 to 25 seconds of each track).

## How Auto decides

1. `DeviceTier.LevelForPhone` looks at memory, processor cores, driver and the graphics chip. The tables hold rough
   strengths, 1 = the phone above. Medium from 0.7, High from 4, Ultra from 8 with 6 GB of memory. High and Ultra start
   where the measured times above give 60 pictures a second. iPhones go by their A chip: Medium up to A12, High from A13,
   Ultra from A16. Only the A18 Pro is measured, the other values are estimates.
2. `FrameTimeWatch` corrects this in races, second by second. Nearly smooth: a clearly smaller picture (x0.70 to x0.60), and
   when that is smooth, slowly bigger again. Too slow at High: Medium at once, in the middle of the race. Too slow at Medium
   for 15 seconds even in a small picture: Low for the next race. Far too slow, it takes two steps of the picture at a time. A smaller picture that did not help is taken back, because
   then the processor is the slow part, or the phone holds games at 30.
3. A step down counts for the next starts only when it came in two starts, and never when the level ran well for two
   minutes before. Right after an installation Android itself makes phones slow, and a phone that only got hot
   starts with its normal level again. Picking Auto in the settings forgets all of it.

`Tools > Cartoon Racer > Run Graphics Check` plays model phones to all of this without a phone.

## Rules for the short shaders (`Shaders/*Mid.hlsl`)

- Phones calculate `half` with 16 bits: the largest number is 65504, small squares become 0. World places, time and photo
  coordinates stay `float`.
- Never `normalize` a vector that can be zero: the result is "not a number", and the glow spreads one such pixel over the whole
  picture. Some vehicle models have places where the directions of neighbouring corners cancel out. Use `CRMidNormal` for the
  first normal and `SafeNormalize` for half vectors and bent normals.
- Every part of a program costs time on a phone, also a branch that is never taken. That is why each kind of ground has its
  own program (`_GROUND_ROAD`, `_GROUND_PLAIN`, `_GROUND_SLABS`, `_GROUND_WILD`, `_GROUND_STREET`; `GroundPrograms` sets the word,
  `GroundVariants` keeps the unused ones out of the game).
- All lamps of a track are one small picture seen from above (`LampPicture`), noise comes from a picture (`NoisePicture`), and
  the nearest puddle is found at the corners of the triangles. Puddles must lie at least 26 m apart, in the street 45 m.
- The lamp picture holds the light of all lamps on the ground, by the same formula as `HeadLights.hlsl`: change one, change
  the other. High only counts the four lamps nearest to the camera, so far away Medium shows a little more lamp light.
- `FastFinish` replaces URP's post-processing at Medium, and on phones at High. It must give the same colours as URP.

## Fewer things to draw

`SceneryChunks` joins the light pieces of a finished world per material and square, and cuts long walls into the same squares.
Colliders stay as they are: all 28 levels have exactly the same ones with and without it, and the pictures are the same.
Scenery that moves, has a script or detail steps must not be added to it. `IdleParticles` leaves particle systems without
particles out. At Low and Medium the player's machine uses the lighter model of the rivals.
