using System.Collections.Generic;
using System.Text;
using EmotionAI.Core;
using UnityEngine;

namespace EmotionAI.UI
{
    /// <summary>
    /// On-screen text panel showing what the emotion system sees and sends.
    /// Each source (FER/SER receivers, emotion bridge) writes its own lines through <see cref="IDebugTextSource"/>,
    /// so this panel never references conversation code. Text-only status (no colour coding).
    /// </summary>
    public class EmotionDebugPanel : MonoBehaviour
    {
        [Tooltip("Components implementing IDebugTextSource, shown top to bottom (FER, SER, emotion bridge).")]
        [SerializeField] private MonoBehaviour[] _sources;
        [Tooltip("Settings menu: 'Show emotion debug panel' and UI scale. Empty = use Show below.")]
        [SerializeField] private AppSettingsSO _settings;
        [Tooltip("Hidden while this channel's value is true (menus open), because OnGUI always draws on top.")]
        [SerializeField] private BoolEventChannelSO _menuVisibleChannel;
        [SerializeField] private bool _show = true;
        [SerializeField] private int _fontSize = 16;

        private readonly List<IDebugTextSource> _textSources = new List<IDebugTextSource>();
        private readonly StringBuilder _sb = new StringBuilder();
        private GUIStyle _style;

        private void Awake()
        {
            foreach (MonoBehaviour behaviour in _sources)
            {
                if (behaviour is IDebugTextSource source) _textSources.Add(source);
                else Debug.LogWarning($"[EmotionDebugPanel] {behaviour} does not implement IDebugTextSource; skipped.", this);
            }
        }

        // Debug-only: OnGUI string formatting allocates. Acceptable for a test overlay; turn off in Settings.
        private void OnGUI()
        {
            bool show = _settings != null ? _settings.ShowDebugPanel : _show;
            if (!show || (_menuVisibleChannel != null && _menuVisibleChannel.Value)) return;
            float scale = _settings != null ? _settings.UiScale : 1f;
            _style ??= new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft,
                wordWrap = true,
                padding = new RectOffset(12, 12, 10, 10)
            };
            _style.fontSize = Mathf.RoundToInt(_fontSize * scale);

            _sb.Clear();
            _sb.AppendLine("EMOTION DEBUG");
            foreach (IDebugTextSource source in _textSources)
            {
                _sb.AppendLine();
                source.AppendDebugText(_sb);
            }

            GUI.Box(new Rect(10, 10, 520 * scale, 330 * scale), _sb.ToString(), _style);
        }
    }
}
