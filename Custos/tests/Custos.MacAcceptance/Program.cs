using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using RegistroParroquial.Data;
using RegistroParroquial.Documents;
using RegistroParroquial.Services;

namespace Custos.MacAcceptance;

internal static class Program
{
    private const int RecordsPerBook = 30;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static readonly string[] FirstNames =
    [
        "Łucja", "Álvaro", "María", "Jan", "Sofía", "Mateusz", "Camila", "Bruno",
        "Teresa", "Michał", "Rosa", "Daniel", "Elena", "Gabriel", "Julia", "Tomás",
        "Katarzyna", "Pablo", "Alicja", "Diego", "Monika", "Javier", "Natalia", "Luis",
        "Ewa", "Carlos", "Zofia", "Miguel", "Helena", "Andrés"
    ];

    public static int Main(string[] args)
    {
        var outputRoot = Environment.GetEnvironmentVariable("CUSTOS_ACCEPTANCE_OUTPUT_DIR")
            ?? throw new InvalidOperationException("CUSTOS_ACCEPTANCE_OUTPUT_DIR is required.");
        Directory.CreateDirectory(outputRoot);
        var mode = args.FirstOrDefault() ?? "seed";
        return mode switch
        {
            "seed" => SeedAndTest(outputRoot),
            "import" => VerifyExcelRoundTrip(outputRoot, RequireArgument(args, 1, "Excel path")),
            "restore" => VerifyBackupRestore(outputRoot, RequireArgument(args, 1, "Backup path")),
            _ => throw new ArgumentException($"Unknown mode: {mode}")
        };
    }

