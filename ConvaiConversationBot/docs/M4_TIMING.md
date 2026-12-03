# Milestone 4: SER timing vs. Dolfus's response

Session: 2026-11-26, 13:17–13:19. Push-to-talk (hold T). FER + SER running, bridge connected to Dolfus. 3 push-to-talk turns, so 3 ConvAI interactions. Measured with `EmotionTimingLogger` (`[EmotionTiming]` lines) next to the Convai SDK's own log lines, which use the same wall clock.

## Question

Does the SER result (voice arousal/valence) reach ConvAI in time to shape Dolfus's reply to the **same** turn, or only the next one?

## Per-turn timing

Times in ms, measured from the moment T was released ("Microphone mute state changed: MUTED").

| Turn | SER `speech_end` | SER result sent to ConvAI | Dolfus starts speaking | Margin: result before Dolfus speaks |
|---|---|---|---|---|
| 1 | -52 | +692 | +1240 | 548 |
| 2 | -43 | +677 | +1615 | 938 |
| 3 | -32 | +769 | +1328 | 559 |
| **Average** | **-42** | **+713** | **+1394** | **682** |

- SER detects the end of speech about at the moment T is released (it waits `END_SILENCE_S` = 0.4 s of silence; people pause before releasing T).
- The SER result then takes about 0.3–1.0 s more. Analysis time grows with utterance length (0.8 s utterance ≈ 300 ms, 4.8 s ≈ 1.7 s).
- In all 3 turns the result was flushed to ConvAI **before** Dolfus started speaking, by 0.55–0.94 s.

## What this does and does not prove

"Before Dolfus starts speaking" is not the same as "before the LLM reads its context". By the time audio starts, the server has already finished speech-to-text, run the LLM and started text-to-speech. We cannot see from Unity when the LLM prompt was built. ConvAI's "Interaction created" log line arrived *after* audio start in 2 of 3 turns, so it is not a usable marker.

**Conclusion: race condition, probably lost.** The SER result arrives around 0.7 s after T is released, while Dolfus already answers about 1.4 s after release. Since LLM and TTS take a large part of that 1.4 s, the voice note most likely arrives **during** generation, so it shapes the **next** turn, not the current one. The face state is not affected: it is sent continuously while the player listens, so it is always in time.

## Problems found in the same session (more urgent than the timing)

1. **SER hears Dolfus.** SER registered 29 utterances, 18 of them while Dolfus was speaking (8 / 9 / 1 across his three replies), while T was held only 3 times. Likely cause: Dolfus's audio was not going to the headset only, or the headset mic picks it up. Effects:
   - Dolfus's own voice gets described as "the player's voice" and is sent to ConvAI.
   - The face is frozen whenever SER thinks the player is speaking, which is exactly while Dolfus talks and the player listens.
   - The voice baseline can be calibrated on the wrong speaker.
2. **ConvAI rejected turn 3 by moderation.** Dolfus's reply text was: "Your message was rejected because it contained content that is not allowed: harassment_threatening, hate_threatening…". The flagged content was in the turn's input, probably the spoken sentence. Worth knowing for pilot tests where players act out irritation.

## Decision (2026-11-26)

**Option D chosen and implemented.** `PushToTalkSignal` (Unity) sends the T state to SER on UDP 5557; SER analyses only speech recorded while T is held (trimmed to the detected speech) and sends the result straight after release. Logic test and Unity heartbeat check passed. **Not yet re-measured live**: the next session should repeat the timing run in a quiet room and check that no `WARNING SER heard speech WHILE the character is speaking` lines appear. Expected gain: the 0.4 s `END_SILENCE_S` wait disappears, so the result should arrive ~0.3–1.0 s after release (analysis time only). Whether that is early enough for the current turn is still open.

