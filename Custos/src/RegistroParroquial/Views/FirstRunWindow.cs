using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RegistroParroquial.Data;
using RegistroParroquial.Services;

namespace RegistroParroquial.Views;

public sealed class FirstRunWindow : LocalizedWindow
{
    public event Action? ConfigurationCompleted;

    private readonly TextBox _parishName = Ui.TextBox();
    private readonly TextBox _jurisdiction = Ui.TextBox();
    private readonly TextBox _city = Ui.TextBox();
    private readonly TextBox _department = Ui.TextBox();
    private readonly TextBox _country = Ui.TextBox();
    private readonly TextBox _address = Ui.TextBox();
    private readonly TextBox _priest = Ui.TextBox();
    private readonly TextBox _displayName = Ui.TextBox();
    private readonly TextBox _userName = Ui.TextBox();
    private readonly TextBox _password = Ui.TextBox();
    private readonly TextBox _confirmation = Ui.TextBox();
    private readonly ComboBox _language = new()
    {
        ItemsSource = Localization.Languages,
        MinHeight = 36,
        MinWidth = 220
    };
    private readonly TextBlock _error = new() { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap };

    public FirstRunWindow()
    {
        Title = $"Configuración inicial — {AppInfo.Name}";
        Width = 840;
        Height = 760;
        MinWidth = 760;
        MinHeight = 650;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Ui.PaperBrush;
        _country.Text = "Bolivia";
        _password.PasswordChar = '●';
        _confirmation.PasswordChar = '●';
        _language.SelectedItem = Localization.Languages.First(item =>
            item.Code == Localization.CurrentLanguage);
        _language.SelectionChanged += (_, _) =>
        {
            if (_language.SelectedItem is not LanguageOption selected) return;
            Database.SetLanguage(selected.Code);
            Localization.SetLanguage(selected.Code);
            Localization.ApplyWindow(this);
        };

        var parish = new StackPanel
        {
            Children =
            {
                Ui.Heading("Datos de la parroquia", 20),
                Ui.Field("Nombre de la parroquia *", _parishName),
                Ui.Field("Diócesis, arquidiócesis o vicariato *", _jurisdiction),
                Ui.Field("Ciudad *", _city),
                Ui.Field("Departamento", _department),
                Ui.Field("País *", _country),
                Ui.Field("Dirección", _address),
                Ui.Field("Párroco *", _priest)
            }
        };
        var account = new StackPanel
        {
            Children =
            {
                Ui.Heading("Administrador", 20),
                Ui.Field("Nombre completo *", _displayName),
                Ui.Field("Nombre de usuario *", _userName),
                Ui.Field("Contraseña (mínimo 8 caracteres) *", _password),
                Ui.Field("Repetir contraseña *", _confirmation),
                new Border
                {
                    Background = new SolidColorBrush(Color.Parse("#EEE8DE")),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(14),
                    Margin = new Thickness(0, 16, 0, 0),
                    Child = new TextBlock
                    {
                        Text = "Los datos se guardarán únicamente en este dispositivo. El papel inicial será Letter.",
                        TextWrapping = TextWrapping.Wrap
                    }
                }
            }
        };

        var save = Ui.PrimaryButton("Guardar y continuar");
        save.Click += (_, _) => Save();
        Content = new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(44, 34),
                Children =
                {
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Margin = new Thickness(0, 0, 0, 24),
                        Children =
                        {
                            Ui.BrandIcon(76),
                            new StackPanel
                            {
                                Margin = new Thickness(16, 8, 0, 0),
                                Children =
                                {
                                    Ui.Heading(AppInfo.Name, 32).Also(heading =>
                                        heading.Margin = new Thickness(0, 0, 0, 4)),
                                    new TextBlock
                                    {
                                        Text = "Configure la parroquia y cree la primera cuenta.",
                                        FontSize = 16,
                                        Foreground = Ui.MutedBrush
                                    }
                                }
                            }
                        }
                    },
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Elija el idioma de la aplicación", 18),
                            Ui.Field("Idioma de la interfaz", _language),
                            new TextBlock
                            {
                                Text = "El idioma se aplicará inmediatamente.",
                                TextWrapping = TextWrapping.Wrap
                            }
                        }
                    }),
                    Ui.TwoColumns(parish, account),
                    _error,
                    new StackPanel
                    {
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Margin = new Thickness(0, 22, 0, 0),
                        Children = { save }
                    }
                }
            }
        };
    }

    private void Save()
    {
        _error.Text = "";
        if (new[] { _parishName.Text, _jurisdiction.Text, _city.Text, _country.Text,
                    _priest.Text, _displayName.Text, _userName.Text }
            .Any(string.IsNullOrWhiteSpace))
        {
            _error.Text = "Complete todos los campos marcados con *.";
            return;
        }
        if (_password.Text != _confirmation.Text)
        {
            _error.Text = "Las contraseñas no coinciden.";
            return;
        }
        try
        {
            if (_language.SelectedItem is LanguageOption language)
                Database.SetLanguage(language.Code);
            Database.ConfigureParish(
                _parishName.Text!, _jurisdiction.Text!, _city.Text!, _department.Text ?? "",
                _country.Text!, _address.Text ?? "", _priest.Text!, _userName.Text!,
                _displayName.Text!, _password.Text ?? "");
            ConfigurationCompleted?.Invoke();
        }
        catch (Exception ex)
        {
            _error.Text = ex.Message;
        }
    }
}
