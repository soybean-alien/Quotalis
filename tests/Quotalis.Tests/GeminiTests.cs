using Quotalis.Core.Formatting;
using Quotalis.Core.Models;
using Quotalis.Core.Pricing;
using Quotalis.Core.Usage;

namespace Quotalis.Tests;

/// <summary>Google Antigravity transcripts: what counts, how tokens map, prices and model labels.</summary>
public class GeminiTests
{
    private static readonly ModelPricingService Pricing = new(new PricingOverrides());

    [Fact]
    public void Reads_finished_steps_and_keeps_cache_reads_apart_from_input()
    {
        var parser = new GeminiLogParser("conv-1");
        Assert.True(parser.TryParse(
            """{"step_index":2,"source":"MODEL","type":"PLANNER_RESPONSE","status":"DONE","created_at":"2026-11-29T21:46:18Z","model":"gemini-4-neon-high","input_tokens":12516,"cache_read_tokens":65212,"output_tokens":1126}""",
            out var e));

        Assert.Equal(AiProviderKind.Gemini, e.Provider);
        Assert.Equal("conv-1:2", e.Key);
        Assert.Equal("conv-1", e.SessionId);
        Assert.Equal("gemini-4-neon-high", e.Model);
        Assert.Equal(new TokenCounts(12516, 1126, 0, 0, 65212), e.Tokens);
        Assert.Equal(12516 + 1126, e.Tokens.Fresh);
        Assert.Equal(new DateTimeOffset(2026, 11, 29, 21, 46, 18, TimeSpan.Zero), e.Timestamp);
    }

    [Fact]
    public void Skips_unfinished_steps_and_steps_without_tokens()
    {
        var parser = new GeminiLogParser("c");
        Assert.False(parser.TryParse("""{"step_index":1,"source":"USER","type":"USER_INPUT","status":"DONE","created_at":"2026-12-01T10:00:00Z"}""", out _));
        Assert.False(parser.TryParse("""{"step_index":3,"status":"RUNNING","created_at":"2026-12-01T10:00:00Z","model":"gemini-4-neon-high","input_tokens":10,"output_tokens":1}""", out _));
        Assert.False(parser.TryParse("""{"step_index":4,"status":"DONE","created_at":"2026-12-01T10""", out _));
    }

    [Fact]
    public void A_compaction_step_takes_the_model_of_the_step_before_it_even_across_reads()
    {
        var first = new GeminiLogParser("c");
        first.TryParse("""{"step_index":5,"status":"DONE","created_at":"2026-12-01T10:00:00Z","model":"gemini-4-hydrogen-high","input_tokens":100,"cache_read_tokens":0,"output_tokens":10}""", out _);

        // A later incremental read starts from the saved state.
        var next = new GeminiLogParser("c", first.LastModel);
        Assert.True(next.TryParse("""{"step_index":6,"source":"SYSTEM","type":"CHECKPOINT","status":"DONE","created_at":"2026-12-01T10:05:00Z","input_tokens":900,"cache_read_tokens":50,"output_tokens":40}""", out var e));
        Assert.Equal("gemini-4-hydrogen-high", e.Model);
    }

    [Fact]
    public void Each_step_keeps_its_own_model_when_the_user_switches()
    {
        var parser = new GeminiLogParser("c");
        parser.TryParse("""{"step_index":1,"status":"DONE","created_at":"2026-12-01T10:00:00Z","model":"gemini-4-neon-high","input_tokens":100,"output_tokens":10}""", out var neon);
        parser.TryParse("""{"step_index":2,"status":"DONE","created_at":"2026-12-01T10:01:00Z","model":"claude-sonnet-5-5-low","input_tokens":100,"output_tokens":10}""", out var sonnet);

        Assert.Equal("gemini-4-neon-high", neon.Model);
        Assert.Equal("claude-sonnet-5-5-low", sonnet.Model);
        Assert.Equal("claude-sonnet-5-5-low", parser.LastModel);
    }

    [Fact]
    public void The_conversation_id_is_the_folder_above_system_generated_logs()
    {
        var path = Path.Combine("C:", "brain", "f3a1-77", ".system_generated", "logs", "transcript.jsonl");
        Assert.Equal("f3a1-77", GeminiLogParser.ConversationIdFromPath(path));
    }

    [Theory]
    [InlineData("gemini-4-neon-high", 3, 15, 0.15)]
    [InlineData("gemini-4-neon-medium", 3, 15, 0.15)]
    [InlineData("gemini-4-hydrogen-high", 1.5, 7.5, 0.075)]
    [InlineData("gemini-4-carbon-xhigh", 4, 20, 0.20)]
    [InlineData("claude-sonnet-5-5-low", 2, 10, 0.20)]
    public void Prices_the_model_whatever_effort_was_chosen(string model, double input, double output, double cacheRead)
    {
        var estimate = Pricing.Estimate(model, new TokenCounts(1_000_000, 1_000_000, 0, 0, 1_000_000));

        Assert.True(estimate.IsPriced);
        Assert.Equal((decimal)input + (decimal)output + (decimal)cacheRead, estimate.ValueUsd);
    }

