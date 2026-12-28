using System.Text.Json.Nodes;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Automation;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>Runs one command line against a table and parses the reply.</summary>
internal static class Replies
{
    public static async Task<JsonNode> Run(this ICommandTable table, string command, JsonObject? args = null)
    {
        var line = new JsonObject { ["id"] = 1, ["cmd"] = command, ["args"] = args ?? new JsonObject() };
        return JsonNode.Parse(await table.Execute(AutomationProtocol.Parse(line.ToJsonString())))!;
    }

    public static string Result(this JsonNode reply) => reply["result"]!.ToJsonString();

    public static string Error(this JsonNode reply) => reply["error"]!.GetValue<string>();
}