    private static int SeedAndTest(string outputRoot)
    {
        var runner = new AcceptanceRunner("Główna baza 3×30");
        var stopwatch = Stopwatch.StartNew();
        Database.Initialize();
        runner.Check("Środowisko", "Wersja programu", AppInfo.Version == "0.8.0",
            $"Custos {AppInfo.Version}");
        runner.Check("Środowisko", "Procesor Apple Silicon", RuntimeInformation.ProcessArchitecture ==
            System.Runtime.InteropServices.Architecture.Arm64,
            RuntimeInformation.ProcessArchitecture.ToString());

        Database.ConfigureParish("Parroquia Ficticia San Gabriel", "Diócesis de Prueba",
            "La Paz", "La Paz", "Bolivia", "Calle Ficticia 30", "fr. Testador OFM",
            "admin", "Administrator testów", "CustosTest!2026");
        var admin = Database.Authenticate("admin", "CustosTest!2026")
            ?? throw new InvalidOperationException("Nie udało się zalogować administratora testowego.");
        Database.SetLanguage("pl");
        Localization.SetLanguage("pl");

        TestUserProfiles(runner, admin);
        Database.AddClergy("fr. Testador OFM", "Párroco", "OFM");
        Database.AddClergy("Mons. Obispo Ficticio", "Obispo", "");

        Database.AddBook("Bautismo", "B-TEST-2000", "Bautismos ficticios 2000", 2000, 2000,
            "2000-01-01", "Księga wyłącznie do testów");
        Database.AddBook("Confirmación", "C-TEST-2015", "Confirmaciones ficticias 2015", 2015,
            2015, "2015-01-01", "Księga wyłącznie do testów");
        Database.AddBook("Matrimonio", "M-TEST-2025", "Matrimonios ficticios 2025", 2025,
            2025, "2025-01-01", "Księga wyłącznie do testów");
        var baptismBook = Database.GetBooksByType("Bautismo").Single();
        var confirmationBook = Database.GetBooksByType("Confirmación").Single();
        var marriageBook = Database.GetBooksByType("Matrimonio").Single();

        var people = new List<SeedPerson>();
        var baptismIds = new List<int>();
        var confirmationIds = new List<int>();
        var marriageIds = new List<int>();

        for (var index = 1; index <= RecordsPerBook; index++)
        {
            var maternal = $"Rodzina{index:00}";
            var birthDate = new DateOnly(1988 + index % 8, index % 12 + 1, index % 27 + 1);
            var baptismDate = new DateOnly(2000, index % 12 + 1, index % 27 + 1);
            var folio = $"{(index - 1) / 5 + 1}{(index % 2 == 0 ? "v" : "")}";
            Database.AddBaptismRecord(new NewBaptismRecord(
                baptismBook.Id, index.ToString(), folio, FirstNames[index - 1], "Próba",
                "Testowy", maternal, Iso(birthDate), "La Paz", Iso(baptismDate),
                "Parroquia Ficticia San Gabriel", "Ojciec", "Testowy", $"O{index:00}",
                "Matka", "Próbna", $"M{index:00}", $"Padrino {index:00}",
                $"Madrina {index:00}", "fr. Testador OFM"), admin.Id);
            var baptism = Database.SearchRecords(maternal).Single();
            Database.ChangeRecordStatus(baptism.Id, "Aprobado", admin.Id,
                "Zatwierdzenie danych testowych");
            var person = Database.SearchPersons(maternal).Single();
            people.Add(new SeedPerson(person.Id, baptism.Id, index, maternal, birthDate,
                baptismDate, folio));
            baptismIds.Add(baptism.Id);
        }

        foreach (var person in people)
        {
            var confirmationDate = new DateOnly(2015, person.Number % 12 + 1,
                person.Number % 27 + 1);
            var id = Database.AddConfirmationRecord(new NewConfirmationRecord(
                confirmationBook.Id, person.Id, person.Number.ToString(), person.Folio,
                Iso(confirmationDate), "Catedral Ficticia", "Mons. Obispo Ficticio",
                "Świadek", "Bierzmowania", $"S{person.Number:00}",
                "Parroquia Ficticia San Gabriel", "B-TEST-2000", person.Folio,
                person.Number.ToString(), Iso(person.BaptismDate),
                "Parroquia Ficticia San Gabriel", "Dane fikcyjne"), admin.Id);
            Database.ChangeSacramentRecordStatus("Confirmación", id, "Aprobado", admin.Id,
                "Zatwierdzenie danych testowych");
            confirmationIds.Add(id);
        }

        foreach (var person in people)
        {
            var number = person.Number;
            var source = Database.GetPerson(person.Id);
            var marriageDate = new DateOnly(2025, number % 12 + 1, number % 27 + 1);
            var spouse1 = new MarriagePersonData(person.Id, source.FirstName, source.MiddleNames,
                source.PaternalSurname, source.MaternalSurname, source.BirthDate,
                source.BirthPlace, Iso(person.BaptismDate), "Parroquia Ficticia San Gabriel",
                "B-TEST-2000", person.Folio, "Soltero/a", "La Paz",
                source.FatherNames, source.MotherNames);
            var spouse2 = new MarriagePersonData(null, $"Partner{number:00}", "Fikcyjny",
                "Gość", $"Małżonek{number:00}", Iso(new DateOnly(1987 + number % 9,
                    number % 12 + 1, number % 27 + 1)), "Cochabamba", null,
                number == RecordsPerBook ? "Parroquia Externa de Prueba" : "", "", "",
                "Soltero/a", "La Paz", $"Ojciec Partnera {number:00}",
                $"Matka Partnera {number:00}");
            var id = Database.AddMarriageRecord(new NewMarriageRecord(marriageBook.Id,
                number.ToString(), person.Folio, Iso(marriageDate),
                "Parroquia Ficticia San Gabriel", spouse1, spouse2,
                $"Testigo A{number:00}", $"Testigo B{number:00}", "fr. Testador OFM",
                $"DEL-{number:00}", "Amonestaciones cumplidas", "Ninguna",
                $"EXP-{number:00}", $"RC-{number:00}", "Dane fikcyjne"), admin.Id);
            Database.ChangeSacramentRecordStatus("Matrimonio", id, "Aprobado", admin.Id,
                "Zatwierdzenie danych testowych");
            marriageIds.Add(id);
        }

        Database.AddAnnotation(baptismIds[0], "Profesión religiosa", "2026-01-10",
            "Convento Ficticio", "", "PROF-TEST-1",
            "Złożyła fikcyjne śluby zakonne wyłącznie na potrzeby testu.", admin.Id);
        Database.AddAnnotation(baptismIds[1], "Ordenación", "2026-02-15",
            "Catedral Ficticia", "", "ORD-TEST-1",
            "Przyjął fikcyjne święcenia wyłącznie na potrzeby testu.", admin.Id);

        stopwatch.Stop();
        runner.Pass("Dane", "Utworzenie 90 aktów", stopwatch.Elapsed,
            "3 księgi × 30 aktów, wszystkie zatwierdzone");
        RunFunctionalChecks(runner, people, baptismIds, confirmationIds, marriageIds, admin);

        var documentsDirectory = Path.Combine(outputRoot, "pdf");
        var excelDirectory = Path.Combine(outputRoot, "excel");
        var backupDirectory = Path.Combine(outputRoot, "backup");
        Directory.CreateDirectory(documentsDirectory);
        Directory.CreateDirectory(excelDirectory);
        Directory.CreateDirectory(backupDirectory);

        GenerateDocuments(runner, documentsDirectory, baptismIds, confirmationIds,
            marriageIds, admin);
        var excelPath = Path.Combine(excelDirectory, "Custos-test-3x30.xlsx");
        runner.Run("Excel", "Eksport 3×30", () => ExcelTransfer.Export(excelPath),
            () => $"{new FileInfo(excelPath).Length:N0} bajtów");
        var backupPath = Path.Combine(backupDirectory, "Custos-test-backup.db");
        runner.Run("Kopie bezpieczeństwa", "Utworzenie zweryfikowanej kopii",
            () => Database.CreateBackup(backupPath),
            () => $"{new FileInfo(backupPath).Length:N0} bajtów");

        runner.Save(Path.Combine(outputRoot, "primary-results.json"), new Dictionary<string, object>
        {
            ["version"] = AppInfo.Version,
            ["books"] = 3,
            ["recordsPerBook"] = RecordsPerBook,
            ["totalRecords"] = 90,
            ["database"] = Database.DatabasePath,
            ["excel"] = excelPath,
            ["backup"] = backupPath,
            ["pdfDirectory"] = documentsDirectory
        });
        return runner.HasFailures ? 1 : 0;
    }

