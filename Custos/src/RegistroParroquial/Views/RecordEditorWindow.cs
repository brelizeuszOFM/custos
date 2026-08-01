using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RegistroParroquial.Data;

namespace RegistroParroquial.Views;

public sealed class RecordEditorWindow : LocalizedWindow
{
    private readonly RecordEditorData _data;
    private readonly int _userId;
    private readonly ComboBox _book = new() { MinHeight = 36 };
    private readonly TextBox _number = Ui.TextBox();
    private readonly TextBox _folio = Ui.TextBox();
    private readonly TextBox _first = Ui.TextBox();
    private readonly TextBox _middle = Ui.TextBox();
    private readonly TextBox _paternal = Ui.TextBox();
    private readonly TextBox _maternal = Ui.TextBox();
    private readonly TextBox _birthDate = Ui.TextBox("AAAA-MM-DD");
    private readonly TextBox _birthPlace = Ui.TextBox();
    private readonly TextBox _baptismDate = Ui.TextBox("AAAA-MM-DD");
    private readonly TextBox _baptismPlace = Ui.TextBox();
    private readonly TextBox _father = Ui.TextBox();
    private readonly TextBox _fatherPaternal = Ui.TextBox();
    private readonly TextBox _fatherMaternal = Ui.TextBox();
    private readonly TextBox _mother = Ui.TextBox();
    private readonly TextBox _motherPaternal = Ui.TextBox();
    private readonly TextBox _motherMaternal = Ui.TextBox();
    private readonly TextBox _godfather = Ui.TextBox();
    private readonly TextBox _godmother = Ui.TextBox();
    private readonly TextBox _minister = Ui.TextBox();
    private readonly TextBox _reason = Ui.TextBox();
    private readonly TextBlock _error = new() { Foreground = Brushes.Firebrick };

    public RecordEditorWindow(RecordEditorData data, int userId)
    {
        _data = data;
        _userId = userId;
        Title = "Editar partida";
        Width = 850;
        Height = 800;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        var books = Database.GetBooks();
        _book.ItemsSource = books;
        _book.SelectedItem = books.FirstOrDefault(item => item.Id == data.BookId);
        Populate();
        var cancel = new Button { Content = "Cancelar" };
        cancel.Click += (_, _) => Close(false);
        var save = Ui.PrimaryButton("Guardar cambios");
        save.Click += (_, _) => Save();
        Content = new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(32),
                Children =
                {
                    Ui.Heading("Editar partida de Bautismo"),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Field("Libro *", _book),
                            Ui.TwoColumns(Ui.Field("Número *", _number), Ui.Field("Folio", _folio)),
                            Ui.TwoColumns(Ui.Field("Primer nombre *", _first), Ui.Field("Otros nombres", _middle)),
                            Ui.TwoColumns(Ui.Field("Apellido paterno *", _paternal), Ui.Field("Apellido materno", _maternal))
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.TwoColumns(Ui.Field("Fecha nacimiento", _birthDate), Ui.Field("Lugar nacimiento", _birthPlace)),
                            Ui.TwoColumns(Ui.Field("Fecha Bautismo", _baptismDate), Ui.Field("Lugar Bautismo", _baptismPlace)),
                            Ui.Field("Ministro", _minister)
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Field("Nombres del padre", _father),
                            Ui.TwoColumns(Ui.Field("Apellido paterno", _fatherPaternal), Ui.Field("Apellido materno", _fatherMaternal)),
                            Ui.Field("Nombres de la madre", _mother),
                            Ui.TwoColumns(Ui.Field("Apellido paterno", _motherPaternal), Ui.Field("Apellido materno", _motherMaternal)),
                            Ui.TwoColumns(Ui.Field("Padrino", _godfather), Ui.Field("Madrina", _godmother))
                        }
                    }),
                    Ui.Field("Motivo de la modificación *", _reason),
                    _error,
                    new StackPanel { Orientation = Orientation.Horizontal,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Margin = new Thickness(0, 16, 0, 20), Children = { cancel, save } }
                }
            }
        };
    }

    private void Populate()
    {
        _number.Text = _data.EntryNumber; _folio.Text = _data.Folio;
        _first.Text = _data.FirstName; _middle.Text = _data.MiddleNames;
        _paternal.Text = _data.PaternalSurname; _maternal.Text = _data.MaternalSurname;
        _birthDate.Text = _data.BirthDate; _birthPlace.Text = _data.BirthPlace;
        _baptismDate.Text = _data.BaptismDate; _baptismPlace.Text = _data.BaptismPlace;
        _father.Text = _data.FatherNames; _fatherPaternal.Text = _data.FatherPaternalSurname;
        _fatherMaternal.Text = _data.FatherMaternalSurname; _mother.Text = _data.MotherNames;
        _motherPaternal.Text = _data.MotherPaternalSurname;
        _motherMaternal.Text = _data.MotherMaternalSurname;
        _godfather.Text = _data.GodfatherName; _godmother.Text = _data.GodmotherName;
        _minister.Text = _data.Minister;
    }

    private void Save()
    {
        if (_book.SelectedItem is not BookRow book)
        {
            _error.Text = "Seleccione un libro.";
            return;
        }
        try
        {
            Database.UpdateBaptismRecord(new RecordEditorData(
                _data.Id, book.Id, _number.Text ?? "", _folio.Text ?? "", _first.Text ?? "",
                _middle.Text ?? "", _paternal.Text ?? "", _maternal.Text ?? "",
                _birthDate.Text, _birthPlace.Text ?? "", _baptismDate.Text,
                _baptismPlace.Text ?? "", _father.Text ?? "", _fatherPaternal.Text ?? "",
                _fatherMaternal.Text ?? "", _mother.Text ?? "", _motherPaternal.Text ?? "",
                _motherMaternal.Text ?? "", _godfather.Text ?? "", _godmother.Text ?? "",
                _minister.Text ?? "", _data.Status), _userId, _reason.Text ?? "");
            Close(true);
        }
        catch (Exception ex)
        {
            _error.Text = ex.Message;
        }
    }
}
