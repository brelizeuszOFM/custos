using Avalonia;
using Avalonia.Controls;

namespace RegistroParroquial.Views;

public sealed class ListWindow : LocalizedWindow
{
    public ListWindow(string title, IEnumerable<object> items)
    {
        Title = title; Width = 760; Height = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.PaperBrush;
        Content = new StackPanel
        {
            Margin = new Thickness(28),
            Children =
            {
                Ui.Heading(title),
                new ListBox { ItemsSource = items.ToList() }
            }
        };
    }
}
