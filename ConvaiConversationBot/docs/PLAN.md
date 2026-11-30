# PLAN — Dolfus Damp dinner sim

Milestone plan for Claude Code. Source of truth for goals, architecture and the current blocker is `HANDOFF.md`; code rules are in `CLAUDE.md` and `docs/ARCHITECTURE.md`. If this plan and `HANDOFF.md` disagree about facts, `HANDOFF.md` wins; update both.

## Where we stopped (2026-11-30)

**Branches** (each builds on the one before, all pushed except the last commit noted below):
`main` → `milestone-0-housekeeping` (dinner room, lip-sync fix) → `convai-sdk-5` (Convai SDK 5.0.0) → `wizard-props` (wizard props, elbow skin masks, Gaze). Work continues on `wizard-props`. Its last commit (Gaze, `a884e61`) and the plan update after it are **not pushed yet**.

**After pulling `convai-sdk-5` or later:** install Git LFS before pulling, and restart Unity once (the old `livekit_ffi.dll` stays locked until then).

**Next, in order:**
1. **Gaze + lip-sync live check** ([human], 1 interaction): one spoken turn. The mouth still matches the speech, and Dolfus keeps blinking and looking at the player while he talks. Then push `wizard-props`.
2. **Rotate the Convai API key** ([human], dashboard) and untrack `ConvaiSettings.asset` (Milestone 0). Do this before the repo is shared or handed in.
3. **End-to-end test with the FER and SER servers** ([human], 2–3 interactions). SDK 5.0.0 changed `PushToTalkSignal` (now `ConvaiManager.Audio.OnMicMuteChanged`) and `EmotionTimingLogger` (now `OnSpokenLine`). Neither has been run with the Python servers yet. Also closes the 7a re-check, and shows whether the Editor freezes are gone on 5.0.0.
4. **Pilot readiness** (only if a pilot is run): consent screen before "Start conversation" and a note on what is logged (Milestone 7).
5. **Merge and document:** merge the branches into `main` (the user opens the pull requests) and write a short README: Git LFS, Unity restart, start the servers, hold T.

Skipped for this mini project: Dolfus's forgotten gift, talking gestures, flickering firelight, Marcus's re-export (the skin masks hide the poke-through).

## How to use this file

- Work **one milestone at a time, in order**. Do not start the next until the "Done when" check passes. Exception: **Milestone P (Python setup)** is independent of the Unity work and can be done in parallel with Milestones 1 and 2. It must be finished before Milestone 3.
- Claude cannot run Unity, the Python servers, a microphone or a webcam. Every "Done when" marked **[human]** needs a teammate to run it and report the result (Console text, debug panel text, log lines). Claude then ticks the box.
- Tick boxes as work finishes. Add a dated line under "Log" at the bottom for each milestone closed or blocked.
- Stop and ask before: changing `Packages/manifest.json` or `ProjectSettings/`, editing anything under `Library/PackageCache`, or deciding between the options in Milestone 4.
- **ConvAI Free plan = 100 interactions per month.** Prefer text-input checks and the no-ConvAI test mode. Never run extra conversations with Dolfus to "see what happens".
- Never read, print or commit `Assets/Resources/ConvaiSettings.asset` (API key).
- Accessibility: never use colour alone in any UI, debug output or diagram. Use text labels and markers.
- Check the ConvAI docs (docs.convai.com) before using any SDK API. The legacy "NPC AI Engine" API (`ConvaiNPC`, `DynamicInfoController`) is not what is installed.

## Decisions to confirm early

| # | Question | Default Claude will use until told otherwise |
|---|---|---|
| D1 | Where do the emotion scripts live? `HANDOFF.md` says `Assets/Scripts/EmotionSystem/`; `docs/ARCHITECTURE.md` says `Assets/_Project/Scripts/`. | `Assets/_Project/Scripts/EmotionSystem/`, with **no asmdef** at first (compiles into Assembly-CSharp). Asmdef split happens in Milestone 6, after the system works. |
| D2 | Where do the Python files live? As of 2026-11-26 only `EmotionServer.py` has been added, and it sits in the Unity project root. The rest of `python/` is still missing. | Use `python/fer/` and `python/ser/` inside the Unity project folder, as `HANDOFF.md` describes. The Unity project is the folder Claude is connected to. Move `EmotionServer.py` to `python/fer/` (Milestone 0). |
| D3 | Does the Convai SDK's asmdef auto-reference into Assembly-CSharp? | Assume yes (`Convai.Runtime` exists as an assembly). If Milestone 2 shows missing types, add `EmotionAI.EmotionSystem.asmdef` referencing it. |

---

## Milestone 0 — Repo housekeeping

Goal: a clean, safe base before any feature work. Small, mostly file moves.

- [x] Inventory and file moves. Done 2026-11-26 (D1 and D2 confirmed by the user with the defaults):

  | Item | Status |
  |---|---|
  | `HANDOFF.md`, `PLAN.md`, `README.md`, `ARCHITECTURE.md` | Done: in `docs/`. `README.md` shows as deleted at the old root path; commit the move together |
  | 5 `EmotionSystem` `.cs` files | Done: moved to `Assets/_Project/Scripts/EmotionSystem/` through Unity's AssetDatabase (`.meta` files moved with them, GUIDs kept). Compiles with 0 errors |
  | Python servers + requirements | Done: moved from `Assets/Python/` to `python/fer/` and `python/ser/` next to `Assets/`; Unity `.meta` files deleted |
  | `python/ser/requirements.txt` | Drafted by Claude, **untested**. Replace with Marcus's original if he has it |
  | `udp_monitor.py` | `.crdownload` is gone; a complete `python/udp_monitor.py` is still **missing**: get it from Marcus |
  | `Claude outputs/`, `Claude.claude/` | Deleted (empty after the move) |
  | `ProjectSettings/ShaderGraphSettings.asset` | Line-ending-only change reverted |
- [x] `.claude/settings.json` moved from `Claude.claude/settings.json` to `.claude/settings.json` next to `CLAUDE.md`. Takes effect in the next Claude Code session.
- [x] `.gitignore`: added `/python/**/.venv/`, `__pycache__/`, `*.pyc` (`.gitignore` sits in the Unity project folder, same level as `python/`).
- [x] 2026-11-26: untracked and git-ignored (`c3d6666`, together with its `.meta`). Teammates: after pulling, the Convai SDK recreates a default `ConvaiSettings.asset`; enter your key under Convai > Settings. **Still open: rotate the key** (the old one stays in git history).
- [ ] ~~**`Assets/Resources/ConvaiSettings.asset` is tracked by git and was pushed**~~ (commits `9856792` "Added ConvAI" and `09bfdc5`, both on `origin/main` and `origin/Marcus`). Do not rewrite history. Proposed: rotate the API key in the Convai dashboard first, then ignore + untrack the file (`git rm --cached`), and tell the team.
- [x] Add `Assets/_Project/` (created in Unity, holds `Scripts/EmotionSystem/`).
- [x] Convai SDK version confirmed: `com.convai.convai-sdk-for-unity` **4.6.1** is installed (`Library/PackageCache`), matches `manifest.json` and `CLAUDE.md`.
- [x] Unity Pipeline package (`com.unity.pipeline` 1.0.1) installed so Claude can compile, read the Console and enter Play Mode through the `unity` CLI. Uncommitted change in `Packages/`.

