using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Automation;

internal sealed class AutomationInbox(Func<AutomationRequest, Task<string>> execute) : IAutomationInbox
{
    private readonly List<Connection> _connections = [];
    private readonly Queue<(Connection Connection, string Line)> _pending = new();
    private bool _running;

    public void Add(IAutomationLink link) => _connections.Add(new Connection(link));

    public void Pump()
    {
        foreach (var connection in _connections)
        {
            foreach (var line in connection.Lines(connection.Link.Receive()))
                _pending.Enqueue((connection, line));
        }

        _connections.RemoveAll(c => c.Link.Closed && _pending.All(p => p.Connection != c));
        if (!_running && _pending.Count > 0)
            _ = RunQueue();
    }

    private async Task RunQueue()
    {
        _running = true;
        try
        {
            while (_pending.Count > 0)
            {
                var (connection, line) = _pending.Dequeue();
                connection.Link.Send(Encoding.UTF8.GetBytes(await Reply(line) + "\n"));
            }
        }
        finally
        {
            _running = false;
        }
    }

    // Runs one line. A failure of any kind becomes an error reply, so one bad command never stops the queue.
    private async Task<string> Reply(string line)
    {
        try
        {
            return await execute(AutomationProtocol.Parse(line));
        }
        catch (AutomationException e)
        {
            return AutomationProtocol.Failure(null, e.Message);
        }
        catch (Exception e)
        {
            ILog.Error($"automation: command failed: {e}");
            return AutomationProtocol.Failure(null, $"{e.GetType().Name}: {e.Message}");
        }
    }

    // One link's bytes cut into lines; a character or a line split over two receives waits for its rest.
    private sealed class Connection(IAutomationLink link)
    {
        private readonly StringBuilder _buffer = new();
        private readonly Decoder _decoder = Encoding.UTF8.GetDecoder();

        public IAutomationLink Link { get; } = link;

        public IReadOnlyList<string> Lines(byte[] bytes)
        {
            var chars = new char[_decoder.GetCharCount(bytes, 0, bytes.Length)];
            _decoder.GetChars(bytes, 0, bytes.Length, chars, 0);
            _buffer.Append(chars);

            var text = _buffer.ToString();
            var end = text.LastIndexOf('\n');
            if (end < 0)
                return [];
            _buffer.Clear().Append(text[(end + 1)..]);
            return text[..end].Split('\n').Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l.Trim()).ToList();
        }
    }
}
