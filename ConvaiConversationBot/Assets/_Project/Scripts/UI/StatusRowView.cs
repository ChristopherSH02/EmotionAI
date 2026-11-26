using EmotionAI.Core;
using TMPro;
using UnityEngine;

namespace EmotionAI.UI
{
    /// <summary>One line of the start-screen system check. The state is shown as a text marker
    /// ("[ OK ]", "[ WAIT ]", "[ MISSING ]") with colour only as an extra cue.</summary>
    public class StatusRowView : MonoBehaviour
    {
        private static readonly Color OkColor = new Color(0.45f, 0.85f, 0.45f);
        private static readonly Color WarningColor = new Color(1f, 0.8f, 0.3f);
        private static readonly Color ErrorColor = new Color(1f, 0.45f, 0.45f);

        [SerializeField] private TMP_Text _marker;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private TMP_Text _detail;

        private IStatusSource _source;
        private StatusLevel _shownLevel;
        private string _shownDetail;
        private bool _shownOnce;

        public IStatusSource Source => _source;

        public void Bind(IStatusSource source)
        {
            _source = source;
            _label.text = source.StatusLabel;
            _shownOnce = false;
            Refresh();
        }

        /// <summary>Updates the texts only when something changed (no per-refresh allocations).</summary>
        public void Refresh()
        {
            if (_source == null) return;
            StatusLevel level = _source.Level;
            string detail = _source.Detail;
            if (_shownOnce && level == _shownLevel && ReferenceEquals(detail, _shownDetail)) return;

            _shownOnce = true;
            _shownLevel = level;
            _shownDetail = detail;
            _detail.text = detail;
            switch (level)
            {
                case StatusLevel.Ok:
                    _marker.text = "[ OK ]";
                    _marker.color = OkColor;
                    break;
                case StatusLevel.Warning:
                    _marker.text = "[ WAIT ]";
                    _marker.color = WarningColor;
                    break;
                default:
                    _marker.text = "[ MISSING ]";
                    _marker.color = ErrorColor;
                    break;
            }
        }
    }
}
