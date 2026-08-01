using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using RegistroParroquial.Data;
using RegistroParroquial.Documents;
using RegistroParroquial.Services;

namespace RegistroParroquial.Views;

public sealed class MainWindow : LocalizedWindow
{
    public event Action? LogoutRequested;
    public event Action? LanguageChanged;

    private readonly AuthenticatedUser _user;
    private readonly ContentControl _pageHost = new();
    private readonly TextBlock _pageTitle = new()
    {
        Foreground = Ui.GoldBrush, FontSize = 13, FontWeight = FontWeight.SemiBold
    };
    private readonly Border _sidebar = new();
    private readonly List<(Button Button, TextBlock Label, string Key, string Full, string Short)>
        _navigation = [];
    private bool _menuExpanded = true;
    private string _currentNavigationKey = "Inicio";

    public MainWindow(AuthenticatedUser user)
    {
        _user = user;
        var parish = Database.GetParish();
        Title = $"{AppInfo.Name} — {parish.Name}";
        Width = 1380;
        Height = 880;
        MinWidth = 1050;
        MinHeight = 700;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Ui.PaperBrush;

        var toggleLabel = Ui.ButtonLabel("☰", Brushes.White);
        toggleLabel.FontSize = 21;
        var toggleMenu = new Button
        {
            Content = toggleLabel, Width = 48, Height = 42,
            Background = Brushes.Transparent, Foreground = Brushes.White,
            Margin = new Thickness(4, 0, 16, 0)
        };
        toggleMenu.PointerEntered += (_, _) =>
        {
            toggleMenu.Background = new SolidColorBrush(Color.Parse("#6B3446"));
            toggleLabel.Foreground = Brushes.White;
        };
        toggleMenu.PointerExited += (_, _) =>
        {
            toggleMenu.Background = Brushes.Transparent;
            toggleLabel.Foreground = Brushes.White;
        };
        toggleMenu.Click += (_, _) => ToggleMenu();

        var header = new Border
        {
            Background = Ui.DeepWineBrush,
            Padding = new Thickness(12, 10),
            Child = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto"),
                Children =
                {
                    toggleMenu,
                    Ui.BrandIcon(52).Also(value =>
                    {
                        value.Margin = new Thickness(0, 0, 14, 0);
                        Grid.SetColumn(value, 1);
                    }),
                    new StackPanel
                    {
                        Children =
                        {
                            new TextBlock
                            {
                                Text = AppInfo.Name, Foreground = Brushes.White,
                                FontSize = 22, FontWeight = FontWeight.SemiBold
                            },
                            new TextBlock
                            {
                                Text = parish.Name, Foreground = new SolidColorBrush(
                                    Color.Parse("#E9DCE0")), FontSize = 13
                            },
                            _pageTitle
                        }
                    }.Also(value => Grid.SetColumn(value, 2)),
                    UserBlock(user).Also(value => Grid.SetColumn(value, 3))
                }
            }
        };

        _sidebar.Child = BuildNavigation();
        _sidebar.Width = 250;
        _sidebar.Background = new SolidColorBrush(Color.Parse("#30282B"));

