using Quotalis.Core.Formatting;
using Quotalis.Core.Git;
using Quotalis.Core.Modules;

namespace Quotalis.ViewModels;

/// <summary>
/// One project in the Git panel: name, branch, uncommitted changes and what isn't merged or pushed yet, plus the
/// fold-down list of every uncommitted file (open by default; the ones you close stay closed across refreshes).
/// </summary>
public sealed class GitRepoRow : ObservableObject
{
    private readonly Action<string, bool> _onToggled;
    private bool _isExpanded;
    private readonly Action<string, bool>? _onRoutineToggled;
    private bool _isRoutineExpanded;

    public GitRepoRow(string root, string name, string branch, int changed, string pending,
        IReadOnlyList<GitChangedFile> files, bool isExpanded, Action<string, bool> onToggled,
        IReadOnlyList<GitChangedFile>? routineFiles = null, bool isRoutineExpanded = false, Action<string, bool>? onRoutineToggled = null)
    {
        RoutineFiles = routineFiles ?? [];
        _isRoutineExpanded = isRoutineExpanded;
        _onRoutineToggled = onRoutineToggled;
        Root = root;
        Name = name;
        Branch = branch;
        Changed = changed;
        Pending = pending;
        Files = files;
        _isExpanded = isExpanded;
        _onToggled = onToggled;
    }

    public string Root { get; }

    public string Name { get; }

    public string Branch { get; }

    public int Changed { get; }

    public string Pending { get; }

    public IReadOnlyList<GitChangedFile> Files { get; }

    public bool IsClean => Changed == 0;

    /// <summary>The fold-down line shows when git listed at least one path.</summary>
    public bool HasFiles => Files.Count > 0;

    /// <summary>"Uncommitted changes (12)".</summary>
    public string FilesTitle => $"Uncommitted changes ({Files.Count.ToString(System.Globalization.CultureInfo.CurrentCulture)})";

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (SetProperty(ref _isExpanded, value))
            {
                OnPropertyChanged(nameof(ArrowGlyph));
                _onToggled(Root, value);
            }
        }
    }

    /// <summary>Chevron right when closed, down when open (Segoe Fluent Icons).</summary>
    public string ArrowGlyph => _isExpanded ? "\uE70D" : "\uE76C";

    public void Toggle() => IsExpanded = !IsExpanded;

    /// <summary>Changes a tool keeps rewriting (regenerated stats, line endings, generated files): not counted, listed
    /// apart in grey, folded by default.</summary>
    public IReadOnlyList<GitChangedFile> RoutineFiles { get; }

    public bool HasRoutineFiles => RoutineFiles.Count > 0;

    /// <summary>"Routine changes (23)".</summary>
    public string RoutineTitle => $"Routine changes ({RoutineFiles.Count.ToString(System.Globalization.CultureInfo.CurrentCulture)})";

    public bool IsRoutineExpanded
    {
        get => _isRoutineExpanded;
        set
        {
            if (SetProperty(ref _isRoutineExpanded, value))
            {
                OnPropertyChanged(nameof(RoutineArrowGlyph));
                _onRoutineToggled?.Invoke(Root, value);
            }
        }
    }

    public string RoutineArrowGlyph => _isRoutineExpanded ? "\uE70D" : "\uE76C";

    public void ToggleRoutine() => IsRoutineExpanded = !IsRoutineExpanded;

    public bool IsDirty => Changed > 0;

    /// <summary>Where the latest version lives: the colour of the name.</summary>
    public GitProjectState State { get; init; }

    /// <summary>The colour in words, for the tooltip and screen readers.</summary>
    public string StateText => Describe(State);

    public string AccessibleName => $"{Name}, {StateText}";

    internal static string Describe(GitProjectState state) => state switch
    {
        GitProjectState.Public => "Latest version is on public GitHub",
        GitProjectState.Private => "Latest version is on private GitHub",
        GitProjectState.Uncommitted => "Uncommitted changes, this version is not on Git",
        GitProjectState.NotPushed => "Committed on this PC, not pushed yet",
        GitProjectState.LocalOnly => "Local only, never sent to Git",
        _ => "Latest version is pushed",
    };

    /// <summary>"3" and " changes", drawn hot pink.</summary>
    public string ChangedNumber => Changed.ToString(System.Globalization.CultureInfo.CurrentCulture);

    public string ChangedCaption => Changed == 1 ? " change" : " changes";
}

