using Quotalis.Core.Demo;
using Quotalis.Core.Diagnostics;
using Quotalis.Core.Git;
using Quotalis.Core.Models;
using Quotalis.Core.Modules;
using Quotalis.Core.Providers.Claude;
using Quotalis.Core.Settings;
using Quotalis.Platform.Windowing;
using Quotalis.ViewModels;
using Microsoft.UI.Dispatching;

namespace Quotalis;

/// <summary>
/// Owns the Git module: creates its service, applies settings, and moves its results to the view model on the UI
/// thread. A disabled module's service is configured off and does no work: no watchers, timers or processes.
/// </summary>
internal sealed class ModuleHost : IDisposable
{
    private readonly DispatcherQueue _dispatcher;
    private readonly ModuleViewModels _vms;
    private readonly IslandViewModel _island;
    private readonly SettingsStore _settings;
    private readonly bool _demo;
    private readonly GitService _git = new();
    private readonly ClaudeDesktopSessions _claudeSessions = new();
    private ClaudeWindowWatcher? _claudeWindow;
    private int _openSession;
    private DateTimeOffset _contributionsReadAt = DateTimeOffset.MinValue;
    private bool _contributionsBusy;
    private readonly HashSet<string> _visibilityAsked = new(StringComparer.OrdinalIgnoreCase);
    private DateTimeOffset _visibilityReadAt = DateTimeOffset.MinValue;
    private bool _visibilityBusy;

    public ModuleHost(DispatcherQueue dispatcher, ModuleViewModels vms, IslandViewModel island, SettingsStore settings, bool demo)
    {
        _dispatcher = dispatcher;
        _vms = vms;
        _island = island;
        _settings = settings;
        _demo = demo;

        _git.Changed += () => Post(UpdateGit);
        _git.RecentChanged += recent => Post(() => _settings.Update(s => s.GitRecentRepositories = recent.ToList()));
        _vms.Git.RepositorySelected += root => _git.SetActive(root);
        foreach (var vm in _vms.All)
        {
            vm.ActionRequested += OnAction;
        }
    }

    /// <summary>Opens Settings on a section (wired by the host).</summary>
    public Action<string>? OpenSettings { get; set; }

    /// <summary>Applies module switches and configuration. Call on the UI thread.</summary>
    public void Apply(AppSettings settings)
    {
        _island.SetModuleOrder(settings.Order);
        if (_demo)
        {
            var now = DateTimeOffset.UtcNow;
            _vms.Git.Update(settings.GitEnabled ? ModuleStatus.Ready : ModuleStatus.Disabled, settings.GitEnabled ? DemoModules.Repositories(now) : [], now);
            _vms.Git.SetContributions(settings.GitEnabled ? DemoModules.Contributions(now) : null, null);
            _island.EnsureValidTab();
            return;
        }

        _git.Configure(settings.GitEnabled, settings.GitRepositories, settings.GitRecentRepositories);
        UpdateGit();
        if (settings.GitEnabled)
        {
            _claudeWindow ??= new ClaudeWindowWatcher(OnClaudeWindow);
        }
        else
        {
            _claudeWindow?.Dispose();
            _claudeWindow = null;
        }

        if (settings.GitEnabled)
        {
            _ = RefreshContributionsAsync();
        }
    }

    /// <summary>An AI session reported activity: its folder may be a repository to follow.</summary>
    public void OnAiSnapshot(AiUsageSnapshot snapshot)
    {
        if (!_demo && snapshot.CurrentProjectPath is { } path && snapshot.IsActive)
        {
            _git.NoteProjectPath(path, snapshot.Provider.ToString());
        }
    }

    /// <summary>A session was opened in the Claude app (or Claude came to or left the front): show its project.</summary>
    private void OnClaudeWindow(string? session)
    {
        _git.SetClaudeInFront(session is not null);
        var turn = ++_openSession;
        if (session is not null)
        {
            _ = Task.Run(async () =>
            {
                // A session named a moment ago reaches Claude's files a little later: look again before giving up.
                foreach (var wait in new[] { 0, 1000, 3000, 10_000, 30_000 })
                {
                    await Task.Delay(wait);
                    if (turn != Volatile.Read(ref _openSession))
                    {
                        return;
                    }

                    if (_claudeSessions.FindFolder(session) is { } folder)
                    {
                        if (turn == Volatile.Read(ref _openSession))
                        {
                            _git.NoteOpenProject(folder, session);
                        }

                        return;
                    }
                }
            });
        }
    }

