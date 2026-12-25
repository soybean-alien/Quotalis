using Quotalis.Core.Diagnostics;
using Quotalis.Core.Modules;

namespace Quotalis.Core.Git;

/// <summary>
/// Local Git status for a handful of known repositories: the ones added in Settings and the project
/// folders of recent Claude Code and Codex sessions. Never searches the disk.
/// <list type="bullet">
/// <item>Event-driven: a watcher on each repository's <c>.git</c> folder reacts to commits, checkouts,
/// staging and fetches (HEAD, index, refs). Nothing polls.</item>
/// <item>Working-tree edits do not touch <c>.git</c>, so the panel refreshes when it is shown, and
/// while it is shown, when an AI session reports activity in that folder. The compact island shows
/// no Git data, so a hidden panel costs no git processes.</item>
/// <item>Reads use <c>--no-optional-locks</c>, so git never rewrites the index on our behalf (which
/// would also retrigger the watcher).</item>
/// </list>
/// </summary>
public sealed class GitService : IDisposable
{
    /// <summary>The project manifest has no practical cap: every project followed stays listed until its folder is gone.</summary>
    public const int MaxRecent = int.MaxValue;
    private static readonly TimeSpan NewProjectSettle = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan ActivityThrottle = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SwitchThrottle = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(600);
    private static readonly StringComparer PathComparer = StringComparer.OrdinalIgnoreCase;

    private readonly Func<string?> _findGit;
    private readonly TimeProvider _time;
    private readonly object _gate = new();
    private readonly SemaphoreSlim _readLock = new(1, 1);
    private readonly Dictionary<string, GitRepoStatus> _status = new(PathComparer);
    private readonly Dictionary<string, string> _errors = new(PathComparer);
    private readonly Dictionary<string, GitHubVisibility> _visibility = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, FileSystemWatcher> _watchers = new(PathComparer);
    private readonly Dictionary<string, FileSystemWatcher> _folderWatchers = new(PathComparer);
    private readonly HashSet<string> _adopting = new(PathComparer);
    private readonly Dictionary<string, CancellationTokenSource> _pending = new(PathComparer);
    private readonly Dictionary<string, DateTimeOffset> _lastRead = new(PathComparer);
    private List<string> _configured = [];
    private List<string> _recent = [];
    private readonly List<string> _found = [];
    private readonly HashSet<string> _searchedFolders = new(PathComparer);
    private readonly Dictionary<string, string> _lastActivity = new(StringComparer.Ordinal);
    private string? _active;
    private string? _open;
    private bool _picked;
    private GitRepoStatus? _plain;
    private FileSystemWatcher? _plainWatcher;
    private bool _claudeInFront;
    private string? _git;
    private bool _enabled;
    private bool _visible;
    private bool _disposed;

    public GitService(Func<string?>? findGit = null, TimeProvider? time = null)
    {
        _findGit = findGit ?? (() => ProcessRunner.FindExecutable("git", @"%ProgramFiles%\Git\cmd\git.exe"));
        _time = time ?? TimeProvider.System;
    }

    /// <summary>Raised on a background thread when any repository's status changed.</summary>
    public event Action? Changed;

    /// <summary>The list of recent project repositories changed (to persist it).</summary>
    public event Action<IReadOnlyList<string>>? RecentChanged;

    public ModuleStatus Status
    {
        get
        {
            lock (_gate)
            {
                if (!_enabled)
                {
                    return ModuleStatus.Disabled;
                }

                if (_git is null)
                {
                    return new ModuleStatus(ModuleState.Unavailable, "Git is not installed. Install Git for Windows to see branches and changes here.");
                }

                if (_plain is not null)
                {
                    return ModuleStatus.Ready;
                }

                var roots = RootsLocked();
                if (roots.Count == 0)
                {
                    return new ModuleStatus(ModuleState.Empty, "Start Claude Code or Codex in a repository, or add one in Settings.");
                }

                if (roots.Any(_status.ContainsKey))
                {
                    return ModuleStatus.Ready;
                }

                return roots.All(_errors.ContainsKey)
                    ? new ModuleStatus(ModuleState.Error, "Git could not read these repositories.")
                    : ModuleStatus.Loading;
            }
        }
    }

