using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RegistroParroquial.Data;

namespace RegistroParroquial.Views;

public sealed class AddUserDialog : LocalizedWindow
{
    private readonly AuthenticatedUser _actingUser;
    private readonly UserRow? _existing;
    private readonly TextBox _name = Ui.TextBox();
    private readonly TextBox _user = Ui.TextBox();
    private readonly TextBox _password = Ui.TextBox();
    private readonly TextBox _passwordAgain = Ui.TextBox();
    private readonly ComboBox _role = new()
    {
        ItemsSource = new[] { "Secretaría", "Consulta", "Administrador" },
        SelectedIndex = 0, MinHeight = 36
    };
    private readonly TextBlock _error = new() { Foreground = Brushes.Firebrick };

    public AddUserDialog(AuthenticatedUser actingUser, UserRow? existing = null)
    {
        _actingUser = actingUser;
        _existing = existing;
        var editing = existing is not null;
        Title = editing ? "Editar perfil de usuario" : "Nuevo usuario";
        Width = 540; Height = editing ? 620 : 650; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        _password.PasswordChar = '●';
        _passwordAgain.PasswordChar = '●';
        if (existing is not null)
        {
            _name.Text = existing.DisplayName;
            _user.Text = existing.UserName;
            _role.SelectedItem = existing.Role;
        }

        var save = Ui.PrimaryButton(editing ? "Guardar perfil" : "Crear usuario");
        save.Click += (_, _) => Save();
        var cancel = new Button { Content = "Cancelar" };
        cancel.Click += (_, _) => Close(false);
        Content = new StackPanel
        {
            Margin = new Thickness(32),
            Children =
            {
                Ui.Heading(editing ? "Editar perfil de usuario" : "Nuevo usuario"),
                Ui.Field("Nombre completo *", _name),
                Ui.Field("Nombre de usuario *", _user),
                Ui.Field("Rol *", _role),
                Ui.Field(editing
                    ? "Nueva contraseña (dejar en blanco para conservarla)"
                    : "Contraseña (mínimo 8 caracteres) *", _password),
                Ui.Field(editing
                    ? "Repetir nueva contraseña"
                    : "Repetir contraseña *", _passwordAgain),
                new TextBlock
                {
                    Text = "Administrador: acceso completo. Secretaría: edición y documentos. Consulta: solo lectura.",
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = Ui.MutedBrush,
                    Margin = new Thickness(0, 5, 0, 10)
                },
                _error,
                new StackPanel { Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 18, 0, 0), Children = { cancel, save } }
            }
        };
    }

    private void Save()
    {
        try
        {
            var password = _password.Text ?? "";
            if (password != (_passwordAgain.Text ?? ""))
                throw new ArgumentException("Las contraseñas no coinciden.");
            if (_existing is null)
                Database.AddUser(_user.Text ?? "", _name.Text ?? "",
                    _role.SelectedItem?.ToString() ?? "", password);
            else
                Database.UpdateUser(_existing.Id, _user.Text ?? "", _name.Text ?? "",
                    _role.SelectedItem?.ToString() ?? "", password, _actingUser.Id);
            Close(true);
        }
        catch (Exception ex)
        {
            _error.Text = ex.Message;
        }
    }
}
