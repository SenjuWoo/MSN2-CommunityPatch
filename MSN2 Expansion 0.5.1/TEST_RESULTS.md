# Test results

Rig: Ryzen 7 9800X3D, RTX 4080 SUPER, 2560x1440 280 Hz, Windows 11, game build 21130045, BepInEx 5.4.23.5.
Method: `tools/relaunch.ps1` (install → launch → Continue → wait for Game scene + settle) then `tools/agent.ps1` commands. Same save, same spawn point (player house).

## 0.2.2 — 2026-11-19
Evidence level: **runtime-evidenced** (agent bridge, game build 21130045 unchanged), not owner-confirmed. Smoke test of the released v0.2.1 DLLs on the reinstalled game first: both plugins load, all fixes active, 0 `failed to apply`, 0 exceptions/warnings in LogOutput.log; fps 10 at the usual spot 324.5 avg (VSync on).

### 0.2.2 perf baseline
Usual spot = the save's spawn point in the player house, `tp 4.927 1.02 19.766 65.03 0`, 3 s settle, `perf 10` (10 s window), VSync off, FrameRateLimit 0, PlayerLoopTiming on. Values: avg FPS / p99 frame ms / 1% low FPS / animation phases ms (`PreLateUpdate.DirectorUpdateAnimationBegin+End`) / `PostLateUpdate.FinishFrameRendering` ms / `Update.ScriptRunBehaviourUpdate` ms.
| Preset (MSAA, shadow dist.) | avg | p99 | 1% low | anim | finish frame | scripts | animators | shadow casters |
|---|---|---|---|---|---|---|---|---|
| High (8x, 75 m) | 294.0 | 4.13 | 227.2 | 0.516 (0.186 + 0.203) | 1.235 | 0.474 | 356 AlwaysAnimate, 3 CullUpdateTransforms | 8,386 |
| Medium (4x, 40 m) | 297.8 | 4.10 | 185.3 | 0.509 | 1.214 | 0.456 | same | 8,388 |
| Low (2x, 20 m) | 308.3 | 3.77 | 200.0 | 0.506 | 1.133 | 0.465 | same | 8,388 |
| High, RenderScale 0.5 | 298.6 | 3.80 | 245.2 | 0.529 | 1.195 | 0.473 | same | 8,389 |
Reading: presets and half resolution move FPS by under 5%, so this rig is CPU-bound (main thread + render submission); GPU-side options cannot be judged here. Animation phases 0.51 ms ≥ the 0.4 ms gate, so AnimatorCulling was built. `perfscan`: 373 AlwaysAnimate animators = 205 drawers/cabinets (OpenCloseEntity), 44 DoorEntity, 40 small windows, 24 wardrobe doors, 14 bucket traps, 9 toilets, 5 fridges, 2 stoves, 29 other props (car wheels, sliding doors, freezer doors), 1 character; 8,243 mesh shadow casters, 365 of them static and smaller than 0.15 m.

### AnimatorCulling (T06) — default ON
`CullUpdateTransforms` on prop animators. Kept animating: characters (IActorEntity, player), cameras, UI (no renderer, Unity would freeze them) and every entity with a NavMeshObstacle (DoorEntity: the obstacle carves the NPC nav mesh from the animated leaf, a stale off-screen pose could block a doorway). Log: `[perf] animators culled=335 (... kept=38)`.
A/B at High, toggled at runtime (`cfg Performance AnimatorCulling`), 6 interleaved pairs (3 off→on, 3 on→off), same spot:
| | avg FPS | 1% low | anim phases ms |
|---|---|---|---|
| off (6 runs) | 265.7 (240.0-291.2) | 136.5 (67.6-202.6) | 0.569 |
| on (6 runs) | 275.5 (247.8-294.5) | 164.5 (118.8-199.1) | 0.492 |
| change | **+3.7%** | **+20.5%** | -0.077 |
An earlier 3-pair run (before doors were excluded, 372 culled) gave +4.5% avg and +25.5% 1% low, all three pairs in the same direction. Run-to-run noise on this machine is high (±8%); the direct saving is ~0.08 ms of animation work plus less transform sync in rendering. Gate (≥3% avg or 1% low) passed.
Regression checks with culling on:
| Check | Result |
|---|---|
| `offscreen`: toggle a prop while watched (reference poses), toggle it while facing away, look back; 6 drawers/cabinet doors + 3 wardrobe doors | PASS 9/9: the leaf does not move while unseen (stale = full travel 0.2-0.9 m) and lands exactly on the watched pose after one look (error 0.0000 open and closed) |
| `hideprobe 8 / 2` (wardrobe enter/exit, largest per-frame jump) | PASS: 0.026/0.057 and 0.031/0.182 m (0.2.0 fixed: 0.03/0.06 and 0.02/0.18) |
| `doorprobe` cabinet doors 45/47/48 oc_open + oc_closeon, DoorEntity 3/5 closeon | PASS: max 0.015-0.204 m (0.2.0 worst case 0.57) |
| Bucket trap on Chloe, triggered while the player is across the street | PASS: Bath FSM → Bucket Trap → Trapped → Rest schedule resumed in 55 s |
| 1 accelerated game day each way (`timescale 4`, `warplog`) | PASS: on 12 events, off 10, all Chloe's scripted webcam/bed hops (same as 0.2.0); no new warp kinds |

### SmallObjectShadows (T07) — default OFF
Shadow casting off for 365 static mesh renderers under 0.15 m (switches, sockets, mugs, cans, jars). A/B at High with AnimatorCulling on, 4 interleaved pairs:
| | avg FPS | 1% low |
|---|---|---|
| off | 283.0 | 180.2 |
| on | 281.8 | 163.1 |
| change | -0.4% | -9% (noise) |
Gate (≥3%) failed, so the option ships default-off; the screenshot check was not needed. 365 of 8,385 casters is too few to matter on a CPU-bound rig.

