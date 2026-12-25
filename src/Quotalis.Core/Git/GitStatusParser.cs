using System.Globalization;

namespace Quotalis.Core.Git;

/// <summary>Where a project's latest version lives; the Git tab colours its name by this.</summary>
public enum GitProjectState
{
    /// <summary>Pushed, but GitHub hasn't said whether the repository is public (or it isn't on GitHub).</summary>
    Pushed,

    /// <summary>The latest commit is on a public GitHub repository.</summary>
    Public,

    /// <summary>The latest commit is on a private GitHub repository.</summary>
    Private,

    /// <summary>There are uncommitted changes, so this version is not on Git.</summary>
    Uncommitted,

    /// <summary>Everything is committed, but the latest commits have not been pushed.</summary>
    NotPushed,

    /// <summary>No remote at all: the project only exists on this PC.</summary>
    LocalOnly,
}

/// <summary>One repository as the Git module shows it: counts and changed paths, no diffs.</summary>
public sealed record GitRepoStatus
{
    public required string Root { get; init; }

    public string Name => Title ?? Path.GetFileName(Root.TrimEnd('\\', '/'));

    /// <summary>The session's name, for a project without a repository (its folder is often a game's or a tool's).</summary>
    public string? Title { get; init; }

    /// <summary>False for a project open in Claude whose folder has no Git repository (yet).</summary>
    public bool IsRepository { get; init; } = true;

    /// <summary>Branch name, or null when HEAD is detached.</summary>
    public string? Branch { get; init; }

    /// <summary>Short commit id when detached.</summary>
    public string? DetachedAt { get; init; }

    public bool HasUpstream { get; init; }

    /// <summary>Commits on the checked-out branch (0 before the first commit).</summary>
    public int Commits { get; init; }

    /// <summary>Local branches with commits not yet merged into the checked-out branch (worktree branches included).</summary>
    public int UnmergedBranches { get; init; }

    public int Ahead { get; init; }

    public int Behind { get; init; }

    public int Staged { get; init; }

    public int Modified { get; init; }

    public int Untracked { get; init; }

    public int Conflicts { get; init; }

    /// <summary>Entries counted as both staged and modified.</summary>
    public int Overlap { get; init; }

    /// <summary>Every path with a change, staged or not, tracked or not.</summary>
    public int Changed => Staged + Modified + Untracked + Conflicts - Overlap;

    public bool IsClean => Changed == 0;

    /// <summary>Every uncommitted path, in git's order: what the Git tab's fold-down list shows.</summary>
    public IReadOnlyList<GitChangedFile> Files { get; init; } = [];

    /// <summary>Uncommitted paths a tool rewrites again and again (see <see cref="GitRoutineChanges"/>): listed apart,
    /// folded, and left out of every count above.</summary>
    public IReadOnlyList<GitChangedFile> RoutineFiles { get; init; } = [];

    public string? LastCommitSubject { get; init; }

    public DateTimeOffset? LastCommitAt { get; init; }

    /// <summary>"owner/name" of a GitHub origin remote, if any.</summary>
    public string? GitHubRepository { get; init; }

    /// <summary>An origin remote is set, on GitHub or elsewhere.</summary>
    public bool HasRemote { get; init; }

    /// <summary>Commits on the checked-out branch that no branch of origin has. Independent of the branch's tracking setting,
    /// which many pushed repositories don't have.</summary>
    public int Unpushed { get; init; }

    /// <summary>Whether the GitHub repository is public (filled in by <see cref="GitService"/>).</summary>
    public GitHubVisibility Visibility { get; init; }

    public GitProjectState State =>
        !IsClean ? GitProjectState.Uncommitted
        : !HasRemote ? GitProjectState.LocalOnly
        : Unpushed > 0 ? GitProjectState.NotPushed
        : Visibility switch
        {
            GitHubVisibility.Public => GitProjectState.Public,
            GitHubVisibility.Private => GitProjectState.Private,
            _ => GitProjectState.Pushed,
        };

    public DateTimeOffset UpdatedAt { get; init; }
}

/// <summary>One uncommitted path. <see cref="Code"/> is one letter: M modified, A added, D deleted, R renamed, C copied,
/// T type changed, U conflict, ? untracked.</summary>
public sealed record GitChangedFile(string Code, string Path)
{
    /// <summary>The change is in the index.</summary>
    public bool IsStaged { get; init; }