    private static void TestUserProfiles(AcceptanceRunner runner, AuthenticatedUser admin)
    {
        runner.Run("Użytkownicy", "Tworzenie profili i role", () =>
        {
            Database.AddUser("sekretariat", "Kancelaria testowa", "Secretaría", "Sekretariat!1");
            Database.AddUser("odczyt", "Czytelnik testowy", "Consulta", "Czytelnik!2026");
            Require(Database.Authenticate("sekretariat", "Sekretariat!1")?.Role == "Secretaría",
                "Nie można zalogować profilu kancelarii.");
            Require(Database.Authenticate("odczyt", "Czytelnik!2026")?.Role == "Consulta",
                "Nie można zalogować profilu tylko do odczytu.");
        });
        var secretary = Database.GetUsers().Single(item => item.UserName == "sekretariat");
        runner.Run("Użytkownicy", "Blokowanie i ponowne aktywowanie", () =>
        {
            Database.SetUserActive(secretary.Id, false, admin.Id);
            Require(Database.Authenticate("sekretariat", "Sekretariat!1") is null,
                "Zablokowany użytkownik nadal może się zalogować.");
            Database.SetUserActive(secretary.Id, true, admin.Id);
        });
        runner.Run("Użytkownicy", "Edycja profilu i reset hasła", () =>
        {
            Database.UpdateUser(secretary.Id, "kancelaria", "Kancelaria po zmianie",
                "Secretaría", "NoweHaslo!2026", admin.Id);
            Require(Database.Authenticate("sekretariat", "Sekretariat!1") is null,
                "Stare dane logowania pozostały aktywne.");
            Require(Database.Authenticate("kancelaria", "NoweHaslo!2026") is not null,
                "Nowe dane logowania nie działają.");
        });
        var reader = Database.GetUsers().Single(item => item.UserName == "odczyt");
        runner.Run("Użytkownicy", "Bezpieczne usuwanie profilu", () =>
        {
            Database.DeleteUser(reader.Id, admin.Id);
            Require(Database.Authenticate("odczyt", "Czytelnik!2026") is null,
                "Usunięty profil nadal może się zalogować.");
            Require(Database.GetUsers().All(item => item.Id != reader.Id),
                "Usunięty profil nadal jest widoczny.");
        });
    }

