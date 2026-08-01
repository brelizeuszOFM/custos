using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace RegistroParroquial.Views;

public sealed class ReasonDialog : LocalizedWindow
{
    private readonly TextBox _reason = Ui.TextBox();

    public ReasonDialog(string title)
    {
        Title = title; Width = 480; Height = 270; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        var cancel = new Button { Content = "Cancelar" };
        cancel.Click += (_, _) => Close(null);
        var accept = Ui.PrimaryButton("Aceptar");
        accept.Click += (_, _) => Close(_reason.Text);
        Content = new StackPanel
        {
            Margin = new Thickness(30),
            Children =
            {
                Ui.Heading(title, 22),
                Ui.Field("Motivo obligatorio", _reason),
                new StackPanel { Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 18, 0, 0), Children = { cancel, accept } }
            }
        };
    }
}
