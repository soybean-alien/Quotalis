using System.Numerics;
using Quotalis.UI.Animations;
using Quotalis.UI.Components;
using Quotalis.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;

namespace Quotalis.UI.Expanded;

/// <summary>
/// The expanded island. Tabs are icons (Usage and Git); the selected tab's name sits beside them, and each icon has a tooltip and an
/// accessible name. Panels are separate controls; this view only switches between them.
/// </summary>
/// <summary>
/// When the open island shows only the usage strip (plan usage, cost totals, heatmap): never, at rest (the full island
/// while the pointer is on it), or always (a tab click opens the full island until the pointer leaves).
/// </summary>
public enum UsageStripMode
{
    Off,
    AtRest,
    Always,
}

public sealed partial class ExpandedView : UserControl
{
    /// <summary>The pointer must stay this long before the strip opens up, and be gone this long before it folds back.</summary>
    private static readonly TimeSpan StripOpenDelay = TimeSpan.FromMilliseconds(280);
    private static readonly TimeSpan StripFoldDelay = TimeSpan.FromMilliseconds(450);

    /// <summary>From this many tabs on, the tab buttons are 28 instead of 32 DIP wide.</summary>
    private const int CompactTabCount = 9;

    private readonly Dictionary<IslandTab, Button> _tabButtons = [];
    private readonly Dictionary<IslandTab, FrameworkElement> _panels;
    private IslandViewModel _viewModel = null!;
    private bool _indicatorPlaced;
    private bool _isShown;
    private UsageStripMode _stripMode;
    private bool _pointerInside;
    private bool _temporaryFull;
    private Microsoft.UI.Dispatching.DispatcherQueueTimer? _stripTimer;

    public ExpandedView()
    {
        InitializeComponent();
        _panels = new()
        {
            [IslandTab.Usage] = UsageView,
            [IslandTab.Git] = GitScroll,
        };
        ElementCompositionPreview.SetIsTranslationEnabled(TabIndicator, true);
        Tabs.SizeChanged += (_, _) => MoveIndicator(animate: false);
        PointerEntered += (_, _) => ScheduleStrip(inside: true);
        PointerExited += (_, _) => ScheduleStrip(inside: false);
    }

    /// <summary>Set from Settings ("Always display usage", with or without "Keep the island open").</summary>
    public UsageStripMode StripMode
    {
        get => _stripMode;
        set
        {
            _stripMode = value;
            _temporaryFull = false;
            ApplyStrip();
        }
    }

    /// <summary>Hover in opens the full island (at rest mode) after a short dwell; hover out folds it back.</summary>
    private void ScheduleStrip(bool inside)
    {
        if (_stripMode == UsageStripMode.Off)
        {
            _pointerInside = inside;
            return;
        }

        _stripTimer ??= DispatcherQueue.CreateTimer();
        _stripTimer.Stop();
        _stripTimer.IsRepeating = false;
        _stripTimer.Interval = inside ? StripOpenDelay : StripFoldDelay;
        _stripTimer.Tick -= OnStripTimer;
        _stripTimer.Tick += OnStripTimer;
        _pendingInside = inside;
        _stripTimer.Start();
    }

    private bool _pendingInside;

    private void OnStripTimer(Microsoft.UI.Dispatching.DispatcherQueueTimer sender, object args)
    {
        _pointerInside = _pendingInside;
        if (!_pointerInside)
        {
            _temporaryFull = false;
        }

        ApplyStrip();
    }

    /// <summary>
    /// Folds the usage panel into the strip or opens it in full. Only the content changes; the island follows the new
    /// size with its shape spring, so the change is one smooth growth or shrink.
    /// </summary>
    private void ApplyStrip()
    {
        if (_viewModel is null)
        {
            return;
        }

        var usageAvailable = _viewModel.AvailableTabs.Contains(IslandTab.Usage);
        var condensed = usageAvailable && _stripMode switch
        {
            UsageStripMode.AtRest => !_pointerInside,
            UsageStripMode.Always => !_temporaryFull,
            _ => false,
        };

        if (condensed && _viewModel.SelectedTab != IslandTab.Usage)
        {
            _viewModel.SelectedTab = IslandTab.Usage;
        }

        _viewModel.Usage.IsCondensed = condensed;
        ApplySplit(reveal: false);
    }

