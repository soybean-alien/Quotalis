using Quotalis.Core.Diagnostics;
using Quotalis.Core.Models;
using Quotalis.Core.Storage;
using Quotalis.Core.Usage;

namespace Quotalis.Core.Providers.Gemini;

/// <summary>
/// Google Antigravity (Gemini) usage from its conversation transcripts in <c>~/.gemini/antigravity/brain</c>.
/// Each conversation folder holds both <c>transcript.jsonl</c> and <c>transcript_full.jsonl</c> with the same steps,
/// plus other <c>.jsonl</c> files without usage: only <c>transcript.jsonl</c> is read, so nothing counts twice.
/// Antigravity keeps no plan usage on disk. The plan's 5-hour and weekly percentages come from its CLI
/// (<c>agy usage --json</c>, see <see cref="AgyUsageParser"/>), read at start, every 2 minutes and a few seconds after
/// each new turn. Without the CLI the column has tokens, cost and model, and no plan percentage.
/// </summary>
public sealed class GeminiUsageProvider : LogFileUsageProvider
{
    public const string TranscriptName = "transcript.jsonl";

    private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan AfterTurnDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MinGap = TimeSpan.FromSeconds(15);

    private readonly Func<CancellationToken, Task<string?>>? _planSource;
    private readonly CodexLimitPublisher? _publisher;
    private readonly object _planGate = new();
    private readonly CancellationTokenSource _planCts = new();
    private CodexRateLimit? _limit;
    private CodexRateLimit? _weekly;
    private ITimer? _pollTimer;
    private ITimer? _resetTimer;
    private DateTimeOffset? _lastPoll;
    private DateTimeOffset? _seenActivity;
    private bool _polling;
    private bool _stopped;

    /// <param name="planSource">Returns <c>agy usage --json</c>'s output, or null; null here turns plan reading off.</param>
    /// <param name="publisher">Optional: writes the readings to <c>gemini-plan.json</c> and <c>gemini-limit-log.jsonl</c> for other programs.</param>
    public GeminiUsageProvider(string rootDirectory, UsageHistoryService history, UsageDatabase database, TimeProvider? time = null,
        Func<CancellationToken, Task<string?>>? planSource = null, CodexLimitPublisher? publisher = null)
        : base(AiProviderKind.Gemini, rootDirectory, history, database, time)
    {
        _planSource = planSource;
        _publisher = publisher;
    }

    protected override string LogDirectory => Path.Combine(RootDirectory, "brain");

    public static string DefaultRoot() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gemini", "antigravity");

    protected override bool IsUsageLog(string path) =>
        string.Equals(Path.GetFileName(path), TranscriptName, StringComparison.OrdinalIgnoreCase);

    protected override ParseResult ParseFile(string path, long offset, string? state, List<UsageEvent> events, CancellationToken cancellationToken)
    {
        // The cursor state is the newest step's model, for a compaction step that names none.
        var parser = new GeminiLogParser(GeminiLogParser.ConversationIdFromPath(path), offset == 0 ? null : state);
        var newOffset = JsonlTailReader.ReadLines(path, offset, line =>
        {
            if (parser.TryParse(line, out var e))
            {
                events.Add(e);
            }
        }, GeminiLogParser.RequiredMarkers, cancellationToken);
        return new ParseResult(newOffset, parser.LastModel);
    }

    protected override void OnInitialScanCompleted()
    {
        if (_planSource is not null)
        {
            SchedulePoll(TimeSpan.FromMilliseconds(1));
        }
    }

    /// <summary>Applies one CLI answer: the readings it carries, or nothing (the last good reading stays) when it has none.</summary>
    internal void ApplyUsage(string? json)
    {
        var now = Time.GetUtcNow();
        if (json is null || !AgyUsageParser.TryParse(json, now, out var five, out var weekly))
        {
            return;
        }

        lock (_planGate)
        {
            _limit = five;
            _weekly = weekly;
        }

        if (_publisher is not null && five is not null)
        {
            _publisher.Publish(five, weekly, five, weekly);
        }

        RefreshSnapshot();
    }