/// <summary>
/// Local repository status: the active project first, then every other project Quotalis follows that has commits
/// (the manifest kept in settings, uncapped), newest first.
/// </summary>
public sealed class GitViewModel : ModuleViewModel
{
    private GitRepoStatus? _active;
    private IReadOnlyList<GitRepoRow> _others = [];
    private IReadOnlyList<GitRepoRow> _leftColumn = [];
    private IReadOnlyList<GitRepoRow> _rightColumn = [];
    private GitRepoRow? _activeRow;
    private readonly HashSet<string> _collapsed = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Projects whose routine list you opened (it starts folded).</summary>
    private readonly HashSet<string> _routineOpen = new(StringComparer.OrdinalIgnoreCase);
    private DateTimeOffset _now = DateTimeOffset.UtcNow;

    public GitViewModel()
        : base(ModuleId.Git)
    {
    }

    /// <summary>The user picked another repository.</summary>
    public event Action<string>? RepositorySelected;

    public GitRepoStatus? Active => _active;

    public string RepoName => _active?.Name ?? string.Empty;

    public string BranchText => _active is null ? string.Empty
        : !_active.IsRepository ? "No Git"
        : _active.Branch ?? (_active.DetachedAt is { } at ? $"detached at {at}" : "detached");

    public string ChangesFigure => _active is null ? string.Empty : _active.IsClean ? "Clean" : _active.Changed.ToString(System.Globalization.CultureInfo.CurrentCulture);

    /// <summary>The big figure: a hot pink count while there are uncommitted changes, neon green "Clean" otherwise.</summary>
    public bool ActiveIsClean => _active is { IsClean: true, IsRepository: true };

    /// <summary>False for an open project without a repository: no counts, sync or commits to show.</summary>
    public bool ActiveIsRepository => _active is { IsRepository: true };

    public bool ActiveIsDirty => _active is { IsClean: false };

    public string ChangesCaption => _active is { IsRepository: false } ? "This project has no Git repository yet"
        : _active is null || _active.IsClean ? "no uncommitted changes"
        : _active.Changed == 1 ? "uncommitted change" : "uncommitted changes";

    public string ChangesDetail
    {
        get
        {
            if (_active is null)
            {
                return string.Empty;
            }

            if (!_active.IsRepository)
            {
                return _active.Root;
            }

            var routine = _active.RoutineFiles.Count == 0 ? null
                : $"{DisplayFormat.Count(_active.RoutineFiles.Count, "routine change", "routine changes")} hidden";
            if (_active.IsClean)
            {
                return routine ?? string.Empty;
            }

            var parts = new List<string>();
            if (_active.Staged > 0) parts.Add($"{_active.Staged} staged");
            if (_active.Modified > 0) parts.Add($"{_active.Modified} modified");
            if (_active.Untracked > 0) parts.Add($"{_active.Untracked} new");
            if (_active.Conflicts > 0) parts.Add(DisplayFormat.Count(_active.Conflicts, "conflict", "conflicts"));
            return string.Join(", ", parts) + (routine is null ? string.Empty : $" · {routine}");
        }
    }

    public string SyncText => _active switch
    {
        null => string.Empty,
        { HasUpstream: false, HasRemote: false } => "Not published",
        { HasUpstream: false, Unpushed: 0 } => "Up to date",
        { HasUpstream: false, Unpushed: var u } => $"{u} to push",
        { Ahead: 0, Behind: 0 } => "Up to date",
        { Ahead: var a, Behind: 0 } => $"{a} to push",
        { Ahead: 0, Behind: var b } => $"{b} to pull",
        { Ahead: var a, Behind: var b } => $"{a} to push, {b} to pull",
    };

