using Quotalis.Core.Models;
using Quotalis.Core.Providers;
using Quotalis.Core.Storage;
using Quotalis.Core.Usage;

namespace Quotalis.Core.Demo;

/// <summary>
/// Mock data for <c>--demo</c>. It only ever lives in an in-memory database and in-memory providers,
/// so it can never leak into the real usage history.
/// </summary>
public static class DemoData
{
    /// <summary>Demo plan usage: 68% of the current window (as the demo snapshot reports), 41% of the week.</summary>
    public static Plan.PlanUsage ClaudePlan(DateTimeOffset now) => new(
        new Plan.PlanWindow(68, now.AddHours(2).AddMinutes(14)),
        new Plan.PlanWindow(41, now.AddDays(4).AddHours(3)),
        now);

    public const string ClaudeModel = "claude-opus-5-5";
    public const string CodexModel = "gpt-5-codex";
    public const string GeminiModel = "gemini-4-neon-high";
    /// <summary>Fills the (in-memory) history with about 26 weeks of plausible, uneven usage.</summary>
    public static void SeedHistory(UsageHistoryService history, TimeProvider time)
    {
        var random = new Random(1847);
        var today = history.Today;
        var events = new List<UsageEvent>();
        var zoneOffset = time.GetLocalNow().Offset;

        for (var back = 181; back >= 0; back--)
        {
            var day = today.AddDays(-back);
            var weekend = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            var activity = weekend ? 0.25 : 0.85;
            if (back > 0 && random.NextDouble() > activity)
            {
                continue;
            }

            // Today is pinned so screenshots show the documented demo values.
            var claudeTarget = back == 0 ? 2_683_950 : (long)(random.NextDouble() * random.NextDouble() * 3_400_000);
            var codexTarget = back == 0 ? 618_950 : (random.NextDouble() < 0.55 ? (long)(random.NextDouble() * 1_100_000) : 0);
            AddDay(events, AiProviderKind.Claude, ClaudeModel, day, zoneOffset, claudeTarget, random, sessions: back == 0 ? 3 : 1 + random.Next(4));
            AddDay(events, AiProviderKind.Codex, CodexModel, day, zoneOffset, codexTarget, random, sessions: back == 0 ? 2 : 1 + random.Next(2));
            {
                var geminiTarget = back == 0 ? 412_300 : (random.NextDouble() < 0.45 ? (long)(random.NextDouble() * 1_400_000) : 0);
                AddDay(events, AiProviderKind.Gemini, GeminiModel, day, zoneOffset, geminiTarget, random, sessions: back == 0 ? 2 : 1 + random.Next(2));
            }
        }

        foreach (var chunk in events.Chunk(4000))
        {
            history.Ingest(chunk);
        }
    }

    public static AiUsageSnapshot ClaudeSnapshot(UsageHistoryService history) => Snapshot(history, AiProviderKind.Claude) with
    {
        LimitPercent = 68,
        LimitWindowMinutes = 300,
        CurrentProject = "quotalis",
        IsActive = true,
    };

    public static AiUsageSnapshot CodexSnapshot(UsageHistoryService history) => Snapshot(history, AiProviderKind.Codex) with
    {
        LimitPercent = 31,
        LimitWindowMinutes = 300,
        LimitResetsAt = DateTimeOffset.UtcNow.AddHours(3).AddMinutes(40),
        WeeklyLimitPercent = 12,
        WeeklyLimitResetsAt = DateTimeOffset.UtcNow.AddDays(5),
        CurrentProject = "api-gateway",
    };

    /// <summary>Plan figures as Antigravity's CLI reports them (agy usage --json).</summary>
    public static AiUsageSnapshot GeminiSnapshot(UsageHistoryService history) => Snapshot(history, AiProviderKind.Gemini) with
    {
        LimitPercent = 34,
        LimitWindowMinutes = 300,
        LimitResetsAt = DateTimeOffset.UtcNow.AddHours(1).AddMinutes(13),
        WeeklyLimitPercent = 8,
        WeeklyLimitResetsAt = DateTimeOffset.UtcNow.AddDays(6).AddHours(20),
    };

    private static AiUsageSnapshot Snapshot(UsageHistoryService history, AiProviderKind kind)
    {
        var totals = history.GetTodayTotals(kind);
        return new AiUsageSnapshot
        {
            Provider = kind,
            State = ProviderState.Ready,
            Day = history.Today,
            Today = totals.Tokens,
            ApiValueUsd = totals.DisplayValueUsd,
            SessionsToday = totals.Sessions,
            CurrentModel = totals.Latest?.Model,
            LastActivity = totals.Latest?.Timestamp,
        };
    }

    private static void AddDay(List<UsageEvent> events, AiProviderKind provider, string model, DateOnly day, TimeSpan offset, long target, Random random, int sessions)
    {
        if (target <= 0)
        {
            return;
        }

        const int perDay = 12;
        var remaining = target;
        for (var i = 0; i < perDay && remaining > 0; i++)
        {
            var share = i == perDay - 1 ? remaining : Math.Min(remaining, (long)(target / perDay * (0.6 + random.NextDouble() * 0.8)));
            remaining -= share;

            // Typical agent traffic: mostly cache reads, a little fresh input, some output.
            var cacheRead = (long)(share * 0.86);
            var cacheWrite = (long)(share * 0.07);
            var output = (long)(share * 0.03);
            var input = share - cacheRead - cacheWrite - output;
            var time = new DateTimeOffset(day.ToDateTime(new TimeOnly(9, 0)), offset).AddMinutes(i * 37 + random.Next(20));
            events.Add(new UsageEvent(
                provider,
                $"demo:{provider}:{day:yyyyMMdd}:{i}",
                time,
                model,
                new TokenCounts(input, output, cacheWrite, 0, cacheRead),
                $"demo-session-{i % sessions}",
                provider == AiProviderKind.Claude ? "quotalis" : "api-gateway"));
        }
    }
}

/// <summary>An AI provider that serves a fixed demo snapshot and one sample activity.</summary>
public sealed class DemoAiProvider : IAiUsageProvider
{
    private readonly TimeProvider _time;
    private ITimer? _timer;

    public DemoAiProvider(AiUsageSnapshot snapshot, TimeProvider? time = null)
    {
        Snapshot = snapshot;
        _time = time ?? TimeProvider.System;
    }

    public event Action<AiUsageSnapshot>? SnapshotChanged;

    public event Action<AiActivity>? Activity;

    public AiProviderKind Kind => Snapshot.Provider;

    public AiUsageSnapshot Snapshot { get; }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        SnapshotChanged?.Invoke(Snapshot);
        if (Kind == AiProviderKind.Claude)
        {
            _timer = _time.CreateTimer(
                _ => Activity?.Invoke(new AiActivity(Kind, AiActivityKind.SessionStarted, "Claude Code session started", "quotalis")),
                null,
                TimeSpan.FromSeconds(14),
                Timeout.InfiniteTimeSpan);
        }

        return Task.CompletedTask;
    }

    public void Dispose() => _timer?.Dispose();
}
