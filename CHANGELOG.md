# Changelog

## 0.5.1 — in progress
Parent: 0.5.0. Goal: owner's bug-fix round.
- Patch `[Fixes] SleepingEyes` (on): the girls' bed animations `Lying_Idle_to_Lying` / `Lying_Lying_to_Idle` key the face on `Catara Mesh.002`, but the girls' face renderer is `Catara Mesh.001`, so the curves bound to nothing: eyes stayed open while lying down and getting up, and snapped at the sleep loop. A disabled stand-in renderer under the alias name receives those curves and its `facs_*` weights are added onto the real face after the Animator runs. `SleepingEyesMeshNames` (default `Catara Mesh.002`); adding `Catara Mesh` covers 18 more clips whose face curves are misnamed the same way. There it is the whole facial expression that never plays (scared face in `Terrified`, effort in the workouts, expressions while undressing, on the toilet, after the shower and in some sex clips), not the eyes: the eyelid bones animate separately. Untested, left off
- `SleepingEyes` also holds the eyes closed while a girl is asleep (`Data.InteractType == Sleep`, nightly sleep and sleeping pills alike): sex with a sleeping girl keyed her eyes open. The eyelids are bones (16 `eyelid*` + `eye.L/R` under `Head`); the blink shape is only the corrective. Her sleeping eye pose (those bones + the `facs_*Eye*` shapes) is recorded from the `Lying_Lying` loop and written back after the Animator in every other state until the get-up animation starts; a girl asleep off screen is posed for one frame (`AlwaysAnimate`) to record it, and the bone pose is shared between girls. Girls only (the men's sleep clips already close the eyes)
- Patch `[Fixes] SexPartnerNoPanic` (on): an alert during a sex scene (her eyes on the player, a touch, noise) switched the partner to the alert graph (Terrified, fleeing). `SexController` pauses her behaviour graph and hearing, not her `AIAlertController`. Finishing then awaited her cum `OnAnimationClipFinished` with no timeout after the exit button was already gone, so `IsInSex` stayed true for good, even after the police left. Now `StartAlertState` / `NoiseAlertChanged` are skipped for the partner from `StartSexAsync` until the scene ends, her `EyesSensor` is paused like her hearing and reset afterwards; backstop: the cum wait also ends if her graph is switched anyway or after 10 s (longest cum clip 4 s)
- Dev commands: `faces [Actor] [s] [step]` (now also `sleepPose`, `sharedPose`, `culling`, `lidL`), `faceplay <Actor> <state> [s] [off] [hold]`, `facefix <Actor|all> on|off`, `timetable <Actor> on|off`, `panic <Actor> [touch]`, `sexstate`, `sexbegin <Actor>`, `sexfinish`
- Shipped readme headers now carry the current version

## Unreleased (docs only, no new release)
- README: cover image, badges, install and uninstall steps from the in-zip readmes, keys and config tables, build-from-source steps without machine paths, how-it-works diagram; terminal shot from a real build and package run in `docs/presentation/`
- MAP.md: game-folder note describes the Steam library lookup instead of a fixed drive path
- STATE.md: machine and session notes moved to a gitignored local file

## 0.5.0 — 2026-11-20
Parent: 0.4.0. Goal: MSN1 systems (PLAN.md 0.5.0).
- Expansion `Systems/`: sex gallery + replay (G), statistics (K), souvenir altar (+2%/kind job money, max +20%), telescope (phone zoom 20 → 4 next to it), safe cracking on Emma's 2 safes (deterministic 4-digit code per slot/safe, Mastermind hints, noise on wrong codes, cash + item), rain (per-day spells, MSN1 rain loop extracted by `tools/charport/extract_audio.py`, player noise x0.6), difficulty presets (x0.7 / x1 / x1.4 on EyesSensor alert time, player noise, police detection). One `[Systems]` switch each
- Sidecar schema 2 with migration from 1 (gallery, stats, trophies, cracked safes)
- Replay safety: refuses while the police are on their way; `PoliceController.CallCops` is ignored during a replay
- Fixes found in testing: rain inside the player's house (ceiling raycast + drops die on roofs/ceilings), red/thick rain streaks (own drop material cloned from `Particles_WaterShower`, size clamp), telescope zoom stuck at 4x after a rebuild, replay could carry an active police call (replay now waits until the police have left; police calls are ignored during a replay); rain sound plays through the game's Ambient mixer group (volume slider + pause apply), drop material built once per session
- Known limitation: rain does not darken the sky (fog variants are stripped from the game build)
- Dev commands: `sys info|altar|trophy|telescope|safes|rain|noise|alerttime|diff|unstick|replay|key`

## 0.4.0 — 2026-11-19
Parent: 0.3.0. Goal: cut content (PLAN.md 0.4.0).
- Audit: `CUT_CONTENT.md` classifies every ActorID, FSMID, ClothID/pack, letter, static photo, perk, challenge and achievement (runtime dump `cutaudit` + decompiled code + Addressables catalog)
- Finding: Yuka, Jamal and Peter are not cut. They are residents of Emma's / Camila's houses in the shipped scene data, with full timetables; `HouseOpenerController.OpenHouse` activates them with Camila/Emma. Verified: both houses open, 2 accelerated days, every FSM entered (incl. all couple scenes), 0 exceptions from mod code
- Characters: `[Neighbours] Yuka/Jamal/Peter` and `[Scenes] CamilaJamal/EmmaPeter/EmmaYuka/YukaMasturbation/YukaGynChair` switches (default on = vanilla; off = removed from the house's residents and/or the scene hours swapped for the partner's solo FSM in memory, never saved)
- Restored: Yuka's bunny suit (in her clothes repository and the Addressables catalog, never worn): she wears it 20-22 (prefix on `ClothesController.WearClothingPack`)
- Not restorable (assets not shipped): `Chloe_Monday` FSM, an older Chloe casual outfit (5 ClothIDs)
- Expansion: new pack `house-help` (3 jobs: Yuka, Jamal, Peter)
- Dev commands: `cutaudit`, `house open|close <House>`

## 0.3.0 — 2026-11-19
Parent: 0.2.2. Goal: Lola from My Sexy Neighbor replaces Camila (PLAN.md 0.3.0).
- New plugin **MSN2 Characters** (`senjuwoo.msn2.characters`, optional): data-driven skins in `plugins/MSN2/skins/<id>/` (`skin.json` + `.msnm` meshes + PNG textures). `[Skins] Camila = lola`. Visual only: `ActorID.Camila`, saves, FSMs, schedules, sex scenes and photos are unchanged; removing the DLL restores Camila
- Lola: MSN1 body (14 material slots, 110 shapes incl. FACS face and genital morphs + 4 aliases for Camila-only morphs), hair, scalp, casual outfit (shirt / plaid skirt + belt / shoes + socks), night outfit (brami + thong + slippers); re-bound onto Camila's 149-bone skeleton; Camila's materials cloned with Lola's textures
- Name: every spelling of Camila's name (localization key, translation, enum) reads "Lola" in translated text, texts already on screen and the house HUD; house HUD (6 alert levels), phone and timetable portraits are renders of Lola
- Converter `tools/charport/convert_skin.py` (UnityPy, offline) + `msnm.py` (format writer/reader/self-test): translation-only conform onto the target joints (Genitals/Anus take the pelvis offset, merged toes take their counterpart's offset, hair physics bones follow their nearest mapped ancestor), MSN1 default-on shapes baked, DXT5nm normals rebuilt as RGB, manifest with sha256
- Expansion: journal, tracker, dialogue and notifications show a skin's display name (`ActorNames`, soft dependency)
- New dev commands (Characters, agent bridge): `skin info|reload|off|mats`, `wear <Actor> <Pack>`, `blend <Actor>`, `look <Actor> ...` (temporary camera render), `portrait <Actor>`, `spritedump <Actor>`, `actor <Name> info|activate`, `fsm <Actor> <FSMID|timetable|stop>`, `beds`

## 0.2.2 — 2026-11-19
Parent: 0.2.1. Goal: maintenance after a workspace recovery: runtime re-check on game build 21130045, measured performance pass, test-gap closure, reproducible builds.
- Perf (Patch): `[Performance] AnimatorCulling` (default on): about 335 prop animators (drawers, cabinets, windows, wardrobe doors, traps) use `CullUpdateTransforms` and stop posing while off screen; characters, cameras, UI and nav-mesh doors are excluded. A/B at High: +3.7% average FPS, +20% 1% lows; off-screen pose, wardrobe/door fling, trap and NPC warp regressions pass
- Perf (Patch): `[Performance] SmallObjectShadows` (default off): no shadows from static props under `SmallShadowMaxSize` (0.15 m); measured no gain on a CPU-bound PC
- Fix (Expansion): `cum_on` counted every cum particle that hit an NPC (about a dozen per finish) and had no house; now one event per finish with `house`
- Tests: `sex` and `cum_on` hooks fired through the game's own code; jobs 1-5 played start to finish with rewards matching the pack; gamepad actions verified with a virtual Input System gamepad before/after key rebinds, Reset all keys and a restart
- Build: reproducible DLLs (PathMap, ContinuousIntegrationBuild, SDK SourceLink off); a rebuild of the same sources at another path is byte-identical
- New dev commands behind the agent bridge: `perf`, `perfscan`, `cfg`, `offscreen`, `pad` (patch); `sex`, `fap`, `calm`, `addhours`, `cam <House> [Room]`, inventory/money/day in `mx` (expansion)

## 0.2.1 — 2026-10-13
Parent: 0.2.0. Goal: bug-fix pass.
- Fix (Expansion): journal/tracker text invisible (backdrop only) after reloading a save, e.g. arrest -> Load. Cause: the game destroys its TMP font on scene unload; the HUD kept the dead reference. Reproduced and verified in game (Exit -> Continue).
- Fix (Expansion): J/Enter/comma/period fired while typing in game text boxes (PC channel name, password, debt amount) and while the pause menu was open (rebinding a key to one of them toggled the journal)
- Fix (Expansion): job HUD drew over the game-over (caught) screen; journal stays open over the pause menu
- New: dev probes `mx hud`, `mx arrest` (real caught-by-cop game over), `rebind`
- Checked, no bug: arrest -> Continue keeps sidecar progress and re-attaches; controls hint scan (6/6 found in 3.5 ms once)

## 0.2.0 — 2026-10-12
Parent: 0.1.0. Goal: finish the official patch.
- Fix: wardrobe hide/exit threw the player across the map at low frame rates (two competing tweens, one aimed at world origin); max jump per frame 11 m -> 0.8 m at ~3 FPS
- Fix: 12 of 148 theft spawn points are inside furniture colliders and can never be reached; taken out of rotation (vanilla tasks and Expansion souvenirs)
- New: Settings > Controls is rebindable (main menu and pause menu), conflict swap, Move/Abilities wizards, selfie-camera row, Reset all keys, HUD key hints follow the bindings
- New: dev probes (door/hideprobe, spot audits, warp log, lag emulation, binding tests) behind the agent bridge
- Investigated, no change: NPC schedule teleports (not reproduced), gallery sex scenes (feature does not exist)
- Expansion: version bump only

## 0.1.0 — 2026-10-12
Parent: none. Goal: foundation, Community Patch, Expansion framework + first pack.
- BepInEx 5.4.23.5 setup, build/install/launch/agent/package scripts, CI pack validation.
- Patch: per-frame HUD exception fix (+23% FPS measured), portraits fix, 60-FPS cap fix for Medium/Low, NPC interrupt timeout, Low preset light cap, graphics options.
- Expansion: JSON job packs validated against game enums, sidecar saves (vanilla save untouched), journal/tracker/dialogue UI in the game's font, notifications, rewards, chained jobs, turn-in, souvenir item spawns.
- Pack: Neighbourhood Classics (5 jobs).
