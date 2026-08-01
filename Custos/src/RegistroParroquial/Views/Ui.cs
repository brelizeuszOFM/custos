using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using RegistroParroquial.Services;

namespace RegistroParroquial.Views;

internal static class Ui
{
    public static readonly Color Wine = Color.Parse("#6D2638");
    public static readonly IBrush WineBrush = new SolidColorBrush(Wine);
    public static readonly IBrush DeepWineBrush = new SolidColorBrush(Color.Parse("#4B1D2A"));
    public static readonly IBrush GoldBrush = new SolidColorBrush(Color.Parse("#C69A4A"));
    public static readonly IBrush PaperBrush = new SolidColorBrush(Color.Parse("#F8F4EC"));
    public static readonly IBrush SurfaceBrush = new SolidColorBrush(Color.Parse("#EFE7DB"));
    public static readonly IBrush InkBrush = new SolidColorBrush(Color.Parse("#302A2C"));
    public static readonly IBrush MutedBrush = new SolidColorBrush(Color.Parse("#716A6C"));
    public static readonly IBrush SageBrush = new SolidColorBrush(Color.Parse("#718476"));
    public static readonly IBrush RoseBrush = new SolidColorBrush(Color.Parse("#A85C70"));
    public static readonly IBrush BlueBrush = new SolidColorBrush(Color.Parse("#617C91"));
    private static readonly IBrush WineHoverBrush =
        new SolidColorBrush(Color.Parse("#843D52"));
    private static readonly IBrush GoldHoverBrush =
        new SolidColorBrush(Color.Parse("#DCB568"));
    private static readonly IBrush HeaderButtonBrush =
        new SolidColorBrush(Color.Parse("#713549"));
    private static readonly IBrush HeaderButtonHoverBrush =
        new SolidColorBrush(Color.Parse("#8A465D"));
    private static Bitmap? _brandBitmap;

    private static Bitmap BrandBitmap =>
        _brandBitmap ??= new Bitmap(AssetLoader.Open(
            new Uri("avares://Custos/Assets/custos-icon-1024.png")));

    public static Image BrandIcon(double size) =>
        new()
        {
            Source = BrandBitmap,
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform
        };

    public static WindowIcon WindowIcon()
    {
        using var stream = AssetLoader.Open(
            new Uri("avares://Custos/Assets/custos-icon-1024.png"));
        return new WindowIcon(stream);
    }

    public static TextBlock Heading(string text, double size = 26) =>
        new()
        {
            Text = Localization.T(text),
            FontSize = size,
            FontWeight = FontWeight.SemiBold,
            Foreground = WineBrush,
            Margin = new Thickness(0, 0, 0, 16)
        };

    public static TextBlock Label(string text) =>
        new()
        {
            Text = Localization.T(text),
            Foreground = InkBrush,
            FontWeight = FontWeight.Medium,
            Margin = new Thickness(0, 7, 0, 4)
        };

    public static TextBox TextBox(string? watermark = null) =>
        new() { PlaceholderText = Localization.T(watermark), MinHeight = 36 };

    public static Button PrimaryButton(string text)
    {
        var label = ButtonLabel(text, Brushes.White);
        var button = new Button
        {
            Content = label,
            Background = WineBrush,
            Foreground = Brushes.White,
            Padding = new Thickness(18, 9),
            MinHeight = 40
        };
        button.PointerEntered += (_, _) =>
        {
            button.Background = WineHoverBrush;
            button.Foreground = Brushes.White;
            label.Foreground = Brushes.White;
        };
        button.PointerExited += (_, _) =>
        {
            button.Background = WineBrush;
            button.Foreground = Brushes.White;
            label.Foreground = Brushes.White;
        };
        return button;
    }

    public static Button HeaderButton(string text, bool accent)
    {
        var foreground = accent ? DeepWineBrush : Brushes.White;
        var background = accent ? GoldBrush : HeaderButtonBrush;
        var hover = accent ? GoldHoverBrush : HeaderButtonHoverBrush;
        var label = ButtonLabel(text, foreground);
        var button = new Button
        {
            Content = label,
            Background = background,
            Foreground = foreground,
            BorderBrush = accent
                ? GoldHoverBrush
                : new SolidColorBrush(Color.Parse("#B97A8D")),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(14, 8),
            MinHeight = 40
        };
        button.PointerEntered += (_, _) =>
        {
            button.Background = hover;
            button.Foreground = foreground;
            label.Foreground = foreground;
        };
        button.PointerExited += (_, _) =>
        {
            button.Background = background;
            button.Foreground = foreground;
            label.Foreground = foreground;
        };
        return button;
    }

    public static TextBlock ButtonLabel(string text, IBrush foreground) =>
        new()
        {
            Text = Localization.T(text),
            Foreground = foreground,
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        };

    public static Border Card(Control child) =>
        new()
        {
            Child = child,
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.Parse("#E5D9C7")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(20),
            Margin = new Thickness(0, 0, 12, 12)
        };

    public static StackPanel Field(string label, Control control) =>
        new()
        {
            Children = { Label(label), control }
        };

    public static Grid TwoColumns(Control left, Control right)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,20,*") };
        grid.Children.Add(left);
        Grid.SetColumn(right, 2);
        grid.Children.Add(right);
        return grid;
    }
}
