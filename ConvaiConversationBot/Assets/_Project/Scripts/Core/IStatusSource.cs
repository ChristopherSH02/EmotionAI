namespace EmotionAI.Core
{
    /// <summary>
    /// Something the start screen can check (a server, the ConvAI connection, the microphone).
    /// Implemented by conversation-side components, read by the UI, so the UI never references them directly.
    /// Values are polled a few times per second; return cached strings to avoid allocations.
    /// </summary>
    public interface IStatusSource
    {
        /// <summary>Short name, e.g. "FER server (face)".</summary>
        string StatusLabel { get; }

        StatusLevel Level { get; }

        /// <summary>One line of detail, e.g. what is wrong and how to fix it.</summary>
        string Detail { get; }
    }
}
