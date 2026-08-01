using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace RegistroParroquial.Services;

public sealed record LanguageOption(string Code, string NativeName)
{
    public override string ToString() => NativeName;
}

public static class Localization
{
    private sealed record Translation(string Polish, string English, string French);

    public static IReadOnlyList<LanguageOption> Languages { get; } =
    [
        new("pl", "Polski"),
        new("en", "English"),
        new("es", "Español"),
        new("fr", "Français")
    ];

    public static string CurrentLanguage { get; private set; } = "es";
    private static readonly ConditionalWeakTable<TextBlock, object> WatchedTextBlocks = new();

    public static CultureInfo CurrentCulture => CurrentLanguage switch
    {
        "pl" => CultureInfo.GetCultureInfo("pl-PL"),
        "en" => CultureInfo.GetCultureInfo("en-US"),
        "fr" => CultureInfo.GetCultureInfo("fr-FR"),
        _ => CultureInfo.GetCultureInfo("es-ES")
    };

    public static void SetLanguage(string? code)
    {
        CurrentLanguage = Languages.Any(item => item.Code == code) ? code! : "es";
        CultureInfo.CurrentUICulture = CurrentCulture;
    }

    public static string T(string? spanish)
    {
        if (string.IsNullOrEmpty(spanish)) return spanish ?? "";
        var source = SpanishSource(spanish);
        if (CurrentLanguage == "es") return source;
        if (Texts.TryGetValue(source, out var translation))
            return Select(translation);

        var result = source;
        foreach (var key in CompositeKeys)
        {
            if (result.Contains(key, StringComparison.Ordinal) &&
                Texts.TryGetValue(key, out var replacement))
                result = result.Replace(key, Select(replacement), StringComparison.Ordinal);
        }
        return result;
    }

    private static string SpanishSource(string text)
    {
        if (Texts.ContainsKey(text)) return text;
        foreach (var item in Texts)
            if (item.Value.Polish == text || item.Value.English == text || item.Value.French == text)
                return item.Key;
        return text;
    }

    public static string Format(string spanishFormat, params object?[] values) =>
        string.Format(CurrentCulture, T(spanishFormat), values);

