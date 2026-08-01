using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RegistroParroquial.Data;
using RegistroParroquial.Services;

namespace RegistroParroquial.Views;

public sealed class ConfirmationEditorWindow : LocalizedWindow
{
    private readonly AuthenticatedUser _user;
    private readonly ConfirmationDetails? _existing;
    private readonly ComboBox _book = new() { MinHeight = 36 };
    private PersonEditorData? _person;
    private readonly TextBlock _personLabel = new() { Text = "No se ha seleccionado una persona." };
    private readonly TextBox _number = Ui.TextBox();
    private readonly TextBox _folio = Ui.TextBox();
    private readonly TextBox _date = Ui.TextBox("AAAA-MM-DD");
    private readonly TextBox _place = Ui.TextBox();
    private readonly TextBox _minister = Ui.TextBox();
    private readonly TextBox _sponsorNames = Ui.TextBox();
    private readonly TextBox _sponsorPaternal = Ui.TextBox();
    private readonly TextBox _sponsorMaternal = Ui.TextBox();
    private readonly TextBox _baptismDate = Ui.TextBox("AAAA-MM-DD");
    private readonly TextBox _baptismParish = Ui.TextBox();
    private readonly TextBox _baptismBook = Ui.TextBox();
    private readonly TextBox _baptismFolio = Ui.TextBox();
    private readonly TextBox _baptismEntry = Ui.TextBox();
    private readonly TextBox _preparation = Ui.TextBox();
    private readonly TextBox _notes = Ui.TextBox();
    private readonly TextBox _reason = Ui.TextBox();
    private readonly TextBlock _message = new() { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap };

