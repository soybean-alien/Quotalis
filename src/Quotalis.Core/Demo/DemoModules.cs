using Quotalis.Core.Git;

namespace Quotalis.Core.Demo;

/// <summary>
/// Believable module content for demo mode (<c>--demo</c>) and screenshots. Never used otherwise:
/// in normal mode every module shows only real data or an honest empty state.
/// </summary>
public static class DemoModules
{
    public static IReadOnlyList<GitRepoStatus> Repositories(DateTimeOffset now) =>
    [
        new GitRepoStatus
        {
            Root = @"C:\code\quotalis",
            Branch = "feature/browser-notch",
            HasUpstream = true,
            HasRemote = true,
            Ahead = 2,
            Unpushed = 2,
            Modified = 3,
            Untracked = 1,
            Files =
            [
                new("M", "src/Quotalis/UI/Island/IslandWindow.xaml.cs"),
                new("M", "src/Quotalis/UI/Island/NotchController.cs"),
                new("M", "CHANGELOG.md"),
                new("?", "src/Quotalis/UI/Island/BrowserWatcher.cs"),
            ],
            Commits = 412,
            UnmergedBranches = 2,
            LastCommitSubject = "Retract into a notch over maximized browsers",
            LastCommitAt = now.AddMinutes(-38),
            GitHubRepository = "soybean-alien/Quotalis",
            UpdatedAt = now,
        },
        new GitRepoStatus { Root = @"C:\code\robotics-lab", Branch = "main", HasUpstream = true, HasRemote = true, Visibility = GitHubVisibility.Public, Commits = 87, UpdatedAt = now,
            RoutineFiles =
            [
                new("M", "docs/coverage-badge.svg") { RoutineReason = GitRoutineChanges.NumbersReason },
                new("M", "data/stats.json") { RoutineReason = "only committed as \u201Cchore: nightly stats\u201D" },
            ] },
        new GitRepoStatus { Root = @"C:\code\thesis", Branch = "draft", HasUpstream = true, HasRemote = true, Unpushed = 4, Modified = 5, Staged = 2, Commits = 153, Ahead = 4, UpdatedAt = now,
            Files =
            [
                new("M", "chapters/03-method.tex"), new("M", "chapters/04-results.tex"), new("M", "chapters/05-discussion.tex"),
                new("M", "figures/accuracy.pdf"), new("M", "references.bib"), new("A", "chapters/06-limitations.tex"),
                new("A", "figures/ablation.pdf"),
            ] },
        new GitRepoStatus { Root = @"C:\code\home-cloud", Branch = "main", Commits = 12, UnmergedBranches = 1, UpdatedAt = now },
        new GitRepoStatus { Root = @"C:\code\stream-deck-plugin", Branch = "main", HasUpstream = true, HasRemote = true, Visibility = GitHubVisibility.Private, Commits = 240, Behind = 3, UpdatedAt = now },
        new GitRepoStatus { Root = @"C:\code\podcast-tools", Branch = "main", HasUpstream = true, HasRemote = true, Commits = 31, Untracked = 2, UpdatedAt = now,
            Files = [new("?", "scripts/trim_silence.py"), new("?", "notes/episode-42.md")] },
        new GitRepoStatus { Root = @"C:\code\weather-station", Branch = "main", HasUpstream = true, HasRemote = true, Commits = 58, Ahead = 2, Unpushed = 2, UpdatedAt = now },
        new GitRepoStatus { Root = @"C:\code\recipe-site", Branch = "main", HasUpstream = true, HasRemote = true, Visibility = GitHubVisibility.Public, Commits = 119, UpdatedAt = now },
        new GitRepoStatus { Root = @"C:\code\dotfiles", Branch = "main", HasUpstream = true, HasRemote = true, Visibility = GitHubVisibility.Private, Commits = 64, UpdatedAt = now },
        new GitRepoStatus { Root = @"C:\code\photo-archive", Branch = "main", Commits = 9, UpdatedAt = now },
        new GitRepoStatus { Root = @"C:\code\chess-engine", Branch = "main", HasUpstream = true, HasRemote = true, Visibility = GitHubVisibility.Public, Commits = 302, UpdatedAt = now },
        new GitRepoStatus { Root = @"C:\code\budget-tracker", Branch = "main", HasRemote = true, Commits = 21, Unpushed = 5, UpdatedAt = now },
    ];

    /// <summary>A made-up year of GitHub contributions for demo mode.</summary>
    public static ContributionCalendar Contributions(DateTimeOffset now)
    {
        var random = new Random(4242);
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var days = new List<ContributionDay>();
        for (var back = 370; back >= 0; back--)
        {
            var count = random.NextDouble() < 0.45 ? 0 : (int)(random.NextDouble() * random.NextDouble() * 14);
            var level = count == 0 ? 0 : count < 3 ? 1 : count < 6 ? 2 : count < 9 ? 3 : 4;
            days.Add(new ContributionDay(today.AddDays(-back), count, level));
        }

        return new ContributionCalendar(GitHubContributions.Login, days.Sum(d => d.Count), days, now);
    }
}