**Done when:** `git status` shows only intended changes, the key file is not going to be committed, and D1/D2 are answered.

---

## Milestone P — Python setup for the FER and SER servers (can run in parallel with 1 and 2)

Goal: both Python servers run on this PC. The PC has no Python yet. Mostly **[human]** (installs); Claude writes the files and commands.

Why Python 3.12 specifically: the FER server needs TensorFlow 2.16–2.17, which does not support Python 3.13 or newer. Use 3.12 for both servers.

- [x] Install **Python 3.12 (64-bit)** from python.org. Done 2026-11-26: 3.12.7, 64-bit, tkinter 8.6 present, per-user install in `%LOCALAPPDATA%\Programs\Python\Python312`. `python.exe` is not on PATH, but the `py` launcher is, which is all the commands below need.
- [x] Check in a new terminal: `py -3.12 --version` prints 3.12.x. (Verified by Claude with the full path; open a **new** terminal for `py` to be found.)
- [x] FER requirements files are in the project (`requirements-py312.txt`, plus `requirements.txt` for Python 3.10). Still needed: `python/ser/requirements.txt` (see Milestone 0).
- [ ] The Python 3.12 FER setup is marked "untested" in its own file header. If its install or first run fails, fall back: install **Python 3.10** next to 3.12 (`py -3.10`), recreate `python/fer/.venv` from `python/fer/requirements.txt`, and log the result. Keep the SER server on 3.12.
- [x] FER venv, from the project folder (done by Claude 2026-11-26; TensorFlow 2.17.1 + tf-keras 2.17.0, numpy 1.26. Needed `setuptools<81` because `fer` imports `pkg_resources`. Headless self-test: both FER detectors load, webcam 0 opens):
  ```
  py -3.12 -m venv python\fer\.venv
  python\fer\.venv\Scripts\python.exe -m pip install --upgrade pip
  python\fer\.venv\Scripts\python.exe -m pip install -r python\fer\requirements-py312.txt
  ```
- [x] SER venv (separate, because TensorFlow and PyTorch conflict). Done by Claude 2026-11-26; torch 2.15 CPU. Needed `transformers<5`: 5.x breaks the custom `EmotionModel` class. Headless self-test: model downloaded and loaded, one 2 s analysis takes about 1.3 s on CPU, Silero VAD works:
  ```
  py -3.12 -m venv python\ser\.venv
  python\ser\.venv\Scripts\python.exe -m pip install --upgrade pip
  python\ser\.venv\Scripts\python.exe -m pip install -r python\ser\requirements.txt
  ```
  Expect large downloads (torch, TensorFlow). The SER model (`audeering/wav2vec2-large-robust-12-ft-emotion-msp-dim`) downloads on first run, so the first start needs internet and takes a while.