    private static void RunFunctionalChecks(AcceptanceRunner runner,
        IReadOnlyList<SeedPerson> people, IReadOnlyList<int> baptismIds,
        IReadOnlyList<int> confirmationIds, IReadOnlyList<int> marriageIds,
        AuthenticatedUser admin)
    {
        var dashboard = Database.GetDashboard();
        runner.Check("Dane", "Liczebność ksiąg", dashboard.Books == 3,
            $"księgi={dashboard.Books}");
        runner.Check("Dane", "Po 30 aktów w każdej księdze",
            dashboard.Records == 30 && dashboard.Confirmations == 30 && dashboard.Marriages == 30,
            $"chrzty={dashboard.Records}, bierzmowania={dashboard.Confirmations}, małżeństwa={dashboard.Marriages}");
        runner.Check("Dane", "Powiązane osoby", dashboard.Persons == 60,
            $"osoby={dashboard.Persons}");
        runner.Check("Adnotacje", "Automatyczne i ręczne adnotacje", dashboard.Annotations == 62,
            $"adnotacje={dashboard.Annotations}; oczekiwano 60 automatycznych i 2 ręcznych");

        runner.Check("Wyszukiwanie", "Nazwisko - 30 wyników",
            Database.SearchRecords("Testowy").Count == 30,
            $"wyniki={Database.SearchRecords("Testowy").Count}");
        runner.Check("Wyszukiwanie", "Brak rozróżniania wielkości liter ASCII",
            Database.SearchRecords("testowy").Count == 30,
            $"wyniki={Database.SearchRecords("testowy").Count}");
        runner.Check("Wyszukiwanie", "Kod księgi",
            Database.SearchRecords("B-TEST-2000").Count == 30,
            $"wyniki={Database.SearchRecords("B-TEST-2000").Count}");
        runner.Check("Wyszukiwanie", "Dokładny polski znak",
            Database.SearchRecords("Łucja").Count == 1,
            $"wyniki={Database.SearchRecords("Łucja").Count}");
        runner.Check("Wyszukiwanie", "Polskie litery bez rozróżniania wielkości",
            Database.SearchRecords("łucja").Count == 1,
            $"wyniki={Database.SearchRecords("łucja").Count}");
        runner.Check("Wyszukiwanie", "Wyszukiwanie bez znaków diakrytycznych",
            Database.SearchRecords("Lucja").Count == 1,
            $"wyniki={Database.SearchRecords("Lucja").Count}");
        runner.Check("Wyszukiwanie", "Bierzmowanie po nazwisku",
            Database.SearchSacramentRecords("Confirmación", "Rodzina17").Count == 1,
            $"wyniki={Database.SearchSacramentRecords("Confirmación", "Rodzina17").Count}");
        runner.Check("Wyszukiwanie", "Małżeństwo po drugim małżonku",
            Database.SearchSacramentRecords("Matrimonio", "Partner17").Count == 1,
            $"wyniki={Database.SearchSacramentRecords("Matrimonio", "Partner17").Count}");
        runner.Check("Wyszukiwanie", "Brak wyników dla fikcyjnego zapytania",
            Database.SearchRecords("NIE-ISTNIEJE-XYZ").Count == 0,
            $"wyniki={Database.SearchRecords("NIE-ISTNIEJE-XYZ").Count}");

        var timings = new List<double>();
        for (var iteration = 0; iteration < 60; iteration++)
        {
            var watch = Stopwatch.StartNew();
            _ = Database.SearchRecords("Testowy");
            _ = Database.SearchSacramentRecords("Confirmación", "Rodzina17");
            _ = Database.SearchSacramentRecords("Matrimonio", "Partner17");
            watch.Stop();
            timings.Add(watch.Elapsed.TotalMilliseconds);
        }
        timings.Sort();
        var p95 = timings[(int)Math.Floor((timings.Count - 1) * 0.95)];
        runner.Check("Wydajność", "Pakiet trzech wyszukiwań - p95 poniżej 250 ms", p95 < 250,
            $"p95={p95:F2} ms, średnio={timings.Average():F2} ms");

        var baptism = Database.GetBaptismRecord(baptismIds[0]);
        var confirmation = Database.GetConfirmation(confirmationIds[0]);
        var marriage = Database.GetMarriage(marriageIds[0]);
        runner.Check("Podgląd", "Odczyt szczegółów chrztu",
            baptism.FullName.Contains("Łucja") && baptism.Status == "Aprobado",
            baptism.FullName);
        runner.Check("Podgląd", "Odczyt szczegółów bierzmowania",
            confirmation.FullName.Contains("Łucja") && confirmation.Status == "Aprobado",
            confirmation.FullName);
        runner.Check("Podgląd", "Odczyt szczegółów małżeństwa",
            marriage.Spouse1.FullName.Contains("Łucja") && marriage.Status == "Aprobado",
            $"{marriage.Spouse1.FullName} / {marriage.Spouse2.FullName}");
        runner.Check("Kartoteka osób", "Trzy sakramenty na jednej karcie",
            Database.GetPersonSacraments(people[0].Id).Count == 3,
            $"powiązania={Database.GetPersonSacraments(people[0].Id).Count}");
        runner.Check("Historia", "Historia utworzenia i zatwierdzenia",
            Database.GetSacramentAudit("Bautismo", baptismIds[0]).Count >= 2,
            $"zdarzenia={Database.GetSacramentAudit("Bautismo", baptismIds[0]).Count}");

        runner.Check("Indeksy", "Indeks chrztów", Database.GetBookIndex(
            Database.GetBooksByType("Bautismo").Single().Id, "Bautismo").Count == 30,
            "30 pozycji");
        runner.Check("Indeksy", "Indeks bierzmowań", Database.GetBookIndex(
            Database.GetBooksByType("Confirmación").Single().Id, "Confirmación").Count == 30,
            "30 pozycji");
        runner.Check("Indeksy", "Indeks małżeństw", Database.GetBookIndex(
            Database.GetBooksByType("Matrimonio").Single().Id, "Matrimonio").Count == 30,
            "30 pozycji");

        var stats = Database.GetYearStatistics();
        runner.Check("Statystyki", "30 chrztów w 2000 roku",
            stats.Single(item => item.Year == 2000).Baptisms == 30, "wynik=30");
        runner.Check("Statystyki", "30 bierzmowań w 2015 roku",
            stats.Single(item => item.Year == 2015).Confirmations == 30, "wynik=30");
        runner.Check("Statystyki", "30 małżeństw w 2025 roku",
            stats.Single(item => item.Year == 2025).Marriages == 30, "wynik=30");

        runner.Run("Księgi", "Zamknięcie i ponowne otwarcie księgi", () =>
        {
            var book = Database.GetBooksByType("Bautismo").Single();
            Database.SetBookClosed(book.Id, true, "2026-07-31", admin.Id);
            Require(Database.GetBooksByType("Bautismo").Single().IsClosed,
                "Księga nie została zamknięta.");
            Database.SetBookClosed(book.Id, false, "2026-07-31", admin.Id);
            Require(!Database.GetBooksByType("Bautismo").Single().IsClosed,
                "Księga nie została ponownie otwarta.");
        });

        runner.Run("Walidacja", "Odrzucenie powtórzonego numeru aktu", () =>
        {
            var book = Database.GetBooksByType("Bautismo").Single();
            var duplicateRejected = false;
            try
            {
                Database.AddBaptismRecord(new NewBaptismRecord(book.Id, "1", "99",
                    "Duplikat", "", "Testowy", "Powtórzony", "1990-01-01", "La Paz",
                    "2000-01-01", "La Paz", "", "", "", "", "", "", "", "",
                    "fr. Testador OFM"), admin.Id);
            }
            catch (Exception)
            {
                duplicateRejected = true;
            }
            Require(duplicateRejected, "Program zaakceptował powtórzony numer w tej samej księdze.");
        });

        var notice = Database.GetExternalNotices().Single();
        runner.Check("Zawiadomienia", "Zawiadomienie do parafii zewnętrznej",
            notice.Status == "Pendiente", notice.DestinationParish);
        Database.CompleteExternalNotice(notice.Id);
        runner.Check("Kontrola danych", "Brak aktywnych problemów po uporządkowaniu danych",
            Database.GetDataQualityIssues().All(issue => issue.Count == 0),
            string.Join("; ", Database.GetDataQualityIssues().Select(issue => $"{issue.Title}={issue.Count}")));
    }

