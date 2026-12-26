# Google Play pictures for 1.4

Real game captures with a caption on top. 1920x1080, English in `en`, Arabic in `ar`; `feature-graphic.png` is 1024x500 and used for both.

| Picture | Where in the game | English caption | Arabic caption |
|---|---|---|---|
| 01 | Tigris Riverside | Race through old Baghdad | تسابق في بغداد القديمة |
| 02 | Neon Downtown; Red Mesa, Sugar Sprint, Sky Factory, Steel Yard | Five modern machines (Hypercar, Superbike, Hydrofoil, Sport jet, Racing tank) | خمس مركبات حديثة (سيارة خارقة، دراجة رياضية، قارب محلّق، طائرة نفاثة، دبابة سباق) |
| 03 | Candy Canyon GP with the touch controls | One stick for every vehicle | عصا تحكم واحدة لكل المركبات |
| 04 | Frost Peak, Neon Downtown, Candy Canyon, Ember Ridge, Deep Delve, Sugar Sprint, Croc Creek, Palm Cove | 28 levels, no ads, offline | 28 مرحلة بلا إعلانات وبدون نت |
| 05 | Red Mesa | Bikes that really lean | دراجات تميل في المنعطفات |
| 06 | Sky Meadow | Fly through the rings | حلّق بين الحلقات |
| 07 | Thunder Bay | Ride the waves | انطلق فوق الأمواج |
| 08 | Garage | Upgrade your ride | طوّر مركبتك |
| Banner | Neon Downtown | Cartoon Racer | the same picture |

The race moments come from a Windows build with `-promo <folder> -promoPlan <file>`, always at the Ultra level:

* `Tools/promo/stills-1.4-classic.json`: 07 and seven of the eight levels in 04
* `Tools/promo/stills-1.4-modern.json` with `-machine hypercar,superbike,hydrofoil,jet,racetank`: 01, 02, Sugar Sprint in 04, 05, 06 and the banner

Races play out a little differently every time, so capture the whole range of times and pick. Picture 03 shows a race screen with the touch controls (`-touchui`) in a drawn phone frame. The garage is an `-autoshot` picture with example coins and upgrades.