    private bool _isSplit;

    /// <summary>The user turned the split view on or off.</summary>
    public event Action<bool>? SplitViewChanged;

    /// <summary>
    /// Usage on the left and GitHub on the right, in an island twice as wide with a seam in the middle. The usage strip
    /// stays one island wide: the split comes back when the strip opens up.
    /// </summary>
    public bool IsSplit
    {
        get => _isSplit;
        set
        {
            if (_isSplit != value)
            {
                _isSplit = value;
                ApplySplit(reveal: value);
            }
        }
    }

    private bool HasBothTabs => _viewModel is not null && _viewModel.AvailableTabs.Contains(IslandTab.Usage) && _viewModel.AvailableTabs.Contains(IslandTab.Git);

    /// <summary>Two panels are really on screen now.</summary>
    private bool ShowsSplit => _isSplit && HasBothTabs && !_viewModel.Usage.IsCondensed;

    private void ApplySplit(bool reveal)
    {
        if (_viewModel is null)
        {
            return;
        }

        ApplyWidth();
        ShowSelectedPanel(reveal);
    }

    private void OnSplit(object sender, RoutedEventArgs e)
    {
        var split = !_isSplit;
        if (split && _stripMode == UsageStripMode.Always && _viewModel.Usage.IsCondensed)
        {
            // Only the strip is on screen: open the full island until the pointer leaves, as a tab click does.
            _temporaryFull = true;
            _viewModel.Usage.IsCondensed = false;
        }

        IsSplit = split;
        SplitViewChanged?.Invoke(split);
    }

    /// <summary>The box with a line through it: bright while the split view is on.</summary>
    private void UpdateSplitButton()
    {
        SplitButton.Visibility = HasBothTabs ? Visibility.Visible : Visibility.Collapsed;
        var brush = (Brush)Application.Current.Resources[_isSplit ? "TextPrimaryBrush" : "TextSecondaryBrush"];
        SplitBox.Stroke = brush;
        SplitLine.Fill = brush;
        var label = _isSplit ? "Show one page" : "Show Usage and GitHub side by side";
        AutomationProperties.SetName(SplitButton, label);
        ToolTipService.SetToolTip(SplitButton, label);
    }

    public event Action? SettingsRequested;

    /// <summary>One width for every tab: Usage spreads Claude and Codex across it, Git lists more projects.</summary>
    public const double NormalWidth = 620;

    /// <summary>The split view: two islands side by side.</summary>
    public const double WideWidth = 2 * NormalWidth;

    private void ApplyWidth()
    {
        // Each half keeps the width it has alone; the seam column holds the two inner paddings.
        var split = ShowsSplit;
        var padding = Root.Padding.Left + Root.Padding.Right;
        Root.Width = split ? WideWidth : NormalWidth;
        SeamColumn.Width = new GridLength(split ? padding : 0);
        RightColumn.Width = new GridLength(split ? NormalWidth - padding : 0);
        Seam.Visibility = split ? Visibility.Visible : Visibility.Collapsed;
        Grid.SetColumn(GitScroll, split ? 2 : 0);
        Grid.SetColumn(HeaderActions, split ? 2 : 0);
        MoveIndicator(animate: false);
    }

    /// <summary>The panels on screen changed (none when the island is not expanded).</summary>
    public event Action<IReadOnlyList<IslandTab>>? VisiblePanelsChanged;

