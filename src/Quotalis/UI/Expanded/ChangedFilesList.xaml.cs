using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Quotalis.ViewModels;

namespace Quotalis.UI.Expanded;

/// <summary>The fold-down list of a project's uncommitted files (see <see cref="GitRepoRow"/>).</summary>
public sealed partial class ChangedFilesList : UserControl
{
    public static readonly DependencyProperty RowProperty = DependencyProperty.Register(
        nameof(Row), typeof(GitRepoRow), typeof(ChangedFilesList), new PropertyMetadata(null, OnRowChanged));

    public ChangedFilesList()
    {
        InitializeComponent();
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

    private void OnToggle(object sender, RoutedEventArgs e) => Row?.Toggle();

    private void Apply()
    {
        var row = Row;
        Root.Visibility = row is { HasFiles: true } ? Visibility.Visible : Visibility.Collapsed;
        if (row is null) return;
        Title.Text = row.FilesTitle;
        Arrow.Glyph = row.ArrowGlyph;
        if (FileList.ItemsSource != row.Files) FileList.ItemsSource = row.Files;
        FileList.Visibility = row.IsExpanded ? Visibility.Visible : Visibility.Collapsed;
        AutomationProperties.SetName(Header, $"{row.FilesTitle}, {(row.IsExpanded ? "expanded" : "collapsed")}");
    }
}
