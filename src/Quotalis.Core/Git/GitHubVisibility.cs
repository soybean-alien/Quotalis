using System.Text;
using System.Text.Json;
using Quotalis.Core.Diagnostics;

namespace Quotalis.Core.Git;

/// <summary>Who can see a GitHub repository. Unknown until GitHub answered (or when it can't).</summary>
public enum GitHubVisibility { Unknown, Public, Private }

/// <summary>
/// Asks GitHub which repositories are public, through the signed-in GitHub CLI: one read-only GraphQL request for all of
/// them. The CLI's token never passes through Quotalis.
/// </summary>
public static class GitHubVisibilityReader
{
    public static readonly TimeSpan RefreshEvery = TimeSpan.FromMinutes(15);

    private const int PerRequest = 100;

    /// <summary>Visibility by "owner/name"; repositories GitHub doesn't show are left out. Null when nothing could be read.</summary>
    public static async Task<IReadOnlyDictionary<string, GitHubVisibility>?> ReadAsync(IReadOnlyList<string> repositories, CancellationToken cancel = default)
    {
        var gh = ProcessRunner.FindExecutable("gh", @"%ProgramFiles%\GitHub CLI\gh.exe", @"%LocalAppData%\Programs\GitHub CLI\gh.exe");
        if (gh is null)
        {
            return null;
        }

        var all = new Dictionary<string, GitHubVisibility>(StringComparer.OrdinalIgnoreCase);
        var answered = false;
        foreach (var chunk in repositories.Chunk(PerRequest))
        {
            try
            {
                // One missing repository makes gh exit with 1, but the answer still holds all the others.
                var result = await ProcessRunner.RunAsync(gh, ["api", "graphql", "-f", "query=" + BuildQuery(chunk)], timeout: TimeSpan.FromSeconds(20), cancellationToken: cancel).ConfigureAwait(false);
                if (Parse(chunk, result.Output) is { } part)
                {
                    answered = true;
                    foreach (var (name, visibility) in part) all[name] = visibility;
                }
            }
            catch (OperationCanceledException)
            {
                return null;
            }
        }

        return answered ? all : null;
    }

    /// <summary>Names come from <see cref="GitStatusParser.ParseGitHubRepository"/>: letters, digits, "-", "_" and "." only.</summary>
    internal static string BuildQuery(IReadOnlyList<string> repositories)
    {
        var query = new StringBuilder("query{");
        for (var i = 0; i < repositories.Count; i++)
        {
            var parts = repositories[i].Split('/');
            query.Append($"r{i}:repository(owner:\"{parts[0]}\",name:\"{parts[1]}\"){{visibility}} ");
        }

        return query.Append('}').ToString();
    }

    internal static IReadOnlyDictionary<string, GitHubVisibility>? Parse(IReadOnlyList<string> repositories, string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var data = doc.RootElement.GetProperty("data");
            var found = new Dictionary<string, GitHubVisibility>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < repositories.Count; i++)
            {
                if (data.TryGetProperty($"r{i}", out var repo) && repo.ValueKind == JsonValueKind.Object)
                {
                    // INTERNAL (organizations) is not public either.
                    found[repositories[i]] = repo.GetProperty("visibility").GetString() == "PUBLIC" ? GitHubVisibility.Public : GitHubVisibility.Private;
                }
            }

            return found;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }
}
