using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Automation;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>The agent's queue: bytes cut into lines, run in order and answered on their own connection.</summary>
[TestSuite]
public class AutomationInboxTest
{
    [TestCase]
    public void ALineAndACharacterSplitOverTwoReceivesRunOnce()
    {
        var run = new List<string>();
        var link = new FakeLink();
        var bytes = Utf8("{\"cmd\": \"é\"}\r\n\n{\"cmd\": \"b\"}\n");
        var cut = System.Array.IndexOf(bytes, (byte)0xC3) + 1;
        link.Incoming.Enqueue(bytes[..cut]);
        link.Incoming.Enqueue(bytes[cut..]);
        var inbox = Echo(run);
        inbox.Add(link);

        inbox.Pump();
        AssertThat(run.Count).IsEqual(0);
        inbox.Pump();

        AssertThat(string.Join("|", run)).IsEqual("é|b");
        AssertThat(string.Join("|", link.Sent)).IsEqual("é\n|b\n");
    }

    [TestCase]
    public void ACommandStillRunningHoldsBackTheNextAndKeepsItsClosedLink()
    {
        var first = new TaskCompletionSource<string>();
        var run = new List<string>();
        var inbox = AutomationInboxes.Create(request =>
        {
            run.Add(request.Command);
            return request.Command == "a" ? first.Task : Task.FromResult("b done");
        });
        var link = new FakeLink();
        link.Incoming.Enqueue(Utf8("{\"cmd\": \"a\"}\n{\"cmd\": \"b\"}\n"));
        inbox.Add(link);

        inbox.Pump();
        link.Closed = true;
        inbox.Pump();
        AssertThat(string.Join("|", run)).IsEqual("a");
        first.SetResult("a done");

        AssertThat(string.Join("|", run)).IsEqual("a|b");
        AssertThat(string.Join("|", link.Sent.Select(s => s.Trim()))).IsEqual("a done|b done");
    }

    [TestCase]
    public void ABadLineAndAThrowingCommandAreErrorRepliesAndTheQueueGoesOn()
    {
        var link = new FakeLink();
        link.Incoming.Enqueue(Utf8("nonsense\n{\"cmd\": \"boom\"}\n"));
        var inbox = AutomationInboxes.Create(_ => throw new System.InvalidOperationException("broke"));
        inbox.Add(link);

        inbox.Pump();

        AssertThat(link.Sent.Count).IsEqual(2);
        AssertThat(link.Sent[0]).Contains("not JSON");
        AssertThat(link.Sent[1]).Contains("InvalidOperationException: broke");
    }

    [TestCase]
    public void AClosedLinkWithNothingQueuedIsForgotten()
    {
        var link = new FakeLink { Closed = true };
        var run = new List<string>();
        var inbox = Echo(run);
        inbox.Add(link);

        inbox.Pump();
        link.Incoming.Enqueue(Utf8("{\"cmd\": \"late\"}\n"));
        inbox.Pump();

        AssertThat(run.Count).IsEqual(0);
    }

    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    private static IAutomationInbox Echo(List<string> run) =>
        AutomationInboxes.Create(request =>
        {
            run.Add(request.Command);
            return Task.FromResult(request.Command);
        });
}
