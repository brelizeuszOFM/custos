using System.Globalization;
using Microsoft.Data.Sqlite;
using RegistroParroquial.Services;

namespace RegistroParroquial.Data;

public static partial class Database
{
    private static void EnsurePreUpgradeBackup()
    {
        if (!File.Exists(DatabasePath)) return;
        var folder = Path.Combine(DataDirectory, "Backups");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "Antes-de-actualizar-a-v0.6.db");
        if (File.Exists(path)) return;
        CreateBackup(path);
    }

    private static void MigrateExtendedSchema(SqliteConnection connection)
    {
        AddColumnIfMissing(connection, "Users", "IsDeleted", "INTEGER NOT NULL DEFAULT 0");
        AddColumnIfMissing(connection, "Books", "DisplayCode", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Books", "SacramentType", "TEXT NOT NULL DEFAULT 'Bautismo'");
        AddColumnIfMissing(connection, "Books", "OpenedDate", "TEXT");
        AddColumnIfMissing(connection, "Books", "ClosedDate", "TEXT");
        AddColumnIfMissing(connection, "Books", "LastEntryNumber", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "BaptismRecords", "PersonId", "INTEGER REFERENCES Persons(Id)");

        using (var normalizeBooks = connection.CreateCommand())
        {
            normalizeBooks.CommandText =
                """
                UPDATE Books SET DisplayCode=Code WHERE trim(DisplayCode)='';
                UPDATE Books SET SacramentType='Bautismo' WHERE trim(SacramentType)='';
                CREATE UNIQUE INDEX IF NOT EXISTS IX_Books_Type_DisplayCode
                    ON Books(SacramentType, DisplayCode COLLATE NOCASE);
                CREATE INDEX IF NOT EXISTS IX_Persons_Name
                    ON Persons(PaternalSurname COLLATE NOCASE, MaternalSurname COLLATE NOCASE,
                               FirstName COLLATE NOCASE);
                CREATE INDEX IF NOT EXISTS IX_BaptismRecords_Person ON BaptismRecords(PersonId);
                CREATE INDEX IF NOT EXISTS IX_ConfirmationRecords_Person ON ConfirmationRecords(PersonId);
                CREATE INDEX IF NOT EXISTS IX_MarriageRecords_Spouse1 ON MarriageRecords(Spouse1PersonId);
                CREATE INDEX IF NOT EXISTS IX_MarriageRecords_Spouse2 ON MarriageRecords(Spouse2PersonId);
                """;
            normalizeBooks.ExecuteNonQuery();
        }

        var unlinked = new List<(int Id, PersonEditorData Person)>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText =
                """
                SELECT Id,FirstName,MiddleNames,PaternalSurname,MaternalSurname,Sex,
                       BirthDate,BirthPlace,FatherNames,FatherPaternalSurname,FatherMaternalSurname,
                       MotherNames,MotherPaternalSurname,MotherMaternalSurname
                FROM BaptismRecords WHERE PersonId IS NULL ORDER BY Id;
                """;
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                unlinked.Add((reader.GetInt32(0), new PersonEditorData(
                    0, reader.GetString(1), reader.GetString(2), reader.GetString(3),
                    reader.GetString(4), reader.GetString(5), NullableString(reader, 6),
                    reader.GetString(7), reader.GetString(8), reader.GetString(9),
                    reader.GetString(10), reader.GetString(11), reader.GetString(12),
                    reader.GetString(13), "")));
            }
        }

        using var transaction = connection.BeginTransaction();
        foreach (var item in unlinked)
        {
            var personId = CreatePerson(connection, transaction, item.Person);
            using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = "UPDATE BaptismRecords SET PersonId=$person WHERE Id=$id;";
            update.Parameters.AddWithValue("$person", personId);
            update.Parameters.AddWithValue("$id", item.Id);
            update.ExecuteNonQuery();
        }
        transaction.Commit();
        CleanupAutomaticBackups();
    }

    private static void AddColumnIfMissing(
        SqliteConnection connection, string table, string column, string definition)
    {
        using var check = connection.CreateCommand();
        check.CommandText = $"PRAGMA table_info(\"{table}\");";
        using var reader = check.ExecuteReader();
        while (reader.Read())
        {
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
                return;
        }
        reader.Close();
        using var alter = connection.CreateCommand();
        alter.CommandText = $"ALTER TABLE \"{table}\" ADD COLUMN \"{column}\" {definition};";
        alter.ExecuteNonQuery();
    }

    private static void CleanupAutomaticBackups()
    {
        try
        {
            var folder = Path.Combine(DataDirectory, "Backups");
            if (!Directory.Exists(folder)) return;
            var backups = Directory.GetFiles(folder, "Custos-*.db")
                .Concat(Directory.GetFiles(folder, "RegistroParroquial-*.db"));
            foreach (var path in backups
                         .OrderByDescending(File.GetLastWriteTimeUtc).Skip(30))
                File.Delete(path);
        }
        catch
        {
            // La conservación de copias no debe impedir el inicio.
        }
    }

    public static IReadOnlyList<BookRow> GetBooksByType(string sacramentType)
    {
        var type = NormalizeSacramentType(sacramentType);
        var rows = new List<BookRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        var countExpression = type switch
        {
            "Confirmación" => "(SELECT COUNT(*) FROM ConfirmationRecords r WHERE r.BookId=b.Id)",
            "Matrimonio" => "(SELECT COUNT(*) FROM MarriageRecords r WHERE r.BookId=b.Id)",
            _ => "(SELECT COUNT(*) FROM BaptismRecords r WHERE r.BookId=b.Id)"
        };
        command.CommandText =
            $"""
             SELECT b.Id, COALESCE(NULLIF(b.DisplayCode,''),b.Code), b.Title,
                    b.StartYear, b.EndYear, b.IsClosed, {countExpression}
             FROM Books b
             WHERE b.SacramentType=$type
             ORDER BY COALESCE(b.StartYear,9999), b.DisplayCode COLLATE NOCASE;
             """;
        command.Parameters.AddWithValue("$type", type);
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new BookRow(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetInt32(3),
                reader.IsDBNull(4) ? null : reader.GetInt32(4), reader.GetBoolean(5),
                reader.GetInt32(6), type));
        return rows;
    }

    public static void AddBook(string sacramentType, string code, string title,
        int? startYear, int? endYear, string? openedDate = null, string notes = "")
    {
        var type = NormalizeSacramentType(sacramentType);
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Indique el código del libro.");
        var opening = NormalizeDate(openedDate, "fecha de apertura");
        using var connection = Open();
        var storageCode = UniqueStorageBookCode(connection, type, code.Trim());
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO Books
                (Code,DisplayCode,SacramentType,Title,StartYear,EndYear,OpenedDate,Notes,CreatedAt)
            VALUES ($storage,$code,$type,$title,$start,$end,$opened,$notes,$now);
            """;
        command.Parameters.AddWithValue("$storage", storageCode);
        command.Parameters.AddWithValue("$code", code.Trim());
        command.Parameters.AddWithValue("$type", type);
        command.Parameters.AddWithValue("$title", title.Trim());
        command.Parameters.AddWithValue("$start", (object?)startYear ?? DBNull.Value);
        command.Parameters.AddWithValue("$end", (object?)endYear ?? DBNull.Value);
        command.Parameters.AddWithValue("$opened", (object?)opening ?? DBNull.Value);
        command.Parameters.AddWithValue("$notes", notes.Trim());
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
    }

    public static void SetBookClosed(int bookId, bool closed, string? date, int userId)
    {
        var normalizedDate = NormalizeDate(date, closed ? "fecha de cierre" : "fecha de apertura");
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = closed
            ? "UPDATE Books SET IsClosed=1,ClosedDate=$date WHERE Id=$id;"
            : "UPDATE Books SET IsClosed=0,ClosedDate=NULL,OpenedDate=COALESCE(OpenedDate,$date) WHERE Id=$id;";
        command.Parameters.AddWithValue("$date", (object?)normalizedDate ??
                                                 DateTime.Today.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$id", bookId);
        if (command.ExecuteNonQuery() == 0) throw new InvalidOperationException("No se encontró el libro.");
        InsertAudit(connection, transaction, userId, "Book", bookId,
            closed ? "Closed" : "Reopened", closed ? "Libro cerrado" : "Libro reabierto", "");
        transaction.Commit();
    }

    public static IReadOnlyList<string> GetBookIndex(int bookId, string sacramentType)
    {
        var type = NormalizeSacramentType(sacramentType);
        var rows = new List<string>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = type switch
        {
            "Confirmación" =>
                """
                SELECT p.PaternalSurname,p.MaternalSurname,p.FirstName,p.MiddleNames,
                       r.EntryNumber,r.Folio,r.ConfirmationDate
                FROM ConfirmationRecords r JOIN Persons p ON p.Id=r.PersonId
                WHERE r.BookId=$book AND r.Status!='Anulado'
                ORDER BY p.PaternalSurname,p.MaternalSurname,p.FirstName;
                """,
            "Matrimonio" =>
                """
                SELECT r.Spouse1PaternalSurname,r.Spouse1MaternalSurname,
                       r.Spouse1FirstName,r.Spouse1MiddleNames,r.EntryNumber,r.Folio,r.MarriageDate
                FROM MarriageRecords r
                WHERE r.BookId=$book AND r.Status!='Anulado'
                ORDER BY r.Spouse1PaternalSurname,r.Spouse1MaternalSurname,r.Spouse1FirstName;
                """,
            _ =>
                """
                SELECT r.PaternalSurname,r.MaternalSurname,r.FirstName,r.MiddleNames,
                       r.EntryNumber,r.Folio,r.BaptismDate
                FROM BaptismRecords r
                WHERE r.BookId=$book AND r.Status!='Anulado'
                ORDER BY r.PaternalSurname,r.MaternalSurname,r.FirstName;
                """
        };
        command.Parameters.AddWithValue("$book", bookId);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var name = JoinName(reader.GetString(2), reader.GetString(3),
                reader.GetString(0), reader.GetString(1));
            var date = reader.IsDBNull(6) ? Localization.T("sin fecha") : reader.GetString(6);
            rows.Add(Localization.Format("{0} · n.º {1} · folio {2} · {3}",
                name, reader.GetString(4), reader.GetString(5), date));
        }
        return rows;
    }

    public static IReadOnlyList<PersonRow> SearchPersons(string query)
    {
        var rows = new List<PersonRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT p.Id,p.FirstName,p.MiddleNames,p.PaternalSurname,p.MaternalSurname,
                   p.BirthDate,p.BirthPlace,
                   trim(p.FatherNames||' '||p.FatherPaternalSurname||' '||p.FatherMaternalSurname),
                   trim(p.MotherNames||' '||p.MotherPaternalSurname||' '||p.MotherMaternalSurname),
                   (SELECT COUNT(*) FROM BaptismRecords b WHERE b.PersonId=p.Id) +
                   (SELECT COUNT(*) FROM ConfirmationRecords c WHERE c.PersonId=p.Id) +
                   (SELECT COUNT(*) FROM MarriageRecords m
                    WHERE m.Spouse1PersonId=p.Id OR m.Spouse2PersonId=p.Id)
            FROM Persons p
            WHERE $query='' OR
                  (p.FirstName||' '||p.MiddleNames||' '||p.PaternalSurname||' '||
                   p.MaternalSurname||' '||p.FatherNames||' '||p.MotherNames)
                    LIKE $pattern COLLATE NOCASE
            ORDER BY p.PaternalSurname,p.MaternalSurname,p.FirstName
            LIMIT 500;
            """;
        command.Parameters.AddWithValue("$query", query.Trim());
        command.Parameters.AddWithValue("$pattern", $"%{query.Trim()}%");
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new PersonRow(reader.GetInt32(0),
                JoinName(reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4)),
                NullableString(reader, 5) ?? "", reader.GetString(6), reader.GetString(7),
                reader.GetString(8), reader.GetInt32(9)));
        return rows;
    }

    public static PersonEditorData GetPerson(int id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id,FirstName,MiddleNames,PaternalSurname,MaternalSurname,Sex,BirthDate,
                   BirthPlace,FatherNames,FatherPaternalSurname,FatherMaternalSurname,
                   MotherNames,MotherPaternalSurname,MotherMaternalSurname,Notes
            FROM Persons WHERE Id=$id;
            """;
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) throw new InvalidOperationException("No se encontró la persona.");
        return new PersonEditorData(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
            reader.GetString(3), reader.GetString(4), reader.GetString(5),
            NullableString(reader, 6), reader.GetString(7), reader.GetString(8),
            reader.GetString(9), reader.GetString(10), reader.GetString(11),
            reader.GetString(12), reader.GetString(13), reader.GetString(14));
    }

    public static int AddPerson(PersonEditorData person, int userId)
    {
        ValidatePerson(person);
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        var id = CreatePerson(connection, transaction, person);
        InsertAudit(connection, transaction, userId, "Person", id, "Created",
            JoinName(person.FirstName, person.MiddleNames, person.PaternalSurname, person.MaternalSurname), "");
        transaction.Commit();
        return checked((int)id);
    }

    public static void UpdatePerson(PersonEditorData person, int userId, string reason)
    {
        if (person.Id <= 0) throw new ArgumentException("Persona no válida.");
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Indique el motivo del cambio.");
        ValidatePerson(person);
        var birthDate = NormalizeDate(person.BirthDate, "fecha de nacimiento");
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            UPDATE Persons SET FirstName=$first,MiddleNames=$middle,PaternalSurname=$paternal,
                MaternalSurname=$maternal,Sex=$sex,BirthDate=$birthDate,BirthPlace=$birthPlace,
                FatherNames=$father,FatherPaternalSurname=$fatherPaternal,
                FatherMaternalSurname=$fatherMaternal,MotherNames=$mother,
                MotherPaternalSurname=$motherPaternal,MotherMaternalSurname=$motherMaternal,
                Notes=$notes,UpdatedAt=$now
            WHERE Id=$id;
            """;
        AddPersonParameters(command, person, birthDate);
        command.Parameters.AddWithValue("$id", person.Id);
        command.ExecuteNonQuery();
        InsertAudit(connection, transaction, userId, "Person", person.Id, "Updated",
            JoinName(person.FirstName, person.MiddleNames, person.PaternalSurname, person.MaternalSurname),
            reason);
        transaction.Commit();
    }

    public static IReadOnlyList<PersonRow> FindPossibleDuplicates(
        string firstName, string paternalSurname, string maternalSurname, string? birthDate)
    {
        var parts = new[] { firstName, paternalSurname, maternalSurname }
            .Where(value => !string.IsNullOrWhiteSpace(value));
        var query = string.Join(' ', parts);
        var candidates = SearchPersons(query);
        if (string.IsNullOrWhiteSpace(birthDate)) return candidates.Take(10).ToList();
        return candidates.Where(item => item.BirthDate == birthDate).Take(10).ToList();
    }

    public static IReadOnlyList<PersonSacramentRow> GetPersonSacraments(int personId)
    {
        var rows = new List<PersonSacramentRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT 'Bautismo',r.Id,COALESCE(NULLIF(b.DisplayCode,''),b.Code),r.EntryNumber,
                   r.Folio,r.BaptismDate,r.Status
            FROM BaptismRecords r JOIN Books b ON b.Id=r.BookId WHERE r.PersonId=$person
            UNION ALL
            SELECT 'Confirmación',r.Id,COALESCE(NULLIF(b.DisplayCode,''),b.Code),r.EntryNumber,
                   r.Folio,r.ConfirmationDate,r.Status
            FROM ConfirmationRecords r JOIN Books b ON b.Id=r.BookId WHERE r.PersonId=$person
            UNION ALL
            SELECT 'Matrimonio',r.Id,COALESCE(NULLIF(b.DisplayCode,''),b.Code),r.EntryNumber,
                   r.Folio,r.MarriageDate,r.Status
            FROM MarriageRecords r JOIN Books b ON b.Id=r.BookId
            WHERE r.Spouse1PersonId=$person OR r.Spouse2PersonId=$person
            ORDER BY 6;
            """;
        command.Parameters.AddWithValue("$person", personId);
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new PersonSacramentRow(reader.GetString(0), reader.GetInt32(1),
                reader.GetString(2), reader.GetString(3), reader.GetString(4),
                NullableString(reader, 5) ?? "", reader.GetString(6)));
        return rows;
    }

    public static int AddConfirmationRecord(NewConfirmationRecord record, int userId)
    {
        if (record.PersonId <= 0) throw new ArgumentException("Seleccione la persona confirmada.");
        ValidateEntry(record.BookId, record.EntryNumber, "Confirmación");
        var confirmationDate = NormalizeDate(record.ConfirmationDate, "fecha de Confirmación");
        var baptismDate = NormalizeDate(record.BaptismDate, "fecha de Bautismo");
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        long id;
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText =
                """
                INSERT INTO ConfirmationRecords
                    (BookId,PersonId,EntryNumber,Folio,ConfirmationDate,ConfirmationPlace,
                     Minister,SponsorNames,SponsorPaternalSurname,SponsorMaternalSurname,
                     BaptismParish,BaptismBook,BaptismFolio,BaptismEntryNumber,BaptismDate,
                     PreparationParish,Notes,Status,CreatedAt,UpdatedAt)
                VALUES ($book,$person,$number,$folio,$date,$place,$minister,$sponsor,
                    $sponsorPaternal,$sponsorMaternal,$baptismParish,$baptismBook,
                    $baptismFolio,$baptismEntry,$baptismDate,$preparation,$notes,
                    'Borrador',$now,$now);
                SELECT last_insert_rowid();
                """;
            command.Parameters.AddWithValue("$book", record.BookId);
            command.Parameters.AddWithValue("$person", record.PersonId);
            command.Parameters.AddWithValue("$number", record.EntryNumber.Trim());
            command.Parameters.AddWithValue("$folio", record.Folio.Trim());
            command.Parameters.AddWithValue("$date", (object?)confirmationDate ?? DBNull.Value);
            command.Parameters.AddWithValue("$place", record.ConfirmationPlace.Trim());
            command.Parameters.AddWithValue("$minister", record.Minister.Trim());
            command.Parameters.AddWithValue("$sponsor", record.SponsorNames.Trim());
            command.Parameters.AddWithValue("$sponsorPaternal", record.SponsorPaternalSurname.Trim());
            command.Parameters.AddWithValue("$sponsorMaternal", record.SponsorMaternalSurname.Trim());
            command.Parameters.AddWithValue("$baptismParish", record.BaptismParish.Trim());
            command.Parameters.AddWithValue("$baptismBook", record.BaptismBook.Trim());
            command.Parameters.AddWithValue("$baptismFolio", record.BaptismFolio.Trim());
            command.Parameters.AddWithValue("$baptismEntry", record.BaptismEntryNumber.Trim());
            command.Parameters.AddWithValue("$baptismDate", (object?)baptismDate ?? DBNull.Value);
            command.Parameters.AddWithValue("$preparation", record.PreparationParish.Trim());
            command.Parameters.AddWithValue("$notes", record.Notes.Trim());
            command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
            id = Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        AddLinkedAnnotationOrNotice(connection, transaction, record.PersonId, "Confirmación", id,
            confirmationDate, record.ConfirmationPlace, record.BaptismParish,
            $"Recibió el sacramento de la Confirmación el {ValueOrUnknown(confirmationDate)} " +
            $"en {ValueOrUnknown(record.ConfirmationPlace)}, conferido por {ValueOrUnknown(record.Minister)}.");
        InsertAudit(connection, transaction, userId, "ConfirmationRecord", id, "Created",
            "Borrador creado", "");
        transaction.Commit();
        return checked((int)id);
    }

    public static void UpdateConfirmationRecord(
        int id, NewConfirmationRecord record, int userId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Indique el motivo del cambio.");
        if (record.PersonId <= 0) throw new ArgumentException("Seleccione la persona confirmada.");
        ValidateEntryForUpdate(record.BookId, record.EntryNumber, "Confirmación");
        var confirmationDate = NormalizeDate(record.ConfirmationDate, "fecha de Confirmación");
        var baptismDate = NormalizeDate(record.BaptismDate, "fecha de Bautismo");
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText =
                """
                UPDATE ConfirmationRecords SET
                    BookId=$book,PersonId=$person,EntryNumber=$number,Folio=$folio,
                    ConfirmationDate=$date,ConfirmationPlace=$place,Minister=$minister,
                    SponsorNames=$sponsor,SponsorPaternalSurname=$sponsorPaternal,
                    SponsorMaternalSurname=$sponsorMaternal,BaptismParish=$baptismParish,
                    BaptismBook=$baptismBook,BaptismFolio=$baptismFolio,
                    BaptismEntryNumber=$baptismEntry,BaptismDate=$baptismDate,
                    PreparationParish=$preparation,Notes=$notes,UpdatedAt=$now
                WHERE Id=$id;
                """;
            command.Parameters.AddWithValue("$book", record.BookId);
            command.Parameters.AddWithValue("$person", record.PersonId);
            command.Parameters.AddWithValue("$number", record.EntryNumber.Trim());
            command.Parameters.AddWithValue("$folio", record.Folio.Trim());
            command.Parameters.AddWithValue("$date", (object?)confirmationDate ?? DBNull.Value);
            command.Parameters.AddWithValue("$place", record.ConfirmationPlace.Trim());
            command.Parameters.AddWithValue("$minister", record.Minister.Trim());
            command.Parameters.AddWithValue("$sponsor", record.SponsorNames.Trim());
            command.Parameters.AddWithValue("$sponsorPaternal", record.SponsorPaternalSurname.Trim());
            command.Parameters.AddWithValue("$sponsorMaternal", record.SponsorMaternalSurname.Trim());
            command.Parameters.AddWithValue("$baptismParish", record.BaptismParish.Trim());
            command.Parameters.AddWithValue("$baptismBook", record.BaptismBook.Trim());
            command.Parameters.AddWithValue("$baptismFolio", record.BaptismFolio.Trim());
            command.Parameters.AddWithValue("$baptismEntry", record.BaptismEntryNumber.Trim());
            command.Parameters.AddWithValue("$baptismDate", (object?)baptismDate ?? DBNull.Value);
            command.Parameters.AddWithValue("$preparation", record.PreparationParish.Trim());
            command.Parameters.AddWithValue("$notes", record.Notes.Trim());
            command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
            command.Parameters.AddWithValue("$id", id);
            command.ExecuteNonQuery();
        }
        RemoveGeneratedLinks(connection, transaction, "Confirmación", id);
        AddLinkedAnnotationOrNotice(connection, transaction, record.PersonId, "Confirmación", id,
            confirmationDate, record.ConfirmationPlace, record.BaptismParish,
            $"Recibió el sacramento de la Confirmación el {ValueOrUnknown(confirmationDate)} " +
            $"en {ValueOrUnknown(record.ConfirmationPlace)}, conferido por {ValueOrUnknown(record.Minister)}.");
        InsertAudit(connection, transaction, userId, "ConfirmationRecord", id, "Updated",
            "Partida modificada", reason);
        transaction.Commit();
    }

    public static int AddMarriageRecord(NewMarriageRecord record, int userId)
    {
        ValidateEntry(record.BookId, record.EntryNumber, "Matrimonio");
        ValidateMarriagePerson(record.Spouse1, "primer contrayente");
        ValidateMarriagePerson(record.Spouse2, "segundo contrayente");
        var marriageDate = NormalizeDate(record.MarriageDate, "fecha de Matrimonio");
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        var spouse1Id = record.Spouse1.PersonId ??
            CreateOrFindPerson(connection, transaction, record.Spouse1.ToPerson());
        var spouse2Id = record.Spouse2.PersonId ??
            CreateOrFindPerson(connection, transaction, record.Spouse2.ToPerson());
        long id;
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText =
                """
                INSERT INTO MarriageRecords (
                    BookId,Spouse1PersonId,Spouse2PersonId,EntryNumber,Folio,MarriageDate,
                    MarriagePlace,Spouse1FirstName,Spouse1MiddleNames,Spouse1PaternalSurname,
                    Spouse1MaternalSurname,Spouse1BirthDate,Spouse1BirthPlace,
                    Spouse1BaptismDate,Spouse1BaptismParish,Spouse1BaptismBook,
                    Spouse1BaptismFolio,Spouse1CivilStatus,Spouse1Domicile,Spouse1Father,
                    Spouse1Mother,Spouse2FirstName,Spouse2MiddleNames,Spouse2PaternalSurname,
                    Spouse2MaternalSurname,Spouse2BirthDate,Spouse2BirthPlace,
                    Spouse2BaptismDate,Spouse2BaptismParish,Spouse2BaptismBook,
                    Spouse2BaptismFolio,Spouse2CivilStatus,Spouse2Domicile,Spouse2Father,
                    Spouse2Mother,Witness1,Witness2,Minister,CanonicalDelegation,BannsOrLicense,
                    Dispensations,MarriagePreparationFile,CivilRegistryReference,Notes,
                    Status,CreatedAt,UpdatedAt)
                VALUES (
                    $book,$person1,$person2,$number,$folio,$date,$place,
                    $p1first,$p1middle,$p1paternal,$p1maternal,$p1birthDate,$p1birthPlace,
                    $p1baptismDate,$p1baptismParish,$p1baptismBook,$p1baptismFolio,
                    $p1civil,$p1domicile,$p1father,$p1mother,
                    $p2first,$p2middle,$p2paternal,$p2maternal,$p2birthDate,$p2birthPlace,
                    $p2baptismDate,$p2baptismParish,$p2baptismBook,$p2baptismFolio,
                    $p2civil,$p2domicile,$p2father,$p2mother,
                    $witness1,$witness2,$minister,$delegation,$banns,$dispensations,
                    $file,$civilReference,$notes,'Borrador',$now,$now);
                SELECT last_insert_rowid();
                """;
            command.Parameters.AddWithValue("$book", record.BookId);
            command.Parameters.AddWithValue("$person1", spouse1Id);
            command.Parameters.AddWithValue("$person2", spouse2Id);
            command.Parameters.AddWithValue("$number", record.EntryNumber.Trim());
            command.Parameters.AddWithValue("$folio", record.Folio.Trim());
            command.Parameters.AddWithValue("$date", (object?)marriageDate ?? DBNull.Value);
            command.Parameters.AddWithValue("$place", record.MarriagePlace.Trim());
            AddMarriagePersonParameters(command, "p1", record.Spouse1);
            AddMarriagePersonParameters(command, "p2", record.Spouse2);
            command.Parameters.AddWithValue("$witness1", record.Witness1.Trim());
            command.Parameters.AddWithValue("$witness2", record.Witness2.Trim());
            command.Parameters.AddWithValue("$minister", record.Minister.Trim());
            command.Parameters.AddWithValue("$delegation", record.CanonicalDelegation.Trim());
            command.Parameters.AddWithValue("$banns", record.BannsOrLicense.Trim());
            command.Parameters.AddWithValue("$dispensations", record.Dispensations.Trim());
            command.Parameters.AddWithValue("$file", record.MarriagePreparationFile.Trim());
            command.Parameters.AddWithValue("$civilReference", record.CivilRegistryReference.Trim());
            command.Parameters.AddWithValue("$notes", record.Notes.Trim());
            command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
            id = Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        var spouse1Name = record.Spouse1.FullName;
        var spouse2Name = record.Spouse2.FullName;
        var text1 = $"Contrajo matrimonio con {spouse2Name} el {ValueOrUnknown(marriageDate)} " +
                    $"en {ValueOrUnknown(record.MarriagePlace)}.";
        var text2 = $"Contrajo matrimonio con {spouse1Name} el {ValueOrUnknown(marriageDate)} " +
                    $"en {ValueOrUnknown(record.MarriagePlace)}.";
        AddLinkedAnnotationOrNotice(connection, transaction, spouse1Id, "Matrimonio", id,
            marriageDate, record.MarriagePlace, record.Spouse1.BaptismParish, text1);
        AddLinkedAnnotationOrNotice(connection, transaction, spouse2Id, "Matrimonio", id,
            marriageDate, record.MarriagePlace, record.Spouse2.BaptismParish, text2);
        InsertAudit(connection, transaction, userId, "MarriageRecord", id, "Created",
            "Borrador creado", "");
        transaction.Commit();
        return checked((int)id);
    }

    public static void UpdateMarriageRecord(
        int id, NewMarriageRecord record, int userId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Indique el motivo del cambio.");
        ValidateEntryForUpdate(record.BookId, record.EntryNumber, "Matrimonio");
        ValidateMarriagePerson(record.Spouse1, "primer contrayente");
        ValidateMarriagePerson(record.Spouse2, "segundo contrayente");
        var marriageDate = NormalizeDate(record.MarriageDate, "fecha de Matrimonio");
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        var spouse1Id = record.Spouse1.PersonId ??
            CreateOrFindPerson(connection, transaction, record.Spouse1.ToPerson());
        var spouse2Id = record.Spouse2.PersonId ??
            CreateOrFindPerson(connection, transaction, record.Spouse2.ToPerson());
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText =
                """
                UPDATE MarriageRecords SET
                    BookId=$book,Spouse1PersonId=$person1,Spouse2PersonId=$person2,
                    EntryNumber=$number,Folio=$folio,MarriageDate=$date,MarriagePlace=$place,
                    Spouse1FirstName=$p1first,Spouse1MiddleNames=$p1middle,
                    Spouse1PaternalSurname=$p1paternal,Spouse1MaternalSurname=$p1maternal,
                    Spouse1BirthDate=$p1birthDate,Spouse1BirthPlace=$p1birthPlace,
                    Spouse1BaptismDate=$p1baptismDate,Spouse1BaptismParish=$p1baptismParish,
                    Spouse1BaptismBook=$p1baptismBook,Spouse1BaptismFolio=$p1baptismFolio,
                    Spouse1CivilStatus=$p1civil,Spouse1Domicile=$p1domicile,
                    Spouse1Father=$p1father,Spouse1Mother=$p1mother,
                    Spouse2FirstName=$p2first,Spouse2MiddleNames=$p2middle,
                    Spouse2PaternalSurname=$p2paternal,Spouse2MaternalSurname=$p2maternal,
                    Spouse2BirthDate=$p2birthDate,Spouse2BirthPlace=$p2birthPlace,
                    Spouse2BaptismDate=$p2baptismDate,Spouse2BaptismParish=$p2baptismParish,
                    Spouse2BaptismBook=$p2baptismBook,Spouse2BaptismFolio=$p2baptismFolio,
                    Spouse2CivilStatus=$p2civil,Spouse2Domicile=$p2domicile,
                    Spouse2Father=$p2father,Spouse2Mother=$p2mother,
                    Witness1=$witness1,Witness2=$witness2,Minister=$minister,
                    CanonicalDelegation=$delegation,BannsOrLicense=$banns,
                    Dispensations=$dispensations,MarriagePreparationFile=$file,
                    CivilRegistryReference=$civilReference,Notes=$notes,UpdatedAt=$now
                WHERE Id=$id;
                """;
            command.Parameters.AddWithValue("$book", record.BookId);
            command.Parameters.AddWithValue("$person1", spouse1Id);
            command.Parameters.AddWithValue("$person2", spouse2Id);
            command.Parameters.AddWithValue("$number", record.EntryNumber.Trim());
            command.Parameters.AddWithValue("$folio", record.Folio.Trim());
            command.Parameters.AddWithValue("$date", (object?)marriageDate ?? DBNull.Value);
            command.Parameters.AddWithValue("$place", record.MarriagePlace.Trim());
            AddMarriagePersonParameters(command, "p1", record.Spouse1);
            AddMarriagePersonParameters(command, "p2", record.Spouse2);
            command.Parameters.AddWithValue("$witness1", record.Witness1.Trim());
            command.Parameters.AddWithValue("$witness2", record.Witness2.Trim());
            command.Parameters.AddWithValue("$minister", record.Minister.Trim());
            command.Parameters.AddWithValue("$delegation", record.CanonicalDelegation.Trim());
            command.Parameters.AddWithValue("$banns", record.BannsOrLicense.Trim());
            command.Parameters.AddWithValue("$dispensations", record.Dispensations.Trim());
            command.Parameters.AddWithValue("$file", record.MarriagePreparationFile.Trim());
            command.Parameters.AddWithValue("$civilReference", record.CivilRegistryReference.Trim());
            command.Parameters.AddWithValue("$notes", record.Notes.Trim());
            command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
            command.Parameters.AddWithValue("$id", id);
            command.ExecuteNonQuery();
        }
        RemoveGeneratedLinks(connection, transaction, "Matrimonio", id);
        AddLinkedAnnotationOrNotice(connection, transaction, spouse1Id, "Matrimonio", id,
            marriageDate, record.MarriagePlace, record.Spouse1.BaptismParish,
            $"Contrajo matrimonio con {record.Spouse2.FullName} el {ValueOrUnknown(marriageDate)} " +
            $"en {ValueOrUnknown(record.MarriagePlace)}.");
        AddLinkedAnnotationOrNotice(connection, transaction, spouse2Id, "Matrimonio", id,
            marriageDate, record.MarriagePlace, record.Spouse2.BaptismParish,
            $"Contrajo matrimonio con {record.Spouse1.FullName} el {ValueOrUnknown(marriageDate)} " +
            $"en {ValueOrUnknown(record.MarriagePlace)}.");
        InsertAudit(connection, transaction, userId, "MarriageRecord", id, "Updated",
            "Partida modificada", reason);
        transaction.Commit();
    }

    public static void AddConfirmationsBatch(IEnumerable<int> personIds, int bookId,
        string firstEntryNumber, string? date, string place, string minister, int userId)
    {
        if (!int.TryParse(firstEntryNumber, out var number))
            throw new ArgumentException("Para la entrada grupal el primer número debe ser entero.");
        foreach (var personId in personIds.Distinct())
        {
            AddConfirmationRecord(new NewConfirmationRecord(bookId, personId, number.ToString(),
                "", date, place, minister, "", "", "", "", "", "", "", null, "", ""), userId);
            number++;
        }
    }

    public static IReadOnlyList<SacramentSearchRow> SearchSacramentRecords(
        string sacramentType, string query)
    {
        var type = NormalizeSacramentType(sacramentType);
        if (type == "Bautismo")
            return SearchRecords(query).Select(row => new SacramentSearchRow(
                "Bautismo", row.Id, row.Book, row.Folio, row.EntryNumber, row.FullName,
                row.BaptismDate, row.Status)).ToList();

        var rows = new List<SacramentSearchRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        if (type == "Confirmación")
        {
            command.CommandText =
                """
                SELECT r.Id,COALESCE(NULLIF(b.DisplayCode,''),b.Code),r.Folio,r.EntryNumber,
                       trim(p.FirstName||' '||p.MiddleNames||' '||p.PaternalSurname||' '||
                            p.MaternalSurname),r.ConfirmationDate,r.Status
                FROM ConfirmationRecords r
                JOIN Books b ON b.Id=r.BookId JOIN Persons p ON p.Id=r.PersonId
                WHERE $query='' OR (p.FirstName||' '||p.MiddleNames||' '||p.PaternalSurname||
                    ' '||p.MaternalSurname) LIKE $pattern COLLATE NOCASE
                    OR b.DisplayCode LIKE $pattern COLLATE NOCASE
                    OR r.EntryNumber LIKE $pattern COLLATE NOCASE
                ORDER BY p.PaternalSurname,p.MaternalSurname,p.FirstName LIMIT 500;
                """;
        }
        else
        {
            command.CommandText =
                """
                SELECT r.Id,COALESCE(NULLIF(b.DisplayCode,''),b.Code),r.Folio,r.EntryNumber,
                       trim(r.Spouse1FirstName||' '||r.Spouse1MiddleNames||' '||
                            r.Spouse1PaternalSurname||' '||r.Spouse1MaternalSurname)||
                       ' — '||
                       trim(r.Spouse2FirstName||' '||r.Spouse2MiddleNames||' '||
                            r.Spouse2PaternalSurname||' '||r.Spouse2MaternalSurname),
                       r.MarriageDate,r.Status
                FROM MarriageRecords r JOIN Books b ON b.Id=r.BookId
                WHERE $query='' OR
                    (r.Spouse1FirstName||' '||r.Spouse1PaternalSurname||' '||
                     r.Spouse1MaternalSurname||' '||r.Spouse2FirstName||' '||
                     r.Spouse2PaternalSurname||' '||r.Spouse2MaternalSurname)
                        LIKE $pattern COLLATE NOCASE
                    OR b.DisplayCode LIKE $pattern COLLATE NOCASE
                    OR r.EntryNumber LIKE $pattern COLLATE NOCASE
                ORDER BY r.Spouse1PaternalSurname,r.Spouse2PaternalSurname LIMIT 500;
                """;
        }
        command.Parameters.AddWithValue("$query", query.Trim());
        command.Parameters.AddWithValue("$pattern", $"%{query.Trim()}%");
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new SacramentSearchRow(type, reader.GetInt32(0), reader.GetString(1),
                reader.GetString(2), reader.GetString(3), reader.GetString(4),
                NullableString(reader, 5) ?? "", reader.GetString(6)));
        return rows;
    }

    public static ConfirmationDetails GetConfirmation(int id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT r.Id,r.PersonId,COALESCE(NULLIF(b.DisplayCode,''),b.Code),r.Folio,
                   r.EntryNumber,trim(p.FirstName||' '||p.MiddleNames||' '||
                       p.PaternalSurname||' '||p.MaternalSurname),p.BirthDate,p.BirthPlace,
                   trim(p.FatherNames||' '||p.FatherPaternalSurname||' '||p.FatherMaternalSurname),
                   trim(p.MotherNames||' '||p.MotherPaternalSurname||' '||p.MotherMaternalSurname),
                   r.ConfirmationDate,r.ConfirmationPlace,r.Minister,
                   r.SponsorNames,r.SponsorPaternalSurname,r.SponsorMaternalSurname,
                   r.BaptismDate,r.BaptismParish,
                   r.BaptismBook,r.BaptismFolio,r.BaptismEntryNumber,r.PreparationParish,
                   r.Notes,r.Status
            FROM ConfirmationRecords r JOIN Books b ON b.Id=r.BookId
            JOIN Persons p ON p.Id=r.PersonId WHERE r.Id=$id;
            """;
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) throw new InvalidOperationException("No se encontró la partida.");
        return new ConfirmationDetails(reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2),
            reader.GetString(3), reader.GetString(4), reader.GetString(5),
            NullableString(reader, 6) ?? "", reader.GetString(7), reader.GetString(8),
            reader.GetString(9), NullableString(reader, 10) ?? "", reader.GetString(11),
            reader.GetString(12), reader.GetString(13), reader.GetString(14),
            reader.GetString(15), NullableString(reader, 16) ?? "", reader.GetString(17),
            reader.GetString(18), reader.GetString(19), reader.GetString(20),
            reader.GetString(21), reader.GetString(22), reader.GetString(23));
    }

    public static MarriageDetails GetMarriage(int id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT r.Id,COALESCE(NULLIF(b.DisplayCode,''),b.Code),r.Folio,r.EntryNumber,
                   r.MarriageDate,r.MarriagePlace,
                   r.Spouse1PersonId,r.Spouse1FirstName,r.Spouse1MiddleNames,
                   r.Spouse1PaternalSurname,r.Spouse1MaternalSurname,r.Spouse1BirthDate,
                   r.Spouse1BirthPlace,r.Spouse1BaptismDate,r.Spouse1BaptismParish,
                   r.Spouse1BaptismBook,r.Spouse1BaptismFolio,r.Spouse1CivilStatus,
                   r.Spouse1Domicile,r.Spouse1Father,r.Spouse1Mother,
                   r.Spouse2PersonId,r.Spouse2FirstName,r.Spouse2MiddleNames,
                   r.Spouse2PaternalSurname,r.Spouse2MaternalSurname,r.Spouse2BirthDate,
                   r.Spouse2BirthPlace,r.Spouse2BaptismDate,r.Spouse2BaptismParish,
                   r.Spouse2BaptismBook,r.Spouse2BaptismFolio,r.Spouse2CivilStatus,
                   r.Spouse2Domicile,r.Spouse2Father,r.Spouse2Mother,
                   r.Witness1,r.Witness2,r.Minister,r.CanonicalDelegation,r.BannsOrLicense,
                   r.Dispensations,r.MarriagePreparationFile,r.CivilRegistryReference,
                   r.Notes,r.Status
            FROM MarriageRecords r JOIN Books b ON b.Id=r.BookId WHERE r.Id=$id;
            """;
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) throw new InvalidOperationException("No se encontró la partida.");
        var spouse1 = ReadMarriagePerson(reader, 6);
        var spouse2 = ReadMarriagePerson(reader, 21);
        return new MarriageDetails(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
            reader.GetString(3), NullableString(reader, 4) ?? "", reader.GetString(5), spouse1,
            spouse2, reader.GetString(36), reader.GetString(37), reader.GetString(38),
            reader.GetString(39), reader.GetString(40), reader.GetString(41),
            reader.GetString(42), reader.GetString(43), reader.GetString(44), reader.GetString(45));
    }

    public static void ChangeSacramentRecordStatus(
        string sacramentType, int id, string status, int userId, string reason)
    {
        if (status is not ("Aprobado" or "Anulado"))
            throw new ArgumentException("Estado no permitido.");
        if (status == "Anulado" && string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Indique el motivo de la anulación.");
        var type = NormalizeSacramentType(sacramentType);
        var table = type switch
        {
            "Confirmación" => "ConfirmationRecords",
            "Matrimonio" => "MarriageRecords",
            _ => "BaptismRecords"
        };
        var entity = type switch
        {
            "Confirmación" => "ConfirmationRecord",
            "Matrimonio" => "MarriageRecord",
            _ => "BaptismRecord"
        };
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"UPDATE {table} SET Status=$status,UpdatedAt=$now WHERE Id=$id;";
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
        InsertAudit(connection, transaction, userId, entity, id, status, status, reason);
        transaction.Commit();
    }

    public static IReadOnlyList<AuditRow> GetSacramentAudit(string sacramentType, int id)
    {
        var entity = NormalizeSacramentType(sacramentType) switch
        {
            "Confirmación" => "ConfirmationRecord",
            "Matrimonio" => "MarriageRecord",
            _ => "BaptismRecord"
        };
        var rows = new List<AuditRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT a.CreatedAt,COALESCE(u.DisplayName,'Sistema'),a.Action,a.Changes,a.Reason
            FROM AuditLog a LEFT JOIN Users u ON u.Id=a.UserId
            WHERE a.EntityType=$type AND a.EntityId=$id ORDER BY a.Id DESC;
            """;
        command.Parameters.AddWithValue("$type", entity);
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new AuditRow(reader.GetString(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4)));
        return rows;
    }

    public static IReadOnlyList<DataQualityIssue> GetDataQualityIssues()
    {
        var issues = new List<DataQualityIssue>();
        using var connection = Open();
        AddIssue(connection, issues, "Borradores pendientes",
            "SELECT (SELECT COUNT(*) FROM BaptismRecords WHERE Status='Borrador')+" +
            "(SELECT COUNT(*) FROM ConfirmationRecords WHERE Status='Borrador')+" +
            "(SELECT COUNT(*) FROM MarriageRecords WHERE Status='Borrador')",
            "Revise y apruebe o anule los registros pendientes.");
        AddIssue(connection, issues, "Fechas sacramentales ausentes",
            "SELECT (SELECT COUNT(*) FROM BaptismRecords WHERE BaptismDate IS NULL AND Status!='Anulado')+" +
            "(SELECT COUNT(*) FROM ConfirmationRecords WHERE ConfirmationDate IS NULL AND Status!='Anulado')+" +
            "(SELECT COUNT(*) FROM MarriageRecords WHERE MarriageDate IS NULL AND Status!='Anulado')",
            "Complete la fecha cuando conste en el libro.");
        AddIssue(connection, issues, "Posibles personas duplicadas",
            """
            SELECT COUNT(*) FROM (
                SELECT lower(FirstName),lower(PaternalSurname),lower(MaternalSurname),
                       COALESCE(BirthDate,''),COUNT(*) n
                FROM Persons GROUP BY 1,2,3,4 HAVING n>1
            )
            """,
            "Compare las fichas antes de crear nuevas partidas.");
        AddIssue(connection, issues, "Avisos a otras parroquias pendientes",
            "SELECT COUNT(*) FROM ExternalNotices WHERE Status='Pendiente'",
            "Imprima o entregue los avisos y márquelos como realizados.");
        AddIssue(connection, issues, "Libros sin año inicial",
            "SELECT COUNT(*) FROM Books WHERE StartYear IS NULL",
            "Complete el rango cronológico para facilitar búsquedas e índices.");
        AddIssue(connection, issues, "Posibles huecos en la numeración",
            """
            SELECT COALESCE(SUM(MaxNumber-Records),0) FROM (
                SELECT BookId,MAX(CAST(EntryNumber AS INTEGER)) MaxNumber,COUNT(*) Records
                FROM BaptismRecords
                WHERE EntryNumber NOT GLOB '*[^0-9]*' AND Status!='Anulado' GROUP BY BookId
                UNION ALL
                SELECT BookId,MAX(CAST(EntryNumber AS INTEGER)),COUNT(*)
                FROM ConfirmationRecords
                WHERE EntryNumber NOT GLOB '*[^0-9]*' AND Status!='Anulado' GROUP BY BookId
                UNION ALL
                SELECT BookId,MAX(CAST(EntryNumber AS INTEGER)),COUNT(*)
                FROM MarriageRecords
                WHERE EntryNumber NOT GLOB '*[^0-9]*' AND Status!='Anulado' GROUP BY BookId
            )
            """,
            "Revise los índices de los libros; los números «bis» o con letra se verifican manualmente.");
        return issues;
    }

    public static IReadOnlyList<ExternalNoticeRow> GetExternalNotices()
    {
        var rows = new List<ExternalNoticeRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT n.Id,n.SacramentType,COALESCE(
                trim(p.FirstName||' '||p.MiddleNames||' '||p.PaternalSurname||' '||
                     p.MaternalSurname),'Sin ficha'),n.DestinationParish,n.NoticeText,
                n.Status,n.CreatedAt
            FROM ExternalNotices n LEFT JOIN Persons p ON p.Id=n.PersonId
            ORDER BY CASE n.Status WHEN 'Pendiente' THEN 0 ELSE 1 END,n.Id DESC;
            """;
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new ExternalNoticeRow(reader.GetInt32(0), reader.GetString(1),
                reader.GetString(2), reader.GetString(3), reader.GetString(4),
                reader.GetString(5), reader.GetString(6)));
        return rows;
    }

    public static void CompleteExternalNotice(int id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "UPDATE ExternalNotices SET Status='Realizado',CompletedAt=$now WHERE Id=$id;";
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public static void RecordIssuedDocument(string sacramentType, int recordId, int? personId,
        string documentType, string purpose, int copies, string amount, string priest, int userId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO IssuedDocuments
                (SacramentType,RecordId,PersonId,DocumentType,Purpose,Copies,Amount,
                 IssuingPriest,IssuedByUserId,IssuedAt)
            VALUES ($type,$record,$person,$document,$purpose,$copies,$amount,$priest,$user,$now);
            """;
        command.Parameters.AddWithValue("$type", NormalizeSacramentType(sacramentType));
        command.Parameters.AddWithValue("$record", recordId);
        command.Parameters.AddWithValue("$person", (object?)personId ?? DBNull.Value);
        command.Parameters.AddWithValue("$document", documentType.Trim());
        command.Parameters.AddWithValue("$purpose", purpose.Trim());
        command.Parameters.AddWithValue("$copies", Math.Max(1, copies));
        command.Parameters.AddWithValue("$amount", amount.Trim());
        command.Parameters.AddWithValue("$priest", priest.Trim());
        command.Parameters.AddWithValue("$user", userId);
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
    }

    public static IReadOnlyList<IssuedDocumentRow> GetIssuedDocuments()
    {
        var rows = new List<IssuedDocumentRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT d.Id,d.IssuedAt,d.SacramentType,COALESCE(
                trim(p.FirstName||' '||p.MiddleNames||' '||p.PaternalSurname||' '||
                     p.MaternalSurname),'Registro matrimonial'),d.DocumentType,d.Purpose,
                d.Copies,d.Amount,d.IssuingPriest,COALESCE(u.DisplayName,'Sistema'),d.Status
            FROM IssuedDocuments d LEFT JOIN Persons p ON p.Id=d.PersonId
            LEFT JOIN Users u ON u.Id=d.IssuedByUserId ORDER BY d.Id DESC LIMIT 500;
            """;
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new IssuedDocumentRow(reader.GetInt32(0), reader.GetString(1),
                reader.GetString(2), reader.GetString(3), reader.GetString(4),
                reader.GetString(5), reader.GetInt32(6), reader.GetString(7),
                reader.GetString(8), reader.GetString(9), reader.GetString(10)));
        return rows;
    }

    public static IReadOnlyList<ConfirmationExcelRow> GetConfirmationExcelRows()
    {
        var rows = new List<ConfirmationExcelRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT COALESCE(NULLIF(b.DisplayCode,''),b.Code),r.EntryNumber,r.Folio,
                   p.FirstName,p.MiddleNames,p.PaternalSurname,p.MaternalSurname,
                   p.BirthDate,p.BirthPlace,r.ConfirmationDate,r.ConfirmationPlace,
                   r.Minister,r.SponsorNames,r.SponsorPaternalSurname,
                   r.SponsorMaternalSurname,r.BaptismDate,r.BaptismParish,
                   r.BaptismBook,r.BaptismFolio,r.BaptismEntryNumber,
                   trim(p.FatherNames||' '||p.FatherPaternalSurname||' '||
                       p.FatherMaternalSurname),
                   trim(p.MotherNames||' '||p.MotherPaternalSurname||' '||
                       p.MotherMaternalSurname),r.PreparationParish,r.Notes,r.Status
            FROM ConfirmationRecords r JOIN Books b ON b.Id=r.BookId
            JOIN Persons p ON p.Id=r.PersonId ORDER BY b.DisplayCode,r.Id;
            """;
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new ConfirmationExcelRow(Enumerable.Range(0, 25)
                .Select(i => reader.IsDBNull(i) ? "" : reader.GetValue(i).ToString() ?? "").ToArray()));
        return rows;
    }

    public static IReadOnlyList<MarriageExcelRow> GetMarriageExcelRows()
    {
        var rows = new List<MarriageExcelRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT COALESCE(NULLIF(b.DisplayCode,''),b.Code),r.EntryNumber,r.Folio,
                   r.MarriageDate,r.MarriagePlace,
                   r.Spouse1FirstName,r.Spouse1MiddleNames,r.Spouse1PaternalSurname,
                   r.Spouse1MaternalSurname,
                   r.Spouse1BirthDate,r.Spouse1BirthPlace,r.Spouse1BaptismDate,
                   r.Spouse1BaptismParish,r.Spouse1BaptismBook,r.Spouse1BaptismFolio,
                   r.Spouse1CivilStatus,r.Spouse1Domicile,r.Spouse1Father,r.Spouse1Mother,
                   r.Spouse2FirstName,r.Spouse2MiddleNames,r.Spouse2PaternalSurname,
                   r.Spouse2MaternalSurname,
                   r.Spouse2BirthDate,r.Spouse2BirthPlace,r.Spouse2BaptismDate,
                   r.Spouse2BaptismParish,r.Spouse2BaptismBook,r.Spouse2BaptismFolio,
                   r.Spouse2CivilStatus,r.Spouse2Domicile,r.Spouse2Father,r.Spouse2Mother,
                   r.Witness1,r.Witness2,r.Minister,r.CanonicalDelegation,r.BannsOrLicense,
                   r.Dispensations,r.MarriagePreparationFile,r.CivilRegistryReference,
                   r.Notes,r.Status
            FROM MarriageRecords r JOIN Books b ON b.Id=r.BookId
            ORDER BY b.DisplayCode,r.Id;
            """;
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new MarriageExcelRow(Enumerable.Range(0, 43)
                .Select(i => reader.IsDBNull(i) ? "" : reader.GetValue(i).ToString() ?? "").ToArray()));
        return rows;
    }

    public static int ImportConfirmationRows(
        IEnumerable<ConfirmationImportRow> rows, int userId)
    {
        var count = 0;
        foreach (var row in rows)
        {
            var book = GetOrCreateImportBook("Confirmación", row.Book, row.ConfirmationDate);
            long personId;
            using (var connection = Open())
            using (var transaction = connection.BeginTransaction())
            {
                personId = CreateOrFindPerson(connection, transaction, row.Person);
                transaction.Commit();
            }
            AddConfirmationRecord(new NewConfirmationRecord(book.Id, checked((int)personId),
                row.EntryNumber, row.Folio, row.ConfirmationDate, row.ConfirmationPlace,
                row.Minister, row.SponsorNames, row.SponsorPaternalSurname,
                row.SponsorMaternalSurname, row.BaptismParish, row.BaptismBook,
                row.BaptismFolio, row.BaptismEntryNumber, row.BaptismDate,
                row.PreparationParish, row.Notes), userId);
            count++;
        }
        return count;
    }

    public static int ImportMarriageRows(IEnumerable<MarriageImportRow> rows, int userId)
    {
        var count = 0;
        foreach (var row in rows)
        {
            var book = GetOrCreateImportBook("Matrimonio", row.Book, row.MarriageDate);
            AddMarriageRecord(new NewMarriageRecord(book.Id, row.EntryNumber, row.Folio,
                row.MarriageDate, row.MarriagePlace, row.Spouse1, row.Spouse2,
                row.Witness1, row.Witness2, row.Minister, row.CanonicalDelegation,
                row.BannsOrLicense, row.Dispensations, row.MarriagePreparationFile,
                row.CivilRegistryReference, row.Notes), userId);
            count++;
        }
        return count;
    }

    private static long CreateOrFindPerson(
        SqliteConnection connection, SqliteTransaction transaction, PersonEditorData person)
    {
        using var find = connection.CreateCommand();
        find.Transaction = transaction;
        find.CommandText =
            """
            SELECT Id FROM Persons
            WHERE FirstName=$first COLLATE NOCASE
              AND PaternalSurname=$paternal COLLATE NOCASE
              AND MaternalSurname=$maternal COLLATE NOCASE
              AND COALESCE(BirthDate,'')=COALESCE($birthDate,'')
            ORDER BY Id LIMIT 1;
            """;
        find.Parameters.AddWithValue("$first", person.FirstName.Trim());
        find.Parameters.AddWithValue("$paternal", person.PaternalSurname.Trim());
        find.Parameters.AddWithValue("$maternal", person.MaternalSurname.Trim());
        find.Parameters.AddWithValue("$birthDate",
            (object?)NormalizeDate(person.BirthDate, "fecha de nacimiento") ?? DBNull.Value);
        var existing = find.ExecuteScalar();
        return existing is null
            ? CreatePerson(connection, transaction, person)
            : Convert.ToInt64(existing, CultureInfo.InvariantCulture);
    }

    private static BookRow GetOrCreateImportBook(
        string sacramentType, string code, string? eventDate)
    {
        var book = GetBooksByType(sacramentType)
            .FirstOrDefault(item => string.Equals(item.Code, code, StringComparison.OrdinalIgnoreCase));
        if (book is not null) return book;
        var year = DateOnly.TryParseExact(eventDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var parsed) ? parsed.Year : (int?)null;
        AddBook(sacramentType, code, "Importado desde Excel", year, year);
        return GetBooksByType(sacramentType)
            .First(item => string.Equals(item.Code, code, StringComparison.OrdinalIgnoreCase));
    }

    private static long CreatePerson(
        SqliteConnection connection, SqliteTransaction transaction, PersonEditorData person)
    {
        ValidatePerson(person);
        var birthDate = NormalizeDate(person.BirthDate, "fecha de nacimiento");
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            INSERT INTO Persons
                (FirstName,MiddleNames,PaternalSurname,MaternalSurname,Sex,BirthDate,
                 BirthPlace,FatherNames,FatherPaternalSurname,FatherMaternalSurname,
                 MotherNames,MotherPaternalSurname,MotherMaternalSurname,Notes,CreatedAt,UpdatedAt)
            VALUES ($first,$middle,$paternal,$maternal,$sex,$birthDate,$birthPlace,
                $father,$fatherPaternal,$fatherMaternal,$mother,$motherPaternal,
                $motherMaternal,$notes,$now,$now);
            SELECT last_insert_rowid();
            """;
        AddPersonParameters(command, person, birthDate);
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static void AddPersonParameters(
        SqliteCommand command, PersonEditorData person, string? birthDate)
    {
        command.Parameters.AddWithValue("$first", person.FirstName.Trim());
        command.Parameters.AddWithValue("$middle", person.MiddleNames.Trim());
        command.Parameters.AddWithValue("$paternal", person.PaternalSurname.Trim());
        command.Parameters.AddWithValue("$maternal", person.MaternalSurname.Trim());
        command.Parameters.AddWithValue("$sex", person.Sex.Trim());
        command.Parameters.AddWithValue("$birthDate", (object?)birthDate ?? DBNull.Value);
        command.Parameters.AddWithValue("$birthPlace", person.BirthPlace.Trim());
        command.Parameters.AddWithValue("$father", person.FatherNames.Trim());
        command.Parameters.AddWithValue("$fatherPaternal", person.FatherPaternalSurname.Trim());
        command.Parameters.AddWithValue("$fatherMaternal", person.FatherMaternalSurname.Trim());
        command.Parameters.AddWithValue("$mother", person.MotherNames.Trim());
        command.Parameters.AddWithValue("$motherPaternal", person.MotherPaternalSurname.Trim());
        command.Parameters.AddWithValue("$motherMaternal", person.MotherMaternalSurname.Trim());
        command.Parameters.AddWithValue("$notes", person.Notes.Trim());
    }

    private static void AddMarriagePersonParameters(
        SqliteCommand command, string prefix, MarriagePersonData person)
    {
        command.Parameters.AddWithValue($"${prefix}first", person.FirstName.Trim());
        command.Parameters.AddWithValue($"${prefix}middle", person.MiddleNames.Trim());
        command.Parameters.AddWithValue($"${prefix}paternal", person.PaternalSurname.Trim());
        command.Parameters.AddWithValue($"${prefix}maternal", person.MaternalSurname.Trim());
        command.Parameters.AddWithValue($"${prefix}birthDate",
            (object?)NormalizeDate(person.BirthDate, "fecha de nacimiento") ?? DBNull.Value);
        command.Parameters.AddWithValue($"${prefix}birthPlace", person.BirthPlace.Trim());
        command.Parameters.AddWithValue($"${prefix}baptismDate",
            (object?)NormalizeDate(person.BaptismDate, "fecha de Bautismo") ?? DBNull.Value);
        command.Parameters.AddWithValue($"${prefix}baptismParish", person.BaptismParish.Trim());
        command.Parameters.AddWithValue($"${prefix}baptismBook", person.BaptismBook.Trim());
        command.Parameters.AddWithValue($"${prefix}baptismFolio", person.BaptismFolio.Trim());
        command.Parameters.AddWithValue($"${prefix}civil", person.CivilStatus.Trim());
        command.Parameters.AddWithValue($"${prefix}domicile", person.Domicile.Trim());
        command.Parameters.AddWithValue($"${prefix}father", person.Father.Trim());
        command.Parameters.AddWithValue($"${prefix}mother", person.Mother.Trim());
    }

    private static MarriagePersonData ReadMarriagePerson(SqliteDataReader reader, int start)
    {
        return new MarriagePersonData(reader.IsDBNull(start) ? null : reader.GetInt32(start),
            reader.GetString(start + 1), reader.GetString(start + 2), reader.GetString(start + 3),
            reader.GetString(start + 4), NullableString(reader, start + 5),
            reader.GetString(start + 6), NullableString(reader, start + 7),
            reader.GetString(start + 8), reader.GetString(start + 9),
            reader.GetString(start + 10), reader.GetString(start + 11),
            reader.GetString(start + 12), reader.GetString(start + 13),
            reader.GetString(start + 14));
    }

    private static void AddLinkedAnnotationOrNotice(
        SqliteConnection connection, SqliteTransaction transaction, long personId,
        string sourceType, long sourceRecordId, string? eventDate, string institution,
        string destinationParish, string text)
    {
        long? baptismRecordId;
        using (var find = connection.CreateCommand())
        {
            find.Transaction = transaction;
            find.CommandText =
                """
                SELECT Id FROM BaptismRecords
                WHERE PersonId=$person AND Status!='Anulado' ORDER BY Id LIMIT 1;
                """;
            find.Parameters.AddWithValue("$person", personId);
            var value = find.ExecuteScalar();
            baptismRecordId = value is null
                ? null
                : Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        if (baptismRecordId is not null)
        {
            using var note = connection.CreateCommand();
            note.Transaction = transaction;
            note.CommandText =
                """
                INSERT OR IGNORE INTO LinkedAnnotations
                    (BaptismRecordId,SourceType,SourceRecordId,Type,EventDate,
                     Institution,OfficialText,CreatedAt)
                VALUES ($baptism,$sourceType,$source,$type,$date,$institution,$text,$now);
                """;
            note.Parameters.AddWithValue("$baptism", baptismRecordId.Value);
            note.Parameters.AddWithValue("$sourceType", sourceType);
            note.Parameters.AddWithValue("$source", sourceRecordId);
            note.Parameters.AddWithValue("$type", sourceType);
            note.Parameters.AddWithValue("$date", (object?)eventDate ?? DBNull.Value);
            note.Parameters.AddWithValue("$institution", institution.Trim());
            note.Parameters.AddWithValue("$text", text);
            note.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
            note.ExecuteNonQuery();
            return;
        }
        if (string.IsNullOrWhiteSpace(destinationParish)) return;
        using var notice = connection.CreateCommand();
        notice.Transaction = transaction;
        notice.CommandText =
            """
            INSERT INTO ExternalNotices
                (SacramentType,RecordId,PersonId,DestinationParish,NoticeText,CreatedAt)
            VALUES ($type,$record,$person,$parish,$text,$now);
            """;
        notice.Parameters.AddWithValue("$type", sourceType);
        notice.Parameters.AddWithValue("$record", sourceRecordId);
        notice.Parameters.AddWithValue("$person", personId);
        notice.Parameters.AddWithValue("$parish", destinationParish.Trim());
        notice.Parameters.AddWithValue("$text", text);
        notice.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        notice.ExecuteNonQuery();
    }

    private static void RemoveGeneratedLinks(SqliteConnection connection,
        SqliteTransaction transaction, string sourceType, long sourceRecordId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            DELETE FROM LinkedAnnotations WHERE SourceType=$type AND SourceRecordId=$record;
            DELETE FROM ExternalNotices WHERE SacramentType=$type AND RecordId=$record
                AND Status='Pendiente';
            """;
        command.Parameters.AddWithValue("$type", sourceType);
        command.Parameters.AddWithValue("$record", sourceRecordId);
        command.ExecuteNonQuery();
    }

    private static void AddIssue(SqliteConnection connection, ICollection<DataQualityIssue> issues,
        string title, string sql, string recommendation)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        var count = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
        issues.Add(new DataQualityIssue(title, count, recommendation));
    }

    private static string UniqueStorageBookCode(
        SqliteConnection connection, string type, string displayCode)
    {
        var baseCode = type == "Bautismo" ? displayCode : $"{type[0]}:{displayCode}";
        var candidate = baseCode;
        var suffix = 2;
        while (true)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Books WHERE Code=$code COLLATE NOCASE;";
            command.Parameters.AddWithValue("$code", candidate);
            if (Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) == 0)
                return candidate;
            candidate = $"{baseCode}-{suffix++}";
        }
    }

    private static void ValidateEntry(int bookId, string entryNumber, string type)
    {
        if (bookId <= 0) throw new ArgumentException("Seleccione un libro.");
        if (string.IsNullOrWhiteSpace(entryNumber))
            throw new ArgumentException("Indique el número de partida.");
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT SacramentType,IsClosed FROM Books WHERE Id=$id;";
        command.Parameters.AddWithValue("$id", bookId);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) throw new InvalidOperationException("No se encontró el libro.");
        if (!string.Equals(reader.GetString(0), type, StringComparison.Ordinal))
            throw new InvalidOperationException("El libro no corresponde al sacramento seleccionado.");
        if (reader.GetBoolean(1))
            throw new InvalidOperationException("El libro está cerrado y no admite nuevas partidas.");
    }

    private static void ValidateEntryForUpdate(int bookId, string entryNumber, string type)
    {
        if (bookId <= 0) throw new ArgumentException("Seleccione un libro.");
        if (string.IsNullOrWhiteSpace(entryNumber))
            throw new ArgumentException("Indique el número de partida.");
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT SacramentType FROM Books WHERE Id=$id;";
        command.Parameters.AddWithValue("$id", bookId);
        var value = command.ExecuteScalar()?.ToString();
        if (value is null) throw new InvalidOperationException("No se encontró el libro.");
        if (!string.Equals(value, type, StringComparison.Ordinal))
            throw new InvalidOperationException("El libro no corresponde al sacramento seleccionado.");
    }

    private static void ValidatePerson(PersonEditorData person)
    {
        if (string.IsNullOrWhiteSpace(person.FirstName) ||
            string.IsNullOrWhiteSpace(person.PaternalSurname))
            throw new ArgumentException("Primer nombre y apellido paterno son obligatorios.");
        _ = NormalizeDate(person.BirthDate, "fecha de nacimiento");
    }

    private static void ValidateMarriagePerson(MarriagePersonData person, string label)
    {
        if (string.IsNullOrWhiteSpace(person.FirstName) ||
            string.IsNullOrWhiteSpace(person.PaternalSurname))
            throw new ArgumentException(Localization.Format(
                "Nombre y apellido del {0} son obligatorios.", Localization.T(label)));
    }

    private static string NormalizeSacramentType(string value) => value.Trim() switch
    {
        "Bautismo" or "Bautismos" => "Bautismo",
        "Confirmación" or "Confirmaciones" => "Confirmación",
        "Matrimonio" or "Matrimonios" => "Matrimonio",
        _ => throw new ArgumentException("Tipo de libro no permitido.")
    };

    private static string JoinName(
        string first, string middle, string paternal, string maternal) =>
        string.Join(' ', new[] { first, middle, paternal, maternal }
            .Where(value => !string.IsNullOrWhiteSpace(value))).Trim();

    private static string ValueOrUnknown(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "fecha/lugar no consignado" : value.Trim();
}

public sealed record PersonEditorData(
    int Id, string FirstName, string MiddleNames, string PaternalSurname,
    string MaternalSurname, string Sex, string? BirthDate, string BirthPlace,
    string FatherNames, string FatherPaternalSurname, string FatherMaternalSurname,
    string MotherNames, string MotherPaternalSurname, string MotherMaternalSurname,
    string Notes)
{
    public string FullName => string.Join(' ', new[]
    {
        FirstName, MiddleNames, PaternalSurname, MaternalSurname
    }.Where(value => !string.IsNullOrWhiteSpace(value)));
}

public sealed record PersonRow(
    int Id, string FullName, string BirthDate, string BirthPlace,
    string Father, string Mother, int Sacraments)
{
    public override string ToString() =>
        Localization.Format("{0} · Nacimiento: {1} · Sacramentos: {2}",
            FullName, Localization.T(string.IsNullOrWhiteSpace(BirthDate)
                ? "No consta" : BirthDate), Sacraments);
}

public sealed record PersonSacramentRow(
    string SacramentType, int RecordId, string Book, string EntryNumber,
    string Folio, string Date, string Status)
{
    public override string ToString() =>
        Localization.Format("{0} · {1} · n.º {2} · folio {3} · {4} · {5}",
            Localization.T(SacramentType), Book, EntryNumber, Folio, Date,
            Localization.T(Status));
}

public sealed record NewConfirmationRecord(
    int BookId, int PersonId, string EntryNumber, string Folio,
    string? ConfirmationDate, string ConfirmationPlace, string Minister,
    string SponsorNames, string SponsorPaternalSurname, string SponsorMaternalSurname,
    string BaptismParish, string BaptismBook, string BaptismFolio,
    string BaptismEntryNumber, string? BaptismDate, string PreparationParish, string Notes);

public sealed record ConfirmationDetails(
    int Id, int PersonId, string Book, string Folio, string EntryNumber,
    string FullName, string BirthDate, string BirthPlace, string Father, string Mother,
    string ConfirmationDate, string ConfirmationPlace, string Minister, string SponsorNames,
    string SponsorPaternalSurname, string SponsorMaternalSurname, string BaptismDate,
    string BaptismParish, string BaptismBook, string BaptismFolio,
    string BaptismEntryNumber, string PreparationParish, string Notes, string Status)
{
    public string Sponsor => string.Join(' ', new[]
    {
        SponsorNames, SponsorPaternalSurname, SponsorMaternalSurname
    }.Where(value => !string.IsNullOrWhiteSpace(value)));
}

public sealed record MarriagePersonData(
    int? PersonId, string FirstName, string MiddleNames, string PaternalSurname,
    string MaternalSurname, string? BirthDate, string BirthPlace, string? BaptismDate,
    string BaptismParish, string BaptismBook, string BaptismFolio, string CivilStatus,
    string Domicile, string Father, string Mother)
{
    public string FullName => string.Join(' ', new[]
    {
        FirstName, MiddleNames, PaternalSurname, MaternalSurname
    }.Where(value => !string.IsNullOrWhiteSpace(value)));

    public PersonEditorData ToPerson() =>
        new(0, FirstName, MiddleNames, PaternalSurname, MaternalSurname, "", BirthDate,
            BirthPlace, Father, "", "", Mother, "", "", "");
}

public sealed record NewMarriageRecord(
    int BookId, string EntryNumber, string Folio, string? MarriageDate,
    string MarriagePlace, MarriagePersonData Spouse1, MarriagePersonData Spouse2,
    string Witness1, string Witness2, string Minister, string CanonicalDelegation,
    string BannsOrLicense, string Dispensations, string MarriagePreparationFile,
    string CivilRegistryReference, string Notes);

public sealed record MarriageDetails(
    int Id, string Book, string Folio, string EntryNumber, string MarriageDate,
    string MarriagePlace, MarriagePersonData Spouse1, MarriagePersonData Spouse2,
    string Witness1, string Witness2, string Minister, string CanonicalDelegation,
    string BannsOrLicense, string Dispensations, string MarriagePreparationFile,
    string CivilRegistryReference, string Notes, string Status);

public sealed record SacramentSearchRow(
    string SacramentType, int Id, string Book, string Folio, string EntryNumber,
    string DisplayName, string EventDate, string Status)
{
    public override string ToString() =>
        Localization.Format("{0} · folio {1} · n.º {2}    {3}    {4}    {5}",
            Book, Folio, EntryNumber, DisplayName, EventDate, Localization.T(Status));
}

public sealed record DataQualityIssue(string Title, int Count, string Recommendation)
{
    public override string ToString() =>
        $"{Localization.T(Title)}: {Count} · {Localization.T(Recommendation)}";
}

public sealed record ExternalNoticeRow(
    int Id, string SacramentType, string Person, string DestinationParish,
    string NoticeText, string Status, string CreatedAt)
{
    public override string ToString() =>
        $"{Localization.T(Status)} · {Localization.T(SacramentType)} · " +
        $"{Person} → {DestinationParish} · {Localization.OfficialText(NoticeText)}";
}

public sealed record IssuedDocumentRow(
    int Id, string IssuedAt, string SacramentType, string Person, string DocumentType,
    string Purpose, int Copies, string Amount, string Priest, string User, string Status)
{
    public override string ToString() =>
        Localization.Format("{0} · {1} · {2} · {3} · {4} copia(s) · {5}",
            IssuedAt[..Math.Min(16, IssuedAt.Length)], Localization.T(SacramentType),
            Person, Localization.T(DocumentType), Copies, Localization.T(Status));
}

public sealed record ConfirmationExcelRow(string[] Values);
public sealed record MarriageExcelRow(string[] Values);

public sealed record ConfirmationImportRow(
    string Book, string EntryNumber, string Folio, PersonEditorData Person,
    string? ConfirmationDate, string ConfirmationPlace, string Minister,
    string SponsorNames, string SponsorPaternalSurname, string SponsorMaternalSurname,
    string? BaptismDate, string BaptismParish, string BaptismBook,
    string BaptismFolio, string BaptismEntryNumber, string PreparationParish, string Notes);

public sealed record MarriageImportRow(
    string Book, string EntryNumber, string Folio, string? MarriageDate,
    string MarriagePlace, MarriagePersonData Spouse1, MarriagePersonData Spouse2,
    string Witness1, string Witness2, string Minister, string CanonicalDelegation,
    string BannsOrLicense, string Dispensations, string MarriagePreparationFile,
    string CivilRegistryReference, string Notes);
