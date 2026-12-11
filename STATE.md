# STATE — MSN2 Community Patch + Expansion

Active snapshot: `MSN2 Expansion 0.5.1` (CURRENT.txt, in progress). Updated 2026-12-11. Project map: MAP.md. Plan: PLAN.md (0.3.0 -> 0.5.0; the 0.2.2 plan is archived in `MSN2 Expansion 0.2.2/PLAN-0.2.2.md`).

**NEXT ACTION: 0.5.1 is the owner's bug-fix round (SleepingEyes, SexPartnerNoPanic done; snapshot ready to commit). Ask the owner to confirm SexPartnerNoPanic in game; more changes may follow. Release steps (MAP.md) not started.**

## 0.5.1 (in progress, 2026-12-10)
- Snapshot `MSN2 Expansion 0.5.1` copied from the tracked 0.5.0 files; versions bumped (3 csproj + 3 Plugin constants); shipped readme headers fixed.
- Patch fix `SleepingEyes` (`Fixes/FaceCurveFix.cs`): girls' eyes close while lying down / open while getting up, and stay closed in every animation while asleep (nightly sleep and sleeping pills; sex included). Owner confirmed in game on Chloe, Yuka and Camila (Lola skin). Agent-checked: Chloe sleep + pill, Emma (asleep off screen). Not yet: FPS cost, the optional `Catara Mesh` alias (18 clips that lose their facial expression, not their eyes; left off).
- Patch fix `SexPartnerNoPanic` (`Fixes/SexPanicFix.cs`): the partner cannot be alerted from `StartSexAsync` until the scene ends (eyes paused like her hearing, reset afterwards); the cum wait ends after 10 s at most. Vanilla stuck reproduced on Chloe; fix verified with eye and touch alerts, alerts work after the scene, backstop ends a broken finish in 9.6 s. Not run: exit-button path, awake partners, trap sex scenes, a real police alert. Owner not yet asked to confirm in game.
- Lessons: the girls' eyelids are bones; a blink-shape weight of 100 does not mean closed eyes. Check the eyelid bones (`faces` shows `lidL`) or the game's `screenshot` (player placed with `tp`). New/borrowed cameras do not draw the girls' bodies (removed `faceshot` attempt).
- Test hygiene: `sex` and long test runs autosave. Round 2 changed save00.dat and wrote `save00.msn2x.json` + 4 photos (restored; copies in `backups/saves/test-modified-20261210/`). Round 3 autosaved at 00:21: save00 + sidecar restored from `backups/saves/pre-eyelid-test-20261210-235649` (the owner's own 23:50 save), the 00:22 state kept in `backups/saves/after-eyelid-test-20261211-0022`. Panic tests: save00 + sidecar restored from `backups/saves/pre-panic-test-20261211-010000` (the owner's 00:48 save), test state kept in `backups/saves/after-panic-test-20261211`. Back up the save before testing; `timetable <Actor> off` keeps the schedule from waking her.
- Build without `vendor/`: `dotnet build ... -p:GameDir=<game> -p:BepInExCore=<game>\BepInEx\core` (tools/build.ps1 and install.ps1 expect `vendor/BepInEx_5.4.23.5`, lost in the 2026-11-19 recovery).
- Game folder: 0.5.1 build installed (2026-12-11, from the snapshot with every `.cs` file CRLF like a checkout: Patch 42b630d490f7, Characters 60c0f25a0267, Expansion 53d9e509353e; 0 warnings; main-menu load clean, both new fixes logged active) with quiet config (AgentBridge/VerboseLog false, SleepingEyes and SexPartnerNoPanic on); the 0.5.0 DLLs + configs are backed up outside the repo (path in `STATE.local.md`). save00/settings.dat identical to the launch backups.
- Asset tooling (outside the repo, not tracked): ilspycmd 8.2, Python 3.12 + UnityPy 1.25.4, scripts `scan_clips.py`, `eval_clip.py` (decodes streamed/dense/constant curves), `smr_paths.py`, `survey_face_paths.py`, `crack_path.py`. Key lesson: key UnityPy objects by (file, path_id): path IDs collide across the CAB files inside one bundle.