### Expansion test gaps (T08)
New agent commands drive the game's own code: `sex <Actor>` (SexController.StartSexAsync on the nearest bed, the call AIActorEntity.InteractAsync makes, then StartMinigameSlide / InterruptSlideAndGetResult until the win), `fap <Actor> [dist] [pitch] [capsule]` (PlayerToolsController.ActivateToolAsync(Penis), FapController's own hand-move code until it cums; particles hit what they hit), `calm`, `addhours`, `cam <House> [Room]`; `mx` now shows money/subscribers/day/hour.
| Test | Result | Evidence |
|---|---|---|
| `sex` hook | PASS | `sex Chloe`: 5/5 minigame hits, win, scene ended; event `sex actor=Chloe house=ChloeHouse` (LogOutput `[event] sex ...` with VerboseLog) |
| `cum_on` hook | PASS after fix | `fap Chloe 1.0`: FapController OnActorCummed x17 (Player.log `Cummed actor Chloe`) → **one** event `cum_on actor=Chloe house=ChloeHouse`. Before the fix the same finish raised 14 `cum_on` events (one per particle) and no house, so a counted or house-filtered objective would have completed from a single finish. Fixed in GameHooks (hits on one actor merge until a 6 s gap; house added; PACK_FORMAT updated). Note: the NPC's root capsule (the collider FapController credits) is off in many FSM states (alert, webcam, bath; CalmDown turns it back on), so a finish only registers where the game's FSM enables it; the test forced it with AIActorEntity.EnableCapsule |
| Job 1 nc01_old_habits | PASS | photo + souvenir + hidden cam + shadow + timed: money 0 → 550 (250+75+75+100+50), subs 10 → 185 (150+25), nc02 unlocked |
| Job 2 nc02_steam_room | PASS | Chloe in bath at 11:00, one shot = `shower` + `naked` (activity=Shower naked=True), Toothbrush souvenir: +625 money (350+100+75+100), +250 subs, completed |
| Job 3 nc03_lady_of_the_house | PASS | unlocked day 2 08:00 once EmmaHouse opened; cam in EmmaHouse_Bedroom, Panties souvenir (a vanilla Panties stolen first was correctly not counted), Emma photo in her bedroom at 22:00 (the 18:00 shot caught her in the corridor, room = NPC position, correctly not counted); `timed` (6 h) failed and was not paid: +775 (500+150+125), +300 subs |
| Job 4 nc04_caught | PASS (money/subs) | day 3 06:00: bucket trap on Chloe → trap + bucket bonus, photo with activity Trapped: +850 (600+100+150), +400 subs; item rewards BucketTrap/Aphrodisiac: names valid (game ItemID enum), count checked in T10 |
| Job 5 nc05_red_room | PASS | CamilaHouse opened; cam in CamilaHouse_RedRoom, Buttplug souvenir, Camila yoga in the gym at 20:00 (activity Exercise): +1150 (800+200+150), +500 subs, all 5 jobs Completed |
| Log scan of the session | PASS | LogOutput: 0 errors, 0 warnings, 0 `failed to apply`; Player.log: 31 vanilla OperationCanceledException (NPC move tasks cancelled by traps, time jumps and alerts), none from MSN2 |

### Gamepad and Steam triage (T09)
`pad <Map/Action> <control>` adds a virtual Input System gamepad (`InputSystem.AddDevice<Gamepad>`) and queues its state, the same event path as hardware.
| Test | Result | Evidence |
|---|---|---|
| Vanilla bindings: Jump (South), MakeShoot (South), Sprint (left trigger), Move (left stick), Look (right stick) | PASS 5/5 | action fired from device MSN2VirtualPad; player moved 1.30 m (Move), turned 60° (Look), rose (Jump) |
| After keyboard rebinds Jump → J, Sprint → Z | PASS 5/5 | bindings now `<Keyboard>/j,<Gamepad>/buttonSouth` and `<Keyboard>/z,<Gamepad>/leftTrigger`; every pad action still fires; J jumps, Space does not |
| After Settings > Controls > Reset all keys | PASS | bindings file removed (custom=false), `<Keyboard>/space,<Gamepad>/buttonSouth` etc.; pad Jump/Sprint/Move/Look fire again, Space jumps, J does not |
| Repeatability | NOTE | with other windows competing for focus, both injected keys (3/6) and pad presses (2/6) were dropped at the same rate; the binding lists, not the hit rate, are the deterministic evidence |
| Steam discussions hub (app 3684710) | NOT RUN | steamcommunity.com returns "You must be logged in to view this Community Hub" in the built-in browser; needs the owner's pasted threads |

### Regression + package (T10)
| Test | Result | Evidence |
|---|---|---|
| 15-minute session, quiet config (VerboseLog off, AgentBridge on for driving) | PASS | jobs 1-5 replayed (money/subs identical to T08), item rewards of nc04 arrived (BucketTrap 0 → 1, Aphrodisiac 0 → 1), 6 game days at timescale 3 with the player moved between houses; LogOutput: 0 errors, 0 warnings, 0 `failed to apply`, 0 exceptions; Player.log: 124 vanilla OperationCanceledException (stack: FsmAiHelpers.MoveToPositionAsync / MoveToInteractPointWithPathfindingCommand / DoorEntity.InteractAsync, NPC moves cancelled by time jumps and traps), 0 frames from MSN2 |
| Bindings persistence + gamepad after restart | PASS | Jump → J saved, game restarted: binding `<Keyboard>/j,<Gamepad>/buttonSouth`, pad South fires, J jumps, Space does not; `rebind Player/Jump reset` removed the file again |
| 10 s usual-spot FPS, 0.2.1 release DLLs vs 0.2.2, A/B/A/B sessions, VSync off | NOT CONCLUSIVE | another session was running a GPU audio job and then Minecraft on the same PC (GPU 80-100% without this game): 0.2.1 152.4 / 172.9 / 345.1 / 283.0, 0.2.2 165.5 / 154.4 / 189.0 / 197.9 avg FPS, 0 hitches over 50 ms in every run. The only per-frame change in 0.2.2 is AnimatorCulling, measured cleanly in T06 (before the other workloads started) |
| Package | PASS | `package.ps1 -Version 0.2.2`: MSN2_CommunityPatch_v0.2.2.zip 903407BD...1D8D (759,809 bytes), MSN2_Expansion_v0.2.2.zip 431B2252...7254 (65,334 bytes); listing payload-only (BepInEx core + licence, DLLs, README/CHANGELOG/PACK_FORMAT, pack.json), no .cs/.ps1/STATE/PLAN/TEST_RESULTS; plugin DLLs 0DFFFD36... / FD01C563... |

