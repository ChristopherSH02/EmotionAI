using System.Reflection;
using Convai.Runtime.Room;
using EmotionAI.Core;
using UnityEngine;

namespace EmotionAI.Conversation
{
    /// <summary>
    /// Blocks push-to-talk while a menu is open, so pressing T on the start screen or in Settings does not
    /// start a ConvAI turn (and spend an interaction).
    /// The Convai SDK (4.6.1, still in 5.0.0) has no public switch for this: ConvaiManager reads ConvaiRoomManager's push-to-talk
    /// key every frame and re-enables its own controller. So while the menu is visible this component sets that
    /// key to None and restores it afterwards. A key held when the menu opens is released normally.
    /// If an SDK update renames the private field, it logs one warning and does nothing.
    /// </summary>
    public class PushToTalkMenuBlock : MonoBehaviour
    {
        private static readonly FieldInfo KeyField =
            typeof(ConvaiRoomManager).GetField("_pushToTalkKey", BindingFlags.Instance | BindingFlags.NonPublic);

        [SerializeField] private ConvaiRoomManager _roomManager;
        [SerializeField] private BoolEventChannelSO _menuVisibleChannel;

        private KeyCode _originalKey = KeyCode.None;
        private bool _blocked;

        private void OnEnable()
        {
            if (_roomManager == null || _menuVisibleChannel == null) return;
            if (KeyField == null || KeyField.FieldType != typeof(KeyCode))
            {
                Debug.LogWarning("[PushToTalkMenuBlock] ConvaiRoomManager._pushToTalkKey not found (SDK changed?); " +
                                 "T is not blocked while menus are open.", this);
                enabled = false;
                return;
            }
            _menuVisibleChannel.Raised += SetBlocked;
            SetBlocked(_menuVisibleChannel.Value);
        }

        private void OnDisable()
        {
            if (_menuVisibleChannel != null) _menuVisibleChannel.Raised -= SetBlocked;
            SetBlocked(false);
        }

        private void SetBlocked(bool block)
        {
            if (block == _blocked || _roomManager == null) return;
            if (block)
            {
                _originalKey = (KeyCode)KeyField.GetValue(_roomManager);
                KeyField.SetValue(_roomManager, KeyCode.None);
            }
            else
            {
                KeyField.SetValue(_roomManager, _originalKey);
            }
            _blocked = block;
        }
    }
}
