// `NexusCompare watch --port 5056`: the bench's Observer (low-level mouse and keyboard hooks, foreground events, the
// foreground and the cursor sampled every 2 ms) served over TCP, for an agent run where no bench drives the trial:
// WindowsAgentArena with bench/waa-agent. The agent sends "begin" before its actions of one step and "end" after them;
// "end" answers the Intrusion of that stretch as one JSON line. The "user's window" of a measure is the window that was
// in front at "begin" (what the person would have been looking at), the park point the cursor's place at "begin".
// One client at a time; a new connection ends the previous one's measure.
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace NexusCompare;

internal static class Watch
{
    public static int Run(int port)
    {
        using var observer = new Observer();
        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        var gate = new object();
        var measuring = false;
        while (true)
        {
            using var client = listener.AcceptTcpClient();
            client.NoDelay = true;
            using var stream = client.GetStream();
            using var reader = new StreamReader(stream, new UTF8Encoding(false));
            using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            try
            {
                string? line;
                while ((line = reader.ReadLine()) is not null)
                {
                    lock (gate)
                    {
                        if (line.Trim() == "begin")
                        {
                            if (measuring) observer.End();
                            Native.GetCursorPos(out var cursor);
                            var front = Native.GetForegroundWindow();
                            observer.Begin(front, cursor);
                            measuring = true;
                            writer.WriteLine(JsonSerializer.Serialize(new { ok = true, front = Native.Describe(front) }));
                        }
                        else if (line.Trim() == "end")
                        {
                            if (!measuring) { writer.WriteLine("{\"ok\":false,\"error\":\"no measure\"}"); continue; }
                            var i = observer.End();
                            measuring = false;
                            // UserWindowDeactivations is left out: it is read from the bench's own user window, and any
                            // other window's GWLP_USERDATA means nothing here.
                            var held = i.SampledAway is { Count: > 0 } || !i.ForegroundKept;
                            writer.WriteLine(JsonSerializer.Serialize(new
                            {
                                ok = true,
                                injectedMouseEvents = i.InjectedMouseEvents,
                                injectedKeyEvents = i.InjectedKeyEvents,
                                maxCursorDistance = i.MaxCursorDistance,
                                cursorBackAtPark = i.CursorBackAtPark,
                                foregroundChanges = i.ForegroundChanges,
                                foregroundKept = i.ForegroundKept,
                                foregroundAtEnd = i.ForegroundAtEnd,
                                sampledAway = i.SampledAway,
                                heldForeground = held,
                                keyLog = observer.KeyLog,
                            }));
                        }
                        else writer.WriteLine("{\"ok\":false,\"error\":\"begin or end\"}");
                    }
                }
            }
            catch (IOException) { }
            lock (gate) { if (measuring) { observer.End(); measuring = false; } }
        }
    }
}
