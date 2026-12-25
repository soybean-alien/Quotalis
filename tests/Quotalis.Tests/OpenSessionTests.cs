using Quotalis.Core.Git;
using Quotalis.Core.Modules;
using Quotalis.Core.Providers.Claude;
using Xunit;

namespace Quotalis.Tests;

/// <summary>Which project the Git page follows: the session open in Claude, a project picked by hand, or the one worked in.</summary>
public class OpenSessionTests
{
    private readonly string _folder = TestData.TempDirectory();

    private string Repo(string name)
    {
        var root = Directory.CreateDirectory(Path.Combine(_folder, name)).FullName;
        Directory.CreateDirectory(Path.Combine(root, ".git", "refs", "heads"));
        File.WriteAllText(Path.Combine(root, ".git", "HEAD"), "ref: refs/heads/main\n");
        return root;
    }

    private static GitService Service(params string[] recent)
    {
        var git = new GitService(findGit: () => "no-such-git");
        git.Configure(true, [], recent);
        return git;
    }

    [Fact]
    public void Opening_a_session_switches_at_once_and_background_work_does_not_take_over()
    {
        string a = Repo("a"), b = Repo("b"), c = Repo("c");
        using var git = Service(a, b);
        git.NoteProjectPath(a, "Claude");
        git.SetClaudeInFront(true);
        var changes = 0;
        git.Changed += () => changes++;

        git.NoteOpenProject(b);
        Assert.Equal(b, git.ActiveRoot);
        Assert.Equal(1, changes);

        git.NoteProjectPath(a, "Claude"); // still busy in the background
        git.NoteProjectPath(c, "Claude"); // and another one starts
        Assert.Equal(b, git.ActiveRoot);
        Assert.Contains(c, git.Recent); // followed, not shown
    }

    [Fact]
    public void Work_in_another_project_switches_while_claude_is_not_in_front()
    {
        string a = Repo("a"), b = Repo("b");
        using var git = Service(a, b);
        git.SetClaudeInFront(true);
        git.NoteOpenProject(a);
        git.NoteProjectPath(a, "Claude");
        git.SetClaudeInFront(false);

        git.NoteProjectPath(b, "Claude");
        Assert.Equal(b, git.ActiveRoot);

        git.SetClaudeInFront(true); // back in Claude, on the first session
        git.NoteOpenProject(a);
        Assert.Equal(a, git.ActiveRoot);
    }

    [Fact]
    public void A_project_picked_by_hand_stays_until_another_session_is_opened()
    {
        string a = Repo("a"), b = Repo("b"), c = Repo("c");
        using var git = Service(a, b, c);
        git.NoteOpenProject(a);
        git.NoteProjectPath(a, "Claude");
        git.SetActive(b);

        git.NoteProjectPath(a, "Claude");
        git.NoteOpenProject(a);
        Assert.Equal(b, git.ActiveRoot);

        git.NoteOpenProject(c);
        Assert.Equal(c, git.ActiveRoot);
    }

    [Fact]
    public void Claude_and_codex_side_by_side_do_not_take_turns()
    {
        string a = Repo("a"), b = Repo("b");
        using var git = Service();
        git.NoteProjectPath(a, "Claude");
        git.NoteProjectPath(b, "Codex");
        git.NoteProjectPath(a, "Claude");
        Assert.Equal(b, git.ActiveRoot);
    }

    [Fact]
    public async Task A_session_without_a_repository_shows_under_its_own_name_until_it_gets_one()
    {
        string a = Repo("a"), mod = Directory.CreateDirectory(Path.Combine(_folder, "game", "Some Game")).FullName;
        using var git = Service(a);
        git.SetClaudeInFront(true);
        git.NoteOpenProject(mod, "My game mod");

        Assert.Equal("My game mod", git.Active?.Name);
        Assert.False(git.Active!.IsRepository);
        Assert.Equal(GitProjectState.LocalOnly, git.Active.State);
        Assert.Equal(ModuleState.Ready, git.Status.State);
        Assert.DoesNotContain(mod, git.Recent);

        git.NoteProjectPath(a, "Claude"); // busy in the background
        Assert.Equal("My game mod", git.Active?.Name);

        git.SetActive(a); // picked by hand: stays when Claude comes back to the front
        git.NoteOpenProject(mod, "My game mod");
        Assert.NotEqual("My game mod", git.Active?.Name);

        git.NoteOpenProject(mod, "Another mod");
        Assert.Equal("Another mod", git.Active?.Name);

        Directory.CreateDirectory(Path.Combine(mod, ".git", "refs", "heads"));
        File.WriteAllText(Path.Combine(mod, ".git", "HEAD"), "ref: refs/heads/main\n");
        for (var i = 0; i < 100 && git.ActiveRoot != mod; i++)
        {
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        Assert.Equal(mod, git.ActiveRoot);
    }

    [Fact]
    public void A_session_elsewhere_finds_the_followed_project_with_its_name()
    {
        string a = Repo("1 - First"), b = Repo("29 - L3 Tool"), elsewhere = Directory.CreateDirectory(Path.Combine(_folder, "game", "Tool")).FullName;
        using var git = Service(a, b);
        git.NoteOpenProject(elsewhere, "l3 tool");
        Assert.Equal(b, git.ActiveRoot);
    }

    [Theory]
    [InlineData("My — session — Claude", "My — session")]
    [InlineData("Claude", null)]
    [InlineData(" — Claude", null)]
    [InlineData("notes.txt - Notepad", null)]
    [InlineData(null, null)]
    public void Session_name_comes_from_the_window_title(string? title, string? expected) =>
        Assert.Equal(expected, ClaudeDesktopSessions.SessionName(title));

    [Fact]
    public void Session_files_give_the_folder_of_the_session_opened_last()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_folder, "account", "org")).FullName;
        void Write(string id, string json) => File.WriteAllText(Path.Combine(folder, $"local_{id}.json"), json);
        var padding = new string('x', 70_000);
        Write("1", """{"cwd":"C:\\old","lastFocusedAt":1,"title":"Same","more":{"title":"inner","cwd":"C:\\inner"}}""");
        Write("2", $$"""{"nested":{"title":"Same","cwd":"C:\\wrong"},"pad":"{{padding}}","title":"Same","lastFocusedAt":5,"cwd":"C:\\new"}""");
        Write("3", """{"cwd":"C:\\unopened","title":"Never opened"}""");
        Write("4", """{"cwd":"C:\\bro""");
        var sessions = new ClaudeDesktopSessions(() => [_folder, Path.Combine(_folder, "missing")]);

        Assert.Equal(@"C:\new", sessions.FindFolder("Same"));
        Assert.Equal(@"C:\unopened", sessions.FindFolder("Never opened"));
        Assert.Null(sessions.FindFolder("inner"));

        Write("4", """{"cwd":"C:\\fixed","title":"Late","lastFocusedAt":9}""");
        Assert.Equal(@"C:\fixed", sessions.FindFolder("Late"));
    }
}
