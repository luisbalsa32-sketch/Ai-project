using System.Diagnostics;

namespace AIGame.Core;

/// <summary>
/// Debug-build logging. Calls to <see cref="Write"/> are removed by the compiler in Release, including the
/// evaluation of their (interpolated string) argument, so Release builds neither log nor allocate for logging.
/// </summary>
public static class DebugLog
{
    /// <summary>
    /// Whether the frequent lines (every hit, every death) are written. They would flood the output and distort the
    /// overlay's allocation readout, so they are off by default; Debug builds toggle them with
    /// <see cref="GameConfig.Controls.DebugToggleVerboseLog"/>.
    /// </summary>
    public static bool VerboseEnabled { get; set; } = GameConfig.DebugTools.VerboseLogByDefault;

    /// <summary>Writes one line to the debug output (Debug builds only).</summary>
    [Conditional("DEBUG")]
    public static void Write(string message) => Debug.WriteLine(message);
}
