using System;
using HCI_2025_Project_Template.Services;
using HCI_2025_Project_Template.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace HCI_2025_Project_Template.Views;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly DocumentListViewModel _documentListVM;
    private readonly DocumentDetailViewModel _documentDetailVM;
    private readonly DocumentListControl _documentListControl;
    private readonly DocumentDetailControl _documentDetailControl;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowModel();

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
            PageTitle.Text = "Detalji dokumenta";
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
            PageTitle.Text = "Dokumenti";
        };

        Console.WriteLine("✓ Event OnBackRequested povezan");
        Console.WriteLine("=== MAINWINDOW INICIJALIZACIJA ZAVRŠENA ===");
        Console.WriteLine("");

        // Automatski selektuj Documents pri pokretanju 
        MenuList.SelectedIndex = 0;
    }

    private UploadDocumentControl CreateUploadControl()
    {
        var viewModel = new UploadDocumentViewModel(
            new DocumentUploadService(),
            new DocumentTypesService());

        viewModel.UploadSent += title =>
            NotificationService.Show($"Dokument „{title}“ je poslat na obradu.");

        viewModel.UploadCompleted += (documentId, title) =>
            NotificationService.ShowWithAction(
                $"Dokument „{title}“ je obrađen.",
                "PRIKAŽI",
                () => ShowDocumentList(documentId));

        viewModel.UploadFailed += message =>
            NotificationService.Show($"Otpremanje nije uspjelo: {message}");

        return new UploadDocumentControl { DataContext = viewModel };
    }

    // Otvara listu i označava dokument (ako je poznat ID)
    private async void ShowDocumentList(int? highlightId)
    {
        MenuList.SelectedIndex = 0; // vodi na Documents i sinhronizuje meni
        await _documentListVM.RefreshAsync(highlightId);
    }

    private void MenuList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MenuList.SelectedItem is ListBoxItem item)
        {
            string page = item.Tag.ToString();

            switch (page)
            {
                case "Documents":
                    PageTitle.Text = "Dokumenti";
                    MainContent.Content = _documentListControl;
                    break;

                case "Tagovi":
                    PageTitle.Text = "Tagovi";
                    MainContent.Content = new TagManagementControl();
                    break;

                case "Upload":
                    PageTitle.Text = "Otpremi dokument";
                    MainContent.Content = CreateUploadControl();
                    break;

                case "Settings":
                    PageTitle.Text = "Settings";
                    MainContent.Content = new SettingsControl();
                    break;
            }
        }
    }
}
