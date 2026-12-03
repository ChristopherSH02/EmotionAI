using Convai.Runtime.Components;
using Convai.Domain.Types;
using EmotionAI.Core;
using UnityEngine;

namespace EmotionAI.Conversation
{
    /// <summary>
    /// Applies the microphone chosen in the settings menu to ConvAI (through the SDK's own runtime
    /// settings service, the same path as Convai's built-in settings panel) and reports the microphone
    /// as a start-screen check. Empty name = Windows default microphone.
    /// </summary>
    public class ConvaiMicrophoneSetting : MonoBehaviour, IStatusSource
    {
        [SerializeField] private ConvaiManager _convaiManager;
        [SerializeField] private AppSettingsSO _settings;

        private string _detail = "";
        private StatusLevel _level = StatusLevel.Warning;

        public string StatusLabel => "Microphone (ConvAI)";
        public StatusLevel Level => _level;
        public string Detail => _detail;

        private void OnEnable()
        {
            if (_settings != null) _settings.Changed += Apply;
        }

        private void Start() => Apply();

        private void OnDisable()
        {
            if (_settings != null) _settings.Changed -= Apply;
        }

        private void Apply()
        {
            string wanted = _settings != null ? _settings.MicrophoneName : "";
            string[] devices = Microphone.devices;

            if (devices.Length == 0)
            {
                SetStatus(StatusLevel.Error, "No microphone found. Plug in the headset and restart Play Mode.");
                return;
            }

            bool found = string.IsNullOrEmpty(wanted) || System.Array.IndexOf(devices, wanted) >= 0;
            if (!found)
            {
                SetStatus(StatusLevel.Warning, $"\"{wanted}\" not found; ConvAI uses the Windows default. Pick another in Settings.");
                wanted = "";
            }

            if (_convaiManager == null || !_convaiManager.TryGetRuntimeSettingsService(out var service))
            {
                SetStatus(StatusLevel.Warning, "ConvAI settings service not available yet; microphone not applied.");
                return;
            }

            // The SDK's device id is the device name (name#2 for duplicates); empty = default device.
            service.Apply(new ConvaiRuntimeSettingsPatch { PreferredMicrophoneDeviceId = wanted });
            if (found)
                SetStatus(StatusLevel.Ok, string.IsNullOrEmpty(wanted) ? "Windows default microphone." : wanted);
        }

        private void SetStatus(StatusLevel level, string detail)
        {
            _level = level;
            _detail = detail;
        }
    }
}