- [x] Windows may need long paths enabled or the Microsoft Visual C++ Redistributable if a TensorFlow or torch install fails. Not needed on this PC.
- [x] Smoke test FER: `python\fer\.venv\Scripts\python.exe python\fer\EmotionServer.py`. Needs a free webcam; a preview window opens, press Q to quit. **[human]**
- [x] Smoke test SER: run `SpeechEmotionServer.py` the same way. Pick the microphone by name in the tkinter picker (not the Meta Quest Link virtual mic). Use headphones. **[human]**
- [x] `python/udp_monitor.py` written by Claude 2026-11-26 (Marcus's original never arrived); tested with fake FER/SER packets. Live check with the real servers still to do next time they run.
- [x] Packet check without Unity: run `python\udp_monitor.py` (live check passed 2026-11-26: FER and SER both received) (while the servers run) and confirm packets arrive on ports 5555 and 5556. Close it again before Unity runs (same ports).
- [x] Write `python/README.md` with the exact commands that worked, so teammates can repeat them.
- [x] Confirm `.gitignore` covers `python/**/.venv/` (Milestone 0). Verified with `git check-ignore`.

**Done when [human]:** both servers start from their own venv, the FER preview shows labelled emotions, SER prints speech packets, and `udp_monitor.py` sees both ports.

---

## Milestone 1 — Fix the LiveKit microphone capture (HANDOFF task 1)

Goal: ConvAI actually hears the player. Most of this is Editor and Windows settings, so it is **human-led**; Claude researches and keeps notes.

Blocker: `RtcAudioSource ... direct capture requires 10ms frames: got 1024 frames, expected 480`. First check with Marcus whether it is already fixed.

Try in this order, one change at a time, recording the result of each in the Log:
- [x] Project Settings → Audio → **DSP Buffer Size = Best latency**. Already set (256) in `09bfdc5`; error changed to "got 256 frames", not fixed.
- [x] Project Settings → Audio → **System Sample Rate = 48000**. Already set in `09bfdc5`; not the cause.
- [ ] ~~Update the Convai SDK~~ Not needed: fixed on 4.6.1.
- [ ] ~~Text input check~~ Not needed: spoken input works.
- [ ] ~~Select the microphone by name~~ Not needed now: the default (Intel Smart Sound array) works and no Meta Quest mic is present on this PC. Revisit on a PC with Quest Link.
- [x] **Fix:** ConvaiRoomManager → Microphone → **Echo Cancellation = on** (`Convai.unity`). With it off, the SDK sends Unity's raw DSP buffer to LiveKit; with it on, it sends 10 ms frames.
- [x] `Microphone mute state changed: MUTED` explained: the scene uses **Push to Talk** (hold **T**, Game view focused). MUTED is logged when T is released. Expected, not a bug.
- [ ] ~~Forum post~~ Not needed.

Rules: do not patch `Library/PackageCache/com.convai...` (it is overwritten). Any project-settings change is made by the human in the Editor, or Claude asks first.

**Done when [human]:** Play Mode shows no `direct capture requires 10ms frames` errors and Dolfus answers spoken input.

---

## Milestone 2 — Compile the emotion scripts (HANDOFF task 2)

Goal: zero compile errors. The five scripts were written without a Unity compiler.

- [x] 2026-11-26: Convai SDK 4.6.1 installed (Package Manager restored in Milestone 0). Scripts in `Assets/_Project/Scripts/EmotionSystem/`, compiled into Assembly-CSharp with no asmdef (D3 answered: Convai types are visible). Convai API verified against the installed source: `ConvaiCharacter.DynamicContext` → `IConvaiDynamicContext`; `SetState(string, string, reaction = Silent)`; `AddEvent(string, reaction = Auto)`, so the bridge's explicit `Silent` is required; `Flush()` sends now if in conversation, else keeps it pending. Architecture basics applied: `[SerializeField] private` `_camelCase` fields with read-only properties for the debug panel, no per-frame string allocation in the bridge's `Update` (face label cached per FER packet), UDP listener already thread-safe (`ConcurrentQueue`, drained on the main thread). Recompile: 0 errors, 0 warnings from our scripts.
- [x] ~~**First, check that the Convai SDK is actually installed.**~~ (see above) `Packages/manifest.json` lists `com.convai.convai-sdk-for-unity` 4.6.1, but on 2026-11-26 `Library/PackageCache` had no Convai package and `Assets/Convai/` held only the LiveKit plugin. In Unity: Window > Package Manager, find Convai SDK, and report its state (installed / error / missing). If it is missing or in error, the `Convai.Runtime` types will not compile. Ask whether the package comes from the Asset Store (My Assets) or a registry, and have the user install it. **[human]**
- [x] The five scripts are in `Assets/` (see Milestone 0). Move them to the folder chosen in D1 through Unity's Project window. Commit each `.cs` with its `.meta`.
- [x] ~~Ask the user to paste the Console errors~~ Claude reads the Console directly now: 0 errors.
- [x] Verify the ConvAI symbols used by `EmotionContextBridge.cs` against the **installed** SDK (read the package source under `Library/PackageCache/com.convai.convai-sdk-for-unity@*`, read-only) and the docs: https://docs.convai.com/api-docs/plugins-and-integrations/convai-unity-sdk/features/dynamic-context/dynamic-context-scripting-api
  - namespaces `Convai.Runtime`, `Convai.Runtime.Components`
  - `ConvaiCharacter.DynamicContext`
  - `SetState(string, string)`, `AddEvent(string, ConvaiRespondMode)`, `Flush()`
- [x] Fix mismatches in our scripts only. None found; no asmdef needed.
- [x] Review all five scripts against `docs/ARCHITECTURE.md` basics that are cheap to fix now (`[SerializeField] private`, no per-frame allocations, background-thread safety in the UDP listener). Do **not** restructure yet.

**Done when [human]:** Console shows no compile errors and no warnings from our scripts.

---

## Milestone 3 — Test the emotion system without ConvAI (HANDOFF task 3)

Goal: prove FER + SER → fusion works end to end, with no ConvAI interactions spent.

- [x] `EmotionSystem` GameObject in `Convai.unity` with `FERReceiver` (5555), `SERReceiver` (5556), `EmotionContextBridge` and `EmotionDebugPanel`, wired together; bridge **Character** empty. Created by Claude through the Editor on 2026-11-26. Play Mode check without servers: no errors, panel data shows FER/SER not connected, face label falls back to "unknown (camera not available)", nothing sent to ConvAI.
- [ ] Python side: Milestone P must be done (both servers run from their own venv). **[human]** starts both servers.
- [ ] Before Unity runs, check packets with `python/udp_monitor.py`, then **close it** (it binds the same ports 5555/5556).
- [ ] Walk through the checklist below and record results.

Checklist **[human]**, each reported as text:
- [x] Debug panel shows FER: CONNECTED and SER: CONNECTED.
- [x] Face label updates while the player is listening, only after being stable for 1.5 s (e.g. "unknown" -> "neutral, calm" -> "clearly sad").
- [x] Face label freezes while the player is speaking ("face frozen" log on every `speech_start`).
- [x] Voice description updates after each utterance (analysis 260–930 ms after speech end).
- [x] Baseline reaches 3/3, then descriptions become relative ("a bit more energetic than usual, a bit more positive than usual").
- [x] Keep-alive: stopping the FER server showed it as disconnected within ~1–2 s; face label fell back to "unknown (camera not available)".

Optional, only if the fusion logic can be separated without a big rewrite: Edit Mode tests for the stability gate, baseline and arousal/valence → text mapping (pure logic, per `docs/ARCHITECTURE.md` section 8). If it needs a rewrite, defer to Milestone 6.

**Done when [human]:** every checklist item passes.

---

## Milestone 4 — Connect to Dolfus and measure timing (HANDOFF task 4)

Goal: find out whether the SER result reaches the **current** turn or only the next. Measurement and report only: **do not change the design in this milestone.**

Uses ConvAI interactions; plan the session so a few turns answer the question.

- [x] Assign the `Dolfus` object to the bridge's **Character** field. (The GameObject is called `NPC` in `Convai.unity`; its ConvaiCharacter is "Dolfus Damp".) **From now on every Play Mode run sends face/voice context to ConvAI** (Silent, so Dolfus does not speak because of it).
- [x] Add timestamped logging: new component `EmotionTimingLogger` on `EmotionSystem`. Lines start with `[EmotionTiming] [HH:mm:ss.fff]`, the same wall clock as the Convai SDK's own lines, so one Console log shows: PTT release ("Player stopped speaking") → SER `speech_end` → `speech_emotion` + flush → "Interaction created" → Dolfus starts speaking. On each Dolfus speech start it prints a TURN line saying whether the emotion arrived before it, with the margin in ms.
- Expectation before measuring: the SER result arrives ~0.4 s (`END_SILENCE_S`) + 0.3–0.9 s (analysis) after the player stops talking; in Milestone 1, "Interaction created" came ~1.1 s after PTT release. So it is a close race. That is what the session should settle.
- [x] **[human]** runs a short scripted session (suggest 5–6 turns, with Marcus), and sends the log. (3 turns on 2026-11-26; Claude read the log directly.)
- [x] Claude summarises the measured delays (per turn and average) and whether `speech_emotion` arrives before Dolfus's response starts. See `docs/M4_TIMING.md`.
- [x] Check that Dolfus uses the face/voice notes subtly and never mentions them. Passed 2026-11-27 (6 replies, live test 4 in `docs/M4_TIMING.md`). Bridge wording unchanged, so the dashboard prompt needs no update. If the bridge wording changes, the dashboard character prompt must be updated to match; tell the user, do not edit it silently.

**Done when:** the timing is measured and written up for Marcus. If SER is consistently late, stop and present the options (accept a one-turn lag, or move STT into Python) and wait for a decision.

---

## Milestone 5 — Tune (HANDOFF task 5)

Only after Milestone 4 results and a joint session with Marcus.

- [ ] Bridge: `faceHoldSeconds`, `slightDelta`, `clearDelta`.
- [ ] SER server: `VAD_THRESHOLD`, `END_SILENCE_S`.
- [ ] Record each change as before → after, with the reason, in the Log.
- [ ] Re-run the Milestone 3 checklist after any change that could affect it.

**Done when:** Marcus agrees the behaviour feels right in a real session.

**Status 2026-11-27:** face tuning done (finding 1, see `docs/M5_TUNING.md`). The rest of the tuning (glance hold test, voice deltas, baseline, SER timing) is **parked** by Christopher's decision to move on; pick it up again before the pilot test if the notes feel off.

---

## Milestone 6 — Align with the architecture guide (optional)

Do this only after Milestone 5, when behaviour is known-good. Keep each step a separate small commit and re-test after each.

- [x] Create the asmdefs from `docs/ARCHITECTURE.md` (Core, Conversation, UI, Editor, Tests). Only the Conversation assembly references Convai. Done 2026-11-27: Core, Conversation (refs Convai.Runtime + Convai.Domain), UI, Editor; `Scripts/EmotionSystem/` renamed to `Scripts/Conversation/`, namespace `EmotionAI.Conversation`. Tests asmdef comes with the tests (last step).
- [x] Move tunables (hold time, deltas, thresholds) into a ScriptableObject under `Assets/_Project/Data/`. Done 2026-11-27: `EmotionTuningSO` → `Data/EmotionTuning.asset` (face hold 1.5 s, look-away hold 3 s, face share thresholds 0.35/0.6, calibration 3, voice deltas 0.07/0.15, absolute arousal 0.35/0.65 and valence 0.4/0.6). FER/SER server values stay in the Python files.
- [x] Replace direct references with event channels where the guide asks for it (for example the debug panel listening to channels instead of the receivers). Done 2026-11-27 with a Core interface instead of channels (allowed by the guide, same pattern as `IStatusSource`): `EmotionDebugPanel` moved to the UI assembly and reads a list of `IDebugTextSource` components (FER, SER, bridge). No UI code references Conversation code any more.
- [x] Add Edit Mode tests for pure logic (see Milestone 3). Done 2026-11-27: face labels, the label hold, the voice baseline and voice descriptions moved into plain C# classes in Core (`FaceLabels`, `LabelHold`, `VoiceBaseline`, `VoiceDescriptions`); the bridge calls them. `Assets/_Project/Tests/EditMode/` (`EmotionAI.Tests.EditMode`, references Core only): 39 tests, all pass. Run them in Window > General > Test Runner > EditMode.

**Done when:** project compiles, Milestone 3 checklist still passes, tests pass.

**Status 2026-11-27:** compiles (0 errors/warnings), 39/39 tests pass, Play Mode without servers OK. **Live re-check 2026-11-27:** passed: both servers CONNECTED, face freezes while speaking, voice description after each utterance, baseline 3/3 then relative wording. **Not verified:** 3 s glance hold and FER keep-alive (face was frozen most of the run because SER without the push-to-talk signal treated nearly all sound as speech; Unity pauses Play Mode when unfocused). Rerun those two with the push-to-talk signal on, Game view focused, and without touching T (0 interactions).

---

## Milestone 7 — Later (not started, needs design decisions first)

Break each into its own sub-plan before starting. Ask the user before beginning any of these.

- [ ] Dinner scene and camera framing. Sub-plan: **Milestone 7a** below.
- [ ] Wizard model with lip-sync. Sub-plan: **Milestone 7b** below.
- [ ] Narrative-design triggers (for example Dolfus finding his forgotten gift).
- [ ] Pilot test with 1–2 participants. Needs a consent flow for webcam and voice capture, plus a plan for what is logged and stored. Nothing is recorded or sent without consent.

---

## Milestone 7a — Dinner scene and camera (sub-plan, 2026-11-27)

Decisions (Christopher, 2026-11-27): dinner scene first; **art comes from the team** (no Asset Store packs, no Claude-made art beyond temporary placeholders). The scene stays `Assets/Scenes/Convai.unity`, because it already holds the ConvAI, emotion and menu setup.

**Changed 2026-11-30 (Christopher):** the room uses free assets instead of team-made art: the [SOI Medieval Interior Asset Pack](https://soi.itch.io/medieval-interior-asset-pack) (free, "free to use for any purpose" per the author) for furniture and props, and a simple room built by Claude from [Poly Haven](https://polyhaven.com) CC0 textures. Only the props the scene uses are kept in the repo; the full package is in `Documents/EmotionAI_art_source/SOI_Tavern/` on Christopher's PC. The art brief still applies to extra wizard clutter and Dolfus's gift.

Today the scene is a prototype: Dolfus is a capsule at the origin, the floor is a 10 m plane, and the camera stands at 1 m looking past him.

### Step 1 — Layout skeleton (Claude, no art needed)
- [x] `DinnerRoom` root with named, empty **anchors** that the team's models snap to: `Room`, `Table`, `PlayerSeat`, `DolfusSeat`, `Props`, `Lights`. Anchor positions are the contract with the art (see the brief).
- [x] Table centre at the origin; player and Dolfus face each other across a ~1.4 m table (eyes ~1.6 m apart).
- [x] Move `NPC` (Dolfus) to `DolfusSeat`; seated head height ~1.25 m.
- [x] Camera on `PlayerSeat` at seated eye height (~1.2 m), fixed, framing Dolfus head-and-shoulders with some of the table in view. No mouse look for now.
- [x] Temporary placeholders under `Placeholders` (box table, two box chairs, capsule Dolfus kept) only so the framing can be checked; deleted when real art arrives.
- [x] Warm, dim lighting: one warm point light over the table (candle/lamp), low ambient, no skybox visible.
- [x] Check: start menu, debug panel and push-to-talk still work; screenshot of the framing for the team. Play Mode: 0 errors/warnings, ConvAI connected, menu over the scene, camera at the seat. Push-to-talk not pressed (0 interactions).

### Step 2 — Art brief for the team (Claude writes, team delivers)
- [x] `docs/ART_BRIEF.md` (written 2026-11-27; open questions for the team: art style, who makes what, Git LFS): scale (1 unit = 1 m, Y-up, FBX), pivot rules (floor-centre for furniture, feet for characters), materials for **URP Lit**, texture sizes, naming, target folder `Assets/_Project/Art/`, and the list of models (room shell, table, 2 chairs, tableware, candles/lamp, Dolfus's forgotten gift for later). Dolfus's own model is part of the wizard sub-plan, not this one.

### Step 3 — Import
- [x] 2026-11-30: SOI pack imported to `Assets/_Project/Art/SOITavern/` (no scripts in it; metres, floor pivots, so no rescaling). 41 materials converted Standard → URP Lit with URP's `StandardUpgrader` (candle flame → URP Unlit transparent). The pack's own prefabs are used directly. Unused assets deleted (291 → 154 files, 312 → 160 MB).
- [x] Room shell: `DinnerRoom/Room` with floor, ceiling and four walls (6 × 5 m, 3 m high) from Poly Haven CC0 2K textures in `Art/Room/` (`medieval_blocks_03` walls, `wood_floor_worn` floor, `weathered_brown_planks` ceiling).
- [x] Replace placeholders (deleted): `TableLong` (2.4 × 1.0 m, scaled to 0.75 m high to match Dolfus's seated pose), `ChairSimple` × 2 (rotated so the back is behind the sitter), table setting under `Props`, fireplace with logs and a warm light behind Dolfus to his right, cupboard, pantry, barrel, bear rug. Chandelier over the table replaces `TableLight` (kept, turned off).
- [ ] Re-check menus, push-to-talk and emotion system in the new room (Play Mode with menu: 0 errors; push-to-talk not pressed yet).
- [x] 2026-11-30: wizard touches from Poly Haven CC0 models in `Art/WizardProps/` (bookshelf with books, lantern, brass and clay vases, owl plate; mantel clock, lantern and vase on the fireplace; magnifying glass on the table) plus a glowing crystal ball built from primitives (no free model found).
- [ ] Dolfus's forgotten gift (later story beat).

**Done when:** sitting at the table in Play Mode, the player sees Dolfus across the table at a natural distance, the room reads as a cosy tower dining room, and menus/push-to-talk/emotion system still work.

---

## Milestone 7b — Dolfus model and lip-sync (sub-plan, 2026-11-27)

Model delivered by Marcus: Character Creator 4 export `Assets/_Project/CharacterModel/Dolfus_Damo.Fbx` (1.98 m, T-pose, CC4 Extended facial blendshapes, which Convai lip-sync supports as profile `cc4_extended`). As imported: Generic rig, no textures on the materials, transparent parts (hair, brows, lashes, eye occlusion) render opaque. 454 MB in total.

Decisions (Christopher, 2026-11-27): **Git LFS** for binary art; the unused `textures/` export folder (277 MB of HDRP/displacement/hair-flow maps, not referenced by anything) leaves the project; seated animation from **Mixamo** (downloaded by Christopher).

- [x] Git LFS: `.gitattributes` at the repo root for `*.fbx`, `*.png`, `*.jpg`, `*.tga`, `*.psd` (case-insensitive). Teammates need Git LFS installed (GitHub Desktop has it built in).
- [x] Move `CharacterModel/textures/` out of `Assets/` (kept outside the repo as source). Now in `Documents/EmotionAI_art_source/Dolfus_Damo/textures` on Christopher's PC.
- [x] Import settings: Humanoid rig with its own Avatar; no animation import from the model.
- [x] Materials: extract to `CharacterModel/Materials/`, assign the `.fbm` textures, set up transparency (hair, brows, lashes, beard, cornea); hide or fade eye occlusion and tear line.
- [x] Place Dolfus under `NPC` at `DolfusSeat`; placeholder capsule off. (Standing T-pose until the seated animation is in.)
- [x] Seated animation: Mixamo clip as Humanoid, Animator Controller with a seated idle. `Animations/SittingIdle.fbx` (looping, root baked) → `Animations/Dolfus.controller`. Jaw unmapped from the Humanoid avatar so the mouth rests closed (lip-sync drives it through blendshapes).
- [x] Lip-sync: `ConvaiLipSyncComponent` with profile `cc4_extended` on the face meshes. First live test 2026-11-27: mouth moved but lips did not part, because CC4 opens the mouth with the jaw bone (2190 face vertices skinned to `CC_Base_JawRoot`) and Convai lip-sync only drives blendshapes. Fix: `JawBoneDriver` on `NPC/Dolfus_Damo` rotates the jaw from the `Jaw_Open` weight (settings `Data/DolfusJawDriver.asset`: local -Z, 20° max, gain 4). 2026-11-30: custom map `Data/DolfusLipSyncMap.asset` on the lip-sync component, because Dolfus's export uses newer CC4 Extended blendshape names than Convai's default map. Live-tested: lips match the speech much better.
- [x] 2026-11-30: blinking, eye contact and head movement with Convai's Gaze module (`ConvaiGazeController` + Character Rig on `NPC`, `Data/DolfusRigConvention.asset`). Checked without talking; the live check while Dolfus speaks is still open (see "Where we stopped").
- [ ] Talking gestures (skipped for now).
- [ ] For Marcus: re-export with Character Creator's hidden-mesh removal, and decide on wizard clothing/hair (current outfit is a modern striped shirt and trousers). File name typo: `Dolfus_Damo` (Damp). Until then the poke-through is hidden in Unity with skin masks (2026-11-30, see Log); after a re-export, point `Std_Skin_Body/Arm/Leg` back at the `.fbm` diffuse maps and delete `CharacterModel/SkinMasks/`.

**Done when:** Dolfus sits across the table, textured and lit, and his mouth moves in sync with his voice.

---

## Log

Add newest entries at the top: `YYYY-MM-DD — Milestone N — result / blocker / decision — who`.

- 2026-11-30 — Milestone 7b — **Gaze (eye contact, head movement, blinking).** Convai `ConvaiGazeController` on `NPC` (default tuning, Natural eye contact) plus a Character Rig (`StandardRigBinding`): eye axis calibration on (CC4 eye bones look along local −Y; each eye's forward set from the rest pose, head bone is already +Z), facial meshes = the 11 face meshes with `Eye_Blink_L/R` (auto-detection picked the hair/beard meshes, which have more blendshapes but no eye shapes), and `Data/DolfusRigConvention.asset` = Convai's CC4 Extended table with this export's newer names (52/58 mapped; 6 eyelash-lid shapes missing). Play Mode, no talking: 4 blinks in 20 s, lashes close with the lids, both eyes within 2–4 cm of the player's camera at 1.9 m with natural glances away, 0 errors, no missing-blendshape warning. Not yet seen while Dolfus speaks. Commit `a884e61`. — Christopher + Claude

- 2026-11-30 — Milestone 7b — **Elbow poke-through fixed in Unity.** The CC4 export kept the body skin under the clothes, so the seated pose pushed the elbows through the sleeves. `Std_Skin_Body`, `Std_Skin_Arm` and `Std_Skin_Leg` now use masked copies of their diffuse maps (`CharacterModel/SkinMasks/`, alpha clip 0.5) that hide every skin triangle fully under the shirt, trousers or boots in the rest pose (closest point on the cloth surface, under it and straight below it, so cuff, collar and hem edges stay). Hidden: body 13703/15568, arm 8729/33472, leg 15273/18112 triangles. Mesh and original textures unchanged. Gotchas: CC4 skin UVs are tiled (arm u 2–3), and a JPG loaded in Unity has no alpha channel. Play Mode check (0 interactions): no skin at the elbows, hands, cuffs and collar fine; legs not checked close-up (hidden under the table). — Christopher + Claude

- 2026-11-30 — Milestone 7b — **Convai SDK 4.6.1 → 5.0.0** (branch `convai-sdk-5`). Cause: in 4.6.1 a pause of ~1 s in the character's reply made LiveKit's `AudioStream` report playback stopped (peak < 250 for 0.5 s) and `ConvaiLipSyncBridge`'s completion watchdog then closed the lip-sync for the rest of the reply ("sample clock stopped progressing", `SampleClockStall`); mouth still while Dolfus talked on for ~5 s. 5.0.0 counts silence inside the buffered response as progress. Code changes for the 5.0.0 API: `ConvaiStatus` → `ConvaiManager.IsConnected`, `PushToTalkSignal` → `ConvaiManager.Audio.OnMicMuteChanged`, `EmotionTimingLogger` → `ConvaiCharacter.OnSpokenLine`, namespaces (`Convai.Runtime.Room`, `Convai.Domain.Types`). Push-to-talk settings carried over. Needs an Editor restart after the upgrade (old `livekit_ffi.dll` locked). Live test, 2 turns (2 interactions): lip-sync ran to the end of both replies (1184 / 1556 frames, 0 missing), no freeze, 0 errors. — Christopher + Claude

- 2026-11-30 — Milestone 7a — **Dinner room built from free assets** (decision change, see 7a). SOI pack imported, converted to URP, trimmed to the 19 prefabs in use; room shell from Poly Haven textures; placeholders deleted. Play Mode (no talking, 0 interactions): Dolfus seated in his chair across `TableLong`, stone walls, fireplace to his right, warm chandelier light; 0 errors/warnings. Fixes found on screenshots: chair model's front is along its local X (rotated 270°/90°), chair pivot is at its side (re-centred), fireplace is 1.78 m deep (room widened from 5 to 6 m so it clears Dolfus's chair), pack tableware is oversized (scaled 0.2–0.8). Note: Unity 6 saves layout-driven UI rects (menu window, buttons, status rows) as zero, so every scene save shows ~14 such RectTransform changes; harmless, recomputed at runtime. — Christopher + Claude

- 2026-11-30 — Milestone 7b — **Lip-sync done.** Test 2 (1 interaction): jaw opened only 2–6° (`Jaw_Open` 5–16 during speech; the default map scales it by 0.55), so `DolfusJawDriver` gain 2 → 4 (offline: `Jaw_Open` 15.7 → 12.6°, 40+ → 20° cap). Test 3 (2 interactions, a short extra T tap started a second one): lips opened more but did not match the words. Cause: Dolfus's CC4 export uses the newer Extended names (`Mouth_Lips_Purse_UL`, `Mouth_Corner_Pull_L`, `Mouth_Lips_Together_*`…), so only 38 of 158 targets in Convai's default `cc4_extended` map existed on the mesh (jaw, tongue, head; almost no lips). New `Data/DolfusLipSyncMap.asset`: copy of the default with targets renamed by name match, 116 targets now found (unmatched: mostly eyes, nose, ears, neck). Scene: `NPC` ConvaiLipSyncComponent Mapping None → DolfusLipSyncMap. Test 4: lips match much better. Commit `4b5712a`. **Editor froze** once (09:57) right after "Player started speaking" on T press, before Dolfus replied: same Convai/LiveKit mic-capture area as the 2026-11-26 freeze (that one on T release). Not reproduced on the next run. If it recurs, investigate before more live tests. — Christopher + Claude

- 2026-11-27 — Milestone 7b — Lip-sync test 1 (1–2 interactions): lip-sync data arrives (`neurosync`, `cc4_extended`, 60 fps) but lips barely part. Cause: CC4 jaw is bone-driven. New `JawBoneDriver` + `JawDriverSO` (Conversation) rotate `CC_Base_JawRoot` from `Jaw_Open` in LateUpdate; axis measured with baked meshes (local -Z opens the chin down). Scene: `NPC/Dolfus_Damo` + JawBoneDriver (source CC_Base_Body, jaw CC_Base_JawRoot, settings DolfusJawDriver). Offline Play Mode check: Jaw_Open 40 → jaw 16°, lips and teeth visible. Next: live test. — Christopher + Claude
- 2026-11-27 — Milestone 7b — Dolfus sits: Mixamo Sitting Idle (Christopher) as Humanoid loop, `Dolfus.controller` on `NPC/Dolfus_Damo` (Animator controller None → Dolfus, root motion off). Fixes after Play Mode close-ups: jaw unmapped from the avatar (mouth hung open), eye whites toned down and cornea fully clear, brow strands cutoff 0.5, hidden layers no longer catch specular highlights (pale band above the brows). Seated head height 1.2 m, hands rest just under the table edge. 0 Console errors. Still open: lip-sync test (needs 1–2 spoken turns), Marcus's re-export (elbow/knee poke-through). — Christopher + Claude
- 2026-11-27 — Milestone 7b — Dolfus model (Marcus, CC4) set up: Git LFS on; unused 277 MB HDRP texture export moved out of the repo; Humanoid rig (valid Avatar); 30 URP Lit materials with textures (alpha clip for hair/beard/lashes/brow strands, transparent cornea, eye occlusion/tear line/brow base hidden). Scene: `NPC/Dolfus_Damo` model instance added at DolfusSeat, `NPC/Capsule` inactive, `ConvaiLipSyncComponent` on `NPC` (profile `cc4_extended`, 13 face meshes). 0 Console errors. Still standing in T-pose; waiting for the Mixamo sitting animation. — Christopher + Claude
- 2026-11-27 — Milestone 7a — Step 1 done in `Convai.unity` (through the Editor): `DinnerRoom` with anchors `Room`, `Table` (origin), `PlayerSeat` (0,0,-0.95), `DolfusSeat` (0,0,0.95, yaw 180), `Props` (y 0.75), `Lights`, `Placeholders`. Placeholders: box table 1.0×1.2 m at 0.75 m, two box chairs, 5×5×3 m room shell; `Plane` moved under Placeholders and scaled to 5 m; its stray child `Cube` set inactive (not deleted). `NPC` → DolfusSeat, capsule now seated size (0.5 wide, 1.3 m tall). `Player` → PlayerSeat; `Main Camera` local (1.52,1,1.21) rot (0,270,0) fov 60 → (0,1.2,0.1) rot (6,0,0) fov 45. `Directional Light` inactive; new warm point light `TableLight` at 1.7 m; ambient Skybox → Flat dark warm. An Undo in the Editor reverted the open scene once (file on disk was fine); reloaded from disk and cleared Undo history. The scene commit also contains the menu's layout-driven RectTransform values as zeros (no visual effect). — Claude
- 2026-11-27 — Milestone 6 — Live Milestone 3 re-check (test mode, push-to-talk signal off so SER used voice detection): connected, face freeze, voice descriptions and baseline 3/3 all pass after the refactor. Glance hold and keep-alive not verified (see Milestone 6 status). T was pressed 4 times, so Dolfus answered 4 times: **4 interactions used (11 today)**. Lesson: T always opens the ConvAI mic, even in test mode. Headset now available: Sennheiser MOMENTUM Sport. — Christopher + Claude
- 2026-11-27 — Milestone 6 — Step 4 done: pure logic extracted from the bridge into Core (`FaceLabels`, `LabelHold`, `VoiceBaseline`, `VoiceDescriptions`), same behaviour; new `EmotionAI.Tests.EditMode` assembly with 39 Edit Mode tests, all pass. Play Mode without servers: 0 errors/warnings, panel lines unchanged. All four Milestone 6 steps done; only the live Milestone 3 re-check is left. — Claude
- 2026-11-27 — Milestone 6 — Step 3 done: new Core interface `IDebugTextSource`; FER/SER receivers and the bridge write their own debug lines; `EmotionDebugPanel` moved to `Scripts/UI/` (namespace `EmotionAI.UI`). Scene: `EmotionSystem` → EmotionDebugPanel: `_fer`, `_ser`, `_bridge` → `_sources` = [FERReceiver, SERReceiver, EmotionContextBridge]. Panel lines now grouped per source. Removed the bridge's unused `Character` property. Play Mode: 3 sources, all lines present, 0 errors/warnings. Known noise: saving `Convai.unity` flips the menu's layout-driven RectTransform values between 0 and their computed values depending on when it is saved; not committed this time (no visual effect). — Claude
- 2026-11-27 — Milestone 6 — Step 2 done: all bridge tuning values (5 Inspector fields + 6 hard-coded thresholds) moved into `EmotionTuningSO` / `Data/EmotionTuning.asset`, same values as before. Bridge logs an error and disables itself if no asset is assigned. Scene: `EmotionSystem` → EmotionContextBridge: `_faceHoldSeconds`, `_calibrationUtterances`, `_slightDelta`, `_clearDelta` → `_tuning` = EmotionTuning. The same save rewrote the menu's layout-driven RectTransform values back to their computed values (as before `2eead63`; no visual change). Play Mode: 0 errors, bridge enabled, calibration 3. — Claude
- 2026-11-27 — Milestone 6 — Step 1 done: four asmdefs (`EmotionAI.Core`, `.Conversation`, `.UI`, `.Editor`). Only Conversation and Editor reference Convai (`Convai.Runtime`, `Convai.Domain`). Folder `Scripts/EmotionSystem/` → `Scripts/Conversation/` (pure rename commit, GUIDs kept), scripts wrapped in namespace `EmotionAI.Conversation`. Compile 0 errors / 0 warnings; scene has 0 missing scripts; Play Mode without servers: 0 errors, Dolfus ready, bridge/FER/panel/menu all present. Teammates: after pulling, Unity recompiles into the new assemblies; nothing to do. — Claude
- 2026-11-27 — Milestone 5 — **Parked** after the face fix: voice deltas (finding 3), baseline (4), SER clip length (5) and the live test of the 3 s glance hold are not done. Decision: move on, calibration later if needed. — Christopher
- 2026-11-27 — Milestone 5 — Face tuning, cued runs A/A2/B in test mode (0 interactions; results in `docs/M5_TUNING.md`). **FER `NEUTRAL_SUPPRESSION` 0.7 → 0.9**: before, a resting face tied neutral vs sad (~45/45 %) and flipped every second; after, solid neutral (90–94 %) while a real sad face still reads clearly/strongly sad. Bridge: new `_logFaceCandidates` debug option; `_lookAwayHoldSeconds` 3 s for "not visible" (brief glances ignored), not yet tested live. Next: finding 3 (voice deltas). — Christopher + Claude
- 2026-11-27 — Milestone 4 — **Done.** Leak check passed: in 6 replies Dolfus never quoted or mentioned the face/voice notes, deflected the "notes about me?" probe in character, and gently picked up the low mood (live test 4 in `docs/M4_TIMING.md`). Laptop mic + speakers; 7 interactions used today (1 in an attempt cut short when the webcam dropped out on low battery). `EmotionTimingLogger` now logs Dolfus's full replies. — Christopher + Claude
- 2026-11-26 — Extra — T blocked while menus are open (`PushToTalkMenuBlock`, listens to `MenuVisibleChannel`). Play Mode check: key None with menu open, T after Start/Escape, T again in edit mode, 0 warnings. Not yet tested with a real key press. — Claude
- 2026-11-26 — Extra (user request) — **Start screen + settings menu** in `Convai.unity` (uGUI + TMP, built by `MenuSceneBuilder`). Live checks for FER, SER, ConvAI and microphone; settings for send-to-Dolfus (test mode), debug panel, ConvAI microphone, text size, saved as versioned JSON. Play Mode test: all four checks correct, buttons and settings work, settings file written, 0 warnings; screenshots checked (debug panel hidden while menus open via `MenuVisibleChannel`). The "Send emotions to Dolfus" switch replaces the runtime hack for Milestone 5 test mode. Known limitation: T still works while the menu is open. — Claude
- 2026-11-26 — Milestone 5 — Started (Marcus agrees). Proposal with findings 1–5 in `docs/M5_TUNING.md`; starting with 1 (neutral face reads as sad: `NEUTRAL_SUPPRESSION`) and 2 (face flicker / short "not visible"). First baseline run of the face script (test mode, Character emptied at runtime only, 0 interactions): 9 label changes in ~80 s, smile recognised for only 3.6 s, "sad" shown twice, "not visible" once for 9 s, but the script phases could not be lined up with the labels (stopwatch start unknown). **To do:** redo the baseline with spoken cues through the headset (Claude logs each cue time), then change 1 + 2 and rerun the same cued script. Nothing changed yet. — Christopher + Claude
- 2026-11-26 — Milestone 4 — **Live test 3 (tone → Dolfus).** 3 turns (happy, down, neutral), 3 interactions, no freeze. SER separated the tones clearly; Dolfus's replies matched the previous turn's tone (playful after happy, reassuring "what makes you uneasy?" after down). Suggestive, small sample. Milestone 4 done-when met: timing measured, written up, design decided (D + A). Next: Milestone 5 tuning with Marcus. — Christopher + Claude
- 2026-11-26 — Milestone 4 — **Live test 2 (D + A).** Option D confirmed: SER silent during all Dolfus speech (0 false utterances vs. 18 before), face updates while listening, `speech_end` at T release. SER result 1.6–2.3 s after release (analysis of the whole held clip), always after Dolfus starts, so next reply as intended. **Unity Editor froze** in turn 4 right after T release, inside Convai's `RtcAudioSource.StopAndDrainCaptureAsync()` (SDK, not our code). Happy/down comparison not done. `udp_monitor.py` live check passed. Details: `docs/M4_TIMING.md`. — Christopher + Claude
- 2026-11-26 — Milestone 4 — **Decision: option A** (voice tone may shape the next reply; Christopher). Bridge now uses `SetState("PlayerVoiceTone", "in their most recent sentence they sounded …")` instead of `AddEvent("…in what they just said…")`. Compiles, 0 errors; not yet tested live. Live test of D postponed. **Dashboard prompt checked:** it refers to "notes about the apprentice's facial expression and tone of voice" in general terms, so it works unchanged with both states. Optional additions suggested: "the voice note describes their most recent sentence, so it may be one reply behind" and "ignore a face note that says unknown or not visible". — Christopher + Claude
- 2026-11-26 — Milestone P — `python/udp_monitor.py` recreated (standard library only): text output with labels, FER printed on dominant-emotion change, SER start/end/result, 5 s status line with packet counts, clear error if a port is taken. Tested with fake packets. — Claude
- 2026-11-26 — Milestone 4 — **Option D implemented** (user decision). New `PushToTalkSignal` component on `EmotionSystem` (wired to `Convai Manager`'s ConvaiRoomManager) sends `{"type":"ptt","down":…}` to SER on UDP 5557 on every mic mute change and once per second, push-to-talk mode only. `SpeechEmotionServer.py` gates on it: records only while T is held, trims to VAD speech, sends `speech_end` + result right after release; falls back to VAD after 3 s without messages. Checks: Python gating logic test 8/8 pass (fake VAD/model), Unity 0 compile errors, Play Mode heartbeat received (16 packets/16 s, mode PushToTalk, 0 warnings). **Still to do:** live re-measurement in a quiet room (uses interactions). — Claude
- 2026-11-26 — Milestone 4 — Audio went to the Jabra earbuds, so speakers were not the cause of SER hearing Dolfus. Remaining suspects: earbud leakage into their own mics, the room being loud / other people talking, Bluetooth headset-mode mixing. **Pending test (needs a quiet room):** run SER only, play a talking video through the Jabra at normal volume, stay silent 30 s. If SER triggers, it is leakage, which points to option D. Postponed by the user. Milestone P: `python/README.md` written. — Christopher + Claude
- 2026-11-26 — Milestone 4 — **Measured; stopped for a decision.** 3 PTT turns (3 interactions). SER result reaches ConvAI on average 713 ms after T release, Dolfus starts speaking 1394 ms after release (margin 548–938 ms), so it is probably too late for the current turn's LLM call. **New problem:** SER heard Dolfus (18 of 29 SER utterances during his speech), so his voice is sent as "player's voice" and the face is frozen while the player listens. Turn 3 was rejected by ConvAI moderation. Fixed a logger bug (an extra utterance reset the turn verdict) and added a warning line for SER speech during character speech. Write-up and options A–E: `docs/M4_TIMING.md`. Waiting for the user/Marcus to choose. — Christopher + Claude
- 2026-11-26 — Milestone 3 — **Done.** Both servers running from their venvs (SER mic: Jabra Elite 7 Active), Play Mode in `Convai.unity` with Character empty (0 ConvAI interactions). All six checklist items passed; 0 errors, 0 warnings. Skipped the `udp_monitor.py` pre-check (file still missing from Marcus). Notes for Milestone 5 tuning: (1) many very short `speech_start`/`speech_end` pairs (< `MIN_UTTERANCE_S`, no result) right after a result, so the face is frozen often; (2) voice descriptions swing a lot between neighbouring utterances ("much more negative" then "much warmer"), and the baseline of 3 utterances may be too small. — Christopher + Claude
- 2026-11-26 — Milestone P — Smoke tests passed: FER preview shows labelled emotions (user: fine for now, maybe adjust later); SER picker works, prints a result per sentence. — Christopher + Claude
- 2026-11-26 — Milestone P — Both venvs created and headless self-tests passed. Two version pins added: FER `setuptools<81` (pkg_resources), SER `transformers<5` (custom model class). The FER `mtcnn=True` detector takes ~37 s to build on first use. Microphones seen by SER: Intel array, Steam Streaming, **Jabra Elite 7 Active headset** (use it: headphones keep Dolfus's voice out of SER). Hugging Face cache works without symlinks (harmless warning). Remaining: live smoke tests with webcam and mic ([human]). — Claude
- 2026-11-26 — Milestone 3 — Unity side set up (`EmotionSystem` object in `Convai.unity`, test mode). Milestone P: Python 3.12.7 confirmed installed; venvs not created yet. Next: FER and SER venvs + smoke tests ([human]). — Claude
- 2026-11-26 — Milestone 2 — **Done.** Convai API calls match SDK 4.6.1; no fixes needed there. Cheap architecture cleanups applied (private serialized fields, no per-frame allocation in the bridge). 0 compile errors, 0 warnings from our scripts. Note: field names changed (`fer` → `_fer` etc.); safe because no scene or prefab uses these components yet. Unity also added the scripting define `APP_UI_EDITOR_ONLY` to ProjectSettings (probably from the Pipeline package); left uncommitted, ask before committing. — Claude
- 2026-11-26 — Milestone 1 — **Done.** Spoken test with push-to-talk (T): 2 turns, Dolfus answered both (2 interactions used). 0 errors. Only warning: `RtcAudioSource#N stop requested with 1 pending capture callbacks` on each T release (harmless, SDK-internal). Also seen: Convai idle warning ("disconnected in 450 seconds") after ~2 min without speech. — Christopher + Claude
- 2026-11-26 — Milestone 1 — **Likely fixed.** Baseline Play Mode run (20 s, no speech): `direct capture requires 10ms frames: got 256 frames, expected 480` on frames 1–7, right after "Microphone published". Turned on Echo Cancellation (`Convai Manager` → ConvaiRoomManager → turn-taking → Microphone, `Convai.unity`, 1-line diff). Same run again: **0 errors**, mic published, Dolfus ready. Remaining: one spoken sentence to confirm Dolfus hears the player ([human], 1 interaction). — Claude
- 2026-11-26 — Milestone 1 — Started. Audio settings already at DSP Buffer 256 ("Best latency") and 48000 Hz (committed in `09bfdc5`, so steps 1 and 2 were already tried; 256 is still not 480). SDK source (read-only): LiveKit's mic source sends Unity's raw DSP buffer unless **Echo Cancellation** is on; with it on, the SDK cuts audio into 10 ms frames (`RtcAudioSource.CaptureApmFrames`). Echo Cancellation is **off** in `Convai.unity` (ConvaiRoomManager, turn-taking → Microphone). Hypothesis: turning it on fixes the error. Not tested yet. Mics: Intel Smart Sound array (48 kHz) and Steam Streaming Microphone; no Meta Quest mic present. — Claude
- 2026-11-26 — Milestone 0 — File moves done (scripts to `Assets/_Project/Scripts/EmotionSystem/`, Python to `python/`, settings to `.claude/`), `.gitignore` updated, 0 compile errors. Original Convai issue: **unknown** (user not sure). Working assumption: the LiveKit mic error from `HANDOFF.md` (2026-11-09); Milestone 1 will confirm whether it still happens. Still open: API key rotation and untracking `ConvaiSettings.asset`. — Claude
- 2026-11-26 — Milestone 0 — Third check. Convai SDK 4.6.1 confirmed installed; Pipeline package installed and Editor connected (0 compile errors). Reverted accidental package changes (Convai removed, HDRP and Scriptable Build Pipeline added). Found: scripts in `Assets/Scripts/`, Python in `Assets/Python/` (both wrong folder), settings at `Claude.claude/settings.json` (wrong place), `.crdownload` gone but `udp_monitor.py` missing. **`ConvaiSettings.asset` (API key) is tracked and pushed to origin**: key rotation needed. Original Convai issue: waiting for the user. — Claude
- 2026-11-26 — Second check: `.cs` files imported by Unity (in `Assets/` root); docs moved to `docs/`; Python files and the `.crdownload` still in the root; SER `requirements.txt` drafted by Claude (untested); Convai package not visible in `Library/PackageCache`.
- 2026-11-26 — Marcus's files added, all in the project root. Found: FER `requirements.txt` is the Python 3.10 fallback, SER `requirements.txt` is missing, `udp_monitor.py` arrived only as an unfinished `.crdownload`. Five `.cs` files and the two servers need moving to their folders (Milestone 0).
- 2026-11-26 — Added Milestone P (Python setup). `EmotionServer.py` added to the project root; Python 3.12 not installed on this PC yet; SER server, requirements files, `udp_monitor.py` and the five C# scripts still missing.
- 2026-11-26 — Plan created from HANDOFF.md. Handoff blocker dated 2026-11-09, status unknown.