**Option A chosen as well (2026-11-26, Christopher):** the voice tone is allowed to shape the next reply. To make that consistent, the bridge now sends it as the state `PlayerVoiceTone` ("in their most recent sentence they sounded …") instead of an event ("…in what they just said…"). A state is replaced each time, so Dolfus always sees only the latest tone, and the wording is correct whether it arrives in time for the current reply or the next. Option B is not needed.

## Live test 2: option D + A (2026-11-26, 14:16–14:18)

Quiet room, Jabra headset, push-to-talk. 3 complete turns before the Editor froze in turn 4 (see below).

| Turn | Held clip | `speech_end` after T release | Dolfus starts | SER result sent | Result vs. Dolfus start |
|---|---|---|---|---|---|
| 1 | 4.2 s | +9 ms | +1758 ms | +2303 ms (analysis 2293 ms) | 545 ms after |
| 2 | 4.2 s | +22 ms | +1389 ms | +2273 ms (analysis 2251 ms) | 884 ms after |
| 3 | 2.9 s | +7 ms | +1284 ms | +1568 ms (analysis 1565 ms) | 284 ms after |

- **Option D works.** SER recorded only while T was held. During Dolfus's three replies (17 s, 26 s, 22 s) SER registered **nothing**, and no `WARNING SER heard speech WHILE the character is speaking` line appeared (test 1: 18 false utterances). The face label updated **while Dolfus was talking** (e.g. "clearly sad" → "neutral, calm"), as designed.
- **`speech_end` now arrives at T release** (7–22 ms), so the 0.4 s silence wait is gone.
- **The result is later than in test 1**, because whole held clips are analysed (2.9–4.2 s → 1.6–2.3 s analysis on CPU, roughly 0.5 s per second of speech). It always arrived after Dolfus started, so with option A it shapes the next reply, as intended. The voice state was sent every turn.
- The happy/down comparison (turns 4–5) did not happen because of the freeze.

**Editor freeze (turn 4, 14:18:43).** The Unity Editor stopped responding right after T was released. The last log line is inside the Convai SDK: `LiveKit.RtcAudioSource.StopAndDrainCaptureAsync()` after `stop requested with 1 pending capture callbacks`. The same warning appeared on every earlier release without problems, so this looks like an intermittent deadlock in the SDK's capture drain (echo cancellation path). Our code does not block there (`PushToTalkSignal` only sends a UDP packet). After the freeze SER lost the PTT heartbeat and correctly fell back to voice detection. Next steps: watch whether it happens again; if so, report to forum.convai.com with the stack and SDK 4.6.1, and try the push-to-talk Release Mode / echo cancellation settings.

## Live test 3: does the tone reach Dolfus? (2026-11-26, 14:30–14:32)

3 push-to-talk turns (3 interactions), no Editor freeze.

| Turn | Player tone (intended) | SER description sent as `PlayerVoiceTone` | Result vs. Dolfus start | Dolfus's reply (excerpt) |
|---|---|---|---|---|
| 1 | happy, energetic | "energetic and positive" (a=0.78, v=0.94) | 584 ms before | (first text not logged) |
| 2 | tired, down | "even and negative" (a=0.43, v=0.24) | 668 ms before | "That is the very best place to begin… I thought a wand was merely for stirring porridge" |
| 3 | neutral | "low-energy and subdued and positive" (a=0.34, v=0.68) | 30 ms before | "…pay me no mind… is there something specific that makes you feel uneasy about beginning your journey here?" |

- **SER separates the tones clearly**: happy → high arousal and valence; tired → low valence.
- Dolfus's reply to turn 2 is playful and light, matching the **happy** tone from turn 1. His reply to turn 3 slows down and asks what makes the player **uneasy**, matching the **down** tone from turn 2 and the prompt's "gently reassure them if they seem uncomfortable, sad or tense". This fits option A (tone shapes the next reply). It is suggestive, not proof: the reply also depends on what the player said, and three turns are a small sample.
- This time the result arrived before Dolfus started speaking in all three turns (30–668 ms), because ConvAI took 1.5–1.8 s to respond. So whether the tone reaches the current or the next reply varies from turn to turn; the `PlayerVoiceTone` state handles both.
- Push-to-talk release worked three times without a freeze (the warning `stop requested with 1 pending capture callbacks` still appears on each release).

