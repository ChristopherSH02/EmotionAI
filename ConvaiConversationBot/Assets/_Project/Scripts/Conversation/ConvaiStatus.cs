using Convai.Runtime.Adapters.Networking;
using Convai.Runtime.Components;
using EmotionAI.Core;
using UnityEngine;

namespace EmotionAI.Conversation
{
    /// <summary>
    /// Start-screen check for the ConvAI side: room connected and the character ready to talk.
    /// Convai integration code (references Convai types); the UI only sees <see cref="IStatusSource"/>.
    /// </summary>
    public class ConvaiStatus : MonoBehaviour, IStatusSource
    {
        private const string DetailReady = "Connected, character ready. Hold T to talk.";
        private const string DetailConnecting = "Connecting to ConvAI...";
        private const string DetailWaiting = "Connected, waiting for the character...";
        private const string DetailFailed = "Not connected. Check the internet connection and the API key (Convai > Settings).";
        private const string DetailMissing = "ConvaiRoomManager or character not assigned.";

        [SerializeField] private ConvaiRoomManager _roomManager;
        [SerializeField] private ConvaiCharacter _character;
        [Tooltip("After this long without a ready character, the check turns from 'connecting' into an error.")]
        [SerializeField] private float _connectTimeoutSeconds = 20f;

        public string StatusLabel => "ConvAI (Dolfus)";

        public StatusLevel Level
        {
            get
            {
                if (_roomManager == null || _character == null) return StatusLevel.Error;
                if (_roomManager.IsConnected && _character.IsCharacterReady) return StatusLevel.Ok;
                return Time.time < _connectTimeoutSeconds ? StatusLevel.Warning : StatusLevel.Error;
            }
        }

        public string Detail
        {
            get
            {
                if (_roomManager == null || _character == null) return DetailMissing;
                if (_roomManager.IsConnected) return _character.IsCharacterReady ? DetailReady : DetailWaiting;
                return Time.time < _connectTimeoutSeconds ? DetailConnecting : DetailFailed;
            }
        }
    }
}
