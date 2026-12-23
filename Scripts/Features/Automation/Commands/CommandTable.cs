using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace CardCleaner.Scripts.Features.Automation;

internal sealed class CommandTable : ICommandTable
{
    private readonly Dictionary<string, AutomationCommand> _commands = new(StringComparer.Ordinal);

    public CommandTable() =>
        Add(new AutomationCommand("help", "lists every command with its arguments",
            _ => Task.FromResult<JsonNode?>(Help())));

    public void Add(AutomationCommand command) => _commands.Add(command.Name, command);

    public async Task<string> Execute(AutomationRequest request)
    {
        if (!_commands.TryGetValue(request.Command, out var command))
            return AutomationProtocol.Failure(request.Id, $"unknown command \"{request.Command}\"; try \"help\"");
        try
        {
            return AutomationProtocol.Success(request.Id, await command.Run(request.Args));
        }
        catch (AutomationException e)
        {
            return AutomationProtocol.Failure(request.Id, e.Message);
        }
        catch (Exception e)
        {
            // Any failure inside one command is that command's reply; the agent keeps serving the next one.
            return AutomationProtocol.Failure(request.Id, $"{request.Command} failed: {e.GetType().Name}: {e.Message}");
        }
    }

    private JsonObject Help()
    {
        var help = new JsonObject();
        foreach (var command in _commands.Values.OrderBy(c => c.Name, StringComparer.Ordinal))
            help[command.Name] = command.Usage;
        return help;
    }
}
