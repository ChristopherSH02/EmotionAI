# Handoff: Dolfus Damp dinner sim (ConvAI + FER + SER)

Read this whole file before changing anything.

## Goal

A Unity 6 scene where the player sits at dinner with **Dolfus Damp**, an absent-minded, kind old wizard voiced by a ConvAI character. The player is his new apprentice, celebrating the end of their preliminary magic exams.

- The player talks to Dolfus through the microphone. ConvAI handles speech-to-text, the LLM and text-to-speech.
- **FER** (facial emotion recognition, webcam) and **SER** (speech emotion recognition, mic) run as separate Python servers. They send their results to Unity over UDP.
- Unity combines both signals and writes them into the ConvAI character's **Dynamic Context**, so Dolfus can subtly adapt his tone. He must never mention that he can see or hear the player's emotions.

## Architecture

```
Webcam ─► python/fer/EmotionServer.py ──UDP 127.0.0.1:5555──┐
                                                            ├─► Unity: EmotionContextBridge ─► ConvaiCharacter.DynamicContext
Mic ──┬─► python/ser/SpeechEmotionServer.py ──UDP :5556─────┘
      └─► ConvAI SDK (LiveKit audio → STT → LLM → TTS) ─► Dolfus speaks
```

Push-to-talk gating (added 2026-11-26, option D in `docs/M4_TIMING.md`): Unity's `PushToTalkSignal` sends the T key state to the SER server on UDP **5557**. While those messages arrive, SER only analyses speech recorded while T is held, sends `speech_start` on press and `speech_end` + `speech_emotion` right after release. Without them it falls back to its own voice detection.

Fusion rule, implemented in `EmotionContextBridge`:
- **While the player is listening:** the FER label is sent as state `PlayerFacialExpression` with `SetState`, which is Silent by default. A label must be stable for 1.5 s before it's sent.
- **While the player is speaking:** FER is frozen, because mouth movement corrupts it.
- **After each utterance:** SER arousal and valence are turned into a text description and sent as the state `PlayerVoiceTone` with `SetState` (Silent) followed by `Flush()`. Changed 2026-11-26 from `AddEvent`: the result usually arrives after ConvAI has started the current reply, so it is meant to shape the **next** reply (option A in `docs/M4_TIMING.md`), and a state always holds only the latest tone.
- **Baseline:** the first 3 utterances set a per-player baseline. After that, the voice is described relative to it ("a bit more energetic than usual").

## Start screen and settings (added 2026-11-26)

Entering Play Mode in `Convai.unity` shows a **start screen** with a live system check: FER server, SER server, ConvAI (connected + Dolfus ready) and the ConvAI microphone, each marked `[ OK ]`, `[ WAIT ]` or `[ MISSING ]` with a one-line hint (e.g. the command to start a missing server). **Start conversation** is always allowed; missing parts are listed as a warning. **Escape** reopens the menu.

**Settings** (saved to `settings.json` in `Application.persistentDataPath`): send face/voice notes to Dolfus (off = test mode, 0 interactions spent on emotion context), show the emotion debug panel, microphone for ConvAI (SER still picks its own mic), text size.

Structure follows `docs/ARCHITECTURE.md`: Core (`IStatusSource`, `AppSettingsSO`, `BoolEventChannelSO`, `InputReader`), conversation side (`FERReceiver`/`SERReceiver` report status, `ConvaiStatus`, `ConvaiMicrophoneSetting`), UI (`MainMenuView`, `SettingsView`, `StatusRowView`, `UiScaleApplier`) that only sees Core types. The menus were generated with **EmotionAI → Build Menus In Open Scene** (`MenuSceneBuilder`); it refuses to run if `MenuCanvas` already exists. While a menu is open, push-to-talk (T) is blocked by `PushToTalkMenuBlock`: the SDK has no public switch, so it sets ConvaiRoomManager's private `_pushToTalkKey` to None and restores it when the menu closes (logs a warning and does nothing if an SDK update renames that field).

## Files

