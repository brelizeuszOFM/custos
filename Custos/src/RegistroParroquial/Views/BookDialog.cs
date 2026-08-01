using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Microsoft.Data.Sqlite;
using RegistroParroquial.Data;
using RegistroParroquial.Services;

namespace RegistroParroquial.Views;

public sealed class BookDialog : LocalizedWindow
{
    private readonly string _sacramentType;
    private readonly TextBox _code = Ui.TextBox("Ejemplo: Libro 12");
    private readonly TextBox _title = Ui.TextBox("Ejemplo: Bautismos 1998–2001");
    private readonly TextBox _start = Ui.TextBox();
    private readonly TextBox _end = Ui.TextBox();
    private readonly TextBox _opened = Ui.TextBox("AAAA-MM-DD");
    private readonly TextBox _notes = Ui.TextBox();
    private readonly TextBlock _error = new() { Foreground = Brushes.Firebrick };

    public BookDialog(string sacramentType = "Bautismo")
    {
        _sacramentType = sacramentType;
        Title = Localization.Format("Nuevo libro de {0}", Localization.T(sacramentType));
        Width = 520;
        Height = 620;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        var cancel = new Button { Content = "Cancelar", Padding = new Thickness(16, 9) };
        cancel.Click += (_, _) => Close(false);
        var save = Ui.PrimaryButton("Guardar");
        save.Click += (_, _) => Save();
        Content = new StackPanel
        {
            Margin = new Thickness(34),
            Children =
            {
                Ui.Heading("Nuevo libro", 26),
                Ui.Field("Código o número *", _code),
                Ui.Field("Título", _title),
                Ui.TwoColumns(Ui.Field("Año inicial", _start), Ui.Field("Año final", _end)),
                Ui.Field("Fecha de apertura", _opened),
                Ui.Field("Observaciones", _notes),
                _error,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 24, 0, 0),
                    Children = { cancel, save }
                }
            }
        };
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_code.Text))
        {
            _error.Text = "Indique el código o número del libro.";
            return;
        }
        if (!TryYear(_start.Text, out var start) || !TryYear(_end.Text, out var end))
        {
            _error.Text = "Los años deben ser números válidos.";
            return;
        }
        if (start is not null && end is not null && end < start)
        {
            _error.Text = "El año final no puede ser anterior al inicial.";
            return;
        }
        try
        {
            Database.AddBook(_sacramentType, _code.Text, _title.Text ?? "", start, end,
                _opened.Text, _notes.Text ?? "");
            Close(true);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            _error.Text = "Ya existe un libro con ese código.";
        }
        catch (Exception ex)
        {
            _error.Text = ex.Message;
        }
    }

    private static bool TryYear(string? value, out int? year)
    {
        year = null;
        if (string.IsNullOrWhiteSpace(value)) return true;
        if (!int.TryParse(value, out var parsed) || parsed is < 1 or > 9999) return false;
        year = parsed;
        return true;
    }
}
