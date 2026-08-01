using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RegistroParroquial.Data;
using RegistroParroquial.Documents;
using RegistroParroquial.Services;

namespace RegistroParroquial.Views;

public sealed class SacramentDetailWindow : LocalizedWindow
{
    private readonly string _type;
    private readonly int _recordId;
    private readonly AuthenticatedUser _user;
    private readonly ParishSummary _parish;
    private readonly TextBox _purpose = Ui.TextBox("Ejemplo: trámite matrimonial");
    private readonly TextBox _copies = Ui.TextBox("1");
    private readonly TextBox _amount = Ui.TextBox("Opcional");
    private readonly TextBlock _message = new() { TextWrapping = TextWrapping.Wrap };

    public SacramentDetailWindow(string sacramentType, int recordId, AuthenticatedUser user)
    {
        _type = sacramentType;
        _recordId = recordId;
        _user = user;
        _parish = Database.GetParish();
        Width = 860;
        Height = 800;
        MinWidth = 720;
        MinHeight = 620;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        Content = _type == "Confirmación" ? ConfirmationContent() : MarriageContent();
    }

    private Control ConfirmationContent()
    {
        var record = Database.GetConfirmation(_recordId);
        Title = Localization.Format("Confirmación {0} — {1}",
            record.EntryNumber, record.FullName);
        var root = new StackPanel
        {
            Children =
            {
                Ui.Heading("Partida de Confirmación"),
                new TextBlock
                {
                    Text = record.FullName, FontSize = 23, FontWeight = FontWeight.SemiBold,
                    Margin = new Thickness(0, -8, 0, 16)
                },
                Section("Referencia",
                [
                    ("Libro", record.Book), ("Folio", record.Folio),
                    ("Número", record.EntryNumber), ("Estado", record.Status)
                ]),
                Section("Persona y familia",
                [
                    ("Nacimiento", Join(record.BirthDate, record.BirthPlace)),
                    ("Padre", record.Father), ("Madre", record.Mother)
                ]),
                Section("Confirmación",
                [
                    ("Fecha y lugar", Join(record.ConfirmationDate, record.ConfirmationPlace)),
                    ("Obispo o ministro", record.Minister), ("Padrino o madrina", record.Sponsor),
                    ("Parroquia de preparación", record.PreparationParish)
                ]),
                Section("Referencia del Bautismo",
                [
                    ("Fecha", record.BaptismDate), ("Parroquia", record.BaptismParish),
                    ("Libro", record.BaptismBook), ("Folio", record.BaptismFolio),
                    ("Número", record.BaptismEntryNumber)
                ]),
                Section("Observaciones", [("Notas", record.Notes)]),
                DocumentControls(),
                _message,
                Actions(record.Status, async () =>
                {
                    if (await new ConfirmationEditorWindow(_user, record).ShowDialog<bool>(this))
                        Close(true);
                }, () => Print(record))
            }
        };
        return new ScrollViewer { Content = root, Margin = new Thickness(28) };
    }

    private Control MarriageContent()
    {
        var record = Database.GetMarriage(_recordId);
        Title = Localization.Format("Matrimonio {0} — {1}",
            record.EntryNumber, record.Spouse1.FullName);
        var root = new StackPanel
        {
            Children =
            {
                Ui.Heading("Partida de Matrimonio"),
                new TextBlock
                {
                    Text = $"{record.Spouse1.FullName}  —  {record.Spouse2.FullName}",
                    FontSize = 22, FontWeight = FontWeight.SemiBold,
                    Margin = new Thickness(0, -8, 0, 16), TextWrapping = TextWrapping.Wrap
                },
                Section("Referencia",
                [
                    ("Libro", record.Book), ("Folio", record.Folio),
                    ("Número", record.EntryNumber), ("Estado", record.Status),
                    ("Celebración", Join(record.MarriageDate, record.MarriagePlace))
                ]),
                PersonSection("Primer contrayente", record.Spouse1),
                PersonSection("Segundo contrayente", record.Spouse2),
                Section("Celebración canónica",
                [
                    ("Primer testigo", record.Witness1), ("Segundo testigo", record.Witness2),
                    ("Ministro", record.Minister), ("Delegación canónica", record.CanonicalDelegation),
                    ("Amonestaciones o licencia", record.BannsOrLicense),
                    ("Dispensas", record.Dispensations),
                    ("Expediente matrimonial", record.MarriagePreparationFile),
                    ("Referencia civil", record.CivilRegistryReference)
                ]),
                Section("Observaciones", [("Notas", record.Notes)]),
                DocumentControls(),
                _message,
                Actions(record.Status, async () =>
                {
                    if (await new MarriageEditorWindow(_user, record).ShowDialog<bool>(this))
                        Close(true);
                }, () => Print(record))
            }
        };
        return new ScrollViewer { Content = root, Margin = new Thickness(28) };
    }

