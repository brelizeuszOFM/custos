using System.Text;

namespace RegistroParroquial.Services;

public static class ErrorLog
{
    public static string LogPath
    {
        get
        {
            var directory = OperatingSystem.IsMacOS()
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Library", "Logs", "RegistroParroquial")
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "RegistroParroquial", "Logs");
            return Path.Combine(directory, "errores.log");
        }
    }

    public static void Write(Exception exception, string context)
    {
        try
        {
            var path = LogPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var text = new StringBuilder()
                .AppendLine(new string('-', 72))
                .AppendLine(DateTimeOffset.Now.ToString("O"))
                .AppendLine(context)
                .AppendLine(exception.ToString())
                .ToString();
            File.AppendAllText(path, text);
        }
        catch
        {
            // Un fallo al escribir el registro nunca debe cerrar la aplicación.
        }
    }
}