    [Fact]
    public void Variants_without_a_published_price_stay_unpriced()
    {
        Assert.False(Pricing.IsKnownModel("gemini-4-hydrogen-tiered-high"));
        Assert.False(Pricing.IsKnownModel("gemini-4-orchestrator-neon-high"));
    }

    [Theory]
    [InlineData("gemini-4-neon-high", "Neon · High")]
    [InlineData("gemini-4-neon-medium", "Neon · Medium")]
    [InlineData("gemini-4-hydrogen-xhigh", "Hydrogen · Extra High")]
    [InlineData("gemini-4-carbon-low", "Carbon · Low")]
    [InlineData("gemini-4-helium", "Helium")]
    [InlineData("gemini-4-hydrogen-tiered-high", "Hydrogen (tiered) · High")]
    [InlineData("gemini-4-orchestrator-neon-high", "Orchestrator Neon · High")]
    [InlineData("claude-sonnet-5-5-low", "Sonnet 5.5 · Low")]
    [InlineData("claude-opus-5-5", "Opus 5.5")]
    public void Labels_name_the_model_and_effort_as_Antigravity_does(string model, string expected)
    {
        Assert.Equal(expected, DisplayFormat.ModelLabel(model).Replace(DisplayFormat.Nbsp, ' '));
    }

    // agy usage --json as Antigravity's CLI printed it on 12/22/2026 (the "response" text shortened).
    private const string AgyUsage = """
        {"conversation_id":"","status":"SUCCESS","response":"...","duration_seconds":0,"num_turns":0,
         "usage":{"input_tokens":0,"output_tokens":0,"thinking_tokens":0,"cache_read_tokens":0,"total_tokens":0},
         "command":{"name":"usage","data":{"description":"Within each group, models share a weekly limit and a 5-hour limit.",
          "groups":[
           {"name":"Gemini Models","description":"Models within this group: Gemini Neon, Gemini Carbon",
            "buckets":[
             {"id":"gemini-weekly","name":"Weekly Limit Remaining","window":"weekly","remaining_fraction":0.9153115749359131,"reset_time":"2026-12-29T01:55:47Z"},
             {"id":"gemini-5h","name":"Five Hour Limit Remaining","window":"5h","remaining_fraction":0.6612465381622314,"reset_time":"2026-12-22T06:55:47Z"}]},
           {"name":"Claude and GPT models","description":"Models within this group: Claude Opus 5.5, Claude Sonnet 5.5",
            "buckets":[
             {"id":"3p-weekly","name":"Weekly Limit Remaining","window":"weekly","remaining_fraction":0.5},
             {"id":"3p-5h","name":"Five Hour Limit Remaining","window":"5h","remaining_fraction":0.5}]}]}}}
        """;

    [Fact]
    public void Plan_usage_turns_what_is_left_into_what_is_used_for_the_Gemini_group_only()
    {
        var at = new DateTimeOffset(2026, 12, 22, 5, 42, 0, TimeSpan.Zero);
        Assert.True(AgyUsageParser.TryParse(AgyUsage, at, out var five, out var weekly));

        Assert.NotNull(five);
        Assert.Equal(33.9, five!.UsedPercent, 1);
        Assert.Equal(300, five.WindowMinutes);
        Assert.Equal(new DateTimeOffset(2026, 12, 22, 6, 55, 47, TimeSpan.Zero), five.ResetsAt);
        Assert.Equal(at, five.ObservedAt);

        Assert.NotNull(weekly);
        Assert.Equal(8.5, weekly!.UsedPercent, 1);
        Assert.Equal(10080, weekly.WindowMinutes);
        Assert.Equal(new DateTimeOffset(2026, 12, 29, 1, 55, 47, TimeSpan.Zero), weekly.ResetsAt);
    }

    [Fact]
    public void An_untouched_bucket_has_no_reset_time_and_shows_zero()
    {
        const string json = """{"command":{"data":{"groups":[{"name":"Gemini Models","buckets":[{"id":"gemini-5h","window":"5h","remaining_fraction":1}]}]}}}""";
        Assert.True(AgyUsageParser.TryParse(json, DateTimeOffset.UnixEpoch, out var five, out var weekly));
        Assert.Equal(0, five!.UsedPercent);
        Assert.Null(five.ResetsAt);
        Assert.Null(weekly);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("""{"status":"ERROR","response":"Not signed in"}""")]
    [InlineData("""{"command":{"data":{"groups":[{"name":"Claude and GPT models","buckets":[{"window":"5h","remaining_fraction":0.2}]}]}}}""")]
    public void Answers_without_Gemini_figures_are_ignored(string json)
    {
        Assert.False(AgyUsageParser.TryParse(json, DateTimeOffset.UnixEpoch, out _, out _));
    }
}