    /// <summary>The open project without a repository, if that is what is shown, then the repositories with a status: the
    /// active one first.</summary>
    public IReadOnlyList<GitRepoStatus> Repositories
    {
        get
        {
            lock (_gate)
            {
                var repositories = RootsLocked().Where(_status.ContainsKey).Select(r => WithVisibilityLocked(_status[r]));
                return (_plain is null ? repositories : repositories.Prepend(_plain)).ToList();
            }
        }
    }

    private GitRepoStatus WithVisibilityLocked(GitRepoStatus status) =>
        status.GitHubRepository is { } name && _visibility.TryGetValue(name, out var visibility) ? status with { Visibility = visibility } : status;

    /// <summary>What GitHub said about the repositories' visibility, by "owner/name".</summary>
    public void SetVisibility(IReadOnlyDictionary<string, GitHubVisibility> visibility)
    {
        lock (_gate)
        {
            foreach (var (name, value) in visibility)
            {
                _visibility[name] = value;
            }
        }

        Changed?.Invoke();
    }

    public GitRepoStatus? Active => Repositories.FirstOrDefault();

    /// <summary>The project shown first, whether or not git has read it yet.</summary>
    internal string? ActiveRoot
    {
        get
        {
            lock (_gate)
            {
                return RootsLocked().FirstOrDefault();
            }
        }
    }

    public IReadOnlyList<string> Recent
    {
        get
        {
            lock (_gate)
            {
                return _recent.ToList();
            }
        }
    }

    /// <summary>Applies settings. Starts or stops watchers; reads what is new.</summary>
    public void Configure(bool enabled, IEnumerable<string> configured, IEnumerable<string> recent)
    {
        List<string> toRead;
        lock (_gate)
        {
            _enabled = enabled && !_disposed;
            if (!_enabled)
            {
                SetPlainLocked(null);
                _open = null;
            }

            _git = _enabled ? _findGit() : null;
            _configured = Distinct(configured.Select(GitStatusParser.FindProjectRoot)).ToList();
            if (_recent.Count == 0)
            {
                _recent = Distinct(recent.Select(GitStatusParser.FindProjectRoot)).Take(MaxRecent).ToList();
            }

            if (_enabled && _git is not null)
            {
                foreach (var root in _recent)
                {
                    FindNeighboursLocked(root);
                }
            }

            var roots = _enabled && _git is not null ? RootsLocked() : [];
            foreach (var stale in _watchers.Keys.Where(k => !roots.Contains(k, PathComparer)).ToList())
            {
                _watchers[stale].Dispose();
                _watchers.Remove(stale);
            }

            if (roots.Count == 0)
            {
                foreach (var watcher in _folderWatchers.Values)
                {
                    watcher.Dispose();
                }

                _folderWatchers.Clear();
            }

            foreach (var root in roots)
            {
                Watch(root);
            }

            toRead = roots.Where(r => !_status.ContainsKey(r)).ToList();
        }

        foreach (var root in toRead)
        {
            _ = ReadAsync(root);
        }

        Changed?.Invoke();
    }

    /// <summary>
    /// An AI session is working in <paramref name="path"/>: follow its repository and refresh it (at most every 10 s,
    /// since sessions write constantly). It becomes the active one when that tool's work moved to another project, so a
    /// project the user opened or picked stays while the same session keeps writing. While the Claude app is in front,
    /// the session open there decides (<see cref="NoteOpenProject"/>), never one working in the background.
    /// </summary>
    /// <param name="source">The tool that reports, so Claude and Codex working side by side don't take turns.</param>
    public void NoteProjectPath(string? path, string source = "") => Note(path, source, opened: false);

