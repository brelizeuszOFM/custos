using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RegistroParroquial.Data;
using RegistroParroquial.Documents;
using RegistroParroquial.Services;

namespace RegistroParroquial.Views;

public sealed class RecordDetailWindow : LocalizedWindow
{
    private readonly BaptismRecordDetails _record;
    private readonly ParishSummary _parish;
    private readonly AuthenticatedUser _user;
    private readonly TextBlock _message = new() { TextWrapping = TextWrapping.Wrap };
    private readonly ComboBox _certificateType = new()
    {
        ItemsSource = new[] { "Certificación completa", "Certificado breve" },
        SelectedIndex = 0, MinWidth = 190
    };
    private readonly CheckBox _includeAnnotations = new()
    {
        Content = "Incluir anotaciones", IsChecked = true,
        VerticalAlignment = VerticalAlignment.Center
    };
    private readonly TextBox _purpose = Ui.TextBox("Ejemplo: trámite matrimonial");
    private readonly TextBox _copies = Ui.TextBox("1");
    private readonly TextBox _amount = Ui.TextBox("Opcional");

    public RecordDetailWindow(BaptismRecordDetails record, AuthenticatedUser user)
    {
        _record = record;
        _user = user;
        _parish = Database.GetParish();
        Title = Localization.Format("Partida {0} — {1}",
            record.EntryNumber, record.FullName);
        Width = 820;
        Height = 760;
        MinWidth = 700;
        MinHeight = 620;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;

        var print = Ui.PrimaryButton("Abrir PDF para imprimir");
        print.Click += (_, _) => OpenPrintablePdf();
        var edit = new Button { Content = "Editar", Padding = new Thickness(14, 9) };
        edit.IsEnabled = user.Role == "Administrador" ||
                         (user.Role == "Secretaría" && record.Status == "Borrador");
        edit.Click += async (_, _) =>
        {
            if (await new RecordEditorWindow(Database.GetRecordEditor(record.Id), user.Id)
                    .ShowDialog<bool>(this))
                Close(true);
        };
        var annotation = new Button { Content = "Nueva anotación", Padding = new Thickness(14, 9) };
        annotation.IsEnabled = user.Role != "Consulta";
        annotation.Click += async (_, _) =>
        {
            if (await new AnnotationDialog(record.Id, user.Id).ShowDialog<bool>(this))
                Close(true);
        };
        var approve = new Button { Content = "Aprobar", Padding = new Thickness(14, 9) };
        approve.IsEnabled = user.Role == "Administrador" && record.Status == "Borrador";
        approve.Click += (_, _) =>
        {
            Database.ChangeRecordStatus(record.Id, "Aprobado", user.Id, "Aprobación administrativa");
            Close(true);
        };
        var annul = new Button { Content = "Anular", Padding = new Thickness(14, 9) };
        annul.IsEnabled = user.Role == "Administrador" && record.Status != "Anulado";
        annul.Click += async (_, _) =>
        {
            var reason = new ReasonDialog("Motivo de la anulación");
            var value = await reason.ShowDialog<string?>(this);
            if (!string.IsNullOrWhiteSpace(value))
            {
                Database.ChangeRecordStatus(record.Id, "Anulado", user.Id, value);
                Close(true);
            }
        };
        var history = new Button { Content = "Historial", Padding = new Thickness(14, 9) };
        history.Click += async (_, _) => await new ListWindow(
            "Historial de cambios", Database.GetAuditLog(record.Id).Cast<object>())
            .ShowDialog(this);
        var close = new Button { Content = "Cerrar", Padding = new Thickness(18, 9) };
        close.Click += (_, _) => Close();

        var details = new StackPanel
        {
            Children =
            {
                Ui.Heading("Partida de Bautismo"),
                new TextBlock
                {
                    Text = record.FullName,
                    FontSize = 23,
                    FontWeight = FontWeight.SemiBold,
                    Margin = new Thickness(0, -8, 0, 18)
                },
                Section("Referencia", new[]
                {
                    ("Libro", record.Book), ("Folio", record.Folio),
                    ("Número", record.EntryNumber), ("Estado", record.Status)
                }),
                Section("Nacimiento y Bautismo", new[]
                {
                    ("Nacimiento", Join(record.BirthDate, record.BirthPlace)),
                    ("Bautismo", Join(record.BaptismDate, record.BaptismPlace)),
                    ("Ministro", record.Minister)
                }),
                Section("Familia", new[]
                {
                    ("Padre", record.Father), ("Madre", record.Mother),
                    ("Padrino", record.Godfather), ("Madrina", record.Godmother)
                }),
                AnnotationSection(record.Annotations),
                Ui.Card(new StackPanel
                {
                    Children =
                    {
                        Ui.Heading("Registro de expedición", 18),
                        Ui.Field("Finalidad", _purpose),
                        Ui.TwoColumns(Ui.Field("Número de copias", _copies),
                            Ui.Field("Importe u ofrenda", _amount))
                    }
                }),
                _message,
                new WrapPanel
                {
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 16, 0, 10),
                    Children =
                    {
                        _certificateType, _includeAnnotations,
                        close, history, edit, annotation, approve, annul, print
                    }
                }
            }
        };
        Content = new ScrollViewer { Content = details, Margin = new Thickness(30) };
    }

    private void OpenPrintablePdf()
    {
        try
        {
            var type = _certificateType.SelectedItem?.ToString() ?? "Certificación completa";
            var annotations = _includeAnnotations.IsChecked == true;
            var path = BaptismCertificatePdf.Generate(_record, _parish, annotations,
                type == "Certificado breve");
            Database.RecordCertificate(_record.Id, type, annotations,
                _parish.ParishPriest, _user.Id, _purpose.Text ?? "",
                int.TryParse(_copies.Text, out var copies) ? Math.Max(1, copies) : 1,
                _amount.Text ?? "");
            DesktopLauncher.OpenFile(path);
            _message.Foreground = Brushes.DarkGreen;
            _message.Text = "El PDF se abrió en la aplicación predeterminada. Use la opción Imprimir.";
        }
        catch (Exception ex)
        {
            _message.Foreground = Brushes.Firebrick;
            _message.Text = Localization.Format(
                "No se pudo generar el documento: {0}", ex.Message);
        }
    }

    private static Border Section(string title, IEnumerable<(string Label, string Value)> fields)
    {
        var content = new StackPanel { Children = { Ui.Heading(title, 18) } };
        foreach (var field in fields)
        {
            content.Children.Add(new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("160,*"),
                Margin = new Thickness(0, 3),
                Children =
                {
                    new TextBlock
                    {
                        Text = Localization.T(field.Label) + ":",
                        FontWeight = FontWeight.SemiBold
                    },
                    new TextBlock
                        {
                            Text = Localization.T(Value(field.Value)),
                            TextWrapping = TextWrapping.Wrap
                        }
                        .Also(text => Grid.SetColumn(text, 1))
                }
            });
        }
        return Ui.Card(content);
    }

    private static Border AnnotationSection(IReadOnlyCollection<AnnotationDetails> annotations)
    {
        var content = new StackPanel { Children = { Ui.Heading("Anotaciones marginales", 18) } };
        if (annotations.Count == 0)
        {
            content.Children.Add(new TextBlock { Text = "No constan anotaciones marginales.",
                FontStyle = FontStyle.Italic });
        }
        foreach (var annotation in annotations)
        {
            content.Children.Add(new TextBlock
            {
                Text = $"{Localization.T(annotation.Type)}: " +
                       Localization.OfficialText(annotation.OfficialText),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3)
            });
        }
        return Ui.Card(content);
    }

    private static string Join(string date, string place) =>
        Value(string.Join(", ", new[] { date, place }.Where(value => !string.IsNullOrWhiteSpace(value))));

    private static string Value(string value) =>
        string.IsNullOrWhiteSpace(value) ? "No consta" : value.Trim();
}
