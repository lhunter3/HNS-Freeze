using Microsoft.Extensions.Logging;

namespace HNSFreeze;

/// <summary>Source-generated, allocation-free log messages.</summary>
internal static partial class Log
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Config written to {Path}")]
    public static partial void ConfigWritten(ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Information, Message = "Imported legacy config {Path}")]
    public static partial void LegacyConfigImported(ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Error, Message = "Config file {Path} could not be read or written")]
    public static partial void ConfigIoFailed(ILogger logger, string path, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Config: {Issue}")]
    public static partial void ConfigIssue(ILogger logger, string issue);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Player} frozen for {Seconds}s")]
    public static partial void PlayerFrozen(ILogger logger, string player, float seconds);
}