    public ConfirmationEditorWindow(AuthenticatedUser user, ConfirmationDetails? existing = null)
    {
        _user = user;
        _existing = existing;
        Title = existing is null ? "Nueva Confirmación" : "Editar Confirmación";
        Width = 850;
        Height = 840;
        MinWidth = 760;
        MinHeight = 650;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        var books = Database.GetBooksByType("Confirmación");
        _book.ItemsSource = books;
        _book.SelectedIndex = books.Count > 0 ? 0 : -1;
        if (existing is not null) Populate(existing, books);

        var pick = new Button { Content = "Buscar / seleccionar persona", Padding = new Thickness(14, 9) };
        pick.Click += async (_, _) =>
        {
            var selected = await new PersonPickerDialog(user).ShowDialog<PersonEditorData?>(this);
            if (selected is not null) SetPerson(selected);
        };
        var cancel = new Button { Content = "Cancelar", Padding = new Thickness(16, 9) };
        cancel.Click += (_, _) => Close(false);
        var save = Ui.PrimaryButton(existing is null ? "Guardar borrador" : "Guardar cambios");
        save.Click += (_, _) => Save();

        Content = new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(28),
                Children =
                {
                    Ui.Heading(existing is null
                        ? "Nueva partida de Confirmación"
                        : "Editar partida de Confirmación"),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Libro y persona", 19),
                            Ui.Field("Libro *", _book),
                            Ui.TwoColumns(Ui.Field("Número de partida *", _number),
                                Ui.Field("Folio/página", _folio)),
                            pick, _personLabel
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Confirmación", 19),
                            Ui.TwoColumns(Ui.Field("Fecha de Confirmación", _date),
                                Ui.Field("Lugar de Confirmación", _place)),
                            Ui.Field("Obispo o ministro", _minister),
                            Ui.Field("Nombres del padrino o madrina", _sponsorNames),
                            Ui.TwoColumns(Ui.Field("Apellido paterno", _sponsorPaternal),
                                Ui.Field("Apellido materno", _sponsorMaternal)),
                            Ui.Field("Parroquia de preparación", _preparation)
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Referencia del Bautismo", 19),
                            Ui.TwoColumns(Ui.Field("Fecha de Bautismo", _baptismDate),
                                Ui.Field("Parroquia de Bautismo", _baptismParish)),
                            Ui.TwoColumns(Ui.Field("Libro de Bautismo", _baptismBook),
                                Ui.Field("Folio de Bautismo", _baptismFolio)),
                            Ui.Field("Número de partida de Bautismo", _baptismEntry),
                            new TextBlock
                            {
                                Text = "Si el Bautismo está en esta base, la anotación marginal se creará automáticamente. Si pertenece a otra parroquia, se preparará un aviso pendiente.",
                                TextWrapping = TextWrapping.Wrap, FontStyle = FontStyle.Italic
                            }
                        }
                    }),
                    Ui.Field("Observaciones", _notes),
                    existing is null ? new Border() : Ui.Field("Motivo del cambio *", _reason),
                    _message,
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Margin = new Thickness(0, 16, 0, 20),
                        Children = { cancel, save }
                    }
                }
            }
        };
    }

    private void Populate(ConfirmationDetails record, IReadOnlyList<BookRow> books)
    {
        _book.SelectedItem = books.FirstOrDefault(item => item.Code == record.Book);
        _number.Text = record.EntryNumber;
        _folio.Text = record.Folio;
        _date.Text = record.ConfirmationDate;
        _place.Text = record.ConfirmationPlace;
        _minister.Text = record.Minister;
        _sponsorNames.Text = record.SponsorNames;
        _sponsorPaternal.Text = record.SponsorPaternalSurname;
        _sponsorMaternal.Text = record.SponsorMaternalSurname;
        _baptismDate.Text = record.BaptismDate;
        _baptismParish.Text = record.BaptismParish;
        _baptismBook.Text = record.BaptismBook;
        _baptismFolio.Text = record.BaptismFolio;
        _baptismEntry.Text = record.BaptismEntryNumber;
        _preparation.Text = record.PreparationParish;
        _notes.Text = record.Notes;
        SetPerson(Database.GetPerson(record.PersonId));
    }

    private void SetPerson(PersonEditorData person)
    {
        _person = person;
        _personLabel.Text = Localization.Format("{0} · Nacimiento: {1}",
            person.FullName, Localization.T(person.BirthDate ?? "No consta"));
        _personLabel.FontWeight = FontWeight.SemiBold;
    }

    private void Save()
    {
        if (_book.SelectedItem is not BookRow book)
        {
            _message.Text = "Cree y seleccione un libro de Confirmaciones.";
            return;
        }
        if (_person is null)
        {
            _message.Text = "Seleccione la persona confirmada.";
            return;
        }
        var record = new NewConfirmationRecord(book.Id, _person.Id, _number.Text ?? "",
            _folio.Text ?? "", _date.Text, _place.Text ?? "", _minister.Text ?? "",
            _sponsorNames.Text ?? "", _sponsorPaternal.Text ?? "", _sponsorMaternal.Text ?? "",
            _baptismParish.Text ?? "", _baptismBook.Text ?? "", _baptismFolio.Text ?? "",
            _baptismEntry.Text ?? "", _baptismDate.Text, _preparation.Text ?? "",
            _notes.Text ?? "");
        try
        {
            if (_existing is null)
                Database.AddConfirmationRecord(record, _user.Id);
            else
                Database.UpdateConfirmationRecord(_existing.Id, record, _user.Id, _reason.Text ?? "");
            Close(true);
        }
        catch (Exception ex)
        {
            _message.Text = ex.Message;
        }
    }
}

public sealed class MarriageEditorWindow : LocalizedWindow
{
    private readonly AuthenticatedUser _user;
    private readonly MarriageDetails? _existing;
    private readonly ComboBox _book = new() { MinHeight = 36 };
    private readonly TextBox _number = Ui.TextBox();
    private readonly TextBox _folio = Ui.TextBox();
    private readonly TextBox _date = Ui.TextBox("AAAA-MM-DD");
    private readonly TextBox _place = Ui.TextBox();
    private readonly MarriagePersonControls _spouse1 = new("Primer contrayente");
    private readonly MarriagePersonControls _spouse2 = new("Segundo contrayente");
    private readonly TextBox _witness1 = Ui.TextBox();
    private readonly TextBox _witness2 = Ui.TextBox();
    private readonly TextBox _minister = Ui.TextBox();
    private readonly TextBox _delegation = Ui.TextBox();
    private readonly TextBox _banns = Ui.TextBox();
    private readonly TextBox _dispensations = Ui.TextBox();
    private readonly TextBox _preparationFile = Ui.TextBox();
    private readonly TextBox _civilReference = Ui.TextBox();
    private readonly TextBox _notes = Ui.TextBox();
    private readonly TextBox _reason = Ui.TextBox();
    private readonly TextBlock _message = new() { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap };

