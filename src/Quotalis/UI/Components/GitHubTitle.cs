using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Quotalis.UI.Components;

/// <summary>The Git page's heading: GitHub's mark and name in bold Inter, as tall as the header's 32 DIP buttons.</summary>
public sealed class GitHubTitle : UserControl
{
    public GitHubTitle()
    {
        IsTabStop = false;
        var white = (Brush)Application.Current.Resources["TextPrimaryBrush"];
        var mark = new Path
        {
            Data = (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), BrandMarks.GitHub),
            Fill = white,
            Stretch = Stretch.None,
        };
        Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 9,
            Height = 32,
            Children =
            {
                new Viewbox { Width = 28, Height = 28, VerticalAlignment = VerticalAlignment.Center, Child = new Grid { Width = 24, Height = 24, Children = { mark } } },
                new TextBlock
                {
                    Text = "GitHub",
                    FontFamily = (FontFamily)Application.Current.Resources["InterFont"],
                    FontWeight = FontWeights.Bold,
                    FontSize = 26,
                    Foreground = white,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            },
        };
    }
}
