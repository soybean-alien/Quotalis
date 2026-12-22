using Quotalis.Core.Models;
using Quotalis.Core.Pricing;
using Quotalis.Core.Storage;
using Quotalis.Core.Usage;

namespace Quotalis.Tests;

public class OpenAiPriceCatalogTests
{
    private const string Table = """
        ### Standard pricing data
        | Model | Short context input | Short context output | Short context cached input | Long context output |
        | --- | --- | --- | --- | --- |
        | gpt-future | $3 | $15 | $0.20 | $30 |
        | gpt-unlisted | $3 | $15 | - | $30 |
        | Model | Output | Input | Cached input |
        | gpt-other | $12 | $2 | $0.10 |
        ### Fast pricing data
        | Model | Input | Output | Cached input |
        | gpt-fast-only | $20 | $100 | $2 |
        """;

    [Fact]
    public void Reads_only_complete_standard_rows_by_column()
    {
        var prices = OpenAiPriceCatalog.Parse(Table);
        Assert.Equal(2, prices.Count);
        Assert.Equal(3m, prices["gpt-future"].Input);
        Assert.Equal(15m, prices["gpt-future"].Output);
        Assert.Equal(0.20m, prices["gpt-future"].CacheRead);
        Assert.Equal(2m, prices["gpt-other"].Input);
        Assert.Empty(OpenAiPriceCatalog.Parse("unrecognized page"));
    }

    [Fact]
    public async Task New_codex_event_reprices_history_and_survives_restart()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(dir.FullName, "pricing.json");
            File.WriteAllText(path, """{"models":{"gpt-other":{"input":9,"output":25}}}""");
            using var db = UsageDatabase.OpenInMemory();
            var response = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            int requests = 0;
            var history = new UsageHistoryService(db, ModelPricingService.Load(path), null, TimeZoneInfo.Utc,
                () => { Interlocked.Increment(ref requests); return response.Task; });
            var now = DateTimeOffset.UtcNow;
            history.Ingest([TestData.Event(AiProviderKind.Codex, "a", now, 1000000, model: "openai/gpt-future")]);
            history.Ingest([TestData.Event(AiProviderKind.Codex, "b", now, 1000000, model: "gpt-future")]);
            Assert.True(history.GetHistory(1)[0].CodexPartial);
            response.SetResult(Table);
            await history.PendingPriceRefresh.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.Equal(1, requests);
            Assert.False(history.GetHistory(1)[0].CodexPartial);
            Assert.Equal(6m, history.GetHistory(1)[0].CodexApiValueUsd);
            history.Ingest([TestData.Event(AiProviderKind.Codex, "c", now, 1000000, model: "gpt-future")]);
            Assert.Equal(9m, history.GetHistory(1)[0].CodexApiValueUsd);
            var restored = new UsageHistoryService(db, ModelPricingService.Load(path));
            Assert.Equal(3m, restored.Pricing.FindPrice("gpt-future-2026-12-22")?.Input);
            Assert.Equal(9m, restored.Pricing.FindPrice("gpt-other")?.Input);
            Assert.Null(restored.Pricing.FindPrice("gpt-future-pro"));
        }
        finally { dir.Delete(true); }
    }
}