    public string SyncGlyph => _active switch
    {
        { HasUpstream: false, HasRemote: true, Unpushed: 0 } => "", // check
        { HasUpstream: false, HasRemote: true } => "", // sync
        { HasUpstream: false } => "", // cloud
        { Ahead: 0, Behind: 0 } => "", // check
        _ => "", // sync
    };

    /// <summary>"128 commits · 2 unmerged branches" for the active project (push and pull are on the sync line above).</summary>
    public string CommitCountsText => _active is null ? string.Empty : CommitCounts(_active, verbose: true);

    internal static string CommitCounts(GitRepoStatus r, bool verbose)
    {
        var parts = new List<string> { DisplayFormat.Count(r.Commits, "commit", "commits") };
        if (!verbose)
        {
            if (r.Ahead > 0) parts.Add($"{r.Ahead} to push");
            if (r.Behind > 0) parts.Add($"{r.Behind} to pull");
            if (!r.HasRemote) parts.Add("local only");
            else if (!r.HasUpstream && r.Unpushed > 0) parts.Add($"{r.Unpushed} to push");
        }

        if (r.UnmergedBranches > 0) parts.Add(DisplayFormat.Count(r.UnmergedBranches, verbose ? "unmerged branch" : "unmerged", verbose ? "unmerged branches" : "unmerged"));
        return string.Join(" · ", parts);
    }

    public string LastCommitSubject => _active?.LastCommitSubject ?? "No commits yet";

    public string LastCommitAgo => _active?.LastCommitAt is { } at ? DisplayFormat.Ago(_now - at) : string.Empty;

    /// <summary>The featured repository: its branch.</summary>
    public string CompactText => _active is null ? string.Empty : BranchText;

    /// <summary>"3 changes" or "clean".</summary>
    public string CompactDetail => _active is null or { IsRepository: false } ? string.Empty
        : _active.IsClean ? "clean" : DisplayFormat.Count(_active.Changed, "change", "changes");

    public IReadOnlyList<GitRepoRow> Others => _others;

    /// <summary>The active project's fold-down list of uncommitted files.</summary>
    public GitRepoRow? ActiveRow => _activeRow;

    private GitRepoRow Row(GitRepoStatus r, string pending) =>
        new(r.Root, r.Name, r.Branch ?? "detached", r.IsClean ? 0 : r.Changed, pending, r.Files, !_collapsed.Contains(r.Root),
            (root, open) => { if (open) _collapsed.Remove(root); else _collapsed.Add(root); },
            r.RoutineFiles, _routineOpen.Contains(r.Root),
            (root, open) => { if (open) _routineOpen.Add(root); else _routineOpen.Remove(root); })
        { State = r.State };

    /// <summary>The list runs in two columns, read left to right: newest first, second newest beside it.</summary>
    public IReadOnlyList<GitRepoRow> LeftColumn => _leftColumn;

    public IReadOnlyList<GitRepoRow> RightColumn => _rightColumn;

    public GitProjectState ActiveState => _active?.State ?? GitProjectState.Pushed;

    public string ActiveStateText => _active is { IsRepository: false } ? "Only on this PC, no Git repository" : GitRepoRow.Describe(ActiveState);

    public bool HasOthers => _others.Count > 0;

    public string ProjectsCountText => DisplayFormat.Count(_others.Count + (_active is null ? 0 : 1), "project", "projects");

    public string AccessibleSummary => _active is null ? "No repository"
        : !_active.IsRepository ? $"{RepoName}, {ActiveStateText}"
        : $"{RepoName}, branch {BranchText}, {(_active.IsClean ? "clean" : $"{_active.Changed} {ChangesCaption}")}, {SyncText}, {ActiveStateText}";

