using ClosedXML.Excel;
using RegistroParroquial.Data;

namespace RegistroParroquial.Services;

public static class ExcelTransfer
{
    public static readonly string[] Headers =
    [
        "Libro", "NumeroPartida", "Folio", "PrimerNombre", "OtrosNombres",
        "ApellidoPaterno", "ApellidoMaterno", "FechaNacimiento", "LugarNacimiento",
        "FechaBautismo", "LugarBautismo", "NombresPadre", "ApellidoPaternoPadre",
        "ApellidoMaternoPadre", "NombresMadre", "ApellidoPaternoMadre",
        "ApellidoMaternoMadre", "Padrino", "Madrina", "Ministro", "Estado"
    ];

    public static readonly string[] ConfirmationHeaders =
    [
        "Libro", "NumeroPartida", "Folio", "PrimerNombre", "OtrosNombres",
        "ApellidoPaterno", "ApellidoMaterno", "FechaNacimiento", "LugarNacimiento",
        "FechaConfirmacion", "LugarConfirmacion", "Ministro", "NombresPadrinoMadrina",
        "ApellidoPaternoPadrinoMadrina", "ApellidoMaternoPadrinoMadrina",
        "FechaBautismo", "ParroquiaBautismo", "LibroBautismo", "FolioBautismo",
        "NumeroBautismo", "Padre", "Madre", "ParroquiaPreparacion", "Observaciones", "Estado"
    ];

    public static readonly string[] MarriageHeaders =
    [
        "Libro", "NumeroPartida", "Folio", "FechaMatrimonio", "LugarMatrimonio",
        "PrimerNombre1", "OtrosNombres1", "ApellidoPaterno1", "ApellidoMaterno1",
        "FechaNacimiento1", "LugarNacimiento1", "FechaBautismo1",
        "ParroquiaBautismo1", "LibroBautismo1", "FolioBautismo1", "EstadoCivil1",
        "Domicilio1", "Padre1", "Madre1",
        "PrimerNombre2", "OtrosNombres2", "ApellidoPaterno2", "ApellidoMaterno2",
        "FechaNacimiento2",
        "LugarNacimiento2", "FechaBautismo2", "ParroquiaBautismo2", "LibroBautismo2",
        "FolioBautismo2", "EstadoCivil2", "Domicilio2", "Padre2", "Madre2",
        "Testigo1", "Testigo2", "Ministro", "DelegacionCanonica", "AmonestacionesLicencia",
        "Dispensas", "ExpedienteMatrimonial", "ReferenciaCivil", "Observaciones", "Estado"
    ];

