using System.Globalization;
using System.Text.Json;

namespace Quotalis.Core.Usage;

/// <summary>
/// Reads the Gemini group's plan limits from <c>agy usage --json</c> (the Antigravity CLI). The command answers with
/// <c>command.data.groups[]</c>, each holding <c>buckets[]</c> such as
/// <c>{"id":"gemini-5h","window":"5h","remaining_fraction":0.66,"reset_time":"2026-12-22T06:55:47Z"}</c>.
/// Antigravity reports what is left; Quotalis shows what is used, so 0.66 left becomes 34% used. A bucket nobody has
/// touched has no <c>reset_time</c>, so it gets no countdown. Only the Gemini group is read: the Claude and GPT models
/// inside Antigravity have their own pool, which is not Gemini's plan.
/// </summary>
public static class AgyUsageParser
{
    public const int FiveHourMinutes = 300;
    public const int WeeklyMinutes = 7 * 24 * 60;

    /// <summary>The Gemini 5-hour and weekly readings; false when the answer has neither (signed out, an error).</summary>
    public static bool TryParse(string json, DateTimeOffset observedAt, out CodexRateLimit? fiveHour, out CodexRateLimit? weekly)
    {
        fiveHour = null;
        weekly = null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("command", out var command) || command.ValueKind != JsonValueKind.Object
                || !command.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object
                || !data.TryGetProperty("groups", out var groups) || groups.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            foreach (var group in groups.EnumerateArray())
            {
                if (group.ValueKind != JsonValueKind.Object || !IsGeminiGroup(group)
                    || !group.TryGetProperty("buckets", out var buckets) || buckets.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var bucket in buckets.EnumerateArray())
                {
                    if (bucket.ValueKind != JsonValueKind.Object
                        || !bucket.TryGetProperty("remaining_fraction", out var left) || left.ValueKind != JsonValueKind.Number)
                    {
                        continue;
                    }

                    var used = Math.Clamp((1 - left.GetDouble()) * 100, 0, 100);
                    var resets = bucket.TryGetProperty("reset_time", out var r) && r.ValueKind == JsonValueKind.String
                        && DateTimeOffset.TryParse(r.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at)
                            ? at
                            : (DateTimeOffset?)null;
                    switch (Window(bucket))
                    {
                        case "5h":
                            fiveHour = new CodexRateLimit(used, FiveHourMinutes, resets, observedAt);
                            break;
                        case "weekly":
                            weekly = new CodexRateLimit(used, WeeklyMinutes, resets, observedAt);
                            break;
                    }
                }

                break;
            }
        }
        catch (JsonException)
        {
            return false;
        }

        return fiveHour is not null || weekly is not null;
    }

    private static bool IsGeminiGroup(JsonElement group) =>
        group.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String
        && (name.GetString() ?? string.Empty).StartsWith("Gemini", StringComparison.OrdinalIgnoreCase);

    private static string? Window(JsonElement bucket)
    {
        if (bucket.TryGetProperty("window", out var w) && w.ValueKind == JsonValueKind.String)
        {
            return w.GetString()?.ToLowerInvariant();
        }

        // Fall back to the id ("gemini-5h", "gemini-weekly") should the window field ever go.
        var id = bucket.TryGetProperty("id", out var i) && i.ValueKind == JsonValueKind.String ? i.GetString() ?? string.Empty : string.Empty;
        return id.EndsWith("-5h", StringComparison.OrdinalIgnoreCase) ? "5h"
            : id.EndsWith("-weekly", StringComparison.OrdinalIgnoreCase) ? "weekly"
            : null;
    }
}