**Previous next action (still open): Lola polish (hair dithering, dark eye area, halve texture VRAM ~250 MB), House Help pack turn-ins/traps/pills, measure the police difficulty multiplier in game.**

## Docs pass (2026-11-26, no release)
- README rewritten (cover, badges, install/uninstall, keys/config tables, build, how it works); `docs/presentation/` hero, social preview and a terminal shot from a real run (packs validator OK 2 packs / 8 jobs; `package.ps1` on a clean `git archive` of 0.5.0 builds all three plugins, 0 warnings / 0 errors, three zips). Social preview must be uploaded by hand (Settings > General).
- Fresh-export rebuild: Patch and Characters DLLs byte-identical to the v0.5.0 assets; Expansion DLL differs: `git ls-files --eol` on `src/MSN2Expansion` shows working-tree endings 6 crlf / 7 lf / 5 mixed while a checkout gives CRLF (`.gitattributes`), so the embedded PDB source checksums differ. Real `dist/0.5.0` zip hashes still match the values below; snapshot `bin/` untouched. Behaviour is the same; next release should build from a clean checkout.
- Stale headers in shipped readmes: `docs/release/CommunityPatch-README.txt:1` and `Characters-README.txt:1` say 0.4.0 inside the 0.5.0 zips. Fix in the next release.
- Public-text cleanup: drive-letter game paths removed from README and MAP.md; the 2026-10-13 recovery notes moved to gitignored `STATE.local.md`.

## 0.5.0 (2026-11-20)
- Expansion Systems/: sex gallery + replay (G), statistics (K), souvenir altar, telescope, safe cracking, rain, difficulty presets; sidecar schema 2. All verified in game (`MSN2 Expansion 0.5.0/TEST_RESULTS.md`, evidence `backups/evidence/0.5.0/`).
- Fixes from testing: rain indoors (owner report; ceiling raycast + particle collision), rain colour/size, rain audio on the Ambient mixer group, drop material reused, telescope zoom reset, replay vs police.
- Regression: 14-min quiet session 0 errors; leak check 242 -> 238 FPS after 20 toggles + 48 h.
- Released: https://github.com/SenjuWoo/MSN2-CommunityPatch/releases/tag/v0.5.0 (tag @ 8d27a6f; validate, packs, CodeQL x4 green; alerts 0/0/0). Assets sha256 (downloaded = dist): CommunityPatch 3EE054036F173ED344A4914A8077F6A677BA562C1AC7A60AEDFE962D7EA19AA4, Expansion 780B532B05E9DD55C030B7461D28CF954217B2B6CD5371654193BEE9DB98729B, Characters 6A3E44EB7AF662558A1D5F6C3E7B816D5D42EBC771C3276729686183E723065E. Game folder: quiet 0.5.0 install (AgentBridge/VerboseLog false), save00 identical (41D0F527D623), settings.dat restored, no sidecar.

## 0.4.0 released (2026-11-19)
- https://github.com/SenjuWoo/MSN2-CommunityPatch/releases/tag/v0.4.0 (tag @ 47458eb; validate + CodeQL green; alerts 0/0/0). Assets sha256 (downloaded = dist): CommunityPatch 8E5BA774CBDCDB8D8FD1E276A4884075012ED8D06D8A2B2BD3DD4947043EC45C, Expansion AD0473DADD7DCD758A905FE308AC632AC39B93DC5B63FC1274F9B34D14EC93E7, Characters 951423F06DC538FF4344F35473E5D53DC45E591E9820D62F9444FEB0DCE147BD. Quiet install; save00 identical; settings.dat restored.
- T12-T16 done: CUT_CONTENT.md; Yuka/Jamal/Peter are live house residents (not cut); switches + Yuka bunny suit + house-help pack. Evidence `backups/evidence/0.4.0/`.

