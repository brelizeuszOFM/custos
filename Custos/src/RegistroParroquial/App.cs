using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using RegistroParroquial.Data;
using RegistroParroquial.Services;
using RegistroParroquial.Views;

namespace RegistroParroquial;

public sealed class App : Application
{
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            try
            {
                Database.Initialize();
                Localization.SetLanguage(Database.GetLanguage());
                if (!Database.IsConfigured())
                {
                    var setup = new FirstRunWindow();
                    setup.ConfigurationCompleted += () => ShowLogin(desktop, setup);
                    desktop.MainWindow = setup;
                }
                else
                {
                    ShowLogin(desktop);
                }
            }
            catch (Exception ex)
            {
                ShowFatalError(desktop, ex, "Inicialización de la base de datos");
            }
        }
        base.OnFrameworkInitializationCompleted();
    }

    private static void ShowLogin(
        IClassicDesktopStyleApplicationLifetime desktop,
        Avalonia.Controls.Window? previous = null)
    {
        var login = new LoginWindow();
        login.LoginCompleted += user => ShowMain(desktop, user, login);
        desktop.MainWindow = login;
        login.Show();
        previous?.Close();
    }

    private static void ShowMain(
        IClassicDesktopStyleApplicationLifetime desktop,
        AuthenticatedUser user,
        Avalonia.Controls.Window previous)
    {
        try
        {
            var main = new MainWindow(user);
            main.LogoutRequested += () => ShowLogin(desktop, main);
            main.LanguageChanged += () => ShowMain(desktop, user, main);
            desktop.MainWindow = main;
            main.Show();
            previous.Close();
        }
        catch (Exception ex)
        {
            ShowFatalError(desktop, ex, "Apertura de la ventana principal", previous);
        }
    }

    private static void ShowFatalError(
        IClassicDesktopStyleApplicationLifetime desktop, Exception exception,
        string context, Avalonia.Controls.Window? previous = null)
    {
        ErrorLog.Write(exception, context);
        var error = new StartupErrorWindow(exception.Message, ErrorLog.LogPath);
        desktop.MainWindow = error;
        error.Show();
        previous?.Close();
    }
}