    /// <summary>The change is in the working tree (always true for untracked files and conflicts).</summary>
    public bool IsUnstaged { get; init; } = true;

    /// <summary>Why the change counts as routine ("numbers, dates or colours only"); null for a real change.</summary>
    public string? RoutineReason { get; init; }
}

public static class GitStatusParser
{
    /// <summary>Parses <c>git status --porcelain=v2 --branch</c>.</summary>
    public static GitRepoStatus ParseStatus(string root, string output)
    {
        string? branch = null;
        string? oid = null;
        var upstream = false;
        int ahead = 0, behind = 0, staged = 0, modified = 0, untracked = 0, conflicts = 0, overlap = 0;
        var files = new List<GitChangedFile>();

        foreach (var raw in output.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.StartsWith("# branch.head ", StringComparison.Ordinal))
            {
                var head = line["# branch.head ".Length..];
                branch = head == "(detached)" ? null : head;
            }
            else if (line.StartsWith("# branch.oid ", StringComparison.Ordinal))
            {
                var value = line["# branch.oid ".Length..];
                oid = value == "(initial)" ? null : value[..Math.Min(7, value.Length)];
            }
            else if (line.StartsWith("# branch.upstream ", StringComparison.Ordinal))
            {
                upstream = true;
            }
            else if (line.StartsWith("# branch.ab ", StringComparison.Ordinal))
            {
                var parts = line["# branch.ab ".Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2)
                {
                    int.TryParse(parts[0].TrimStart('+'), NumberStyles.Integer, CultureInfo.InvariantCulture, out ahead);
                    int.TryParse(parts[1].TrimStart('-'), NumberStyles.Integer, CultureInfo.InvariantCulture, out behind);
                }
            }
            else if (line.Length > 3 && (line[0] == '1' || line[0] == '2') && line[1] == ' ')
            {
                var isStaged = line[2] != '.';
                var isModified = line[3] != '.';
                staged += isStaged ? 1 : 0;
                modified += isModified ? 1 : 0;
                overlap += isStaged && isModified ? 1 : 0;
                // "1 XY sub mH mI mW hH hI path"; "2 XY sub mH mI mW hH hI Xscore path<TAB>origPath".
                var fields = line.Split(' ', line[0] == '1' ? 9 : 10);
                if (fields.Length == (line[0] == '1' ? 9 : 10))
                {
                    var path = fields[^1].Split('\t')[0];
                    files.Add(new GitChangedFile((isModified ? line[3] : line[2]).ToString(), Unquote(path)) { IsStaged = isStaged, IsUnstaged = isModified });
                }
            }
            else if (line.StartsWith("u ", StringComparison.Ordinal))
            {
                conflicts++;
                var fields = line.Split(' ', 11);
                if (fields.Length == 11) files.Add(new GitChangedFile("U", Unquote(fields[^1])));
            }
            else if (line.StartsWith("? ", StringComparison.Ordinal))
            {
                untracked++;
                files.Add(new GitChangedFile("?", Unquote(line[2..])));
            }
        }

