using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Path = Microsoft.UI.Xaml.Shapes.Path;
using Color = Windows.UI.Color;

namespace Quotalis.UI.Components;

/// <summary>
/// The mark of an AI tool: the Claude mark for Claude Code, the OpenAI mark for Codex and the Gemini
/// sparkle for Antigravity (see <see cref="BrandMarks"/>), on a 24-unit grid scaled to the control's size.
/// Claude and Codex are in their provider color (orange, blue); the sparkle keeps Google's four colors.
/// </summary>
public sealed class ProviderMark : UserControl
{
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind), typeof(string), typeof(ProviderMark), new PropertyMetadata("Claude", (d, _) => ((ProviderMark)d).Render()));

    public ProviderMark()
    {
        IsTabStop = false;
        RegisterPropertyChangedCallback(ForegroundProperty, (_, _) => Render());
        Render();
    }

    /// <summary>"Claude", "Codex" or "Gemini".</summary>
    public string Kind
    {
        get => (string)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    private void Render()
    {
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAccessibilityView(this, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
        if (string.Equals(Kind, "Gemini", StringComparison.OrdinalIgnoreCase))
        {
            Content = new Viewbox { Child = GeminiSparkle() };
            return;
        }

        var isCodex = string.Equals(Kind, "Codex", StringComparison.OrdinalIgnoreCase);
        var brush = (Brush)Application.Current.Resources[isCodex ? "CodexBrush" : "ClaudeBrush"];
        var path = new Path
        {
            Data = (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), isCodex ? BrandMarks.OpenAI : BrandMarks.Claude),
            Fill = brush,
            Stretch = Stretch.None,
        };

        Content = new Viewbox { Child = new Grid { Width = 24, Height = 24, Children = { path } } };
    }

    /// <summary>
    /// The sparkle in Google's colors, straight on the island's black: yellow left to blue right underneath, with red
    /// fading in from the top and green from the bottom over it, close to the gradient of Google's own Gemini icon.
    /// </summary>
    private static Grid GeminiSparkle()
    {
        static Color C(uint argb) => Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
        Path Layer(Brush fill) => new()
        {
            Data = (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), BrandMarks.Gemini),
            Fill = fill,
            Stretch = Stretch.None,
        };

        var across = new LinearGradientBrush { StartPoint = new(0, 0.5), EndPoint = new(1, 0.5) };
        across.GradientStops.Add(new GradientStop { Color = C(0xFFFBBC04), Offset = 0.1 });
        across.GradientStops.Add(new GradientStop { Color = C(0xFF4285F4), Offset = 0.7 });

        var down = new LinearGradientBrush { StartPoint = new(0.5, 0), EndPoint = new(0.5, 1) };
        down.GradientStops.Add(new GradientStop { Color = C(0xFFEA4335), Offset = 0.08 });
        down.GradientStops.Add(new GradientStop { Color = C(0x00EA4335), Offset = 0.42 });
        down.GradientStops.Add(new GradientStop { Color = C(0x0034A853), Offset = 0.58 });
        down.GradientStops.Add(new GradientStop { Color = C(0xFF34A853), Offset = 0.92 });

        return new Grid { Width = 24, Height = 24, Children = { Layer(across), Layer(down) } };
    }
}
