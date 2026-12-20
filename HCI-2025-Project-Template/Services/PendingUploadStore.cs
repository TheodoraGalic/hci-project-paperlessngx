using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace HCI_2025_Project_Template.Services;

public enum PendingUploadStatus
{
    Pending,
    Processed,
    Failed
}

public class PendingUpload
{
    public string TaskId { get; set; }
    public string Title { get; set; }
    public DateTime SentAt { get; set; }
    public PendingUploadStatus Status { get; set; } = PendingUploadStatus.Pending;
    public DateTime? CompletedAt { get; set; }
    public int? DocumentId { get; set; }
    public string ErrorMessage { get; set; }
}

// Čuva dokumente koji čekaju obradu i one obrađene danas, da stanje ostane i posle zatvaranja aplikacije.
public class PendingUploadStore
{
    private const int MaxFinishedToShow = 10;

    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "HCI-Paperless",
        "pending-uploads.json");

    private readonly object _lock = new object();

    public List<PendingUpload> Load()
    {
        if (!File.Exists(FilePath))
            return new List<PendingUpload>();

        try
        {
            return JsonSerializer.Deserialize<List<PendingUpload>>(File.ReadAllText(FilePath))
                   ?? new List<PendingUpload>();
        }
        catch (JsonException)
        {
            return new List<PendingUpload>(); // oštećen fajl: počinjemo ispočetka
        }
    }

    public void Add(PendingUpload item)
    {
        lock (_lock)
        {
            var list = Load();
            list.RemoveAll(x => x.TaskId == item.TaskId);
            list.Add(item);
            Save(list);
        }
    }

    public void MarkProcessed(string taskId, int? documentId)
    {
        Update(taskId, item =>
        {
            item.Status = PendingUploadStatus.Processed;
            item.DocumentId = documentId;
            item.CompletedAt = DateTime.Now;
        });
    }

    public void MarkFailed(string taskId, string message)
    {
        Update(taskId, item =>
        {
            item.Status = PendingUploadStatus.Failed;
            item.ErrorMessage = message;
            item.CompletedAt = DateTime.Now;
        });
    }

    // Završene stavke iz ranijih dana se brišu, pa lista uvijek prikazuje samo današnje.
    public void RemoveFinishedBefore(DateTime day)
    {
        lock (_lock)
        {
            var list = Load();
            if (list.RemoveAll(x => x.Status != PendingUploadStatus.Pending
                                    && (x.CompletedAt == null || x.CompletedAt.Value.Date < day)) > 0)
            {
                Save(list);
            }
        }
    }

    // Prvo dokumenti u obradi (najnoviji prvi), zatim završeni danas (najnoviji prvi, najviše 10).
    public List<PendingUpload> GetVisible(DateTime now)
    {
        lock (_lock)
        {
            var all = Load();
            var inProgress = all
                .Where(x => x.Status == PendingUploadStatus.Pending)
                .OrderByDescending(x => x.SentAt);
            var finished = all
                .Where(x => x.Status != PendingUploadStatus.Pending && x.CompletedAt.HasValue && x.CompletedAt.Value.Date == now.Date)
                .OrderByDescending(x => x.CompletedAt)
                .Take(MaxFinishedToShow);
            return inProgress.Concat(finished).ToList();
        }
    }

    private void Update(string taskId, Action<PendingUpload> change)
    {
        lock (_lock)
        {
            var list = Load();
            var item = list.FirstOrDefault(x => x.TaskId == taskId);
            if (item == null)
                return;

            change(item);
            Save(list);
        }
    }

    private static void Save(List<PendingUpload> list)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        File.WriteAllText(FilePath, JsonSerializer.Serialize(list));
    }
}