## 0.2.0 — 2026-10-12
Evidence level for everything below: **runtime-evidenced** (observed in the running game through the plugin, input injected through the Input System event queue) unless marked tool-validated. Not user-confirmed yet. Low-FPS conditions are emulated with `lag <ms>` (a Thread.Sleep per frame): 100 ms ≈ 9 FPS, 300 ms ≈ 3 FPS.

### Wardrobe fling (hide in / leave a wardrobe, `PlayerAnimationsController.StepInsideAndRotate`)
Largest per-frame jump of the player (m), wardrobes #8 / #2, `hideprobe`:
| frame lag | vanilla enter | vanilla exit | fixed enter | fixed exit |
|---|---|---|---|---|
| none (~260 FPS) | 0.05 / 0.03 | 0.06 / 0.18 | 0.03 / 0.02 | 0.06 / 0.18 |
| 100 ms | 4.40 / 3.53 | 1.89 / 2.04 | 0.55 / 0.56 | 0.31 / 0.31 |
| 300 ms | 11.20 / 7.46 | 4.21 / 2.23 | 0.80 / 0.97 | 0.77 / 0.81 |

Final position with the fix equals the no-lag result at every lag; vanilla at 300 ms ended 1.3-3.2 m off target. Plain doors (`doorprobe`: 6 DoorEntity doors x closing-on-player / open from either side, 0 and 100 ms; 6 cabinet doors at 0 and 120 ms): no fling, worst case 0.57 m (garage door closing on the player, drawer door at 120 ms).

### Theft spawn points (`spotaudit`, tool-validated)
148 points (Chloe 47, Emma 60, Camila 41). The player's own interaction ray (`ObjectsInteractor`: camera ray, 2.0 m, layer mask 131137) against a hair-tie-sized trigger on the Interactable layer riding with the point, from 8 radii x 24 angles of free standing/crouching positions (capsule fits, ground below), containers opened with the player's own interaction. 93 reachable as-is, 43 reachable once the blocking drawer/door is opened (spot-checked: the item rides with its drawer), **12 unreachable** (Emma 8, Camila 3, Chloe 1). After the fix: `freespots` total 148, marked 12, unreachable still free 0.

### Key remapping
| Test | Result |
|---|---|
| Settings > Controls upgraded in the pause menu path and the main menu (same SettingsView) | PASS, screenshots `controls_page`, `menu_controls` |
| Click Interact, press G: binding saved to `senjuwoo.msn2.bindings.json`; `Interact` action fires on G, not on E | PASS |
| Restart: saved bindings loaded, G still fires, E does not | PASS |
| HUD hint for Interact reads G | PASS (`texts G`) |
| Jump -> J: Space no longer jumps, J jumps (0.54 m rise) | PASS |
| Crouch -> J while Jump holds J: Jump swaps to Ctrl | PASS |
| Move wizard Y H N M: holding Y moves the player, holding W does not, arrow keys untouched | PASS |
| Reset all keys: defaults back, file removed, page text back to vanilla | PASS |
| Rebind in the main menu (detached GameInputs), Continue: real GameInputs has the binding | PASS |

Not tested: gamepad, other languages/layouts, physically typed keys (events were injected), 4:3 or small windows.

### Other
- NPC schedule teleports: warp log over 5 accelerated days (`warplog`): 18 warps, all Chloe's webcam FSM (2.4 m hop onto/off the bed); a forced schedule switch (`settime 11`) and a trap recall produced no warps (NPCs walked). Not reproduced, no change made.
- Gallery: no sex-scene gallery exists in MSN2 (static photos are `Common` and `CrossPromo` only); not a patchable bug.
- Regression: 10 s at the usual spot: 258.6 FPS avg (VSync 280 Hz), p99 7.1 ms, 1% low 140 FPS, 0 hitches over 50 ms, no errors or warnings in LogOutput.log; pack validator OK (1 pack, 5 jobs).

## 0.1.0 — 2026-10-11
| Test | Result | Evidence |
|---|---|---|
| BepInEx loads under Unity 6000.2.2 Mono | PASS | LogOutput.log: chainloader loads plugin; agent `ping` replies |
| Agent bridge (ping/stats/fps/profile/loop/screenshot/click/console/tp/npcs/traps) | PASS | JSON replies in BepInEx/MSN2/agent/out |
| HouseHud fix: exception spam | PASS | vanilla 4,725 exceptions in load+30 s (6,274 after +10 s); fixed 0 |
| HouseHud fix: FPS, High preset, fixed spot, 10 s | PASS | vanilla 151 avg / p99 10.7 ms / 1% low 93 → fixed 186 / 7.1 ms / 133 |
| Frame-rate cap fix | PASS | before: High 156, Medium 60, Low 60 fps. After: High 186, Medium 165, Low 278 (VSync 280 Hz) |
| Graphics settings applied to URP assets | PASS (applied) | `[gfx]` log line shows resolved values; visual A/B of each option not yet done |
| Interrupt timeout guard | APPLIED, not triggered | Harmony patch active; normal bucket-trap cycle on Chloe (toilet FSM → trapped → released, schedule resumed) unaffected |
| House room label (vanilla panel) | PASS | screenshots show "Chloe's House / Bathroom" and "Living Room" with 0 exceptions |
| Save/load with plugin | PASS (vanilla path) | `console save` → "Save slot 0 saved"; reload via Continue works |

