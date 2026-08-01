using RegistroParroquial.Data;
using RegistroParroquial.Documents;
using RegistroParroquial.Services;

var root = Environment.GetEnvironmentVariable("REGISTRO_PARROQUIAL_DATA_DIR")
    ?? throw new InvalidOperationException("Test data directory is required.");
Directory.CreateDirectory(root);

Database.Initialize();
if (AppInfo.Name != "Custos" ||
    AppInfo.Version != "0.8.0" ||
    AppInfo.ReleaseDate != new DateOnly(2026, 7, 30) ||
    AppInfo.Author != "fr. Elizeusz K. Czwerenko OFM")
    throw new InvalidOperationException("Application information is inconsistent.");
if (Environment.GetEnvironmentVariable("REGISTRO_PARROQUIAL_DIAGNOSTIC") == "1")
{
    Console.WriteLine($"configured={Database.IsConfigured()}");
    Console.WriteLine($"parish={Database.GetParish().Name}");
    Console.WriteLine($"dashboard={Database.GetDashboard()}");
    Console.WriteLine($"baptismBooks={Database.GetBooksByType("Bautismo").Count}");
    Console.WriteLine($"confirmationBooks={Database.GetBooksByType("Confirmación").Count}");
    Console.WriteLine($"marriageBooks={Database.GetBooksByType("Matrimonio").Count}");
    Console.WriteLine($"statistics={Database.GetYearStatistics().Count}");
    Console.WriteLine($"quality={Database.GetDataQualityIssues().Count}");
    Console.WriteLine($"documents={Database.GetIssuedDocuments().Count}");
    Console.WriteLine($"notices={Database.GetExternalNotices().Count}");
    Console.WriteLine($"language={Database.GetLanguage()}");
    Console.WriteLine("DIAGNOSTIC_OK");
    return;
}
Database.ConfigureParish("Parroquia de Prueba", "Vicariato de Prueba", "La Paz",
    "La Paz", "Bolivia", "Calle 1", "P. Administrador", "admin",
    "Administrador", "segura123");
var languageExpectations = new Dictionary<string, string>
{
    ["pl"] = "Ustawienia",
    ["en"] = "Settings",
    ["es"] = "Configuración",
    ["fr"] = "Configuration"
};
foreach (var language in languageExpectations)
{
    Database.SetLanguage(language.Key);
    Localization.SetLanguage(Database.GetLanguage());
    if (Localization.T("Configuración") != language.Value)
        throw new InvalidOperationException($"Localization failed for {language.Key}.");
}
Localization.SetLanguage("pl");
var polishDynamic = new[]
{
    Localization.Format("Partida {0} — {1}", "12", "Jan Kowalski"),
    Localization.Format("{0} · Nacimiento: {1} · Sacramentos: {2}",
        "Jan Kowalski", Localization.T("No consta"), 3),
    Localization.Format("¿Desea {0} el libro {1}?",
        Localization.T("cerrar"), "B-1"),
    Localization.OfficialText(
        "Recibió el sacramento de la Confirmación el 2038-06-12 en La Paz, conferido por Mons. Obispo.")
};
if (polishDynamic.Any(text =>
        text.Contains("Partida", StringComparison.Ordinal) ||
        text.Contains("Nacimiento", StringComparison.Ordinal) ||
        text.Contains("Sacramentos", StringComparison.Ordinal) ||
        text.Contains("¿Desea", StringComparison.Ordinal) ||
        text.Contains("Recibió", StringComparison.Ordinal)))
    throw new InvalidOperationException("Dynamic Polish localization failed.");
Database.SetLanguage("es");
Localization.SetLanguage("es");
var user = Database.Authenticate("admin", "segura123")
    ?? throw new InvalidOperationException("Authentication failed.");
Database.AddUser("oficina", "Secretaría de prueba", "Secretaría", "oficina123");
var managedUser = Database.GetUsers().Single(item => item.UserName == "oficina");
Database.UpdateUser(managedUser.Id, "oficina2", "Oficina actualizada", "Consulta",
    "consulta123", user.Id);
