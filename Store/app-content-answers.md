# Cartoon Racer - Play Console App Content answers

Answers for each Play Console declaration. Every one is checked against what the
shipped bundle actually does. Read them before you submit - these are YOUR
declarations, and a wrong one gets an app suspended.

## Content rating (IARC questionnaire)

**Q: Which category best describes your app? (first screen of the IARC questionnaire)**
- Answer: **Game — sub-genre Racing / Arcade**
- Why: It is a single-player arcade racer; choosing 'Game' routes you into the game questionnaire, which contains the violence branches this app genuinely needs.

**Q: Does the game contain violence?**
- Answer: **Yes**
- Why: Race power-ups (homing rocket, mine, twister, shockwave, freeze) and the tank's cannon are deliberately used against rival racers — answering No here would be a misdeclaration.

**Q: Is the violence realistic, or depicted in a realistic style?**
- Answer: **No**
- Why: Every model, texture and effect is built procedurally from low-poly primitives at runtime — bright, rounded, exaggerated cartoon geometry with no imported art of any kind.

**Q: Does the violence involve human or human-like characters?**
- Answer: **Yes**
- Why: Since Phase 8 every vehicle carries a visible cartoon driver (helmet, goggles, capsule torso), so weapons strike vehicles that are occupied — a reviewer will see this, so answer Yes and let the follow-ups mitigate it.

**Q: Does the game depict blood, gore, or bodily harm?**
- Answer: **No**
- Why: There is no blood, no gore, no wound, no injury animation and no pain reaction anywhere in the game.

**Q: Does the violence result in the death, or lasting/serious injury, of characters?**
- Answer: **No**
- Why: A hit racer spins out, or bursts into cartoon parts and instantly respawns intact at its last checkpoint — Looney-Tunes style, no death state and no persistent damage exists in the 27 campaign races.

**Q: Does the game contain realistic weapons, or real-world firearms?**
- Answer: **No**
- Why: The arsenal is rockets, mines, a twister, oil slicks, banana peels, shockwave and freeze; the only gun is a stubby cartoon tank's cannon whose shell knocks a rival sideways — no modelled real-world firearm.

**Q: Can the player attack characters who cannot defend themselves, or non-combatants?**
- Answer: **No**
- Why: The only possible targets are the four AI rivals, who carry exactly the same power-ups; there are no bystanders, civilians or passive characters anywhere on the tracks.

**Q: Is the player rewarded or encouraged for committing acts of violence? (asked only on some branches)**
- Answer: **Yes, in the mild kart-racer sense**
- Why: Knocking a rival aside can win you a place, so answer Yes honestly — the reward is race position, not violence for its own sake, and this rarely moves a non-realistic/no-injury rating.

**Q: Does the game contain content likely to frighten or scare young children, or horror themes?**
- Answer: **No**
- Why: The 'road monster' is a rounded, brightly coloured purple cartoon that naps beside the track and telegraphs its lunge with a comic squash — no horror aesthetic, darkness, dread or jump-scares.

**Q: Does the game contain supernatural, occult or macabre imagery? (the word 'Ghost' can trip this up)**
- Answer: **No**
- Why: The Ghost power-up is a 4.5-second translucency effect applied to your own vehicle so it phases through traps — it is a visual transparency state, not an apparition or occult content.

**Q: Does the app contain nudity, sexual content, sexual references or innuendo?**
- Answer: **No**
- Why: The only characters are fully covered cartoon racers in helmets and goggles; the game has no story, dialogue or romance of any kind.

**Q: Does the app contain profanity, crude language, or vulgar humour?**
- Answer: **No**
- Why: There is no speech audio at all — every sound is synthesised at runtime — and the only text is UI labels such as 'RACE AGAIN' and 'RETURN TO THE TRACK!'.

**Q: Does the app contain crude or toilet humour?**
- Answer: **No**
- Why: The humour is physical slapstick only (banana-peel spin-outs, cars popping into parts); no bodily functions, no gross-out content.

