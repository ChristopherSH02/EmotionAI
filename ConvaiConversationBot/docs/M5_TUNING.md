# Milestone 5: tuning proposal

Starting point for the tuning session with Marcus. Evidence comes from the Milestone 3 and 4 test logs (2026-11-26). Nothing below has been changed yet. Each change should be tried one at a time and logged as before → after in `PLAN.md`.

## How to test cheaply

Face and voice can be tuned **without ConvAI**: empty the bridge's **Character** field (or let Claude do it), run both servers and Play Mode, and act out a fixed script. Claude reads the `[Emotion …]` log lines and counts label changes. This costs **0 interactions**. Only the final check (3–4 turns with Dolfus, with Character assigned again) uses interactions.

Suggested face script (about 60 s, looking at the screen as if listening):
1. 15 s calm, neutral face
2. 10 s smile
3. 15 s neutral again
4. 10 s frown or sad face
5. 10 s neutral, glancing away twice briefly

**Timing the script:** a stopwatch did not work in the first baseline run (labels could not be matched to phases). Next time Claude plays spoken cues through the headset ("Neutral face… Smile… Neutral… Sad face… Glance away…") and logs the exact time of each cue, so each label can be matched to its phase.

## Findings and proposed changes

| # | Problem (evidence) | Cause | Options | Recommendation |
|---|---|---|---|---|
| 1 | **Neutral face reads as "clearly sad"**. In the Step 2 monitor check, a neutral face showed sad 30 % and angry 20 %; in live test 3, the face label switched neutral ↔ "clearly sad" 6 times in 2 minutes while the player was mostly calm. | `EmotionServer.py`: neutral × `NEUTRAL_SUPPRESSION` (0.7), other emotions × `EMOTION_AMPLIFICATION` (1.5), then values above 10 raised to the power 1.1. Example: raw neutral 50 / sad 25 → neutral ≈ 50, sad ≈ 54, so sad wins. Sad wins as soon as it is more than about half of neutral. | a) `NEUTRAL_SUPPRESSION` 0.7 → 0.9 or 1.0. b) Bridge only reports a non-neutral emotion if it beats neutral by a margin. c) Per-player face baseline (like the voice baseline). | **a) first** (one number, Marcus's file). Try 0.9, then 1.0 if still too sad. |
| 2 | **Face label flickers**, including short "not visible (looking away)" moments: about 15 label changes in 130 s in live test 3. Each change is sent to ConvAI. | FER loses the face for a frame or two (head turn, lighting); `faceHoldSeconds` = 1.5 s is short. | a) `faceHoldSeconds` 1.5 → 2.5 s. b) Bridge keeps the last label while the face is missing for less than ~3 s. | **b) + maybe a)**. b) is a small bridge change. |
| 3 | **Voice descriptions jump** between neighbouring sentences ("much more negative" then "much warmer"). | `slightDelta` 0.07 / `clearDelta` 0.15 are small compared with the normal spread between one person's sentences (about 0.2–0.3 in arousal and valence). | `slightDelta` → 0.10, `clearDelta` → 0.20. | Try it; needs ~10 sentences to judge. |
| 4 | **Baseline can include a non-push-to-talk sentence.** In live test 3 the baseline was already 1/3 before the first push-to-talk turn (SER was still in fallback voice-detection mode for a few seconds). | SER results are used for the baseline in both modes. | Bridge ignores SER results that arrive while Unity is in push-to-talk mode but T was not held, or SER marks results with the mode they came from. | Small fix; low priority. |
| 5 | **SER result 1.6–2.3 s after T release** with long held clips (0.5 s of analysis per second of speech on CPU). | Whole held clip analysed. | Analyse only the last ~3 s of the clip (`MAX_UTTERANCE_S` for push-to-talk). | Low priority with option A (tone shapes the next reply anyway). |

Not relevant any more: `VAD_THRESHOLD` and `END_SILENCE_S` from the original HANDOFF list only matter in SER's fallback mode now; with push-to-talk, T decides the utterance.

## Results: cued face runs (2026-11-27)

Test mode ("Send emotions to Dolfus" off, 0 interactions), FER only, laptop webcam. Spoken cues from the laptop speakers, each cue written into the Unity Console so labels line up with phases. The bridge's new `_logFaceCandidates` option (off by default) logs every candidate label with its neutral/sad/happy/angry shares.

| Run | Setting | Neutral phases | Sad face | Candidates / labels sent |
|---|---|---|---|---|
| A | `NEUTRAL_SUPPRESSION` 0.7 | neutral | **not detected** | – / 8 (cue timing drifted ~2 s, fixed for later runs) |
| A2 | 0.7 | neutral vs sad ~45/45 %, flipping every ~1 s; one false "clearly sad" sent | messy: sad, "strongly happy" (70–91 %), "not visible" | ~55 / 12 |
| B | **0.9** | solid neutral (90–94 %) | "clearly sad" → "strongly sad", held the whole phase | ~20 / 8, all correct for their phase |

- **Finding 1: fixed** by `NEUTRAL_SUPPRESSION` 0.7 → 0.9 (commit `eec6161`). A real sad face (sad 46–62 %, neutral ≤ 26 %) still wins against neutral.
- **Finding 2 (glances):** in run B, a 1.5 s glance was still sent as "not visible (looking away)" and back to neutral 1.5 s later. Change made: the bridge needs `_lookAwayHoldSeconds` = 3 s before it sends "not visible"; other labels keep 1.5 s. **Not tested live yet** (run C skipped): next cued run should show no "not visible" for 1.5 s glances, and one for a 5 s look-away.
- New observation: labels also flicker at the intensity boundaries ("strongly happy" at 60 % vs "clearly happy" at 59 %). Each flip is a new label sent to ConvAI after the hold. Possible later fix: a small hysteresis on the 0.35 / 0.6 share thresholds.

## Questions for Marcus

1. Was the strong boost of non-neutral emotions (point 1) deliberate, e.g. for a different setup or camera? Is he OK with reducing it for the dinner scene?
2. What should Dolfus react to: only clear emotions (fewer, stronger notes), or subtle changes too?
3. Does he have a preferred voice baseline length (currently the first 3 sentences)?
