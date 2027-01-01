using System.Text.Json.Nodes;

// The conversations of one server. Codex (from protocol 2026-07-28) and Antigravity share one process between all their
// conversations, and Codex between its sub-agents too; each tools/call then names its conversation in _meta. Each one has
// its own SessionState: bound window, observation, aimed field, agreements, routines under review, clipboard loan. Without
// a name (Claude starts one server per conversation), the calls keep the state the server started with. Requests are
// still handled one at a time.
static partial class McpServer
{
    internal sealed class Conversations(SessionState unnamed, Func<long>? clock = null)
    {
        // Codex: the exact conversation or sub-agent. Antigravity: the root conversation, for its sub-agents too.
        static readonly string[] MetaKeys = ["threadId", "antigravity.google/root_conversation_id"];
        internal const int MaxKept = 32;
        internal static readonly long IdleMs = (long)TimeSpan.FromHours(1).TotalMilliseconds;
        readonly Func<long> clock = clock ?? (() => Environment.TickCount64);
        readonly Dictionary<string, (SessionState State, long Used)> named = new(StringComparer.Ordinal);

        internal static string? NameOf(string raw)
        {
            try
            {
                if (ParseRequest(raw) is not JsonObject message || Text(message["method"]) != "tools/call" || (message["params"] as JsonObject)?["_meta"] is not JsonObject meta) return null;
                return MetaKeys.Select(key => Text(meta[key])).FirstOrDefault(id => !string.IsNullOrEmpty(id));
            }
            catch (Exception error) when (UnreadableRequest(error)) { return null; }
        }

        public SessionState For(string raw)
        {
            if (NameOf(raw) is not { } name) return unnamed;
            var now = clock();
            // A conversation whose text is still in the clipboard keeps its state until the user's content is back.
            foreach (var old in named.Where(c => c.Key != name && now - c.Value.Used >= IdleMs && !Clipboard.LentBy(c.Value.State)).Select(c => c.Key).ToList()) named.Remove(old);
            var state = named.TryGetValue(name, out var known) ? known.State : new SessionState(unnamed.Agent);
            named[name] = (state, now);
            if (named.Count > MaxKept)
                named.Remove(named.Where(c => c.Key != name && !Clipboard.LentBy(c.Value.State)).MinBy(c => c.Value.Used).Key);
            return state;
        }
    }
}