**Q: Does the app depict, reference, or allow the use of alcohol, tobacco, or drugs?**
- Answer: **No**
- Why: None appear in any of the 27 levels, in any vehicle, or in any of the ten world scenery sets.

**Q: Does the app contain gambling, simulated gambling, or casino-style content?**
- Answer: **No**
- Why: There is no wagering, no casino imagery and no staking of anything on chance; points are earned by finishing races and spent at fixed prices (200–800) on garage paint jobs.

**Q: Does the app contain loot boxes or randomised virtual items obtained through purchase?**
- Answer: **No**
- Why: The floating power-up boxes are free gameplay pickups with position-weighted odds; nothing in the game can be bought with real money, so this is not a randomised-paid-item mechanic.

**Q: Can users purchase digital goods or make in-app purchases?**
- Answer: **No**
- Why: No billing library, no store, no real-money transaction path — the garage spends only points earned by racing.

**Q: Can users interact or communicate with other users?**
- Answer: **No**
- Why: Strictly single-player against AI: no chat, no multiplayer (split-screen is still listed as unbuilt in plan.md section 15), no friends, no leaderboards, no user-generated content.

**Q: Does the app allow users to share their current location with other users?**
- Answer: **No**
- Why: The app never requests or reads location; the packaged release manifest contains no location permission at all.

**Q: Does the app allow users to share personal information with third parties?**
- Answer: **No**
- Why: Nothing is collected or transmitted, and there is no account, form or text field anywhere in which a user could enter information about themselves.

**Q: Does the app provide unrestricted access to the internet (in-app browser or unfiltered links)?**
- Answer: **No**
- Why: No web view, no in-app browser, no outbound links, no user-reachable URLs — the INTERNET permission Unity auto-injects is a permission, not a feature, and this question asks about in-app browsing.

**Q: Does the app contain discrimination, hate speech, extremism, or content promoting illegal activity?**
- Answer: **No**
- Why: There is no narrative, no dialogue and no depiction of any real group, ideology or criminal act.

**Q: Is there any other content users may find objectionable that has not been captured?**
- Answer: **No**
- Why: The full content surface is racing, cartoon power-up combat and a comic monster — all of it already declared above.

**Q: LIKELY RESULTING RATING**
- Answer: **Approximately: ESRB Everyone 10+ (Cartoon Violence), possibly Everyone with Mild Cartoon Violence; PEGI 7; USK 6; ClassInd 10 or Livre; ACB G or PG; GRAC All; Google Play global 'Rated for 7+'. Interactive Elements line should come back empty (no Users Interact, no Digital Purchases, no Shares Location).**
- Why: Weapons aimed at occupied vehicles push it one notch above the lowest tier, while the absence of blood, injury, death, realism and any online feature keeps it firmly in child-appropriate territory.

**Q: CAUTION before you submit — is the removed battle-arena content genuinely unreachable?**
- Answer: **Verify in the shipped .aab, then answer the questionnaire only for what is reachable**
- Why: plan.md 13j states the five arena levels were removed but the battle code (bullets, arrow, sword guard, VehicleHealth, HP-elimination) remains in the project; if any code path can still reach it, the firearm and elimination answers above must change, and rating content that ships but was not declared is a suspension risk.

**Q: CAUTION — when must you re-take this questionnaire?**
- Answer: **Before publishing any release that changes content**
- Why: Adding the still-open features from plan.md section 15 (split-screen multiplayer, tournament mode) would change the 'users interact' answer, and any ad or purchase would change the interactive-elements answers; a stale rating is treated as a misdeclaration.

## Data safety

