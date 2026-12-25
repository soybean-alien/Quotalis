using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Quotalis.UI.Components;

/// <summary>A clean project's status: neon green text on a black shadow.</summary>
public sealed class ShadowText : UserControl
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(ShadowText), new PropertyMetadata(string.Empty, (d, _) => ((ShadowText)d).Apply()));

    public static readonly DependencyProperty TextStyleProperty = DependencyProperty.Register(
        nameof(TextStyle), typeof(Style), typeof(ShadowText), new PropertyMetadata(null, (d, _) => ((ShadowText)d).Apply()));

    private readonly TextBlock _shadow = new() { RenderTransform = new TranslateTransform { X = 1, Y = 1.5 } };
    private readonly TextBlock _text = new();

    public ShadowText()
    {
        IsTabStop = false;
        AutomationProperties.SetAccessibilityView(_shadow, AccessibilityView.Raw);
        Content = new Grid { Children = { _shadow, _text } };
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public Style? TextStyle
    {
        get => (Style?)GetValue(TextStyleProperty);
        set => SetValue(TextStyleProperty, value);
    }

    private void Apply()
    {
        _shadow.Text = _text.Text = Text;
        _shadow.Style = _text.Style = TextStyle;

        // After the style, which sets its own colour.
        _shadow.Foreground = (Brush)Application.Current.Resources["StatusShadowBrush"];
        _text.Foreground = (Brush)Application.Current.Resources["CleanStatusBrush"];
    }
}
