using System.Globalization;
using System.Text.Json;
using Quotalis.Core.Models;

namespace Quotalis.Core.Usage;

/// <summary>
/// Extracts usage metadata from Google Antigravity transcripts
/// (<c>~/.gemini/antigravity/brain/&lt;conversation&gt;/.system_generated/logs/transcript.jsonl</c>).
/// Reads step index, time, model and token counters only; message and tool content is never decoded.
/// <list type="bullet">
/// <item>Only finished steps that carry token counts count (<c>status</c> "DONE" with a numeric <c>input_tokens</c>):
/// model replies (<c>PLANNER_RESPONSE</c>) and the compaction call (<c>CHECKPOINT</c>).</item>
/// <item>Antigravity's <c>input_tokens</c> is uncached input only and <c>cache_read_tokens</c> is separate (it is
/// often larger than <c>input_tokens</c>), so nothing is subtracted. There are no cache writes.</item>
/// <item>A compaction step names no model: it inherits the previous step's, which also survives incremental reads
/// through <see cref="LastModel"/>. Each step keeps its own model, so a model switch mid-conversation is priced and
/// shown per step.</item>
/// </list>
/// </summary>
public sealed class GeminiLogParser
{
    /// <summary>Lines without this marker carry no usage and are skipped without being decoded.</summary>
    public static readonly string[] RequiredMarkers = ["\"input_tokens\""];

    private readonly string _conversationId;

    public GeminiLogParser(string conversationId, string? lastModel = null)
    {
        _conversationId = conversationId;
        LastModel = lastModel;
    }

    /// <summary>Model of the newest step read so far (persisted as the file's cursor state).</summary>
    public string? LastModel { get; private set; }

    /// <summary>The conversation folder's name: the two folders above <c>.system_generated\logs</c>.</summary>
    public static string ConversationIdFromPath(string path) =>
        new DirectoryInfo(Path.GetDirectoryName(path) ?? path).Parent?.Parent?.Name ?? Path.GetFileNameWithoutExtension(path);

    public bool TryParse(string line, out UsageEvent usageEvent)
    {
        usageEvent = null!;
        try
        {
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (root.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.String && m.GetString() is { Length: > 0 } model)
            {
                LastModel = model;
            }

            if (!root.TryGetProperty("status", out var status) || status.ValueKind != JsonValueKind.String || status.GetString() != "DONE"
                || !root.TryGetProperty("input_tokens", out var input) || input.ValueKind != JsonValueKind.Number
                || !root.TryGetProperty("created_at", out var created) || created.ValueKind != JsonValueKind.String
                || !DateTimeOffset.TryParse(created.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var timestamp))
            {
                return false;
            }

            var tokens = new TokenCounts(
                Input: input.GetInt64(),
                Output: Number(root, "output_tokens"),
                CacheWrite5m: 0,
                CacheWrite1h: 0,
                CacheRead: Number(root, "cache_read_tokens"));
            if (tokens.IsZero)
            {
                return false;
            }

            var step = root.TryGetProperty("step_index", out var s) && s.ValueKind == JsonValueKind.Number ? s.GetInt64().ToString(CultureInfo.InvariantCulture)
                : timestamp.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
            usageEvent = new UsageEvent(
                AiProviderKind.Gemini,
                $"{_conversationId}:{step}",
                timestamp,
                LastModel ?? "unknown",
                tokens,
                _conversationId,
                Project: null);
            return true;
        }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidOperationException)
        {
            return false;
        }
    }

    private static long Number(JsonElement root, string name) =>
        root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var n) ? n : 0;
}
