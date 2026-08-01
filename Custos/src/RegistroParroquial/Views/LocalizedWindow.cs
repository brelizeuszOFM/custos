using Avalonia.Controls;
using RegistroParroquial.Services;

namespace RegistroParroquial.Views;

public class LocalizedWindow : Window
{
    public LocalizedWindow()
    {
        Icon = Ui.WindowIcon();
        Opened += (_, _) => Localization.ApplyWindow(this);
    }
}
