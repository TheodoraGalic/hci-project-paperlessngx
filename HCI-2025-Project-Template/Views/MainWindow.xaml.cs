using System;
using HCI_2025_Project_Template.Services;
using HCI_2025_Project_Template.ViewModels;
using System.Windows;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;

namespace HCI_2025_Project_Template.Views;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly DocumentListViewModel _documentListVM;
    private readonly DocumentDetailViewModel _documentDetailVM;
    private readonly DocumentListControl _documentListControl;
    private readonly PendingUploadMonitor _uploadMonitor;
    private readonly DocumentDetailControl _documentDetailControl;
    private bool _menuReady;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowModel();

        // Prečice: Ctrl+D, Ctrl+T, Ctrl+U, Ctrl+P, Ctrl+S
        PreviewKeyDown += Window_PreviewKeyDown;

        Console.WriteLine("=== MAINWINDOW INICIJALIZACIJA ===");

        // Kreiraj servise
        var tagService = new TagService();
        var docTypesService = new DocumentTypesService();
        var docListService = new DocumentListService();

        // Kreiraj ViewModels
        _documentListVM = new DocumentListViewModel(
            docListService,
            docTypesService,
            tagService);

        _documentDetailVM = new DocumentDetailViewModel();

        Console.WriteLine("✓ ViewModels kreirani");

        // ⭐ POVEŽI EVENT - Prikaži detail preko svega ⭐
        _documentListVM.OnDocumentSelected += (doc) =>
        {
            Console.WriteLine($"=== OnDocumentSelected EVENT! Document: {doc.Name} ===");
            _documentDetailVM.Document = doc;

            // Prikaži DocumentDetail preko trenutnog sadržaja
            MainContent.Content = _documentDetailControl;
            PageTitle.Text = LocalizationService.Get("Str_Title_DocumentDetail");
        };

        Console.WriteLine("✓ Event OnDocumentSelected povezan");

        // Kreiraj kontrole
        _documentListControl = new DocumentListControl();
        _documentDetailControl = new DocumentDetailControl();

        Console.WriteLine("✓ Kontrole kreirane");

        // Postavi DataContext
        _documentListControl.DataContext = _documentListVM;
        _documentDetailControl.DataContext = _documentDetailVM;

        Console.WriteLine("✓ DataContext postavljen");

        // Postavi callback za povratak nazad
        _documentDetailVM.OnBackRequested += () =>
        {
            Console.WriteLine("=== OnBackRequested EVENT! Povratak na listu ===");
            // Vrati se na DocumentList
            MainContent.Content = _documentListControl;
            PageTitle.Text = LocalizationService.Get("Str_Menu_Documents");
        };

        Console.WriteLine("✓ Event OnBackRequested povezan");
        Console.WriteLine("=== MAINWINDOW INICIJALIZACIJA ZAVRŠENA ===");
        Console.WriteLine("");

        // Nastavi praćenje dokumenata koji su ostali u obradi (posle ponovnog pokretanja)
        _uploadMonitor = new PendingUploadMonitor(
            new DocumentUploadService(),
            id => _ = OpenUploadedDocumentAsync(id),
            () => _ = Dispatcher.InvokeAsync(() => _documentListVM.RefreshAsync()));
        _uploadMonitor.ResumePending();

        // Automatski selektuj Documents pri pokretanju 
        MenuList.SelectedIndex = 0;
        _menuReady = true;

        // Osvježi naslov stranice kad se promijeni jezik
        LocalizationService.LanguageChanged += (_, _) => UpdatePageTitle();

        // Prikaži ime prijavljenog korisnika gore desno
        _ = LoadUserNameAsync();
    }

    private async Task LoadUserNameAsync()
    {
        var name = await new CurrentUserService().GetUsernameAsync();
        UserNameText.Text = name ?? string.Empty;
    }

    private void SignOut_Click(object sender, RoutedEventArgs e)
    {
        // Obriši sesiju i sačuvani token, pa vrati na prijavu
        new CredentialStorageService().ClearToken();
        SessionManager.Clear();

        var loginWindow = App.Services.GetRequiredService<LoginWindow>();
        loginWindow.Show();
        Close();
    }

    private void UpdatePageTitle()
    {
        if (MainContent.Content == _documentDetailControl)
        {
            PageTitle.Text = LocalizationService.Get("Str_Title_DocumentDetail");
            return;
        }

        if (GetSelectedMenuItem() is ListBoxItem item)
        {
            string key = item.Tag?.ToString() switch
            {
                "Documents" => "Str_Menu_Documents",
                "Tagovi" => "Str_Menu_Tags",
                "Upload" => "Str_Title_Upload",
                "Pending" => "Str_Menu_Processing",
                "Help" => "Str_Menu_Help",
                "Settings" => "Str_Menu_Settings",
                _ => null
            };

            if (key != null)
                PageTitle.Text = LocalizationService.Get(key);
        }
    }

    private UploadDocumentControl CreateUploadControl()
    {
        var viewModel = new UploadDocumentViewModel(
            new DocumentUploadService(),
            new DocumentTypesService(),
            _uploadMonitor);

        return new UploadDocumentControl { DataContext = viewModel };
    }

    // Posle uploada otvara detalje dokumenta; ako to ne uspije, otvara listu
    private async Task OpenUploadedDocumentAsync(int? documentId)
    {
        try
        {
            if (documentId is int id && await _documentListVM.OpenDocumentByIdAsync(id))
                return;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Greška pri otvaranju dokumenta: {ex.Message}");
        }

        ShowDocumentList(documentId);
    }

    // Otvara listu i označava dokument (ako je poznat ID)
    private async void ShowDocumentList(int? highlightId)
    {
        MenuList.SelectedIndex = 0; // vodi na Documents i sinhronizuje meni
        await _documentListVM.RefreshAsync(highlightId);
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control)
            return;

        string page = e.Key switch
        {
            Key.D => "Documents",
            Key.T => "Tagovi",
            Key.U => "Upload",
            Key.P => "Pending",
            Key.S => "Settings",
            Key.H => "Help",
            _ => null
        };

        if (page == null)
            return;

        var item = MenuList.Items.OfType<ListBoxItem>()
            .Concat(MenuListBottom.Items.OfType<ListBoxItem>())
            .FirstOrDefault(i => (string)i.Tag == page);
        if (item == null)
            return;

        // Reset izbora omogućava da se stranica otvori i kad je već izabrana (npr. iz detalja dokumenta)
        var owner = (ListBox)ItemsControl.ItemsControlFromItemContainer(item);
        owner.SelectedItem = null;
        owner.SelectedItem = item;
        e.Handled = true;
    }

    private ListBoxItem GetSelectedMenuItem() => (MenuList.SelectedItem ?? MenuListBottom.SelectedItem) as ListBoxItem;

    private void MenuList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is not ListBox list || list.SelectedItem is not ListBoxItem item)
            return;

        // Izabrana stavka je samo u jednoj listi, pa se u drugoj poništava
        var other = list == MenuList ? MenuListBottom : MenuList;
        other.SelectedItem = null;

        string page = item.Tag.ToString();

        // Sklони obavještenje pri sljedećoj akciji
        NotificationService.Dismiss();

        // Zatvori meni nakon izbora opcije
        if (_menuReady && DataContext is MainWindowModel model)
        {
            model.IsMenuExpanded = false;
        }

        switch (page)
        {
            case "Documents":
                PageTitle.Text = LocalizationService.Get("Str_Menu_Documents");
                MainContent.Content = _documentListControl;
                break;

            case "Tagovi":
                PageTitle.Text = LocalizationService.Get("Str_Menu_Tags");
                MainContent.Content = new TagManagementControl();
                break;

            case "Upload":
                PageTitle.Text = LocalizationService.Get("Str_Title_Upload");
                MainContent.Content = CreateUploadControl();
                break;

            case "Pending":
                PageTitle.Text = LocalizationService.Get("Str_Menu_Processing");
                MainContent.Content = new PendingUploadsControl(_uploadMonitor, id => _ = OpenUploadedDocumentAsync(id));
                break;

            case "Help":
                PageTitle.Text = LocalizationService.Get("Str_Menu_Help");
                MainContent.Content = new HelpControl();
                break;

            case "Settings":
                PageTitle.Text = LocalizationService.Get("Str_Menu_Settings");
                MainContent.Content = new SettingsControl();
                break;
        }
    }
}
