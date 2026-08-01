using System.Diagnostics;

namespace RegistroParroquial.Services;

public static class DesktopLauncher
{
    public static void OpenFile(string path)
    {
        ProcessStartInfo startInfo;
        if (OperatingSystem.IsWindows())
        {
            startInfo = new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            };
        }
        else if (OperatingSystem.IsMacOS())
        {
            startInfo = new ProcessStartInfo
            {
                FileName = "open",
                UseShellExecute = false
            };
            startInfo.ArgumentList.Add(path);
        }
        else
        {
            startInfo = new ProcessStartInfo
            {
                FileName = "xdg-open",
                UseShellExecute = false
            };
            startInfo.ArgumentList.Add(path);
        }

        Process.Start(startInfo);
    }
}