    /// <summary>Reads plan usage now (after a sign-in), not at the next 2-minute poll.</summary>
    public void RefreshPlanNow()
    {
        if (_planSource is null)
        {
            return;
        }

        lock (_planGate)
        {
            _lastPoll = null;
        }

        SchedulePoll(TimeSpan.Zero);
    }

    /// <summary>Forgets the plan readings (after a sign-out), so the column stops showing another session's figures.</summary>
    public void ClearPlan()
    {
        lock (_planGate)
        {
            _limit = null;
            _weekly = null;
        }

        RefreshSnapshot();
    }

    protected override AiUsageSnapshot Enrich(AiUsageSnapshot snapshot)
    {
        CodexRateLimit? limit;
        CodexRateLimit? weekly;
        var now = Time.GetUtcNow();
        var newTurn = false;
        lock (_planGate)
        {
            limit = _limit;
            weekly = _weekly;
            _resetTimer?.Dispose();
            _resetTimer = null;
            if (!_stopped && limit?.ResetsAt is { } reset && reset > now)
            {
                var due = reset - now + TimeSpan.FromMilliseconds(1);
                due = due > TimeSpan.FromDays(30) ? TimeSpan.FromDays(30) : due;
                _resetTimer = Time.CreateTimer(_ => RefreshSnapshot(), null, due, Timeout.InfiniteTimeSpan);
            }

            // A turn finished since the last look: Google has new figures a moment later.
            if (snapshot.LastActivity is { } last && _seenActivity is { } seen && last > seen)
            {
                newTurn = true;
            }

            _seenActivity = snapshot.LastActivity ?? _seenActivity;
        }

        if (newTurn && _planSource is not null)
        {
            SchedulePoll(AfterTurnDelay);
        }

        if (weekly is not null && (weekly.ResetsAt is not { } weeklyReset || weeklyReset > now))
        {
            snapshot = snapshot with { WeeklyLimitPercent = weekly.UsedPercent, WeeklyLimitResetsAt = weekly.ResetsAt };
        }
        else if (weekly is not null)
        {
            snapshot = snapshot with { WeeklyLimitHasReset = true };
        }

        if (limit is null || (limit.ResetsAt is { } resets && resets <= now))
        {
            return limit is null ? snapshot : snapshot with { LimitHasReset = true };
        }

        return snapshot with
        {
            LimitPercent = limit.UsedPercent,
            LimitWindowMinutes = limit.WindowMinutes,
            LimitResetsAt = limit.ResetsAt,
        };
    }

    protected override void OnDisposing()
    {
        lock (_planGate)
        {
            _stopped = true;
            _pollTimer?.Dispose();
            _resetTimer?.Dispose();
        }

        _planCts.Cancel();
    }

    private void SchedulePoll(TimeSpan delay)
    {
        lock (_planGate)
        {
            if (_stopped)
            {
                return;
            }

            // Keep at least MinGap between reads, so a burst of turns runs the CLI once.
            var now = Time.GetUtcNow();
            if (_lastPoll is { } last && now + delay - last < MinGap)
            {
                delay = last + MinGap - now;
            }

            _pollTimer?.Dispose();
            _pollTimer = Time.CreateTimer(_ => _ = PollAsync(), null, delay < TimeSpan.Zero ? TimeSpan.Zero : delay, Timeout.InfiniteTimeSpan);
        }
    }

    private async Task PollAsync()
    {
        lock (_planGate)
        {
            if (_polling || _stopped)
            {
                return;
            }

            _polling = true;
            _lastPoll = Time.GetUtcNow();
        }

        try
        {
            ApplyUsage(await _planSource!(_planCts.Token).ConfigureAwait(false));
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            Log.Warn("gemini", "Gemini plan read failed", new { error = ex.GetType().Name, ex.Message });
        }
        finally
        {
            lock (_planGate)
            {
                _polling = false;
            }

            SchedulePoll(PollInterval);
        }
    }
}
