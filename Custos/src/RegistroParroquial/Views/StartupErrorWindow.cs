using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RegistroParroquial.Services;

namespace RegistroParroquial.Views;

public sealed class StartupErrorWindow : LocalizedWindow
{
    public StartupErrorWindow(string message, string logPath)
    {
        Title = $"{AppInfo.Name} — error";
        Width = 650;
        Height = 390;
        MinWidth = 560;
        MinHeight = 320;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Ui.PaperBrush;
        var close = Ui.PrimaryButton("Cerrar");
        close.Click += (_, _) => Close();
        Content = new StackPanel
        {
            Margin = new Thickness(34),
            Children =
            {
                Ui.Heading("No se pudo abrir esta pantalla"),
                new TextBlock
                {
                    Text = "Sus datos no se han eliminado. El detalle técnico se guardó localmente para poder corregir el problema.",
                    TextWrapping = TextWrapping.Wrap, FontSize = 16,
                    Margin = new Thickness(0, -6, 0, 18)
                },
                new Border
                {
                    Background = Brushes.White, CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(14),
                    Child = new TextBlock
                    {
                        Text = message, Foreground = Brushes.Firebrick,
                        TextWrapping = TextWrapping.Wrap
                    }
                },
                new TextBlock
                {
                    Text = Localization.Format("Registro del error:\n{0}", logPath),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 16, 0, 0), FontSize = 12
                },
                new StackPanel
                {
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 22, 0, 0),
                    Children = { close }
                }
            }
        };
    }
}
