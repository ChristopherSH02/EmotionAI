using System;

namespace EmotionAI.Core
{
    /// <summary>Saved player settings (JSON in Application.persistentDataPath). Plain data, no Unity objects.</summary>
    [Serializable]
    public class AppSettingsData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public bool sendEmotionsToCharacter = true;
        public bool showDebugPanel = true;
        /// <summary>Microphone name for ConvAI; empty = Windows default.</summary>
        public string microphoneName = "";
        public float uiScale = 1f;
    }
}
