using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Quotalis.ViewModels;

namespace Quotalis.UI.Expanded;

/// <summary>The fold-down list of a project's uncommitted files (see <see cref="GitRepoRow"/>).</summary>
public sealed partial class ChangedFilesList : UserControl
{
    public static readonly DependencyProperty RowProperty = DependencyProperty.Register(
        nameof(Row), typeof(GitRepoRow), typeof(ChangedFilesList), new PropertyMetadata(null, OnRowChanged));

    public static readonly DependencyProperty RoutineProperty = DependencyProperty.Register(
        nameof(Routine), typeof(bool), typeof(ChangedFilesList), new PropertyMetadata(false, (d, _) => ((ChangedFilesList)d).Apply()));

    private DataTemplate? _realTemplate;

    public ChangedFilesList()
    {
        InitializeComponent();
        _realTemplate = FileList.ItemTemplate;
    }

    /// <summary>List the routine changes (grey, folded by default) instead of the real ones.</summary>
    public bool Routine
    {
        get => (bool)GetValue(RoutineProperty);
        set => SetValue(RoutineProperty, value);
    }

    public GitRepoRow? Row
    {
        get => (GitRepoRow?)GetValue(RowProperty);
        set => SetValue(RowProperty, value);
    }

    private static void OnRowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var view = (ChangedFilesList)d;
        if (e.OldValue is GitRepoRow old) old.PropertyChanged -= view.OnRowPropertyChanged;
        if (e.NewValue is GitRepoRow row) row.PropertyChanged += view.OnRowPropertyChanged;
        view.Apply();
    }

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs e) => Apply();

    private void OnToggle(object sender, RoutedEventArgs e)
    {
        if (Routine) Row?.ToggleRoutine();
        else Row?.Toggle();
    }

    private void Apply()
    {
        var row = Row;
        var routine = Routine;
        var shown = row is not null && (routine ? row.HasRoutineFiles : row.HasFiles);
        Root.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
        if (row is null) return;
        var title = routine ? row.RoutineTitle : row.FilesTitle;
        var files = routine ? row.RoutineFiles : row.Files;
        var open = routine ? row.IsRoutineExpanded : row.IsExpanded;
        Title.Text = title;
        Title.Foreground = (Brush)Application.Current.Resources[routine ? "TextTertiaryBrush" : "ChangesStatusBrush"];
        Arrow.Glyph = routine ? row.RoutineArrowGlyph : row.ArrowGlyph;
        var template = routine ? (DataTemplate)Resources["RoutineFileTemplate"] : _realTemplate;
        if (FileList.ItemTemplate != template) FileList.ItemTemplate = template;
        if (FileList.ItemsSource != files) FileList.ItemsSource = files;
        FileList.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        AutomationProperties.SetName(Header, $"{title}, {(open ? "expanded" : "collapsed")}");
    }
}
