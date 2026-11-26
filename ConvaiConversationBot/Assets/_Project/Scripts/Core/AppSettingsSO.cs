using System;
using System.IO;
using UnityEngine;

namespace EmotionAI.Core
{
    /// <summary>
    /// Player settings changed from the settings menu (the one SO type that may change at runtime,
    /// see docs/ARCHITECTURE.md section 2). The serialized fields are only the defaults; runtime values
    /// live in a non-serialized copy, are saved to JSON on every change, and raise <see cref="Changed"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "EmotionAI/App Settings", fileName = "AppSettings")]
    public class AppSettingsSO : ScriptableObject
    {
        private const string FileName = "settings.json";

        [Header("Defaults (used when no saved settings exist)")]
        [SerializeField] private bool _sendEmotionsToCharacter = true;
        [SerializeField] private bool _showDebugPanel = true;
        [SerializeField] private float _uiScale = 1f;

        [Header("Limits")]
        [SerializeField] private float _minUiScale = 0.75f;
        [SerializeField] private float _maxUiScale = 1.5f;

        [NonSerialized] private AppSettingsData _data;

        /// <summary>Raised after any setting changed.</summary>
        public event Action Changed;

        public float MinUiScale => _minUiScale;
        public float MaxUiScale => _maxUiScale;

        public bool SendEmotionsToCharacter
        {
            get => Data.sendEmotionsToCharacter;
            set { if (Data.sendEmotionsToCharacter == value) return; Data.sendEmotionsToCharacter = value; Commit(); }
        }

        public bool ShowDebugPanel
        {
            get => Data.showDebugPanel;
            set { if (Data.showDebugPanel == value) return; Data.showDebugPanel = value; Commit(); }
        }

        /// <summary>Microphone name for ConvAI; empty = Windows default.</summary>
        public string MicrophoneName
        {
            get => Data.microphoneName;
            set { value ??= ""; if (Data.microphoneName == value) return; Data.microphoneName = value; Commit(); }
        }

        public float UiScale
        {
            get => Data.uiScale;
            set
            {
                value = Mathf.Clamp(value, _minUiScale, _maxUiScale);
                if (Mathf.Approximately(Data.uiScale, value)) return;
                Data.uiScale = value;
                Commit();
            }
        }

        private AppSettingsData Data => _data ??= Load();

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        private AppSettingsData Defaults() => new AppSettingsData
        {
            sendEmotionsToCharacter = _sendEmotionsToCharacter,
            showDebugPanel = _showDebugPanel,
            uiScale = _uiScale
        };

        private AppSettingsData Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return Defaults();
                var loaded = JsonUtility.FromJson<AppSettingsData>(File.ReadAllText(FilePath));
                if (loaded == null || loaded.version != AppSettingsData.CurrentVersion)
                {
                    Debug.LogWarning($"[AppSettings] {FilePath} is missing or from another version; using defaults.");
                    return Defaults();
                }
                loaded.uiScale = Mathf.Clamp(loaded.uiScale, _minUiScale, _maxUiScale);
                loaded.microphoneName ??= "";
                return loaded;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[AppSettings] Could not read {FilePath} ({e.Message}); using defaults.");
                return Defaults();
            }
        }

        private void Commit()
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(_data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[AppSettings] Could not save {FilePath} ({e.Message}).");
            }
            Changed?.Invoke();
        }
    }
}