    /// <summary>
    /// The user opened a session of <paramref name="path"/> in the Claude app: show its repository right away. A folder
    /// without one (a game's or a tool's folder, a new project) shows the followed project named like the session, else the
    /// session itself under its name, until the folder gets a repository.
    /// </summary>
    public void NoteOpenProject(string? path, string? session = null)
    {
        if (path is null || session is null || GitStatusParser.FindProjectRoot(path) is not null)
        {
            Note(path, string.Empty, opened: true);
            return;
        }

        string? sameName;
        lock (_gate)
        {
            sameName = RootsLocked().FirstOrDefault(r => string.Equals(WithoutNumber(Path.GetFileName(r)), WithoutNumber(session), StringComparison.OrdinalIgnoreCase));
        }

        if (sameName is not null)
        {
            Note(sameName, string.Empty, opened: true);
            return;
        }

        lock (_gate)
        {
            // The name counts too: two sessions can share a folder. Coming back to the same one keeps a project picked by hand.
            var open = path + "|" + session;
            if (!_enabled || _git is null || (_open == open && (_picked || _plain is not null)))
            {
                return;
            }

            _open = open;
            _picked = false;
            SetPlainLocked(new GitRepoStatus { Root = path, Title = session, IsRepository = false, UpdatedAt = _time.GetUtcNow() });
        }

        Changed?.Invoke();
    }

    /// <summary>"29 - My mod" and "My mod" are the same project.</summary>
    private static string WithoutNumber(string name)
    {
        var digits = name.TakeWhile(char.IsAsciiDigit).Count();
        return digits > 0 && name.AsSpan(digits).StartsWith(" - ") ? name[(digits + 3)..].Trim() : name.Trim();
    }

    private void SetPlainLocked(GitRepoStatus? project)
    {
        _plainWatcher?.Dispose();
        _plainWatcher = null;
        _plain = project;
        if (project is null || !Directory.Exists(project.Root))
        {
            return;
        }

        try
        {
            // Only the folder itself is watched, and only for a repository being made in it.
            var watcher = new FileSystemWatcher(project.Root, ".git") { NotifyFilter = NotifyFilters.DirectoryName | NotifyFilters.FileName };
            watcher.Created += (_, _) => _ = ShowNewRepositoryAsync(project);
            watcher.EnableRaisingEvents = true;
            _plainWatcher = watcher;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            Log.Debug("git", "Project folder not watched", new { error = ex.GetType().Name });
        }
    }

    private async Task ShowNewRepositoryAsync(GitRepoStatus project)
    {
        await Task.Delay(NewProjectSettle, _time).ConfigureAwait(false);
        lock (_gate)
        {
            if (_disposed || !ReferenceEquals(_plain, project))
            {
                return;
            }
        }

        NoteOpenProject(project.Root, project.Title);
    }

    /// <summary>Whether the Claude app is the window in front.</summary>
    public void SetClaudeInFront(bool inFront)
    {
        lock (_gate)
        {
            _claudeInFront = inFront;
        }
    }

    private void Note(string? path, string source, bool opened)
    {
        // Worktrees count as their project: a session in .claude/worktrees/x shows the main checkout.
        var root = GitStatusParser.FindProjectRoot(path);
        if (root is null)
        {
            return;
        }

        bool listChanged;
        bool activeChanged;
        bool read;
        List<string> recent;
        List<string> found;
        lock (_gate)
        {
            if (!_enabled || _git is null)
            {
                return;
            }

            bool follow;
            if (opened)
            {
                // Coming back to the same session keeps a project picked by hand; another session replaces it.
                follow = !_picked || !PathComparer.Equals(_open, root);
                _open = root;
            }
            else
            {
                var moved = !_lastActivity.TryGetValue(source, out var before) || !PathComparer.Equals(before, root);
                _lastActivity[source] = root;
                follow = moved && !(_claudeInFront && _open is not null);
            }

            var shown = _plain?.Root ?? RootsLocked().FirstOrDefault();
            if (follow)
            {
                SetPlainLocked(null);
                listChanged = _recent.Count == 0 || !PathComparer.Equals(_recent[0], root);
                _recent.RemoveAll(r => PathComparer.Equals(r, root));
                _recent.Insert(0, root);
                _active = root;
                _picked = false;
            }
            else
            {
                listChanged = !_recent.Contains(root, PathComparer);
                if (listChanged)
                {
                    _active ??= RootsLocked().FirstOrDefault();
                    _recent.Add(root);
                }
            }

            activeChanged = !PathComparer.Equals(shown, _plain?.Root ?? RootsLocked().FirstOrDefault());
            if (_recent.Count > MaxRecent)
            {
                _recent.RemoveRange(MaxRecent, _recent.Count - MaxRecent);
            }

            recent = _recent.ToList();
            Watch(root);
            found = FindNeighboursLocked(root).Where(r => !_status.ContainsKey(r) && !PathComparer.Equals(r, root)).ToList();
            foreach (var neighbour in found)
            {
                Watch(neighbour);
            }

            // First sight of a repository: read once (branch and remote feed GitHub). Afterwards only
            // while the panel is on screen.
            read = !_lastRead.TryGetValue(root, out var last) || (_visible && _time.GetUtcNow() - last >= (activeChanged ? SwitchThrottle : ActivityThrottle));
        }

        if (listChanged)
        {
            RecentChanged?.Invoke(recent);
        }

        if (listChanged || activeChanged)
        {
            Changed?.Invoke();
        }

        if (read)
        {
            _ = ReadAsync(root);
        }

        foreach (var neighbour in found)
        {
            _ = ReadAsync(neighbour);
        }
    }