Not checked: low-end hardware, Steam Deck, D3D12, long sessions (>15 min), every NPC FSM for interrupt handling.

## Expansion 0.1.0 — 2026-10-12
Input for UI tests is injected through the Unity Input System event queue (`agent key <Key>`), the same path as a physical keyboard. Objective tests drive the game's own code: `PhoneCameraController.MakeShot`, `StealableEntity.InteractAsync`, `HiddenCameraEntity.CompleteInstallation`, `TrapEntity` trigger path.

| Test | Result | Evidence |
|---|---|---|
| Pack loads, 0 errors; broken pack rejected with file/field message | PASS | log `[packs]`; duplicate-id case caught; CI validator rejects actor typo |
| Unlock → game notification "New job from The Collector" | PASS | screenshot (game NotificationsView) |
| Journal (J), accept (Enter), dialogue box, tracker | PASS | screenshots `mx_journal`, `mx_dialogue` |
| Photo objective (actor + house) via real phone shot | PASS | progress 0→1 |
| Hidden-camera bonus via install completion | PASS | `HC_Chloe_Webcam_1`, room ChloesHouse_WebRoom |
| Shadow bonus fails when NPC reaches Alert | PASS | `shadow:FAILED` after being seen |
| Turn-in step (main done, bonuses left) via J + Enter | PASS | notification + tracker "Ready to turn in"; status Completed |
| Rewards paid | PASS | HUD money $0 → $300; later +$625 |
| Activity + naked photo (Chloe in shower 11-12) | PASS | shower + naked done from one shot, bonus 3/3 |
| Souvenir spawn on theft spot, saved by vanilla, re-adopted after reload, removed when stolen | PASS | log `[souvenir] placed`; 0 placements after reload; scene count 1→0 after steal |
| Sidecar persistence across 3 restarts | PASS | `save00.msn2x.json` contents + `mx` after relaunch |
| Vanilla load with expansion DLL removed | PASS | Game scene reached, souvenir present as normal stealable, 0 exceptions |
| Trap hook | PASS | `[event] trap actor=Chloe trap=Bucket` |
| Interrupt guard does not break trap cycle | PASS | Clothes FSM → trapped → released → schedule resumed |
| sex / cum_on hooks | NOT TESTED | |
| Jobs 3-5 end to end | NOT TESTED | rooms/activities verified individually (Camila yoga = Exercise in gym) |

## 0.2.1
- Journal text after reload (runtime): before fix, Exit -> Continue gave fontAlive=false, bodyFont=null, screenshot = backdrop only (matches the report "no text just the backdrop after getting arrested"). After fix: log `[hud] font re-resolved`, fontAlive=true, journal fully rendered (screenshot). Arrest itself was not triggered; the arrest "Load" button uses the same scene reload (GameOverView -> LoadSceneWithLoaderAsync<GameInitState>).
- Real arrest (runtime, `mx arrest` -> Continue): game over screen showed tracker + dialogue over the popup (now hidden, rootActive=False). After Continue: sidecar loaded (5 missions), mission re-attached, journal text OK, progress kept (souvenir done). Arrest adds 3 game hours, so a running 4-hour bonus fails (vanilla behaviour, left as is).
- Key blocking (runtime): J toggles the journal in play; while the pause menu is open J is ignored; after resuming J works again. Text-box blocking (TMP_InputField focus) is code-verified only: the PC registration box exists only on a new game, not tested.
- Job 1 end to end (runtime): accept, souvenir steal, photo, hidden camera -> auto-complete, rewards 400 money / 175 subs match the pack (250+75+75, 150+25), nc02 unlocked.
- Log scan of the whole session: no exceptions from either plugin (2 vanilla OperationCanceledException from NPC move interrupts on alert).

## 0.3.0 — Lola replaces Camila (MSN2 Characters) — 2026-11-19
Method: game build 21130045, all three plugins installed with `tools/install.ps1`, agent bridge on. Test save is day 1 08:00, where vanilla keeps Camila inactive (her house opens later in the story), so tests activate her with `actor Camila activate` and drive her schedule with `fsm Camila <FSMID>` / `fsm Camila timetable` (the calls `TimeTableController` makes). Screenshots come from a temporary camera (`look <Actor> <yaw> <dist> <h> <fov> <size> <name> <bone>`); copies are kept locally in `backups/evidence/0.3.0/` (not in git: explicit renders, 14 MB). Evidence level: runtime-evidenced, owner sign-off NOT RUN.

