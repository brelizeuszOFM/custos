using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RegistroParroquial.Data;
using RegistroParroquial.Services;

namespace RegistroParroquial.Views;

public sealed class PersonEditorWindow : LocalizedWindow
{
    private readonly PersonEditorData? _existing;
    private readonly int _userId;
    private readonly TextBox _first = Ui.TextBox();
    private readonly TextBox _middle = Ui.TextBox();
    private readonly TextBox _paternal = Ui.TextBox();
    private readonly TextBox _maternal = Ui.TextBox();
    private readonly ComboBox _sex = new()
    {
        ItemsSource = new[] { "", "Masculino", "Femenino" }, SelectedIndex = 0, MinHeight = 36
    };
    private readonly TextBox _birthDate = Ui.TextBox("AAAA-MM-DD");
    private readonly TextBox _birthPlace = Ui.TextBox();
    private readonly TextBox _father = Ui.TextBox();
    private readonly TextBox _fatherPaternal = Ui.TextBox();
    private readonly TextBox _fatherMaternal = Ui.TextBox();
    private readonly TextBox _mother = Ui.TextBox();
    private readonly TextBox _motherPaternal = Ui.TextBox();
    private readonly TextBox _motherMaternal = Ui.TextBox();
    private readonly TextBox _notes = Ui.TextBox();
    private readonly TextBox _reason = Ui.TextBox();
    private readonly TextBlock _message = new() { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap };

    public int SavedPersonId { get; private set; }

    public PersonEditorWindow(int userId, PersonEditorData? existing = null)
    {
        _userId = userId;
        _existing = existing;
        Title = existing is null ? "Nueva persona" : "Editar persona";
        Width = 800;
        Height = 780;
        MinWidth = 700;
        MinHeight = 620;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        if (existing is not null) Populate(existing);

        var cancel = new Button { Content = "Cancelar", Padding = new Thickness(16, 9) };
        cancel.Click += (_, _) => Close(false);
        var save = Ui.PrimaryButton(existing is null ? "Crear ficha" : "Guardar cambios");
        save.Click += async (_, _) => await Save();

        var content = new StackPanel
        {
            Margin = new Thickness(28),
            Children =
            {
                Ui.Heading(existing is null ? "Nueva ficha de persona" : "Editar ficha de persona"),
                Ui.Card(new StackPanel
                {
                    Children =
                    {
                        Ui.Heading("Identidad", 19),
                        Ui.TwoColumns(Ui.Field("Primer nombre *", _first),
                            Ui.Field("Otros nombres", _middle)),
                        Ui.TwoColumns(Ui.Field("Apellido paterno *", _paternal),
                            Ui.Field("Apellido materno", _maternal)),
                        Ui.TwoColumns(Ui.Field("Sexo", _sex), Ui.Field("Fecha de nacimiento", _birthDate)),
                        Ui.Field("Lugar de nacimiento", _birthPlace)
                    }
                }),
                Ui.Card(new StackPanel
                {
                    Children =
                    {
                        Ui.Heading("Padres", 19),
                        Ui.Field("Nombres del padre", _father),
                        Ui.TwoColumns(Ui.Field("Apellido paterno", _fatherPaternal),
                            Ui.Field("Apellido materno", _fatherMaternal)),
                        Ui.Field("Nombres de la madre", _mother),
                        Ui.TwoColumns(Ui.Field("Apellido paterno", _motherPaternal),
                            Ui.Field("Apellido materno", _motherMaternal))
                    }
                }),
                Ui.Field("Observaciones", _notes),
                existing is null
                    ? new Border()
                    : Ui.Field("Motivo del cambio *", _reason),
                _message,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 16, 0, 20),
                    Children = { cancel, save }
                }
            }
        };
        Content = new ScrollViewer { Content = content };
    }

    private void Populate(PersonEditorData person)
    {
        _first.Text = person.FirstName;
        _middle.Text = person.MiddleNames;
        _paternal.Text = person.PaternalSurname;
        _maternal.Text = person.MaternalSurname;
        _sex.SelectedItem = person.Sex;
        _birthDate.Text = person.BirthDate;
        _birthPlace.Text = person.BirthPlace;
        _father.Text = person.FatherNames;
        _fatherPaternal.Text = person.FatherPaternalSurname;
        _fatherMaternal.Text = person.FatherMaternalSurname;
        _mother.Text = person.MotherNames;
        _motherPaternal.Text = person.MotherPaternalSurname;
        _motherMaternal.Text = person.MotherMaternalSurname;
        _notes.Text = person.Notes;
    }

    private async Task Save()
    {
        var person = new PersonEditorData(_existing?.Id ?? 0, _first.Text ?? "", _middle.Text ?? "",
            _paternal.Text ?? "", _maternal.Text ?? "", _sex.SelectedItem?.ToString() ?? "",
            _birthDate.Text, _birthPlace.Text ?? "", _father.Text ?? "",
            _fatherPaternal.Text ?? "", _fatherMaternal.Text ?? "", _mother.Text ?? "",
            _motherPaternal.Text ?? "", _motherMaternal.Text ?? "", _notes.Text ?? "");
        try
        {
            if (_existing is null)
            {
                var duplicates = Database.FindPossibleDuplicates(person.FirstName,
                    person.PaternalSurname, person.MaternalSurname, person.BirthDate);
                if (duplicates.Count > 0)
                {
                    var names = string.Join("\n", duplicates.Take(5).Select(item => "• " + item));
                    var confirmed = await new ConfirmWindow("Posibles duplicados",
                        Localization.Format(
                            "Ya existen fichas parecidas:\n\n{0}\n\n¿Crear otra ficha de todos modos?",
                            names),
                        "Crear de todos modos").ShowDialog<bool>(this);
                    if (!confirmed) return;
                }
                SavedPersonId = Database.AddPerson(person, _userId);
            }
            else
            {
                Database.UpdatePerson(person, _userId, _reason.Text ?? "");
                SavedPersonId = person.Id;
            }
            Close(true);
        }
        catch (Exception ex)
        {
            _message.Text = ex.Message;
        }
    }
}

