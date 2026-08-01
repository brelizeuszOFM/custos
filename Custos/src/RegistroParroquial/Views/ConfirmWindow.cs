using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace RegistroParroquial.Views;

public sealed class ConfirmWindow : LocalizedWindow
{
    public ConfirmWindow(string title, string message, string acceptText = "Continuar")
    {
        Title = title; Width = 520; Height = 300; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        var cancel = new Button { Content = "Cancelar" };
        cancel.Click += (_, _) => Close(false);
        var accept = Ui.PrimaryButton(acceptText);
        accept.Click += (_, _) => Close(true);
        Content = new StackPanel
        {
            Margin = new Thickness(30),
            Children =
            {
                Ui.Heading(title, 23),
                new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                    FontSize = 15 },
                new StackPanel { Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 24, 0, 0), Children = { cancel, accept } }
            }
        };
    }
}
