using Quotalis.Core.Diagnostics;
using Quotalis.Core.Git;

namespace Quotalis.Tests;

public class GitProjectStateTests
{
    private static GitRepoStatus Repo(bool remote = true, int unpushed = 0, int changes = 0, GitHubVisibility visibility = GitHubVisibility.Unknown) => new()
    {
        Root = @"C:\code\sample",
        HasRemote = remote,
        Unpushed = unpushed,
        Visibility = visibility,
        Modified = changes,
    };

    [Fact]
    public void The_state_says_where_the_latest_version_lives()
    {
        Assert.Equal(GitProjectState.Public, Repo(visibility: GitHubVisibility.Public).State);
        Assert.Equal(GitProjectState.Private, Repo(visibility: GitHubVisibility.Private).State);
        Assert.Equal(GitProjectState.NotPushed, Repo(unpushed: 2, visibility: GitHubVisibility.Public).State);
        Assert.Equal(GitProjectState.LocalOnly, Repo(remote: false).State);
        Assert.Equal(GitProjectState.Pushed, Repo().State);
    }

    [Fact]
    public void Uncommitted_changes_win_over_everything_else()
    {
        Assert.Equal(GitProjectState.Uncommitted, Repo(changes: 1, unpushed: 3, visibility: GitHubVisibility.Public).State);
        Assert.Equal(GitProjectState.Uncommitted, Repo(remote: false, changes: 1).State);
    }

    [Fact]
    public void Visibility_is_read_even_when_one_repository_is_missing()
    {
        string[] names = ["me/open", "me/closed", "me/gone", "org/inside"];
        const string json = """
            {"data":{"r0":{"visibility":"PUBLIC"},"r1":{"visibility":"PRIVATE"},"r2":null,"r3":{"visibility":"INTERNAL"}},
             "errors":[{"type":"NOT_FOUND","path":["r2"]}]}
            """;
        var read = GitHubVisibilityReader.Parse(names, json);
        Assert.NotNull(read);
        Assert.Equal(GitHubVisibility.Public, read["me/open"]);
        Assert.Equal(GitHubVisibility.Private, read["ME/closed"]);
        Assert.Equal(GitHubVisibility.Private, read["org/inside"]);
        Assert.False(read.ContainsKey("me/gone"));
        Assert.Null(GitHubVisibilityReader.Parse(names, "not json"));
        Assert.Null(GitHubVisibilityReader.Parse(names, """{"message":"Bad credentials"}"""));
    }

    [Fact]
    public void One_request_asks_about_every_repository() =>
        Assert.Equal("query{r0:repository(owner:\"me\",name:\"a.b\"){visibility} r1:repository(owner:\"you\",name:\"c\"){visibility} }",
            GitHubVisibilityReader.BuildQuery(["me/a.b", "you/c"]));

    [Fact]
    public void Projects_beside_a_followed_one_are_found_newest_first()
    {
        var folder = TestData.TempDirectory();
        foreach (var (name, day) in new[] { ("old", 1), ("new", 9) })
        {
            var logs = Directory.CreateDirectory(Path.Combine(folder, name, ".git", "logs")).FullName;
            File.WriteAllText(Path.Combine(folder, name, ".gitignore"), "bin/\n");
            File.WriteAllText(Path.Combine(logs, "HEAD"), "commit\n");
            File.SetLastWriteTimeUtc(Path.Combine(logs, "HEAD"), new DateTime(2026, 12, day, 0, 0, 0, DateTimeKind.Utc));
        }

        Directory.CreateDirectory(Path.Combine(folder, "just-files"));
        Directory.CreateDirectory(Path.Combine(folder, "no-commit", ".git"));

        Assert.Equal(["new", "old"], GitService.CommittedProjectsIn(folder).Select(p => Path.GetFileName(p)));
        Assert.Empty(GitService.CommittedProjectsIn(Path.Combine(folder, "missing")));
    }

    [Fact]
    public async Task Pushed_without_a_tracking_branch_counts_as_pushed()
    {
        var git = ProcessRunner.FindExecutable("git", @"%ProgramFiles%\Git\cmd\git.exe");
        Assert.SkipWhen(git is null, "Git is not installed.");
        var folder = Directory.CreateTempSubdirectory("quotalis-state-").FullName;
        try
        {
            var work = Path.Combine(folder, "work");
            using var service = new GitService();
            Task Git(params string[] args) => Run(git!, args);
            await Git("init", "--bare", Path.Combine(folder, "remote.git"));
            await Git("init", "-b", "main", work);
            string[] commit = ["-C", work, "-c", "user.name=t", "-c", "user.email=t@example.invalid", "-c", "commit.gpgsign=false", "commit", "--allow-empty", "-m", "x"];
            await Git(commit);
            Assert.Equal(GitProjectState.LocalOnly, (await service.ReadRepositoryAsync(git!, work))!.State);

            await Git("-C", work, "remote", "add", "origin", Path.Combine(folder, "remote.git"));
            Assert.Equal(GitProjectState.NotPushed, (await service.ReadRepositoryAsync(git!, work))!.State);

            await Git("-C", work, "push", "origin", "main"); // no -u: no tracking branch
            var pushed = (await service.ReadRepositoryAsync(git!, work))!;
            Assert.False(pushed.HasUpstream);
            Assert.Equal(GitProjectState.Pushed, pushed.State);

            await Git(commit);
            Assert.Equal(1, (await service.ReadRepositoryAsync(git!, work))!.Unpushed);

            await File.WriteAllTextAsync(Path.Combine(work, "new.txt"), "x", TestContext.Current.CancellationToken);
            Assert.Equal(GitProjectState.Uncommitted, (await service.ReadRepositoryAsync(git!, work))!.State);
        }
        finally
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
            Directory.Delete(folder, recursive: true);
        }
    }

    private static async Task Run(string git, string[] args)
    {
        var result = await ProcessRunner.RunAsync(git, args);
        Assert.True(result.Succeeded, result.Error);
    }
}
