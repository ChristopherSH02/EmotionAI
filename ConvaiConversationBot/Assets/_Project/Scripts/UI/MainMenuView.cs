using System.Collections.Generic;
using EmotionAI.Core;
using TMPro;
using UnityEngine;

namespace EmotionAI.UI
{
    /// <summary>
    /// Start screen: live system check (one row per <see cref="IStatusSource"/>), Start and Settings.
    /// Shown when Play Mode starts; Escape opens it again. Starting is always allowed: missing parts
    /// are listed as a warning and simply not used.
    /// </summary>
    public class MainMenuView : MonoBehaviour
    {
        private const string SummaryAllOk = "All checks passed. Ready to start.";

        [SerializeField] private GameObject _menuPanel;
        [SerializeField] private SettingsView _settingsView;
        [SerializeField] private InputReader _input;
        [Tooltip("Raised with true while the start screen or settings are open (e.g. the debug panel hides).")]
        [SerializeField] private BoolEventChannelSO _menuVisibleChannel;

        [Header("System check")]
        [Tooltip("Components implementing IStatusSource (FER/SER receivers, ConvAI status, microphone).")]
        [SerializeField] private MonoBehaviour[] _statusSources;
        [SerializeField] private StatusRowView _rowTemplate;
        [SerializeField] private TMP_Text _summary;
        [SerializeField] private float _refreshSeconds = 0.5f;

        [Header("Buttons")]
        [SerializeField] private UnityEngine.UI.Button _startButton;
        [SerializeField] private UnityEngine.UI.Button _settingsButton;

        private readonly List<StatusRowView> _rows = new List<StatusRowView>();
        private float _nextRefresh;
        private int _shownProblems = -1;

        private void Awake()
        {
            _rowTemplate.gameObject.SetActive(false);
            foreach (MonoBehaviour behaviour in _statusSources)
            {
                if (behaviour is not IStatusSource source)
                {
                    Debug.LogWarning($"[MainMenu] {behaviour} does not implement IStatusSource; skipped.", this);
                    continue;
                }
                StatusRowView row = Instantiate(_rowTemplate, _rowTemplate.transform.parent);
                row.gameObject.SetActive(true);
                row.Bind(source);
                _rows.Add(row);
            }

            _startButton.onClick.AddListener(CloseMenu);
            _settingsButton.onClick.AddListener(OpenSettings);
            _settingsView.BackRequested += OpenMenu;
        }

        private void OnEnable()
        {
            if (_input != null) _input.MenuPressed += OnMenuPressed;
        }

        private void OnDisable()
        {
            if (_input != null) _input.MenuPressed -= OnMenuPressed;
        }

        private void Start() => OpenMenu();

        private void Update()
        {
            if (!_menuPanel.activeSelf || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + _refreshSeconds;
            RefreshChecks();
        }

        private void RefreshChecks()
        {
            int problems = 0;
            foreach (StatusRowView row in _rows)
            {
                row.Refresh();
                if (row.Source.Level != StatusLevel.Ok) problems++;
            }
            if (problems == _shownProblems) return;
            _shownProblems = problems;
            _summary.text = problems == 0
                ? SummaryAllOk
                : $"{problems} check(s) need attention. You can still start; missing parts are simply not used.";
        }

        private void OnMenuPressed()
        {
            if (_settingsView.gameObject.activeSelf) OpenMenu();
            else if (_menuPanel.activeSelf) CloseMenu();
            else OpenMenu();
        }

        private void OpenMenu()
        {
            _settingsView.gameObject.SetActive(false);
            _menuPanel.SetActive(true);
            _nextRefresh = 0f;
            RaiseVisible(true);
        }

        private void OpenSettings()
        {
            _menuPanel.SetActive(false);
            _settingsView.gameObject.SetActive(true);
            RaiseVisible(true);
        }

        private void CloseMenu()
        {
            _menuPanel.SetActive(false);
            _settingsView.gameObject.SetActive(false);
            RaiseVisible(false);
        }

        private void RaiseVisible(bool visible)
        {
            if (_menuVisibleChannel != null) _menuVisibleChannel.Raise(visible);
        }
    }
}