if (Database.Authenticate("oficina", "oficina123") is not null ||
    Database.Authenticate("oficina2", "consulta123")?.Role != "Consulta")
    throw new InvalidOperationException("User profile update failed.");
Database.SetUserActive(managedUser.Id, false, user.Id);
if (Database.Authenticate("oficina2", "consulta123") is not null)
    throw new InvalidOperationException("User profile blocking failed.");
Database.SetUserActive(managedUser.Id, true, user.Id);
Database.DeleteUser(managedUser.Id, user.Id);
if (Database.GetUsers().Any(item => item.Id == managedUser.Id) ||
    Database.Authenticate("oficina2", "consulta123") is not null)
    throw new InvalidOperationException("User profile deletion failed.");
Database.AddUser("oficina2", "Perfil reutilizado", "Secretaría", "oficina456");
var reusedUser = Database.GetUsers().Single(item => item.UserName == "oficina2");
Database.DeleteUser(reusedUser.Id, user.Id);

Database.AddBook("Libro 1", "Bautismos 2025", 2025, 2025);
var book = Database.GetBooks().Single();
Database.AddBaptismRecord(new NewBaptismRecord(book.Id, "1", "2v", "María", "Elena",
    "Pérez", "Gómez", "2025-01-10", "La Paz", "2025-02-02", "La Paz",
    "Juan", "Pérez", "Rojas", "Ana", "Gómez", "Flores", "José Quispe",
    "Luisa Mamani", "P. Administrador"), user.Id);
var search = Database.SearchRecords("Pérez").Single();
var editor = Database.GetRecordEditor(search.Id);
Database.UpdateBaptismRecord(editor with { Folio = "3" }, user.Id, "Corrección de folio");
Database.AddAnnotation(search.Id, "Matrimonio", "2045-05-10", "Parroquia Central",
    "Carlos López", "M-12", "Contrajo matrimonio con Carlos López.", user.Id);
Database.ChangeRecordStatus(search.Id, "Aprobado", user.Id, "Aprobación de prueba");
var maria = Database.SearchPersons("Pérez").Single();
Database.AddBook("Confirmación", "Libro 1", "Confirmaciones 2038", 2038, 2038);
var confirmationBook = Database.GetBooksByType("Confirmación").Single();
var confirmationId = Database.AddConfirmationRecord(new NewConfirmationRecord(
    confirmationBook.Id, maria.Id, "1", "4", "2038-06-12", "La Paz",
    "Mons. Obispo", "Rosa", "Mamani", "Flores", "Parroquia de Prueba",
    "Libro 1", "3", "1", "2025-02-02", "Parroquia de Prueba", "Prueba"), user.Id);
Database.ChangeSacramentRecordStatus(
    "Confirmación", confirmationId, "Aprobado", user.Id, "Aprobación de prueba");

var spouse2Id = Database.AddPerson(new PersonEditorData(0, "Carlos", "", "López", "Rojas",
    "Masculino", "2024-03-02", "La Paz", "José", "López", "", "Marta", "Rojas", "", ""),
    user.Id);
Database.AddBook("Matrimonio", "Libro 1", "Matrimonios 2045", 2045, 2045);
var marriageBook = Database.GetBooksByType("Matrimonio").Single();
var marriageId = Database.AddMarriageRecord(new NewMarriageRecord(
    marriageBook.Id, "1", "7", "2045-05-10", "La Paz",
    new MarriagePersonData(maria.Id, "María", "Elena", "Pérez", "Gómez", "2025-01-10",
        "La Paz", "2025-02-02", "Parroquia de Prueba", "Libro 1", "3", "Soltera",
        "La Paz", "Juan Pérez Rojas", "Ana Gómez Flores"),
    new MarriagePersonData(spouse2Id, "Carlos", "", "López", "Rojas", "2024-03-02",
        "La Paz", null, "Otra parroquia", "", "", "Soltero", "La Paz",
        "José López", "Marta Rojas"),
    "Testigo Uno", "Testigo Dos", "P. Administrador", "Delegación 1", "Amonestaciones",
    "", "EXP-1", "RC-1", "Prueba"), user.Id);