| Task | Test | Result | Evidence |
|---|---|---|---|
| T01 | 3 plugins build; `MSN2 Characters 0.3.0` loads | PASS | build 0 warnings; LogOutput `Loading [MSN2 Characters 0.3.0]` |
| T02 | `msnm.py --selftest` round trip (3 verts, 1 shape, tangents, row-major bindpose) | PASS | `msnm selftest OK` |
| T03 | converter: 7 meshes, 0 unmapped bones, weight sum error ≤ 1.2e-7, manifest | PASS | body 69,675 verts / 14 slots / 110 shapes (4 aliases), hair 90,244, scalp 801, 4 outfits; merged toes take their counterpart's offset (6 cm toe collapse fixed); hair physics bones follow their nearest mapped ancestor; MSN1 default-on shapes baked (`Armature SkinBinding`, `hairClipFix`, shirt `fix`) |
| T04 | skin applies: 149/149 bones, 0 ambiguous, bindpose diff 0.0 vs the live mesh | PASS | `skin info`; `t04_lola_casual_front/back`, `t04_lola_face` |
| T05 | materials: Camila `Shader Graphs/BodyShader` clones with Lola's UDIM tiles (Repeat wrap, u 0..7), DXT5nm normals rebuilt as RGB, legwear overlay off (`_WearLegwear` 0 + transparent `_Legwear_*`), eyes/brows on URP Lit clones, hair on `Shader Graphs/Hair` with Lola's own float/colour values; EyeMoisture/Tear hidden | PASS with limit | `t05_camila_vanilla_front` vs `t04_*`; 0 `[skin]` errors. Limit: Lola's eyelash cards have no texture in MSN1, so lashes do not show |
| T06 | deformation: cook, rest (sit), yoga (floor), bath (naked, stepping into the tub), toilet, sleep (nightie), gardening, eat, player sex (legs-up pose) | PASS | `t06_contact1`, `t06_contact_bath`, `t06_sex_1_120`, `t06b_contact`: no holes or visible pinching at shoulders, knees, crotch; face shapes driven (`blend Camila` shows facs_* weights) |
| T06 | JCM port decision | NOT NEEDED | no visible pinching in the poses above; vanilla drives 58 `pJCM*` shapes Lola does not have (missing shapes are skipped, 0 errors) |
| T07 | clothes: `wear Camila Camila_Casual / Camila_Naked / Camila_Nightie`, sleep FSM changes outfit | PASS | log `[skin] garment Camila_Casual_* -> clothes/*.msnm`, `Camila_Nightie_Nightie -> clothes/nightie.msnm`; naked shows genitals (`t07_contact_naked`). `ShowDick` uses blendshape `facs`, which vanilla Camila's mesh does not have either (vanilla warning), so nothing to alias |
| T08 | name + portraits | PASS | `texts Camila` 0 hits, house HUD portrait name = "Lola"; Russian key `Камила` and English `Camila` both rewritten; Portrait, Portrait2 and 6 alert-level HUD portraits rendered by `portrait Camila` (`t08_portraits`, `t08_cond`); Expansion journal/tracker/notifications show "Lola" through `ActorNames` |
| T09 | voice | GATE NOT MET, Camila's voice kept | MSN2 voice per actor = `AIAlertController` seek-start/seek-end/alert clip arrays (`Camila_00..08`); MSN1's 1,082 clips are story dialogue lines from many speakers (no Lola alert/seek set), so no clean category map |
| T10 | FPS A/B Lola vs vanilla on screen (High, 8 s, interleaved ×2) | NOT CONCLUSIVE | another process held the GPU at 100 % during the session (13.6 fps in both conditions: Lola 14.3 / 10.6, vanilla 19.2 / 9.5). CPU skinning identical (0.09-0.13 ms both). Hair decimation not done (no measurable loss to act on). Texture memory estimate 248 MB |
| T10 | removal: Characters DLL deleted, Continue | PASS | Game scene reached, plugin not loaded, 0 exceptions in LogOutput/Player.log |

Load cost: the skin loads in 8.5-10.8 s while the main menu is open (worker-thread parse, one texture per frame).

## 0.4.0 — Cut neighbours — 2026-11-19
Method: same save (day 1, houses closed); houses opened with `house open CamilaHouse|EmmaHouse` (the call the OpenHouse letters make), time accelerated with `console timescale 4` (16×), FSM entries sampled from `npcs` every ~4 s, warps from `warplog`. Screenshots in `backups/evidence/0.4.0/` (local only).

| Task | Test | Result | Evidence |
|---|---|---|---|
| T12 | audit of ActorID/FSMID/ClothID/ClothingPackID/LetterID/StaticPhotoID/PerkID/ChallengeType/AchievementID | PASS | `CUT_CONTENT.md`; runtime dump `cutaudit` (`backups/evidence/0.4.0/cutaudit_0.4.0.json`) |
| T13 | why Yuka/Jamal/Peter are off | PASS (finding) | they are residents (`EmmaHouse: Emma,Peter,Yuka`, `CamilaHouse: Camila,Jamal`); `HouseOpenerController.OpenHouse` activates residents; opening the houses activated all three at once |
| T14 | Yuka: 2 accelerated days | PASS | entered Sleep, Toilet, Cook, Eat, HomeWork, GynChair, Masturbation, Lesbi_Emma (Bath at 23 not sampled); 0 exceptions from MSN2 code; warps only interaction snaps, none visible |
| T15 | Jamal, Peter: 2 accelerated days | PASS | Jamal 10 FSMs incl. Sex_Pillary and Sex_Bedroom_BJ; Peter 11 FSMs incl. Sex_Emma and GynChair; Emma Sex_Peter / Lesbi_Yuka and Camila Sex_Pillary / Sex_Bedroom_BJ entered Action State |
| T15 | couple scenes on screen | PASS (pillory), partial (others) | `t15_lola_jamal_pillory_270`: Lola (Camila skin) and Jamal in the pillory scene, aligned; Emma with partner on her bed; Yuka scenes not on screen within the 18 s window (FSM log above is the evidence) |
| T15 | switches | PASS | `Jamal = false`: Jamal off CamilaHouse residents, stays hidden when the house opens, Camila 15-17 / 21-23 become Rest_2 / Rest (log `[neighbours]`) |
| T15 | restored Yuka bunny suit | PASS | hour 20 `Yuka_Bunnysuit` (`t16_yuka_bunny`), hour 22 back to `Yuka_Maid`. The never-used asset clips slightly at the chest |
| T16 | `house-help` pack: validator | PASS | `OK: 2 pack(s), 8 job(s)` |
| T16 | jobs unlock with the houses, accept, photo hook recognises Yuka | PASS | hh01/hh02 Available after the houses opened, hh03 Locked outside 22-24; hh01 accepted; snap of Yuka completed the `naked` bonus |
| T16 | alert reaction of restored NPCs | PASS | Yuka switched to `FSM-Alert` after spotting the player (shadow bonus failed as designed) |
| T16 | full job turn-ins, traps and sleeping pills on the three | NOT RUN | vanilla systems keyed on `ActorID`/residents; not exercised one by one |