    private static void GenerateDocuments(AcceptanceRunner runner, string outputDirectory,
        IReadOnlyList<int> baptismIds, IReadOnlyList<int> confirmationIds,
        IReadOnlyList<int> marriageIds, AuthenticatedUser admin)
    {
        var parish = Database.GetParish();
        var stressDirectory = Path.Combine(outputDirectory, "stress-90");
        var languagesDirectory = Path.Combine(outputDirectory, "languages");
        Directory.CreateDirectory(stressDirectory);
        Directory.CreateDirectory(languagesDirectory);
        var watch = Stopwatch.StartNew();
        Localization.SetLanguage("pl");
        for (var index = 0; index < RecordsPerBook; index++)
        {
            var baptism = Database.GetBaptismRecord(baptismIds[index]);
            CopyPdf(BaptismCertificatePdf.Generate(baptism, parish, true, false),
                Path.Combine(stressDirectory, $"Bautismo-{index + 1:00}.pdf"));
            Database.RecordCertificate(baptism.Id, "Certificación completa", true,
                parish.ParishPriest, admin.Id, "Test automatyczny", 1, "0");

            var confirmation = Database.GetConfirmation(confirmationIds[index]);
            CopyPdf(SacramentCertificatePdf.Generate(confirmation, parish),
                Path.Combine(stressDirectory, $"Confirmacion-{index + 1:00}.pdf"));
            Database.RecordIssuedDocument("Confirmación", confirmation.Id,
                confirmation.PersonId, "Certificación completa", "Test automatyczny", 1,
                "0", parish.ParishPriest, admin.Id);

            var marriage = Database.GetMarriage(marriageIds[index]);
            CopyPdf(SacramentCertificatePdf.Generate(marriage, parish),
                Path.Combine(stressDirectory, $"Matrimonio-{index + 1:00}.pdf"));
            Database.RecordIssuedDocument("Matrimonio", marriage.Id,
                marriage.Spouse1.PersonId, "Certificación completa", "Test automatyczny", 1,
                "0", parish.ParishPriest, admin.Id);
        }
        watch.Stop();
        runner.Check("PDF", "Generowanie 90 certyfikatów", Directory.GetFiles(
                stressDirectory, "*.pdf").Length == 90,
            $"pliki={Directory.GetFiles(stressDirectory, "*.pdf").Length}, czas={watch.Elapsed.TotalSeconds:F2} s");
        runner.Check("Dokumenty", "Rejestr 90 wydanych dokumentów",
            Database.GetIssuedDocuments().Count == 90,
            $"wpisy={Database.GetIssuedDocuments().Count}");

        var sample = Database.GetBaptismRecord(baptismIds[0]);
        foreach (var language in new[] { "pl", "es", "en", "fr" })
        {
            Localization.SetLanguage(language);
            CopyPdf(BaptismCertificatePdf.Generate(sample, parish, false, true),
                Path.Combine(languagesDirectory, $"Bautismo-breve-{language}.pdf"));
        }
        Localization.SetLanguage("pl");
        var notice = Database.GetExternalNotices().Single();
        CopyPdf(SacramentalNoticePdf.Generate(notice, parish),
            Path.Combine(outputDirectory, "Aviso-parroquia-externa.pdf"));
        runner.Check("PDF", "Dokumenty w czterech językach i zawiadomienie",
            Directory.GetFiles(languagesDirectory, "*.pdf").Length == 4 &&
            File.Exists(Path.Combine(outputDirectory, "Aviso-parroquia-externa.pdf")),
            "PL, ES, EN, FR + zawiadomienie");
    }

