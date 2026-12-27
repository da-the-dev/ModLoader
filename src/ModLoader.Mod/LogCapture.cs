using MelonLoader;
using MelonLoader.Logging;
using ModLoader.Core;

namespace ModLoader.Mod;

/// <summary>Copies everything mods write to the MelonLoader log into a buffer for the log view.</summary>
internal static class LogCapture
{
    private const int LinesToKeep = 200;

    public static LogBuffer Start()
    {
        var buffer = new LogBuffer(LinesToKeep);
        MelonLogger.MsgDrawingCallbackHandler += (ColorARGB _, ColorARGB _, string source, string text) =>
            Add(buffer, LogLevel.Info, source, text);
        MelonLogger.WarningCallbackHandler += (source, text) => Add(buffer, LogLevel.Warning, source, text);
        MelonLogger.ErrorCallbackHandler += (source, text) => Add(buffer, LogLevel.Error, source, text);
        return buffer;
    }

    private static void Add(LogBuffer buffer, LogLevel level, string? source, string text)
    {
        // MelonLoader's own lines have no source.
        buffer.Add(new LogLine(DateTime.Now, level, source ?? "MelonLoader", text));
    }
}
