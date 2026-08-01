using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace RegistroParroquial.Views;

public sealed class MessageWindow : LocalizedWindow
{
    public MessageWindow(string message)
    {
        Title = RegistroParroquial.Services.AppInfo.Name;
        Width = 430;
        Height = 210;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        var button = Ui.PrimaryButton("Aceptar");
        button.Click += (_, _) => Close();
        Content = new StackPanel
        {
            Margin = new Thickness(30),
            Children =
            {
                new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                    FontSize = 16 },
                new StackPanel { HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 24, 0, 0), Children = { button } }
            }
        };
    }
}