    /// <summary>The expanded island shows <paramref name="tabs"/> (none: collapsed; two in the split view).</summary>
    public void OnPanelsVisible(IReadOnlyList<IslandTab> tabs)
    {
        var visible = tabs.Contains(IslandTab.Git);
        _git.SetVisible(visible);
        if (!_demo && visible)
        {
            _ = _git.RefreshAsync();
            _ = RefreshContributionsAsync();
            _ = RefreshVisibilityAsync(opened: true);
        }
    }

    public void Dispose()
    {
        _claudeWindow?.Dispose();
        _git.Dispose();
    }

    private void Post(Action action) => _dispatcher.TryEnqueue(() =>
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Log.Error("modules", "Module update failed", ex);
        }
    });

    /// <summary>soybean-alien's GitHub calendar, read through the signed-in GitHub CLI at most every 15 minutes.</summary>
    private async Task RefreshContributionsAsync()
    {
        var now = DateTimeOffset.UtcNow;
        if (_contributionsBusy || now - _contributionsReadAt < GitHubContributions.RefreshEvery)
        {
            return;
        }

        _contributionsBusy = true;
        try
        {
            var (status, calendar) = await GitHubContributions.ReadAsync(now);
            if (status == GitHubContributions.ReadStatus.Ok)
            {
                _contributionsReadAt = now;
            }

            var note = status switch
            {
                GitHubContributions.ReadStatus.NoCli => "Install the GitHub CLI and sign in to see your GitHub contributions.",
                GitHubContributions.ReadStatus.NotSignedIn => "Sign in to the GitHub CLI (gh auth login) to see your GitHub contributions.",
                GitHubContributions.ReadStatus.OtherAccount => $"The GitHub CLI is signed in to another account; contributions show for {GitHubContributions.Login} only.",
                GitHubContributions.ReadStatus.Failed => "GitHub contributions could not be read. Quotalis tries again when you open Git.",
                _ => null,
            };
            Log.Info("git", "GitHub contributions", new { status = status.ToString(), days = calendar?.Days.Count ?? 0 });
            Post(() => _vms.Git.SetContributions(calendar, note));
        }
        finally
        {
            _contributionsBusy = false;
        }
    }

    /// <summary>
    /// Which followed repositories are public, for the colour of their names: asked when a new one appears, and at most
    /// every 15 minutes when the panel opens. Call on the UI thread.
    /// </summary>
    private async Task RefreshVisibilityAsync(bool opened)
    {
        List<string> Names() => _git.Repositories.Select(r => r.GitHubRepository).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var due = opened && DateTimeOffset.UtcNow - _visibilityReadAt >= GitHubVisibilityReader.RefreshEvery;
        if (_visibilityBusy || Names() is not { Count: > 0 } known || (!due && known.All(_visibilityAsked.Contains)))
        {
            return;
        }

        _visibilityBusy = true;
        try
        {
            // Repositories are read one by one at startup: wait a moment, then ask about all of them at once.
            await Task.Delay(TimeSpan.FromSeconds(1.5));
            var names = Names();
            _visibilityAsked.UnionWith(names);
            var visibility = await GitHubVisibilityReader.ReadAsync(names);
            Log.Info("git", "GitHub visibility", new { asked = names.Count, known = visibility?.Count ?? 0 });
            if (visibility is not null)
            {
                _visibilityReadAt = DateTimeOffset.UtcNow;
                _git.SetVisibility(visibility);
            }
        }
        catch (Exception ex)
        {
            Log.Warn("git", "GitHub visibility could not be read", new { error = ex.GetType().Name });
        }
        finally
        {
            _visibilityBusy = false;
        }
    }

    private void UpdateGit()
    {
        _vms.Git.Update(_git.Status, _git.Repositories, DateTimeOffset.UtcNow);
        _ = RefreshVisibilityAsync(opened: false);
        _island.EnsureValidTab();
    }

    private void OnAction(ModuleViewModel vm)
    {
        switch (vm.Status.State)
        {
            case ModuleState.Empty:
            case ModuleState.Disabled:
                OpenSettings?.Invoke("Modules");
                break;
            case ModuleState.Unavailable when vm.Module == ModuleId.Git:
                OpenLink("https://git-scm.com/download/win");
                break;
            case ModuleState.Error when vm.Module == ModuleId.Git:
                _ = _git.RefreshAsync();
                break;
        }
    }

    private static void OpenLink(string url)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Log.Warn("modules", "Link could not be opened", new { error = ex.GetType().Name });
        }
    }
}