| Path | Status | Notes |
|---|---|---|
| `python/fer/EmotionServer.py` | Runs | Marcus's original FER server, modified: 1 s keep-alive, `"face": true/false` field, `>` marker for the dominant emotion (no colour-only cues), sets `TF_USE_LEGACY_KERAS=1`. |
| `python/fer/requirements-py312.txt` | Used | Python 3.12, TensorFlow 2.16–2.17 with tf-keras, `fer==22.5.1`, `moviepy<2`, `numpy<2`, setuptools. |
| `python/fer/requirements.txt` | Fallback | Python 3.10 version. |
| `python/ser/SpeechEmotionServer.py` | Runs | sounddevice mic input at 16 kHz → Silero VAD → `audeering/wav2vec2-large-robust-12-ft-emotion-msp-dim`. Opens a tkinter mic-picker window at startup. Sends `speech_start`, `speech_end`, `speech_emotion` and `keepalive` packets. |
| `python/ser/requirements.txt` | Used | torch, transformers, sounddevice, silero-vad, numpy. Python 3.12. |
| `python/udp_monitor.py` | Tool | Prints packets from both ports without Unity. It must be closed before Unity runs, because both bind the same ports. Marcus's original was never received; rewritten by Claude on 2026-11-26 (standard library only, tested with fake packets). |
| `Assets/_Project/Scripts/EmotionSystem/UdpJsonListener.cs` | Unverified | Background-thread UDP receiver feeding a `ConcurrentQueue`. |
| `Assets/_Project/Scripts/EmotionSystem/FERReceiver.cs` | Unverified | Port 5555; exposes `Latest` and `Connected`. |
| `Assets/_Project/Scripts/EmotionSystem/SERReceiver.cs` | Unverified | Port 5556; raises a `PacketReceived` event for every packet. |
| `Assets/_Project/Scripts/EmotionSystem/EmotionContextBridge.cs` | Unverified | Fusion, gating, baseline and ConvAI calls. Leave **Character** empty to test without ConvAI. |
| `Assets/_Project/Scripts/EmotionSystem/EmotionDebugPanel.cs` | Unverified | OnGUI text panel. Status is shown as text only, with no colour coding. |

"Unverified" means the scripts were written without a Unity compiler available. **Update 2026-11-26:** all five compile with 0 errors and 0 warnings, and the ConvAI calls were checked against SDK 4.6.1. Runtime behaviour is still untested (Milestone 3).

Each Python server has its **own venv** (`python/fer/.venv`, `python/ser/.venv`), because TensorFlow and PyTorch conflict. `python/**/.venv/` should be in `.gitignore`.

## Environment

- Windows, Unity 6, **"Convai SDK For Unity"** from the Asset Store / UPM package `com.convai.convai-sdk-for-unity`. Do **not** use the legacy "NPC AI Engine" plugin; its API (`ConvaiNPC`, `DynamicInfoController`) is different.
- The ConvAI scene setup is done: `ConvaiManager` (with `ConvaiRoomManager`), `ConvaiPlayer`, and a `Dolfus` GameObject with `ConvaiCharacter`, `AudioSource` and `ConvaiAudioOutput`. The character ID is `79c1ec02-b6ce-4257-a6be-01831c739a6d`.
- The API key lives in `Assets/Resources/ConvaiSettings.asset`. **Never commit or print it.**
- The ConvAI plan is Free (100 interactions a month), so avoid unnecessary test conversations with Dolfus.
- A Meta Quest Link virtual mic can hijack the Windows default input. Pick the mic **by name** in both ConvAI (Convai → Settings → Runtime Defaults → Microphone) and the SER picker.
- Use headphones, otherwise SER analyses Dolfus's voice coming out of the speakers.

## Microphone capture blocker: FIXED 2026-11-26

Fix: `Convai.unity` → `Convai Manager` → ConvaiRoomManager → Microphone → **Echo Cancellation = on**. Without it, the SDK passes Unity's raw DSP buffer to LiveKit instead of 10 ms frames. Talking uses **Push to Talk**: focus the Game view and hold **T** while speaking; the `MUTED` log line on release is expected. Original notes below for reference.

