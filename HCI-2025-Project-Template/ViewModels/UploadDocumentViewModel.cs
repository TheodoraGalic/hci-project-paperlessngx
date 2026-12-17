using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Input;
using HCI_2025_Project_Template.Commands;
using HCI_2025_Project_Template.Models;
using HCI_2025_Project_Template.Services;

namespace HCI_2025_Project_Template.ViewModels;

public class UploadDocumentViewModel : BaseViewModel
{
    private static readonly string[] AllowedExtensions = { ".pdf", ".png", ".jpg", ".jpeg", ".tif", ".tiff", ".txt" };
    private const long MaxFileSizeBytes = 50L * 1024 * 1024; // 50 MB
    private const int MaxTitleLength = 128;

    private readonly DocumentUploadService _uploadService;
    private string _filePath;
    private string _title = string.Empty;
    private DocumentType _selectedDocumentType;
    private DateTime? _created = DateTime.Today;
    private string _errorMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private double _uploadProgress;
    private bool _isUploading;
    private bool _isProcessing;

    public UploadDocumentViewModel(DocumentUploadService uploadService, DocumentTypesService documentTypesService)
    {
        _uploadService = uploadService;
        UploadCommand = new AsyncRelayCommand(UploadAsync, () => CanUpload);
        _ = LoadDocumentTypesAsync(documentTypesService);
    }

    public ObservableCollection<DocumentType> DocumentTypes { get; } = new ObservableCollection<DocumentType>();
    public ICommand UploadCommand { get; }

    // Kad je dokument obrađen, View vraća korisnika na listu i označava novi dokument (ID može biti null)
    public event Action<string> UploadSent;
    public event Action<int?, string> UploadCompleted;
    public event Action<string> UploadFailed;

    public string FileName => _filePath == null ? "Nije izabran fajl" : Path.GetFileName(_filePath);

    public string Title
    {
        get => _title;
        set { _title = value; OnPropertyChanged(); RaiseCanUpload(); }
    }

    public DocumentType SelectedDocumentType
    {
        get => _selectedDocumentType;
        set { _selectedDocumentType = value; OnPropertyChanged(); }
    }

    public DateTime? Created
    {
        get => _created;
        set { _created = value; OnPropertyChanged(); }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        set { _errorMessage = value; OnPropertyChanged(); }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    public double UploadProgress
    {
        get => _uploadProgress;
        set { _uploadProgress = value; OnPropertyChanged(); }
    }

    // Slanje u toku (progress bar je prikazan)
    public bool IsUploading
    {
        get => _isUploading;
        set { _isUploading = value; OnPropertyChanged(); RaiseCanUpload(); }
    }

    // Slanje je završeno, Paperless još obrađuje dokument (progress bar je neodređen)
    public bool IsProcessing
    {
        get => _isProcessing;
        set { _isProcessing = value; OnPropertyChanged(); }
    }

    public bool CanUpload => _filePath != null && !string.IsNullOrWhiteSpace(Title) && !IsUploading;

    // Poziva View, i iz file pickera i iz drag & drop-a
    public void SetFile(string path)
    {
        var error = ValidateFile(path);
        if (error != null)
        {
            ErrorMessage = error;
            return;
        }

        ErrorMessage = string.Empty;
        _filePath = path;

        // Naslov se popunjava iz imena fajla, ali korisnik ga može promijeniti
        if (string.IsNullOrWhiteSpace(Title))
            Title = Path.GetFileNameWithoutExtension(path);

        OnPropertyChanged(nameof(FileName));
        RaiseCanUpload();
    }

    private static string ValidateFile(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return $"Format '{extension}' nije podržan. Dozvoljeni formati: pdf, png, jpg, tif, txt.";

        if (new FileInfo(path).Length > MaxFileSizeBytes)
            return "Fajl je veći od 50 MB.";

        return null;
    }

    private string ValidateForm()
    {
        if (string.IsNullOrWhiteSpace(Title))
            return "Unesite naslov dokumenta.";

        if (Title.Trim().Length > MaxTitleLength)
            return $"Naslov može imati najviše {MaxTitleLength} karaktera.";

        return null;
    }

    private async Task UploadAsync()
    {
        var formError = ValidateForm();
        if (formError != null)
        {
            ErrorMessage = formError;
            return;
        }

        var title = Title.Trim();

        try
        {
            IsUploading = true;
            ErrorMessage = string.Empty;
            UploadProgress = 0;
            StatusMessage = "Slanje fajla...";

            var progress = new Progress<double>(percent =>
            {
                UploadProgress = percent;
                StatusMessage = $"Slanje fajla... {percent:0}%";
            });

            var taskId = await _uploadService.UploadAsync(
                _filePath,
                title,
                SelectedDocumentType?.Id,
                Created,
                Array.Empty<int>(), // tagovi se dodaju u sljedećem koraku
                progress);

            IsProcessing = true;
            StatusMessage = "Paperless obrađuje dokument...";
            UploadSent?.Invoke(title);

            var documentId = await _uploadService.WaitForProcessingAsync(taskId);

            StatusMessage = "Dokument je obrađen.";
            UploadCompleted?.Invoke(documentId, title);
        }
        catch (Exception ex)
        {
            StatusMessage = string.Empty;
            ErrorMessage = ex.Message;
            UploadFailed?.Invoke(ex.Message);
        }
        finally
        {
            IsProcessing = false;
            IsUploading = false;
        }
    }

    private async Task LoadDocumentTypesAsync(DocumentTypesService documentTypesService)
    {
        var types = await documentTypesService.GetAllDocumentTypesAsync();

        DocumentTypes.Clear();
        foreach (var type in types)
            DocumentTypes.Add(type);
    }

    private void RaiseCanUpload() => (UploadCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
}