    private Control Actions(string status, Func<Task> editAction, Action printAction)
    {
        var close = new Button { Content = "Cerrar", Padding = new Thickness(14, 9) };
        close.Click += (_, _) => Close();
        var history = new Button { Content = "Historial", Padding = new Thickness(14, 9) };
        history.Click += async (_, _) => await new ListWindow("Historial de cambios",
            Database.GetSacramentAudit(_type, _recordId).Cast<object>()).ShowDialog(this);
        var edit = new Button { Content = "Editar", Padding = new Thickness(14, 9) };
        edit.IsEnabled = _user.Role == "Administrador" ||
                         (_user.Role == "Secretaría" && status == "Borrador");
        edit.Click += async (_, _) => await editAction();
        var approve = new Button { Content = "Aprobar", Padding = new Thickness(14, 9) };
        approve.IsEnabled = _user.Role == "Administrador" && status == "Borrador";
        approve.Click += (_, _) =>
        {
            Database.ChangeSacramentRecordStatus(_type, _recordId, "Aprobado", _user.Id,
                "Aprobación administrativa");
            Close(true);
        };
        var annul = new Button { Content = "Anular", Padding = new Thickness(14, 9) };
        annul.IsEnabled = _user.Role == "Administrador" && status != "Anulado";
        annul.Click += async (_, _) =>
        {
            var reason = await new ReasonDialog("Motivo de la anulación")
                .ShowDialog<string?>(this);
            if (!string.IsNullOrWhiteSpace(reason))
            {
                Database.ChangeSacramentRecordStatus(_type, _recordId, "Anulado",
                    _user.Id, reason);
                Close(true);
            }
        };
        var print = Ui.PrimaryButton("Abrir PDF para imprimir");
        print.IsEnabled = status != "Anulado";
        print.Click += (_, _) => printAction();
        return new WrapPanel
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 20),
            Children = { close, history, edit, approve, annul, print }
        };
    }

    private Control DocumentControls() =>
        Ui.Card(new StackPanel
        {
            Children =
            {
                Ui.Heading("Registro de expedición", 18),
                new TextBlock
                {
                    Text = "Estos datos se guardarán cuando se genere el certificado.",
                    TextWrapping = TextWrapping.Wrap
                },
                Ui.Field("Finalidad", _purpose),
                Ui.TwoColumns(Ui.Field("Número de copias", _copies),
                    Ui.Field("Importe u ofrenda", _amount))
            }
        });

    private void Print(ConfirmationDetails record)
    {
        try
        {
            var path = SacramentCertificatePdf.Generate(record, _parish);
            RecordAndOpen(path, record.PersonId);
        }
        catch (Exception ex)
        {
            Error(ex);
        }
    }

    private void Print(MarriageDetails record)
    {
        try
        {
            var path = SacramentCertificatePdf.Generate(record, _parish);
            RecordAndOpen(path, record.Spouse1.PersonId);
        }
        catch (Exception ex)
        {
            Error(ex);
        }
    }

    private void RecordAndOpen(string path, int? personId)
    {
        var copies = int.TryParse(_copies.Text, out var parsed) ? Math.Max(1, parsed) : 1;
        Database.RecordIssuedDocument(_type, _recordId, personId, "Certificación completa",
            _purpose.Text ?? "", copies, _amount.Text ?? "", _parish.ParishPriest, _user.Id);
        DesktopLauncher.OpenFile(path);
        _message.Foreground = Brushes.DarkGreen;
        _message.Text = "El PDF se abrió en la aplicación predeterminada y quedó registrado.";
    }

    private void Error(Exception ex)
    {
        _message.Foreground = Brushes.Firebrick;
        _message.Text = Localization.Format(
            "No se pudo generar el documento: {0}", ex.Message);
    }

    private static Border PersonSection(string title, MarriagePersonData person) =>
        Section(title,
        [
            ("Nombre", person.FullName),
            ("Nacimiento", Join(person.BirthDate ?? "", person.BirthPlace)),
            ("Bautismo", Join(person.BaptismDate ?? "", person.BaptismParish)),
            ("Referencia del Bautismo",
                Localization.Format("Libro {0}, folio {1}",
                    Value(person.BaptismBook), Value(person.BaptismFolio))),
            ("Estado civil anterior", person.CivilStatus), ("Domicilio", person.Domicile),
            ("Padre", person.Father), ("Madre", person.Mother)
        ]);

    private static Border Section(string title, IEnumerable<(string Label, string Value)> fields)
    {
        var content = new StackPanel { Children = { Ui.Heading(title, 18) } };
        foreach (var field in fields)
        {
            var value = new TextBlock
            {
                Text = Localization.T(Value(field.Value)), TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(value, 1);
            content.Children.Add(new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("190,*"),
                Margin = new Thickness(0, 3),
                Children =
                {
                    new TextBlock
                    {
                        Text = Localization.T(field.Label) + ":",
                        FontWeight = FontWeight.SemiBold
                    },
                    value
                }
            });
        }
        return Ui.Card(content);
    }

    private static string Join(string date, string place) =>
        Value(string.Join(", ", new[] { date, place }.Where(value => !string.IsNullOrWhiteSpace(value))));

    private static string Value(string value) =>
        string.IsNullOrWhiteSpace(value) ? "No consta" : value.Trim();
}