    public MarriageEditorWindow(AuthenticatedUser user, MarriageDetails? existing = null)
    {
        _user = user;
        _existing = existing;
        Title = existing is null ? "Nuevo Matrimonio" : "Editar Matrimonio";
        Width = 920;
        Height = 880;
        MinWidth = 800;
        MinHeight = 680;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        var books = Database.GetBooksByType("Matrimonio");
        _book.ItemsSource = books;
        _book.SelectedIndex = books.Count > 0 ? 0 : -1;
        if (existing is not null) Populate(existing, books);

        var pick1 = new Button { Content = "Seleccionar persona existente", Padding = new Thickness(12, 8) };
        pick1.Click += async (_, _) => await PickPerson(_spouse1);
        var pick2 = new Button { Content = "Seleccionar persona existente", Padding = new Thickness(12, 8) };
        pick2.Click += async (_, _) => await PickPerson(_spouse2);
        var cancel = new Button { Content = "Cancelar", Padding = new Thickness(16, 9) };
        cancel.Click += (_, _) => Close(false);
        var save = Ui.PrimaryButton(existing is null ? "Guardar borrador" : "Guardar cambios");
        save.Click += (_, _) => Save();

        Content = new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(28),
                Children =
                {
                    Ui.Heading(existing is null
                        ? "Nueva partida de Matrimonio"
                        : "Editar partida de Matrimonio"),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Libro y celebración", 19),
                            Ui.Field("Libro *", _book),
                            Ui.TwoColumns(Ui.Field("Número de partida *", _number),
                                Ui.Field("Folio/página", _folio)),
                            Ui.TwoColumns(Ui.Field("Fecha del Matrimonio", _date),
                                Ui.Field("Lugar del Matrimonio", _place))
                        }
                    }),
                    Ui.Card(_spouse1.Build(pick1)),
                    Ui.Card(_spouse2.Build(pick2)),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Celebración canónica", 19),
                            Ui.TwoColumns(Ui.Field("Primer testigo", _witness1),
                                Ui.Field("Segundo testigo", _witness2)),
                            Ui.Field("Sacerdote o diácono asistente", _minister),
                            Ui.Field("Delegación canónica", _delegation),
                            Ui.Field("Amonestaciones o licencia", _banns),
                            Ui.Field("Dispensas", _dispensations),
                            Ui.TwoColumns(Ui.Field("Expediente matrimonial", _preparationFile),
                                Ui.Field("Referencia del registro civil", _civilReference))
                        }
                    }),
                    Ui.Field("Observaciones", _notes),
                    existing is null ? new Border() : Ui.Field("Motivo del cambio *", _reason),
                    _message,
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Margin = new Thickness(0, 16, 0, 20),
                        Children = { cancel, save }
                    }
                }
            }
        };
    }

    private async Task PickPerson(MarriagePersonControls controls)
    {
        var person = await new PersonPickerDialog(_user).ShowDialog<PersonEditorData?>(this);
        if (person is not null) controls.SetPerson(person);
    }

    private void Populate(MarriageDetails record, IReadOnlyList<BookRow> books)
    {
        _book.SelectedItem = books.FirstOrDefault(item => item.Code == record.Book);
        _number.Text = record.EntryNumber;
        _folio.Text = record.Folio;
        _date.Text = record.MarriageDate;
        _place.Text = record.MarriagePlace;
        _spouse1.SetData(record.Spouse1);
        _spouse2.SetData(record.Spouse2);
        _witness1.Text = record.Witness1;
        _witness2.Text = record.Witness2;
        _minister.Text = record.Minister;
        _delegation.Text = record.CanonicalDelegation;
        _banns.Text = record.BannsOrLicense;
        _dispensations.Text = record.Dispensations;
        _preparationFile.Text = record.MarriagePreparationFile;
        _civilReference.Text = record.CivilRegistryReference;
        _notes.Text = record.Notes;
    }

    private void Save()
    {
        if (_book.SelectedItem is not BookRow book)
        {
            _message.Text = "Cree y seleccione un libro de Matrimonios.";
            return;
        }
        var record = new NewMarriageRecord(book.Id, _number.Text ?? "", _folio.Text ?? "",
            _date.Text, _place.Text ?? "", _spouse1.Data(), _spouse2.Data(),
            _witness1.Text ?? "", _witness2.Text ?? "", _minister.Text ?? "",
            _delegation.Text ?? "", _banns.Text ?? "", _dispensations.Text ?? "",
            _preparationFile.Text ?? "", _civilReference.Text ?? "", _notes.Text ?? "");
        try
        {
            if (_existing is null)
                Database.AddMarriageRecord(record, _user.Id);
            else
                Database.UpdateMarriageRecord(_existing.Id, record, _user.Id, _reason.Text ?? "");
            Close(true);
        }
        catch (Exception ex)
        {
            _message.Text = ex.Message;
        }
    }
}