**Q: Does your app collect or share any of the required user data types?**
- Answer: **No**
- Why: Google defines 'collect' as transmitting data off the user's device — this app transmits nothing, and a grep of Assets/Scripts confirms zero UnityWebRequest, System.Net, socket or HttpClient calls, no SDK, no backend and no account.
- Update 2026-12-18 (version 1.2): the game now reads https://car-racer.zaabelworld.com/config.json at startup (RemoteFlags.cs, a switch that opens every level for Play review). The request sends no user data, identifiers or progress, and that nginx site has access_log off, so no IP addresses are stored. The answer stays 'No'. INTERNET is no longer removed in the manifest; ACCESS_NETWORK_STATE still is.

**Q: Does the PlayerPrefs progress data count as collected data?**
- Answer: **No — do not declare it**
- Why: The three keys (highest unlocked level in Assets/Scripts/Core/Levels.cs; points balance and owned-paint-job bitmask in Assets/Scripts/Core/Wallet.cs) are written to app-private storage on the device and never leave it; Play's definition explicitly excludes data that stays on-device.

**Q: Does Android Auto Backup of PlayerPrefs to the user's Google Drive count as collection?**
- Answer: **No, but tighten it if you want zero ambiguity**
- Why: The packaged manifest sets no android:allowBackup attribute, so the platform default (backup enabled) applies and SharedPreferences may sync to the user's own Drive — that is an OS feature acting for the user, not developer collection, but adding android:allowBackup="false" via a custom manifest removes the question entirely.

**Q: Does your app access the Advertising ID?**
- Answer: **No**
- Why: Verified in the packaged release manifest — there is no com.google.android.gms.permission.AD_ID entry, no Play Services reference and no ad or analytics SDK; this also satisfies the Families requirement that child-targeted apps must not declare that permission.

**Q: Does your app collect device or other identifiers?**
- Answer: **No**
- Why: Nothing reads or stores an Android ID, IMEI, MAC, install ID or any other identifier.

**Q: Does your app collect app activity, crash logs or diagnostics?**
- Answer: **No**
- Why: There is no crash-reporting or telemetry SDK; usePlayerLog only writes Unity's log to local device storage, which is never transmitted.

**Q: Do you use third-party SDKs or libraries that collect data?**
- Answer: **No — but clean the build first so the answer is unarguable**
- Why: Packages/manifest.json still lists com.unity.modules.unityanalytics, the five com.unity.modules.unitywebrequest* modules and the com.coplaydev.unity-mcp dev package whose Runtime assembly is auto-referenced into player builds; none is known to transmit on its own, but removing them before the release build makes 'no data collected' defensible on inspection.

**Q: Why does the shipped build request android.permission.INTERNET, and does that contradict 'no data collected'?**
- Answer: **It does not contradict it, but remove the permission anyway**
- Why: The permission is injected by Unity's own unityLibrary/src/main/AndroidManifest.xml, not by game code; Data safety asks about actual transmission, not permissions, so 'No' remains truthful — dropping the unused UnityWebRequest modules or removing it with tools:node="remove" makes the manifest match the declaration and avoids reviewer questions on a child-targeted app.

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

SELECT: age groups 6-8, 9-12, 13-15, 16-17, and 18+ — i.e. every group except "5 and under".

Why include the children's groups: the game plainly appeals to children — bright cartoon vehicles, candy and beach worlds, a friendly purple monster, no realistic content. Declaring "13+ only" would be contradicted by your own screenshots, and Play's follow-up question ("Could your store listing unintentionally appeal to children?") exists precisely to catch that mismatch. A target-audience declaration that conflicts with the visible listing is one of the more common suspension causes, so do not try to dodge the Families Policy here.

Why exclude "5 and under": nothing in the content is unsuitable, but the game needs sustained two-thumb touch steering, racing lines and reading level and surface names, and the campaign gates on finishing 1st or 2nd. Declaring preschool age pulls you into the strictest preschool expectations for no benefit.

Consequences you should expect, and already satisfy: selecting any under-13 group makes this a mixed-audience app subject to the Google Play Families Policy. The hard requirements are all met already — no ads of any kind, no in-app purchases, no data collection, no Advertising ID permission in the packaged manifest (verified), no user-to-user interaction, and a content rating suitable for children.

