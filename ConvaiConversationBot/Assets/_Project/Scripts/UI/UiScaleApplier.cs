using EmotionAI.Core;
using UnityEngine;

namespace EmotionAI.UI
{
    /// <summary>Applies the UI scale setting to this canvas by shrinking the CanvasScaler's reference
    /// resolution (smaller reference = larger UI). Keeps Scale With Screen Size and match 0.5.</summary>
    [RequireComponent(typeof(UnityEngine.UI.CanvasScaler))]
    public class UiScaleApplier : MonoBehaviour
    {
        [SerializeField] private AppSettingsSO _settings;
        [SerializeField] private Vector2 _baseReferenceResolution = new Vector2(1920f, 1080f);

        private UnityEngine.UI.CanvasScaler _scaler;

        private void Awake() => _scaler = GetComponent<UnityEngine.UI.CanvasScaler>();

        private void OnEnable()
        {
            if (_settings == null) return;
            _settings.Changed += Apply;
            Apply();
        }

        private void OnDisable()
        {
            if (_settings != null) _settings.Changed -= Apply;
        }

        private void Apply() => _scaler.referenceResolution = _baseReferenceResolution / Mathf.Max(0.1f, _settings.UiScale);
    }
}