## 0.5.0 — MSN1 systems — 2026-11-20
Evidence level: **runtime-evidenced** (agent bridge, game build 21130045), not owner-confirmed. GPU free this time (2.1 / 16.4 GB used before launch), Lola skin on. Screenshots in `backups/evidence/0.5.0/` and the game's `BepInEx/MSN2/agent/shots/` (local only).

| System | Test | Result | Evidence |
|---|---|---|---|
| Sidecar schema 2 | load a schema-1 sidecar | PASS | log `sidecar schema 1 -> 2` (2026-11-19 run) |
| Statistics (K) | panel opens, counters render | PASS | panel text (2026-11-19 run) |
| Sex gallery (G) | `sex Chloe` → entry recorded | PASS | `sys info` gallery: Chloe, ChloeHouse_Bedroom_Bed, bed (Chloe's house, Bedroom), Times 1 |
| Gallery replay | `sys replay 0` restarts the scene through `SexController.StartSexAsync` | PASS | screenshot `replay050b.png`: scene running, sex HUD up, no police banner |
| Gallery replay safety | found: a police call already running carried into the replay (`replay050.png`, "The police have been called") | FIXED | replay now refuses while `PoliceController.CopsIsCalled` ("The police are on their way…") and a prefix on `CallCops` ignores calls while a replay runs |
| Souvenir altar | trophies on the player-room bookshelf | PASS | 8 trophies shown (2026-11-19 run) |
| Safe cracking | keypad on `HouseThree_Cabinet_Safe` (code 2802): `try 1234` → `0/1` (one digit misplaced, correct), `try 2802` → open | PASS | money 0 → 300, BucketTrap 0 → 1, safe door opened by the game's own interaction |
| Telescope | zoom limit next to the prop / away from it | PASS | `ZoomMax` 20 away, 4 at the window; prop visible through the window (`tele050b.png`) |
| Telescope rebuild | found: rebuilding while standing at it left the 4x zoom stuck | FIXED | `Build()` restores the normal zoom first |
| Rain noise | `sys noise 1` dry / raining | PASS | 1.0 → 0.6 |
| Rain visuals | found: drops drawn red (borrowed a red particle material), then too bright/thick near the lens | FIXED | material is now a clone of `Particles_WaterShower` with white texture/tint; dim additive colour; `maxParticleSize` 0.02. `rain050e.png` shows thin grey-blue streaks. Fog for a darker sky is set but has no visible effect (fog variants stripped from the build): known limitation |
| Rain audio | MSN1 rain loop | PASS | log `audio=56.1s` |
| Difficulty noise | `sys noise 1` Vanilla / Easy / Hard | PASS | 1.0 / 0.7 / 1.4 |
| Difficulty detection | `sys alerttime 5` (EyesSensor alert time of the 2 sensors in range) | PASS | Vanilla 2.586 / 3.495 s, Easy 3.695 / 4.993 s (= ÷0.7), Hard 1.847 / 2.496 s (= ÷1.4) |
| Difficulty police | `CopActorEntity.DetectionValueModifier` postfix ×0.7 / ×1.4 | CODE ONLY | not measured in a chase |
| Rain indoors | found by the owner: rain fell inside the player's house (the sub-zone check only covers the neighbours' houses) | FIXED | indoor test now also raycasts for a ceiling above the camera, and drops die on the first collider they hit (particle world collision, Medium). Player room: `Indoors: true`, no drops (`rain_in_player.png`, `rain_in_final.png`); street: `Indoors: false`, rain visible (`rain_final.png`) |
| Rain cost | FPS on the street, rain off/on, 3 interleaved pairs, 10 s each (1400 drops/s, 2500 max, collision Medium) | PASS | mean 164.7 → 163.1 avg FPS (−1 %, within noise). The first version (2000/s, 4000 max) cost ~5.5 %; collision quality Low was worse and noisier |
| Rain audio | rain loop routed through the game's own mixer | PASS | log: `[rain] audio group Ambient (groups: SFX, UI, Ambient, Voice, Music)`, so the game's ambient volume slider and pause muting apply |
| Rain material | 3 rain spells in one session | PASS | one `[rain] drop material` line for 3 `[rain] starts`: the drop material is built once and reused (it was cloned per spell before) |
| Leak check | 20 rain on/off + K/G panel toggles, then 48 in-game hours (addhours + calm) | PASS | 242.3 → 245.6 → 240.9 → 238.0 avg FPS (`fps-isolation.json`), no growth |
| Regression | quiet config (VerboseLog off), 14 min, 17 loops of addhours 2 / calm / rain toggle / K and G panels | PASS | `regression.json`: 0 BepInEx errors or warnings, 0 "failed to apply", all 3 plugins loaded. Player.log: 13 `OperationCanceledException` from the game's own AI move tasks (`FsmAiHelpers.MoveToPositionAsync`) when a time skip switches the NPC timetable; no MSN2 frames. The last FPS sample (136) was a one-off; the leak check above does not reproduce it |

## 0.5.1 — SleepingEyes, SexPartnerNoPanic — 2026-12-10
Evidence level: **runtime-evidenced** (agent bridge, game build 21130045), not owner-confirmed. Day-1 save. Round 2 autosaved during the sex test: save00.dat restored from the launch backup (hash 6279B752823E again); the sidecar and 4 photos written by the test were moved to `backups/saves/test-modified-20261210/`. settings.dat unchanged.

