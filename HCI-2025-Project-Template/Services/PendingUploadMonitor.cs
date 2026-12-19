using System;
using System.Collections.Generic;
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

    public PendingUploadMonitor(DocumentUploadService uploadService, Action<int?> showDocument, Action refreshDocuments)
    {
        _uploadService = uploadService;
        _showDocument = showDocument;
        _refreshDocuments = refreshDocuments;
    }

    // Poziva se pri pokretanju aplikacije: nastavlja praćenje dokumenata koji su ostali u obradi.
    public void ResumePending()
    {
        foreach (var item in _store.Load())
        {
            if (DateTime.Now - item.SentAt > MaxWaitTime)
                _store.Remove(item.TaskId);
            else
                Watch(item);
        }
    }

    // Poziva se odmah posle slanja fajla.
    public void Track(string taskId, string title)
    {
        var item = new PendingUpload { TaskId = taskId, Title = title, SentAt = DateTime.Now };
        _store.Add(item);
        NotificationService.Show(string.Format(LocalizationService.Get("Str_Upload_NotifySent"), title));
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

            _store.Remove(item.TaskId);
            _refreshDocuments(); // novi dokument mora biti prvi na listi
            NotificationService.ShowWithAction(
                string.Format(LocalizationService.Get("Str_Upload_NotifyProcessed"), item.Title),
                LocalizationService.Get("Str_Upload_Show"),
                () => _showDocument(documentId));
        }
        catch (OperationCanceledException)
        {
            _store.Remove(item.TaskId);
            NotificationService.Show(string.Format(LocalizationService.Get("Str_Upload_NotifyTooLong"), item.Title));
        }
        catch (Exception ex)
        {
            _store.Remove(item.TaskId);
            NotificationService.Show(string.Format(LocalizationService.Get("Str_Upload_NotifyFailed"), item.Title, ex.Message));
        }
        finally
        {
            _watching.Remove(item.TaskId);
        }
    }
}