    private static int VerifyExcelRoundTrip(string outputRoot, string excelPath)
    {
        var runner = new AcceptanceRunner("Ponowny import Excela");
        Database.Initialize();
        Database.ConfigureParish("Parroquia Import Test", "Diócesis de Prueba", "La Paz",
            "La Paz", "Bolivia", "Calle Import", "fr. Importador OFM", "admin",
            "Administrator importu", "ImportTest!2026");
        var admin = Database.Authenticate("admin", "ImportTest!2026")!;
        runner.Run("Excel", "Odczyt wyeksportowanego skoroszytu", () =>
        {
            var preview = ExcelTransfer.ReadAllForImport(excelPath);
            Require(preview.Errors.Count == 0,
                $"Podgląd importu zwrócił błędy: {string.Join(" | ", preview.Errors.Take(3))}");
            Require(preview.Baptisms.Count == 30 && preview.Confirmations.Count == 30 &&
                    preview.Marriages.Count == 30,
                $"Nieprawidłowe liczby: {preview.Baptisms.Count}/{preview.Confirmations.Count}/{preview.Marriages.Count}");
            Database.ImportExcelRows(preview.Baptisms, admin.Id);
            Database.ImportConfirmationRows(preview.Confirmations, admin.Id);
            Database.ImportMarriageRows(preview.Marriages, admin.Id);
        });
        var dashboard = Database.GetDashboard();
        runner.Check("Excel", "Odtworzenie 3 ksiąg po 30 aktów",
            dashboard.Books == 3 && dashboard.Records == 30 && dashboard.Confirmations == 30 &&
            dashboard.Marriages == 30,
            $"księgi={dashboard.Books}, akty={dashboard.Records}/{dashboard.Confirmations}/{dashboard.Marriages}");
        runner.Check("Excel", "Powiązania osób po imporcie", dashboard.Persons == 60,
            $"osoby={dashboard.Persons}");
        runner.Save(Path.Combine(outputRoot, "excel-roundtrip-results.json"),
            new Dictionary<string, object> { ["excel"] = excelPath });
        return runner.HasFailures ? 1 : 0;
    }

