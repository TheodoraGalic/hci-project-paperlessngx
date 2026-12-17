using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace HCI_2025_Project_Template.Services;

public class PendingUpload
{
    public string TaskId { get; set; }
    public string Title { get; set; }
    public DateTime SentAt { get; set; }
}

// Čuva dokumente koji čekaju obradu u Paperless-u, da stanje ostane i posle zatvaranja aplikacije.
public class PendingUploadStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "HCI-Paperless",
        "pending-uploads.json");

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
        var list = Load();
        list.RemoveAll(x => x.TaskId == item.TaskId);
        list.Add(item);
        Save(list);
    }

    public void Remove(string taskId)
    {
        var list = Load();
        if (list.RemoveAll(x => x.TaskId == taskId) > 0)
            Save(list);
    }

    private static void Save(List<PendingUpload> list)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        File.WriteAllText(FilePath, JsonSerializer.Serialize(list));
    }
}