    public static void CreateTemplate(string path)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Bautismos");
        WriteHeader(sheet);
        sheet.Cell(2, 1).Value = "Libro 1";
        sheet.Cell(2, 2).Value = "1";
        sheet.Cell(2, 4).Value = "Ejemplo";
        sheet.Cell(2, 6).Value = "Apellido";
        sheet.Cell(2, 8).Value = new DateTime(2000, 1, 15);
        sheet.Cell(2, 10).Value = new DateTime(2000, 2, 20);
        sheet.Cell(2, 21).Value = "Borrador";
        FormatWorkbook(sheet, 2);
        WriteSimpleSheet(workbook.Worksheets.Add("Confirmaciones"), ConfirmationHeaders,
            Array.Empty<string[]>());
        WriteSimpleSheet(workbook.Worksheets.Add("Matrimonios"), MarriageHeaders,
            Array.Empty<string[]>());
        var instructions = workbook.Worksheets.Add("Instrucciones");
        instructions.Cell("A1").Value = "Plantilla de importación - Custos";
        instructions.Cell("A1").Style.Font.Bold = true;
        instructions.Cell("A1").Style.Font.FontSize = 16;
        instructions.Cell("A3").Value =
            "No cambie los nombres de las columnas. Una persona ocupa una fila. Fechas: AAAA-MM-DD.";
        instructions.Cell("A4").Value =
            "Libro, NumeroPartida, PrimerNombre y ApellidoPaterno son obligatorios.";
        instructions.Column(1).Width = 100;
        workbook.SaveAs(path);
    }

    public static void Export(string path)
    {
        var rows = Database.GetExcelRows();
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Bautismos");
        WriteHeader(sheet);
        var rowNumber = 2;
        foreach (var row in rows)
        {
            var values = ToValues(row);
            for (var column = 0; column < values.Length; column++)
            {
                var cell = sheet.Cell(rowNumber, column + 1);
                if (values[column] is DateTime date)
                {
                    cell.Value = date;
                    cell.Style.DateFormat.Format = "yyyy-mm-dd";
                }
                else
                {
                    cell.Value = Convert.ToString(values[column]) ?? "";
                }
            }
            rowNumber++;
        }
        FormatWorkbook(sheet, Math.Max(2, rowNumber - 1));
        WriteSimpleSheet(workbook.Worksheets.Add("Confirmaciones"), ConfirmationHeaders,
            Database.GetConfirmationExcelRows().Select(item => item.Values));
        WriteSimpleSheet(workbook.Worksheets.Add("Matrimonios"), MarriageHeaders,
            Database.GetMarriageExcelRows().Select(item => item.Values));
        var books = workbook.Worksheets.Add("Libros");
        books.Cell("A1").Value = "Tipo";
        books.Cell("B1").Value = "Código";
        books.Cell("C1").Value = "Título";
        books.Cell("D1").Value = "Años";
        books.Cell("E1").Value = "Partidas";
        books.Range("A1:E1").Style.Fill.BackgroundColor = XLColor.FromHtml("#6B2737");
        books.Range("A1:E1").Style.Font.FontColor = XLColor.White;
        books.Range("A1:E1").Style.Font.Bold = true;
        var bookRow = 2;
        foreach (var type in new[] { "Bautismo", "Confirmación", "Matrimonio" })
        {
            foreach (var book in Database.GetBooksByType(type))
            {
                books.Cell(bookRow, 1).Value = type;
                books.Cell(bookRow, 2).Value = book.Code;
                books.Cell(bookRow, 3).Value = book.Title;
                books.Cell(bookRow, 4).Value = book.Years;
                books.Cell(bookRow, 5).Value = book.Records;
                bookRow++;
            }
        }
        books.SheetView.FreezeRows(1);
        books.Columns().AdjustToContents(5, 45);
        workbook.SaveAs(path);
    }

    public static ExcelImportPreview ReadForImport(string path, bool checkExisting = true)
    {
        using var workbook = new XLWorkbook(path);
        var sheet = workbook.Worksheets.FirstOrDefault(worksheet =>
            string.Equals(worksheet.Name, "Bautismos", StringComparison.OrdinalIgnoreCase))
            ?? workbook.Worksheets.First();
        var actualHeaders = Enumerable.Range(1, Headers.Length)
            .Select(column => sheet.Cell(1, column).GetString().Trim()).ToArray();
        var missing = Headers.Where(header =>
            !actualHeaders.Contains(header, StringComparer.OrdinalIgnoreCase)).ToList();
        if (missing.Count > 0)
            return new ExcelImportPreview([], [Localization.Format(
                "Faltan columnas: {0}", string.Join(", ", missing))]);

        var map = actualHeaders.Select((header, index) => (header, index: index + 1))
            .ToDictionary(item => item.header, item => item.index, StringComparer.OrdinalIgnoreCase);
        var rows = new List<ExcelRecordRow>();
        var errors = new List<string>();
        var existingKeys = checkExisting
            ? Database.GetExcelRows()
                .Select(row => $"{row.Book.Trim().ToUpperInvariant()}|{row.EntryNumber.Trim().ToUpperInvariant()}")
                .ToHashSet()
            : [];
        var fileKeys = new HashSet<string>();
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
        for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
        {
            if (sheet.Row(rowNumber).IsEmpty()) continue;
            string Text(string header) => sheet.Cell(rowNumber, map[header]).GetFormattedString().Trim();
            var book = Text("Libro");
            var entry = Text("NumeroPartida");
            var first = Text("PrimerNombre");
            var paternal = Text("ApellidoPaterno");
            if (new[] { book, entry, first, paternal }.Any(string.IsNullOrWhiteSpace))
            {
                errors.Add(Localization.Format(
                    "Fila {0}: faltan datos obligatorios.", rowNumber));
                continue;
            }
            var key = $"{book.ToUpperInvariant()}|{entry.ToUpperInvariant()}";
            if (existingKeys.Contains(key))
            {
                errors.Add(Localization.Format(
                    "Fila {0}: la partida {1} / {2} ya existe.",
                    rowNumber, book, entry));
                continue;
            }
            if (!fileKeys.Add(key))
            {
                errors.Add(Localization.Format(
                    "Fila {0}: partida duplicada en el archivo ({1} / {2}).",
                    rowNumber, book, entry));
                continue;
            }
            var birthDate = Date(sheet.Cell(rowNumber, map["FechaNacimiento"]), rowNumber,
                "FechaNacimiento", errors);
            var baptismDate = Date(sheet.Cell(rowNumber, map["FechaBautismo"]), rowNumber,
                "FechaBautismo", errors);
            rows.Add(new ExcelRecordRow(
                book, entry, Text("Folio"), first, Text("OtrosNombres"), paternal,
                Text("ApellidoMaterno"), birthDate, Text("LugarNacimiento"), baptismDate,
                Text("LugarBautismo"), Text("NombresPadre"), Text("ApellidoPaternoPadre"),
                Text("ApellidoMaternoPadre"), Text("NombresMadre"), Text("ApellidoPaternoMadre"),
                Text("ApellidoMaternoMadre"), Text("Padrino"), Text("Madrina"),
                Text("Ministro"), Text("Estado")));
        }
        return new ExcelImportPreview(rows, errors);
    }

    public static FullExcelImportPreview ReadAllForImport(string path)
    {
        var baptism = ReadForImport(path);
        using var workbook = new XLWorkbook(path);
        var errors = baptism.Errors.ToList();
        var confirmations = ReadConfirmations(workbook, errors);
        var marriages = ReadMarriages(workbook, errors);
        return new FullExcelImportPreview(baptism.Rows, confirmations, marriages, errors);
    }

    private static IReadOnlyList<ConfirmationImportRow> ReadConfirmations(
        XLWorkbook workbook, List<string> errors)
    {
        var sheet = workbook.Worksheets.FirstOrDefault(worksheet =>
            string.Equals(worksheet.Name, "Confirmaciones", StringComparison.OrdinalIgnoreCase));
        if (sheet is null) return [];
        var map = HeaderMap(sheet, ConfirmationHeaders, "Confirmaciones", errors);
        if (map is null) return [];
        var rows = new List<ConfirmationImportRow>();
        var existing = Database.GetConfirmationExcelRows()
            .Select(item => $"{item.Values[0].ToUpperInvariant()}|{item.Values[1].ToUpperInvariant()}")
            .ToHashSet();
        var fileKeys = new HashSet<string>();
        var last = sheet.LastRowUsed()?.RowNumber() ?? 1;
        for (var rowNumber = 2; rowNumber <= last; rowNumber++)
        {
            if (sheet.Row(rowNumber).IsEmpty()) continue;
            string Text(string header) =>
                sheet.Cell(rowNumber, map[header]).GetFormattedString().Trim();
            var book = Text("Libro");
            var entry = Text("NumeroPartida");
            var first = Text("PrimerNombre");
            var paternal = Text("ApellidoPaterno");
            if (new[] { book, entry, first, paternal }.Any(string.IsNullOrWhiteSpace))
            {
                errors.Add(Localization.Format(
                    "Confirmaciones, fila {0}: faltan datos obligatorios.", rowNumber));
                continue;
            }
            var key = $"{book.ToUpperInvariant()}|{entry.ToUpperInvariant()}";
            if (existing.Contains(key) || !fileKeys.Add(key))
            {
                errors.Add(Localization.Format(
                    "Confirmaciones, fila {0}: partida duplicada ({1} / {2}).",
                    rowNumber, book, entry));
                continue;
            }
            var birthDate = Date(sheet.Cell(rowNumber, map["FechaNacimiento"]), rowNumber,
                "FechaNacimiento (Confirmaciones)", errors);
            var confirmationDate = Date(sheet.Cell(rowNumber, map["FechaConfirmacion"]), rowNumber,
                "FechaConfirmacion", errors);
            var baptismDate = Date(sheet.Cell(rowNumber, map["FechaBautismo"]), rowNumber,
                "FechaBautismo (Confirmaciones)", errors);
            var person = new PersonEditorData(0, first, Text("OtrosNombres"), paternal,
                Text("ApellidoMaterno"), "", birthDate, Text("LugarNacimiento"),
                Text("Padre"), "", "", Text("Madre"), "", "", "");
            rows.Add(new ConfirmationImportRow(book, entry, Text("Folio"), person,
                confirmationDate, Text("LugarConfirmacion"), Text("Ministro"),
                Text("NombresPadrinoMadrina"), Text("ApellidoPaternoPadrinoMadrina"),
                Text("ApellidoMaternoPadrinoMadrina"), baptismDate,
                Text("ParroquiaBautismo"), Text("LibroBautismo"), Text("FolioBautismo"),
                Text("NumeroBautismo"), Text("ParroquiaPreparacion"), Text("Observaciones")));
        }
        return rows;
    }

    private static IReadOnlyList<MarriageImportRow> ReadMarriages(
        XLWorkbook workbook, List<string> errors)
    {
        var sheet = workbook.Worksheets.FirstOrDefault(worksheet =>
            string.Equals(worksheet.Name, "Matrimonios", StringComparison.OrdinalIgnoreCase));
        if (sheet is null) return [];
        var map = HeaderMap(sheet, MarriageHeaders, "Matrimonios", errors);
        if (map is null) return [];
        var rows = new List<MarriageImportRow>();
        var existing = Database.GetMarriageExcelRows()
            .Select(item => $"{item.Values[0].ToUpperInvariant()}|{item.Values[1].ToUpperInvariant()}")
            .ToHashSet();
        var fileKeys = new HashSet<string>();
        var last = sheet.LastRowUsed()?.RowNumber() ?? 1;
        for (var rowNumber = 2; rowNumber <= last; rowNumber++)
        {
            if (sheet.Row(rowNumber).IsEmpty()) continue;
            string Text(string header) =>
                sheet.Cell(rowNumber, map[header]).GetFormattedString().Trim();
            var required = new[]
            {
                Text("Libro"), Text("NumeroPartida"), Text("PrimerNombre1"),
                Text("ApellidoPaterno1"), Text("PrimerNombre2"), Text("ApellidoPaterno2")
            };
            if (required.Any(string.IsNullOrWhiteSpace))
            {
                errors.Add(Localization.Format(
                    "Matrimonios, fila {0}: faltan datos obligatorios.", rowNumber));
                continue;
            }
            var key = $"{required[0].ToUpperInvariant()}|{required[1].ToUpperInvariant()}";
            if (existing.Contains(key) || !fileKeys.Add(key))
            {
                errors.Add(Localization.Format(
                    "Matrimonios, fila {0}: partida duplicada ({1} / {2}).",
                    rowNumber, required[0], required[1]));
                continue;
            }
            string? ReadDate(string header) => Date(sheet.Cell(rowNumber, map[header]),
                rowNumber, $"{header} (Matrimonios)", errors);
            var spouse1 = new MarriagePersonData(null, Text("PrimerNombre1"),
                Text("OtrosNombres1"), Text("ApellidoPaterno1"), Text("ApellidoMaterno1"),
                ReadDate("FechaNacimiento1"), Text("LugarNacimiento1"),
                ReadDate("FechaBautismo1"), Text("ParroquiaBautismo1"),
                Text("LibroBautismo1"), Text("FolioBautismo1"), Text("EstadoCivil1"),
                Text("Domicilio1"), Text("Padre1"), Text("Madre1"));
            var spouse2 = new MarriagePersonData(null, Text("PrimerNombre2"),
                Text("OtrosNombres2"), Text("ApellidoPaterno2"), Text("ApellidoMaterno2"),
                ReadDate("FechaNacimiento2"), Text("LugarNacimiento2"),
                ReadDate("FechaBautismo2"), Text("ParroquiaBautismo2"),
                Text("LibroBautismo2"), Text("FolioBautismo2"), Text("EstadoCivil2"),
                Text("Domicilio2"), Text("Padre2"), Text("Madre2"));
            rows.Add(new MarriageImportRow(required[0], required[1], Text("Folio"),
                ReadDate("FechaMatrimonio"), Text("LugarMatrimonio"), spouse1, spouse2,
                Text("Testigo1"), Text("Testigo2"), Text("Ministro"),
                Text("DelegacionCanonica"), Text("AmonestacionesLicencia"),
                Text("Dispensas"), Text("ExpedienteMatrimonial"), Text("ReferenciaCivil"),
                Text("Observaciones")));
        }
        return rows;
    }

    private static Dictionary<string, int>? HeaderMap(
        IXLWorksheet sheet, IReadOnlyCollection<string> required, string sheetName,
        ICollection<string> errors)
    {
        var lastColumn = sheet.LastColumnUsed()?.ColumnNumber() ?? required.Count;
        var headers = Enumerable.Range(1, lastColumn)
            .Select(column => sheet.Cell(1, column).GetString().Trim()).ToArray();
        var missing = required.Where(header =>
            !headers.Contains(header, StringComparer.OrdinalIgnoreCase)).ToList();
        if (missing.Count > 0)
        {
            errors.Add(Localization.Format("{0}: faltan columnas: {1}",
                Localization.T(sheetName), string.Join(", ", missing)));
            return null;
        }
        return headers.Select((header, index) => (header, index: index + 1))
            .ToDictionary(item => item.header, item => item.index, StringComparer.OrdinalIgnoreCase);
    }

    private static void WriteHeader(IXLWorksheet sheet)
    {
        for (var index = 0; index < Headers.Length; index++)
            sheet.Cell(1, index + 1).Value = Headers[index];
        var range = sheet.Range(1, 1, 1, Headers.Length);
        range.Style.Fill.BackgroundColor = XLColor.FromHtml("#6B2737");
        range.Style.Font.FontColor = XLColor.White;
        range.Style.Font.Bold = true;
        range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static void WriteSimpleSheet(
        IXLWorksheet sheet, IReadOnlyList<string> headers, IEnumerable<string[]> rows)
    {
        for (var index = 0; index < headers.Count; index++)
            sheet.Cell(1, index + 1).Value = headers[index];
        var header = sheet.Range(1, 1, 1, headers.Count);
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#6B2737");
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Font.Bold = true;
        header.Style.Alignment.WrapText = true;
        var rowNumber = 2;
        foreach (var values in rows)
        {
            for (var column = 0; column < Math.Min(headers.Count, values.Length); column++)
                sheet.Cell(rowNumber, column + 1).Value = values[column];
            rowNumber++;
        }
        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents(8, 28);
        if (rowNumber > 2)
            sheet.Range(1, 1, rowNumber - 1, headers.Count)
                .CreateTable($"{sheet.Name.Replace(" ", "")}Table")
                .Theme = XLTableTheme.TableStyleMedium2;
    }

    private static void FormatWorkbook(IXLWorksheet sheet, int lastRow)
    {
        sheet.SheetView.FreezeRows(1);
        sheet.Range(1, 1, lastRow, Headers.Length).CreateTable("BautismosTable")
            .Theme = XLTableTheme.TableStyleMedium2;
        sheet.Columns().AdjustToContents(10, 24);
        var widths = new[] { 16d, 17, 10, 18, 18, 20, 20, 18, 20, 18, 20,
            18, 20, 20, 18, 20, 20, 22, 22, 22, 14 };
        for (var column = 1; column <= widths.Length; column++)
            sheet.Column(column).Width = widths[column - 1];
        sheet.Row(1).Height = 34;
        sheet.Range(1, 1, 1, Headers.Length).Style.Alignment.WrapText = true;
        sheet.Column(8).Style.DateFormat.Format = "yyyy-mm-dd";
        sheet.Column(10).Style.DateFormat.Format = "yyyy-mm-dd";
        sheet.Range(1, 1, lastRow, Headers.Length).Style.Alignment.Vertical =
            XLAlignmentVerticalValues.Center;
    }

    private static object?[] ToValues(ExcelRecordRow row) =>
    [
        row.Book, row.EntryNumber, row.Folio, row.FirstName, row.MiddleNames,
        row.PaternalSurname, row.MaternalSurname, ParseDate(row.BirthDate), row.BirthPlace,
        ParseDate(row.BaptismDate), row.BaptismPlace, row.FatherNames,
        row.FatherPaternalSurname, row.FatherMaternalSurname, row.MotherNames,
        row.MotherPaternalSurname, row.MotherMaternalSurname, row.GodfatherName,
        row.GodmotherName, row.Minister, row.Status
    ];

    private static DateTime? ParseDate(string? value) =>
        DateTime.TryParse(value, out var parsed) ? parsed : null;

    private static string? Date(IXLCell cell, int row, string field, List<string> errors)
    {
        if (cell.IsEmpty()) return null;
        if (cell.TryGetValue<DateTime>(out var date)) return date.ToString("yyyy-MM-dd");
        var text = cell.GetString().Trim();
        if (DateTime.TryParse(text, out date)) return date.ToString("yyyy-MM-dd");
        errors.Add(Localization.Format("Fila {0}: {1} no es una fecha válida.",
            row, field));
        return null;
    }
}

public sealed record ExcelImportPreview(
    IReadOnlyList<ExcelRecordRow> Rows,
    IReadOnlyList<string> Errors);

public sealed record FullExcelImportPreview(
    IReadOnlyList<ExcelRecordRow> Baptisms,
    IReadOnlyList<ConfirmationImportRow> Confirmations,
    IReadOnlyList<MarriageImportRow> Marriages,
    IReadOnlyList<string> Errors);