public sealed class PersonPickerDialog : LocalizedWindow
{
    private readonly AuthenticatedUser _user;
    private readonly TextBox _query = Ui.TextBox("Nombre, apellido o padres");
    private readonly ListBox _results = new() { MinHeight = 330 };

    public PersonPickerDialog(AuthenticatedUser user)
    {
        _user = user;
        Title = "Seleccionar persona";
        Width = 760;
        Height = 610;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        var search = Ui.PrimaryButton("Buscar");
        search.Click += (_, _) => Search();
        _query.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter) Search();
        };
        var add = new Button { Content = "Nueva persona", Padding = new Thickness(14, 9) };
        add.IsEnabled = user.Role != "Consulta";
        add.Click += async (_, _) =>
        {
            var editor = new PersonEditorWindow(user.Id);
            if (await editor.ShowDialog<bool>(this))
            {
                Close(Database.GetPerson(editor.SavedPersonId));
            }
        };
        var select = Ui.PrimaryButton("Seleccionar");
        select.Click += (_, _) => Select();
        _results.DoubleTapped += (_, _) => Select();
        var cancel = new Button { Content = "Cancelar", Padding = new Thickness(14, 9) };
        cancel.Click += (_, _) => Close(null);

        var bar = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        bar.Children.Add(_query);
        Grid.SetColumn(search, 1); bar.Children.Add(search);
        Grid.SetColumn(add, 2); bar.Children.Add(add);
        Content = new StackPanel
        {
            Margin = new Thickness(26),
            Children =
            {
                Ui.Heading("Seleccionar persona"),
                new TextBlock
                {
                    Text = "Busque antes de crear una ficha nueva para evitar duplicados.",
                    Margin = new Thickness(0, -8, 0, 14)
                },
                bar, _results,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 14, 0, 0),
                    Children = { cancel, select }
                }
            }
        };
        Search();
    }

    private void Search() => _results.ItemsSource = Database.SearchPersons(_query.Text ?? "");

    private void Select()
    {
        if (_results.SelectedItem is PersonRow row) Close(Database.GetPerson(row.Id));
    }
}

public sealed class PersonDetailWindow : LocalizedWindow
{
    private readonly AuthenticatedUser _user;
    private PersonEditorData _person;
    private readonly StackPanel _root = new();

