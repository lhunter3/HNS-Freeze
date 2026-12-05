using Microsoft.Extensions.Logging;

namespace HNSFreeze;

/// <summary>Source-generated, allocation-free log messages.</summary>
internal static partial class Log
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "Config version {Version} is older than {Current}; delete the file to regenerate it with new options.")]
    public static partial void OutdatedConfig(ILogger logger, int version, int current);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Config: {Issue}")]
    public static partial void ConfigIssue(ILogger logger, string issue);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Player} frozen for {Seconds}s")]
    public static partial void PlayerFrozen(ILogger logger, string player, float seconds);
}