Database.ChangeSacramentRecordStatus(
    "Matrimonio", marriageId, "Aprobado", user.Id, "Aprobación de prueba");
var imported = Database.ImportExcelRows(
[
    new ExcelRecordRow("Libro 2", "1", "1", "Pedro", "", "López", "Rojas",
        "2026-01-01", "La Paz", "2026-02-01", "La Paz", "", "", "", "", "",
        "", "", "", "P. Administrador", "Borrador")
], user.Id);
if (imported != 1) throw new InvalidOperationException("Excel database import failed.");

var details = Database.GetBaptismRecord(search.Id);
if (details.Annotations.Count != 3 || details.Status != "Aprobado")
    throw new InvalidOperationException("Record workflow failed.");
if (Database.GetPersonSacraments(maria.Id).Count != 3)
    throw new InvalidOperationException("Person/sacrament linking failed.");
if (Database.GetConfirmation(confirmationId).Minister != "Mons. Obispo")
    throw new InvalidOperationException("Confirmation record failed.");
if (Database.GetMarriage(marriageId).Spouse2.FullName != "Carlos López Rojas")
    throw new InvalidOperationException("Marriage record failed.");

var excel = Path.Combine(root, "export.xlsx");
ExcelTransfer.Export(excel);
var preview = ExcelTransfer.ReadForImport(excel, false);
if (preview.Rows.Count != 2 || preview.Errors.Count != 0)
    throw new InvalidOperationException("Excel verification failed.");
var fullPreview = ExcelTransfer.ReadAllForImport(excel);
if (fullPreview.Errors.Count < 2)
    throw new InvalidOperationException("Extended Excel duplicate validation failed.");

var template = Path.Combine(root, "template.xlsx");
ExcelTransfer.CreateTemplate(template);
var templatePreview = ExcelTransfer.ReadForImport(template, false);
if (templatePreview.Rows.Count != 1)
    throw new InvalidOperationException("Excel template failed.");

var pdf = BaptismCertificatePdf.Generate(details, Database.GetParish(), true, false);
if (!File.Exists(pdf) || new FileInfo(pdf).Length < 1_000)
    throw new InvalidOperationException("PDF generation failed.");
var confirmationPdf = SacramentCertificatePdf.Generate(
    Database.GetConfirmation(confirmationId), Database.GetParish());
var marriagePdf = SacramentCertificatePdf.Generate(
    Database.GetMarriage(marriageId), Database.GetParish());
var noticePdf = SacramentalNoticePdf.Generate(
    Database.GetExternalNotices().Single(), Database.GetParish());
if (new[] { confirmationPdf, marriagePdf, noticePdf }
    .Any(path => !File.Exists(path) || new FileInfo(path).Length < 1_000))
    throw new InvalidOperationException("Extended PDF generation failed.");

var backup = Path.Combine(root, "backup.db");
Database.CreateBackup(backup);
if (!File.Exists(backup)) throw new InvalidOperationException("Backup failed.");

var stats = Database.GetYearStatistics().Single(item => item.Year == 2025);
if (stats.Baptisms != 1)
    throw new InvalidOperationException("Statistics failed.");
if (Database.GetYearStatistics().Single(item => item.Year == 2038).Confirmations != 1 ||
    Database.GetYearStatistics().Single(item => item.Year == 2045).Marriages != 1)
    throw new InvalidOperationException("Extended statistics failed.");
if (Database.GetDashboard().Persons < 3)
    throw new InvalidOperationException("Dashboard failed.");

Console.WriteLine(
    $"OK|record={details.FullName}|confirmation={confirmationId}|marriage={marriageId}|" +
    $"excel={excel}|pdf={pdf}|backup={backup}");
