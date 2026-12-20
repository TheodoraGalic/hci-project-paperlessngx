using System.Collections.ObjectModel;
using HCI_2025_Project_Template.Services;

namespace HCI_2025_Project_Template.ViewModels;

public class PendingUploadRow
{
    public string Title { get; init; }
    public string SentAt { get; init; }
    public string Status { get; init; }
    public string Details { get; init; }
    public int? DocumentId { get; init; }
    public bool CanOpen => DocumentId.HasValue;
}

// Puni tabelu „U obradi” iz monitora: dokumenti u obradi i završeni danas.
public class PendingUploadsViewModel
{
    private readonly PendingUploadMonitor _monitor;

    public ObservableCollection<PendingUploadRow> Rows { get; } = new ObservableCollection<PendingUploadRow>();

    public PendingUploadsViewModel(PendingUploadMonitor monitor)
    {
        _monitor = monitor;
    }

    public void Refresh()
    {
        Rows.Clear();

        foreach (var item in _monitor.GetVisibleItems())
        {
            Rows.Add(new PendingUploadRow
            {
                Title = item.Title,
                SentAt = item.SentAt.ToString("dd.MM.yyyy HH:mm"),
                Status = StatusText(item.Status),
                Details = item.Status == PendingUploadStatus.Failed ? item.ErrorMessage : null,
                DocumentId = item.Status == PendingUploadStatus.Processed ? item.DocumentId : null
            });
        }
    }

    private static string StatusText(PendingUploadStatus status) => status switch
    {
        PendingUploadStatus.Processed => LocalizationService.Get("Str_Pending_Done"),
        PendingUploadStatus.Failed => LocalizationService.Get("Str_Pending_Failed"),
        _ => LocalizationService.Get("Str_Pending_InProgress")
    };
}
