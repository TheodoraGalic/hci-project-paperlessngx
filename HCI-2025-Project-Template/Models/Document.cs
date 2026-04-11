using System.Text.Json.Serialization;

namespace HCI_2025_Project_Template.Models;

public class Document
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("title")]
    public string Name { get; set; }

    [JsonPropertyName("created")]
    public DateTime Date { get; set; }

    [JsonPropertyName("added")]
    public DateTime? AddedDate { get; set; }

    [JsonPropertyName("modified")]
    public DateTime? ModifiedDate { get; set; }

    [JsonPropertyName("tags")]
    public List<int> TagIds { get; set; } = new List<int>();

    [JsonPropertyName("document_type")]
    public int? IdDocumentType { get; set; }

    //[JsonPropertyName("correspondent")]
    //public int? CorrespondentId { get; set; }

    //[JsonPropertyName("archive_serial_number")]
    //public int? ArchiveSerialNumber { get; set; }

    // UI properties
    [JsonIgnore]
    public string DocumentTypeName { get; set; }

    [JsonIgnore]
    public string Tags
    {
        get => TagIds != null && TagIds.Count > 0
            ? string.Join(", ", TagIds.Select(t => $"Tag {t}"))
            : "Bez tagova";
    }

    [JsonIgnore]
    public string Type
    {
        get => IdDocumentType.HasValue
            ? $"Tip {IdDocumentType.Value}"
            : "Bez tipa";
    }
}