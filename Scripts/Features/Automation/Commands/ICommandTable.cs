using System.Threading.Tasks;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The command table of the automation agent. Every table starts with <c>help</c>.</summary>
public interface ICommandTable
{
    void Add(AutomationCommand command);

    /// <summary>Runs the request and gives its reply line; a failing command is its own error reply.</summary>
    Task<string> Execute(AutomationRequest request);
}

public static class CommandTables
{
    public static ICommandTable Create() => new CommandTable();
}
