using System.Text.Json.Nodes;
using CardCleaner.Scripts.Features.Automation;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>The automation wire format.</summary>
[TestSuite]
public class AutomationProtocolTest
{
    [TestCase]
    public void ParseReadsIdCommandAndArgs()
    {
        var request = AutomationProtocol.Parse("{\"id\": 7, \"cmd\": \"walk_to\", \"args\": {\"stop\": 1.5}}");

        AssertThat(request.Id!.GetValue<int>()).IsEqual(7);
        AssertThat(request.Command).IsEqual("walk_to");
        AssertThat(request.Args.Number("stop", 0)).IsEqual(1.5);
    }

    [TestCase]
    public void ParseWithoutArgsGivesAnEmptyObject() =>
        AssertThat(AutomationProtocol.Parse("{\"cmd\": \"ping\"}").Args.Count).IsEqual(0);

    [TestCase("not json", "not JSON")]
    [TestCase("[1, 2]", "must be a JSON object")]
    [TestCase("{\"id\": 1}", "needs a \"cmd\" string")]
    [TestCase("{\"cmd\": \"ping\", \"args\": 3}", "\"args\" must be an object")]
    public void ParseRejectsMalformedLines(string line, string message)
    {
        AutomationException? thrown = null;
        try
        {
            AutomationProtocol.Parse(line);
        }
        catch (AutomationException e)
        {
            thrown = e;
        }

        AssertThat(thrown?.Message).Contains(message);
    }

    [TestCase]
    public void RepliesEchoTheIdAndCarryResultOrError()
    {
        var ok = JsonNode.Parse(AutomationProtocol.Success(JsonValue.Create(3), new JsonObject { ["x"] = 1 }))!;
        var failed = JsonNode.Parse(AutomationProtocol.Failure(JsonValue.Create("a"), "no player"))!;

        AssertThat(ok["id"]!.GetValue<int>()).IsEqual(3);
        AssertBool(ok["ok"]!.GetValue<bool>()).IsTrue();
        AssertThat(ok["result"]!["x"]!.GetValue<int>()).IsEqual(1);
        AssertBool(failed["ok"]!.GetValue<bool>()).IsFalse();
        AssertThat(failed["error"]!.GetValue<string>()).IsEqual("no player");
    }
}
