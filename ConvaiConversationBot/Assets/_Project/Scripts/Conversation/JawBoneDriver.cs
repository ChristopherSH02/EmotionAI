using UnityEngine;

namespace EmotionAI.Conversation
{
    /// <summary>
    /// Rotates the character's jaw bone from the "Jaw_Open" blendshape that Convai lip-sync writes, so the lips
    /// actually part when the character talks. Runs in LateUpdate, after the Animator (the jaw is not part of the
    /// Humanoid avatar, so animations never move it).
    /// </summary>
    public class JawBoneDriver : MonoBehaviour
    {
        [Tooltip("Face mesh that receives the lip-sync blendshapes (CC_Base_Body).")]
        [SerializeField] private SkinnedMeshRenderer _source;
        [Tooltip("Jaw bone (CC_Base_JawRoot). Lower teeth and tongue are its children.")]
        [SerializeField] private Transform _jaw;
        [SerializeField] private JawDriverSO _settings;

        private int _blendShapeIndex = -1;
        private Quaternion _restRotation;

        private void Awake()
        {
            if (_source == null || _jaw == null || _settings == null)
            {
                Debug.LogError($"{nameof(JawBoneDriver)}: source mesh, jaw bone or settings missing; disabled.", this);
                enabled = false;
                return;
            }
            _blendShapeIndex = _source.sharedMesh.GetBlendShapeIndex(_settings.BlendShapeName);
            if (_blendShapeIndex < 0)
            {
                Debug.LogWarning($"{nameof(JawBoneDriver)}: blendshape '{_settings.BlendShapeName}' not found on " +
                                 $"{_source.name}; disabled.", this);
                enabled = false;
                return;
            }
            _restRotation = _jaw.localRotation;
        }

        private void LateUpdate()
        {
            float open = Mathf.Clamp01(_source.GetBlendShapeWeight(_blendShapeIndex) / 100f * _settings.Gain);
            _jaw.localRotation = _restRotation * Quaternion.AngleAxis(open * _settings.MaxOpenDegrees, _settings.OpenAxis);
        }
    }
}