    public static string OfficialText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || CurrentLanguage == "es") return text ?? "";
        var confirmation = ConfirmationOfficialText.Match(text);
        if (confirmation.Success)
            return Format(
                "Recibió el sacramento de la Confirmación el {0} en {1}, conferido por {2}.",
                T(confirmation.Groups[1].Value), confirmation.Groups[2].Value,
                confirmation.Groups[3].Value);

        var marriage = MarriageOfficialText.Match(text);
        if (marriage.Success)
            return Format("Contrajo matrimonio con {0} el {1} en {2}.",
                marriage.Groups[1].Value, T(marriage.Groups[2].Value),
                marriage.Groups[3].Value);

        return T(text);
    }

    public static string LongDate(DateTime date) =>
        date.ToString("d MMMM yyyy", CurrentCulture);

    public static void ApplyWindow(Window window)
    {
        window.Title = T(window.Title);
        if (window.Content is Control content) Apply(content);
    }

    public static TControl Apply<TControl>(TControl control) where TControl : Control
    {
        switch (control)
        {
            case TextBlock text:
                text.Text = T(text.Text);
                if (!WatchedTextBlocks.TryGetValue(text, out _))
                {
                    WatchedTextBlocks.Add(text, new object());
                    text.PropertyChanged += (_, args) =>
                    {
                        if (args.Property != TextBlock.TextProperty) return;
                        var translated = T(text.Text);
                        if (translated != text.Text) text.Text = translated;
                    };
                }
                break;
            case TextBox textBox:
                textBox.PlaceholderText = T(textBox.PlaceholderText);
                break;
        }

        if (control is ContentControl contentControl)
        {
            if (contentControl.Content is string text)
                contentControl.Content = T(text);
            else if (contentControl.Content is Control child)
                Apply(child);
        }

        if (control is Border border && border.Child is Control borderChild)
            Apply(borderChild);

        if (control is Panel panel)
            foreach (var child in panel.Children)
                Apply(child);

        if (control is ItemsControl items && items.ItemTemplate is null)
        {
            items.ItemTemplate = new FuncDataTemplate<object?>((item, _) =>
                new TextBlock
                {
                    Text = T(item?.ToString() ?? ""),
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap
                });
        }
        return control;
    }

    private static string Select(Translation translation) => CurrentLanguage switch
    {
        "pl" => translation.Polish,
        "en" => translation.English,
        "fr" => translation.French,
        _ => ""
    };

    private static readonly Regex ConfirmationOfficialText = new(
        @"^Recibió el sacramento de la Confirmación el (.+?) en (.+?), conferido por (.+)\.$",
        RegexOptions.CultureInvariant);
    private static readonly Regex MarriageOfficialText = new(
        @"^Contrajo matrimonio con (.+?) el (.+?) en (.+)\.$",
        RegexOptions.CultureInvariant);

    private static readonly string[] CompositeKeys =
    [
        "Registro Parroquial", "Profesión religiosa", "Confirmaciones", "Matrimonios",
        "Bautismos", "Confirmación", "Matrimonio", "Bautismo", "Sacramentos",
        "Nacimiento", "Partida", "Borradores", "Borrador", "Aprobado", "Anulado",
        "Pendiente", "Realizado", "Histórico", "Bloqueado", "Activo", "Abierto",
        "Cerrado", "Sistema",
        "Secretaría", "Consulta", "Administrador", "partidas", "copia(s)", "folio",
        "Libro", "Número", "Borradores pendientes", "Revise y apruebe o anule los registros pendientes.",
        "Fechas sacramentales ausentes", "Complete la fecha cuando conste en el libro.",
        "Posibles personas duplicadas", "Compare las fichas antes de crear nuevas partidas.",
        "Avisos a otras parroquias pendientes",
        "Imprima o entregue los avisos y márquelos como realizados.",
        "Libros sin año inicial",
        "Complete el rango cronológico para facilitar búsquedas e índices.",
        "Posibles huecos en la numeración",
        "Revise los índices de los libros; los números «bis» o con letra se verifican manualmente.",
        "No se pudo crear la plantilla:\n", "No se pudo exportar:\n",
        "No se pudo generar el documento: ", "No se pudo guardar la copia:\n",
        "No se pudo importar:\n", "No se pudo preparar el aviso:\n",
        "No se pudo restaurar:\n", "La copia se guardó y verificó correctamente:\n",
        "Detalle guardado en:\n", "Registro del error:\n",
        "Importación terminada:\n", "Ya existe una ficha parecida:\n\n",
        "Vinculado con la ficha: ", "Nuevo libro de ", "Libros de ", "Índice — ",
        "Aprobación administrativa", "Errores", "cerrar", "reabrir",
        "debe tener el formato AAAA-MM-DD.", "Nombre y apellido del ", "Versión",
        "Guardado automático · Base local · Sin conexión · Copias verificadas · Papel Letter"
    ];

    private static readonly IReadOnlyDictionary<string, Translation> Texts =
        new Dictionary<string, Translation>(StringComparer.Ordinal)
        {
            ["Registro Parroquial"] = new("Rejestr Parafialny", "Parish Register", "Registre Paroissial"),
            ["Configuración inicial — Custos"] = new("Konfiguracja początkowa — Custos", "Initial setup — Custos", "Configuration initiale — Custos"),
            ["Iniciar sesión — Custos"] = new("Logowanie — Custos", "Sign in — Custos", "Connexion — Custos"),
            ["Custos — error"] = new("Custos — błąd", "Custos — error", "Custos — erreur"),
            ["Archivo sacramental parroquial"] = new("Parafialne archiwum sakramentalne", "Parish sacramental archive", "Archives sacramentelles paroissiales"),
            ["Configuración inicial — Registro Parroquial"] = new("Konfiguracja początkowa — Rejestr Parafialny", "Initial setup — Parish Register", "Configuration initiale — Registre Paroissial"),
            ["Iniciar sesión — Registro Parroquial"] = new("Logowanie — Rejestr Parafialny", "Sign in — Parish Register", "Connexion — Registre Paroissial"),
            ["Registro Parroquial — error"] = new("Rejestr Parafialny — błąd", "Parish Register — error", "Registre Paroissial — erreur"),
            ["Inicio"] = new("Pulpit", "Home", "Accueil"),
            ["Resumen general"] = new("Podsumowanie", "Overview", "Vue d’ensemble"),
            ["Personas"] = new("Osoby", "People", "Personnes"),
            ["Fichero de personas"] = new("Kartoteka osób", "People register", "Fichier des personnes"),
            ["PERSONAS"] = new("OSOBY", "PEOPLE", "PERSONNES"),
            ["LIBROS SACRAMENTALES"] = new("KSIĘGI SAKRAMENTALNE", "SACRAMENTAL BOOKS", "REGISTRES SACRAMENTELS"),
            ["Libros"] = new("Księgi", "Books", "Registres"),
            ["Libro"] = new("Księga", "Book", "Registre"),
            ["Bautismo"] = new("Chrzest", "Baptism", "Baptême"),
            ["Bautismos"] = new("Chrzty", "Baptisms", "Baptêmes"),
            ["BAUTISMOS"] = new("CHRZTY", "BAPTISMS", "BAPTÊMES"),
            ["Confirmación"] = new("Bierzmowanie", "Confirmation", "Confirmation"),
            ["Confirmaciones"] = new("Bierzmowania", "Confirmations", "Confirmations"),
            ["CONFIRMACIONES"] = new("BIERZMOWANIA", "CONFIRMATIONS", "CONFIRMATIONS"),
            ["Matrimonio"] = new("Małżeństwo", "Marriage", "Mariage"),
            ["Matrimonios"] = new("Małżeństwa", "Marriages", "Mariages"),
            ["MATRIMONIOS"] = new("MAŁŻEŃSTWA", "MARRIAGES", "MARIAGES"),
            ["Sacramentos"] = new("Sakramenty", "Sacraments", "Sacrements"),
            ["Partida"] = new("Akt", "Record", "Acte"),
            ["partidas"] = new("akty", "records", "actes"),
            ["folio"] = new("karta/strona", "folio/page", "folio/page"),
            ["copia(s)"] = new("kopii", "copy/copies", "copie(s)"),
            ["Anotaciones"] = new("Adnotacje", "Annotations", "Annotations"),
            ["ANOTACIONES"] = new("ADNOTACJE", "ANNOTATIONS", "ANNOTATIONS"),
            ["Certificados y avisos"] = new("Certyfikaty i zawiadomienia", "Certificates and notices", "Certificats et avis"),
            ["Estadísticas"] = new("Statystyki", "Statistics", "Statistiques"),
            ["Importar / Exportar"] = new("Import / Eksport", "Import / Export", "Importer / Exporter"),
            ["Control de datos"] = new("Kontrola danych", "Data quality", "Contrôle des données"),
            ["Configuración"] = new("Ustawienia", "Settings", "Configuration"),
            ["Acerca del programa"] = new("O programie", "About", "À propos"),
            ["Cerrar sesión"] = new("Wyloguj", "Sign out", "Déconnexion"),
            ["Guardar copia"] = new("Zapisz kopię", "Save backup", "Enregistrer une sauvegarde"),
            ["Guardado automático · Base local · Sin conexión · Copias verificadas · Papel Letter"] = new(
                "Automatyczny zapis · Baza lokalna · Bez internetu · Sprawdzone kopie · Papier Letter",
                "Automatic saving · Local database · Offline · Verified backups · Letter paper",
                "Enregistrement automatique · Base locale · Hors ligne · Sauvegardes vérifiées · Papier Letter"),

            ["Idioma"] = new("Język", "Language", "Langue"),
            ["Idioma de la interfaz"] = new("Język interfejsu", "Interface language", "Langue de l’interface"),
            ["Elija el idioma de la aplicación"] = new("Wybierz język programu", "Choose the application language", "Choisissez la langue de l’application"),
            ["El idioma se aplicará inmediatamente."] = new("Język zostanie zastosowany natychmiast.", "The language will be applied immediately.", "La langue sera appliquée immédiatement."),
            ["Aplicar idioma"] = new("Zastosuj język", "Apply language", "Appliquer la langue"),
            ["El idioma seleccionado ya está activo."] = new("Wybrany język jest już aktywny.", "The selected language is already active.", "La langue sélectionnée est déjà active."),
            ["Versión"] = new("Wersja", "Version", "Version"),
            ["Configuración guardada."] = new("Ustawienia zostały zapisane.", "Settings saved.", "Configuration enregistrée."),
            ["Aplicación para la gestión de libros sacramentales parroquiales."] = new("Program do prowadzenia parafialnych ksiąg sakramentalnych.", "Application for managing parish sacramental registers.", "Application de gestion des registres sacramentels paroissiaux."),
            ["Fecha de publicación"] = new("Data wydania", "Release date", "Date de publication"),
            ["Autor y contacto"] = new("Autor i kontakt", "Author and contact", "Auteur et contact"),
            ["Autor"] = new("Autor", "Author", "Auteur"),
            ["Sitio web"] = new("Strona internetowa", "Website", "Site web"),
            ["Correo electrónico"] = new("Adres e-mail", "Email", "Adresse e-mail"),
            ["Puede seleccionar y copiar la dirección web o el correo. La aplicación no abre conexiones automáticamente."] = new("Adres strony lub e-mail można zaznaczyć i skopiować. Program nie otwiera połączeń automatycznie.", "You can select and copy the website or email address. The application does not open connections automatically.", "Vous pouvez sélectionner et copier l’adresse du site ou l’adresse e-mail. L’application n’ouvre aucune connexion automatiquement."),
            ["Privacidad y funcionamiento"] = new("Prywatność i działanie", "Privacy and operation", "Confidentialité et fonctionnement"),
            ["La aplicación funciona sin conexión a internet y guarda la base de datos localmente en este Mac."] = new("Program działa bez połączenia z internetem i przechowuje bazę danych lokalnie na tym Macu.", "The application works offline and stores the database locally on this Mac.", "L’application fonctionne hors ligne et conserve la base de données localement sur ce Mac."),
            ["La aplicación funciona sin conexión a internet y guarda la base de datos localmente en este dispositivo."] = new("Program działa bez połączenia z internetem i przechowuje bazę danych lokalnie na tym urządzeniu.", "The application works offline and stores the database locally on this device.", "L’application fonctionne hors ligne et conserve la base de données localement sur cet appareil."),
            ["Las copias de seguridad y los documentos generados permanecen bajo el control de la parroquia."] = new("Kopie bezpieczeństwa i wygenerowane dokumenty pozostają pod kontrolą parafii.", "Backups and generated documents remain under the parish’s control.", "Les sauvegardes et les documents générés restent sous le contrôle de la paroisse."),
            ["Soporte y errores"] = new("Pomoc i błędy", "Support and errors", "Assistance et erreurs"),
            ["Al comunicar un problema, indique el número de versión y adjunte el registro de errores si está disponible."] = new("Zgłaszając problem, podaj numer wersji i dołącz dziennik błędów, jeśli jest dostępny.", "When reporting a problem, provide the version number and attach the error log if available.", "Pour signaler un problème, indiquez le numéro de version et joignez le journal d’erreurs s’il est disponible."),
            ["Registro de errores"] = new("Dziennik błędów", "Error log", "Journal d’erreurs"),

            ["Datos de la parroquia"] = new("Dane parafii", "Parish details", "Données de la paroisse"),
            ["Nombre de la parroquia *"] = new("Nazwa parafii *", "Parish name *", "Nom de la paroisse *"),
            ["Nombre *"] = new("Nazwa *", "Name *", "Nom *"),
            ["Diócesis, arquidiócesis o vicariato *"] = new("Diecezja, archidiecezja lub wikariat *", "Diocese, archdiocese or vicariate *", "Diocèse, archidiocèse ou vicariat *"),
            ["Diócesis o vicariato *"] = new("Diecezja lub wikariat *", "Diocese or vicariate *", "Diocèse ou vicariat *"),
            ["Ciudad *"] = new("Miejscowość *", "City *", "Ville *"),
            ["Ciudad"] = new("Miejscowość", "City", "Ville"),
            ["Departamento"] = new("Departament/region", "State/region", "Département/région"),
            ["País *"] = new("Kraj *", "Country *", "Pays *"),
            ["País"] = new("Kraj", "Country", "Pays"),
            ["Dirección"] = new("Adres", "Address", "Adresse"),
            ["Teléfono"] = new("Telefon", "Phone", "Téléphone"),
            ["Correo"] = new("E-mail", "Email", "E-mail"),
            ["Párroco *"] = new("Proboszcz *", "Parish priest *", "Curé *"),
            ["Párroco"] = new("Proboszcz", "Parish priest", "Curé"),
            ["Administrador"] = new("Administrator", "Administrator", "Administrateur"),
            ["Nombre completo *"] = new("Imię i nazwisko *", "Full name *", "Nom complet *"),
            ["Nombre completo"] = new("Imię i nazwisko", "Full name", "Nom complet"),
            ["Nombre de usuario *"] = new("Nazwa użytkownika *", "Username *", "Nom d’utilisateur *"),
            ["Nombre de usuario"] = new("Nazwa użytkownika", "Username", "Nom d’utilisateur"),
            ["Usuario"] = new("Użytkownik", "Username", "Utilisateur"),
            ["Contraseña"] = new("Hasło", "Password", "Mot de passe"),
            ["Contraseña (mínimo 8 caracteres) *"] = new("Hasło (minimum 8 znaków) *", "Password (at least 8 characters) *", "Mot de passe (8 caractères minimum) *"),
            ["Repetir contraseña *"] = new("Powtórz hasło *", "Repeat password *", "Répéter le mot de passe *"),
            ["Guardar y continuar"] = new("Zapisz i kontynuuj", "Save and continue", "Enregistrer et continuer"),
            ["Configure la parroquia y cree la primera cuenta."] = new("Skonfiguruj parafię i utwórz pierwsze konto.", "Configure the parish and create the first account.", "Configurez la paroisse et créez le premier compte."),
            ["Los datos se guardarán únicamente en este Mac. El papel inicial será Letter."] = new("Dane będą przechowywane wyłącznie na tym Macu. Domyślny format papieru to Letter.", "Data will be stored only on this Mac. The default paper size is Letter.", "Les données seront conservées uniquement sur ce Mac. Le format de papier par défaut est Letter."),
            ["Los datos se guardarán únicamente en este dispositivo. El papel inicial será Letter."] = new("Dane będą przechowywane wyłącznie na tym urządzeniu. Domyślny format papieru to Letter.", "Data will be stored only on this device. The default paper size is Letter.", "Les données seront conservées uniquement sur cet appareil. Le format de papier par défaut est Letter."),
            ["Complete todos los campos marcados con *."] = new("Uzupełnij wszystkie pola oznaczone *.", "Complete all fields marked with *.", "Remplissez tous les champs marqués d’un *."),
            ["Las contraseñas no coinciden."] = new("Hasła nie są jednakowe.", "Passwords do not match.", "Les mots de passe ne correspondent pas."),
            ["Iniciar sesión"] = new("Zaloguj", "Sign in", "Se connecter"),
            ["Usuario o contraseña incorrectos."] = new("Nieprawidłowa nazwa użytkownika lub hasło.", "Incorrect username or password.", "Nom d’utilisateur ou mot de passe incorrect."),

            ["Buscar"] = new("Szukaj", "Search", "Rechercher"),
            ["Seleccionar"] = new("Wybierz", "Select", "Sélectionner"),
            ["Seleccionar persona"] = new("Wybierz osobę", "Select person", "Sélectionner une personne"),
            ["Seleccionar persona existente"] = new("Wybierz istniejącą osobę", "Select an existing person", "Sélectionner une personne existante"),
            ["Buscar / seleccionar persona"] = new("Wyszukaj / wybierz osobę", "Search / select person", "Rechercher / sélectionner une personne"),
            ["Nombre, apellido o padres"] = new("Imię, nazwisko lub rodzice", "Name, surname or parents", "Prénom, nom ou parents"),
            ["Nombre, apellido, libro o número"] = new("Imię, nazwisko, księga lub numer", "Name, surname, book or number", "Prénom, nom, registre ou numéro"),
            ["Nueva persona"] = new("Nowa osoba", "New person", "Nouvelle personne"),
            ["Nueva ficha de persona"] = new("Nowa karta osoby", "New person record", "Nouvelle fiche de personne"),
            ["Editar ficha de persona"] = new("Edytuj kartę osoby", "Edit person record", "Modifier la fiche de personne"),
            ["Editar persona"] = new("Edytuj osobę", "Edit person", "Modifier la personne"),
            ["Abrir ficha"] = new("Otwórz kartę", "Open record", "Ouvrir la fiche"),
            ["Ficha de persona"] = new("Karta osoby", "Person record", "Fiche de personne"),
            ["Datos personales"] = new("Dane osobowe", "Personal details", "Données personnelles"),
            ["Sacramentos relacionados"] = new("Powiązane sakramenty", "Related sacraments", "Sacrements associés"),
            ["Abrir partida seleccionada"] = new("Otwórz wybrany akt", "Open selected record", "Ouvrir l’acte sélectionné"),
            ["Seleccione primero una partida de la lista."] = new("Najpierw wybierz akt z listy.", "Select a record from the list first.", "Sélectionnez d’abord un acte dans la liste."),
            ["Una ficha relaciona el Bautismo, la Confirmación y el Matrimonio de la misma persona."] = new("Jedna karta łączy chrzest, bierzmowanie i małżeństwo tej samej osoby.", "One record links the Baptism, Confirmation and Marriage of the same person.", "Une fiche relie le Baptême, la Confirmation et le Mariage d’une même personne."),

            ["Nueva partida de Bautismo"] = new("Nowy akt chrztu", "New Baptism record", "Nouvel acte de Baptême"),
            ["Nueva partida de Confirmación"] = new("Nowy akt bierzmowania", "New Confirmation record", "Nouvel acte de Confirmation"),
            ["Nueva partida de Matrimonio"] = new("Nowy akt małżeństwa", "New Marriage record", "Nouvel acte de Mariage"),
            ["Nueva Confirmación"] = new("Nowe bierzmowanie", "New Confirmation", "Nouvelle Confirmation"),
            ["Nuevo Matrimonio"] = new("Nowe małżeństwo", "New Marriage", "Nouveau Mariage"),
            ["Entrada grupal de Confirmaciones"] = new("Grupowe wprowadzanie bierzmowań", "Batch Confirmation entry", "Saisie groupée des Confirmations"),
            ["Entrada grupal"] = new("Wprowadzanie grupowe", "Batch entry", "Saisie groupée"),
            ["Editar partida"] = new("Edytuj akt", "Edit record", "Modifier l’acte"),
            ["Editar partida de Bautismo"] = new("Edytuj akt chrztu", "Edit Baptism record", "Modifier l’acte de Baptême"),
            ["Editar partida de Confirmación"] = new("Edytuj akt bierzmowania", "Edit Confirmation record", "Modifier l’acte de Confirmation"),
            ["Editar partida de Matrimonio"] = new("Edytuj akt małżeństwa", "Edit Marriage record", "Modifier l’acte de Mariage"),
            ["Partida de Bautismo"] = new("Akt chrztu", "Baptism record", "Acte de Baptême"),
            ["Partida de Confirmación"] = new("Akt bierzmowania", "Confirmation record", "Acte de Confirmation"),
            ["Partida de Matrimonio"] = new("Akt małżeństwa", "Marriage record", "Acte de Mariage"),
            ["Abrir partida"] = new("Otwórz akt", "Open record", "Ouvrir l’acte"),
            ["Abrir PDF para imprimir"] = new("Otwórz PDF do wydruku", "Open PDF for printing", "Ouvrir le PDF pour l’impression"),
            ["Preparar certificado"] = new("Przygotuj certyfikat", "Prepare certificate", "Préparer le certificat"),
            ["Certificación completa"] = new("Pełne świadectwo", "Full certificate", "Certificat complet"),
            ["Certificado breve"] = new("Skrócone świadectwo", "Short certificate", "Certificat abrégé"),
            ["Incluir anotaciones"] = new("Dołącz adnotacje", "Include annotations", "Inclure les annotations"),
            ["Registro de expedición"] = new("Rejestr wydania dokumentu", "Issue register", "Registre de délivrance"),
            ["Finalidad"] = new("Cel wydania", "Purpose", "Objet"),
            ["Número de copias"] = new("Liczba kopii", "Number of copies", "Nombre de copies"),
            ["Importe u ofrenda"] = new("Opłata lub ofiara", "Fee or offering", "Frais ou offrande"),

            ["Acciones rápidas"] = new("Szybkie działania", "Quick actions", "Actions rapides"),
            ["Referencia"] = new("Odniesienie", "Reference", "Référence"),
            ["Libro *"] = new("Księga *", "Book *", "Registre *"),
            ["Código o número *"] = new("Kod lub numer *", "Code or number *", "Code ou numéro *"),
            ["Código"] = new("Kod", "Code", "Code"),
            ["Título"] = new("Tytuł", "Title", "Titre"),
            ["Año inicial"] = new("Rok początkowy", "Start year", "Année initiale"),
            ["Año final"] = new("Rok końcowy", "End year", "Année finale"),
            ["Años"] = new("Lata", "Years", "Années"),
            ["Fecha de apertura"] = new("Data otwarcia", "Opening date", "Date d’ouverture"),
            ["Estado del libro"] = new("Stan księgi", "Book status", "État du registre"),
            ["Nuevo libro"] = new("Nowa księga", "New book", "Nouveau registre"),
            ["Cerrar / reabrir libro"] = new("Zamknij / otwórz ponownie księgę", "Close / reopen book", "Clore / rouvrir le registre"),
            ["Índice alfabético"] = new("Indeks alfabetyczny", "Alphabetical index", "Index alphabétique"),
            ["Partidas"] = new("Akty", "Records", "Actes"),
            ["Número"] = new("Numer", "Number", "Numéro"),
            ["Número *"] = new("Numer *", "Number *", "Numéro *"),
            ["Número de partida *"] = new("Numer aktu *", "Record number *", "Numéro d’acte *"),
            ["Primer número"] = new("Pierwszy numer", "First number", "Premier numéro"),
            ["Primer número *"] = new("Pierwszy numer *", "First number *", "Premier numéro *"),
            ["Folio"] = new("Karta/strona", "Folio/page", "Folio/page"),
            ["Folio/página"] = new("Karta/strona", "Folio/page", "Folio/page"),
            ["Borrador"] = new("Wersja robocza", "Draft", "Brouillon"),
            ["Borradores"] = new("Wersje robocze", "Drafts", "Brouillons"),
            ["Aprobado"] = new("Zatwierdzony", "Approved", "Approuvé"),
            ["Anulado"] = new("Unieważniony", "Annulled", "Annulé"),
            ["Pendiente"] = new("Oczekujące", "Pending", "En attente"),
            ["Realizado"] = new("Wykonane", "Completed", "Réalisé"),
            ["Abierto"] = new("Otwarta", "Open", "Ouvert"),
            ["Cerrado"] = new("Zamknięta", "Closed", "Fermé"),
            ["Aprobar"] = new("Zatwierdź", "Approve", "Approuver"),
            ["Anular"] = new("Unieważnij", "Annul", "Annuler"),
            ["Historial"] = new("Historia", "History", "Historique"),
            ["Historial de cambios"] = new("Historia zmian", "Change history", "Historique des modifications"),
            ["Guardar borrador"] = new("Zapisz wersję roboczą", "Save draft", "Enregistrer le brouillon"),
            ["Guardar cambios"] = new("Zapisz zmiany", "Save changes", "Enregistrer les modifications"),
            ["Guardar"] = new("Zapisz", "Save", "Enregistrer"),
            ["Editar"] = new("Edytuj", "Edit", "Modifier"),
            ["Cerrar"] = new("Zamknij", "Close", "Fermer"),
            ["Cancelar"] = new("Anuluj", "Cancel", "Annuler"),
            ["Aceptar"] = new("OK", "OK", "OK"),
            ["Continuar"] = new("Kontynuuj", "Continue", "Continuer"),
            ["Actualizar"] = new("Odśwież", "Refresh", "Actualiser"),
            ["Crear partidas"] = new("Utwórz akty", "Create records", "Créer les actes"),

            ["Identidad"] = new("Dane osoby", "Identity", "Identité"),
            ["Ubicación e identidad"] = new("Położenie i dane osoby", "Location and identity", "Emplacement et identité"),
            ["Libro y persona"] = new("Księga i osoba", "Book and person", "Registre et personne"),
            ["Libro y celebración"] = new("Księga i celebracja", "Book and celebration", "Registre et célébration"),
            ["Primer nombre *"] = new("Pierwsze imię *", "First name *", "Premier prénom *"),
            ["Otros nombres"] = new("Pozostałe imiona", "Other names", "Autres prénoms"),
            ["Apellido paterno *"] = new("Pierwsze nazwisko *", "Paternal surname *", "Nom paternel *"),
            ["Apellido paterno"] = new("Pierwsze nazwisko", "Paternal surname", "Nom paternel"),
            ["Apellido materno"] = new("Drugie nazwisko", "Maternal surname", "Nom maternel"),
            ["Sexo"] = new("Płeć", "Sex", "Sexe"),
            ["Masculino"] = new("Mężczyzna", "Male", "Masculin"),
            ["Femenino"] = new("Kobieta", "Female", "Féminin"),
            ["Fecha de nacimiento"] = new("Data urodzenia", "Date of birth", "Date de naissance"),
            ["Lugar de nacimiento"] = new("Miejsce urodzenia", "Place of birth", "Lieu de naissance"),
            ["Nacimiento"] = new("Urodzenie", "Birth", "Naissance"),
            ["Nacimiento y Bautismo"] = new("Urodzenie i chrzest", "Birth and Baptism", "Naissance et Baptême"),
            ["Fecha de Bautismo"] = new("Data chrztu", "Date of Baptism", "Date du Baptême"),
            ["Lugar de Bautismo"] = new("Miejsce chrztu", "Place of Baptism", "Lieu du Baptême"),
            ["Fecha de Confirmación"] = new("Data bierzmowania", "Date of Confirmation", "Date de Confirmation"),
            ["Lugar de Confirmación"] = new("Miejsce bierzmowania", "Place of Confirmation", "Lieu de Confirmation"),
            ["Fecha del Matrimonio"] = new("Data małżeństwa", "Date of Marriage", "Date du Mariage"),
            ["Lugar del Matrimonio"] = new("Miejsce małżeństwa", "Place of Marriage", "Lieu du Mariage"),
            ["Fecha"] = new("Data", "Date", "Date"),
            ["Lugar"] = new("Miejsce", "Place", "Lieu"),
            ["Fecha y lugar"] = new("Data i miejsce", "Date and place", "Date et lieu"),
            ["Fecha y lugar de nacimiento"] = new("Data i miejsce urodzenia", "Date and place of birth", "Date et lieu de naissance"),
            ["Fecha y lugar de Bautismo"] = new("Data i miejsce chrztu", "Date and place of Baptism", "Date et lieu du Baptême"),
            ["Fecha y lugar de Confirmación"] = new("Data i miejsce bierzmowania", "Date and place of Confirmation", "Date et lieu de Confirmation"),
            ["Fecha y lugar del Matrimonio"] = new("Data i miejsce małżeństwa", "Date and place of Marriage", "Date et lieu du Mariage"),
            ["Familia"] = new("Rodzina", "Family", "Famille"),
            ["Persona y familia"] = new("Osoba i rodzina", "Person and family", "Personne et famille"),
            ["Padre"] = new("Ojciec", "Father", "Père"),
            ["Madre"] = new("Matka", "Mother", "Mère"),
            ["Padrino"] = new("Ojciec chrzestny", "Godfather", "Parrain"),
            ["Madrina"] = new("Matka chrzestna", "Godmother", "Marraine"),
            ["Padrinos"] = new("Rodzice chrzestni", "Sponsors", "Parrains"),
            ["Nombres del padre"] = new("Imiona ojca", "Father’s names", "Prénoms du père"),
            ["Nombres de la madre"] = new("Imiona matki", "Mother’s names", "Prénoms de la mère"),
            ["Nombre completo del padrino"] = new("Imię i nazwisko ojca chrzestnego", "Godfather’s full name", "Nom complet du parrain"),
            ["Nombre completo de la madrina"] = new("Imię i nazwisko matki chrzestnej", "Godmother’s full name", "Nom complet de la marraine"),
            ["Ministro"] = new("Szafarz", "Minister", "Ministre"),
            ["Obispo o ministro"] = new("Biskup lub szafarz", "Bishop or minister", "Évêque ou ministre"),
            ["Padrino o madrina"] = new("Świadek bierzmowania", "Sponsor", "Parrain ou marraine"),
            ["Parroquia de Bautismo"] = new("Parafia chrztu", "Parish of Baptism", "Paroisse du Baptême"),
            ["Parroquia de preparación"] = new("Parafia przygotowania", "Preparation parish", "Paroisse de préparation"),
            ["Referencia del Bautismo"] = new("Dane chrztu", "Baptism reference", "Référence du Baptême"),
            ["Número de partida de Bautismo"] = new("Numer aktu chrztu", "Baptism record number", "Numéro de l’acte de Baptême"),
            ["Folio de Bautismo"] = new("Karta/strona chrztu", "Baptism folio", "Folio du Baptême"),
            ["Primer contrayente"] = new("Pierwszy małżonek", "First spouse", "Premier conjoint"),
            ["Segundo contrayente"] = new("Drugi małżonek", "Second spouse", "Deuxième conjoint"),
            ["Celebración"] = new("Celebracja", "Celebration", "Célébration"),
            ["Celebración canónica"] = new("Celebracja kanoniczna", "Canonical celebration", "Célébration canonique"),
            ["Estado civil anterior"] = new("Poprzedni stan cywilny", "Previous civil status", "État civil antérieur"),
            ["Domicilio"] = new("Miejsce zamieszkania", "Domicile", "Domicile"),
            ["Primer testigo"] = new("Pierwszy świadek", "First witness", "Premier témoin"),
            ["Segundo testigo"] = new("Drugi świadek", "Second witness", "Deuxième témoin"),
            ["Testigos"] = new("Świadkowie", "Witnesses", "Témoins"),
            ["Ministro asistente"] = new("Asystujący duchowny", "Assisting minister", "Ministre assistant"),
            ["Sacerdote o diácono asistente"] = new("Asystujący kapłan lub diakon", "Assisting priest or deacon", "Prêtre ou diacre assistant"),
            ["Delegación canónica"] = new("Delegacja kanoniczna", "Canonical delegation", "Délégation canonique"),
            ["Amonestaciones o licencia"] = new("Zapowiedzi lub zezwolenie", "Banns or permission", "Bans ou autorisation"),
            ["Dispensas"] = new("Dyspensy", "Dispensations", "Dispenses"),
            ["Expediente matrimonial"] = new("Protokół przedmałżeński", "Marriage preparation file", "Dossier matrimonial"),
            ["Referencia civil"] = new("Odniesienie cywilne", "Civil reference", "Référence civile"),
            ["Referencia del registro civil"] = new("Dane rejestru cywilnego", "Civil register reference", "Référence de l’état civil"),
            ["Observaciones"] = new("Uwagi", "Notes", "Observations"),
            ["Notas"] = new("Uwagi", "Notes", "Notes"),
            ["Opcional"] = new("Opcjonalnie", "Optional", "Facultatif"),

            ["Nueva anotación"] = new("Nowa adnotacja", "New annotation", "Nouvelle annotation"),
            ["Nueva anotación marginal"] = new("Nowa adnotacja marginalna", "New marginal annotation", "Nouvelle annotation marginale"),
            ["Anotaciones marginales"] = new("Adnotacje marginalne", "Marginal annotations", "Annotations marginales"),
            ["Matrimonio (solo anotación)"] = new("Małżeństwo (tylko adnotacja)", "Marriage (annotation only)", "Mariage (annotation uniquement)"),
            ["Profesión religiosa"] = new("Śluby zakonne", "Religious profession", "Profession religieuse"),
            ["Ordenación"] = new("Święcenia", "Ordination", "Ordination"),
            ["Tipo *"] = new("Rodzaj *", "Type *", "Type *"),
            ["Fecha del evento"] = new("Data wydarzenia", "Event date", "Date de l’événement"),
            ["Parroquia o institución"] = new("Parafia lub instytucja", "Parish or institution", "Paroisse ou institution"),
            ["Cónyuge (solo Matrimonio)"] = new("Małżonek (tylko małżeństwo)", "Spouse (Marriage only)", "Conjoint (Mariage uniquement)"),
            ["Referencia del documento"] = new("Odniesienie dokumentu", "Document reference", "Référence du document"),
            ["Texto oficial *"] = new("Tekst urzędowy *", "Official text *", "Texte officiel *"),
            ["Guardar anotación"] = new("Zapisz adnotację", "Save annotation", "Enregistrer l’annotation"),

            ["Importar / Exportar Excel"] = new("Import / Eksport Excel", "Excel import / export", "Import / export Excel"),
            ["Seleccionar archivo Excel"] = new("Wybierz plik Excel", "Select Excel file", "Sélectionner un fichier Excel"),
            ["Importar"] = new("Importuj", "Import", "Importer"),
            ["Exportar"] = new("Eksportuj", "Export", "Exporter"),
            ["Exportar toda la base a Excel"] = new("Eksportuj całą bazę do Excela", "Export the entire database to Excel", "Exporter toute la base vers Excel"),
            ["Guardar plantilla"] = new("Zapisz szablon", "Save template", "Enregistrer le modèle"),
            ["Vista previa de importación"] = new("Podgląd importu", "Import preview", "Aperçu de l’importation"),
            ["Solo se importarán las filas válidas."] = new("Zaimportowane zostaną tylko poprawne wiersze.", "Only valid rows will be imported.", "Seules les lignes valides seront importées."),
            ["No cambie los nombres de las columnas. Una persona ocupa una fila. Fechas: AAAA-MM-DD."] = new("Nie zmieniaj nazw kolumn. Jedna osoba zajmuje jeden wiersz. Daty: RRRR-MM-DD.", "Do not change column names. One person per row. Dates: YYYY-MM-DD.", "Ne modifiez pas les noms de colonnes. Une personne par ligne. Dates : AAAA-MM-JJ."),
            ["Crea un solo archivo con las hojas Bautismos, Confirmaciones, Matrimonios y Libros."] = new("Tworzy jeden plik z arkuszami Chrzty, Bierzmowania, Małżeństwa i Księgi.", "Creates one file with Baptisms, Confirmations, Marriages and Books sheets.", "Crée un fichier avec les feuilles Baptêmes, Confirmations, Mariages et Registres."),
            ["Excel sirve para intercambiar y revisar datos. La recuperación completa se realiza desde una copia .db."] = new("Excel służy do wymiany i kontroli danych. Pełne odtworzenie wykonuje się z kopii .db.", "Excel is for exchanging and reviewing data. Full recovery uses a .db backup.", "Excel sert à échanger et contrôler les données. La restauration complète utilise une sauvegarde .db."),
            ["La base completa se exportó correctamente a Excel."] = new("Cała baza została poprawnie wyeksportowana do Excela.", "The entire database was exported to Excel.", "Toute la base a été exportée vers Excel."),

            ["Estadísticas sacramentales"] = new("Statystyki sakramentów", "Sacramental statistics", "Statistiques sacramentelles"),
            ["Los datos proceden directamente de las partidas; las partidas anuladas no se cuentan."] = new("Dane pochodzą bezpośrednio z aktów; akty unieważnione nie są liczone.", "Figures come directly from records; annulled records are excluded.", "Les données proviennent des actes ; les actes annulés ne sont pas comptés."),
            ["Control de calidad de los datos"] = new("Kontrola jakości danych", "Data quality control", "Contrôle de la qualité des données"),
            ["No se encontraron errores."] = new("Nie znaleziono błędów.", "No errors found.", "Aucune erreur trouvée."),
            ["Borradores pendientes"] = new("Oczekujące wersje robocze", "Pending drafts", "Brouillons en attente"),
            ["Revise y apruebe o anule los registros pendientes."] = new("Sprawdź i zatwierdź lub unieważnij oczekujące wpisy.", "Review and approve or annul pending records.", "Vérifiez et approuvez ou annulez les actes en attente."),
            ["Fechas sacramentales ausentes"] = new("Brakujące daty sakramentów", "Missing sacramental dates", "Dates sacramentelles manquantes"),
            ["Complete la fecha cuando conste en el libro."] = new("Uzupełnij datę, jeśli znajduje się w księdze.", "Complete the date when it appears in the book.", "Complétez la date lorsqu’elle figure dans le registre."),
            ["Posibles personas duplicadas"] = new("Możliwe powielone osoby", "Possible duplicate people", "Personnes potentiellement en double"),
            ["Compare las fichas antes de crear nuevas partidas."] = new("Porównaj karty przed utworzeniem nowych aktów.", "Compare person records before creating new sacramental records.", "Comparez les fiches avant de créer de nouveaux actes."),
            ["Avisos a otras parroquias pendientes"] = new("Oczekujące zawiadomienia do innych parafii", "Pending notices to other parishes", "Avis en attente pour d’autres paroisses"),
            ["Imprima o entregue los avisos y márquelos como realizados."] = new("Wydrukuj lub przekaż zawiadomienia i oznacz je jako wykonane.", "Print or deliver notices and mark them completed.", "Imprimez ou remettez les avis et marquez-les comme réalisés."),
            ["Libros sin año inicial"] = new("Księgi bez roku początkowego", "Books without a start year", "Registres sans année initiale"),
            ["Complete el rango cronológico para facilitar búsquedas e índices."] = new("Uzupełnij zakres lat, aby ułatwić wyszukiwanie i indeksowanie.", "Complete the date range to improve searches and indexes.", "Complétez la période pour faciliter les recherches et les index."),
            ["Posibles huecos en la numeración"] = new("Możliwe luki w numeracji", "Possible numbering gaps", "Lacunes possibles dans la numérotation"),
            ["Revise los índices de los libros; los números «bis» o con letra se verifican manualmente."] = new("Sprawdź indeksy ksiąg; numery „bis” i numery z literami wymagają kontroli ręcznej.", "Review book indexes; “bis” or lettered numbers require manual checking.", "Vérifiez les index ; les numéros « bis » ou avec lettre doivent être contrôlés manuellement."),

            ["Parroquia"] = new("Parafia", "Parish", "Paroisse"),
            ["Sacerdotes"] = new("Duchowni", "Clergy", "Prêtres"),
            ["Nuevo sacerdote"] = new("Nowy duchowny", "New clergy member", "Nouveau membre du clergé"),
            ["Lista celebrantes históricos y actuales."] = new("Lista obecnych i dawnych celebransów.", "List of current and former celebrants.", "Liste des célébrants actuels et anciens."),
            ["Función"] = new("Funkcja", "Role", "Fonction"),
            ["Orden o congregación"] = new("Zakon lub zgromadzenie", "Order or congregation", "Ordre ou congrégation"),
            ["Párroco, vicario…"] = new("Proboszcz, wikariusz…", "Parish priest, vicar…", "Curé, vicaire…"),
            ["Usuarios (máximo 5)"] = new("Użytkownicy (maksymalnie 5)", "Users (maximum 5)", "Utilisateurs (maximum 5)"),
            ["Gestión de perfiles de usuario"] = new("Zarządzanie profilami użytkowników", "User profile management", "Gestion des profils utilisateurs"),
            ["Puede crear hasta cinco perfiles, cambiar sus permisos, restablecer contraseñas, bloquear el acceso o eliminar una cuenta."] = new(
                "Możesz utworzyć do pięciu profili, zmieniać ich uprawnienia, resetować hasła, blokować dostęp lub usuwać konto.",
                "You can create up to five profiles, change permissions, reset passwords, block access or delete an account.",
                "Vous pouvez créer jusqu’à cinq profils, modifier les autorisations, réinitialiser les mots de passe, bloquer l’accès ou supprimer un compte."),
            ["Administrador: acceso completo. Secretaría: edición y documentos. Consulta: solo lectura."] = new(
                "Administrator: pełny dostęp. Kancelaria: edycja i dokumenty. Tylko odczyt: przeglądanie danych.",
                "Administrator: full access. Office: editing and documents. Read-only: viewing data.",
                "Administrateur : accès complet. Secrétariat : modification et documents. Consultation : lecture seule."),
            ["Nuevo usuario"] = new("Nowy użytkownik", "New user", "Nouvel utilisateur"),
            ["Crear usuario"] = new("Utwórz użytkownika", "Create user", "Créer l’utilisateur"),
            ["Editar perfil"] = new("Edytuj profil", "Edit profile", "Modifier le profil"),
            ["Editar perfil de usuario"] = new("Edycja profilu użytkownika", "Edit user profile", "Modifier le profil utilisateur"),
            ["Guardar perfil"] = new("Zapisz profil", "Save profile", "Enregistrer le profil"),
            ["Nueva contraseña (dejar en blanco para conservarla)"] = new(
                "Nowe hasło (pozostaw puste, aby zachować obecne)",
                "New password (leave blank to keep the current one)",
                "Nouveau mot de passe (laisser vide pour conserver l’actuel)"),
            ["Repetir nueva contraseña"] = new("Powtórz nowe hasło", "Repeat new password", "Répéter le nouveau mot de passe"),
            ["Rol *"] = new("Rola *", "Role *", "Rôle *"),
            ["Secretaría"] = new("Kancelaria", "Office", "Secrétariat"),
            ["Consulta"] = new("Tylko odczyt", "Read-only", "Consultation"),
            ["Bloquear / activar seleccionado"] = new("Zablokuj / aktywuj wybranego", "Block / activate selected", "Bloquer / activer la sélection"),
            ["Eliminar perfil"] = new("Usuń profil", "Delete profile", "Supprimer le profil"),
            ["Eliminar perfil de usuario"] = new("Usuwanie profilu użytkownika", "Delete user profile", "Supprimer le profil utilisateur"),
            ["¿Eliminar el perfil de {0}? Sus registros históricos conservarán el nombre del usuario."] = new(
                "Usunąć profil „{0}”? Wpisy historyczne zachowają nazwę użytkownika.",
                "Delete the profile for {0}? Historical records will retain the user’s name.",
                "Supprimer le profil de {0} ? Les enregistrements historiques conserveront le nom de l’utilisateur."),
            ["Seleccione un perfil de usuario."] = new("Wybierz profil użytkownika.", "Select a user profile.", "Sélectionnez un profil utilisateur."),
            ["Perfil creado correctamente."] = new("Profil został utworzony.", "Profile created.", "Profil créé."),
            ["Perfil actualizado correctamente."] = new("Profil został zaktualizowany.", "Profile updated.", "Profil mis à jour."),
            ["Perfil bloqueado correctamente."] = new("Profil został zablokowany.", "Profile blocked.", "Profil bloqué."),
            ["Perfil activado correctamente."] = new("Profil został aktywowany.", "Profile activated.", "Profil activé."),
            ["Perfil eliminado correctamente."] = new("Profil został usunięty.", "Profile deleted.", "Profil supprimé."),
            ["Activo"] = new("Aktywny", "Active", "Actif"),
            ["Bloqueado"] = new("Zablokowany", "Blocked", "Bloqué"),
            ["Histórico"] = new("Historyczny", "Historical", "Historique"),
            ["Copias de seguridad"] = new("Kopie bezpieczeństwa", "Backups", "Sauvegardes"),
            ["Guardar copia de seguridad"] = new("Zapisz kopię bezpieczeństwa", "Save backup", "Enregistrer une sauvegarde"),
            ["Restaurar copia .db"] = new("Odtwórz kopię .db", "Restore .db backup", "Restaurer une sauvegarde .db"),
            ["Restaurar copia de seguridad"] = new("Odtwórz kopię bezpieczeństwa", "Restore backup", "Restaurer une sauvegarde"),
            ["Se crea una copia automática diaria y se conservan las 30 últimas. Las copias se verifican antes de aceptar su restauración."] = new("Codziennie powstaje automatyczna kopia; przechowywanych jest 30 ostatnich. Kopie są sprawdzane przed odtworzeniem.", "A daily backup is created and the latest 30 are retained. Backups are verified before restoration.", "Une sauvegarde quotidienne est créée et les 30 dernières sont conservées. Elles sont vérifiées avant restauration."),
            ["Guardar configuración"] = new("Zapisz ustawienia", "Save settings", "Enregistrer la configuration"),
            ["Configuración guardada. El encabezado se actualizará al reiniciar."] = new("Ustawienia zapisane. Nagłówek zostanie odświeżony po ponownym uruchomieniu.", "Settings saved. The header will update after restart.", "Configuration enregistrée. L’en-tête sera actualisé au redémarrage."),

            ["Documentos expedidos"] = new("Wydane dokumenty", "Issued documents", "Documents délivrés"),
            ["Avisos sacramentales pendientes"] = new("Oczekujące zawiadomienia sakramentalne", "Pending sacramental notices", "Avis sacramentels en attente"),
            ["Avisos a otras parroquias"] = new("Zawiadomienia do innych parafii", "Notices to other parishes", "Avis aux autres paroisses"),
            ["Abrir aviso PDF"] = new("Otwórz zawiadomienie PDF", "Open notice PDF", "Ouvrir l’avis PDF"),
            ["Marcar aviso como realizado"] = new("Oznacz zawiadomienie jako wykonane", "Mark notice completed", "Marquer l’avis comme réalisé"),
            ["El programa no envía nada por internet. El aviso puede imprimirse o entregarse manualmente."] = new("Program nie wysyła niczego przez internet. Zawiadomienie można wydrukować lub przekazać ręcznie.", "The program sends nothing over the internet. The notice can be printed or delivered manually.", "Le programme n’envoie rien par Internet. L’avis peut être imprimé ou remis manuellement."),
            ["No consta"] = new("Brak danych", "Not recorded", "Non renseigné"),
            ["No constan anotaciones marginales."] = new("Brak adnotacji marginalnych.", "No marginal annotations recorded.", "Aucune annotation marginale."),
            ["Sistema"] = new("System", "System", "Système"),
            ["No se pudo abrir esta sección"] = new("Nie udało się otworzyć tej sekcji", "This section could not be opened", "Impossible d’ouvrir cette section"),
            ["Los datos no se han eliminado. Puede abrir otra sección del menú."] = new("Dane nie zostały usunięte. Możesz otworzyć inną sekcję menu.", "No data was deleted. You can open another menu section.", "Aucune donnée n’a été supprimée. Vous pouvez ouvrir une autre section du menu."),
            ["Sus datos no se han eliminado. El detalle técnico se guardó localmente para poder corregir el problema."] = new("Dane nie zostały usunięte. Szczegóły techniczne zapisano lokalnie, aby można było naprawić problem.", "Your data was not deleted. Technical details were saved locally so the problem can be fixed.", "Vos données n’ont pas été supprimées. Les détails techniques ont été enregistrés localement afin de corriger le problème."),
            ["El PDF se abrió en Vista Previa. Use Archivo → Imprimir o ⌘P."] = new("PDF otwarto w Podglądzie. Użyj Plik → Drukuj lub ⌘P.", "The PDF opened in Preview. Use File → Print or ⌘P.", "Le PDF s’est ouvert dans Aperçu. Utilisez Fichier → Imprimer ou ⌘P."),
            ["El PDF se abrió en Vista Previa y quedó registrado."] = new("PDF otwarto w Podglądzie i zapisano jego wydanie.", "The PDF opened in Preview and its issue was recorded.", "Le PDF s’est ouvert dans Aperçu et sa délivrance a été enregistrée."),
            ["El PDF se abrió en la aplicación predeterminada. Use la opción Imprimir."] = new("PDF otwarto w domyślnym programie. Użyj opcji Drukuj.", "The PDF opened in the default application. Use the Print option.", "Le PDF s’est ouvert dans l’application par défaut. Utilisez l’option Imprimer."),
            ["El PDF se abrió en la aplicación predeterminada y quedó registrado."] = new("PDF otwarto w domyślnym programie i zapisano jego wydanie.", "The PDF opened in the default application and its issue was recorded.", "Le PDF s’est ouvert dans l’application par défaut et sa délivrance a été enregistrée."),

            ["Actualizar controles"] = new("Odśwież kontrolę", "Refresh checks", "Actualiser les contrôles"),
            ["Base de datos"] = new("Baza danych", "Database", "Base de données"),
            ["Base de datos de Registro Parroquial"] = new("Baza danych Rejestru Parafialnego", "Parish Register database", "Base de données du Registre Paroissial"),
            ["Busque antes de crear una ficha nueva para evitar duplicados."] = new("Przed utworzeniem nowej karty wyszukaj osobę, aby uniknąć duplikatów.", "Search before creating a new person record to avoid duplicates.", "Effectuez une recherche avant de créer une nouvelle fiche afin d’éviter les doublons."),
            ["Crear de todos modos"] = new("Utwórz mimo to", "Create anyway", "Créer quand même"),
            ["Crear ficha"] = new("Utwórz kartę", "Create record", "Créer la fiche"),
            ["Cree y seleccione un libro de Confirmaciones."] = new("Utwórz i wybierz księgę bierzmowań.", "Create and select a Confirmation book.", "Créez et sélectionnez un registre de Confirmations."),
            ["Cree y seleccione un libro de Matrimonios."] = new("Utwórz i wybierz księgę małżeństw.", "Create and select a Marriage book.", "Créez et sélectionnez un registre de Mariages."),
            ["Editar Confirmación"] = new("Edytuj bierzmowanie", "Edit Confirmation", "Modifier la Confirmation"),
            ["Editar Matrimonio"] = new("Edytuj małżeństwo", "Edit Marriage", "Modifier le Mariage"),
            ["Ejemplo: Bautismos 1998–2001"] = new("Przykład: Chrzty 1998–2001", "Example: Baptisms 1998–2001", "Exemple : Baptêmes 1998–2001"),
            ["Ejemplo: Libro 12"] = new("Przykład: Księga 12", "Example: Book 12", "Exemple : Registre 12"),
            ["Ejemplo: trámite matrimonial"] = new("Przykład: przygotowanie do małżeństwa", "Example: marriage procedure", "Exemple : dossier de mariage"),
            ["El año final no puede ser anterior al inicial."] = new("Rok końcowy nie może być wcześniejszy niż początkowy.", "The end year cannot be earlier than the start year.", "L’année finale ne peut pas précéder l’année initiale."),
            ["Estado"] = new("Status", "Status", "État"),
            ["Estos datos se guardarán cuando se genere el certificado."] = new("Dane zostaną zapisane podczas generowania certyfikatu.", "These details will be saved when the certificate is generated.", "Ces données seront enregistrées lors de la génération du certificat."),
            ["Excel"] = new("Excel", "Excel", "Excel"),
            ["Fecha Bautismo"] = new("Data chrztu", "Baptism date", "Date du Baptême"),
            ["Fecha nacimiento"] = new("Data urodzenia", "Birth date", "Date de naissance"),
            ["Filtrar personas"] = new("Filtruj osoby", "Filter people", "Filtrer les personnes"),
            ["Guardar archivo Excel"] = new("Zapisz plik Excel", "Save Excel file", "Enregistrer le fichier Excel"),
            ["Guardar de todos modos"] = new("Zapisz mimo to", "Save anyway", "Enregistrer quand même"),
            ["Importa las filas verificadas de Bautismos, Confirmaciones y Matrimonios. Las partidas nuevas siempre se guardan como borradores."] = new("Importuje sprawdzone wiersze chrztów, bierzmowań i małżeństw. Nowe akty są zawsze zapisywane jako wersje robocze.", "Imports verified Baptism, Confirmation and Marriage rows. New records are always saved as drafts.", "Importe les lignes vérifiées des Baptêmes, Confirmations et Mariages. Les nouveaux actes sont toujours enregistrés comme brouillons."),
            ["Importar libros"] = new("Importuj księgi", "Import books", "Importer les registres"),
            ["Indique el código o número del libro."] = new("Podaj kod lub numer księgi.", "Enter the book code or number.", "Indiquez le code ou le numéro du registre."),
            ["LIBROS"] = new("KSIĘGI", "BOOKS", "REGISTRES"),
            ["La copia se restauró correctamente. Reinicie la aplicación."] = new("Kopia została poprawnie odtworzona. Uruchom program ponownie.", "The backup was restored. Restart the application.", "La sauvegarde a été restaurée. Redémarrez l’application."),
            ["La partida se guardó como borrador y quedó vinculada a la ficha de persona."] = new("Akt zapisano jako wersję roboczą i powiązano z kartą osoby.", "The record was saved as a draft and linked to the person record.", "L’acte a été enregistré comme brouillon et relié à la fiche de la personne."),
            ["La plantilla se guardó correctamente."] = new("Szablon został zapisany.", "The template was saved.", "Le modèle a été enregistré."),
            ["Libro de Bautismo"] = new("Księga chrztów", "Baptism book", "Registre des Baptêmes"),
            ["Los avisos no modifican registros automáticamente. Sirven para revisar posibles omisiones, duplicados y tareas pendientes."] = new("Zawiadomienia nie zmieniają automatycznie wpisów. Pomagają sprawdzać możliwe braki, duplikaty i oczekujące zadania.", "Notices do not change records automatically. They help review possible omissions, duplicates and pending tasks.", "Les avis ne modifient pas automatiquement les actes. Ils servent à vérifier les omissions, doublons et tâches en attente."),
            ["Los años deben ser números válidos."] = new("Lata muszą być poprawnymi liczbami.", "Years must be valid numbers.", "Les années doivent être des nombres valides."),
            ["Los datos actuales serán sustituidos por la copia seleccionada. Guarde antes una copia manual."] = new("Obecne dane zostaną zastąpione wybraną kopią. Najpierw zapisz kopię ręczną.", "Current data will be replaced by the selected backup. Save a manual backup first.", "Les données actuelles seront remplacées par la sauvegarde sélectionnée. Enregistrez d’abord une sauvegarde manuelle."),
            ["Lugar Bautismo"] = new("Miejsce chrztu", "Baptism place", "Lieu du Baptême"),
            ["Lugar nacimiento"] = new("Miejsce urodzenia", "Birth place", "Lieu de naissance"),
            ["Motivo de la anulación"] = new("Powód unieważnienia", "Reason for annulment", "Motif de l’annulation"),
            ["Motivo de la modificación *"] = new("Powód zmiany *", "Reason for change *", "Motif de la modification *"),
            ["Motivo del cambio *"] = new("Powód zmiany *", "Reason for change *", "Motif de la modification *"),
            ["Motivo obligatorio"] = new("Powód jest wymagany", "Reason required", "Motif obligatoire"),
            ["No se ha seleccionado una persona."] = new("Nie wybrano osoby.", "No person selected.", "Aucune personne sélectionnée."),
            ["No se pudo abrir esta pantalla"] = new("Nie udało się otworzyć tego ekranu", "This screen could not be opened", "Impossible d’ouvrir cet écran"),
            ["Nombre"] = new("Imię/nazwa", "Name", "Nom"),
            ["Nombres del padrino o madrina"] = new("Imiona świadka bierzmowania", "Sponsor’s names", "Prénoms du parrain ou de la marraine"),
            ["Nueva partida"] = new("Nowy akt", "New record", "Nouvel acte"),
            ["Nuevo Bautismo"] = new("Nowy chrzest", "New Baptism", "Nouveau Baptême"),
            ["Padres"] = new("Rodzice", "Parents", "Parents"),
            ["Posible duplicado"] = new("Możliwy duplikat", "Possible duplicate", "Doublon possible"),
            ["Posibles duplicados"] = new("Możliwe duplikaty", "Possible duplicates", "Doublons possibles"),
            ["Primero cree y seleccione un libro."] = new("Najpierw utwórz i wybierz księgę.", "Create and select a book first.", "Créez et sélectionnez d’abord un registre."),
            ["Restaurar"] = new("Odtwórz", "Restore", "Restaurer"),
            ["Restaurar copia"] = new("Odtwórz kopię", "Restore backup", "Restaurer la sauvegarde"),
            ["Revisiones"] = new("Kontrole", "Reviews", "Révisions"),
            ["Seleccione al menos una persona."] = new("Wybierz co najmniej jedną osobę.", "Select at least one person.", "Sélectionnez au moins une personne."),
            ["Seleccione la persona confirmada."] = new("Wybierz bierzmowaną osobę.", "Select the person being confirmed.", "Sélectionnez la personne confirmée."),
            ["Seleccione un aviso."] = new("Wybierz zawiadomienie.", "Select a notice.", "Sélectionnez un avis."),
            ["Seleccione un libro."] = new("Wybierz księgę.", "Select a book.", "Sélectionnez un registre."),
            ["Seleccione una partida."] = new("Wybierz akt.", "Select a record.", "Sélectionnez un acte."),
            ["Seleccione una persona de la lista."] = new("Wybierz osobę z listy.", "Select a person from the list.", "Sélectionnez une personne dans la liste."),
            ["Seleccione varias personas. Se aplicarán la misma fecha, lugar y ministro; los números se asignarán consecutivamente."] = new("Wybierz kilka osób. Zostaną użyte ta sama data, miejsce i szafarz, a numery będą nadawane kolejno.", "Select several people. The same date, place and minister will be used; numbers will be assigned consecutively.", "Sélectionnez plusieurs personnes. La même date, le même lieu et le même ministre seront appliqués ; les numéros seront attribués consécutivement."),
            ["Si el Bautismo está en esta base, la anotación marginal se creará automáticamente. Si pertenece a otra parroquia, se preparará un aviso pendiente."] = new("Jeżeli chrzest znajduje się w tej bazie, adnotacja marginalna zostanie utworzona automatycznie. W przeciwnym razie powstanie zawiadomienie do innej parafii.", "If the Baptism is in this database, a marginal annotation will be created automatically. Otherwise, a notice for the other parish will be prepared.", "Si le Baptême figure dans cette base, une annotation marginale sera créée automatiquement. Sinon, un avis pour l’autre paroisse sera préparé."),
            ["Soltero/a, viudo/a…"] = new("Kawaler/panna, wdowiec/wdowa…", "Single, widowed…", "Célibataire, veuf/veuve…"),
            ["Volver a Bautismos"] = new("Wróć do chrztów", "Back to Baptisms", "Retour aux Baptêmes"),
            ["Ya existe un libro con ese código."] = new("Księga o tym kodzie już istnieje.", "A book with this code already exists.", "Un registre portant ce code existe déjà."),
            ["Idioma no permitido."] = new("Nieobsługiwany język.", "Unsupported language.", "Langue non prise en charge."),
            ["La parroquia ya está configurada."] = new("Parafia została już skonfigurowana.", "The parish is already configured.", "La paroisse est déjà configurée."),
            ["La contraseña debe tener al menos 8 caracteres."] = new("Hasło musi mieć co najmniej 8 znaków.", "The password must contain at least 8 characters.", "Le mot de passe doit comporter au moins 8 caractères."),
            ["No se encontró la configuración parroquial."] = new("Nie znaleziono konfiguracji parafii.", "Parish settings were not found.", "La configuration de la paroisse est introuvable."),
            ["Indique el número de partida."] = new("Podaj numer aktu.", "Enter the record number.", "Indiquez le numéro de l’acte."),
            ["Indique el primer nombre."] = new("Podaj pierwsze imię.", "Enter the first name.", "Indiquez le premier prénom."),
            ["Indique el apellido paterno."] = new("Podaj pierwsze nazwisko.", "Enter the paternal surname.", "Indiquez le nom paternel."),
            ["No se encontró la partida seleccionada."] = new("Nie znaleziono wybranego aktu.", "The selected record was not found.", "L’acte sélectionné est introuvable."),
            ["Seleccione un archivo para la copia de seguridad."] = new("Wybierz plik kopii bezpieczeństwa.", "Select a backup file.", "Sélectionnez un fichier de sauvegarde."),
            ["La copia se creó, pero no superó la verificación de integridad."] = new("Kopia została utworzona, ale nie przeszła kontroli integralności.", "The backup was created but failed integrity verification.", "La sauvegarde a été créée mais a échoué au contrôle d’intégrité."),
            ["No se encontró la partida."] = new("Nie znaleziono aktu.", "The record was not found.", "L’acte est introuvable."),
            ["Indique el motivo de la modificación."] = new("Podaj powód zmiany.", "Enter the reason for the change.", "Indiquez le motif de la modification."),
            ["Número, primer nombre y apellido paterno son obligatorios."] = new("Numer, pierwsze imię i pierwsze nazwisko są wymagane.", "Number, first name and paternal surname are required.", "Le numéro, le premier prénom et le nom paternel sont obligatoires."),
            ["Estado no permitido."] = new("Nieobsługiwany status.", "Unsupported status.", "État non autorisé."),
            ["Indique el motivo de la anulación."] = new("Podaj powód unieważnienia.", "Enter the reason for annulment.", "Indiquez le motif de l’annulation."),
            ["Tipo de anotación no permitido."] = new("Nieobsługiwany rodzaj adnotacji.", "Unsupported annotation type.", "Type d’annotation non autorisé."),
            ["Escriba el texto oficial de la anotación."] = new("Wpisz oficjalny tekst adnotacji.", "Enter the official annotation text.", "Saisissez le texte officiel de l’annotation."),
            ["Nombre, jurisdicción, ciudad y párroco son obligatorios."] = new("Nazwa, diecezja, miejscowość i proboszcz są wymagani.", "Name, jurisdiction, city and parish priest are required.", "Le nom, la juridiction, la ville et le curé sont obligatoires."),
            ["El límite es de cinco usuarios."] = new("Limit wynosi pięciu użytkowników.", "The limit is five users.", "La limite est de cinq utilisateurs."),
            ["Rol no permitido."] = new("Nieobsługiwana rola.", "Unsupported role.", "Rôle non autorisé."),
            ["El nombre completo y el nombre de usuario son obligatorios."] = new("Imię i nazwisko oraz nazwa użytkownika są wymagane.", "Full name and username are required.", "Le nom complet et le nom d’utilisateur sont obligatoires."),
            ["Ya existe un usuario con ese nombre."] = new("Użytkownik o tej nazwie już istnieje.", "A user with that username already exists.", "Un utilisateur portant ce nom existe déjà."),
            ["No se encontró el perfil de usuario."] = new("Nie znaleziono profilu użytkownika.", "User profile not found.", "Profil utilisateur introuvable."),
            ["Solo un administrador puede gestionar usuarios."] = new("Tylko administrator może zarządzać użytkownikami.", "Only an administrator can manage users.", "Seul un administrateur peut gérer les utilisateurs."),
            ["No puede quitarse a sí mismo los permisos de administrador."] = new("Nie możesz odebrać sobie uprawnień administratora.", "You cannot remove your own administrator permissions.", "Vous ne pouvez pas retirer vos propres droits d’administrateur."),
            ["No puede bloquear su propia cuenta."] = new("Nie możesz zablokować własnego konta.", "You cannot block your own account.", "Vous ne pouvez pas bloquer votre propre compte."),
            ["No puede eliminar su propia cuenta."] = new("Nie możesz usunąć własnego konta.", "You cannot delete your own account.", "Vous ne pouvez pas supprimer votre propre compte."),
            ["Debe quedar al menos un administrador activo."] = new("Co najmniej jeden administrator musi pozostać aktywny.", "At least one active administrator must remain.", "Au moins un administrateur actif doit rester."),
            ["Indique el nombre del sacerdote."] = new("Podaj imię i nazwisko duchownego.", "Enter the clergy member’s name.", "Indiquez le nom du prêtre."),
            ["La copia seleccionada está dañada."] = new("Wybrana kopia jest uszkodzona.", "The selected backup is damaged.", "La sauvegarde sélectionnée est endommagée."),
            ["Indique el código del libro."] = new("Podaj kod księgi.", "Enter the book code.", "Indiquez le code du registre."),
            ["No se encontró el libro."] = new("Nie znaleziono księgi.", "The book was not found.", "Le registre est introuvable."),
            ["No se encontró la persona."] = new("Nie znaleziono osoby.", "The person was not found.", "La personne est introuvable."),
            ["Persona no válida."] = new("Nieprawidłowa osoba.", "Invalid person.", "Personne non valide."),
            ["Indique el motivo del cambio."] = new("Podaj powód zmiany.", "Enter the reason for the change.", "Indiquez le motif de la modification."),
            ["Para la entrada grupal el primer número debe ser entero."] = new("Przy wprowadzaniu grupowym pierwszy numer musi być liczbą całkowitą.", "For batch entry, the first number must be an integer.", "Pour la saisie groupée, le premier numéro doit être un entier."),
            ["El libro no corresponde al sacramento seleccionado."] = new("Księga nie odpowiada wybranemu sakramentowi.", "The book does not match the selected sacrament.", "Le registre ne correspond pas au sacrement sélectionné."),
            ["El libro está cerrado y no admite nuevas partidas."] = new("Księga jest zamknięta i nie przyjmuje nowych aktów.", "The book is closed and does not accept new records.", "Le registre est clos et n’accepte pas de nouveaux actes."),
            ["Primer nombre y apellido paterno son obligatorios."] = new("Pierwsze imię i pierwsze nazwisko są wymagane.", "First name and paternal surname are required.", "Le premier prénom et le nom paternel sont obligatoires."),
            ["Tipo de libro no permitido."] = new("Nieobsługiwany rodzaj księgi.", "Unsupported book type.", "Type de registre non autorisé."),
            ["debe tener el formato AAAA-MM-DD."] = new("musi mieć format RRRR-MM-DD.", "must use the YYYY-MM-DD format.", "doit respecter le format AAAA-MM-JJ."),
            ["Nombre y apellido del "] = new("Imię i nazwisko osoby: ", "Name and surname of ", "Nom et prénom de "),
            ["No se pudo crear la plantilla:\n"] = new("Nie udało się utworzyć szablonu:\n", "The template could not be created:\n", "Impossible de créer le modèle :\n"),
            ["No se pudo exportar:\n"] = new("Nie udało się wyeksportować danych:\n", "Export failed:\n", "Échec de l’exportation :\n"),
            ["No se pudo generar el documento: "] = new("Nie udało się wygenerować dokumentu: ", "The document could not be generated: ", "Impossible de générer le document : "),
            ["No se pudo guardar la copia:\n"] = new("Nie udało się zapisać kopii:\n", "The backup could not be saved:\n", "Impossible d’enregistrer la sauvegarde :\n"),
            ["No se pudo importar:\n"] = new("Nie udało się zaimportować danych:\n", "Import failed:\n", "Échec de l’importation :\n"),
            ["No se pudo preparar el aviso:\n"] = new("Nie udało się przygotować zawiadomienia:\n", "The notice could not be prepared:\n", "Impossible de préparer l’avis :\n"),
            ["No se pudo restaurar:\n"] = new("Nie udało się odtworzyć kopii:\n", "Restore failed:\n", "Échec de la restauration :\n"),
            ["La copia se guardó y verificó correctamente:\n"] = new("Kopia została zapisana i sprawdzona:\n", "The backup was saved and verified:\n", "La sauvegarde a été enregistrée et vérifiée :\n"),
            ["Detalle guardado en:\n"] = new("Szczegóły zapisano w:\n", "Details saved at:\n", "Détails enregistrés dans :\n"),
            ["Registro del error:\n"] = new("Dziennik błędu:\n", "Error log:\n", "Journal d’erreur :\n"),
            ["Importación terminada:\n"] = new("Import zakończony:\n", "Import completed:\n", "Importation terminée :\n"),
            ["Ya existe una ficha parecida:\n\n"] = new("Istnieje już podobna karta:\n\n", "A similar person record already exists:\n\n", "Une fiche similaire existe déjà :\n\n"),
            ["Vinculado con la ficha: "] = new("Powiązano z kartą: ", "Linked to person record: ", "Lié à la fiche : "),
            ["Nuevo libro de "] = new("Nowa księga: ", "New book: ", "Nouveau registre : "),
            ["Libros de "] = new("Księgi: ", "Books: ", "Registres : "),
            ["Índice — "] = new("Indeks — ", "Index — ", "Index — "),
            ["Aprobación administrativa"] = new("Zatwierdzenie administracyjne", "Administrative approval", "Approbation administrative"),
            ["Errores"] = new("Błędy", "Errors", "Erreurs"),
            ["cerrar"] = new("zamknąć", "close", "clore"),
            ["reabrir"] = new("otworzyć ponownie", "reopen", "rouvrir"),
            ["No consta"] = new("Brak danych", "Not recorded", "Non renseigné"),
            ["sin fecha"] = new("bez daty", "no date", "sans date"),
            ["fecha/lugar no consignado"] = new("brak daty/miejsca", "date/place not recorded", "date/lieu non renseigné"),
            ["Partida {0} — {1}"] = new("Akt {0} — {1}", "Record {0} — {1}", "Acte {0} — {1}"),
            ["Confirmación {0} — {1}"] = new("Bierzmowanie {0} — {1}", "Confirmation {0} — {1}", "Confirmation {0} — {1}"),
            ["Matrimonio {0} — {1}"] = new("Małżeństwo {0} — {1}", "Marriage {0} — {1}", "Mariage {0} — {1}"),
            ["No se pudo generar el documento: {0}"] = new("Nie udało się wygenerować dokumentu: {0}", "The document could not be generated: {0}", "Impossible de générer le document : {0}"),
            ["Registro del error:\n{0}"] = new("Dziennik błędu:\n{0}", "Error log:\n{0}", "Journal d’erreur :\n{0}"),
            ["Detalle guardado en:\n{0}"] = new("Szczegóły zapisano w:\n{0}", "Details saved at:\n{0}", "Détails enregistrés dans :\n{0}"),
            ["{0} · Nacimiento: {1}"] = new("{0} · Urodzenie: {1}", "{0} · Birth: {1}", "{0} · Naissance : {1}"),
            ["{0} · Nacimiento: {1} · Sacramentos: {2}"] = new("{0} · Urodzenie: {1} · Sakramenty: {2}", "{0} · Birth: {1} · Sacraments: {2}", "{0} · Naissance : {1} · Sacrements : {2}"),
            ["Vinculado con la ficha: {0}"] = new("Powiązano z kartą: {0}", "Linked to person record: {0}", "Lié à la fiche : {0}"),
            ["Vinculado con una ficha de persona."] = new("Powiązano z kartą osoby.", "Linked to a person record.", "Lié à une fiche de personne."),
            ["Nuevo libro de {0}"] = new("Nowa księga: {0}", "New {0} book", "Nouveau registre de {0}"),
            ["Libros de {0}"] = new("Księgi: {0}", "{0} books", "Registres de {0}"),
            ["¿Desea {0} el libro {1}?"] = new("Czy chcesz {0} księgę {1}?", "Do you want to {0} book {1}?", "Voulez-vous {0} le registre {1} ?"),
            ["Índice — {0}"] = new("Indeks — {0}", "Index — {0}", "Index — {0}"),
            ["Libro {0}, folio {1}"] = new("Księga {0}, karta {1}", "Book {0}, folio {1}", "Registre {0}, folio {1}"),
            ["Ya existen fichas parecidas:\n\n{0}\n\n¿Crear otra ficha de todos modos?"] = new("Istnieją już podobne karty:\n\n{0}\n\nCzy mimo to utworzyć kolejną kartę?", "Similar person records already exist:\n\n{0}\n\nCreate another record anyway?", "Des fiches similaires existent déjà :\n\n{0}\n\nCréer tout de même une autre fiche ?"),
            ["Ya existe una ficha parecida:\n\n{0}\n\n¿Guardar una nueva partida y ficha de todos modos?"] = new("Istnieje już podobna karta:\n\n{0}\n\nCzy mimo to zapisać nowy akt i kartę?", "A similar person record already exists:\n\n{0}\n\nSave a new record and person entry anyway?", "Une fiche similaire existe déjà :\n\n{0}\n\nEnregistrer tout de même un nouvel acte et une nouvelle fiche ?"),
            ["La copia se guardó y verificó correctamente:\n{0}"] = new("Kopia została zapisana i sprawdzona:\n{0}", "The backup was saved and verified:\n{0}", "La sauvegarde a été enregistrée et vérifiée :\n{0}"),
            ["No se pudo guardar la copia:\n{0}"] = new("Nie udało się zapisać kopii:\n{0}", "The backup could not be saved:\n{0}", "Impossible d’enregistrer la sauvegarde :\n{0}"),
            ["No se pudo restaurar:\n{0}"] = new("Nie udało się odtworzyć kopii:\n{0}", "Restore failed:\n{0}", "Échec de la restauration :\n{0}"),
            ["No se pudo crear la plantilla:\n{0}"] = new("Nie udało się utworzyć szablonu:\n{0}", "The template could not be created:\n{0}", "Impossible de créer le modèle :\n{0}"),
            ["No se pudo exportar:\n{0}"] = new("Nie udało się wyeksportować danych:\n{0}", "Export failed:\n{0}", "Échec de l’exportation :\n{0}"),
            ["No se pudo importar:\n{0}"] = new("Nie udało się zaimportować danych:\n{0}", "Import failed:\n{0}", "Échec de l’importation :\n{0}"),
            ["No se pudo preparar el aviso:\n{0}"] = new("Nie udało się przygotować zawiadomienia:\n{0}", "The notice could not be prepared:\n{0}", "Impossible de préparer l’avis :\n{0}"),
            ["Importación terminada:\nBautismos: {0}\nConfirmaciones: {1}\nMatrimonios: {2}"] = new("Import zakończony:\nChrzty: {0}\nBierzmowania: {1}\nMałżeństwa: {2}", "Import completed:\nBaptisms: {0}\nConfirmations: {1}\nMarriages: {2}", "Importation terminée :\nBaptêmes : {0}\nConfirmations : {1}\nMariages : {2}"),
            ["Bautismos: {0}\nConfirmaciones: {1}\nMatrimonios: {2}\n{3}\n\nSolo se importarán las filas válidas."] = new("Chrzty: {0}\nBierzmowania: {1}\nMałżeństwa: {2}\n{3}\n\nZaimportowane zostaną tylko prawidłowe wiersze.", "Baptisms: {0}\nConfirmations: {1}\nMarriages: {2}\n{3}\n\nOnly valid rows will be imported.", "Baptêmes : {0}\nConfirmations : {1}\nMariages : {2}\n{3}\n\nSeules les lignes valides seront importées."),
            ["Errores: {0}\n{1}"] = new("Błędy: {0}\n{1}", "Errors: {0}\n{1}", "Erreurs : {0}\n{1}"),
            ["Base de datos de Custos"] = new("Baza danych Custos", "Custos database", "Base de données Custos"),
            ["Faltan columnas: {0}"] = new("Brakujące kolumny: {0}", "Missing columns: {0}", "Colonnes manquantes : {0}"),
            ["Fila {0}: faltan datos obligatorios."] = new("Wiersz {0}: brakuje wymaganych danych.", "Row {0}: required data is missing.", "Ligne {0} : des données obligatoires sont manquantes."),
            ["Fila {0}: la partida {1} / {2} ya existe."] = new("Wiersz {0}: akt {1} / {2} już istnieje.", "Row {0}: record {1} / {2} already exists.", "Ligne {0} : l’acte {1} / {2} existe déjà."),
            ["Fila {0}: partida duplicada en el archivo ({1} / {2})."] = new("Wiersz {0}: powtórzony akt w pliku ({1} / {2}).", "Row {0}: duplicate record in the file ({1} / {2}).", "Ligne {0} : acte en double dans le fichier ({1} / {2})."),
            ["Confirmaciones, fila {0}: faltan datos obligatorios."] = new("Bierzmowania, wiersz {0}: brakuje wymaganych danych.", "Confirmations, row {0}: required data is missing.", "Confirmations, ligne {0} : des données obligatoires sont manquantes."),
            ["Confirmaciones, fila {0}: partida duplicada ({1} / {2})."] = new("Bierzmowania, wiersz {0}: powtórzony akt ({1} / {2}).", "Confirmations, row {0}: duplicate record ({1} / {2}).", "Confirmations, ligne {0} : acte en double ({1} / {2})."),
            ["Matrimonios, fila {0}: faltan datos obligatorios."] = new("Małżeństwa, wiersz {0}: brakuje wymaganych danych.", "Marriages, row {0}: required data is missing.", "Mariages, ligne {0} : des données obligatoires sont manquantes."),
            ["Matrimonios, fila {0}: partida duplicada ({1} / {2})."] = new("Małżeństwa, wiersz {0}: powtórzony akt ({1} / {2}).", "Marriages, row {0}: duplicate record ({1} / {2}).", "Mariages, ligne {0} : acte en double ({1} / {2})."),
            ["{0}: faltan columnas: {1}"] = new("{0}: brakujące kolumny: {1}", "{0}: missing columns: {1}", "{0} : colonnes manquantes : {1}"),
            ["Fila {0}: {1} no es una fecha válida."] = new("Wiersz {0}: pole {1} nie zawiera prawidłowej daty.", "Row {0}: {1} is not a valid date.", "Ligne {0} : {1} n’est pas une date valide."),
            ["fecha de nacimiento"] = new("data urodzenia", "date of birth", "date de naissance"),
            ["fecha de Bautismo"] = new("data chrztu", "Baptism date", "date du Baptême"),
            ["fecha de Confirmación"] = new("data bierzmowania", "Confirmation date", "date de Confirmation"),
            ["fecha de Matrimonio"] = new("data małżeństwa", "Marriage date", "date du Mariage"),
            ["fecha de cierre"] = new("data zamknięcia", "closing date", "date de clôture"),
            ["fecha de apertura"] = new("data otwarcia", "opening date", "date d’ouverture"),
            ["primer contrayente"] = new("pierwszej strony", "first spouse", "premier conjoint"),
            ["segundo contrayente"] = new("drugiej strony", "second spouse", "second conjoint"),
            ["Created"] = new("Utworzono", "Created", "Créé"),
            ["Updated"] = new("Zaktualizowano", "Updated", "Mis à jour"),
            ["Closed"] = new("Zamknięto", "Closed", "Clos"),
            ["Reopened"] = new("Otwarto ponownie", "Reopened", "Rouvert"),
            ["Imported"] = new("Zaimportowano", "Imported", "Importé"),
            ["Libro cerrado"] = new("Księga zamknięta", "Book closed", "Registre clos"),
            ["Libro reabierto"] = new("Księga otwarta ponownie", "Book reopened", "Registre rouvert"),
            ["Importado desde Excel como Borrador"] = new("Zaimportowano z Excela jako szkic", "Imported from Excel as a draft", "Importé depuis Excel comme brouillon"),
            ["La {0} debe tener el formato AAAA-MM-DD."] = new("Pole „{0}” musi mieć format RRRR-MM-DD.", "The {0} must use the YYYY-MM-DD format.", "La {0} doit respecter le format AAAA-MM-JJ."),
            ["Nombre y apellido del {0} son obligatorios."] = new("Imię i nazwisko {0} są wymagane.", "The name and surname of the {0} are required.", "Le nom et le prénom du {0} sont obligatoires."),
            ["{0}    {1}    {2}    {3} partidas    {4}"] = new("{0}    {1}    {2}    {3} aktów    {4}", "{0}    {1}    {2}    {3} records    {4}", "{0}    {1}    {2}    {3} actes    {4}"),
            ["{0} · folio {1} · n.º {2}    {3}    Bautismo: {4}    {5}"] = new("{0} · karta {1} · nr {2}    {3}    Chrzest: {4}    {5}", "{0} · folio {1} · no. {2}    {3}    Baptism: {4}    {5}", "{0} · folio {1} · nº {2}    {3}    Baptême : {4}    {5}"),
            ["{0} · {1} · n.º {2} · folio {3} · {4} · {5}"] = new("{0} · {1} · nr {2} · karta {3} · {4} · {5}", "{0} · {1} · no. {2} · folio {3} · {4} · {5}", "{0} · {1} · nº {2} · folio {3} · {4} · {5}"),
            ["{0} · n.º {1} · folio {2} · {3}"] = new("{0} · nr {1} · karta {2} · {3}", "{0} · no. {1} · folio {2} · {3}", "{0} · nº {1} · folio {2} · {3}"),
            ["{0} · folio {1} · n.º {2}    {3}    {4}    {5}"] = new("{0} · karta {1} · nr {2}    {3}    {4}    {5}", "{0} · folio {1} · no. {2}    {3}    {4}    {5}", "{0} · folio {1} · nº {2}    {3}    {4}    {5}"),
            ["{0}    Bautismos: {1}    Confirmaciones: {2}    Matrimonios: {3}"] = new("{0}    Chrzty: {1}    Bierzmowania: {2}    Małżeństwa: {3}", "{0}    Baptisms: {1}    Confirmations: {2}    Marriages: {3}", "{0}    Baptêmes : {1}    Confirmations : {2}    Mariages : {3}"),
            ["{0} · {1} · {2} · {3} · {4} copia(s) · {5}"] = new("{0} · {1} · {2} · {3} · kopie: {4} · {5}", "{0} · {1} · {2} · {3} · copies: {4} · {5}", "{0} · {1} · {2} · {3} · copies : {4} · {5}"),
            ["Recibió el sacramento de la Confirmación el {0} en {1}, conferido por {2}."] = new("Przyjął/przyjęła sakrament bierzmowania dnia {0} w {1}, udzielony przez {2}.", "Received the sacrament of Confirmation on {0} at {1}, conferred by {2}.", "A reçu le sacrement de Confirmation le {0} à {1}, conféré par {2}."),
            ["Contrajo matrimonio con {0} el {1} en {2}."] = new("Zawarł/zawarła małżeństwo z {0} dnia {1} w {2}.", "Married {0} on {1} at {2}.", "A contracté mariage avec {0} le {1} à {2}."),

            ["CERTIFICACIÓN DE PARTIDA DE BAUTISMO"] = new("ŚWIADECTWO CHRZTU", "BAPTISM CERTIFICATE", "CERTIFICAT DE BAPTÊME"),
            ["CERTIFICACIÓN DE PARTIDA DE {0}"] = new("ŚWIADECTWO: {0}", "{0} CERTIFICATE", "CERTIFICAT DE {0}"),
            ["CONFIRMACIÓN"] = new("BIERZMOWANIE", "CONFIRMATION", "CONFIRMATION"),
            ["MATRIMONIO"] = new("MAŁŻEŃSTWO", "MARRIAGE", "MARIAGE"),
            ["CERTIFICA"] = new("ZAŚWIADCZA", "CERTIFIES", "CERTIFIE"),
            ["El suscrito responsable del archivo parroquial "] = new("Niżej podpisany odpowiedzialny za archiwum parafialne ", "The undersigned, responsible for the parish archive, ", "Le soussigné, responsable des archives paroissiales, "),
            [" que, según consta en el Libro de Bautismos, se encuentra inscrita la partida de:"] = new(" że zgodnie z księgą chrztów znajduje się w niej akt:", " that the Baptism register contains the following record:", " que le registre des Baptêmes contient l’acte suivant :"),
            [" que en el Libro de {0} consta:"] = new(" że w księdze {0} znajduje się zapis:", " that the {0} book contains the following record:", " que le registre de {0} contient l’acte suivant :"),
            ["ANOTACIONES MARGINALES"] = new("ADNOTACJE MARGINALNE", "MARGINAL ANNOTATIONS", "ANNOTATIONS MARGINALES"),
            ["La presente certificación es copia fiel de los datos que constan en el archivo parroquial."] = new("Niniejsze świadectwo jest wiernym odpisem danych znajdujących się w archiwum parafialnym.", "This certificate is a faithful copy of the information held in the parish archive.", "Le présent certificat est une copie fidèle des données conservées dans les archives paroissiales."),
            ["Documento generado por Registro Parroquial · "] = new("Dokument wygenerowany przez Rejestr Parafialny · ", "Document generated by Parish Register · ", "Document généré par Registre Paroissial · "),
            ["Documento generado por Custos · "] = new("Dokument wygenerowany przez Custos · ", "Document generated by Custos · ", "Document généré par Custos · "),
            ["(Sello)"] = new("(Pieczęć)", "(Seal)", "(Sceau)"),
            ["AVISO DE SACRAMENTO PARA ANOTACIÓN MARGINAL"] = new("ZAWIADOMIENIE O SAKRAMENCIE DO ADNOTACJI MARGINALNEJ", "SACRAMENT NOTICE FOR MARGINAL ANNOTATION", "AVIS DE SACREMENT POUR ANNOTATION MARGINALE"),
            ["A la parroquia: {0}"] = new("Do parafii: {0}", "To the parish: {0}", "À la paroisse : {0}"),
            ["Se ruega anotar al margen de la partida de Bautismo de la persona indicada el siguiente sacramento:"] = new("Prosimy o wpisanie na marginesie aktu chrztu wskazanej osoby następującego sakramentu:", "Please enter the following sacrament in the margin of the indicated person’s Baptism record:", "Veuillez inscrire le sacrement suivant en marge de l’acte de Baptême de la personne indiquée :"),
            ["Una vez realizada la anotación, consérvese este aviso conforme a las disposiciones del archivo parroquial."] = new("Po dokonaniu adnotacji należy zachować zawiadomienie zgodnie z zasadami archiwum parafialnego.", "After the annotation has been made, retain this notice according to parish archive rules.", "Après l’annotation, conservez cet avis conformément aux règles des archives paroissiales."),
            ["Aviso local n.º {0} · Generado sin conexión"] = new("Zawiadomienie lokalne nr {0} · Wygenerowano offline", "Local notice no. {0} · Generated offline", "Avis local nº {0} · Généré hors ligne"),
            ["Persona"] = new("Osoba", "Person", "Personne"),
            ["Sacramento"] = new("Sakrament", "Sacrament", "Sacrement")
        };
}
