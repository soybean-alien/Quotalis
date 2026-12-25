using Quotalis.Core.Git;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Quotalis.UI.Expanded;

/// <summary>The colour of a project's name: where its latest version lives (see <see cref="GitProjectState"/>).</summary>
public static class ProjectColors
{
    public static Brush For(GitProjectState state) => (Brush)Application.Current.Resources[state switch
    {
        GitProjectState.Public => "ProjectPublicBrush",
        GitProjectState.Private => "ProjectPrivateBrush",
        GitProjectState.Uncommitted => "ProjectUncommittedBrush",
        GitProjectState.NotPushed => "ProjectNotPushedBrush",
        GitProjectState.LocalOnly => "ProjectLocalOnlyBrush",
        _ => "TextPrimaryBrush",
    }];
}
