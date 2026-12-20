using System.Collections.ObjectModel;
using System.IO;
using System.Threading;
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
    private readonly PendingUploadMonitor _monitor;
    private string _filePath;
    private string _title = string.Empty;
    private DocumentType _selectedDocumentType;
    private DateTime? _created = DateTime.Today;
    private string _errorMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private double _uploadProgress;
    private bool _isUploading;
    private string _titleErrorMessage = string.Empty;
    private bool _titleTaken;
    private CancellationTokenSource _titleCheckCts;

    public UploadDocumentViewModel(DocumentUploadService uploadService,
                                   DocumentTypesService documentTypesService,
                                   PendingUploadMonitor monitor)
    {
        _uploadService = uploadService;
        _monitor = monitor;
        UploadCommand = new AsyncRelayCommand(UploadAsync, () => CanUpload);
        _ = LoadDocumentTypesAsync(documentTypesService);
    }

    public ObservableCollection<DocumentType> DocumentTypes { get; } = new ObservableCollection<DocumentType>();
    public ICommand UploadCommand { get; }

    public string FileName => _filePath == null ? LocalizationService.Get("Str_Upload_NoFile") : Path.GetFileName(_filePath);

    public string Title
    {
        get => _title;
        set { _title = value; OnPropertyChanged(); RaiseCanUpload(); ScheduleTitleCheck(); }
    }

    // Poruka ispod polja za naslov (npr. naslov već postoji)
    public string TitleErrorMessage
    {
        get => _titleErrorMessage;
        private set { _titleErrorMessage = value; OnPropertyChanged(); }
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

    public bool IsUploading
    {
        get => _isUploading;
        set { _isUploading = value; OnPropertyChanged(); RaiseCanUpload(); }
    }

    public bool CanUpload => _filePath != null && !string.IsNullOrWhiteSpace(Title) && !_titleTaken && !IsUploading;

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

        // Naslov se odmah postavlja iz imena novog fajla (korisnik ga može promijeniti),
        // a promjena naslova pokreće provjeru duplikata
        Title = Path.GetFileNameWithoutExtension(path);

        OnPropertyChanged(nameof(FileName));
        RaiseCanUpload();
    }

    private static string ValidateFile(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return string.Format(LocalizationService.Get("Str_Upload_FormatNotSupported"), extension);

        if (new FileInfo(path).Length == 0)
            return LocalizationService.Get("Str_Upload_FileEmpty");

        if (new FileInfo(path).Length > MaxFileSizeBytes)
            return LocalizationService.Get("Str_Upload_FileTooLarge");

        return null;
    }

    private string ValidateForm()
    {
        if (string.IsNullOrWhiteSpace(Title))
            return LocalizationService.Get("Str_Upload_TitleRequired");

        if (Title.Trim().Length > MaxTitleLength)
            return string.Format(LocalizationService.Get("Str_Upload_TitleTooLong"), MaxTitleLength);

        return null;
    }

    // Naslov se provjerava dok korisnik kuca, pa se zahtjev ne šalje na svako slovo
    private void ScheduleTitleCheck()
    {
        _titleCheckCts?.Cancel();
        _titleCheckCts = null;

        if (string.IsNullOrWhiteSpace(Title))
        {
            ApplyTitleResult(false);
            return;
        }

        var cts = _titleCheckCts = new CancellationTokenSource();
        _ = CheckTitleAsync(Title.Trim(), cts.Token);
    }

    private async Task CheckTitleAsync(string title, CancellationToken token)
    {
        try
        {
            await Task.Delay(500, token);
            bool exists = await _uploadService.TitleExistsAsync(title, token);
            if (!token.IsCancellationRequested)
                ApplyTitleResult(exists);
        }
        catch (OperationCanceledException)
        {
            // Korisnik je promijenio naslov prije kraja provjere
        }
    }

    private void ApplyTitleResult(bool exists)
    {
        _titleTaken = exists;
        TitleErrorMessage = exists ? LocalizationService.Get("Str_Upload_TitleTaken") : string.Empty;
        RaiseCanUpload();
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

        // Provjera još jednom prije slanja, jer je između kucanja i klika mogao neko drugi dodati dokument
        if (await _uploadService.TitleExistsAsync(title))
        {
            ApplyTitleResult(true);
            return;
        }

        try
        {
            IsUploading = true;
            ErrorMessage = string.Empty;
            UploadProgress = 0;
            StatusMessage = LocalizationService.Get("Str_Upload_Sending");

            var progress = new Progress<double>(percent =>
            {
                UploadProgress = percent;
                StatusMessage = string.Format(LocalizationService.Get("Str_Upload_SendingPercent"), percent.ToString("0"));
            });

            var taskId = await _uploadService.UploadAsync(
                _filePath,
                title,
                SelectedDocumentType?.Id,
                Created,
                Array.Empty<int>(), // tagovi se dodaju u sljedećem koraku
                progress);

            // Praćenje obrade preuzima monitor, pa korisnik može da napusti ovu stranicu
            _monitor.Track(taskId, title);
            StatusMessage = LocalizationService.Get("Str_Upload_Sent");
        }
        catch (Exception ex)
        {
            StatusMessage = string.Empty;
            ErrorMessage = ex.Message;
        }
        finally
        {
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
