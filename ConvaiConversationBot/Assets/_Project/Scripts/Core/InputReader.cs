using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EmotionAI.Core
{
    /// <summary>
    /// The one place that reads our own input actions (docs/ARCHITECTURE.md section 5) and turns them
    /// into C# events. Push-to-talk (T) is still handled by the Convai SDK itself.
    /// </summary>
    public class InputReader : MonoBehaviour
    {
        [Tooltip("Opens/closes the menu. Default: UI/Cancel (Escape) from InputSystem_Actions.")]
        [SerializeField] private InputActionReference _menuAction;

        /// <summary>Raised when the menu key (Escape) is pressed.</summary>
        public event Action MenuPressed;

        private void OnEnable()
        {
            if (_menuAction == null) return;
            _menuAction.action.performed += OnMenuPerformed;
            _menuAction.action.Enable();
        }

        private void OnDisable()
        {
            if (_menuAction == null) return;
            _menuAction.action.performed -= OnMenuPerformed;
        }

        private void OnMenuPerformed(InputAction.CallbackContext _) => MenuPressed?.Invoke();
    }
}