    public IslandViewModel ViewModel
    {
        get => _viewModel;
        set
        {
            _viewModel = value;
            PrivacyMarks.Source = value.Privacy;
            UsageView.ViewModel = value.Usage;
            GitView.ViewModel = value.Git;
            value.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(IslandViewModel.Favorites))
                {
                    UpdateStar();
                }

                if (e.PropertyName == nameof(IslandViewModel.SelectedTab))
                {
                    ApplyWidth();
                    ShowSelectedPanel(reveal: true);
                    MoveIndicator(animate: true);
                }
            };
            value.TabsChanged += () => DispatcherQueue.TryEnqueue(RebuildTabs);
            ApplyWidth();
            RebuildTabs();
        }
    }

    /// <summary>Moves keyboard focus into the island after it expanded.</summary>
    public void FocusFirst(FocusState state)
    {
        if (_tabButtons.TryGetValue(_viewModel.SelectedTab, out var tab))
        {
            tab.Focus(state);
        }
        else
        {
            SettingsButton.Focus(state);
        }
    }

    /// <summary>Called when the island becomes visible so the indicator starts in place.</summary>
    public void PrepareForShow()
    {
        _indicatorPlaced = false;
        _isShown = true;
        ShowSelectedPanel(reveal: false);
        MoveIndicator(animate: false);
    }

    /// <summary>The island collapsed: no panel is on screen.</summary>
    public void OnHidden()
    {
        _isShown = false;
        VisiblePanelsChanged?.Invoke([]);
    }

    private void RebuildTabs()
    {
        if (_viewModel is null)
        {
            return;
        }

        var tabs = _viewModel.AvailableTabs;
        if (tabs.SequenceEqual(_tabButtons.Keys) && Tabs.Children.Count == tabs.Count)
        {
            UpdateSelectedForeground();
            return;
        }

        Tabs.Children.Clear();
        _tabButtons.Clear();

        // Nine tabs at 32 DIP would leave the section name no room; they shrink a little instead.
        var size = tabs.Count >= CompactTabCount ? 28 : 32;
        TabIndicator.Width = size;
        TabIndicator.Height = size;
        TabIndicator.CornerRadius = new CornerRadius(size / 2.0);
        foreach (var tab in tabs)
        {
            var name = IslandViewModel.TabName(tab);
            var button = new Button
            {
                Style = (Style)Application.Current.Resources["IslandIconButtonStyle"],
                Width = size,
                Height = size,
                CornerRadius = new CornerRadius(size / 2.0),
                Tag = tab,
                // Usage shows the mark of the provider it stands for (Claude, or OpenAI when Codex is active).
                Content = new ModuleIcon { Module = tab == IslandTab.Usage ? _viewModel.ModuleForTab(tab) : IslandViewModel.TabModule(tab) },
            };
            AutomationProperties.SetName(button, name);
            ToolTipService.SetToolTip(button, name);
            button.Click += OnTabClick;
            button.KeyDown += OnTabKeyDown;
            Tabs.Children.Add(button);
            _tabButtons[tab] = button;
        }

        NoTabsText.Visibility = tabs.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ApplyWidth();
        ShowSelectedPanel(reveal: false);
        DispatcherQueue.TryEnqueue(() => MoveIndicator(animate: false));
    }

    private void OnTabClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: IslandTab tab })
        {
            // With only the strip on screen, a tab click opens the full island until the pointer leaves.
            if (_stripMode == UsageStripMode.Always && _viewModel.Usage.IsCondensed)
            {
                _temporaryFull = true;
                _viewModel.Usage.IsCondensed = false;
            }

            _viewModel.SelectedTab = tab;
            _viewModel.NoteTabOpened(tab);
        }
    }

    private void OnTabKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key is not (VirtualKey.Left or VirtualKey.Right))
        {
            return;
        }

        var tabs = _viewModel.AvailableTabs;
        var index = tabs.ToList().IndexOf(_viewModel.SelectedTab);
        if (index < 0 || tabs.Count < 2)
        {
            return;
        }

        index = (index + (e.Key == VirtualKey.Right ? 1 : tabs.Count - 1)) % tabs.Count;
        _viewModel.SelectedTab = tabs[index];
        _viewModel.NoteTabOpened(tabs[index]);
        if (_tabButtons.TryGetValue(tabs[index], out var button))
        {
            button.Focus(FocusState.Keyboard);
        }

        e.Handled = true;
    }

    private void OnSettings(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke();

    /// <summary>
    /// The header star features the selected tab in the compact island. Every tab has the same star
    /// in the same place; on Usage it stands for the enabled providers (see <see cref="Core.Modules.TabFavorite"/>).
    /// </summary>
    private void UpdateStar()
    {
        var tab = _viewModel?.SelectedTab;
        if (_viewModel is null || tab is not { } selected || !_viewModel.AvailableTabs.Contains(selected))
        {
            StarButton.Visibility = Visibility.Collapsed;
            return;
        }

        var favorite = _viewModel.IsTabFavorite(selected);
        var name = string.Join(" and ", _viewModel.FavoriteModulesOf(selected).Select(Core.Modules.ModuleCatalog.DisplayName));
        StarButton.Visibility = Visibility.Visible;
        StarButton.Content = favorite ? "\uE735" : "\uE734";
        StarButton.Foreground = (Brush)Application.Current.Resources[favorite ? "TextPrimaryBrush" : "TextTertiaryBrush"];
        var label = favorite ? $"Remove {name} from the compact island" : $"Show {name} in the compact island";
        AutomationProperties.SetName(StarButton, label);
        ToolTipService.SetToolTip(StarButton, label);
    }

    private void OnStar(object sender, RoutedEventArgs e)
    {
        if (_viewModel.AvailableTabs.Contains(_viewModel.SelectedTab))
        {
            _viewModel.ToggleTabFavorite(_viewModel.SelectedTab);
        }
    }

    private void ShowSelectedPanel(bool reveal)
    {
        if (_viewModel is null)
        {
            return;
        }

        var available = _viewModel.AvailableTabs;
        var selected = available.Contains(_viewModel.SelectedTab) ? _viewModel.SelectedTab : (IslandTab?)null;
        var split = ShowsSplit;
        foreach (var (tab, panel) in _panels)
        {
            panel.Visibility = split || tab == selected ? Visibility.Visible : Visibility.Collapsed;
        }

        PanelScroll.Visibility = split || selected != IslandTab.Git ? Visibility.Visible : Visibility.Collapsed;
        var gitAlone = !split && selected == IslandTab.Git;
        GitTitle.Visibility = gitAlone ? Visibility.Visible : Visibility.Collapsed;
        SplitGitTitle.Visibility = split ? Visibility.Visible : Visibility.Collapsed;
        SectionName.Text = split ? IslandViewModel.TabName(IslandTab.Usage) : selected is { } s && !gitAlone ? IslandViewModel.TabName(s) : string.Empty;
        UpdateSplitButton();
        UpdateStar();
        UpdateSelectedForeground();
        if (selected is { } shown)
        {
            if (reveal)
            {
                Motion.FadeIn(_panels[shown], delay: TimeSpan.FromMilliseconds(40), fromY: 4);
            }

            if (_isShown)
            {
                VisiblePanelsChanged?.Invoke(split ? [IslandTab.Usage, IslandTab.Git] : [shown]);
            }
        }
    }

    private void MoveIndicator(bool animate)
    {
        if (_viewModel is null || !_tabButtons.TryGetValue(_viewModel.SelectedTab, out var button) || button.ActualWidth <= 0)
        {
            TabIndicator.Opacity = 0;
            return;
        }

        var x = (float)button.TransformToVisual(TabHost).TransformPoint(default).X;
        TabIndicator.Opacity = 1;

        var visual = ElementCompositionPreview.GetElementVisual(TabIndicator);
        var target = new Vector3(x, 0, 0);
        if (animate && _indicatorPlaced && Motion.IsEnabled)
        {
            Motion.SpringTranslation(visual, target, Motion.SnappySpring);
        }
        else
        {
            visual.StopAnimation("Translation");
            visual.Properties.InsertVector3("Translation", target);
        }

        _indicatorPlaced = true;
    }

    private void UpdateSelectedForeground()
    {
        var primary = (Brush)Application.Current.Resources["TextPrimaryBrush"];
        var secondary = (Brush)Application.Current.Resources["TextSecondaryBrush"];
        foreach (var (tab, button) in _tabButtons)
        {
            var selected = tab == _viewModel.SelectedTab;
            button.Foreground = selected ? primary : secondary;
            if (button.Content is ModuleIcon icon)
            {
                // The Git icon is always GitHub's green; the pill behind it shows the selection.
                icon.Foreground = tab == IslandTab.Git ? (Brush)Application.Current.Resources["GitHubGreenBrush"] : selected ? primary : secondary;
            }

            AutomationProperties.SetItemStatus(button, selected ? "Selected" : string.Empty);
        }
    }
}