        var workArea = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            Children = { _sidebar, _pageHost }
        };
        Grid.SetColumn(_pageHost, 1);

        var footer = new Border
        {
            Background = Ui.SurfaceBrush,
            BorderBrush = new SolidColorBrush(Color.Parse("#DED1BE")),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Child = new TextBlock
            {
                Text = $"{AppInfo.Name} · {Localization.T("Versión")} {AppInfo.Version} · " +
                       Localization.T("Guardado automático · Base local · Sin conexión · Copias verificadas · Papel Letter"),
                Margin = new Thickness(18, 7), FontSize = 12,
                Foreground = Ui.MutedBrush
            }
        };
        Content = new Grid
        {
            RowDefinitions = new RowDefinitions("82,*,32"),
            Children = { header, workArea, footer }
        };
        Grid.SetRow(workArea, 1);
        Grid.SetRow(footer, 2);
        try { Database.CreateAutomaticBackup(); } catch { /* no bloquea el inicio */ }
        Navigate("Inicio", Dashboard);
    }

    private Control BuildNavigation()
    {
        var panel = new StackPanel { Margin = new Thickness(8, 12) };
        AddNavigation(panel, "Inicio", "⌂", Dashboard);
        AddNavigation(panel, "Personas", "P", PersonsPage);
        panel.Children.Add(new TextBlock
        {
            Text = "LIBROS SACRAMENTALES", Foreground = new SolidColorBrush(Color.Parse("#AFA6A8")),
            FontSize = 11, Margin = new Thickness(12, 18, 4, 6)
        });
        AddNavigation(panel, "Bautismos", "B", () => SacramentPage("Bautismo"));
        AddNavigation(panel, "Confirmaciones", "C", () => SacramentPage("Confirmación"));
        AddNavigation(panel, "Matrimonios", "M", () => SacramentPage("Matrimonio"));
        panel.Children.Add(new Border
        {
            Height = 1, Background = new SolidColorBrush(Color.Parse("#554C4F")),
            Margin = new Thickness(8, 14)
        });
        AddNavigation(panel, "Certificados y avisos", "D", CertificatesPage);
        AddNavigation(panel, "Estadísticas", "E", StatisticsPage);
        AddNavigation(panel, "Importar / Exportar", "X", ExcelPage);
        AddNavigation(panel, "Control de datos", "✓", DataQualityPage);
        AddNavigation(panel, "Configuración", "⚙", ConfigurationPage);
        AddNavigation(panel, "Acerca del programa", "i", AboutPage);
        return new ScrollViewer { Content = panel };
    }

    private void AddNavigation(
        Panel panel, string full, string shortLabel, Func<Control> pageFactory)
    {
        var localizedFull = Localization.T(full);
        var label = Ui.ButtonLabel(localizedFull, Brushes.White);
        var button = new Button
        {
            Content = label, Height = 43, Margin = new Thickness(0, 2),
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(14, 8),
            Background = Brushes.Transparent, Foreground = Brushes.White
        };
        button.Click += (_, _) => Navigate(full, pageFactory);
        button.PointerEntered += (_, _) =>
        {
            button.Background = new SolidColorBrush(Color.Parse("#68404B"));
            label.Foreground = Brushes.White;
        };
        button.PointerExited += (_, _) => ApplyNavigationStyles();
        _navigation.Add((button, label, full, localizedFull, shortLabel));
        panel.Children.Add(button);
    }

    private void ToggleMenu()
    {
        _menuExpanded = !_menuExpanded;
        _sidebar.Width = _menuExpanded ? 250 : 64;
        foreach (var item in _navigation)
        {
            item.Label.Text = _menuExpanded ? item.Full : item.Short;
            item.Button.HorizontalContentAlignment = _menuExpanded
                ? HorizontalAlignment.Left
                : HorizontalAlignment.Center;
            item.Button.Padding = _menuExpanded
                ? new Thickness(14, 8)
                : new Thickness(4, 8);
        }
        foreach (var label in ((ScrollViewer)_sidebar.Child!).Content!
                     .As<StackPanel>().Children.OfType<TextBlock>())
            label.IsVisible = _menuExpanded;
    }

    private void Navigate(string title, Func<Control> pageFactory)
    {
        _pageTitle.Text = Localization.T(title);
        _currentNavigationKey = title;
        ApplyNavigationStyles();
        try
        {
            _pageHost.Content = Localization.Apply(pageFactory());
        }
        catch (Exception ex)
        {
            ErrorLog.Write(ex, $"Apertura de la sección: {title}");
            _pageHost.Content = Localization.Apply(new StackPanel
            {
                Margin = new Thickness(28),
                Children =
                {
                    Ui.Heading("No se pudo abrir esta sección"),
                    new TextBlock
                    {
                        Text = "Los datos no se han eliminado. Puede abrir otra sección del menú.",
                        TextWrapping = TextWrapping.Wrap, FontSize = 16
                    },
                    new TextBlock
                    {
                        Text = ex.Message, Foreground = Brushes.Firebrick,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 14, 0, 0)
                    },
                    new TextBlock
                    {
                        Text = Localization.Format(
                            "Detalle guardado en:\n{0}", ErrorLog.LogPath),
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 14, 0, 0), FontSize = 12
                    }
                }
            });
        }
    }

    private void ApplyNavigationStyles()
    {
        foreach (var item in _navigation)
        {
            var selected = item.Key == _currentNavigationKey;
            item.Button.Background = selected
                ? new SolidColorBrush(Color.Parse("#58303A"))
                : Brushes.Transparent;
            item.Button.Foreground = selected ? Ui.GoldBrush : Brushes.White;
            item.Label.Foreground = selected ? Ui.GoldBrush : Brushes.White;
            item.Button.FontWeight = selected ? FontWeight.SemiBold : FontWeight.Normal;
        }
    }

    private Control UserBlock(AuthenticatedUser user)
    {
        var backup = Ui.HeaderButton("Guardar copia", accent: true);
        backup.Margin = new Thickness(16, 0, 5, 0);
        backup.Click += async (_, _) => await SaveBackup();
        var logout = Ui.HeaderButton("Cerrar sesión", accent: false);
        logout.Margin = new Thickness(5, 0, 0, 0);
        logout.Click += (_, _) => LogoutRequested?.Invoke();
        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new TextBlock
                        {
                            Text = user.DisplayName, Foreground = Brushes.White,
                            HorizontalAlignment = HorizontalAlignment.Right,
                            FontWeight = FontWeight.Medium
                        },
                        new TextBlock
                        {
                            Text = user.Role,
                            Foreground = new SolidColorBrush(Color.Parse("#E9DCE0")),
                            HorizontalAlignment = HorizontalAlignment.Right, FontSize = 12
                        }
                    }
                },
                backup, logout
            }
        };
    }

    private Control Dashboard()
    {
        var summary = Database.GetDashboard();
        var cards = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*,*"),
            RowDefinitions = new RowDefinitions("Auto,Auto")
        };
        AddStatCard(cards, "PERSONAS", summary.Persons, 0, 0, Ui.BlueBrush);
        AddStatCard(cards, "BAUTISMOS", summary.Records, 1, 0, Ui.WineBrush);
        AddStatCard(cards, "CONFIRMACIONES", summary.Confirmations, 2, 0, Ui.GoldBrush);
        AddStatCard(cards, "MATRIMONIOS", summary.Marriages, 0, 1, Ui.RoseBrush);
        AddStatCard(cards, "LIBROS", summary.Books, 1, 1, Ui.SageBrush);
        AddStatCard(cards, "ANOTACIONES", summary.Annotations, 2, 1, Ui.DeepWineBrush);

        var newBaptism = Ui.PrimaryButton("Nueva partida de Bautismo");
        newBaptism.Click += (_, _) => Navigate("Nuevo Bautismo", NewBaptismPage);
        var newConfirmation = Ui.PrimaryButton("Nueva Confirmación");
        newConfirmation.Click += async (_, _) =>
        {
            await new ConfirmationEditorWindow(_user).ShowDialog<bool>(this);
            Navigate("Inicio", Dashboard);
        };
        var newMarriage = Ui.PrimaryButton("Nuevo Matrimonio");
        newMarriage.Click += async (_, _) =>
        {
            await new MarriageEditorWindow(_user).ShowDialog<bool>(this);
            Navigate("Inicio", Dashboard);
        };
        var issues = new ListBox
        {
            ItemsSource = Database.GetDataQualityIssues(), MinHeight = 150
        };
        return new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(24),
                Children =
                {
                    Ui.Heading("Resumen general"),
                    cards,
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Acciones rápidas", 19),
                            new WrapPanel { Children = { newBaptism, newConfirmation, newMarriage } }
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Control de datos", 19), issues
                        }
                    })
                }
            }
        };
    }

    private static void AddStatCard(
        Grid grid, string label, int value, int column, int row, IBrush accent)
    {
        var content = new StackPanel
        {
            Margin = new Thickness(14, 0, 0, 0),
            Children =
            {
                new TextBlock
                {
                    Text = label, Foreground = Ui.MutedBrush,
                    FontSize = 12, FontWeight = FontWeight.SemiBold
                },
                new TextBlock
                {
                    Text = value.ToString(), FontSize = 36,
                    FontWeight = FontWeight.SemiBold, Foreground = Ui.InkBrush
                }
            }
        };
        var accentBar = new Border
        {
            Width = 5, Background = accent, CornerRadius = new CornerRadius(3)
        };
        var body = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("5,*"),
            Children =
            {
                accentBar,
                content.Also(value => Grid.SetColumn(value, 1))
            }
        };
        var card = Ui.Card(body);
        Grid.SetColumn(card, column);
        Grid.SetRow(card, row);
        grid.Children.Add(card);
    }

    private Control PersonsPage()
    {
        var query = Ui.TextBox("Nombre, apellido o padres");
        var results = new ListBox();
        void Search() => results.ItemsSource = Database.SearchPersons(query.Text ?? "");
        var search = Ui.PrimaryButton("Buscar");
        search.Click += (_, _) => Search();
        query.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter) Search();
        };
        var add = Ui.PrimaryButton("Nueva persona");
        add.IsEnabled = _user.Role != "Consulta";
        add.Click += async (_, _) =>
        {
            if (await new PersonEditorWindow(_user.Id).ShowDialog<bool>(this)) Search();
        };
        async Task Open()
        {
            if (results.SelectedItem is PersonRow person)
            {
                await new PersonDetailWindow(Database.GetPerson(person.Id), _user).ShowDialog(this);
                Search();
            }
            else
                await new MessageWindow("Seleccione una persona de la lista.").ShowDialog(this);
        }
        var open = Ui.PrimaryButton("Abrir ficha");
        open.Click += async (_, _) => await Open();
        results.DoubleTapped += async (_, _) => await Open();
        var bar = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto,Auto") };
        bar.Children.Add(query);
        Grid.SetColumn(search, 1); bar.Children.Add(search);
        Grid.SetColumn(open, 2); bar.Children.Add(open);
        Grid.SetColumn(add, 3); bar.Children.Add(add);
        Search();
        return Page("Fichero de personas",
            "Una ficha relaciona el Bautismo, la Confirmación y el Matrimonio de la misma persona.",
            bar, results);
    }

    private Control SacramentPage(string type)
    {
        var plural = type switch
        {
            "Bautismo" => "Bautismos",
            "Confirmación" => "Confirmaciones",
            _ => "Matrimonios"
        };
        var books = new ListBox { MinHeight = 130, MaxHeight = 210 };
        var query = Ui.TextBox("Nombre, apellido, libro o número");
        var results = new ListBox();
        void Reload()
        {
            books.ItemsSource = Database.GetBooksByType(type);
            results.ItemsSource = Database.SearchSacramentRecords(type, query.Text ?? "");
        }
        var addBook = new Button { Content = "Nuevo libro", Padding = new Thickness(14, 9) };
        addBook.IsEnabled = _user.Role == "Administrador";
        addBook.Click += async (_, _) =>
        {
            if (await new BookDialog(type).ShowDialog<bool>(this)) Reload();
        };
        var closeBook = new Button
        {
            Content = "Cerrar / reabrir libro", Padding = new Thickness(14, 9),
            IsEnabled = _user.Role == "Administrador"
        };
        closeBook.Click += async (_, _) =>
        {
            if (books.SelectedItem is not BookRow selected)
            {
                await new MessageWindow("Seleccione un libro.").ShowDialog(this);
                return;
            }
            var action = selected.IsClosed ? "reabrir" : "cerrar";
            var confirmed = await new ConfirmWindow("Estado del libro",
                Localization.Format("¿Desea {0} el libro {1}?",
                    Localization.T(action), selected.Code), action).ShowDialog<bool>(this);
            if (!confirmed) return;
            Database.SetBookClosed(selected.Id, !selected.IsClosed,
                DateTime.Today.ToString("yyyy-MM-dd"), _user.Id);
            Reload();
        };
        var index = new Button { Content = "Índice alfabético", Padding = new Thickness(14, 9) };
        index.Click += async (_, _) =>
        {
            if (books.SelectedItem is BookRow selected)
                await new ListWindow(Localization.Format("Índice — {0}", selected.Code),
                    Database.GetBookIndex(selected.Id, type).Cast<object>()).ShowDialog(this);
            else
                await new MessageWindow("Seleccione un libro.").ShowDialog(this);
        };
        var addRecord = Ui.PrimaryButton(type switch
        {
            "Bautismo" => "Nueva partida",
            "Confirmación" => "Nueva Confirmación",
            _ => "Nuevo Matrimonio"
        });
        addRecord.IsEnabled = _user.Role != "Consulta";
        addRecord.Click += async (_, _) =>
        {
            if (type == "Bautismo")
                Navigate("Nuevo Bautismo", NewBaptismPage);
            else if (type == "Confirmación")
            {
                await new ConfirmationEditorWindow(_user).ShowDialog<bool>(this);
                Reload();
            }
            else
            {
                await new MarriageEditorWindow(_user).ShowDialog<bool>(this);
                Reload();
            }
        };
        var batch = new Button
        {
            Content = "Entrada grupal", Padding = new Thickness(14, 9),
            IsVisible = type == "Confirmación", IsEnabled = _user.Role != "Consulta"
        };
        batch.Click += async (_, _) =>
        {
            await new ConfirmationBatchWindow(_user).ShowDialog<bool>(this);
            Reload();
        };
        var search = Ui.PrimaryButton("Buscar");
        search.Click += (_, _) => Reload();
        query.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter) Reload();
        };
        async Task Open()
        {
            if (results.SelectedItem is not SacramentSearchRow selected)
            {
                await new MessageWindow("Seleccione una partida.").ShowDialog(this);
                return;
            }
            if (type == "Bautismo")
                await new RecordDetailWindow(Database.GetBaptismRecord(selected.Id), _user)
                    .ShowDialog<bool>(this);
            else
                await new SacramentDetailWindow(type, selected.Id, _user).ShowDialog<bool>(this);
            Reload();
        }
        var open = Ui.PrimaryButton("Abrir partida");
        open.Click += async (_, _) => await Open();
        results.DoubleTapped += async (_, _) => await Open();

        var bookActions = new WrapPanel
        {
            Margin = new Thickness(0, 8, 0, 8),
            Children = { addBook, closeBook, index, addRecord, batch }
        };
        var searchBar = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        searchBar.Children.Add(query);
        Grid.SetColumn(search, 1); searchBar.Children.Add(search);
        Grid.SetColumn(open, 2); searchBar.Children.Add(open);
        Reload();
        return new Grid
        {
            Margin = new Thickness(24),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,*"),
            Children =
            {
                Ui.Heading(Localization.Format("Libros de {0}", Localization.T(plural))),
                bookActions.Also(value => Grid.SetRow(value, 1)),
                books.Also(value => Grid.SetRow(value, 2)),
                searchBar.Also(value => Grid.SetRow(value, 3)),
                results.Also(value => Grid.SetRow(value, 4))
            }
        };
    }

    private Control CertificatesPage()
    {
        var type = new ComboBox
        {
            ItemsSource = new[] { "Bautismo", "Confirmación", "Matrimonio" },
            SelectedIndex = 0, MinWidth = 170, MinHeight = 36
        };
        var query = Ui.TextBox("Nombre, apellido, libro o número");
        var results = new ListBox { MinHeight = 220 };
        var issued = new ListBox { ItemsSource = Database.GetIssuedDocuments(), MinHeight = 150 };
        var notices = new ListBox { ItemsSource = Database.GetExternalNotices(), MinHeight = 140 };
        void Search() => results.ItemsSource = Database.SearchSacramentRecords(
            type.SelectedItem?.ToString() ?? "Bautismo", query.Text ?? "");
        var search = Ui.PrimaryButton("Buscar");
        search.Click += (_, _) => Search();
        var open = Ui.PrimaryButton("Preparar certificado");
        open.Click += async (_, _) =>
        {
            if (results.SelectedItem is not SacramentSearchRow selected)
            {
                await new MessageWindow("Seleccione una partida.").ShowDialog(this);
                return;
            }
            if (selected.SacramentType == "Bautismo")
                await new RecordDetailWindow(Database.GetBaptismRecord(selected.Id), _user)
                    .ShowDialog<bool>(this);
            else
                await new SacramentDetailWindow(selected.SacramentType, selected.Id, _user)
                    .ShowDialog<bool>(this);
            issued.ItemsSource = Database.GetIssuedDocuments();
        };
        results.DoubleTapped += async (_, _) => open.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(
            Button.ClickEvent));
        var completeNotice = new Button
        {
            Content = "Marcar aviso como realizado", Padding = new Thickness(14, 9),
            IsEnabled = _user.Role != "Consulta"
        };
        completeNotice.Click += (_, _) =>
        {
            if (notices.SelectedItem is ExternalNoticeRow selected)
            {
                Database.CompleteExternalNotice(selected.Id);
                notices.ItemsSource = Database.GetExternalNotices();
            }
        };
        var printNotice = Ui.PrimaryButton("Abrir aviso PDF");
        printNotice.Click += async (_, _) =>
        {
            if (notices.SelectedItem is not ExternalNoticeRow selected)
            {
                await new MessageWindow("Seleccione un aviso.").ShowDialog(this);
                return;
            }
            try
            {
                var path = SacramentalNoticePdf.Generate(selected, Database.GetParish());
                DesktopLauncher.OpenFile(path);
            }
            catch (Exception ex)
            {
                await new MessageWindow(Localization.Format(
                        "No se pudo preparar el aviso:\n{0}", ex.Message))
                    .ShowDialog(this);
            }
        };
        var bar = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto") };
        bar.Children.Add(type);
        Grid.SetColumn(query, 1); bar.Children.Add(query);
        Grid.SetColumn(search, 2); bar.Children.Add(search);
        Grid.SetColumn(open, 3); bar.Children.Add(open);
        Search();
        return new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(24),
                Children =
                {
                    Ui.Heading("Certificados y avisos"),
                    bar, results,
                    Ui.Card(new StackPanel
                    {
                        Children = { Ui.Heading("Documentos expedidos", 19), issued }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Avisos a otras parroquias", 19),
                            new TextBlock
                            {
                                Text = "El programa no envía nada por internet. El aviso puede imprimirse o entregarse manualmente.",
                                TextWrapping = TextWrapping.Wrap
                            },
                            notices,
                            new WrapPanel { Children = { printNotice, completeNotice } }
                        }
                    })
                }
            }
        };
    }

    private Control StatisticsPage()
    {
        var list = new ListBox { ItemsSource = Database.GetYearStatistics(), MinHeight = 300 };
        var refresh = Ui.PrimaryButton("Actualizar");
        refresh.Click += (_, _) => list.ItemsSource = Database.GetYearStatistics();
        return Page("Estadísticas sacramentales",
            "Los datos proceden directamente de las partidas; las partidas anuladas no se cuentan.",
            refresh, list);
    }

    private Control DataQualityPage()
    {
        var issues = new ListBox
        {
            ItemsSource = Database.GetDataQualityIssues(), MinHeight = 250
        };
        var notices = new ListBox
        {
            ItemsSource = Database.GetExternalNotices(), MinHeight = 220
        };
        var refresh = Ui.PrimaryButton("Actualizar controles");
        refresh.Click += (_, _) =>
        {
            issues.ItemsSource = Database.GetDataQualityIssues();
            notices.ItemsSource = Database.GetExternalNotices();
        };
        return new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(24),
                Children =
                {
                    Ui.Heading("Control de calidad de los datos"),
                    new TextBlock
                    {
                        Text = "Los avisos no modifican registros automáticamente. Sirven para revisar posibles omisiones, duplicados y tareas pendientes.",
                        TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, -8, 0, 14)
                    },
                    refresh,
                    Ui.Card(new StackPanel
                    {
                        Children = { Ui.Heading("Revisiones", 19), issues }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children = { Ui.Heading("Avisos sacramentales pendientes", 19), notices }
                    })
                }
            }
        };
    }

    private Control ExcelPage()
    {
        var template = Ui.PrimaryButton("Guardar plantilla");
        template.Click += async (_, _) => await SaveExcelTemplate();
        var import = Ui.PrimaryButton("Importar libros");
        import.IsEnabled = _user.Role != "Consulta";
        import.Click += async (_, _) => await ImportExcel();
        var export = Ui.PrimaryButton("Exportar toda la base a Excel");
        export.Click += async (_, _) => await ExportExcel();
        return new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(24),
                Children =
                {
                    Ui.Heading("Importar / Exportar Excel"),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Importar", 20),
                            new TextBlock
                            {
                                Text = "Importa las filas verificadas de Bautismos, Confirmaciones y Matrimonios. Las partidas nuevas siempre se guardan como borradores.",
                                TextWrapping = TextWrapping.Wrap
                            },
                            new WrapPanel
                            {
                                Margin = new Thickness(0, 14, 0, 0),
                                Children = { template, import }
                            }
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Exportar", 20),
                            new TextBlock
                            {
                                Text = "Crea un solo archivo con las hojas Bautismos, Confirmaciones, Matrimonios y Libros.",
                                TextWrapping = TextWrapping.Wrap
                            },
                            export
                        }
                    }),
                    new TextBlock
                    {
                        Text = "Excel sirve para intercambiar y revisar datos. La recuperación completa se realiza desde una copia .db.",
                        FontStyle = FontStyle.Italic
                    }
                }
            }
        };
    }

    private Control ConfigurationPage()
    {
        var parish = Database.GetParishConfiguration();
        var name = Ui.TextBox(); name.Text = parish.Name;
        var jurisdiction = Ui.TextBox(); jurisdiction.Text = parish.Jurisdiction;
        var city = Ui.TextBox(); city.Text = parish.City;
        var department = Ui.TextBox(); department.Text = parish.Department;
        var country = Ui.TextBox(); country.Text = parish.Country;
        var address = Ui.TextBox(); address.Text = parish.Address;
        var phone = Ui.TextBox(); phone.Text = parish.Phone;
        var email = Ui.TextBox(); email.Text = parish.Email;
        var priest = Ui.TextBox(); priest.Text = parish.ParishPriest;
        var language = new ComboBox
        {
            ItemsSource = Localization.Languages,
            SelectedItem = Localization.Languages.First(item =>
                item.Code == Localization.CurrentLanguage),
            MinHeight = 36,
            MinWidth = 220
        };
        var languageMessage = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var applyLanguage = Ui.PrimaryButton("Aplicar idioma");
        applyLanguage.Click += (_, _) =>
        {
            if (language.SelectedItem is not LanguageOption selectedLanguage) return;
            if (selectedLanguage.Code == Localization.CurrentLanguage)
            {
                languageMessage.Foreground = Brushes.DarkGreen;
                languageMessage.Text = Localization.T("El idioma seleccionado ya está activo.");
                return;
            }
            Database.SetLanguage(selectedLanguage.Code);
            Localization.SetLanguage(selectedLanguage.Code);
            LanguageChanged?.Invoke();
        };
        var message = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var users = new ListBox();
        var userMessage = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0)
        };
        var clergy = new ListBox();
        void ReloadUsers() => users.ItemsSource = Database.GetUsers();
        void ReloadClergy() => clergy.ItemsSource = Database.GetClergy();
        ReloadUsers();
        ReloadClergy();
        var save = Ui.PrimaryButton("Guardar configuración");
        save.IsEnabled = _user.Role == "Administrador";
        save.Click += (_, _) =>
        {
            try
            {
                Database.UpdateParish(new ParishConfiguration(name.Text ?? "",
                    jurisdiction.Text ?? "", city.Text ?? "", department.Text ?? "",
                    country.Text ?? "", address.Text ?? "", phone.Text ?? "",
                    email.Text ?? "", priest.Text ?? "", "Letter"), _user.Id);
                message.Foreground = Brushes.DarkGreen;
                message.Text = Localization.T("Configuración guardada.");
            }
            catch (Exception ex)
            {
                message.Foreground = Brushes.Firebrick;
                message.Text = ex.Message;
            }
        };
        var addUser = Ui.PrimaryButton("Nuevo usuario");
        addUser.IsEnabled = _user.Role == "Administrador";
        addUser.Click += async (_, _) =>
        {
            if (await new AddUserDialog(_user).ShowDialog<bool>(this))
            {
                ReloadUsers();
                userMessage.Foreground = Brushes.DarkGreen;
                userMessage.Text = Localization.T("Perfil creado correctamente.");
            }
        };
        var editUser = new Button
        {
            Content = "Editar perfil", Padding = new Thickness(14, 9),
            IsEnabled = _user.Role == "Administrador"
        };
        async Task EditSelectedUser()
        {
            if (users.SelectedItem is not UserRow selected)
            {
                userMessage.Foreground = Brushes.Firebrick;
                userMessage.Text = Localization.T("Seleccione un perfil de usuario.");
                return;
            }
            if (await new AddUserDialog(_user, selected).ShowDialog<bool>(this))
            {
                ReloadUsers();
                userMessage.Foreground = Brushes.DarkGreen;
                userMessage.Text = Localization.T("Perfil actualizado correctamente.");
            }
        }
        editUser.Click += async (_, _) => await EditSelectedUser();
        users.DoubleTapped += async (_, _) =>
        {
            if (_user.Role == "Administrador") await EditSelectedUser();
        };
        var toggle = new Button
        {
            Content = "Bloquear / activar seleccionado", Padding = new Thickness(14, 9),
            IsEnabled = _user.Role == "Administrador"
        };
        toggle.Click += (_, _) =>
        {
            try
            {
                if (users.SelectedItem is not UserRow selected)
                    throw new InvalidOperationException("Seleccione un perfil de usuario.");
                Database.SetUserActive(selected.Id, !selected.IsActive, _user.Id);
                ReloadUsers();
                userMessage.Foreground = Brushes.DarkGreen;
                userMessage.Text = Localization.T(selected.IsActive
                    ? "Perfil bloqueado correctamente."
                    : "Perfil activado correctamente.");
            }
            catch (Exception ex)
            {
                userMessage.Foreground = Brushes.Firebrick;
                userMessage.Text = Localization.T(ex.Message);
            }
        };
        var deleteUser = new Button
        {
            Content = "Eliminar perfil", Padding = new Thickness(14, 9),
            IsEnabled = _user.Role == "Administrador"
        };
        deleteUser.Click += async (_, _) =>
        {
            try
            {
                if (users.SelectedItem is not UserRow selected)
                    throw new InvalidOperationException("Seleccione un perfil de usuario.");
                var confirmed = await new ConfirmWindow(
                    "Eliminar perfil de usuario",
                    Localization.Format(
                        "¿Eliminar el perfil de {0}? Sus registros históricos conservarán el nombre del usuario.",
                        selected.DisplayName),
                    "Eliminar perfil").ShowDialog<bool>(this);
                if (!confirmed) return;
                Database.DeleteUser(selected.Id, _user.Id);
                ReloadUsers();
                userMessage.Foreground = Brushes.DarkGreen;
                userMessage.Text = Localization.T("Perfil eliminado correctamente.");
            }
            catch (Exception ex)
            {
                userMessage.Foreground = Brushes.Firebrick;
                userMessage.Text = Localization.T(ex.Message);
            }
        };
        var addClergy = Ui.PrimaryButton("Nuevo sacerdote");
        addClergy.IsEnabled = _user.Role == "Administrador";
        addClergy.Click += async (_, _) =>
        {
            if (await new AddClergyDialog().ShowDialog<bool>(this)) ReloadClergy();
        };
        var restore = new Button
        {
            Content = "Restaurar copia .db", Padding = new Thickness(14, 9),
            IsEnabled = _user.Role == "Administrador"
        };
        restore.Click += async (_, _) => await RestoreBackup();
        return new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(24),
                Children =
                {
                    Ui.Heading("Configuración"),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Idioma / Language / Język / Langue", 20),
                            new TextBlock
                            {
                                Text = $"{Localization.T("Versión")} {AppInfo.Version}",
                                FontWeight = FontWeight.SemiBold,
                                Margin = new Thickness(0, 0, 0, 10)
                            },
                            Ui.Field("Elija el idioma de la aplicación", language),
                            new TextBlock
                            {
                                Text = "El idioma se aplicará inmediatamente.",
                                TextWrapping = TextWrapping.Wrap,
                                Margin = new Thickness(0, 4, 0, 10)
                            },
                            languageMessage,
                            applyLanguage
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Parroquia", 20), Ui.Field("Nombre *", name),
                            Ui.Field("Diócesis o vicariato *", jurisdiction),
                            Ui.TwoColumns(Ui.Field("Ciudad *", city),
                                Ui.Field("Departamento", department)),
                            Ui.Field("País", country), Ui.Field("Dirección", address),
                            Ui.TwoColumns(Ui.Field("Teléfono", phone),
                                Ui.Field("Correo", email)),
                            Ui.Field("Párroco *", priest),
                            message, save
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Sacerdotes", 20), clergy,
                            new TextBlock
                            {
                                Text = "Lista celebrantes históricos y actuales.",
                                TextWrapping = TextWrapping.Wrap
                            },
                            addClergy
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Gestión de perfiles de usuario", 20),
                            new TextBlock
                            {
                                Text = "Puede crear hasta cinco perfiles, cambiar sus permisos, restablecer contraseñas, bloquear el acceso o eliminar una cuenta.",
                                TextWrapping = TextWrapping.Wrap,
                                Foreground = Ui.MutedBrush,
                                Margin = new Thickness(0, 0, 0, 10)
                            },
                            users,
                            new TextBlock
                            {
                                Text = "Administrador: acceso completo. Secretaría: edición y documentos. Consulta: solo lectura.",
                                TextWrapping = TextWrapping.Wrap,
                                Foreground = Ui.MutedBrush,
                                Margin = new Thickness(0, 8, 0, 0)
                            },
                            userMessage,
                            new WrapPanel
                            {
                                Margin = new Thickness(0, 12, 0, 0),
                                Children = { addUser, editUser, toggle, deleteUser }
                            }
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Copias de seguridad", 20),
                            new TextBlock
                            {
                                Text = "Se crea una copia automática diaria y se conservan las 30 últimas. Las copias se verifican antes de aceptar su restauración.",
                                TextWrapping = TextWrapping.Wrap
                            },
                            restore
                        }
                    })
                }
            }
        };
    }

    private Control AboutPage()
    {
        var website = Ui.TextBox();
        website.Text = AppInfo.Website;
        website.IsReadOnly = true;
        var email = Ui.TextBox();
        email.Text = AppInfo.Email;
        email.IsReadOnly = true;
        var releaseDate = AppInfo.ReleaseDate.ToDateTime(TimeOnly.MinValue);

        return new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(24),
                Children =
                {
                    Ui.Heading("Acerca del programa"),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            new StackPanel
                            {
                                Orientation = Orientation.Horizontal,
                                Children =
                                {
                                    Ui.BrandIcon(92),
                                    new StackPanel
                                    {
                                        Margin = new Thickness(18, 10, 0, 0),
                                        Children =
                                        {
                                            Ui.Heading(AppInfo.Name, 28).Also(heading =>
                                                heading.Margin = new Thickness(0, 0, 0, 4)),
                                            new TextBlock
                                            {
                                                Text = "Aplicación para la gestión de libros sacramentales parroquiales.",
                                                FontSize = 16,
                                                Foreground = Ui.MutedBrush,
                                                TextWrapping = TextWrapping.Wrap
                                            }
                                        }
                                    }
                                }
                            },
                            Ui.TwoColumns(
                                Ui.Field("Versión", new TextBlock
                                {
                                    Text = AppInfo.Version,
                                    FontSize = 18,
                                    FontWeight = FontWeight.SemiBold
                                }),
                                Ui.Field("Fecha de publicación", new TextBlock
                                {
                                    Text = Localization.LongDate(releaseDate),
                                    FontSize = 18,
                                    FontWeight = FontWeight.SemiBold
                                }))
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Autor y contacto", 20),
                            Ui.Field("Autor", new TextBlock
                            {
                                Text = AppInfo.Author,
                                FontSize = 17,
                                FontWeight = FontWeight.SemiBold,
                                TextWrapping = TextWrapping.Wrap
                            }),
                            Ui.TwoColumns(Ui.Field("Sitio web", website),
                                Ui.Field("Correo electrónico", email)),
                            new TextBlock
                            {
                                Text = "Puede seleccionar y copiar la dirección web o el correo. La aplicación no abre conexiones automáticamente.",
                                TextWrapping = TextWrapping.Wrap,
                                FontStyle = FontStyle.Italic,
                                Margin = new Thickness(0, 10, 0, 0)
                            }
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Privacidad y funcionamiento", 20),
                            new TextBlock
                            {
                                Text = "La aplicación funciona sin conexión a internet y guarda la base de datos localmente en este dispositivo.",
                                TextWrapping = TextWrapping.Wrap,
                                FontSize = 15
                            },
                            new TextBlock
                            {
                                Text = "Las copias de seguridad y los documentos generados permanecen bajo el control de la parroquia.",
                                TextWrapping = TextWrapping.Wrap,
                                Margin = new Thickness(0, 8, 0, 0)
                            }
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Soporte y errores", 20),
                            new TextBlock
                            {
                                Text = "Al comunicar un problema, indique el número de versión y adjunte el registro de errores si está disponible.",
                                TextWrapping = TextWrapping.Wrap
                            },
                            Ui.Field("Registro de errores", new TextBox
                            {
                                Text = ErrorLog.LogPath,
                                IsReadOnly = true,
                                MinHeight = 36
                            })
                        }
                    })
                }
            }
        };
    }

    private Control NewBaptismPage()
    {
        var book = new ComboBox
        {
            MinHeight = 36, ItemsSource = Database.GetBooksByType("Bautismo")
        };
        book.SelectedIndex = book.ItemCount > 0 ? 0 : -1;
        var number = Ui.TextBox();
        var folio = Ui.TextBox();
        var first = Ui.TextBox();
        var middle = Ui.TextBox();
        var paternal = Ui.TextBox();
        var maternal = Ui.TextBox();
        var birthDate = Ui.TextBox("AAAA-MM-DD");
        var birthPlace = Ui.TextBox();
        var baptismDate = Ui.TextBox("AAAA-MM-DD");
        var baptismPlace = Ui.TextBox();
        var fatherNames = Ui.TextBox();
        var fatherPaternal = Ui.TextBox();
        var fatherMaternal = Ui.TextBox();
        var motherNames = Ui.TextBox();
        var motherPaternal = Ui.TextBox();
        var motherMaternal = Ui.TextBox();
        var godfather = Ui.TextBox();
        var godmother = Ui.TextBox();
        var minister = Ui.TextBox();
        var message = new TextBlock { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap };
        var save = Ui.PrimaryButton("Guardar borrador");
        save.Click += async (_, _) =>
        {
            if (book.SelectedItem is not BookRow selected)
            {
                message.Text = "Primero cree y seleccione un libro.";
                return;
            }
            try
            {
                var duplicates = Database.FindPossibleDuplicates(first.Text ?? "",
                    paternal.Text ?? "", maternal.Text ?? "", birthDate.Text);
                if (duplicates.Count > 0)
                {
                    var confirmed = await new ConfirmWindow("Posible duplicado",
                        Localization.Format(
                            "Ya existe una ficha parecida:\n\n{0}\n\n¿Guardar una nueva partida y ficha de todos modos?",
                            string.Join("\n", duplicates.Take(5)
                                .Select(item => "• " + item))),
                        "Guardar de todos modos").ShowDialog<bool>(this);
                    if (!confirmed) return;
                }
                Database.AddBaptismRecord(new NewBaptismRecord(selected.Id, number.Text ?? "",
                    folio.Text ?? "", first.Text ?? "", middle.Text ?? "", paternal.Text ?? "",
                    maternal.Text ?? "", birthDate.Text, birthPlace.Text ?? "", baptismDate.Text,
                    baptismPlace.Text ?? "", fatherNames.Text ?? "", fatherPaternal.Text ?? "",
                    fatherMaternal.Text ?? "", motherNames.Text ?? "", motherPaternal.Text ?? "",
                    motherMaternal.Text ?? "", godfather.Text ?? "", godmother.Text ?? "",
                    minister.Text ?? ""), _user.Id);
                message.Foreground = Brushes.DarkGreen;
                message.Text = "La partida se guardó como borrador y quedó vinculada a la ficha de persona.";
                number.Text = folio.Text = first.Text = middle.Text = paternal.Text = maternal.Text = "";
            }
            catch (Exception ex)
            {
                message.Foreground = Brushes.Firebrick;
                message.Text = ex.Message;
            }
        };
        var back = new Button { Content = "Volver a Bautismos", Padding = new Thickness(14, 9) };
        back.Click += (_, _) => Navigate("Bautismos", () => SacramentPage("Bautismo"));
        return new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(24),
                Children =
                {
                    Ui.Heading("Nueva partida de Bautismo"),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Ubicación e identidad", 20),
                            Ui.Field("Libro *", book),
                            Ui.TwoColumns(Ui.Field("Número de partida *", number),
                                Ui.Field("Folio/página", folio)),
                            Ui.TwoColumns(Ui.Field("Primer nombre *", first),
                                Ui.Field("Otros nombres", middle)),
                            Ui.TwoColumns(Ui.Field("Apellido paterno *", paternal),
                                Ui.Field("Apellido materno", maternal))
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Nacimiento y Bautismo", 20),
                            Ui.TwoColumns(Ui.Field("Fecha de nacimiento", birthDate),
                                Ui.Field("Lugar de nacimiento", birthPlace)),
                            Ui.TwoColumns(Ui.Field("Fecha de Bautismo", baptismDate),
                                Ui.Field("Lugar de Bautismo", baptismPlace)),
                            Ui.Field("Ministro", minister)
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Padres", 20),
                            Ui.Field("Nombres del padre", fatherNames),
                            Ui.TwoColumns(Ui.Field("Apellido paterno", fatherPaternal),
                                Ui.Field("Apellido materno", fatherMaternal)),
                            Ui.Field("Nombres de la madre", motherNames),
                            Ui.TwoColumns(Ui.Field("Apellido paterno", motherPaternal),
                                Ui.Field("Apellido materno", motherMaternal))
                        }
                    }),
                    Ui.Card(new StackPanel
                    {
                        Children =
                        {
                            Ui.Heading("Padrinos", 20),
                            Ui.Field("Nombre completo del padrino", godfather),
                            Ui.Field("Nombre completo de la madrina", godmother)
                        }
                    }),
                    message,
                    new WrapPanel
                    {
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Margin = new Thickness(0, 12, 0, 20), Children = { back, save }
                    }
                }
            }
        };
    }

    private static Control Page(string title, string description, params Control[] content)
    {
        var panel = new StackPanel
        {
            Margin = new Thickness(24),
            Children =
            {
                Ui.Heading(title),
                new TextBlock
                {
                    Text = description, TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, -8, 0, 14)
                }
            }
        };
        foreach (var control in content) panel.Children.Add(control);
        return panel;
    }

    private async Task SaveBackup()
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Guardar copia de seguridad",
            SuggestedFileName = $"Custos-{DateTime.Now:yyyy-MM-dd-HHmm}.db",
            DefaultExtension = "db",
            FileTypeChoices =
            [
                new FilePickerFileType("Base de datos de Custos")
                {
                    Patterns = ["*.db"]
                }
            ],
            ShowOverwritePrompt = true
        });
        if (file is null) return;
        try
        {
            Database.CreateBackup(file.Path.LocalPath);
            await new MessageWindow(Localization.Format(
                    "La copia se guardó y verificó correctamente:\n{0}", file.Path.LocalPath))
                .ShowDialog(this);
        }
        catch (Exception ex)
        {
            await new MessageWindow(Localization.Format(
                    "No se pudo guardar la copia:\n{0}", ex.Message))
                .ShowDialog(this);
        }
    }

    private async Task RestoreBackup()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Restaurar copia de seguridad", AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Base de datos") { Patterns = ["*.db"] }]
        });
        if (files.Count == 0) return;
        var confirmed = await new ConfirmWindow("Restaurar copia",
            "Los datos actuales serán sustituidos por la copia seleccionada. Guarde antes una copia manual.",
            "Restaurar").ShowDialog<bool>(this);
        if (!confirmed) return;
        try
        {
            Database.RestoreBackup(files[0].Path.LocalPath);
            await new MessageWindow("La copia se restauró correctamente. Reinicie la aplicación.")
                .ShowDialog(this);
        }
        catch (Exception ex)
        {
            await new MessageWindow(Localization.Format(
                "No se pudo restaurar:\n{0}", ex.Message)).ShowDialog(this);
        }
    }

    private async Task SaveExcelTemplate()
    {
        var file = await ExcelSavePicker("Plantilla-Custos.xlsx");
        if (file is null) return;
        try
        {
            ExcelTransfer.CreateTemplate(file.Path.LocalPath);
            await new MessageWindow("La plantilla se guardó correctamente.").ShowDialog(this);
        }
        catch (Exception ex)
        {
            await new MessageWindow(Localization.Format(
                "No se pudo crear la plantilla:\n{0}", ex.Message)).ShowDialog(this);
        }
    }

    private async Task ExportExcel()
    {
        var file = await ExcelSavePicker($"Custos-{DateTime.Now:yyyy-MM-dd}.xlsx");
        if (file is null) return;
        try
        {
            ExcelTransfer.Export(file.Path.LocalPath);
            await new MessageWindow("La base completa se exportó correctamente a Excel.")
                .ShowDialog(this);
        }
        catch (Exception ex)
        {
            await new MessageWindow(Localization.Format(
                "No se pudo exportar:\n{0}", ex.Message)).ShowDialog(this);
        }
    }

    private async Task ImportExcel()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Seleccionar archivo Excel", AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Excel") { Patterns = ["*.xlsx"] }]
        });
        if (files.Count == 0) return;
        try
        {
            var preview = ExcelTransfer.ReadAllForImport(files[0].Path.LocalPath);
            var errorText = preview.Errors.Count == 0
                ? Localization.T("No se encontraron errores.")
                : Localization.Format("Errores: {0}\n{1}",
                    preview.Errors.Count, string.Join("\n", preview.Errors.Take(8)));
            var confirmed = await new ConfirmWindow("Vista previa de importación",
                Localization.Format(
                    "Bautismos: {0}\nConfirmaciones: {1}\nMatrimonios: {2}\n{3}\n\nSolo se importarán las filas válidas.",
                    preview.Baptisms.Count, preview.Confirmations.Count,
                    preview.Marriages.Count, errorText),
                "Importar").ShowDialog<bool>(this);
            var total = preview.Baptisms.Count + preview.Confirmations.Count + preview.Marriages.Count;
            if (!confirmed || total == 0) return;
            var baptisms = Database.ImportExcelRows(preview.Baptisms, _user.Id);
            var confirmations = Database.ImportConfirmationRows(preview.Confirmations, _user.Id);
            var marriages = Database.ImportMarriageRows(preview.Marriages, _user.Id);
            await new MessageWindow(Localization.Format(
                    "Importación terminada:\nBautismos: {0}\nConfirmaciones: {1}\nMatrimonios: {2}",
                    baptisms, confirmations, marriages))
                .ShowDialog(this);
        }
        catch (Exception ex)
        {
            await new MessageWindow(Localization.Format(
                "No se pudo importar:\n{0}", ex.Message)).ShowDialog(this);
        }
    }

    private async Task<IStorageFile?> ExcelSavePicker(string name) =>
        await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Guardar archivo Excel", SuggestedFileName = name,
            DefaultExtension = "xlsx",
            FileTypeChoices = [new FilePickerFileType("Excel") { Patterns = ["*.xlsx"] }],
            ShowOverwritePrompt = true
        });
}

internal static class ControlExtensions
{
    public static T Also<T>(this T value, Action<T> action)
    {
        action(value);
        return value;
    }

    public static T As<T>(this object value) where T : class => (T)value;
}
