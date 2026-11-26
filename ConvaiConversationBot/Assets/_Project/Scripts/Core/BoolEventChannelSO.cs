using System;
using UnityEngine;

namespace EmotionAI.Core
{
    /// <summary>
    /// Event channel carrying one bool (e.g. "menu visible"), so systems in different assemblies can react
    /// without referencing each other (docs/ARCHITECTURE.md section 3). <see cref="Value"/> holds the last
    /// raised value for listeners that subscribe late; it is runtime state and is not saved in the asset.
    /// </summary>
    [CreateAssetMenu(menuName = "EmotionAI/Bool Event Channel", fileName = "BoolEventChannel")]
    public class BoolEventChannelSO : ScriptableObject
    {
        [NonSerialized] private bool _value;

        public event Action<bool> Raised;

        public bool Value => _value;

        public void Raise(bool value)
        {
            _value = value;
            Raised?.Invoke(value);
        }

        // Reset between Play Mode sessions in the Editor (domain reload may be disabled).
        private void OnEnable() => _value = false;
    }
}