### Diagnosis (asset audit, UnityPy on the main bundle `839cebfd…bundle`)
Unity binds clip curves by the renderer's path under the Animator (CRC32 of the path). The girls' face/body renderer is `Catara Mesh.001` (SK_Chloe, SK_Asian_Girl, SK_Black_Girl, SK_Fitness_Girl). `AC-AiActor` clips whose `facs_*` curves (incl. `facs_cbs_EyeBlinkLeft/Right_div2`) point elsewhere:
| SMR path in the clip | Clips | Effect on the girls |
|---|---|---|
| `Catara Mesh.001` | 66 clips (Idle, Walk, `Lying_Lying` sleep loop: blink const 100, sex scenes…) | correct |
| `Catara Mesh.002` | `Lying_Idle_to_Lying` (blink 0 → 100), `Lying_Lying_to_Idle` (100 → 0), `Sit_Front_Sitting_to_Idle` | face curves bind to nothing: eyes open while lying down, snap shut at the loop, snap open on getting up |
| `Catara Mesh` | 18 clips (Burpee*, Bycicle_Crunch*, Jumping_Jacks*, Lesbian_Female_B(_Wait), a Missionary_Female/Cum variant, TakingShower_to_Idle, TakingToilet, Terrified, Undressing…) | same misnaming: the clips' facial expressions (mouth, brows, cheeks, blink shapes) never play and the face stays neutral; the eyelid bones still animate, so the eyes look normal (not part of the fix's default) |
| `Genesis 8.1 Male Mesh` | male clips (`Male_Sleep*`, `*_Male`, Alex_rig_*) | correct for the men (`Use Bed Male ActionFSM`) |
Girls sleep through `Use Bed ActionFSM`: `Lying_Idle_to_Lying` → `Lying_Lying` → `Lying_Lying_to_Idle` (all write-defaults states).

### Fix and A/B (`faceplay <Actor> <state> [s] [off] [hold]`, Chloe on screen, `facs_cbs_EyeBlinkLeft_div2` on her body, sampled at end of frame)
| Check | Result |
|---|---|
| Stand-ins attached | PASS: Chloe, Emma, Camila, Yuka (1 each, 92 `facs_*` pairs); Peter and the police officer skipped (male rig / no body) |
| Lying down, fix off (vanilla) | eyes stay open: stand-in follows the clip (blink, then 36 → 56 → 94 → 100) while the face stays at 0.0 the whole clip |
| Lying down, fix on | PASS: face = stand-in at every sample (85 blink, 29 → 47 → 83 → 100, held at 100) |
| Sleep loop `Lying_Lying` | PASS unchanged: face 100 (vanilla path), stand-in 0, nothing added |
| Getting up, fix off | face 86 → 0 the moment the clip takes over while the clip's curve still opens/blinks (37, 21.6, 3.7) |
| Getting up, fix on | PASS: face = stand-in (18, 81, 93 blinks, then 0) |
| Other clips (Idle, Undressing, Terrified, Dildo_Jerking, Walk) | PASS: stand-in 0, face untouched |
| AI after `hold` | PASS: Chloe resumed her schedule (WebCam FSM) |
| Log | PASS: `[fix] SleepingEyes active`, 0 errors/exceptions from mod code (only the existing missing `rain_medium.wav` warning: the dev install has no `data/`) |
Not run (round 1): a full night through the schedule (FSM-driven bed visit), the Lola skin on Camila (her house is closed on day 1), FPS cost (the relay reads/writes 92 weights per visible girl per frame; skipped while her body is off screen), the `Catara Mesh` alias.

