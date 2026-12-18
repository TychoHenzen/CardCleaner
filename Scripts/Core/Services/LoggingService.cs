using System;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Core.Services;


[Service]
public class LoggingService : ILog
{
    // Frame 0 is CallerPrefix, 1 the method below, 2 the ILog helper and 3 the caller the prefix names.
    private const int CallerFrame = 3;

    public void LogMessage(string message) =>
        Write(LogLines.Message(LogLines.CallerPrefix(CallerFrame), message), false);

    public void LogWarning(string message) =>
        Write(LogLines.Warning(LogLines.CallerPrefix(CallerFrame), message), true);

    public void LogError(string message) =>
        Write(LogLines.Error(LogLines.CallerPrefix(CallerFrame), message), true);

    public void LogError(string message, Exception exception) =>
        Write(LogLines.Error(LogLines.CallerPrefix(CallerFrame), message, exception), true);

    // Called after GetCallerPrefix has returned, so overriding it does not change the frame the prefix names.
    protected virtual void Write(string line, bool isError)
    {
        if (isError)
            GD.PrintErr(line);
        else
            GD.Print(line);
    }
}
