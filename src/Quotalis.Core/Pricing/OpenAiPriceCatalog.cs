using System.Globalization;
using System.Text.Json;
using Quotalis.Core.Diagnostics;
using Quotalis.Core.Usage;

namespace Quotalis.Core.Pricing;

internal sealed class OpenAiPriceCatalog
{
    private const string Url = "https://developers.openai.com/api/docs/pricing.md";
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(20),
        MaxResponseContentBufferSize = 2_000_000
    };

    private readonly string _path;
    private readonly Action<Dictionary<string, ModelPrice>> _apply;
    private readonly Func<Task<string>> _download;
    private readonly PricingOverrides _saved = new();
    private readonly object _gate = new();
    private Task _refresh = Task.CompletedTask;
    internal Task Pending { get { lock (_gate) return _refresh; } }
    private DateTimeOffset _retryAfter;
    private readonly HashSet<string> _checked = new(StringComparer.OrdinalIgnoreCase);
    private DateTimeOffset _nextCheck;

    internal OpenAiPriceCatalog(string path, ModelPricingService pricing,
        Action<Dictionary<string, ModelPrice>> apply, Func<Task<string>>? download = null)
    {
        _path = path;
        _apply = apply;
        _download = download ?? (() => Client.GetStringAsync(Url));
        try
        {
            if (!File.Exists(path)) return;
            var saved = JsonSerializer.Deserialize(File.ReadAllText(path), CoreJsonContext.Default.PricingOverrides);
            if (saved?.Models is null) return;
            foreach (var (id, rate) in saved.Models)
                if (rate is { Input: > 0, Output: > 0, CacheRead: >= 0 })
                    _saved.Models[id] = rate;
            pricing.AddPublishedPrices(_saved.Models);
        }
        catch (Exception ex)
        {
            Log.Warn("pricing", "Could not read cached OpenAI prices", ex: ex);
        }
    }

    // One public table covers all models. Never send model names or usage to the server.
    internal Task RequestRefresh(string model)
    {
        if (string.IsNullOrWhiteSpace(model)) return Task.CompletedTask;
        lock (_gate)
        {
            var now = DateTimeOffset.UtcNow;
            if (now < _retryAfter) return _refresh;
            if (now >= _nextCheck)
            {
                _checked.Clear();
                _nextCheck = now.AddHours(6);
            }
            if (!_checked.Add(model) || !_refresh.IsCompleted) return _refresh;
            _refresh = Task.Run(RefreshAsync);
            return _refresh;
        }
    }

    private async Task RefreshAsync()
    {
        try
        {
            var prices = Parse(await _download().ConfigureAwait(false));
            if (prices.Count == 0) throw new InvalidDataException("Missing standard OpenAI price table.");
            foreach (var (id, rate) in prices) _saved.Models[id] = rate;
            var temp = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
                File.WriteAllText(temp, JsonSerializer.Serialize(_saved, CoreJsonContext.Default.PricingOverrides));
                File.Move(temp, _path, overwrite: true);
            }
            finally
            {
                File.Delete(temp);
            }
            _apply(prices);
            Log.Info("pricing", "OpenAI standard prices refreshed", new { models = prices.Count });
        }
        catch (Exception ex)
        {
            lock (_gate)
            {
                _checked.Clear();
                _retryAfter = DateTimeOffset.UtcNow.AddMinutes(5);
            }
            Log.Warn("pricing", "OpenAI price refresh failed; keeping cached prices", ex: ex);
        }
    }

    internal static Dictionary<string, ModelPrice> Parse(string markdown)
    {
        var prices = new Dictionary<string, ModelPrice>(StringComparer.OrdinalIgnoreCase);
        var standard = false;
        int input = -1, output = -1, cached = -1;
        foreach (var raw in markdown.Split('\n'))
        {
            var line = raw.Trim();
            if (line == "### Standard pricing data") { standard = true; continue; }
            if (!standard) continue;
            if (line.StartsWith('#')) break;
            if (!line.StartsWith('|')) { input = -1; continue; }

            var cells = line.Trim('|').Split('|', StringSplitOptions.TrimEntries);
            if (cells[0] == "Model")
            {
                var prefix = cells.Contains("Short context input") ? "Short context " : "";
                input = Array.FindIndex(cells, s => s.Equals(prefix + "input", StringComparison.OrdinalIgnoreCase));
                output = Array.FindIndex(cells, s => s.Equals(prefix + "output", StringComparison.OrdinalIgnoreCase));
                cached = Array.FindIndex(cells, s => s.Equals(prefix + "cached input", StringComparison.OrdinalIgnoreCase));
                continue;
            }
            if (input < 0 || output < 0 || cached < 0 || cells.Length <= Math.Max(input, Math.Max(output, cached))) continue;
            var id = cells[0].Split(" (", 2)[0];
            if (id.Length == 0 || !id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.')) continue;
            if (Rate(cells[input]) is decimal i && i > 0 && Rate(cells[output]) is decimal o && o > 0
                && Rate(cells[cached]) is decimal c && c >= 0)
                prices.TryAdd(id, new ModelPrice { Input = i, Output = o, CacheRead = c });
        }
        return prices;
    }

    private static decimal? Rate(string cell) =>
        cell.StartsWith('$') && decimal.TryParse(cell.AsSpan(1), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var rate) ? rate : null;
}