    public PersonDetailWindow(PersonEditorData person, AuthenticatedUser user)
    {
        _person = person;
        _user = user;
        Title = person.FullName;
        Width = 800;
        Height = 700;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        Content = new ScrollViewer { Content = _root, Margin = new Thickness(28) };
        Render();
    }

    private void Render()
    {
        _root.Children.Clear();
        _root.Children.Add(Ui.Heading("Ficha de persona"));
        _root.Children.Add(new TextBlock
        {
            Text = _person.FullName, FontSize = 23, FontWeight = FontWeight.SemiBold,
            Margin = new Thickness(0, -8, 0, 16)
        });
        _root.Children.Add(Section("Datos personales",
        [
            ("Nacimiento", Join(_person.BirthDate ?? "", _person.BirthPlace)),
            ("Sexo", _person.Sex),
            ("Padre", JoinName(_person.FatherNames, _person.FatherPaternalSurname,
                _person.FatherMaternalSurname)),
            ("Madre", JoinName(_person.MotherNames, _person.MotherPaternalSurname,
                _person.MotherMaternalSurname)),
            ("Observaciones", _person.Notes)
        ]));
        var personSacraments = Database.GetPersonSacraments(_person.Id);
        var sacraments = new ListBox
        {
            ItemsSource = personSacraments,
            MinHeight = 180,
            SelectedIndex = personSacraments.Count > 0 ? 0 : -1
        };
        var selectionMessage = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Firebrick,
            IsVisible = false,
            Margin = new Thickness(0, 8, 0, 0)
        };
        var open = Ui.PrimaryButton("Abrir partida seleccionada");
        open.IsEnabled = personSacraments.Count > 0;
        open.Click += async (_, _) =>
        {
            if (sacraments.SelectedItem is PersonSacramentRow row)
            {
                selectionMessage.IsVisible = false;
                await OpenSacrament(row);
            }
            else
            {
                selectionMessage.Text = "Seleccione primero una partida de la lista.";
                selectionMessage.IsVisible = true;
            }
        };
        sacraments.SelectionChanged += (_, _) =>
        {
            open.IsEnabled = sacraments.SelectedItem is PersonSacramentRow;
            selectionMessage.IsVisible = false;
        };
        sacraments.DoubleTapped += async (_, _) =>
        {
            if (sacraments.SelectedItem is PersonSacramentRow row)
                await OpenSacrament(row);
        };
        _root.Children.Add(Ui.Card(new StackPanel
        {
            Children =
            {
                Ui.Heading("Sacramentos relacionados", 19),
                sacraments,
                open,
                selectionMessage
            }
        }));
        var edit = new Button { Content = "Editar persona", Padding = new Thickness(14, 9) };
        edit.IsEnabled = _user.Role != "Consulta";
        edit.Click += async (_, _) =>
        {
            if (await new PersonEditorWindow(_user.Id, _person).ShowDialog<bool>(this))
            {
                _person = Database.GetPerson(_person.Id);
                Render();
            }
        };
        var close = new Button { Content = "Cerrar", Padding = new Thickness(14, 9) };
        close.Click += (_, _) => Close();
        _root.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Children = { close, edit }
        });
    }

    private async Task OpenSacrament(PersonSacramentRow row)
    {
        if (row.SacramentType == "Bautismo")
            await new RecordDetailWindow(Database.GetBaptismRecord(row.RecordId), _user)
                .ShowDialog<bool>(this);
        else
            await new SacramentDetailWindow(row.SacramentType, row.RecordId, _user)
                .ShowDialog<bool>(this);
        Render();
    }

    private static Border Section(string title, IEnumerable<(string Label, string Value)> fields)
    {
        var panel = new StackPanel { Children = { Ui.Heading(title, 19) } };
        foreach (var field in fields)
            panel.Children.Add(new TextBlock
            {
                Text = $"{Localization.T(field.Label)}: " +
                       Localization.T(Value(field.Value)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3)
            });
        return Ui.Card(panel);
    }

    private static string Join(string date, string place) =>
        string.Join(", ", new[] { date, place }.Where(value => !string.IsNullOrWhiteSpace(value)));

    private static string JoinName(params string[] values) =>
        string.Join(' ', values.Where(value => !string.IsNullOrWhiteSpace(value)));

    private static string Value(string value) =>
        string.IsNullOrWhiteSpace(value) ? "No consta" : value;
}