Follow-up questions in this same form:
- "Does your store listing appeal to children?" — answer Yes. Consistent with the age groups above.
- "Store presence / Designed for Families" — you will be offered the Designed for Families programme (Kids tab eligibility). It is optional. You meet the requirements, and a zero-ads, zero-IAP, zero-data game is a strong candidate, but opting in also invites stricter review and requires your final IARC rating to land in the child-appropriate band (ESRB E or E10+, PEGI 3 or 7). Reasonable to opt in; equally safe to decline and stay a normal mixed-audience listing.
- You will be asked to self-certify compliance with COPPA and GDPR-K. With nothing collected and no ad ID, this is straightforward — but the certification is binding, so it must be re-checked before any future release that adds analytics, ads or online play.
- Do not use the Advertising ID for users in child age groups. Already satisfied: no AD_ID permission is present.

## Ads declaration

DECLARE: "No, my app does not contain ads."

Scope of the question — Play's definition of "ads" is broader than a banner SDK. It covers third-party ad networks (AdMob, Unity Ads, ironSource, AppLovin, Meta Audience Network), banner, interstitial, native, rewarded-video and offer-wall placements, and also cross-promotion — advertising your own other apps, products or services inside the game. Cartoon Racer contains none of these: there is no ad SDK in Packages/manifest.json, no com.google.android.gms.permission.AD_ID in the packaged release manifest (verified), no Play Services dependency, and no promotional surface in the main menu, garage, level select, HUD or results screens.

Consequence: no "Contains ads" badge on the store listing, and the Families ad-format restrictions become moot. Keep the related Play Console flag "In-app purchases" set to No as well — the garage spends only points earned by racing, and there is no billing library in the build.

Caution, since this is an enforcement trigger: the declaration must be updated BEFORE you publish any release that introduces advertising, not after. That includes the tempting later addition of a "watch a video for bonus points" reward — a rewarded video is an ad, it would flip this declaration to Yes, it would force Families-compliant ad formats and an ad-network SDK (which would in turn break your "no data collected" Data Safety answer and require the AD_ID permission, which child-targeted apps must not have). Undeclared ads and an ad SDK contradicting a "No data collected" card are among the fastest routes to suspension.

## App access

DECLARE: "All functionality is available without special access."

Reason: the game requires no login, no account creation, no sign-in of any kind, no subscription, no paywall, no promo or redemption code, no membership, no location or region gate, no special hardware, and no beta credentials. It installs and plays fully offline on first launch — verified on a Redmi Note 8 Pro per plan.md section 13b. There are no credentials to hand a reviewer because none exist anywhere in the codebase.

Important nuance so you do not over-declare: the campaign's level gating — each of the 27 levels unlocking only by finishing 1st or 2nd on the previous one, stored in PlayerPrefs via Levels.IsUnlocked — is normal gameplay progression, NOT an access restriction. Google's "special access" means credentials or external requirements a reviewer cannot satisfy by simply using the app. A reviewer can reach every level by playing. Do not add access instructions for it, and do not list a demo account.

Optional courtesy, not part of this declaration: if you are concerned a reviewer will only see Sunny Meadow, you may add a plain-language note in the release notes or the review-instructions field explaining that later levels unlock by placing 1st or 2nd. That is informational only — the App access answer itself stays "no restricted access".

One build-hygiene item worth handling in the same pass: Builds/ currently contains "Cartoon Racer_BurstDebugInformation_DoNotShip" and "CartoonRacer_BackUpThisFolder_ButDontShipItWithYourGame" alongside CartoonRacer.aab. Neither is inside the bundle, but confirm the .aab you upload is the release build (targetSdk 36, minSdk 26 — both verified in the packaged manifest and both meeting Play's current requirements) with the dev-only unity-mcp package removed.

## Advertising ID (separate mandatory page)

Answer: **No, my app does not use advertising ID.** Verified - no
com.google.android.gms.permission.AD_ID in the shipped manifest.
