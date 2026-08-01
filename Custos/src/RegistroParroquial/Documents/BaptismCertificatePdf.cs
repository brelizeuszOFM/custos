using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RegistroParroquial.Data;
using RegistroParroquial.Services;
using System.Globalization;

namespace RegistroParroquial.Documents;

public static class BaptismCertificatePdf
{
    public static string Generate(BaptismRecordDetails record, ParishSummary parish,
        bool includeAnnotations = true, bool brief = false)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var safeName = string.Concat(record.FullName
            .Select(character => Path.GetInvalidFileNameChars().Contains(character) ? '-' : character));
        var directory = Path.Combine(Path.GetTempPath(), "RegistroParroquial");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory,
            $"Partida-{safeName.Trim().Replace(' ', '-')}-{DateTime.Now:yyyyMMdd-HHmmss}.pdf");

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
                        .Text(Localization.T("CERTIFICACIÓN DE PARTIDA DE BAUTISMO"))
                        .FontSize(15).Bold();
                });
                page.Content().PaddingVertical(20).Column(column =>
                {
                    column.Spacing(9);
                    column.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten1)
                        .PaddingBottom(8).Row(row =>
                        {
                            row.RelativeItem().Text(Localization.T($"Libro: {record.Book}")).SemiBold();
                            row.RelativeItem().Text(Localization.T($"Folio: {Value(record.Folio)}")).SemiBold();
                            row.RelativeItem().Text(Localization.T($"Número: {record.EntryNumber}")).SemiBold();
                        });
                    column.Item().PaddingTop(6).Text(text =>
                    {
                        text.Span(Localization.T("El suscrito responsable del archivo parroquial "));
                        text.Span(Localization.T("CERTIFICA")).Bold();
                        text.Span(Localization.T(" que, según consta en el Libro de Bautismos, se encuentra inscrita la partida de:"));
                    });
                    Field(column, "Nombre completo", record.FullName, true);
                    Field(column, "Fecha y lugar de Bautismo",
                        JoinDatePlace(record.BaptismDate, record.BaptismPlace));
                    if (!brief)
                    {
                        Field(column, "Fecha y lugar de nacimiento",
                            JoinDatePlace(record.BirthDate, record.BirthPlace));
                        Field(column, "Padre", record.Father);
                        Field(column, "Madre", record.Mother);
                        Field(column, "Padrino", record.Godfather);
                        Field(column, "Madrina", record.Godmother);
                        Field(column, "Ministro", record.Minister);
                    }
                    if (includeAnnotations)
                    {
                        column.Item().PaddingTop(12).Text(Localization.T("ANOTACIONES MARGINALES")).Bold();
                        if (record.Annotations.Count == 0)
                        {
                            column.Item().Text(Localization.T("No constan anotaciones marginales.")).Italic();
                        }
                        else
                        {
                            foreach (var annotation in record.Annotations)
                            {
                                column.Item().BorderLeft(2).BorderColor(Colors.Grey.Medium)
                                    .PaddingLeft(10).Column(note =>
                                    {
                                        note.Item().Text(Localization.T(annotation.Type)).SemiBold();
                                        note.Item().Text(
                                            Localization.OfficialText(annotation.OfficialText));
                                        if (!string.IsNullOrWhiteSpace(annotation.EventDate) ||
                                            !string.IsNullOrWhiteSpace(annotation.Institution))
                                            note.Item().Text(JoinDatePlace(
                                                annotation.EventDate, annotation.Institution)).FontSize(9);
                                    });
                            }
                        }
                    }
                    column.Item().PaddingTop(18).Text(Localization.T(
                        "La presente certificación es copia fiel de los datos que constan en el archivo parroquial."));
                    column.Item().PaddingTop(12)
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

    private static void Field(ColumnDescriptor column, string label, string value, bool emphasize = false)
    {
        column.Item().Row(row =>
        {
            row.ConstantItem(185).Text(Localization.T(label) + ":").SemiBold();
            var text = row.RelativeItem().Text(Value(value));
            if (emphasize) text.FontSize(13).Bold();
        });
    }

    private static string Value(string value) =>
        string.IsNullOrWhiteSpace(value) ? Localization.T("No consta") : value.Trim();

    private static string JoinDatePlace(string date, string place)
    {
        var values = new[] { date, place }.Where(value => !string.IsNullOrWhiteSpace(value));
        var joined = string.Join(", ", values);
        return Value(joined);
    }
}