    public void Update(ModuleStatus status, IReadOnlyList<GitRepoStatus> repositories, DateTimeOffset now)
    {
        _now = now;
        _active = repositories.FirstOrDefault();
        _others = repositories.Skip(1)
            .Where(r => r.Commits > 0)
            .Select(r => Row(r, CommitCounts(r, verbose: false)))
            .ToList();
        _leftColumn = _others.Where((_, i) => i % 2 == 0).ToList();
        _rightColumn = _others.Where((_, i) => i % 2 == 1).ToList();
        _activeRow = _active is null ? null : Row(_active, string.Empty);
        SetStatus(status.IsReady && _active is null ? ModuleStatus.Loading : status);
        OnAllPropertiesChanged();
    }

    public void Select(string root) => RepositorySelected?.Invoke(root);

    // GitHub contributions (soybean-alien's profile calendar) -------------------------------------------

    public const int ContributionWeeks = 15;

    private IReadOnlyList<ContributionDay> _contributions = [];
    private string? _contributionsNote;
    private int _inspected = -1;
    private int _pinned = -1;

    /// <summary>Raised after new days arrived (the grid rebuilds its cells).</summary>
    public event Action? ContributionsChanged;

    public IReadOnlyList<ContributionDay> Contributions => _contributions;

    public bool HasContributions => _contributions.Count > 0;

    public bool HasContributionsNote => _contributions.Count == 0 && _contributionsNote is not null;

    public string ContributionsNote => _contributionsNote ?? string.Empty;

    public string ContributionsTitle => $"GitHub contributions · {GitHubContributions.Login}";

    public string ContributionsTotal => $"{_contributions.Sum(d => d.Count).ToString("N0", System.Globalization.CultureInfo.CurrentCulture)} in {ContributionWeeks} weeks";

    public string ContributionsSummary => DisplayFormat.Count(_contributions.Count(d => d.Count > 0), "active day", "active days");

    /// <summary>"Oct 24: 3 contributions" for the hovered or pinned day, else a hint.</summary>
    public string ContributionsReadout
    {
        get
        {
            var index = _inspected >= 0 ? _inspected : _pinned;
            if (index < 0 || index >= _contributions.Count)
            {
                return "Hover a day for its contributions, or click to keep it.";
            }

            var day = _contributions[index];
            var when = day.Date.ToString("MMM d", System.Globalization.CultureInfo.CurrentCulture);
            return $"{when}: {DisplayFormat.Count(day.Count, "contribution", "contributions")}{(index == _pinned && _inspected < 0 ? " · pinned" : string.Empty)}";
        }
    }

    public int PinnedContribution => _pinned;

    public void SetContributions(ContributionCalendar? calendar, string? note)
    {
        _contributions = calendar?.LastWeeks(ContributionWeeks) ?? [];
        _contributionsNote = note;
        _inspected = -1;
        _pinned = -1;
        OnPropertyChanged(nameof(Contributions));
        OnPropertyChanged(nameof(HasContributions));
        OnPropertyChanged(nameof(HasContributionsNote));
        OnPropertyChanged(nameof(ContributionsNote));
        OnPropertyChanged(nameof(ContributionsTotal));
        OnPropertyChanged(nameof(ContributionsSummary));
        OnPropertyChanged(nameof(ContributionsReadout));
        ContributionsChanged?.Invoke();
    }

    public void InspectContribution(int index)
    {
        _inspected = index;
        OnPropertyChanged(nameof(ContributionsReadout));
    }

    public void PinContribution(int index)
    {
        _pinned = _pinned == index ? -1 : index;
        OnPropertyChanged(nameof(PinnedContribution));
        OnPropertyChanged(nameof(ContributionsReadout));
    }

    protected override string EmptyTitle => "No repository yet";

    protected override string UnavailableTitle => "Git not found";

    protected override string UnavailableActionLabel => "Get Git";
}
