using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RegistroParroquial.Data;

namespace RegistroParroquial.Views;

public sealed class AnnotationDialog : LocalizedWindow
{
    private readonly int _recordId;
    private readonly int _userId;
    private readonly ComboBox _type = new()
    {
        ItemsSource = new[] { "Matrimonio", "Profesión religiosa", "Ordenación" },
        SelectedIndex = 0,
        MinHeight = 36
    };
    private readonly TextBox _date = Ui.TextBox("AAAA-MM-DD");
    private readonly TextBox _institution = Ui.TextBox();
    private readonly TextBox _spouse = Ui.TextBox();
    private readonly TextBox _reference = Ui.TextBox();
    private readonly TextBox _text = Ui.TextBox();
    private readonly TextBlock _error = new() { Foreground = Brushes.Firebrick };

    public AnnotationDialog(int recordId, int userId)
    {
        _recordId = recordId;
        _userId = userId;
        Title = "Nueva anotación marginal";
        Width = 620;
        Height = 650;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        _text.AcceptsReturn = true;
        _text.MinHeight = 110;
        var cancel = new Button { Content = "Cancelar" };
        cancel.Click += (_, _) => Close(false);
        var save = Ui.PrimaryButton("Guardar anotación");
        save.Click += (_, _) => Save();
        Content = new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(32),
                Children =
                {
                    Ui.Heading("Nueva anotación marginal"),
                    Ui.Field("Tipo *", _type),
                    Ui.Field("Fecha del evento", _date),
                    Ui.Field("Parroquia o institución", _institution),
                    Ui.Field("Cónyuge (solo Matrimonio)", _spouse),
                    Ui.Field("Referencia del documento", _reference),
                    Ui.Field("Texto oficial *", _text),
                    _error,
                    new StackPanel { Orientation = Orientation.Horizontal,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Margin = new Thickness(0, 18, 0, 0), Children = { cancel, save } }
                }
            }
        };
    }

    private void Save()
    {
        try
        {
            Database.AddAnnotation(_recordId, _type.SelectedItem?.ToString() ?? "",
                _date.Text, _institution.Text ?? "", _spouse.Text ?? "",
                _reference.Text ?? "", _text.Text ?? "", _userId);
            Close(true);
        }
        catch (Exception ex)
        {
            _error.Text = ex.Message;
        }
    }
}
