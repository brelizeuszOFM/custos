using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using RegistroParroquial.Services;

namespace RegistroParroquial.Data;

public static partial class Database
{
    private static readonly string DataDirectory =
        Environment.GetEnvironmentVariable("REGISTRO_PARROQUIAL_DATA_DIR")
        ?? (OperatingSystem.IsMacOS()
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Library", "Application Support", "RegistroParroquial")
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "RegistroParroquial"));

    public static string DatabasePath => Path.Combine(DataDirectory, "registro-parroquial.db");

    private static string ConnectionString =>
        new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true
        }.ToString();

    public static void Initialize()
    {
        Directory.CreateDirectory(DataDirectory);
        EnsurePreUpgradeBackup();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            PRAGMA journal_mode = WAL;
            PRAGMA foreign_keys = ON;

            CREATE TABLE IF NOT EXISTS AppSettings (
                Key TEXT PRIMARY KEY,
                Value TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Parish (
                Id INTEGER PRIMARY KEY CHECK (Id = 1),
                Name TEXT NOT NULL,
                Jurisdiction TEXT NOT NULL,
                City TEXT NOT NULL,
                Department TEXT NOT NULL DEFAULT '',
                Country TEXT NOT NULL DEFAULT 'Bolivia',
                Address TEXT NOT NULL DEFAULT '',
                Phone TEXT NOT NULL DEFAULT '',
                Email TEXT NOT NULL DEFAULT '',
                ParishPriest TEXT NOT NULL,
                PaperSize TEXT NOT NULL DEFAULT 'Letter',
                UpdatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserName TEXT NOT NULL COLLATE NOCASE UNIQUE,
                DisplayName TEXT NOT NULL,
                PasswordHash TEXT NOT NULL,
                PasswordSalt TEXT NOT NULL,
                Role TEXT NOT NULL CHECK (Role IN ('Administrador','Secretaría','Consulta')),
                IsActive INTEGER NOT NULL DEFAULT 1,
                IsDeleted INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Persons (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FirstName TEXT NOT NULL,
                MiddleNames TEXT NOT NULL DEFAULT '',
                PaternalSurname TEXT NOT NULL,
                MaternalSurname TEXT NOT NULL DEFAULT '',
                Sex TEXT NOT NULL DEFAULT '',
                BirthDate TEXT,
                BirthPlace TEXT NOT NULL DEFAULT '',
                FatherNames TEXT NOT NULL DEFAULT '',
                FatherPaternalSurname TEXT NOT NULL DEFAULT '',
                FatherMaternalSurname TEXT NOT NULL DEFAULT '',
                MotherNames TEXT NOT NULL DEFAULT '',
                MotherPaternalSurname TEXT NOT NULL DEFAULT '',
                MotherMaternalSurname TEXT NOT NULL DEFAULT '',
                Notes TEXT NOT NULL DEFAULT '',
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Books (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Code TEXT NOT NULL COLLATE NOCASE UNIQUE,
                DisplayCode TEXT NOT NULL DEFAULT '',
                SacramentType TEXT NOT NULL DEFAULT 'Bautismo',
                Title TEXT NOT NULL DEFAULT '',
                StartYear INTEGER,
                EndYear INTEGER,
                OpenedDate TEXT,
                ClosedDate TEXT,
                LastEntryNumber TEXT NOT NULL DEFAULT '',
                IsClosed INTEGER NOT NULL DEFAULT 0,
                Notes TEXT NOT NULL DEFAULT '',
                CreatedAt TEXT NOT NULL,
                UNIQUE(SacramentType, DisplayCode)
            );

            CREATE TABLE IF NOT EXISTS BaptismRecords (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BookId INTEGER NOT NULL REFERENCES Books(Id),
                PersonId INTEGER REFERENCES Persons(Id),
                EntryNumber TEXT NOT NULL COLLATE NOCASE,
                Folio TEXT NOT NULL DEFAULT '',
                FirstName TEXT NOT NULL,
                MiddleNames TEXT NOT NULL DEFAULT '',
                PaternalSurname TEXT NOT NULL,
                MaternalSurname TEXT NOT NULL DEFAULT '',
                Sex TEXT NOT NULL DEFAULT '',
                BirthDate TEXT,
                BirthPlace TEXT NOT NULL DEFAULT '',
                BaptismDate TEXT,
                BaptismPlace TEXT NOT NULL DEFAULT '',
                FatherNames TEXT NOT NULL DEFAULT '',
                FatherPaternalSurname TEXT NOT NULL DEFAULT '',
                FatherMaternalSurname TEXT NOT NULL DEFAULT '',
                MotherNames TEXT NOT NULL DEFAULT '',
                MotherPaternalSurname TEXT NOT NULL DEFAULT '',
                MotherMaternalSurname TEXT NOT NULL DEFAULT '',
                GodfatherNames TEXT NOT NULL DEFAULT '',
                GodfatherPaternalSurname TEXT NOT NULL DEFAULT '',
                GodfatherMaternalSurname TEXT NOT NULL DEFAULT '',
                GodmotherNames TEXT NOT NULL DEFAULT '',
                GodmotherPaternalSurname TEXT NOT NULL DEFAULT '',
                GodmotherMaternalSurname TEXT NOT NULL DEFAULT '',
                Minister TEXT NOT NULL DEFAULT '',
                Status TEXT NOT NULL DEFAULT 'Borrador',
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL,
                UNIQUE(BookId, EntryNumber)
            );

            CREATE TABLE IF NOT EXISTS ConfirmationRecords (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BookId INTEGER NOT NULL REFERENCES Books(Id),
                PersonId INTEGER NOT NULL REFERENCES Persons(Id),
                EntryNumber TEXT NOT NULL COLLATE NOCASE,
                Folio TEXT NOT NULL DEFAULT '',
                ConfirmationDate TEXT,
                ConfirmationPlace TEXT NOT NULL DEFAULT '',
                Minister TEXT NOT NULL DEFAULT '',
                SponsorNames TEXT NOT NULL DEFAULT '',
                SponsorPaternalSurname TEXT NOT NULL DEFAULT '',
                SponsorMaternalSurname TEXT NOT NULL DEFAULT '',
                BaptismParish TEXT NOT NULL DEFAULT '',
                BaptismBook TEXT NOT NULL DEFAULT '',
                BaptismFolio TEXT NOT NULL DEFAULT '',
                BaptismEntryNumber TEXT NOT NULL DEFAULT '',
                BaptismDate TEXT,
                PreparationParish TEXT NOT NULL DEFAULT '',
                Notes TEXT NOT NULL DEFAULT '',
                Status TEXT NOT NULL DEFAULT 'Borrador',
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL,
                UNIQUE(BookId, EntryNumber)
            );

            CREATE TABLE IF NOT EXISTS MarriageRecords (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BookId INTEGER NOT NULL REFERENCES Books(Id),
                Spouse1PersonId INTEGER REFERENCES Persons(Id),
                Spouse2PersonId INTEGER REFERENCES Persons(Id),
                EntryNumber TEXT NOT NULL COLLATE NOCASE,
                Folio TEXT NOT NULL DEFAULT '',
                MarriageDate TEXT,
                MarriagePlace TEXT NOT NULL DEFAULT '',
                Spouse1FirstName TEXT NOT NULL,
                Spouse1MiddleNames TEXT NOT NULL DEFAULT '',
                Spouse1PaternalSurname TEXT NOT NULL,
                Spouse1MaternalSurname TEXT NOT NULL DEFAULT '',
                Spouse1BirthDate TEXT,
                Spouse1BirthPlace TEXT NOT NULL DEFAULT '',
                Spouse1BaptismDate TEXT,
                Spouse1BaptismParish TEXT NOT NULL DEFAULT '',
                Spouse1BaptismBook TEXT NOT NULL DEFAULT '',
                Spouse1BaptismFolio TEXT NOT NULL DEFAULT '',
                Spouse1CivilStatus TEXT NOT NULL DEFAULT '',
                Spouse1Domicile TEXT NOT NULL DEFAULT '',
                Spouse1Father TEXT NOT NULL DEFAULT '',
                Spouse1Mother TEXT NOT NULL DEFAULT '',
                Spouse2FirstName TEXT NOT NULL,
                Spouse2MiddleNames TEXT NOT NULL DEFAULT '',
                Spouse2PaternalSurname TEXT NOT NULL,
                Spouse2MaternalSurname TEXT NOT NULL DEFAULT '',
                Spouse2BirthDate TEXT,
                Spouse2BirthPlace TEXT NOT NULL DEFAULT '',
                Spouse2BaptismDate TEXT,
                Spouse2BaptismParish TEXT NOT NULL DEFAULT '',
                Spouse2BaptismBook TEXT NOT NULL DEFAULT '',
                Spouse2BaptismFolio TEXT NOT NULL DEFAULT '',
                Spouse2CivilStatus TEXT NOT NULL DEFAULT '',
                Spouse2Domicile TEXT NOT NULL DEFAULT '',
                Spouse2Father TEXT NOT NULL DEFAULT '',
                Spouse2Mother TEXT NOT NULL DEFAULT '',
                Witness1 TEXT NOT NULL DEFAULT '',
                Witness2 TEXT NOT NULL DEFAULT '',
                Minister TEXT NOT NULL DEFAULT '',
                CanonicalDelegation TEXT NOT NULL DEFAULT '',
                BannsOrLicense TEXT NOT NULL DEFAULT '',
                Dispensations TEXT NOT NULL DEFAULT '',
                MarriagePreparationFile TEXT NOT NULL DEFAULT '',
                CivilRegistryReference TEXT NOT NULL DEFAULT '',
                Notes TEXT NOT NULL DEFAULT '',
                Status TEXT NOT NULL DEFAULT 'Borrador',
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL,
                UNIQUE(BookId, EntryNumber)
            );

            CREATE TABLE IF NOT EXISTS LinkedAnnotations (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BaptismRecordId INTEGER NOT NULL REFERENCES BaptismRecords(Id),
                SourceType TEXT NOT NULL,
                SourceRecordId INTEGER NOT NULL,
                Type TEXT NOT NULL,
                EventDate TEXT,
                Institution TEXT NOT NULL DEFAULT '',
                OfficialText TEXT NOT NULL,
                CreatedAt TEXT NOT NULL,
                UNIQUE(BaptismRecordId, SourceType, SourceRecordId)
            );

            CREATE TABLE IF NOT EXISTS ExternalNotices (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SacramentType TEXT NOT NULL,
                RecordId INTEGER NOT NULL,
                PersonId INTEGER REFERENCES Persons(Id),
                DestinationParish TEXT NOT NULL,
                NoticeText TEXT NOT NULL,
                Status TEXT NOT NULL DEFAULT 'Pendiente',
                CreatedAt TEXT NOT NULL,
                CompletedAt TEXT
            );

            CREATE TABLE IF NOT EXISTS IssuedDocuments (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SacramentType TEXT NOT NULL,
                RecordId INTEGER NOT NULL,
                PersonId INTEGER REFERENCES Persons(Id),
                DocumentType TEXT NOT NULL,
                Purpose TEXT NOT NULL DEFAULT '',
                Copies INTEGER NOT NULL DEFAULT 1,
                Amount TEXT NOT NULL DEFAULT '',
                IssuingPriest TEXT NOT NULL DEFAULT '',
                IssuedByUserId INTEGER REFERENCES Users(Id),
                Status TEXT NOT NULL DEFAULT 'Emitido',
                IssuedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Annotations (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BaptismRecordId INTEGER NOT NULL REFERENCES BaptismRecords(Id),
                Type TEXT NOT NULL CHECK (Type IN ('Matrimonio','Profesión religiosa','Ordenación')),
                EventDate TEXT,
                Institution TEXT NOT NULL DEFAULT '',
                SpouseName TEXT NOT NULL DEFAULT '',
                DocumentReference TEXT NOT NULL DEFAULT '',
                OfficialText TEXT NOT NULL,
                CreatedByUserId INTEGER REFERENCES Users(Id),
                CreatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS AuditLog (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER REFERENCES Users(Id),
                EntityType TEXT NOT NULL,
                EntityId INTEGER NOT NULL,
                Action TEXT NOT NULL,
                Changes TEXT NOT NULL DEFAULT '',
                Reason TEXT NOT NULL DEFAULT '',
                CreatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Clergy (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                DisplayName TEXT NOT NULL,
                Function TEXT NOT NULL DEFAULT '',
                ReligiousOrder TEXT NOT NULL DEFAULT '',
                IsActive INTEGER NOT NULL DEFAULT 1,
                CreatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS CertificateHistory (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BaptismRecordId INTEGER NOT NULL REFERENCES BaptismRecords(Id),
                CertificateType TEXT NOT NULL,
                IncludedAnnotations INTEGER NOT NULL DEFAULT 1,
                IssuedByUserId INTEGER REFERENCES Users(Id),
                IssuingPriest TEXT NOT NULL,
                IssuedAt TEXT NOT NULL
            );
            """;
        command.ExecuteNonQuery();
        MigrateExtendedSchema(connection);
    }

    public static bool IsConfigured()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM Parish WHERE Id = 1);";
        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
    }

    public static string GetLanguage()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Value FROM AppSettings WHERE Key='Language';";
        var value = command.ExecuteScalar()?.ToString();
        return value is "pl" or "en" or "es" or "fr" ? value : "es";
    }

    public static void SetLanguage(string language)
    {
        if (language is not ("pl" or "en" or "es" or "fr"))
            throw new ArgumentException("Idioma no permitido.");
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO AppSettings(Key, Value) VALUES('Language', $language)
            ON CONFLICT(Key) DO UPDATE SET Value=excluded.Value;
            """;
        command.Parameters.AddWithValue("$language", language);
        command.ExecuteNonQuery();
    }

    public static void ConfigureParish(
        string name,
        string jurisdiction,
        string city,
        string department,
        string country,
        string address,
        string priest,
        string userName,
        string displayName,
        string password)
    {
        if (IsConfigured())
            throw new InvalidOperationException("La parroquia ya está configurada.");
        if (password.Length < 8)
            throw new ArgumentException("La contraseña debe tener al menos 8 caracteres.");

        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, 210_000, HashAlgorithmName.SHA256, 32);

        using var connection = Open();
        using var transaction = connection.BeginTransaction();

        using (var parish = connection.CreateCommand())
        {
            parish.Transaction = transaction;
            parish.CommandText =
                """
                INSERT INTO Parish
                    (Id, Name, Jurisdiction, City, Department, Country, Address,
                     ParishPriest, PaperSize, UpdatedAt)
                VALUES
                    (1, $name, $jurisdiction, $city, $department, $country, $address,
                     $priest, 'Letter', $now);
                """;
            parish.Parameters.AddWithValue("$name", name.Trim());
            parish.Parameters.AddWithValue("$jurisdiction", jurisdiction.Trim());
            parish.Parameters.AddWithValue("$city", city.Trim());
            parish.Parameters.AddWithValue("$department", department.Trim());
            parish.Parameters.AddWithValue("$country", country.Trim());
            parish.Parameters.AddWithValue("$address", address.Trim());
            parish.Parameters.AddWithValue("$priest", priest.Trim());
            parish.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
            parish.ExecuteNonQuery();
        }

        using (var user = connection.CreateCommand())
        {
            user.Transaction = transaction;
            user.CommandText =
                """
                INSERT INTO Users
                    (UserName, DisplayName, PasswordHash, PasswordSalt, Role, CreatedAt)
                VALUES
                    ($userName, $displayName, $hash, $salt, 'Administrador', $now);
                """;
            user.Parameters.AddWithValue("$userName", userName.Trim());
            user.Parameters.AddWithValue("$displayName", displayName.Trim());
            user.Parameters.AddWithValue("$hash", Convert.ToBase64String(hash));
            user.Parameters.AddWithValue("$salt", Convert.ToBase64String(salt));
            user.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
            user.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public static ParishSummary GetParish()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT Name, Jurisdiction, City, ParishPriest FROM Parish WHERE Id = 1;";
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            throw new InvalidOperationException("No se encontró la configuración parroquial.");
        return new ParishSummary(
            reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3));
    }

    public static AuthenticatedUser? Authenticate(string userName, string password)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id, DisplayName, PasswordHash, PasswordSalt, Role
            FROM Users
            WHERE UserName = $userName COLLATE NOCASE
              AND IsActive = 1 AND IsDeleted = 0;
            """;
        command.Parameters.AddWithValue("$userName", userName.Trim());
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;

        var expectedHash = Convert.FromBase64String(reader.GetString(2));
        var salt = Convert.FromBase64String(reader.GetString(3));
        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, 210_000, HashAlgorithmName.SHA256, expectedHash.Length);
        if (!CryptographicOperations.FixedTimeEquals(expectedHash, actualHash)) return null;
        return new AuthenticatedUser(reader.GetInt32(0), reader.GetString(1), reader.GetString(4));
    }

    public static DashboardSummary GetDashboard()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                (SELECT COUNT(*) FROM Books),
                (SELECT COUNT(*) FROM BaptismRecords),
                (SELECT COUNT(*) FROM Annotations) + (SELECT COUNT(*) FROM LinkedAnnotations),
                (SELECT COUNT(*) FROM Persons),
                (SELECT COUNT(*) FROM ConfirmationRecords),
                (SELECT COUNT(*) FROM MarriageRecords);
            """;
        using var reader = command.ExecuteReader();
        reader.Read();
        return new DashboardSummary(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2),
            reader.GetInt32(3), reader.GetInt32(4), reader.GetInt32(5));
    }

    public static IReadOnlyList<BookRow> GetBooks()
        => GetBooksByType("Bautismo");

    public static void AddBook(string code, string title, int? startYear, int? endYear)
        => AddBook("Bautismo", code, title, startYear, endYear);

    public static void AddBaptismRecord(NewBaptismRecord record, int userId)
    {
        ValidateEntry(record.BookId, record.EntryNumber, "Bautismo");
        if (string.IsNullOrWhiteSpace(record.EntryNumber))
            throw new ArgumentException("Indique el número de partida.");
        if (string.IsNullOrWhiteSpace(record.FirstName))
            throw new ArgumentException("Indique el primer nombre.");
        if (string.IsNullOrWhiteSpace(record.PaternalSurname))
            throw new ArgumentException("Indique el apellido paterno.");
        var birthDate = NormalizeDate(record.BirthDate, "fecha de nacimiento");
        var baptismDate = NormalizeDate(record.BaptismDate, "fecha de Bautismo");

        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        var personId = CreateOrFindPerson(connection, transaction, new PersonEditorData(
            0, record.FirstName, record.MiddleNames, record.PaternalSurname,
            record.MaternalSurname, "", birthDate, record.BirthPlace,
            record.FatherNames, record.FatherPaternalSurname, record.FatherMaternalSurname,
            record.MotherNames, record.MotherPaternalSurname, record.MotherMaternalSurname, ""));
        long id;
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText =
                """
                INSERT INTO BaptismRecords (
                    BookId, PersonId, EntryNumber, Folio, FirstName, MiddleNames,
                    PaternalSurname, MaternalSurname, BirthDate, BirthPlace,
                    BaptismDate, BaptismPlace, FatherNames, FatherPaternalSurname,
                    FatherMaternalSurname, MotherNames, MotherPaternalSurname,
                    MotherMaternalSurname, GodfatherNames, GodmotherNames, Minister,
                    Status, CreatedAt, UpdatedAt)
                VALUES (
                    $book, $person, $number, $folio, $first, $middle, $paternal, $maternal,
                    $birthDate, $birthPlace, $baptismDate, $baptismPlace,
                    $fatherNames, $fatherPaternal, $fatherMaternal, $motherNames,
                    $motherPaternal, $motherMaternal, $godfather, $godmother,
                    $minister, 'Borrador', $now, $now);
                SELECT last_insert_rowid();
                """;
            command.Parameters.AddWithValue("$book", record.BookId);
            command.Parameters.AddWithValue("$person", personId);
            command.Parameters.AddWithValue("$number", record.EntryNumber.Trim());
            command.Parameters.AddWithValue("$folio", record.Folio.Trim());
            command.Parameters.AddWithValue("$first", record.FirstName.Trim());
            command.Parameters.AddWithValue("$middle", record.MiddleNames.Trim());
            command.Parameters.AddWithValue("$paternal", record.PaternalSurname.Trim());
            command.Parameters.AddWithValue("$maternal", record.MaternalSurname.Trim());
            command.Parameters.AddWithValue("$birthDate", (object?)birthDate ?? DBNull.Value);
            command.Parameters.AddWithValue("$birthPlace", record.BirthPlace.Trim());
            command.Parameters.AddWithValue("$baptismDate", (object?)baptismDate ?? DBNull.Value);
            command.Parameters.AddWithValue("$baptismPlace", record.BaptismPlace.Trim());
            command.Parameters.AddWithValue("$fatherNames", record.FatherNames.Trim());
            command.Parameters.AddWithValue("$fatherPaternal", record.FatherPaternalSurname.Trim());
            command.Parameters.AddWithValue("$fatherMaternal", record.FatherMaternalSurname.Trim());
            command.Parameters.AddWithValue("$motherNames", record.MotherNames.Trim());
            command.Parameters.AddWithValue("$motherPaternal", record.MotherPaternalSurname.Trim());
            command.Parameters.AddWithValue("$motherMaternal", record.MotherMaternalSurname.Trim());
            command.Parameters.AddWithValue("$godfather", record.GodfatherName.Trim());
            command.Parameters.AddWithValue("$godmother", record.GodmotherName.Trim());
            command.Parameters.AddWithValue("$minister", record.Minister.Trim());
            command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
            id = Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        using (var audit = connection.CreateCommand())
        {
            audit.Transaction = transaction;
            audit.CommandText =
                """
                INSERT INTO AuditLog (UserId, EntityType, EntityId, Action, Changes, CreatedAt)
                VALUES ($user, 'BaptismRecord', $id, 'Created', 'Borrador creado', $now);
                """;
            audit.Parameters.AddWithValue("$user", userId);
            audit.Parameters.AddWithValue("$id", id);
            audit.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
            audit.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    public static IReadOnlyList<RecordSearchRow> SearchRecords(string query)
    {
        var rows = new List<RecordSearchRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT r.Id, COALESCE(NULLIF(b.DisplayCode,''),b.Code), r.Folio, r.EntryNumber,
                   trim(r.FirstName || ' ' || r.MiddleNames || ' ' ||
                        r.PaternalSurname || ' ' || r.MaternalSurname),
                   r.BirthDate, r.BaptismDate, r.Status
            FROM BaptismRecords r
            JOIN Books b ON b.Id = r.BookId
            WHERE $query = ''
               OR (r.FirstName || ' ' || r.MiddleNames || ' ' ||
                   r.PaternalSurname || ' ' || r.MaternalSurname) LIKE $pattern COLLATE NOCASE
               OR b.Code LIKE $pattern COLLATE NOCASE
               OR r.EntryNumber LIKE $pattern COLLATE NOCASE
            ORDER BY r.PaternalSurname, r.MaternalSurname, r.FirstName
            LIMIT 250;
            """;
        command.Parameters.AddWithValue("$query", query.Trim());
        command.Parameters.AddWithValue("$pattern", $"%{query.Trim()}%");
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(new RecordSearchRow(
                reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4),
                reader.IsDBNull(5) ? "" : reader.GetString(5),
                reader.IsDBNull(6) ? "" : reader.GetString(6),
                reader.GetString(7)));
        }
        return rows;
    }

    public static BaptismRecordDetails GetBaptismRecord(int id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT r.Id, COALESCE(NULLIF(b.DisplayCode,''),b.Code), r.Folio, r.EntryNumber,
                   trim(r.FirstName || ' ' || r.MiddleNames || ' ' ||
                        r.PaternalSurname || ' ' || r.MaternalSurname),
                   r.BirthDate, r.BirthPlace, r.BaptismDate, r.BaptismPlace,
                   trim(r.FatherNames || ' ' || r.FatherPaternalSurname || ' ' ||
                        r.FatherMaternalSurname),
                   trim(r.MotherNames || ' ' || r.MotherPaternalSurname || ' ' ||
                        r.MotherMaternalSurname),
                   trim(r.GodfatherNames || ' ' || r.GodfatherPaternalSurname || ' ' ||
                        r.GodfatherMaternalSurname),
                   trim(r.GodmotherNames || ' ' || r.GodmotherPaternalSurname || ' ' ||
                        r.GodmotherMaternalSurname),
                   r.Minister, r.Status
            FROM BaptismRecords r
            JOIN Books b ON b.Id = r.BookId
            WHERE r.Id = $id;
            """;
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            throw new InvalidOperationException("No se encontró la partida seleccionada.");
        var record = new BaptismRecordDetails(
            reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
            reader.GetString(4), reader.IsDBNull(5) ? "" : reader.GetString(5),
            reader.GetString(6), reader.IsDBNull(7) ? "" : reader.GetString(7),
            reader.GetString(8), reader.GetString(9), reader.GetString(10), reader.GetString(11),
            reader.GetString(12), reader.GetString(13), reader.GetString(14), []);
        reader.Close();

        using var annotations = connection.CreateCommand();
        annotations.CommandText =
            """
            SELECT Type, EventDate, Institution, SpouseName, DocumentReference, OfficialText,
                   CreatedAt
            FROM Annotations WHERE BaptismRecordId = $id
            UNION ALL
            SELECT Type, EventDate, Institution, '', SourceType||' #'||SourceRecordId,
                   OfficialText, CreatedAt
            FROM LinkedAnnotations WHERE BaptismRecordId = $id
            ORDER BY 7, 2;
            """;
        annotations.Parameters.AddWithValue("$id", id);
        using var annotationReader = annotations.ExecuteReader();
        while (annotationReader.Read())
        {
            record.Annotations.Add(new AnnotationDetails(
                annotationReader.GetString(0),
                annotationReader.IsDBNull(1) ? "" : annotationReader.GetString(1),
                annotationReader.GetString(2),
                annotationReader.GetString(3),
                annotationReader.GetString(4),
                annotationReader.GetString(5)));
        }
        return record;
    }

    public static void CreateBackup(string destinationPath)
    {
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ArgumentException("Seleccione un archivo para la copia de seguridad.");

        var directory = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        using var source = Open();
        using var checkpoint = source.CreateCommand();
        checkpoint.CommandText = "PRAGMA wal_checkpoint(FULL);";
        checkpoint.ExecuteNonQuery();

        var destinationConnectionString = new SqliteConnectionStringBuilder
        {
            DataSource = destinationPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true
        }.ToString();
        using var destination = new SqliteConnection(destinationConnectionString);
        destination.Open();
        source.BackupDatabase(destination);

        using var integrity = destination.CreateCommand();
        integrity.CommandText = "PRAGMA integrity_check;";
        var result = Convert.ToString(integrity.ExecuteScalar(), CultureInfo.InvariantCulture);
        if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("La copia se creó, pero no superó la verificación de integridad.");
    }

    private static SqliteConnection Open()
    {
        var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        return connection;
    }

    private static string? NormalizeDate(string? input, string field)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        if (!DateOnly.TryParseExact(input.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed))
            throw new ArgumentException(Localization.Format(
                "La {0} debe tener el formato AAAA-MM-DD.", Localization.T(field)));
        return parsed.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}

public sealed record ParishSummary(string Name, string Jurisdiction, string City, string ParishPriest);
public sealed record AuthenticatedUser(int Id, string DisplayName, string Role);
public sealed record DashboardSummary(
    int Books, int Records, int Annotations, int Persons, int Confirmations, int Marriages);
public sealed record BookRow(
    int Id, string Code, string Title, int? StartYear, int? EndYear, bool IsClosed,
    int Records, string SacramentType = "Bautismo")
{
    public string Years => StartYear is null ? "" :
        EndYear is null || EndYear == StartYear ? StartYear.ToString()! : $"{StartYear}–{EndYear}";
    public string Status => IsClosed ? "Cerrado" : "Abierto";
    public override string ToString() =>
        Localization.Format("{0}    {1}    {2}    {3} partidas    {4}",
            Code, Title, Years, Records, Localization.T(Status));
}
public sealed record RecordSearchRow(
    int Id, string Book, string Folio, string EntryNumber, string FullName,
    string BirthDate, string BaptismDate, string Status)
{
    public override string ToString() =>
        Localization.Format(
            "{0} · folio {1} · n.º {2}    {3}    Bautismo: {4}    {5}",
            Book, Folio, EntryNumber, FullName, BaptismDate, Localization.T(Status));
}

public sealed record NewBaptismRecord(
    int BookId,
    string EntryNumber,
    string Folio,
    string FirstName,
    string MiddleNames,
    string PaternalSurname,
    string MaternalSurname,
    string? BirthDate,
    string BirthPlace,
    string? BaptismDate,
    string BaptismPlace,
    string FatherNames,
    string FatherPaternalSurname,
    string FatherMaternalSurname,
    string MotherNames,
    string MotherPaternalSurname,
    string MotherMaternalSurname,
    string GodfatherName,
    string GodmotherName,
    string Minister);

public sealed record BaptismRecordDetails(
    int Id,
    string Book,
    string Folio,
    string EntryNumber,
    string FullName,
    string BirthDate,
    string BirthPlace,
    string BaptismDate,
    string BaptismPlace,
    string Father,
    string Mother,
    string Godfather,
    string Godmother,
    string Minister,
    string Status,
    List<AnnotationDetails> Annotations);

public sealed record AnnotationDetails(
    string Type,
    string EventDate,
    string Institution,
    string SpouseName,
    string DocumentReference,
    string OfficialText);