    /// <summary>The Git panel is (or is no longer) on screen.</summary>
    public void SetVisible(bool visible)
    {
        lock (_gate)
        {
            _visible = visible;
        }
    }

    /// <summary>Makes a repository the active one (the user picked it).</summary>
    public void SetActive(string root)
    {
        lock (_gate)
        {
            _active = RootsLocked().FirstOrDefault(r => PathComparer.Equals(r, root)) ?? _active;
            _picked = true;
            SetPlainLocked(null);
        }

        Changed?.Invoke();
    }

    /// <summary>Re-reads every repository not read in the last few seconds (the panel was opened).</summary>
    public async Task RefreshAsync()
    {
        List<string> roots;
        lock (_gate)
        {
            if (!_enabled)
            {
                return;
            }

            _git ??= _findGit();
            var now = _time.GetUtcNow();
            roots = RootsLocked().Where(r => !_lastRead.TryGetValue(r, out var last) || now - last > TimeSpan.FromSeconds(3)).ToList();
        }

        foreach (var root in roots)
        {
            await ReadAsync(root);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _enabled = false;
            SetPlainLocked(null);
            foreach (var watcher in _watchers.Values)
            {
                watcher.Dispose();
            }

            _watchers.Clear();
            foreach (var watcher in _folderWatchers.Values)
            {
                watcher.Dispose();
            }

            _folderWatchers.Clear();
            foreach (var pending in _pending.Values)
            {
                pending.Cancel();
            }

            _pending.Clear();
        }
    }

    private List<string> RootsLocked()
    {
        var roots = new List<string>();
        if (_active is not null)
        {
            roots.Add(_active);
        }

        roots.AddRange(_recent);
        roots.AddRange(_configured);
        roots.AddRange(_found);
        return Distinct(roots).ToList();
    }

    private static IEnumerable<string> Distinct(IEnumerable<string?> roots) =>
        roots.Where(r => r is not null).Select(r => r!).Distinct(PathComparer);

    /// <summary>
    /// The projects beside one an AI session worked in (all of Desktop\Projects, say) are listed too, whether or not a
    /// session ever ran there. Each folder is searched once; <see cref="WatchProjectsFolder"/> reports later ones.
    /// </summary>
    private IReadOnlyList<string> FindNeighboursLocked(string root)
    {
        var folder = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(root));
        if (folder is null || Path.GetDirectoryName(folder) is null || !_searchedFolders.Add(folder))
        {
            return [];
        }