## 0.3.0 released (2026-11-19)
- https://github.com/SenjuWoo/MSN2-CommunityPatch/releases/tag/v0.3.0 (tag @ 5136fd3; validate + CodeQL green; alerts 0/0/0). Assets sha256: CommunityPatch 10A2884F87F4098E3C9014F145DB2213CC18758C74C22C196E1AB1B91FAA2788, Expansion 78634C8253F282B38A2BA85A60279210CFFF88055CF285F2E3D3ED90C2A694E1, Characters E65FB686C6E6092622C875F1AD445F4AFFCE70E657AD57BC8BA6388978FAAD10 (downloaded = dist). DLLs 9584bba1 / d03de8da / 8c7ec1e9 (fresh clone identical). Game folder: quiet install of 0.3.0; save00 byte-identical to session start, settings.dat restored.
- T01-T10 done (PLAN.md rows + TEST_RESULTS.md 0.3.0). New plugin `MSN2Characters`; skin `lola` generated in `MSN2 Expansion 0.3.0/skins/lola/` (gitignored except skin.json; cache `.build/`). dist/0.3.0 holds 3 zips (Characters 92 MB).
- Test notes: the test save is day 1, where vanilla keeps Camila/Emma (and the cut NPCs) inactive; `actor <X> activate` + `fsm <X> timetable` drives them. `sex Camila` fails on her own beds at day 1 (NRE in SexController.StartSexAsync); `sex Camila 5` (Chloe's bed index from `beds`) works but leaves her in place. FPS numbers from that session are unusable (GPU busy with another process).
- Evidence screenshots: `backups/evidence/0.3.0/` (local only).
- Save backup for this session: `backups/saves/20261119-session-0.3.0-start` (save00 41D0F527..., settings 9BF3B481...).

## 0.3.0 planning recon (in progress, 2026-11-19)
- Tools: UnityPy 1.25.4 in `vendor/pyenv`. Scripts: `research/scripts/index_bundles.py` (done), `research/scripts/dump_actor.py` (crashes in UnityPyBoost native typetree reader: set `UnityPy.helpers.TypeTreeHelper.read_typetree_boost = None` and parse only GameObject/Transform/SkinnedMeshRenderer, skip MonoBehaviours). AssetRipper GUI and ilspycmd from the local reverse-engineering toolbox (paths in `STATE.local.md`). Unity editor installed: 6000.6.8f1 only (game is 6000.2.2f1).
- MSN2 cut content (index `research/msn2_index.json`): ActorID has Jamal, Peter, Yuka beyond the 4 live girls. All three still ship in main bundle `839cebfd…bundle` (2.4 GB): `YukaAI Variant` (pid 7976), `JamalAI  Variant` (21244), `PeterAI Variant` (3475), plus `CamilaAI Variant` (5835); per-actor FSM graphs (sleep/eat/bath/toilet/homework/clothes/sex), TimeTable SOs, DataSOs, ClothesSOs, 9 voice clips each (Jamal/Peter), clothes prefabs in own bundles (Yuka Maid/Bunnysuit/Underwear, Jamal/Peter Casual/Underwear), Yuka spawn zones in Emma's house (servant room, corridor, laundry). Couple scenes in data: Emma_Sex_Peter, Emma_Lesbi_Yuka, Jamal_Sex_Pillary/Bedroom_BJ, Yuka masturbation, GynChair (Peter, Yuka). Letters enum has a full story set (Government/Club/Mom, endings Police/Club/True). Still unknown: whether the variants carry body meshes (next: dump hierarchy).
- Characters are Daz3D (namespace `Daz3D`, `ActorMeshRenderer`); MSN1 likely Daz too → bone-name match may make a mesh swap onto Camila's rig feasible (verify).
- MSN1 (decompiled to `research/msn1/decompiled`, 505 files; asset index running → `research/msn1_index.json`): girls **LOLA**, **NATALI** (males TUCKER, MARK, plus CAT). Systems: Althar/souvenirs, Safe (+view), Lockpicking, Telescope, Weather (RainMaker), Bar minigame, Window opener, Mounting, Statistics, Sex gallery + static gallery, Difficulty levels, Missions/briefing/quest panel, outfits (Casual, Nude, NudeTowel, Topless, Swimsuit, Naked_Blindfold, Leopardish, Topless_transp_panties), DynamicBone, PINK_DILDO items.
- Owner decision needed: Camila → Lola or Natali (show portraits extracted from MSN1 first).

## Recovery 2026-11-19 (third: local workspace lost)
- Found: the owner folder held only the two extracted v0.2.1 release zips (sha256-identical to the GitHub assets). git checkout, `research/`, `vendor/`, `backups/`, `dist/` were gone; the game folder was vanilla (files re-downloaded 2026-10-27, buildid still 21130045, no BepInEx).
- Done by the planner: `git init` + fetch + `checkout -B main origin/main` in place (main @ f722dfe). Baseline: packs validator PASS, build of both plugins PASS (0 warnings), CI on f722dfe green, alerts 0/0/0. Runtime smoke NOT RUN (PLAN.md T03).
- Lost for good: decompiled code (regenerate, T02), dev config backups, save backups, RECOVERED_BRIEF.md text (scope survives in "Scope" below).

## Scope (recovered 2026-10-12 after chat loss; original brief in research/RECOVERED_BRIEF.md)
Goal: a huge expansion for My Sexy Neighbour 2. Phase 1 = official patch for performance + bugs (Community Patch). Phase 2 = bring missing My Sexy Neighbor 1 content to MSN2 (Expansion). Runtime-only BepInEx/Harmony; no game files edited; no Unity Editor/MCP (editor 2022.3 ≠ game 6000.2.2).
- Phase 1: 0.1.0 shipped perf + freeze fixes. 0.2.0 (released 2026-10-13) adds the wardrobe fling fix, unreachable theft spots, key remapping. Not reproduced / not a bug: NPC schedule teleports, gallery sex scenes (see MODDING_PLAN.md).
- Phase 2: 0.1.0 shipped job framework + Neighbourhood Classics. Next (owner's pick, in this order): souvenir shelf, telescope, safe cracking, weather/rain (0.3.0); then more packs.
- Resume rule: verify against `git status`, the release assets and `BepInEx/LogOutput.log` before trusting this file.

## Done
- **0.2.2 released 2026-11-19:** https://github.com/SenjuWoo/MSN2-CommunityPatch/releases/tag/v0.2.2 (tag @ 663df4f; validate/packs + CodeQL actions/csharp/javascript green on that SHA; open alerts Dependabot 0, code scanning 0, secret scanning 0; downloaded assets byte-identical to dist/0.2.2: CommunityPatch sha256 37018FFB9D78CF43C22CF0ADF1EC5144B5F5F7C6CD48298BE2C68DE026C3B03F, Expansion 9EC44213AFF98B73A1F68FDD9D0025F4098D94772E4BB7395A9FEFB722115D4D; plugin DLLs E655A4B3... / 6AE21C34..., a fresh clone of 663df4f builds the same bytes). Content: AnimatorCulling default on, SmallObjectShadows default off, cum_on counted once per finish, test gaps closed (TEST_RESULTS.md 0.2.2). Push note: GitHub printed 'Required status check "packs" is expected' (owner bypass on main); the check then passed on that SHA.
- Game folder holds the 0.2.2 release install with quiet defaults (cfg files regenerated: AgentBridge off, VerboseLog off, PlayerLoopTiming off, VSync on, AnimatorCulling on); release smoke without agent: both plugins load 0.2.2, 0 warnings/errors, clean exit. Dev config with the [Performance] keys: backups/devcfg.
- User data: save00.dat byte-identical to backups/saves/20261119-014624-session-start (41D0F527...); settings.dat restored from it; no expansion sidecar left behind.
- **0.2.1 released:** https://github.com/SenjuWoo/MSN2-CommunityPatch/releases/tag/v0.2.1 (main @ 98e1793; CI validate + CodeQL green; alerts 0/0/0; downloaded asset bytes match dist: CommunityPatch sha256 9BA3D5FA…CF1F8, Expansion 9B051B1C…CDB3). Fixes: journal font after reload, key blocking while typing/paused, HUD off caught screen.
- 0.1.0 released: https://github.com/SenjuWoo/MSN2-CommunityPatch/releases/tag/v0.1.0 (tag @ 09ecaf1, CI validate + CodeQL green). Frozen copy: `MSN2 Expansion 0.1.0`.
- **0.2.0 released:** https://github.com/SenjuWoo/MSN2-CommunityPatch/releases/tag/v0.2.0 (main @ 18b2ebd; CI validate + CodeQL green; open alerts 0/0/0; downloaded asset bytes match dist: CommunityPatch sha256 0DE569ED…8E30C, Expansion 1ECD5041…D35CF). `gh` works as SenjuWoo (`gh api user -q .login`); keyring label "ShugokiFable" is a label only.
- 0.2.0 runtime-tested (TEST_RESULTS.md). Release smoke test (no agent, quiet config): both plugins load 0.2.0, no warnings, game closes cleanly.
- Game folder holds the 0.2.0 release install with quiet defaults (AgentBridge off, VerboseLog off). Dev config backup: backups/devcfg (restore it, or set `AgentBridge = true`, before using tools/agent.ps1).
- User data untouched: save00.dat byte-identical to the original; settings.dat restored to its session-start state (backups/saves/20261012-204323).

## Next
- Owner decides the next scope (0.3.0 MSN1 systems in the owner's order: souvenir shelf, telescope, safe cracking, weather/rain; then more packs).
- Steam triage: paste threads newer than 2026-10-13 (hub needs login).
- Not measurable here: low-end GPU / Steam Deck / D3D12 (SmallObjectShadows might help GPU-bound PCs), physical gamepad, non-English layouts, owner hands-on of Controls.
- Arrest keeps job progress while vanilla resets entities (cams/items): owner's call.

## Dev notes
- Dev config in the game folder is quiet by default now; `relaunch.ps1 -Config @{ AgentBridge='true'; VerboseLog='true' }` switches it on for a session (edits every senjuwoo.msn2.*.cfg that has the key).
- `tools/focus.ps1` brings the game window to the foreground; injected keys (`agent key`, `hold`, `actiontest`, `jumpkey`) are ignored while the game is unfocused.
- Agent (0.2.2 adds `perf [s]`, `perfscan [size]`, `cfg <Section> <Key> [value]`, `offscreen <oc|hide> <i>`, `pad <Map/Action> <control>`, `sex <Actor>`, `fap <Actor> [dist] [pitch] [capsule]`, `calm [Actor]`, `addhours <n>`, `cam <House> [Room]`): `mx`, `snap <Actor>`, `steal`, `cam`, `key <Key>`, `npcs`, `traps`, `tp`, `fps`, `loop`, `profile`, `screenshot`, `ui`, `click <label>`, `settings` (open Settings), `texts <exact text>`, `rects <path suffix>`, `bindings`, `actiontest <Map/Action> <Key..>`, `jumpkey <Key>`, `looking`, `doors`, `doorprobe <i> <closeon|open1|open2|oc_open|oc_closeon>`, `hideprobe [i]`, `lag <ms>`, `stealaudit [i]`, `spotaudit [House] [ids]`, `opennear <i> [r] [name]`, `faceitem <i> [any]`, `facepos x y z`, `nearby <i>`, `freespots`, `warplog start|dump|clear`, `noise x y z [vol]`, `hold <Key> <s>`.
- Game time: 1 game minute = 1 real second at timescale 1, but `GameTimeController` multiplies by Time.timeScale twice, so `console timescale N` runs the clock at N² speed.
- Test runs read the user's save00 slot but never save it; launch.ps1 still backs up `*.dat` to backups/saves/<timestamp>. Restore settings.dat from the first backup of a session when done.
- Use the agent bridge for input and screenshots in tests.
- WindowsApps `python3` alias hangs; use node.
- Machine/session notes (2026-10-13 recovery, local evidence list) live in gitignored `STATE.local.md`.
