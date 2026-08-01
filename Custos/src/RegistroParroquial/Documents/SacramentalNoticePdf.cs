using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RegistroParroquial.Data;
using RegistroParroquial.Services;

namespace RegistroParroquial.Documents;

public static class SacramentalNoticePdf
{
    public static string Generate(ExternalNoticeRow notice, ParishSummary parish)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var directory = Path.Combine(Path.GetTempPath(), "RegistroParroquial");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory,
            $"Aviso-{notice.SacramentType}-{notice.Id}-{DateTime.Now:yyyyMMdd-HHmmss}.pdf");
        Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.Letter);
                page.Margin(50);
                page.DefaultTextStyle(style => style.FontSize(11).FontFamily(Fonts.Arial));
                page.Header().Column(header =>
                {
                    header.Item().AlignCenter().Text(parish.Name.ToUpperInvariant())
                        .FontSize(16).Bold();
                    header.Item().AlignCenter().Text(parish.Jurisdiction).FontSize(10);
                    header.Item().PaddingTop(14).AlignCenter()
                        .Text(Localization.T("AVISO DE SACRAMENTO PARA ANOTACIÓN MARGINAL"))
                        .FontSize(14).Bold();
                });
                page.Content().PaddingVertical(24).Column(column =>
                {
                    column.Spacing(12);
                    column.Item().Text(Localization.Format(
                        "A la parroquia: {0}", notice.DestinationParish)).SemiBold();
                    column.Item().Text(Localization.T(
                        "Se ruega anotar al margen de la partida de Bautismo de la persona indicada el siguiente sacramento:"));
                    Field(column, "Persona", notice.Person);
                    Field(column, "Sacramento", notice.SacramentType);
                    column.Item().PaddingVertical(10).Border(1).BorderColor(Colors.Grey.Lighten1)
                        .Padding(14).Text(Localization.OfficialText(notice.NoticeText));
                    column.Item().Text(Localization.T(
                        "Una vez realizada la anotación, consérvese este aviso conforme a las disposiciones del archivo parroquial."));
                    column.Item().PaddingTop(10).Text(
                        $"{parish.City}, {Localization.LongDate(DateTime.Now)}.");
                    column.Item().PaddingTop(40).AlignRight().Width(220).Column(signature =>
                    {
                        signature.Item().BorderTop(1).PaddingTop(5).AlignCenter()
                            .Text(parish.ParishPriest).SemiBold();
                        signature.Item().AlignCenter().Text(Localization.T("Párroco"));
                        signature.Item().PaddingTop(14).AlignCenter()
                            .Text(Localization.T("(Sello)")).FontSize(9);
                    });
                });
                page.Footer().AlignCenter()
                    .Text(Localization.Format(
                        "Aviso local n.º {0} · Generado sin conexión", notice.Id));
            });
        }).GeneratePdf(path);
        return path;
    }

    private static void Field(ColumnDescriptor column, string label, string value)
    {
        column.Item().Row(row =>
        {
            row.ConstantItem(110).Text(Localization.T(label) + ":").SemiBold();
            row.RelativeItem().Text(string.IsNullOrWhiteSpace(value)
                ? Localization.T("No consta")
                : Localization.T(value));
        });
    }
}
