using System;
using Convai.Runtime.Components;
using UnityEngine;

namespace EmotionAI.Conversation
{
    /// <summary>
    /// Milestone 4 measurement only: logs wall-clock timestamps for the SER packets and for the
    /// character's response, so one sorted Console log shows whether the voice emotion reaches
    /// ConvAI before the character answers the same turn.
    /// Timestamps use the same HH:mm:ss.fff wall clock as the Convai SDK log lines, so both can be
    /// read side by side ("Player stopped speaking", "Interaction created").
    /// All lines start with [EmotionTiming] and use text labels only.
    /// </summary>
    public class EmotionTimingLogger : MonoBehaviour
    {
        private const string Prefix = "[EmotionTiming]";

        [SerializeField] private SERReceiver _ser;
        [Tooltip("The character whose response start is measured. Leave empty to log only the SER side.")]
        [SerializeField] private ConvaiCharacter _character;

        private int _turn;
        private DateTime _lastSpeechEnd;
        private DateTime _lastEmotion;
        private DateTime _lastCharacterStop;   // emotions after this belong to the next character turn
        private bool _characterSpeaking;

        private void OnEnable()
        {
            _lastCharacterStop = DateTime.Now;
            if (_ser != null) _ser.PacketReceived += OnSpeechPacket;
            if (_character != null)
            {
                _character.OnSpeechStarted += OnCharacterSpeechStarted;
                _character.OnSpeechStopped += OnCharacterSpeechStopped;
                _character.OnTranscriptReceived += OnCharacterTranscript;
            }
        }

        private void OnDisable()
        {
            if (_ser != null) _ser.PacketReceived -= OnSpeechPacket;
            if (_character != null)
            {
                _character.OnSpeechStarted -= OnCharacterSpeechStarted;
                _character.OnSpeechStopped -= OnCharacterSpeechStopped;
                _character.OnTranscriptReceived -= OnCharacterTranscript;
            }
        }

        private void OnSpeechPacket(SpeechPacket p)
        {
            switch (p.type)
            {
                case "speech_start":
                    if (_characterSpeaking)
                        Log(DateTime.Now, "WARNING SER heard speech WHILE the character is speaking " +
                                          "(character voice reaching the mic, or someone else talking)");
                    break;

                case "speech_end":
                    _lastSpeechEnd = DateTime.Now;
                    Log(_lastSpeechEnd, "SER speech_end received");
                    break;

                case "speech_emotion":
                    _lastEmotion = DateTime.Now;
                    Log(_lastEmotion, $"SER speech_emotion received + flushed to ConvAI " +
                                      $"(utterance {p.duration:F1}s, analysis {p.latency_ms:F0} ms, " +
                                      $"{Ms(_lastEmotion - _lastSpeechEnd)} ms after speech_end)");
                    break;
            }
        }

        private void OnCharacterSpeechStarted()
        {
            DateTime now = DateTime.Now;
            _turn++;
            _characterSpeaking = true;

            // Any emotion since the character last stopped speaking belongs to this turn.
            string verdict = _lastEmotion > _lastCharacterStop
                ? $"latest emotion arrived {Ms(now - _lastEmotion)} ms BEFORE character speech start"
                : "NO emotion since the last character turn (late or missing)";
            Log(now, $"TURN {_turn}: character started speaking; {verdict}");
        }

        private void OnCharacterSpeechStopped()
        {
            _characterSpeaking = false;
            _lastCharacterStop = DateTime.Now;
            Log(_lastCharacterStop, $"TURN {_turn}: character stopped speaking");
        }

        private void OnCharacterTranscript(string text, bool final)
        {
            // Final lines give the full reply, so it can be checked for leaked face/voice notes.
            // The text usually arrives before speech starts, so it belongs to the upcoming turn.
            if (!final) return;
            int turn = _characterSpeaking ? _turn : _turn + 1;
            Log(DateTime.Now, $"TURN {turn}: character said: \"{text}\"");
        }

        private static long Ms(TimeSpan span) => (long)span.TotalMilliseconds;

        private static void Log(DateTime at, string message) =>
            Debug.Log($"{Prefix} [{at:HH:mm:ss.fff}] {message}");
    }
}
