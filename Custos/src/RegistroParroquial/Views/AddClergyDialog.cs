using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RegistroParroquial.Data;

namespace RegistroParroquial.Views;

public sealed class AddClergyDialog : LocalizedWindow
{
    private readonly TextBox _name = Ui.TextBox();
    private readonly TextBox _function = Ui.TextBox("Párroco, vicario…");
    private readonly TextBox _order = Ui.TextBox("Opcional");
    private readonly TextBlock _error = new() { Foreground = Brushes.Firebrick };

    public AddClergyDialog()
    {
        Title = "Nuevo sacerdote"; Width = 500; Height = 430; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        var cancel = new Button { Content = "Cancelar" };
        cancel.Click += (_, _) => Close(false);
        var save = Ui.PrimaryButton("Guardar");
        save.Click += (_, _) =>
        {
            try
            {
                Database.AddClergy(_name.Text ?? "", _function.Text ?? "", _order.Text ?? "");
                Close(true);
            }
            catch (Exception ex) { _error.Text = ex.Message; }
        };
        Content = new StackPanel
        {
            Margin = new Thickness(30),
            Children =
            {
                Ui.Heading("Nuevo sacerdote"),
                Ui.Field("Nombre completo *", _name),
                Ui.Field("Función", _function),
                Ui.Field("Orden o congregación", _order),
                _error,
                new StackPanel { Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 18, 0, 0), Children = { cancel, save } }
            }
        };
    }
}