internal sealed class MarriagePersonControls
{
    private readonly string _title;
    private int? _personId;
    private readonly TextBlock _linked = new() { FontStyle = FontStyle.Italic };
    private readonly TextBox _first = Ui.TextBox();
    private readonly TextBox _middle = Ui.TextBox();
    private readonly TextBox _paternal = Ui.TextBox();
    private readonly TextBox _maternal = Ui.TextBox();
    private readonly TextBox _birthDate = Ui.TextBox("AAAA-MM-DD");
    private readonly TextBox _birthPlace = Ui.TextBox();
    private readonly TextBox _baptismDate = Ui.TextBox("AAAA-MM-DD");
    private readonly TextBox _baptismParish = Ui.TextBox();
    private readonly TextBox _baptismBook = Ui.TextBox();
    private readonly TextBox _baptismFolio = Ui.TextBox();
    private readonly TextBox _civilStatus = Ui.TextBox("Soltero/a, viudo/a…");
    private readonly TextBox _domicile = Ui.TextBox();
    private readonly TextBox _father = Ui.TextBox();
    private readonly TextBox _mother = Ui.TextBox();

    public MarriagePersonControls(string title) => _title = title;

    public StackPanel Build(Button pick) =>
        new()
        {
            Children =
            {
                Ui.Heading(_title, 19), pick, _linked,
                Ui.TwoColumns(Ui.Field("Primer nombre *", _first),
                    Ui.Field("Otros nombres", _middle)),
                Ui.TwoColumns(Ui.Field("Apellido paterno *", _paternal),
                    Ui.Field("Apellido materno", _maternal)),
                Ui.TwoColumns(Ui.Field("Fecha de nacimiento", _birthDate),
                    Ui.Field("Lugar de nacimiento", _birthPlace)),
                Ui.TwoColumns(Ui.Field("Estado civil anterior", _civilStatus),
                    Ui.Field("Domicilio", _domicile)),
                Ui.TwoColumns(Ui.Field("Padre", _father), Ui.Field("Madre", _mother)),
                Ui.Heading("Referencia del Bautismo", 17),
                Ui.TwoColumns(Ui.Field("Fecha de Bautismo", _baptismDate),
                    Ui.Field("Parroquia de Bautismo", _baptismParish)),
                Ui.TwoColumns(Ui.Field("Libro de Bautismo", _baptismBook),
                    Ui.Field("Folio de Bautismo", _baptismFolio))
            }
        };

    public void SetPerson(PersonEditorData person)
    {
        _personId = person.Id;
        _linked.Text = Localization.Format("Vinculado con la ficha: {0}", person.FullName);
        _first.Text = person.FirstName;
        _middle.Text = person.MiddleNames;
        _paternal.Text = person.PaternalSurname;
        _maternal.Text = person.MaternalSurname;
        _birthDate.Text = person.BirthDate;
        _birthPlace.Text = person.BirthPlace;
        _father.Text = string.Join(' ', new[] { person.FatherNames, person.FatherPaternalSurname,
            person.FatherMaternalSurname }.Where(value => !string.IsNullOrWhiteSpace(value)));
        _mother.Text = string.Join(' ', new[] { person.MotherNames, person.MotherPaternalSurname,
            person.MotherMaternalSurname }.Where(value => !string.IsNullOrWhiteSpace(value)));
        var baptism = Database.GetPersonSacraments(person.Id)
            .FirstOrDefault(item => item.SacramentType == "Bautismo");
        if (baptism is not null)
        {
            _baptismDate.Text = baptism.Date;
            _baptismBook.Text = baptism.Book;
            _baptismFolio.Text = baptism.Folio;
        }
    }

