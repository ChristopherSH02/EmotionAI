using UnityEngine;

namespace EmotionAI.Conversation
{
    /// <summary>
    /// How <see cref="JawBoneDriver"/> turns the lip-sync "Jaw_Open" blendshape into a jaw bone rotation.
    /// Character Creator rigs open the mouth mainly with the jaw bone; the blendshape alone barely parts the lips.
    /// </summary>
    [CreateAssetMenu(menuName = "EmotionAI/Jaw Driver", fileName = "JawDriver")]
    public class JawDriverSO : ScriptableObject
    {
        [Tooltip("Blendshape written by Convai lip-sync that says how far the mouth is open.")]
        [SerializeField] private string _blendShapeName = "Jaw_Open";
        [Tooltip("Jaw bone's local rotation axis that opens the mouth (chin down). CC4: local -Z.")]
        [SerializeField] private Vector3 _openAxis = new Vector3(0f, 0f, -1f);
        [Tooltip("Jaw rotation at fully open, in degrees.")]
        [Range(0f, 40f)] [SerializeField] private float _maxOpenDegrees = 20f;
        [Tooltip("Multiplier on the blendshape weight (0..1). Convai's CC4 map already scales Jaw_Open down to 0.55.")]
        [Range(0.5f, 4f)] [SerializeField] private float _gain = 2f;

        public string BlendShapeName => _blendShapeName;
        public Vector3 OpenAxis => _openAxis;
        public float MaxOpenDegrees => _maxOpenDegrees;
        public float Gain => _gain;
    }
}
