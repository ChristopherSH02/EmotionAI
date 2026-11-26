using System;
using System.Collections.Generic;
using EmotionAI.Core;
using TMPro;
using UnityEngine;

namespace EmotionAI.UI
{
    /// <summary>Settings panel. Reads and writes <see cref="AppSettingsSO"/> only; the systems that
    /// use a setting listen to the asset's Changed event themselves.</summary>
    public class SettingsView : MonoBehaviour
    {
        private const string DefaultMicrophoneOption = "Windows default";

        [SerializeField] private AppSettingsSO _settings;
        [SerializeField] private UnityEngine.UI.Toggle _sendEmotionsToggle;
        [SerializeField] private UnityEngine.UI.Toggle _debugPanelToggle;
        [SerializeField] private TMP_Dropdown _microphoneDropdown;
        [SerializeField] private UnityEngine.UI.Button _smallerButton;
        [SerializeField] private UnityEngine.UI.Button _largerButton;
        [SerializeField] private TMP_Text _uiScaleValue;
        [SerializeField] private float _uiScaleStep = 0.1f;
        [SerializeField] private UnityEngine.UI.Button _backButton;

        private readonly List<string> _microphoneNames = new List<string>();

        /// <summary>Raised when the player presses Back.</summary>
        public event Action BackRequested;

        private void Awake()
        {
            _sendEmotionsToggle.onValueChanged.AddListener(on => _settings.SendEmotionsToCharacter = on);
            _debugPanelToggle.onValueChanged.AddListener(on => _settings.ShowDebugPanel = on);
            _microphoneDropdown.onValueChanged.AddListener(OnMicrophoneChosen);
            _smallerButton.onClick.AddListener(() => ChangeScale(-_uiScaleStep));
            _largerButton.onClick.AddListener(() => ChangeScale(_uiScaleStep));
            _backButton.onClick.AddListener(() => BackRequested?.Invoke());
        }

        private void OnEnable()
        {
            _sendEmotionsToggle.SetIsOnWithoutNotify(_settings.SendEmotionsToCharacter);
            _debugPanelToggle.SetIsOnWithoutNotify(_settings.ShowDebugPanel);
            FillMicrophones();
            ShowScale();
        }

        private void FillMicrophones()
        {
            _microphoneNames.Clear();
            _microphoneNames.Add("");
            _microphoneNames.AddRange(Microphone.devices);

            var options = new List<string> { DefaultMicrophoneOption };
            options.AddRange(Microphone.devices);
            _microphoneDropdown.ClearOptions();
            _microphoneDropdown.AddOptions(options);

            int selected = _microphoneNames.IndexOf(_settings.MicrophoneName);
            _microphoneDropdown.SetValueWithoutNotify(selected < 0 ? 0 : selected);
        }

        private void OnMicrophoneChosen(int index) =>
            _settings.MicrophoneName = index >= 0 && index < _microphoneNames.Count ? _microphoneNames[index] : "";

        private void ChangeScale(float delta)
        {
            _settings.UiScale += delta;
            ShowScale();
        }

        private void ShowScale()
        {
            _uiScaleValue.text = $"{Mathf.RoundToInt(_settings.UiScale * 100f)} %";
            _smallerButton.interactable = _settings.UiScale > _settings.MinUiScale + 0.001f;
            _largerButton.interactable = _settings.UiScale < _settings.MaxUiScale - 0.001f;
        }
    }
}
