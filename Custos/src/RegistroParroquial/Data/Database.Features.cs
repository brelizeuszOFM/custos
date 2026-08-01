using System.Globalization;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using RegistroParroquial.Services;

namespace RegistroParroquial.Data;

public static partial class Database
{
    public static RecordEditorData GetRecordEditor(int id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id, BookId, EntryNumber, Folio, FirstName, MiddleNames,
                   PaternalSurname, MaternalSurname, BirthDate, BirthPlace,
                   BaptismDate, BaptismPlace, FatherNames, FatherPaternalSurname,
                   FatherMaternalSurname, MotherNames, MotherPaternalSurname,
                   MotherMaternalSurname, GodfatherNames, GodmotherNames, Minister, Status
            FROM BaptismRecords WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) throw new InvalidOperationException("No se encontró la partida.");
        return new RecordEditorData(
            reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2), reader.GetString(3),
            reader.GetString(4), reader.GetString(5), reader.GetString(6), reader.GetString(7),
            NullableString(reader, 8), reader.GetString(9), NullableString(reader, 10),
            reader.GetString(11), reader.GetString(12), reader.GetString(13), reader.GetString(14),
            reader.GetString(15), reader.GetString(16), reader.GetString(17), reader.GetString(18),
            reader.GetString(19), reader.GetString(20), reader.GetString(21));
    }

    public static void UpdateBaptismRecord(RecordEditorData record, int userId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Indique el motivo de la modificación.");
        if (string.IsNullOrWhiteSpace(record.EntryNumber) ||
            string.IsNullOrWhiteSpace(record.FirstName) ||
            string.IsNullOrWhiteSpace(record.PaternalSurname))
            throw new ArgumentException("Número, primer nombre y apellido paterno son obligatorios.");
        var birthDate = NormalizeDate(record.BirthDate, "fecha de nacimiento");
        var baptismDate = NormalizeDate(record.BaptismDate, "fecha de Bautismo");
        var before = GetBaptismRecord(record.Id);

        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText =
                """
                UPDATE BaptismRecords SET
                    BookId=$book, EntryNumber=$number, Folio=$folio,
                    FirstName=$first, MiddleNames=$middle, PaternalSurname=$paternal,
                    MaternalSurname=$maternal, BirthDate=$birthDate, BirthPlace=$birthPlace,
                    BaptismDate=$baptismDate, BaptismPlace=$baptismPlace,
                    FatherNames=$fatherNames, FatherPaternalSurname=$fatherPaternal,
                    FatherMaternalSurname=$fatherMaternal, MotherNames=$motherNames,
                    MotherPaternalSurname=$motherPaternal, MotherMaternalSurname=$motherMaternal,
                    GodfatherNames=$godfather, GodmotherNames=$godmother, Minister=$minister,
                    UpdatedAt=$now
                WHERE Id=$id;
                """;
            command.Parameters.AddWithValue("$book", record.BookId);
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
            command.Parameters.AddWithValue("$id", record.Id);
            command.ExecuteNonQuery();
        }
        using (var syncPerson = connection.CreateCommand())
        {
            syncPerson.Transaction = transaction;
            syncPerson.CommandText =
                """
                UPDATE Persons SET
                    FirstName=$first,MiddleNames=$middle,PaternalSurname=$paternal,
                    MaternalSurname=$maternal,BirthDate=$birthDate,BirthPlace=$birthPlace,
                    FatherNames=$fatherNames,FatherPaternalSurname=$fatherPaternal,
                    FatherMaternalSurname=$fatherMaternal,MotherNames=$motherNames,
                    MotherPaternalSurname=$motherPaternal,MotherMaternalSurname=$motherMaternal,
                    UpdatedAt=$now
                WHERE Id=(SELECT PersonId FROM BaptismRecords WHERE Id=$id);
                """;
            syncPerson.Parameters.AddWithValue("$first", record.FirstName.Trim());
            syncPerson.Parameters.AddWithValue("$middle", record.MiddleNames.Trim());
            syncPerson.Parameters.AddWithValue("$paternal", record.PaternalSurname.Trim());
            syncPerson.Parameters.AddWithValue("$maternal", record.MaternalSurname.Trim());
            syncPerson.Parameters.AddWithValue("$birthDate", (object?)birthDate ?? DBNull.Value);
            syncPerson.Parameters.AddWithValue("$birthPlace", record.BirthPlace.Trim());
            syncPerson.Parameters.AddWithValue("$fatherNames", record.FatherNames.Trim());
            syncPerson.Parameters.AddWithValue("$fatherPaternal", record.FatherPaternalSurname.Trim());
            syncPerson.Parameters.AddWithValue("$fatherMaternal", record.FatherMaternalSurname.Trim());
            syncPerson.Parameters.AddWithValue("$motherNames", record.MotherNames.Trim());
            syncPerson.Parameters.AddWithValue("$motherPaternal", record.MotherPaternalSurname.Trim());
            syncPerson.Parameters.AddWithValue("$motherMaternal", record.MotherMaternalSurname.Trim());
            syncPerson.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
            syncPerson.Parameters.AddWithValue("$id", record.Id);
            syncPerson.ExecuteNonQuery();
        }
        InsertAudit(connection, transaction, userId, "BaptismRecord", record.Id, "Updated",
            $"{before.FullName} → {record.FirstName} {record.PaternalSurname}", reason);
        transaction.Commit();
    }

    public static void ChangeRecordStatus(int id, string status, int userId, string reason)
    {
        if (status is not ("Aprobado" or "Anulado"))
            throw new ArgumentException("Estado no permitido.");
        if (status == "Anulado" && string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Indique el motivo de la anulación.");
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            "UPDATE BaptismRecords SET Status=$status, UpdatedAt=$now WHERE Id=$id;";
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
        InsertAudit(connection, transaction, userId, "BaptismRecord", id, status, status, reason);
        transaction.Commit();
    }

    public static void AddAnnotation(int recordId, string type, string? eventDate,
        string institution, string spouse, string reference, string officialText, int userId)
    {
        if (type is not ("Matrimonio" or "Profesión religiosa" or "Ordenación"))
            throw new ArgumentException("Tipo de anotación no permitido.");
        if (string.IsNullOrWhiteSpace(officialText))
            throw new ArgumentException("Escriba el texto oficial de la anotación.");
        var date = NormalizeDate(eventDate, "fecha del evento");
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            INSERT INTO Annotations
                (BaptismRecordId, Type, EventDate, Institution, SpouseName,
                 DocumentReference, OfficialText, CreatedByUserId, CreatedAt)
            VALUES ($record, $type, $date, $institution, $spouse, $reference,
                    $text, $user, $now);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$record", recordId);
        command.Parameters.AddWithValue("$type", type);
        command.Parameters.AddWithValue("$date", (object?)date ?? DBNull.Value);
        command.Parameters.AddWithValue("$institution", institution.Trim());
        command.Parameters.AddWithValue("$spouse", spouse.Trim());
        command.Parameters.AddWithValue("$reference", reference.Trim());
        command.Parameters.AddWithValue("$text", officialText.Trim());
        command.Parameters.AddWithValue("$user", userId);
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        var id = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
        InsertAudit(connection, transaction, userId, "Annotation", id, "Created", type, "");
        transaction.Commit();
    }

    public static IReadOnlyList<AuditRow> GetAuditLog(int recordId)
    {
        var rows = new List<AuditRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT a.CreatedAt, COALESCE(u.DisplayName, 'Sistema'), a.Action, a.Changes, a.Reason
            FROM AuditLog a LEFT JOIN Users u ON u.Id=a.UserId
            WHERE a.EntityType='BaptismRecord' AND a.EntityId=$id
            ORDER BY a.Id DESC;
            """;
        command.Parameters.AddWithValue("$id", recordId);
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new AuditRow(reader.GetString(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4)));
        return rows;
    }

    public static ParishConfiguration GetParishConfiguration()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Name, Jurisdiction, City, Department, Country, Address, Phone, Email,
                   ParishPriest, PaperSize FROM Parish WHERE Id=1;
            """;
        using var reader = command.ExecuteReader();
        reader.Read();
        return new ParishConfiguration(Enumerable.Range(0, 10)
            .Select(index => reader.GetString(index)).ToArray());
    }

    public static void UpdateParish(ParishConfiguration parish, int userId)
    {
        if (string.IsNullOrWhiteSpace(parish.Name) || string.IsNullOrWhiteSpace(parish.Jurisdiction) ||
            string.IsNullOrWhiteSpace(parish.City) || string.IsNullOrWhiteSpace(parish.ParishPriest))
            throw new ArgumentException("Nombre, jurisdicción, ciudad y párroco son obligatorios.");
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            UPDATE Parish SET Name=$name, Jurisdiction=$jurisdiction, City=$city,
                Department=$department, Country=$country, Address=$address, Phone=$phone,
                Email=$email, ParishPriest=$priest, PaperSize='Letter', UpdatedAt=$now
            WHERE Id=1;
            """;
        command.Parameters.AddWithValue("$name", parish.Name.Trim());
        command.Parameters.AddWithValue("$jurisdiction", parish.Jurisdiction.Trim());
        command.Parameters.AddWithValue("$city", parish.City.Trim());
        command.Parameters.AddWithValue("$department", parish.Department.Trim());
        command.Parameters.AddWithValue("$country", parish.Country.Trim());
        command.Parameters.AddWithValue("$address", parish.Address.Trim());
        command.Parameters.AddWithValue("$phone", parish.Phone.Trim());
        command.Parameters.AddWithValue("$email", parish.Email.Trim());
        command.Parameters.AddWithValue("$priest", parish.ParishPriest.Trim());
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
        InsertAudit(connection, transaction, userId, "Parish", 1, "Updated", parish.Name, "");
        transaction.Commit();
    }

    public static IReadOnlyList<UserRow> GetUsers()
    {
        var rows = new List<UserRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id, UserName, DisplayName, Role, IsActive
            FROM Users
            WHERE IsDeleted=0
            ORDER BY DisplayName COLLATE NOCASE;
            """;
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new UserRow(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetBoolean(4)));
        return rows;
    }

    public static void AddUser(string userName, string displayName, string role, string password)
    {
        if (GetUsers().Count >= 5) throw new InvalidOperationException("El límite es de cinco usuarios.");
        ValidateUserProfile(userName, displayName, role, password, passwordRequired: true);
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 210_000, HashAlgorithmName.SHA256, 32);
        using var connection = Open();
        EnsureUserNameAvailable(connection, userName, null);
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO Users (UserName,DisplayName,PasswordHash,PasswordSalt,Role,CreatedAt)
            VALUES ($user,$name,$hash,$salt,$role,$now);
            """;
        command.Parameters.AddWithValue("$user", userName.Trim());
        command.Parameters.AddWithValue("$name", displayName.Trim());
        command.Parameters.AddWithValue("$hash", Convert.ToBase64String(hash));
        command.Parameters.AddWithValue("$salt", Convert.ToBase64String(salt));
        command.Parameters.AddWithValue("$role", role);
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
    }

    public static void UpdateUser(
        int id, string userName, string displayName, string role, string? newPassword,
        int actingUserId)
    {
        using var connection = Open();
        RequireAdministrator(connection, actingUserId);
        ValidateUserProfile(userName, displayName, role, newPassword ?? "", passwordRequired: false);
        EnsureUserNameAvailable(connection, userName, id);

        var current = GetManagedUser(connection, id);
        if (id == actingUserId && role != "Administrador")
            throw new InvalidOperationException("No puede quitarse a sí mismo los permisos de administrador.");
        if (current.Role == "Administrador" && current.IsActive && role != "Administrador")
            EnsureAnotherActiveAdministrator(connection, id);

        var passwordSql = "";
        string? hashText = null;
        string? saltText = null;
        if (!string.IsNullOrEmpty(newPassword))
        {
            var salt = RandomNumberGenerator.GetBytes(16);
            var hash = Rfc2898DeriveBytes.Pbkdf2(
                newPassword, salt, 210_000, HashAlgorithmName.SHA256, 32);
            passwordSql = ", PasswordHash=$hash, PasswordSalt=$salt";
            hashText = Convert.ToBase64String(hash);
            saltText = Convert.ToBase64String(salt);
        }

        using var command = connection.CreateCommand();
        command.CommandText =
            $"""
             UPDATE Users
             SET UserName=$user, DisplayName=$name, Role=$role{passwordSql}
             WHERE Id=$id AND IsDeleted=0;
             """;
        command.Parameters.AddWithValue("$user", userName.Trim());
        command.Parameters.AddWithValue("$name", displayName.Trim());
        command.Parameters.AddWithValue("$role", role);
        if (hashText is not null)
        {
            command.Parameters.AddWithValue("$hash", hashText);
            command.Parameters.AddWithValue("$salt", saltText!);
        }
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public static void SetUserActive(int id, bool active, int actingUserId)
    {
        using var connection = Open();
        RequireAdministrator(connection, actingUserId);
        if (id == actingUserId)
            throw new InvalidOperationException("No puede bloquear su propia cuenta.");
        var current = GetManagedUser(connection, id);
        if (!active && current.Role == "Administrador" && current.IsActive)
            EnsureAnotherActiveAdministrator(connection, id);
        using var command = connection.CreateCommand();
        command.CommandText =
            "UPDATE Users SET IsActive=$active WHERE Id=$id AND IsDeleted=0;";
        command.Parameters.AddWithValue("$active", active);
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public static void DeleteUser(int id, int actingUserId)
    {
        using var connection = Open();
        RequireAdministrator(connection, actingUserId);
        if (id == actingUserId)
            throw new InvalidOperationException("No puede eliminar su propia cuenta.");
        var current = GetManagedUser(connection, id);
        if (current.Role == "Administrador" && current.IsActive)
            EnsureAnotherActiveAdministrator(connection, id);

        using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE Users
            SET IsDeleted=1, IsActive=0, UserName=$deletedName
            WHERE Id=$id AND IsDeleted=0;
            """;
        command.Parameters.AddWithValue(
            "$deletedName", $"{current.UserName}.eliminado.{id}.{Guid.NewGuid():N}");
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    private static void ValidateUserProfile(
        string userName, string displayName, string role, string password,
        bool passwordRequired)
    {
        if (string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(userName))
            throw new ArgumentException("El nombre completo y el nombre de usuario son obligatorios.");
        if (role is not ("Administrador" or "Secretaría" or "Consulta"))
            throw new ArgumentException("Rol no permitido.");
        if ((passwordRequired || password.Length > 0) && password.Length < 8)
            throw new ArgumentException("La contraseña debe tener al menos 8 caracteres.");
    }

    private static void EnsureUserNameAvailable(
        SqliteConnection connection, string userName, int? excludedId)
    {
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT EXISTS(
                SELECT 1 FROM Users
                WHERE UserName=$user COLLATE NOCASE AND IsDeleted=0
                  AND ($excluded IS NULL OR Id<>$excluded)
            );
            """;
        command.Parameters.AddWithValue("$user", userName.Trim());
        command.Parameters.AddWithValue("$excluded", (object?)excludedId ?? DBNull.Value);
        if (Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) == 1)
            throw new InvalidOperationException("Ya existe un usuario con ese nombre.");
    }

    private static UserRow GetManagedUser(SqliteConnection connection, int id)
    {
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id,UserName,DisplayName,Role,IsActive
            FROM Users WHERE Id=$id AND IsDeleted=0;
            """;
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            throw new InvalidOperationException("No se encontró el perfil de usuario.");
        return new UserRow(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
            reader.GetString(3), reader.GetBoolean(4));
    }

    private static void RequireAdministrator(SqliteConnection connection, int userId)
    {
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT EXISTS(
                SELECT 1 FROM Users
                WHERE Id=$id AND Role='Administrador'
                  AND IsActive=1 AND IsDeleted=0
            );
            """;
        command.Parameters.AddWithValue("$id", userId);
        if (Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) != 1)
            throw new UnauthorizedAccessException("Solo un administrador puede gestionar usuarios.");
    }

    private static void EnsureAnotherActiveAdministrator(
        SqliteConnection connection, int excludedId)
    {
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT COUNT(*) FROM Users
            WHERE Role='Administrador' AND IsActive=1 AND IsDeleted=0 AND Id<>$id;
            """;
        command.Parameters.AddWithValue("$id", excludedId);
        if (Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) < 1)
            throw new InvalidOperationException("Debe quedar al menos un administrador activo.");
    }

    public static IReadOnlyList<ClergyRow> GetClergy()
    {
        var rows = new List<ClergyRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT Id,DisplayName,Function,ReligiousOrder,IsActive FROM Clergy ORDER BY DisplayName;";
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new ClergyRow(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetBoolean(4)));
        return rows;
    }

    public static void AddClergy(string name, string function, string religiousOrder)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Indique el nombre del sacerdote.");
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO Clergy (DisplayName,Function,ReligiousOrder,CreatedAt)
            VALUES ($name,$function,$order,$now);
            """;
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$function", function.Trim());
        command.Parameters.AddWithValue("$order", religiousOrder.Trim());
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
    }

    public static IReadOnlyList<YearStatistics> GetYearStatistics()
    {
        var years = new SortedDictionary<int, (int Baptisms, int Confirmations, int Marriages)>(
            Comparer<int>.Create((a, b) => b.CompareTo(a)));
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Year,SUM(Baptisms),SUM(Confirmations),SUM(Marriages)
            FROM (
                SELECT CAST(substr(BaptismDate,1,4) AS INTEGER) Year,
                       COUNT(*) Baptisms,0 Confirmations,0 Marriages
                FROM BaptismRecords
                WHERE BaptismDate IS NOT NULL AND Status!='Anulado'
                GROUP BY substr(BaptismDate,1,4)
                UNION ALL
                SELECT CAST(substr(ConfirmationDate,1,4) AS INTEGER),
                       0,COUNT(*),0
                FROM ConfirmationRecords
                WHERE ConfirmationDate IS NOT NULL AND Status!='Anulado'
                GROUP BY substr(ConfirmationDate,1,4)
                UNION ALL
                SELECT CAST(substr(MarriageDate,1,4) AS INTEGER),
                       0,0,COUNT(*)
                FROM MarriageRecords
                WHERE MarriageDate IS NOT NULL AND Status!='Anulado'
                GROUP BY substr(MarriageDate,1,4)
            )
            GROUP BY Year ORDER BY Year DESC;
            """;
        using var reader = command.ExecuteReader();
        while (reader.Read())
            years[reader.GetInt32(0)] = (reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3));
        return years.Select(pair => new YearStatistics(pair.Key, pair.Value.Baptisms,
            pair.Value.Confirmations, pair.Value.Marriages)).ToList();
    }

    public static IReadOnlyList<ExcelRecordRow> GetExcelRows()
    {
        var rows = new List<ExcelRecordRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT COALESCE(NULLIF(b.DisplayCode,''),b.Code),r.EntryNumber,r.Folio,
                   r.FirstName,r.MiddleNames,r.PaternalSurname,
                   r.MaternalSurname,r.BirthDate,r.BirthPlace,r.BaptismDate,r.BaptismPlace,
                   r.FatherNames,r.FatherPaternalSurname,r.FatherMaternalSurname,
                   r.MotherNames,r.MotherPaternalSurname,r.MotherMaternalSurname,
                   r.GodfatherNames,r.GodmotherNames,r.Minister,r.Status
            FROM BaptismRecords r JOIN Books b ON b.Id=r.BookId
            ORDER BY b.Code,r.Id;
            """;
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(new ExcelRecordRow(
                reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetString(4), reader.GetString(5), reader.GetString(6),
                NullableString(reader, 7), reader.GetString(8), NullableString(reader, 9),
                reader.GetString(10), reader.GetString(11), reader.GetString(12), reader.GetString(13),
                reader.GetString(14), reader.GetString(15), reader.GetString(16), reader.GetString(17),
                reader.GetString(18), reader.GetString(19), reader.GetString(20)));
        }
        return rows;
    }

    public static int ImportExcelRows(IEnumerable<ExcelRecordRow> rows, int userId)
    {
        var sourceRows = rows.ToList();
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        var count = 0;
        foreach (var row in sourceRows)
        {
            long bookId;
            using (var findBook = connection.CreateCommand())
            {
                findBook.Transaction = transaction;
                findBook.CommandText =
                    """
                    SELECT Id FROM Books
                    WHERE SacramentType='Bautismo'
                      AND COALESCE(NULLIF(DisplayCode,''),Code)=$code COLLATE NOCASE;
                    """;
                findBook.Parameters.AddWithValue("$code", row.Book.Trim());
                var existing = findBook.ExecuteScalar();
                if (existing is not null)
                {
                    bookId = Convert.ToInt64(existing, CultureInfo.InvariantCulture);
                }
                else
                {
                    using var addBook = connection.CreateCommand();
                    addBook.Transaction = transaction;
                    addBook.CommandText =
                        """
                        INSERT INTO Books
                            (Code,DisplayCode,SacramentType,Title,StartYear,EndYear,CreatedAt)
                        VALUES ($storage,$code,'Bautismo','Importado desde Excel',
                                $year,$year,$now);
                        SELECT last_insert_rowid();
                        """;
                    addBook.Parameters.AddWithValue("$storage",
                        UniqueStorageBookCode(connection, "Bautismo", row.Book.Trim()));
                    addBook.Parameters.AddWithValue("$code", row.Book.Trim());
                    addBook.Parameters.AddWithValue("$year", (object?)Year(row.BaptismDate) ?? DBNull.Value);
                    addBook.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
                    bookId = Convert.ToInt64(addBook.ExecuteScalar(), CultureInfo.InvariantCulture);
                }
            }
            var birthDate = NormalizeDate(row.BirthDate, "fecha de nacimiento");
            var baptismDate = NormalizeDate(row.BaptismDate, "fecha de Bautismo");
            var personId = CreateOrFindPerson(connection, transaction, new PersonEditorData(
                0, row.FirstName, row.MiddleNames, row.PaternalSurname, row.MaternalSurname,
                "", birthDate, row.BirthPlace, row.FatherNames, row.FatherPaternalSurname,
                row.FatherMaternalSurname, row.MotherNames, row.MotherPaternalSurname,
                row.MotherMaternalSurname, ""));
            long recordId;
            using (var insert = connection.CreateCommand())
            {
                insert.Transaction = transaction;
                insert.CommandText =
                    """
                    INSERT INTO BaptismRecords (
                        BookId,PersonId,EntryNumber,Folio,FirstName,MiddleNames,PaternalSurname,
                        MaternalSurname,BirthDate,BirthPlace,BaptismDate,BaptismPlace,
                        FatherNames,FatherPaternalSurname,FatherMaternalSurname,MotherNames,
                        MotherPaternalSurname,MotherMaternalSurname,GodfatherNames,
                        GodmotherNames,Minister,Status,CreatedAt,UpdatedAt)
                    VALUES ($book,$person,$number,$folio,$first,$middle,$paternal,$maternal,
                        $birthDate,$birthPlace,$baptismDate,$baptismPlace,$fatherNames,
                        $fatherPaternal,$fatherMaternal,$motherNames,$motherPaternal,
                        $motherMaternal,$godfather,$godmother,$minister,'Borrador',$now,$now);
                    SELECT last_insert_rowid();
                    """;
                insert.Parameters.AddWithValue("$book", bookId);
                insert.Parameters.AddWithValue("$person", personId);
                insert.Parameters.AddWithValue("$number", row.EntryNumber.Trim());
                insert.Parameters.AddWithValue("$folio", row.Folio.Trim());
                insert.Parameters.AddWithValue("$first", row.FirstName.Trim());
                insert.Parameters.AddWithValue("$middle", row.MiddleNames.Trim());
                insert.Parameters.AddWithValue("$paternal", row.PaternalSurname.Trim());
                insert.Parameters.AddWithValue("$maternal", row.MaternalSurname.Trim());
                insert.Parameters.AddWithValue("$birthDate", (object?)birthDate ?? DBNull.Value);
                insert.Parameters.AddWithValue("$birthPlace", row.BirthPlace.Trim());
                insert.Parameters.AddWithValue("$baptismDate", (object?)baptismDate ?? DBNull.Value);
                insert.Parameters.AddWithValue("$baptismPlace", row.BaptismPlace.Trim());
                insert.Parameters.AddWithValue("$fatherNames", row.FatherNames.Trim());
                insert.Parameters.AddWithValue("$fatherPaternal", row.FatherPaternalSurname.Trim());
                insert.Parameters.AddWithValue("$fatherMaternal", row.FatherMaternalSurname.Trim());
                insert.Parameters.AddWithValue("$motherNames", row.MotherNames.Trim());
                insert.Parameters.AddWithValue("$motherPaternal", row.MotherPaternalSurname.Trim());
                insert.Parameters.AddWithValue("$motherMaternal", row.MotherMaternalSurname.Trim());
                insert.Parameters.AddWithValue("$godfather", row.GodfatherName.Trim());
                insert.Parameters.AddWithValue("$godmother", row.GodmotherName.Trim());
                insert.Parameters.AddWithValue("$minister", row.Minister.Trim());
                insert.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
                recordId = Convert.ToInt64(insert.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
            InsertAudit(connection, transaction, userId, "BaptismRecord", recordId,
                "Imported", "Importado desde Excel como Borrador", "");
            count++;
        }
        transaction.Commit();
        return count;
    }

    public static void RecordCertificate(int recordId, string type, bool annotations,
        string priest, int userId, string purpose = "", int copies = 1, string amount = "")
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO CertificateHistory
                (BaptismRecordId,CertificateType,IncludedAnnotations,IssuedByUserId,
                 IssuingPriest,IssuedAt)
            VALUES ($record,$type,$annotations,$user,$priest,$now);
            """;
        command.Parameters.AddWithValue("$record", recordId);
        command.Parameters.AddWithValue("$type", type);
        command.Parameters.AddWithValue("$annotations", annotations);
        command.Parameters.AddWithValue("$user", userId);
        command.Parameters.AddWithValue("$priest", priest);
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
        int? personId;
        using (var find = connection.CreateCommand())
        {
            find.CommandText = "SELECT PersonId FROM BaptismRecords WHERE Id=$id;";
            find.Parameters.AddWithValue("$id", recordId);
            var value = find.ExecuteScalar();
            personId = value is null or DBNull ? null :
                Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }
        RecordIssuedDocument("Bautismo", recordId, personId, type, purpose, copies,
            amount, priest, userId);
    }

    public static IReadOnlyList<CertificateRow> GetCertificateHistory()
    {
        var rows = new List<CertificateRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT c.IssuedAt, trim(r.FirstName||' '||r.PaternalSurname||' '||r.MaternalSurname),
                   c.CertificateType,c.IssuingPriest,COALESCE(u.DisplayName,'Sistema')
            FROM CertificateHistory c JOIN BaptismRecords r ON r.Id=c.BaptismRecordId
            LEFT JOIN Users u ON u.Id=c.IssuedByUserId ORDER BY c.Id DESC LIMIT 200;
            """;
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new CertificateRow(reader.GetString(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4)));
        return rows;
    }

    public static string CreateAutomaticBackup()
    {
        var folder = Path.Combine(DataDirectory, "Backups");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"Custos-{DateTime.Now:yyyy-MM-dd}.db");
        CreateBackup(path);
        return path;
    }

    public static void RestoreBackup(string sourcePath)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("No se encontró la copia seleccionada.", sourcePath);
        var sourceConnectionString = new SqliteConnectionStringBuilder
        {
            DataSource = sourcePath,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString();
        using var source = new SqliteConnection(sourceConnectionString);
        source.Open();
        using (var integrity = source.CreateCommand())
        {
            integrity.CommandText = "PRAGMA integrity_check;";
            if (!string.Equals(Convert.ToString(integrity.ExecuteScalar()), "ok",
                    StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("La copia seleccionada está dañada.");
        }
        using var destination = Open();
        source.BackupDatabase(destination);
    }

    private static void InsertAudit(SqliteConnection connection, SqliteTransaction transaction,
        int userId, string entityType, long entityId, string action, string changes, string reason)
    {
        using var audit = connection.CreateCommand();
        audit.Transaction = transaction;
        audit.CommandText =
            """
            INSERT INTO AuditLog (UserId,EntityType,EntityId,Action,Changes,Reason,CreatedAt)
            VALUES ($user,$type,$id,$action,$changes,$reason,$now);
            """;
        audit.Parameters.AddWithValue("$user", userId);
        audit.Parameters.AddWithValue("$type", entityType);
        audit.Parameters.AddWithValue("$id", entityId);
        audit.Parameters.AddWithValue("$action", action);
        audit.Parameters.AddWithValue("$changes", changes);
        audit.Parameters.AddWithValue("$reason", reason);
        audit.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        audit.ExecuteNonQuery();
    }

    private static string? NullableString(SqliteDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static int? Year(string? date) =>
        DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var value) ? value.Year : null;
}

public sealed record RecordEditorData(
    int Id, int BookId, string EntryNumber, string Folio, string FirstName,
    string MiddleNames, string PaternalSurname, string MaternalSurname, string? BirthDate,
    string BirthPlace, string? BaptismDate, string BaptismPlace, string FatherNames,
    string FatherPaternalSurname, string FatherMaternalSurname, string MotherNames,
    string MotherPaternalSurname, string MotherMaternalSurname, string GodfatherName,
    string GodmotherName, string Minister, string Status);

public sealed record AuditRow(string CreatedAt, string User, string Action, string Changes, string Reason)
{
    public override string ToString() =>
        $"{CreatedAt[..Math.Min(16, CreatedAt.Length)]} · {User} · " +
        $"{Localization.T(Action)} · {Localization.T(Reason)}";
}

public sealed record ParishConfiguration(
    string Name, string Jurisdiction, string City, string Department, string Country,
    string Address, string Phone, string Email, string ParishPriest, string PaperSize)
{
    public ParishConfiguration(string[] values) : this(values[0], values[1], values[2], values[3],
        values[4], values[5], values[6], values[7], values[8], values[9]) { }
}

public sealed record UserRow(int Id, string UserName, string DisplayName, string Role, bool IsActive)
{
    public override string ToString() =>
        $"{DisplayName} · {UserName} · {Localization.T(Role)} · " +
        Localization.T(IsActive ? "Activo" : "Bloqueado");
}

public sealed record YearStatistics(int Year, int Baptisms, int? Confirmations, int? Marriages)
{
    public override string ToString() =>
        Localization.Format(
            "{0}    Bautismos: {1}    Confirmaciones: {2}    Matrimonios: {3}",
            Year, Baptisms, Confirmations ?? 0, Marriages ?? 0);
}

public sealed record ClergyRow(int Id, string DisplayName, string Function,
    string ReligiousOrder, bool IsActive)
{
    public override string ToString() =>
        $"{DisplayName} · {Function} · {ReligiousOrder} · " +
        Localization.T(IsActive ? "Activo" : "Histórico");
}

public sealed record ExcelRecordRow(
    string Book, string EntryNumber, string Folio, string FirstName, string MiddleNames,
    string PaternalSurname, string MaternalSurname, string? BirthDate, string BirthPlace,
    string? BaptismDate, string BaptismPlace, string FatherNames, string FatherPaternalSurname,
    string FatherMaternalSurname, string MotherNames, string MotherPaternalSurname,
    string MotherMaternalSurname, string GodfatherName, string GodmotherName,
    string Minister, string Status);

public sealed record CertificateRow(
    string IssuedAt, string Person, string Type, string Priest, string User)
{
    public override string ToString() =>
        $"{IssuedAt[..Math.Min(16, IssuedAt.Length)]} · {Person} · {Type} · {Priest} · {User}";
}
