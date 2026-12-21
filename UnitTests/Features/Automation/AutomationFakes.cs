using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Automation;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>A frame clock whose frames are over at once; it counts them and can act on each.</summary>
internal sealed class FakeClock : IFrameClock
{
    public int Frames { get; private set; }
    public int PhysicsFrames { get; private set; }
    public System.Action? OnFrame { get; set; }

    public Task NextFrame()
    {
        Frames++;
        OnFrame?.Invoke();
        return Task.CompletedTask;
    }

    public Task NextPhysicsFrame()
    {
        PhysicsFrames++;
        return Task.CompletedTask;
    }
}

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

/// <summary>A connection that hands out the queued byte chunks and keeps what it is sent.</summary>
internal sealed class FakeLink : IAutomationLink
{
    public Queue<byte[]> Incoming { get; } = new();
    public List<string> Sent { get; } = [];
    public bool Closed { get; set; }

    public byte[] Receive() => Incoming.TryDequeue(out var bytes) ? bytes : [];

    public void Send(byte[] bytes) => Sent.Add(System.Text.Encoding.UTF8.GetString(bytes));
}
