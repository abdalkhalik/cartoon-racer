# Cartoon Racer - Play Console App Content answers

Answers for each Play Console declaration. Every one is checked against what the
shipped bundle actually does. Read them before you submit - these are YOUR
declarations, and a wrong one gets an app suspended.

## Content rating (IARC questionnaire)

Sent on 2026-12-26 together with version 1.4. It replaces the form of August 2026, which described the
old low-poly look ("childlike style", violence only against non-humans). Version 1.4 looks realistic and
people sit in the vehicles, so those answers were no longer true.

Category: **Game**.

| Question | Answer | Why |
|---|---|---|
| Violence | Yes, "violence or implied violence against humans" | Rockets, mines, shockwave and the tank's gun hit vehicles with a driver in them. Google counts a vehicle with a human crew as a human. |
| Setting | Realistic | Photo textures, real light, human drivers. |
| Childlike or pixelated style | No | Not since 1.4. |
| Reactions to violence | Unrealistic | A vehicle that is hit spins, jumps or bursts and is back on the track seconds later. The driver shows no pain. |
| How it is shown | "Implied but not seen" and "often from a distant perspective" | Nobody is seen getting hurt; the camera follows behind the vehicle. |
| Blood or gore | None | |
| War setting, attacks on innocent characters | No | Only the four rivals can be hit, and they have the same power-ups. |
| Fierce sounds, intimidating characters, dark overtones | No | Measured: the rocket's pop lasts 0.65 s and is no louder than the boost or the start signal. "Yes" gives the same ages but adds labels such as "Horror". |
| Fear, sexuality, gambling, language, drugs and alcohol, crude humour | No | None of it is in the game. |
| Digital purchases, cash rewards, NFTs | No | Coins are only won in races. There is no shop for real money. |
| Users interact, location shared, Nazi symbols, terrorism, crimes, Korean national identity | No | Single player, no accounts, no chat. |

Ratings that came out:

| Where | Rating |
|---|---|
| North America (ESRB) | Everyone 10+ (Mild Violence) |
| Europe (PEGI) | 7 |
| Germany (USK) | 12 |
| Australia | PG (Mild Violence) |
| Brazil | 10+ (Violence) |
| South Korea (GRAC) | 12+ |
| Taiwan | Parental Guidance 12 |
| Saudi Arabia | 12 |
| Indonesia | 13+ |
| Russia | 7+ |
| Other countries (IARC) | 7+ |

Send a new form **before** any release that changes one of these answers: multiplayer or chat, ads or
purchases, a new kind of weapon, visible injuries. An outdated rating counts as a false declaration.

## Data safety

**Q: Does your app collect or share any of the required user data types?**
- Answer: **No**
- Why: Google defines 'collect' as sending data off the phone, and the game sends nothing about the player. The only thing it asks the internet for is https://car-racer.zaabelworld.com/config.json, read at the start and now and then when the player comes back to the game (`RemoteFlags.cs`, since version 1.2: a switch that opens every level). The request carries no user data, no identifier and no progress, and that site keeps no access log, so no IP addresses are stored.
- Checked in the finished 1.4 file on 2026-12-26: this is the only web address the game calls (the others are links to manuals inside error texts), the engine library contains no statistics or analytics address, and there is no advertising or analytics SDK. INTERNET is in the manifest, ACCESS_NETWORK_STATE is taken out.

**Q: Does the PlayerPrefs progress data count as collected data?**
- Answer: **No — do not declare it**
- Why: Progress and settings (levels, stars, cups, daily race, duels with the computer rivals, points, vehicles, paint, parts, driver, driving mode, controls, ghost lap, effects, sound, picture level, the last value of the settings file) are in PlayerPrefs, the best laps in small files under `persistentDataPath/ghosts` (`GhostLap.cs`). Both are the app's private storage, and the game never sends them anywhere; Play's definition leaves out data that stays on the device.

