using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using HCI_2025_Project_Template.Commands;
using HCI_2025_Project_Template.Models;
using HCI_2025_Project_Template.Services;

namespace HCI_2025_Project_Template.ViewModels;

public class DocumentDetailViewModel : INotifyPropertyChanged
{
    private readonly CredentialStorageService _credentialStorage;
    private Document? _document;
    private bool _isLoadingPreview;
    private string _correspondentName = string.Empty;
    private string _pdfUrl = string.Empty;

    public Document? Document
    {
        get => _document;
        set
        {
            _document = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasDocument));

            if (_document != null)
            {
                _ = LoadDocumentDetailsAsync();
            }
        }
    }

    public bool HasDocument => Document != null;

    public bool IsLoadingPreview
    {
        get => _isLoadingPreview;
        set
        {
            _isLoadingPreview = value;
            OnPropertyChanged();
        }
    }

    public string CorrespondentName
    {
        get => _correspondentName;
        set
        {
            _correspondentName = value;
            OnPropertyChanged();
        }
    }

    public string PdfUrl
    {
        get => _pdfUrl;
        set
        {
            _pdfUrl = value;
            OnPropertyChanged();
        }
    }

    public ICommand DownloadDocumentCommand { get; }
    public ICommand OpenInBrowserCommand { get; }
    public ICommand BackCommand { get; }

    public event Action OnBackRequested;

    public DocumentDetailViewModel()
    {
        _credentialStorage = new CredentialStorageService();

        DownloadDocumentCommand = new AsyncRelayCommand(DownloadDocument, () => HasDocument);
        OpenInBrowserCommand = new AsyncRelayCommand(OpenInBrowser, () => HasDocument);
        BackCommand = new AsyncRelayCommand(GoBack);
    }

    private async Task LoadDocumentDetailsAsync()
    {
        if (Document == null) return;

        try
        {
            IsLoadingPreview = true;

            // Postavi PDF URL
            PdfUrl = $"{ApiConfig.BaseUrl}api/documents/{Document.Id}/preview/";
            Console.WriteLine($"PDF URL: {PdfUrl}");

            // Ovdje možeš učitati dodatne detalje ako je potrebno
            // Npr. korespondenta, dodatne metapodatke, itd.

            if (Document.CorrespondentId.HasValue)
            {
                // TODO: Učitaj korespondenta iz API-ja
                CorrespondentName = string.Format(LocalizationService.Get("Str_Correspondent_Number"), Document.CorrespondentId.Value);
            }

            await Task.Delay(500); // Simulacija učitavanja
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Greška pri učitavanju detalja: {ex.Message}");
        }
        finally
        {
            //IsLoadingPreview = false;
        }
    }

    private async Task DownloadDocument()
    {
        if (Document == null) return;

        try
        {
            var token = _credentialStorage.LoadToken();
            var downloadUrl = $"{ApiConfig.BaseUrl}api/documents/{Document.Id}/download/";

            Console.WriteLine($"Download URL: {downloadUrl}");

            // Otvori URL u browseru koji će automatski pokrenuti download
            Process.Start(new ProcessStartInfo
            {
                FileName = downloadUrl,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Greška pri download-u: {ex.Message}");
            System.Windows.MessageBox.Show(
                string.Format(LocalizationService.Get("Str_Detail_DownloadError"), ex.Message),
                LocalizationService.Get("Str_Common_Error"),
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
    }

    private async Task OpenInBrowser()
    {
        if (Document == null) return;

        try
        {
            var url = $"{ApiConfig.BaseUrl}documents/{Document.Id}/";

            Console.WriteLine($"Opening URL: {url}");

            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Greška pri otvaranju: {ex.Message}");
            System.Windows.MessageBox.Show(
                string.Format(LocalizationService.Get("Str_Detail_OpenError"), ex.Message),
                LocalizationService.Get("Str_Common_Error"),
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
    }

    private async Task GoBack()
    {
        Console.WriteLine("=== POVRATAK NA LISTU DOKUMENATA ===");
        OnBackRequested?.Invoke();
        return;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