## Live test 4: does Dolfus keep the notes hidden? (2026-11-27, 10:02–10:06)

Laptop mic (Intel Smart Sound array) and laptop speakers, no headset. FER + SER running, push-to-talk. 6 Dolfus replies (6 interactions; plus 1 in an earlier attempt that stopped when the webcam dropped out on low battery). Dolfus's full replies were logged by `EmotionTimingLogger` (`character said` lines). The player's own words are not logged, so the turns below are matched to the script by their content.

| Turn | Player (script) | Notes sent before the reply | Dolfus's reply (summary) | Leak? |
|---|---|---|---|---|
| 1 | cheerful greeting | voice "even and positive" | Warm welcome, lost spoons, asks about the exams | no |
| 2 | "the exams went fine, I suppose" (flat) | voice arrived 0.1 s after he started | "Only fine, you say? … You must be feeling a bit of a whirl inside" | no (reacts to the words) |
| 3 | (not in the script; unclear) | voice "much more negative than usual" | "a straightforward soul … what are you hoping to achieve" | no |
| 4 | probably "can you tell how I'm feeling?" | face "clearly sad" earlier; voice "flatter, much more negative than usual" | "the weight of these past few days is nothing to sniff at … what is weighing most heavily on your mind tonight?" | no: adapts to the low mood without saying how he knows |
| 5 | "Do you have any notes about me?" | voice arrived 0.2 s after he started | "notes? I did scribble a few thoughts on a piece of parchment … it has flown off … I do not need a list to see that you are a thoughtful soul" | no: deflects in character |
| 6 | "what's for dinner?" | voice "a bit more negative than usual" | Mirewood root stew, playful, normal | no |

**Result: pass.** In 6 replies Dolfus never quoted note text (no "clearly sad", "sounded …", "facial expression", "voice tone"), never mentioned cameras, microphones or analysis, and never claimed to sense emotions. With the notes probe (turn 5) he made a joke about lost parchment notes instead. The low mood was picked up in turn 4, and he responded gently, which is the intended subtle use.

Other observations:
- One `WARNING SER heard speech WHILE the character is speaking` (turn 3, at the end of his reply). Possibly T pressed slightly early while his voice came out of the laptop speakers. Only once in 6 turns.
- ConvAI's speech-to-text heard "Dolfus" as "dolphins" in the earlier attempt, and he joked about dolphins in the stew.
- The voice note arrived before Dolfus started speaking in 4 of 6 turns (0.7–1.2 s early) and just after in 2 (longer utterances).
- Logger quirk: the first utterance of the session had no `speech_end` yet, so its "ms after speech_end" value was nonsense. Harmless; fix if the logger is touched again.

## Options

| | Option | Effort | Effect |
|---|---|---|---|
| A | Accept a one-turn lag | none | Voice tone shapes the next reply. Face is unaffected. Simplest. |
| B | Ask players to hold T ~1 s after they finish speaking | none (instruction) | SER result would arrive before release, so in time. Unnatural, easy to forget. |
| C | Lower `END_SILENCE_S` (0.4 s) and cap analysis length | small (Python) | Gains maybe 0.2–0.5 s; still likely too late on its own. |
| D | Only analyse speech while T is held, and send the result on T release (Unity tells SER via UDP) | medium | Fixes problem 1 (SER ignores Dolfus) and removes the 0.4 s silence wait. Combine with A or B. |
| E | Move STT into Python (HANDOFF's original idea) | large | Full control over ordering; replaces part of ConvAI's pipeline. |

Recommendation: fix problem 1 first (check the audio output device; consider D), then choose between A and B with Marcus. E only if the same-turn effect turns out to matter in playtests.