    public void SetData(MarriagePersonData data)
    {
        _personId = data.PersonId;
        _linked.Text = data.PersonId is null ? "" : "Vinculado con una ficha de persona.";
        _first.Text = data.FirstName; _middle.Text = data.MiddleNames;
        _paternal.Text = data.PaternalSurname; _maternal.Text = data.MaternalSurname;
        _birthDate.Text = data.BirthDate; _birthPlace.Text = data.BirthPlace;
        _baptismDate.Text = data.BaptismDate; _baptismParish.Text = data.BaptismParish;
        _baptismBook.Text = data.BaptismBook; _baptismFolio.Text = data.BaptismFolio;
        _civilStatus.Text = data.CivilStatus; _domicile.Text = data.Domicile;
        _father.Text = data.Father; _mother.Text = data.Mother;
    }

    public MarriagePersonData Data() =>
        new(_personId, _first.Text ?? "", _middle.Text ?? "", _paternal.Text ?? "",
            _maternal.Text ?? "", _birthDate.Text, _birthPlace.Text ?? "",
            _baptismDate.Text, _baptismParish.Text ?? "", _baptismBook.Text ?? "",
            _baptismFolio.Text ?? "", _civilStatus.Text ?? "", _domicile.Text ?? "",
            _father.Text ?? "", _mother.Text ?? "");
}

public sealed class ConfirmationBatchWindow : LocalizedWindow
{
    private readonly AuthenticatedUser _user;
    private readonly ComboBox _book = new() { MinHeight = 36 };
    private readonly TextBox _query = Ui.TextBox("Filtrar personas");
    private readonly ListBox _persons = new()
    {
        SelectionMode = SelectionMode.Multiple, MinHeight = 300
    };
    private readonly TextBox _number = Ui.TextBox("Primer número");
    private readonly TextBox _date = Ui.TextBox("AAAA-MM-DD");
    private readonly TextBox _place = Ui.TextBox();
    private readonly TextBox _minister = Ui.TextBox();
    private readonly TextBlock _message = new() { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap };

    public ConfirmationBatchWindow(AuthenticatedUser user)
    {
        _user = user;
        Title = "Entrada grupal de Confirmaciones";
        Width = 820;
        Height = 760;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        var books = Database.GetBooksByType("Confirmación");
        _book.ItemsSource = books;
        _book.SelectedIndex = books.Count > 0 ? 0 : -1;
        void Search() => _persons.ItemsSource = Database.SearchPersons(_query.Text ?? "");
        var search = Ui.PrimaryButton("Buscar");
        search.Click += (_, _) => Search();
        var cancel = new Button { Content = "Cancelar", Padding = new Thickness(14, 9) };
        cancel.Click += (_, _) => Close(false);
        var save = Ui.PrimaryButton("Crear partidas");
        save.Click += (_, _) => Save();
        var bar = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        bar.Children.Add(_query); Grid.SetColumn(search, 1); bar.Children.Add(search);
        Content = new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(28),
                Children =
                {
                    Ui.Heading("Entrada grupal de Confirmaciones"),
                    new TextBlock
                    {
                        Text = "Seleccione varias personas. Se aplicarán la misma fecha, lugar y ministro; los números se asignarán consecutivamente.",
                        TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, -8, 0, 14)
                    },
                    Ui.Field("Libro *", _book), bar, _persons,
                    Ui.TwoColumns(Ui.Field("Primer número *", _number),
                        Ui.Field("Fecha de Confirmación", _date)),
                    Ui.TwoColumns(Ui.Field("Lugar", _place), Ui.Field("Ministro", _minister)),
                    _message,
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Margin = new Thickness(0, 16),
                        Children = { cancel, save }
                    }
                }
            }
        };
        Search();
    }

    private void Save()
    {
        if (_book.SelectedItem is not BookRow book)
        {
            _message.Text = "Seleccione un libro.";
            return;
        }
        var ids = _persons.SelectedItems?.OfType<PersonRow>().Select(item => item.Id).ToList() ?? [];
        if (ids.Count == 0)
        {
            _message.Text = "Seleccione al menos una persona.";
            return;
        }
        try
        {
            Database.AddConfirmationsBatch(ids, book.Id, _number.Text ?? "", _date.Text,
                _place.Text ?? "", _minister.Text ?? "", _user.Id);
            Close(true);
        }
        catch (Exception ex)
        {
            _message.Text = ex.Message;
        }
    }
}
