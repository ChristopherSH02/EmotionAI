using System.Text;

namespace EmotionAI.Core
{
    /// <summary>
    /// Something that can describe its current state for the on-screen debug panel.
    /// Implemented by conversation-side components, read by the UI, so the UI never references them directly.
    /// </summary>
    public interface IDebugTextSource
    {
        /// <summary>Append a few lines describing the current state. Called every OnGUI frame.</summary>
        void AppendDebugText(StringBuilder sb);
    }
}