        return new GitRepoStatus
        {
            Root = root,
            Branch = branch,
            DetachedAt = branch is null ? oid : null,
            HasUpstream = upstream,
            Ahead = ahead,
            Behind = behind,
            Staged = staged,
            Modified = modified,
            Untracked = untracked,
            Conflicts = conflicts,
            Overlap = overlap,
            Files = files,
        };
    }

    /// <summary>git quotes a path with unusual characters ("a b\303\251.txt"); show it without the quotes.</summary>
    private static string Unquote(string path) =>
        path.Length >= 2 && path[0] == '"' && path[^1] == '"' ? path[1..^1] : path;

    /// <summary>Parses <c>git log -1 --format=%ct%x1f%s</c>.</summary>
    public static (DateTimeOffset? At, string? Subject) ParseLastCommit(string output)
    {
        var line = output.Split('\n')[0].TrimEnd('\r');
        var separator = line.IndexOf('\u001f');
        if (separator <= 0 || !long.TryParse(line[..separator], NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds))
        {
            return (null, null);
        }

        var subject = line[(separator + 1)..].Trim();
        return (DateTimeOffset.FromUnixTimeSeconds(seconds), subject.Length > 0 ? subject : null);
    }

    /// <summary>"owner/name" for GitHub remotes in https, ssh or scp form; null otherwise.</summary>
    public static string? ParseGitHubRepository(string? remoteUrl)
    {
        if (string.IsNullOrWhiteSpace(remoteUrl))
        {
            return null;
        }

        var url = remoteUrl.Trim();
        string? path = null;
        foreach (var prefix in new[] { "https://github.com/", "http://github.com/", "ssh://git@github.com/", "git@github.com:", "git://github.com/" })
        {
            if (url.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                path = url[prefix.Length..];
                break;
            }
        }

        if (path is null)
        {
            return null;
        }

        path = path.TrimEnd('/');
        if (path.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
        {
            path = path[..^4];
        }

        var parts = path.Split('/');
        return parts.Length == 2 && parts.All(p => p.Length > 0 && p.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.'))
            ? $"{parts[0]}/{parts[1]}"
            : null;
    }

    /// <summary>
    /// The repository containing <paramref name="path"/>: walks up the parent folders only (never
    /// down), so there is no disk crawling. Returns the working-tree root, or null.
    /// </summary>
    public static string? FindRepositoryRoot(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            var directory = new DirectoryInfo(Path.GetFullPath(path));
            for (var depth = 0; directory is not null && depth < 32; depth++, directory = directory.Parent)
            {
                var git = Path.Combine(directory.FullName, ".git");
                if (Directory.Exists(git) || File.Exists(git))
                {
                    return directory.FullName;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            // Unreadable or malformed path.
        }

        return null;
    }

    /// <summary>Non-empty lines in git's output (one branch per line).</summary>
    public static int CountLines(string? output) =>
        string.IsNullOrEmpty(output) ? 0 : output.Split('\n').Count(l => !string.IsNullOrWhiteSpace(l));

    /// <summary>
    /// The real project behind <paramref name="path"/>: its repository root, or, when that root is a linked
    /// worktree (Claude Code's <c>.claude/worktrees/…</c>, Codex's, <c>git worktree add</c>), the main
    /// repository it belongs to. Submodules and worktrees of a bare repository keep their own root.
    /// </summary>
    public static string? FindProjectRoot(string? path)
    {
        var root = FindRepositoryRoot(path);
        return root is null ? null : MainWorktreeRoot(root) ?? root;
    }

    /// <summary>The main checkout of a linked worktree; null when <paramref name="root"/> is not one.</summary>
    public static string? MainWorktreeRoot(string root)
    {
        if (!File.Exists(Path.Combine(root, ".git")) || GitDirectory(root) is not { } gitDir)
        {
            return null;
        }

        try
        {
            // A linked worktree's git dir is <common>/worktrees/<name> and holds a "commondir" file.
            var commondirFile = Path.Combine(gitDir, "commondir");
            if (!File.Exists(commondirFile))
            {
                return null;
            }

            var target = (File.ReadLines(commondirFile).FirstOrDefault() ?? string.Empty).Trim();
            if (target.Length == 0)
            {
                return null;
            }

            var common = new DirectoryInfo(Path.GetFullPath(Path.IsPathRooted(target) ? target : Path.Combine(gitDir, target)));
            if (!string.Equals(common.Name, ".git", StringComparison.OrdinalIgnoreCase) || common.Parent is not { } main
                || !Directory.Exists(common.FullName))
            {
                return null; // bare repository or unexpected layout: keep the worktree itself
            }

            return main.FullName;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>The checked-out branch from <c>.git/HEAD</c> without running git; null when detached or unreadable.</summary>
    public static string? ReadHeadBranch(string gitDir)
    {
        try
        {
            var head = File.ReadAllText(Path.Combine(gitDir, "HEAD")).Trim();
            const string Prefix = "ref: refs/heads/";
            return head.StartsWith(Prefix, StringComparison.Ordinal) ? head[Prefix.Length..] : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The git directory of a working tree (worktrees and submodules use a .git file).</summary>
    public static string? GitDirectory(string root)
    {
        var git = Path.Combine(root, ".git");
        if (Directory.Exists(git))
        {
            return git;
        }

        try
        {
            if (File.Exists(git))
            {
                var line = File.ReadLines(git).FirstOrDefault() ?? string.Empty;
                if (line.StartsWith("gitdir:", StringComparison.OrdinalIgnoreCase))
                {
                    var target = line["gitdir:".Length..].Trim();
                    return Path.GetFullPath(Path.IsPathRooted(target) ? target : Path.Combine(root, target));
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Fall through.
        }

        return null;
    }
}
