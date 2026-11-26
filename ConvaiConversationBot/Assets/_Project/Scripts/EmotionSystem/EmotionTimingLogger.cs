using System;
using Convai.Runtime.Components;
using UnityEngine;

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
    private bool _emotionThisTurn;
    private bool _firstTextThisTurn;

    private void OnEnable()
    {
        if (_ser != null) _ser.PacketReceived += OnSpeechPacket;
        if (_character != null)
        {
            _character.OnSpeechStarted += OnCharacterSpeechStarted;
            _character.OnTranscriptReceived += OnCharacterTranscript;
        }
    }

    private void OnDisable()
    {
        if (_ser != null) _ser.PacketReceived -= OnSpeechPacket;
        if (_character != null)
        {
            _character.OnSpeechStarted -= OnCharacterSpeechStarted;
            _character.OnTranscriptReceived -= OnCharacterTranscript;
        }
    }

    private void OnSpeechPacket(SpeechPacket p)
    {
        switch (p.type)
        {
            case "speech_end":
                _lastSpeechEnd = DateTime.Now;
                _emotionThisTurn = false;
                Log(_lastSpeechEnd, "SER speech_end received");
                break;

            case "speech_emotion":
                _lastEmotion = DateTime.Now;
                _emotionThisTurn = true;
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
        _firstTextThisTurn = true;

        string verdict = _emotionThisTurn
            ? $"emotion arrived {Ms(now - _lastEmotion)} ms BEFORE character speech start"
            : "NO emotion for this turn yet (late or missing)";
        Log(now, $"TURN {_turn}: character started speaking, " +
                 $"{Ms(now - _lastSpeechEnd)} ms after SER speech_end; {verdict}");
        _emotionThisTurn = false;
    }

    private void OnCharacterTranscript(string text, bool final)
    {
        if (!_firstTextThisTurn) return;
        _firstTextThisTurn = false;
        Log(DateTime.Now, $"TURN {_turn}: first character text: \"{text}\"");
    }

    private static long Ms(TimeSpan span) => (long)span.TotalMilliseconds;

    private static void Log(DateTime at, string message) =>
        Debug.Log($"{Prefix} [{at:HH:mm:ss.fff}] {message}");
}
