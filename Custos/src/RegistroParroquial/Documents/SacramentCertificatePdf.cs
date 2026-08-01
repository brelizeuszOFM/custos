using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RegistroParroquial.Data;
using RegistroParroquial.Services;

namespace RegistroParroquial.Documents;

public static class SacramentCertificatePdf
{
    public static string Generate(ConfirmationDetails record, ParishSummary parish)
    {
        var fields = new List<(string Label, string Value)>
        {
            ("Nombre completo", record.FullName),
            ("Fecha y lugar de nacimiento", Join(record.BirthDate, record.BirthPlace)),
            ("Padre", record.Father),
            ("Madre", record.Mother),
            ("Fecha y lugar de Confirmación", Join(record.ConfirmationDate, record.ConfirmationPlace)),
            ("Obispo o ministro", record.Minister),
            ("Padrino o madrina", record.Sponsor),
            ("Bautismo", Join(record.BaptismDate, record.BaptismParish)),
            ("Referencia del Bautismo",
                $"Libro {Value(record.BaptismBook)}, folio {Value(record.BaptismFolio)}, " +
                $"n.º {Value(record.BaptismEntryNumber)}")
        };
        return GenerateDocument("CONFIRMACIÓN", record.FullName, record.Book, record.Folio,
            record.EntryNumber, fields, parish);
    }

    public static string Generate(MarriageDetails record, ParishSummary parish)
    {
        var fields = new List<(string Label, string Value)>
        {
            ("Primer contrayente", record.Spouse1.FullName),
            ("Padres", $"{Value(record.Spouse1.Father)} / {Value(record.Spouse1.Mother)}"),
            ("Segundo contrayente", record.Spouse2.FullName),
            ("Padres", $"{Value(record.Spouse2.Father)} / {Value(record.Spouse2.Mother)}"),
            ("Fecha y lugar del Matrimonio", Join(record.MarriageDate, record.MarriagePlace)),
            ("Testigos", $"{Value(record.Witness1)} / {Value(record.Witness2)}"),
            ("Ministro asistente", record.Minister),
            ("Delegación canónica", record.CanonicalDelegation),
            ("Amonestaciones o licencia", record.BannsOrLicense),
            ("Dispensas", record.Dispensations),
            ("Expediente matrimonial", record.MarriagePreparationFile),
            ("Referencia civil", record.CivilRegistryReference)
        };
        return GenerateDocument("MATRIMONIO", $"{record.Spouse1.FullName} y {record.Spouse2.FullName}",
            record.Book, record.Folio, record.EntryNumber, fields, parish);
    }

    private static string GenerateDocument(string sacrament, string subject, string book,
        string folio, string entry, IReadOnlyCollection<(string Label, string Value)> fields,
        ParishSummary parish)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var safeName = string.Concat(subject.Select(character =>
            Path.GetInvalidFileNameChars().Contains(character) ? '-' : character));
        var directory = Path.Combine(Path.GetTempPath(), "RegistroParroquial");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory,
            $"{sacrament}-{safeName.Trim().Replace(' ', '-')}-{DateTime.Now:yyyyMMdd-HHmmss}.pdf");

        Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.Letter);
                page.Margin(42);
                page.DefaultTextStyle(style => style.FontSize(11).FontFamily(Fonts.Arial));
                page.Header().Column(header =>
                {
                    header.Item().AlignCenter().Text(parish.Jurisdiction.ToUpperInvariant())
                        .FontSize(11).SemiBold();
                    header.Item().AlignCenter().Text(parish.Name.ToUpperInvariant())
                        .FontSize(16).Bold();
                    header.Item().AlignCenter().Text(parish.City).FontSize(10);
                    header.Item().PaddingTop(14).AlignCenter()
                        .Text(Localization.Format(
                            "CERTIFICACIÓN DE PARTIDA DE {0}",
                            Localization.T(sacrament).ToUpper(Localization.CurrentCulture)))
                        .FontSize(15).Bold();
                });
                page.Content().PaddingVertical(20).Column(column =>
                {
                    column.Spacing(8);
                    column.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten1)
                        .PaddingBottom(8).Row(row =>
                        {
                            row.RelativeItem().Text(Localization.T($"Libro: {book}")).SemiBold();
                            row.RelativeItem().Text(Localization.T($"Folio: {Value(folio)}")).SemiBold();
                            row.RelativeItem().Text(Localization.T($"Número: {entry}")).SemiBold();
                        });
                    column.Item().PaddingTop(8).Text(text =>
                    {
                        text.Span(Localization.T("El suscrito responsable del archivo parroquial "));
                        text.Span(Localization.T("CERTIFICA")).Bold();
                        text.Span(Localization.Format(" que en el Libro de {0} consta:",
                            Localization.T(sacrament).ToLower(Localization.CurrentCulture)));
                    });
                    foreach (var field in fields)
                        Field(column, field.Label, field.Value,
                            field.Label is "Nombre completo" or "Primer contrayente");
                    column.Item().PaddingTop(16)
                        .Text(Localization.T("La presente certificación es copia fiel de los datos que constan en el archivo parroquial."));
                    column.Item().PaddingTop(10)
                        .Text($"{parish.City}, {Localization.LongDate(DateTime.Now)}.");
                    column.Item().PaddingTop(34).AlignRight().Width(220).Column(signature =>
                    {
                        signature.Item().BorderTop(1).PaddingTop(5).AlignCenter()
                            .Text(parish.ParishPriest).SemiBold();
                        signature.Item().AlignCenter().Text(Localization.T("Párroco"));
                        signature.Item().PaddingTop(16).AlignCenter()
                            .Text(Localization.T("(Sello)")).FontSize(9);
                    });
                });
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span(Localization.T("Documento generado por Custos · "));
                    text.CurrentPageNumber();
                });
            });
        }).GeneratePdf(path);
        return path;
    }

    private static void Field(
        ColumnDescriptor column, string label, string value, bool emphasize = false)
    {
        column.Item().Row(row =>
        {
            row.ConstantItem(190).Text(Localization.T(label) + ":").SemiBold();
            var text = row.RelativeItem().Text(Value(value));
            if (emphasize) text.FontSize(12).Bold();
        });
    }

    private static string Join(string date, string place) =>
        Value(string.Join(", ", new[] { date, place }
            .Where(value => !string.IsNullOrWhiteSpace(value))));

    private static string Value(string value) =>
        string.IsNullOrWhiteSpace(value) ? Localization.T("No consta") : value.Trim();
}