        var found = CommittedProjectsIn(folder);
        _found.AddRange(found);
        return found;
    }

    /// <summary>The committed projects directly inside <paramref name="folder"/>, latest commit first.</summary>
    internal static IReadOnlyList<string> CommittedProjectsIn(string folder)
    {
        try
        {
            return Directory.GetDirectories(folder)
                .Where(IsCommittedProject)
                .OrderByDescending(p => File.GetLastWriteTimeUtc(Path.Combine(p, ".git", "logs", "HEAD")))
                .ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private void Watch(string root)
    {
        WatchProjectsFolder(root);
        if (_watchers.ContainsKey(root))
        {
            return;
        }

        var gitDir = GitStatusParser.GitDirectory(root);
        if (gitDir is null)
        {
            return;
        }

        try
        {
            var watcher = new FileSystemWatcher(gitDir)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.DirectoryName,
            };
            FileSystemEventHandler handler = (_, e) => OnGitChanged(root, gitDir, e.FullPath);
            watcher.Changed += handler;
            watcher.Created += handler;
            watcher.Deleted += handler;
            watcher.Renamed += (_, e) => OnGitChanged(root, gitDir, e.FullPath);
            watcher.EnableRaisingEvents = true;
            _watchers[root] = watcher;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            Log.Debug("git", "Repository not watched", new { error = ex.GetType().Name });
        }
    }

    /// <summary>
    /// Watches the folder that holds <paramref name="root"/> (e.g. Desktop\Projects) for a new project: one of
    /// its subfolders gets a <c>.gitignore</c> and a local commit, in either order. Drive roots are never watched.
    /// </summary>
    private void WatchProjectsFolder(string root)
    {
        var folder = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(root));
        if (folder is null || Path.GetDirectoryName(folder) is null || _folderWatchers.ContainsKey(folder) || !Directory.Exists(folder))
        {
            return;
        }

        try
        {
            var watcher = new FileSystemWatcher(folder)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite,
                InternalBufferSize = 64 * 1024,
            };
            // .gitignore written; .git/logs/HEAD created or appended (a commit).
            watcher.Filters.Add(".gitignore");
            watcher.Filters.Add("HEAD");
            FileSystemEventHandler handler = (_, e) => OnProjectsFolderChanged(folder, e.FullPath);
            watcher.Created += handler;
            watcher.Changed += handler;
            watcher.Renamed += (_, e) => OnProjectsFolderChanged(folder, e.FullPath);
            watcher.EnableRaisingEvents = true;
            _folderWatchers[folder] = watcher;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            Log.Debug("git", "Projects folder not watched", new { error = ex.GetType().Name });
        }
    }

    /// <summary>
    /// The project folder (a direct child of <paramref name="projectsFolder"/>) that <paramref name="changedFile"/>
    /// belongs to, when it is that project's own <c>.gitignore</c> or <c>.git/logs/HEAD</c>; else null.
    /// Files deeper down (node_modules, nested repos, worktrees) never count.
    /// </summary>
    internal static string? NewProjectFolder(string projectsFolder, string changedFile)
    {
        var relative = Path.GetRelativePath(projectsFolder, changedFile).Replace('\\', '/');
        var parts = relative.Split('/');
        var ownFile = parts.Length switch
        {
            2 => string.Equals(parts[1], ".gitignore", StringComparison.OrdinalIgnoreCase),
            4 => string.Equals(parts[1], ".git", StringComparison.OrdinalIgnoreCase) && parts[2] == "logs" && parts[3] == "HEAD",
            _ => false,
        };
        return ownFile && parts[0] is not ("." or "..") ? Path.Combine(projectsFolder, parts[0]) : null;
    }

    /// <summary>
    /// True when <paramref name="project"/> is a real project ready to follow: its own repository (not a
    /// linked worktree), with a top-level .gitignore and at least one local commit.
    /// </summary>
    internal static bool IsCommittedProject(string project)
    {
        var gitDir = Path.Combine(project, ".git");
        if (!Directory.Exists(gitDir) || !File.Exists(Path.Combine(project, ".gitignore")))
        {
            return false;
        }

        try
        {
            var log = new FileInfo(Path.Combine(gitDir, "logs", "HEAD"));
            if (log.Exists && log.Length > 0)
            {
                return true;
            }

            var heads = Path.Combine(gitDir, "refs", "heads");
            return Directory.Exists(heads) && Directory.EnumerateFiles(heads, "*", SearchOption.AllDirectories).Any();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private void OnProjectsFolderChanged(string projectsFolder, string fullPath)
    {
        if (NewProjectFolder(projectsFolder, fullPath) is not { } project)
        {
            return;
        }

        lock (_gate)
        {
            // Only projects Quotalis isn't following yet; known ones keep their place.
            if (!_enabled || RootsLocked().Contains(project, PathComparer) || !_adopting.Add(project))
            {
                return;
            }
        }

        _ = AdoptNewProjectAsync(project);
    }

    /// <summary>Gives git a moment to finish writing, then follows the project if it is ready.</summary>
    private async Task AdoptNewProjectAsync(string project)
    {
        try
        {
            await Task.Delay(NewProjectSettle, _time).ConfigureAwait(false);
            if (IsCommittedProject(project))
            {
                Log.Info("git", "New project followed", new { name = Path.GetFileName(project) });
                NoteProjectPath(project);
            }
        }
        finally
        {
            lock (_gate)
            {
                _adopting.Remove(project);
            }
        }
    }

    /// <summary>Only files that change what the module shows; objects and logs are ignored.</summary>
    internal static bool IsRelevant(string gitDir, string fullPath)
    {
        var relative = Path.GetRelativePath(gitDir, fullPath).Replace('\\', '/');
        return relative is "HEAD" or "index" or "packed-refs" or "FETCH_HEAD" or "ORIG_HEAD" or "MERGE_HEAD" or "config"
            || relative.StartsWith("refs/", StringComparison.Ordinal);
    }

    private void OnGitChanged(string root, string gitDir, string fullPath)
    {
        if (!IsRelevant(gitDir, fullPath))
        {
            return;
        }

        CancellationTokenSource cts;
        lock (_gate)
        {
            if (!_visible)
            {
                // Editors touch the index constantly; with the panel hidden nothing shows it, and the
                // panel re-reads when opened. Only a branch switch matters now (GitHub follows it),
                // and HEAD can be read without starting git.
                if (Path.GetFileName(fullPath) == "HEAD" && Path.GetDirectoryName(fullPath) == gitDir.TrimEnd(Path.DirectorySeparatorChar))
                {
                    _ = Task.Run(() => UpdateBranchFromHead(root, gitDir));
                }

                return;
            }

            if (_pending.TryGetValue(root, out var previous))
            {
                previous.Cancel();
            }

            cts = new CancellationTokenSource();
            _pending[root] = cts;
        }

        _ = Task.Delay(Debounce, cts.Token).ContinueWith(
            _ => ReadAsync(root),
            cts.Token,
            TaskContinuationOptions.OnlyOnRanToCompletion,
            TaskScheduler.Default);
    }

    private void UpdateBranchFromHead(string root, string gitDir)
    {
        var branch = GitStatusParser.ReadHeadBranch(gitDir);
        lock (_gate)
        {
            if (!_status.TryGetValue(root, out var status) || status.Branch == branch)
            {
                return;
            }

            _status[root] = status with { Branch = branch };
        }

        Changed?.Invoke();
    }

    private async Task ReadAsync(string root)
    {
        string? git;
        lock (_gate)
        {
            git = _git;
            if (!_enabled || git is null)
            {
                return;
            }
        }

        await _readLock.WaitAsync();
        try
        {
            var status = await ReadRepositoryAsync(git, root);
            lock (_gate)
            {
                _lastRead[root] = _time.GetUtcNow();
                if (status is null)
                {
                    _errors[root] = "unreadable";
                    _status.Remove(root);
                }
                else
                {
                    _errors.Remove(root);
                    _status[root] = status;
                }
            }

            Changed?.Invoke();
        }
        catch (Exception ex)
        {
            Log.Debug("git", "Repository read failed", new { error = ex.GetType().Name });
        }
        finally
        {
            _readLock.Release();
        }
    }

    /// <summary>
    /// Moves changes a tool makes again and again (regenerated stats, line-ending churn, generated files) out of the
    /// counts and into <see cref="GitRepoStatus.RoutineFiles"/>. Each git call is optional: one that fails just
    /// leaves its rule out, so a file is never hidden on a guess.
    /// </summary>
    private static async Task<GitRepoStatus> SortRoutineChangesAsync(string git, string root, GitRepoStatus parsed)
    {
        if (parsed.Files.Count == 0)
        {
            return parsed;
        }

        // A repository's own config must not start programs here: no fsmonitor, external diff or textconv driver.
        string[] safe = ["--no-optional-locks", "-c", "core.fsmonitor=false", "-c", "core.quotePath=false", "-C", root];
        var timeout = TimeSpan.FromSeconds(10);

        var paths = parsed.Files.Select(f => f.Path).Take(1000).ToList();
        var attr = await ProcessRunner.RunAsync(git, [.. safe, "check-attr", "-z", "linguist-generated", "--", .. paths], timeout: timeout);
        var generated = attr.Succeeded ? GitRoutineChanges.ParseGenerated(attr.Output) : null;

        HashSet<string>? contentChanged = null;
        HashSet<string>? numbersOnly = null;
        Dictionary<string, List<string>>? history = null;
        if (parsed.Files.Any(GitRoutineChanges.IsTrackedEdit))
        {
            var numstat = await ProcessRunner.RunAsync(git, [.. safe, "diff", "HEAD", "--no-ext-diff", "--no-textconv", "--no-renames",
                "-w", "--ignore-cr-at-eol", "--numstat", "-z"], timeout: timeout);
            contentChanged = numstat.Succeeded ? GitRoutineChanges.ParseNumstat(numstat.Output) : null;

            var candidates = parsed.Files.Where(GitRoutineChanges.IsNumbersCandidate).Select(f => f.Path)
                .Where(p => contentChanged?.Contains(p) != false).Take(GitRoutineChanges.MaxDiffFiles).ToList();
            if (candidates.Count > 0)
            {
                var diff = await ProcessRunner.RunAsync(git, [.. safe, "diff", "HEAD", "--no-ext-diff", "--no-textconv", "--no-renames",
                    "--no-color", "-U0", "--", .. candidates], timeout: timeout);
                numbersOnly = diff.Succeeded ? GitRoutineChanges.ParseNumbersOnly(diff.Output) : null;
            }

            var log = await ProcessRunner.RunAsync(git, [.. safe, "log", "-n", GitRoutineChanges.HistoryDepth.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "--no-renames", "--format=%x1e%s", "--name-only", "HEAD"], timeout: timeout);
            history = log.Succeeded ? GitRoutineChanges.ParseHistory(log.Output) : null;
        }

        var reasons = GitRoutineChanges.Classify(parsed.Files, generated, contentChanged, numbersOnly, history);
        return GitRoutineChanges.Apply(parsed, reasons);
    }

    internal async Task<GitRepoStatus?> ReadRepositoryAsync(string git, string root)
    {
        // Repositories come from AI sessions' working folders, so a repository's own config must not
        // start programs here: core.fsmonitor would run its command on every status.
        var status = await ProcessRunner.RunAsync(git, ["--no-optional-locks", "-c", "core.fsmonitor=false", "-C", root, "status", "--porcelain=v2", "--branch"], timeout: TimeSpan.FromSeconds(10));
        if (!status.Succeeded)
        {
            Log.Debug("git", "git status failed", new { exit = status.ExitCode });
            return null;
        }

        var parsed = await SortRoutineChangesAsync(git, root, GitStatusParser.ParseStatus(root, status.Output));
        var log = await ProcessRunner.RunAsync(git, ["--no-optional-locks", "-C", root, "log", "-1", "--format=%ct%x1f%s"], timeout: TimeSpan.FromSeconds(10));
        var (at, subject) = log.Succeeded ? GitStatusParser.ParseLastCommit(log.Output) : (null, null);
        var remote = await ProcessRunner.RunAsync(git, ["-C", root, "config", "--get", "remote.origin.url"], timeout: TimeSpan.FromSeconds(5));
        var count = await ProcessRunner.RunAsync(git, ["--no-optional-locks", "-C", root, "rev-list", "--count", "HEAD"], timeout: TimeSpan.FromSeconds(10));
        var unmerged = await ProcessRunner.RunAsync(git, ["--no-optional-locks", "-C", root, "branch", "--format=%(refname:short)", "--no-merged", "HEAD"], timeout: TimeSpan.FromSeconds(10));

        var hasRemote = remote.Succeeded && remote.Output.Trim().Length > 0;
        var unpushed = hasRemote
            ? await ProcessRunner.RunAsync(git, ["--no-optional-locks", "-C", root, "rev-list", "--count", "HEAD", "--not", "--remotes=origin"], timeout: TimeSpan.FromSeconds(10))
            : null;

        return parsed with
        {
            HasRemote = hasRemote,
            Unpushed = unpushed is { Succeeded: true } && int.TryParse(unpushed.Output.Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var u) ? u : 0,
            LastCommitAt = at,
            LastCommitSubject = subject,
            GitHubRepository = remote.Succeeded ? GitStatusParser.ParseGitHubRepository(remote.Output) : null,
            Commits = count.Succeeded && int.TryParse(count.Output.Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : 0,
            UnmergedBranches = unmerged.Succeeded ? GitStatusParser.CountLines(unmerged.Output) : 0,
            UpdatedAt = _time.GetUtcNow(),
        };
    }
}
