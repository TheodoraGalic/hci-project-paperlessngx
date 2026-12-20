using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace HCI_2025_Project_Template.Services;

// Prati dokumente koji čekaju obradu. Radi nezavisno od stranice i nastavlja se pri pokretanju aplikacije.
public class PendingUploadMonitor
{
    private static readonly TimeSpan MaxWaitTime = TimeSpan.FromHours(3);

    private readonly DocumentUploadService _uploadService;
    private readonly PendingUploadStore _store = new PendingUploadStore();
    private readonly Action<int?> _showDocument;
    private readonly Action _refreshDocuments;
    private readonly HashSet<string> _watching = new HashSet<string>();

    // Javlja se kad se promijeni stanje obrada (koristi tabela „U obradi”). Može doći sa pozadinske niti.
    public event Action StateChanged;

    public PendingUploadMonitor(DocumentUploadService uploadService, Action<int?> showDocument, Action refreshDocuments)
    {
        _uploadService = uploadService;
        _showDocument = showDocument;
        _refreshDocuments = refreshDocuments;
    }

    // Stavke za tabelu: u obradi, pa završene danas.
    public List<PendingUpload> GetVisibleItems() => _store.GetVisible(DateTime.Now);

    // Poziva se pri pokretanju aplikacije: nastavlja praćenje dokumenata koji su ostali u obradi.
    public void ResumePending()
    {
        _store.RemoveFinishedBefore(DateTime.Now.Date);

        foreach (var item in _store.Load().Where(x => x.Status == PendingUploadStatus.Pending))
        {
            if (DateTime.Now - item.SentAt > MaxWaitTime)
                _store.MarkFailed(item.TaskId, LocalizationService.Get("Str_Pending_Timeout"));
            else
                Watch(item);
        }

        StateChanged?.Invoke();
    }

    // Poziva se odmah posle slanja fajla.
    public void Track(string taskId, string title)
    {
        var item = new PendingUpload { TaskId = taskId, Title = title, SentAt = DateTime.Now };
        _store.Add(item);
        NotificationService.Show(string.Format(LocalizationService.Get("Str_Upload_NotifySent"), title));
        StateChanged?.Invoke();
        Watch(item);
    }

    private void Watch(PendingUpload item)
    {
        if (!_watching.Add(item.TaskId))
            return;

        _ = WatchAsync(item);
    }

    private async Task WatchAsync(PendingUpload item)
    {
        try
        {
            var remaining = MaxWaitTime - (DateTime.Now - item.SentAt);
            if (remaining <= TimeSpan.Zero)
                remaining = TimeSpan.FromSeconds(1);

            using var timeout = new CancellationTokenSource(remaining);
            var documentId = await _uploadService.WaitForProcessingAsync(item.TaskId, item.Title, item.SentAt, timeout.Token);

            _store.MarkProcessed(item.TaskId, documentId);
            _refreshDocuments(); // novi dokument mora biti prvi na listi
            NotificationService.ShowWithAction(
                string.Format(LocalizationService.Get("Str_Upload_NotifyProcessed"), item.Title),
                LocalizationService.Get("Str_Upload_Show"),
                () => _showDocument(documentId));
        }
        catch (OperationCanceledException)
        {
            _store.MarkFailed(item.TaskId, LocalizationService.Get("Str_Pending_Timeout"));
            NotificationService.Show(string.Format(LocalizationService.Get("Str_Upload_NotifyTooLong"), item.Title));
        }
        catch (Exception ex)
        {
            _store.MarkFailed(item.TaskId, ex.Message);
            NotificationService.Show(string.Format(LocalizationService.Get("Str_Upload_NotifyFailed"), item.Title, ex.Message));
        }
        finally
        {
            _watching.Remove(item.TaskId);
            StateChanged?.Invoke();
        }
    }
}