    private static int VerifyBackupRestore(string outputRoot, string backupPath)
    {
        var runner = new AcceptanceRunner("Odtworzenie kopii bazy");
        Database.Initialize();
        runner.Run("Kopie bezpieczeństwa", "Odtworzenie do pustego środowiska",
            () => Database.RestoreBackup(backupPath));
        var dashboard = Database.GetDashboard();
        runner.Check("Kopie bezpieczeństwa", "Kompletność odtworzonych danych",
            dashboard.Books == 3 && dashboard.Records == 30 && dashboard.Confirmations == 30 &&
            dashboard.Marriages == 30 && dashboard.Persons == 60,
            $"księgi={dashboard.Books}, osoby={dashboard.Persons}, akty={dashboard.Records}/{dashboard.Confirmations}/{dashboard.Marriages}");
        runner.Check("Kopie bezpieczeństwa", "Logowanie po odtworzeniu",
            Database.Authenticate("admin", "CustosTest!2026") is not null,
            "konto administratora zachowane");
        runner.Save(Path.Combine(outputRoot, "backup-restore-results.json"),
            new Dictionary<string, object> { ["backup"] = backupPath });
        return runner.HasFailures ? 1 : 0;
    }

    private static string RequireArgument(IReadOnlyList<string> args, int index, string name) =>
        args.Count > index ? args[index] : throw new ArgumentException($"Missing {name}.");

    private static string Iso(DateOnly value) => value.ToString("yyyy-MM-dd");

    private static void CopyPdf(string source, string destination)
    {
        File.Copy(source, destination, true);
        if (new FileInfo(destination).Length < 1_000)
            throw new InvalidOperationException($"PDF is unexpectedly small: {destination}");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed record SeedPerson(int Id, int BaptismId, int Number, string MaternalSurname,
        DateOnly BirthDate, DateOnly BaptismDate, string Folio);
}

internal sealed class AcceptanceRunner(string suite)
{
    private readonly List<AcceptanceResult> _results = [];
    public bool HasFailures => _results.Any(item => item.Status == "FAIL");

    public void Run(string category, string name, Action action, Func<string>? details = null)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            action();
            watch.Stop();
            Pass(category, name, watch.Elapsed, details?.Invoke() ?? "OK");
        }
        catch (Exception ex)
        {
            watch.Stop();
            _results.Add(new AcceptanceResult(category, name, "FAIL",
                watch.Elapsed.TotalMilliseconds, ex.Message));
        }
    }

    public void Check(string category, string name, bool condition, string details)
    {
        _results.Add(new AcceptanceResult(category, name, condition ? "PASS" : "FAIL", 0,
            details));
    }

    public void Pass(string category, string name, TimeSpan duration, string details)
    {
        _results.Add(new AcceptanceResult(category, name, "PASS", duration.TotalMilliseconds,
            details));
    }

    public void Save(string path, IReadOnlyDictionary<string, object> metadata)
    {
        var payload = new AcceptanceReport(suite, DateTimeOffset.Now, metadata, _results,
            _results.Count(item => item.Status == "PASS"),
            _results.Count(item => item.Status == "FAIL"));
        File.WriteAllText(path, JsonSerializer.Serialize(payload,
            new JsonSerializerOptions { WriteIndented = true }));
        foreach (var result in _results)
            Console.WriteLine($"{result.Status}|{result.Category}|{result.Name}|{result.Details}");
        Console.WriteLine($"SUMMARY|{payload.Passed}|{payload.Failed}|{path}");
    }
}

internal sealed record AcceptanceResult(string Category, string Name, string Status,
    double DurationMs, string Details);

internal sealed record AcceptanceReport(string Suite, DateTimeOffset ExecutedAt,
    IReadOnlyDictionary<string, object> Metadata, IReadOnlyList<AcceptanceResult> Results,
    int Passed, int Failed);