### Original blocker (as of 2026-11-09)

Play mode connects to ConvAI and Dolfus reports ready, but the microphone capture fails:

```
LiveKit: RtcAudioSource#1 audio capture failed: an RtcError occurred: InvalidState -
direct capture requires 10ms frames: got 1024 frames, expected 480
```

LiveKit inside the ConvAI SDK wants 10 ms frames (480 samples at 48 kHz) but gets Unity's 1024-sample DSP buffer. The result is probably that ConvAI hears nothing. Suggested and possibly not yet tried:
1. Project Settings → Audio → **DSP Buffer Size = Best latency**, and check whether "got N frames" changes.
2. **System Sample Rate = 48000**, and set the mic to 48 kHz in Windows Sound properties.
3. Update the SDK in Package Manager.
4. Confirm the connection works via text input to Dolfus, if the SDK UI offers it.
5. If none of these help, report it on forum.convai.com (Unity SDK category) with the Unity and SDK versions.

Also noted: the log showed `Microphone mute state changed: MUTED` about 3 s after unmuting. It's unclear whether that was the user or automatic.

Don't try to patch files under `Library/PackageCache/com.convai...`. They get overwritten.

## Next tasks, in order

Each task has a "done when" check. Don't start the next one until the check passes.

1. **Fix the LiveKit mic capture.** Done when no `direct capture requires 10ms frames` errors appear and Dolfus answers spoken input.
2. **Compile the emotion scripts.** Add the five `.cs` files to `Assets/_Project/Scripts/EmotionSystem/`. Check the ConvAI symbols used in `EmotionContextBridge.cs` against the installed SDK: the namespaces `Convai.Runtime` and `Convai.Runtime.Components`, the `ConvaiCharacter.DynamicContext` property, `SetState(string, string)`, `AddEvent(string, ConvaiRespondMode)` and `Flush()`. Docs: https://docs.convai.com/api-docs/plugins-and-integrations/convai-unity-sdk/features/dynamic-context/dynamic-context-scripting-api . If the SDK uses asmdefs, the emotion scripts may need an asmdef that references the Convai assembly. Done when the Console shows no compile errors.
3. **Test the emotion system without ConvAI.** Create an empty `EmotionSystem` GameObject with all four components wired, the bridge's **Character** field empty, and both Python servers running. Done when the debug panel shows both servers CONNECTED, the face label updates while listening and freezes while speaking, the voice description updates after each sentence, and the baseline reaches 3/3.
4. **Connect to Dolfus.** Assign the `Dolfus` object to the bridge's Character field. Log timestamps for `speech_end`, the `speech_emotion` arrival and the start of Dolfus's response, to find out whether the SER result reaches the *current* turn or only the next one. Done when this timing is measured and reported to Marcus. If SER is consistently late, discuss options with him (accept a one-turn lag, or move STT into Python) before changing anything.
5. **Tune.** Thresholds in the bridge (`faceHoldSeconds`, `slightDelta`, `clearDelta`) and the SER server (`VAD_THRESHOLD`, `END_SILENCE_S`). Only after testing with Marcus.
6. **Later, not started:** the dinner scene, camera framing, a wizard model with lip-sync, narrative-design triggers (for example Dolfus finding his forgotten gift), and a pilot test with 1–2 participants, including consent for webcam and voice capture.

## Character prompt (already in the ConvAI dashboard)

Dolfus: elderly, kind, absent-minded wizard in a crooked tower by the Mirewood. He is hosting a celebration dinner for his new apprentice after their exams. Short spoken replies of 1–3 sentences, usually ending with a question. He stays in character and knows nothing about the real world. The prompt includes an instruction to use the face and voice notes subtly and never mention or quote them. If you change the bridge's wording, keep the prompt consistent with it.

## Working agreements

- Give concise, technically grounded explanations and practical steps.
- Don't rely on colour alone in any UI, debug output or diagram. Use text labels and markers.
- When a fact about the ConvAI SDK matters, check the docs at docs.convai.com rather than guessing. Its API changed between the legacy and current SDKs.