**Q: Does Android Auto Backup of PlayerPrefs to the user's Google Drive count as collection?**
- Answer: **No, and the backup is switched off**
- Why: `Assets/Plugins/Android/AndroidManifest.xml` sets `android:allowBackup="false"`, so saved progress is not backed up to Google Drive. (From Android 12 on, moving to a new phone may still copy it from the old phone to the new one. That is between the player's own phones, not collection.)

**Q: Does your app access the Advertising ID?**
- Answer: **No**
- Why: Verified in the packaged release manifest — there is no com.google.android.gms.permission.AD_ID entry, no Play Services reference and no ad or analytics SDK; this also satisfies the Families requirement that child-targeted apps must not declare that permission.

**Q: Does your app collect device or other identifiers?**
- Answer: **No**
- Why: Nothing reads or stores an Android ID, IMEI, MAC, install ID or any other identifier.

**Q: Does your app collect app activity, crash logs or diagnostics?**
- Answer: **No**
- Why: There is no crash-reporting or telemetry SDK. Unity's messages go to the phone's own system log (logcat) and are never sent.

**Q: Do you use third-party SDKs or libraries that collect data?**
- Answer: **No**
- Why: The Unity analytics module is not part of the project, and the web request module is there only for the settings file. `com.coplaydev.unity-mcp` in `Packages/manifest.json` is a tool for the Unity editor; no code of it is in the finished 1.4 file (only its name in a list of assemblies).

**Q: Which permissions does the app ask for, and do they contradict 'no data collected'?**
- Answer: **INTERNET and (new in 1.4) VIBRATE; neither contradicts it**
- Why: INTERNET is used only to read the settings file described above, and nothing about the player is sent. VIBRATE is for the short vibration on hits and landings and can be switched off in the settings. Data safety asks about data that is sent, not about permissions.

**Q: Is all of the user data collected by your app encrypted in transit?**
- Answer: **Not applicable — the section is skipped**
- Why: The form only asks about security practices once you declare collection; if a variant of the form still presents it, the honest position is that nothing is ever transmitted, so there is no data in transit.

**Q: Do you provide a way for users to request that their data be deleted?**
- Answer: **Not applicable — the section is skipped**
- Why: There is no account and no server-side data to delete; Play's account-deletion requirement applies only to apps that let users create an account, and users can wipe local progress with Android's Clear data or by uninstalling.

**Q: Is any collected data processed ephemerally, required, or optional?**
- Answer: **Not applicable**
- Why: These follow-ups only appear per data type, and no data types are declared.

**Q: Privacy policy URL (required in App content even though you collect nothing)**
- Answer: **Required — you must supply a public URL**
- Why: Play requires a privacy policy link for every app; a short page stating that the game collects, uses and shares no personal data, stores progress only on the device, and has no ads, analytics or purchases — plus a contact email — is sufficient, hosted at a publicly reachable static URL (not a sign-in-gated document).

**Q: What will the Play store listing show?**
- Answer: **The 'Data safety' card will read 'No data collected' and 'No data shared with third parties'**
- Why: This is the strongest possible position on the listing and is fully accurate here — the only obligation is to re-open the form before shipping any release that adds a network call, SDK, leaderboard or crash reporter.

## Target audience

Selected since 2026-12-26 (version 1.4): **9-12, 13-15, 16-17 and 18 and over**.

Why no longer 6-8: with the new rating (ESRB Everyone 10+) Google does not allow age groups below 9. The
owner decided this on 2026-12-26 instead of making the rockets harmless for a lower rating.

Why 9-12 stays: the game appeals to children (bright vehicles, candy and beach worlds), and saying "13 and
over only" would not match the store pictures. This keeps the game under the Google Play Families Policy.
Its hard rules are met: no ads, no purchases, no data collection, no Advertising ID, no contact between
players.

Also answered in this form:
- Ads: none.
- Children's privacy laws (COPPA, GDPR): confirmed with the owner's OK. Check it again before any release that adds analytics, ads or online play.
- Teacher Approved program: not taking part.

## Ads declaration

DECLARE: "No, my app does not contain ads."

Scope of the question — Play's definition of "ads" is broader than a banner SDK. It covers third-party ad networks (AdMob, Unity Ads, ironSource, AppLovin, Meta Audience Network), banner, interstitial, native, rewarded-video and offer-wall placements, and also cross-promotion — advertising your own other apps, products or services inside the game. Cartoon Racer contains none of these: there is no ad SDK in Packages/manifest.json, no com.google.android.gms.permission.AD_ID in the packaged release manifest (verified), no Play Services dependency, and no promotional surface in the main menu, garage, level select, HUD or results screens.

Consequence: no "Contains ads" badge on the store listing, and the Families ad-format restrictions become moot. Keep the related Play Console flag "In-app purchases" set to No as well — the garage spends only points earned by racing, and there is no billing library in the build.

Caution, since this is an enforcement trigger: the declaration must be updated BEFORE you publish any release that introduces advertising, not after. That includes the tempting later addition of a "watch a video for bonus points" reward — a rewarded video is an ad, it would flip this declaration to Yes, it would force Families-compliant ad formats and an ad-network SDK (which would in turn break your "no data collected" Data Safety answer and require the AD_ID permission, which child-targeted apps must not have). Undeclared ads and an ad SDK contradicting a "No data collected" card are among the fastest routes to suspension.

## App access

DECLARE: "All functionality is available without special access."

Reason: the game requires no login, no account creation, no sign-in of any kind, no subscription, no paywall, no promo or redemption code, no membership, no location or region gate, no special hardware, and no beta credentials. It installs and plays fully offline on first launch — verified on a Redmi Note 8 Pro per plan.md section 13b. There are no credentials to hand a reviewer because none exist anywhere in the codebase.

Important nuance so you do not over-declare: the campaign's level gating — the 28 levels open one after the other by finishing 1st or 2nd, stored in PlayerPrefs via Levels.IsUnlocked (since 2026-12-24 the settings file opens all of them for everybody who has been online once) — is normal gameplay progression, NOT an access restriction. Google's "special access" means credentials or external requirements a reviewer cannot satisfy by simply using the app. A reviewer can reach every level by playing. Do not add access instructions for it, and do not list a demo account.

Before an upload: `Builds/` also holds test files (`*-test*.apk`, `*-dev.apk`, `*_DoNotShip`). Only a file named `CartoonRacer-<version>-<code>.aab`, made by `Tools/Build-PlayBundle.ps1`, goes to Google.

## Advertising ID (separate mandatory page)

Answer: **No, my app does not use advertising ID.** Verified - no
com.google.android.gms.permission.AD_ID in the shipped manifest.
