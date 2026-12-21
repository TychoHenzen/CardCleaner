using System;
using System.Collections.Generic;
using System.Globalization;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>How a run asks for automation, and what an automated run does with the mouse.</summary>
public static class AutomationLaunchRules
{
    public const string PortArgument = "--automation-port=";

    /// <summary>The requested port, or null. Only debug builds honour the argument.</summary>
    public static int? RequestedPort(bool debugBuild, IEnumerable<string> userArgs) =>
        debugBuild ? ParsePort(userArgs) : null;

    public static int? ParsePort(IEnumerable<string> userArgs)
    {
        foreach (var arg in userArgs)
        {
            if (!arg.StartsWith(PortArgument, StringComparison.Ordinal))
                continue;
            var text = arg[PortArgument.Length..];
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var port)
                   && port is > 0 and < 65536
                ? port
                : null;
        }

        return null;
    }

    /// <summary>
    ///     Whether an automated run must leave the pointer visible instead of the wanted mode. Captured and confined
    ///     modes clip and warp the system cursor, which is shared across desktops, so only a hidden one is kept.
    /// </summary>
    public static bool KeepsPointerVisible(bool automated, bool wantsHidden) => automated && !wantsHidden;
}
