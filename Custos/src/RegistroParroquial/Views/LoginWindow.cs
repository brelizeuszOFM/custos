using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RegistroParroquial.Data;
using RegistroParroquial.Services;

namespace RegistroParroquial.Views;

public sealed class LoginWindow : LocalizedWindow
{
    public event Action<AuthenticatedUser>? LoginCompleted;
    private readonly TextBox _userName = Ui.TextBox("Usuario");
    private readonly TextBox _password = Ui.TextBox("Contraseña");
    private readonly TextBlock _error = new() { Foreground = Brushes.Firebrick };

    public LoginWindow()
    {
        var parish = Database.GetParish();
        Title = $"Iniciar sesión — {AppInfo.Name}";
        Width = 480;
        Height = 610;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Ui.PaperBrush;
        _password.PasswordChar = '●';

        var login = Ui.PrimaryButton("Iniciar sesión");
        login.HorizontalAlignment = HorizontalAlignment.Stretch;
        login.Click += (_, _) => SignIn();
        _password.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter) SignIn();
        };
        var language = new ComboBox
        {
            ItemsSource = Localization.Languages,
            SelectedItem = Localization.Languages.First(item =>
                item.Code == Localization.CurrentLanguage),
            MinHeight = 36
        };
        language.SelectionChanged += (_, _) =>
        {
            if (language.SelectedItem is not LanguageOption selected ||
                selected.Code == Localization.CurrentLanguage) return;
            Database.SetLanguage(selected.Code);
            Localization.SetLanguage(selected.Code);
            Localization.ApplyWindow(this);
        };

        Content = new Grid
        {
            Children =
            {
                new Border
                {
                    Width = 380,
                    Padding = new Thickness(30),
                    Background = Brushes.White,
                    BorderBrush = new SolidColorBrush(Color.Parse("#E5D9C7")),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new StackPanel
                    {
                        Children =
                        {
                            Ui.BrandIcon(88).Also(icon =>
                                icon.HorizontalAlignment = HorizontalAlignment.Center),
                            Ui.Heading(AppInfo.Name, 30).Also(heading =>
                            {
                                heading.HorizontalAlignment = HorizontalAlignment.Center;
                                heading.Margin = new Thickness(0, 8, 0, 5);
                            }),
                            new TextBlock
                            {
                                Text = "Archivo sacramental parroquial",
                                Foreground = Ui.GoldBrush,
                                FontWeight = FontWeight.SemiBold,
                                HorizontalAlignment = HorizontalAlignment.Center,
                                Margin = new Thickness(0, 0, 0, 10)
                            },
                            new TextBlock
                            {
                                Text = parish.Name,
                                FontSize = 16,
                                Foreground = Ui.InkBrush,
                                HorizontalAlignment = HorizontalAlignment.Center,
                                Margin = new Thickness(0, 0, 0, 20),
                                TextWrapping = TextWrapping.Wrap
                            },
                            Ui.Field("Usuario", _userName),
                            Ui.Field("Contraseña", _password),
                            Ui.Field("Idioma / Language / Język / Langue", language),
                            _error,
                            login
                        }
                    }
                }
            }
        };
    }

    private void SignIn()
    {
        var user = Database.Authenticate(_userName.Text ?? "", _password.Text ?? "");
        if (user is null)
        {
            _error.Text = "Usuario o contraseña incorrectos.";
            return;
        }
        LoginCompleted?.Invoke(user);
    }
}