### Round 2: eyes held closed while asleep (owner: "all animations while in a sleeping state should have their eyes closed")
Asleep = `Data.InteractType == Sleep` (set by `LayOnBed`, cleared by `StandUpFromBed`; `SexController.StartSexAsync` keeps it, the ActorSleeping challenge reads it). The sex clips key the eyes open (`Catara Mesh.001`, correct path), so the girl woke visually during sex with a sleeping girl. `ActorFace` now holds blink L/R at 100 and EyesWide L/R at 0 while asleep, except during the lie-down / get-up states (they animate the eyes themselves via the stand-in). Driven through the game's own code: `fsm Chloe Chloe_Sleep`, `timetable Chloe off`, then `sex` on her in bed.
| Check | Result |
|---|---|
| Bed visit (`Chloe_Sleep` FSM → `Use Bed ActionFSM`) | PASS: walk → `Lying_Idle_to_Lying` (interact Sleep, phase Asleep, eyes follow the clip's close) → `Lying_Lying` (holding, face 100) |
| Sex while asleep, fix on | PASS: `Missionary_Female` and `Missionary_Cum_Female` face 100 at every sample; interact stays Sleep, phase Asleep; sex ended normally and she went back to `Lying_Lying` |
| Sex while asleep, fix off (`facefix Chloe off`, vanilla) | eyes open: face 0 in all 32 `Missionary_Female` samples and in `Missionary_Cum_Female`; `Lying_Lying` 100 |
| Waking (`timetable Chloe on`) | PASS: `Lying_Lying_to_Idle` → phase Waking, hold released, face follows the clip's opening (81, 35, 77, 64, 0 with blinks), then interact None, phase Awake |
| Awake girls | PASS: after waking (interact None, phase Awake) `holding` false and the face follows her clips; round-1 awake clips need no re-run (the hold only runs under the Sleep interact) |
| Log | PASS: 0 errors/warnings from mod code (only the existing `rain_medium.wav` warning) |
Round 2 was wrong in what it measured: the face shape was 100 but the eyelid bones were still open (round 3). Not run: FPS cost, the `Catara Mesh` alias (18 clips that lose their facial expression, not their eyes; owner asked for sleep only, left off).

### Round 3: eyelid bones (owner, 2026-12-10: "The eyes are still open during chloe's animations")
Round 2 measured only `facs_cbs_EyeBlink*`, and that shape is just the corrective. The eyelids are closed by **bones**: every girl clip (`Lying_Lying`, `Missionary_Female`, `Missionary_Cum_Female`, `Idle`, …) keys Transform curves on 16 eyelid bones (`eyelidUpper/UpperInner/UpperOuter/Inner/Outer/Lower/LowerInner/LowerOuter.L/R`) plus `eye.L/R` under `Head` (`eyelid_bones.py`). The sex clips key them open, so round 2's shape hold left the eyes visibly open.
Fix: `ActorFace` records her sleeping eye pose (those 18 bones' local position/rotation + every `facs_*Eye*` shape) while `Lying_Lying` plays without a transition, and writes it back after the Animator while she is asleep in any other state (lie-down/get-up excluded). The girls' Animators use `CullUpdateTransforms`, so off screen a sleeping girl with no recorded pose is switched to `AlwaysAnimate` for one frame to record it, then restored. The bone pose is also shared by bone name between girls (the clip keys absolute local values, not retargeted).
| Check (user's day-34 save, `faces` sample: clip, phase, `holding`, `eyelidUpper.L` local euler) | Result |
|---|---|
| Owner watching the game window during the Chloe sex test (fix on) | PASS: owner confirmed the eyes stayed closed |
| Chloe `Lying_Lying`, game screenshot from beside the bed | eyes closed (vanilla clip); `eyelidUpper.L` (53.8, 180.0, 182.5) |
| Chloe nightly sleep, sex | PASS: `Missionary_Female` / `Missionary_Cum_Female` holding, lid = sleep pose; back to `Lying_Lying` after |
| Chloe sleeping pill (`Chloe_Sleepy` → "Chloe Sleep from pills") | PASS: same bed scene, Sleep/Asleep; sex holding, lid = sleep pose |
| Emma nightly sleep, put to bed off screen (player in own house) | PASS: pose recorded while not visible, culling back to `CullUpdateTransforms`; sex holding, lid = sleep pose |
| Camila (Lola skin) | PASS: owner confirmed in game (2026-12-11). Agent run reached the loop (Sleep/Asleep, pose recorded); its `sex Camila` did not start after the game saved and reloaded the scene at 00:21 |
| Yuka | PASS: owner confirmed in game (2026-12-11) |
| Coverage audit (`sleep_graphs.py`, all 92 bundles) | Every sleep scene is one graph: `<Girl>-FSM-01-Sleep` and `<Girl> Sleep from pills` (Chloe, Emma, Camila, Yuka) each nest one FSM; the only graph with the girls' bed clips is `Use Bed ActionFSM` (`Lying_*`). Peter/Jamal nest `Use Bed Male ActionFSM` (`Male_Sleep*`, male mesh path, eyes close in vanilla) |
Dead end, recorded: renders from a new or borrowed Camera with characters moved to a spare layer (`faceshot`) never drew the girls' bodies (hair and earrings only); the URP renderer filters layers. The command was removed; use the game's `screenshot` with the player placed by `tp`.
Save: the game autosaved during the session (00:21). save00.dat + sidecar restored to the pre-test copy (`backups/saves/pre-eyelid-test-20261210-235649`, save00 8B4EFCB9A509); the 00:22 state is kept in `backups/saves/after-eyelid-test-20261211-0022`.

### SexPartnerNoPanic (owner, 2026-12-11: an alert mid-scene leaves the player stuck in the sex animation for good)
Diagnosis (decompiled `SexController`, `AIAlertController`): `StartSexAsync` pauses the partner's behaviour graph and her `NoiseReceiver`, not her `EyesSensor` or the rest of `AIAlertController`. Her eyes (the player is right in front of her), a touch (`AlertOnTouch`) or noise reach `StartAlertState` → `InterruptAsync` (8 s cap, `NpcInterruptTimeout`) → `FSM-Alert` (Terrified). Finishing calls `EndSexAsync(true)`: `SexStarted(false)` closes the sex UI and its exit button, then `EndSexAnimations` sets "Cum" and awaits her `OnAnimationClipFinished` with no timeout. She is no longer in a sex state, so it never comes: `IsInSex` stays true even after `CalmAllNPCs`.
Fix (owner's choice: stop the panic rather than end the scene): `StartAlertState` / `NoiseAlertChanged` are skipped for the partner from `StartSexAsync` until the scene has ended, her `EyesSensor` is paused for the scene and reset + restored afterwards. Backstop: the cum wait also ends when her graph is switched anyway, or after 10 s (longest cum clip `Pillary_Cum_*` 4 s, `clip_lengths.py`).
Test: Chloe asleep (`timetable Chloe off`, sleep FSM, `Lying_Lying`), `sexbegin Chloe`, `panic Chloe [touch]` 2 s in, samples for 12 s, `sexfinish` (`/tmp/panictest2.sh`).
| Check | Result |
|---|---|
| Vanilla (`SexPartnerNoPanic=false`), `panic Chloe` | REPRODUCED: alert → `FSM-Alert` / `Terrified` within ~6 s; `sexfinish` hits 5, progress 1.0, `inSex` still true after 25 s (stuck) |
| Fix on, `panic Chloe` (eyes path) | PASS: alert ignored (stays Calm, log "alert on Chloe ignored during the sex scene"), she stays in `Missionary_Female` in her sleep FSM; scene ended 1.6 s after finishing, back to `Lying_Lying`, shield released |
| Fix on, `panic Chloe touch` (`AlertOnTouch`) | PASS: same |
| After the scene, `panic Chloe` | PASS: Alert → `FSM-Alert`; alerts work again (calmed afterwards) |
| Backstop: `faceplay Chloe Terrified 1.5` mid-scene, then `sexfinish` | PASS: scene ended after 9.6 s, warning "Chloe cum animation did not finish in 10s; ending the scene anyway" |
| Log | PASS: 0 errors/exceptions from mod code |
Not run: the exit-button path with the shield on, awake partners (aphrodisiac), trap sex scenes, an alert from the real police arriving.
Save: save00.dat + sidecar restored to the owner's 00:48 save (`backups/saves/pre-panic-test-20261211-010000`, save00 9e65c4de2074); the test state is kept in `backups/saves/after-panic-test-20261211`. Config back to AgentBridge=false, SexPartnerNoPanic=true.
