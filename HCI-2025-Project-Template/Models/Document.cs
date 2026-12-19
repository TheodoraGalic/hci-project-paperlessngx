using System.Text.Json.Serialization;
using System.Windows.Media.Imaging;

namespace HCI_2025_Project_Template.Models;

public class Document
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("title")]
    public string Name { get; set; }

    [JsonPropertyName("created")]
    public DateTime Date { get; set; }

    [JsonIgnore]
    public DateTime CreatedDate => Date; // Alias za Date

    [JsonPropertyName("original_file_name")]
    public string OriginalFileName { get; set; }

    [JsonPropertyName("added")]
    public DateTime? AddedDate { get; set; }

    [JsonPropertyName("modified")]
    public DateTime? ModifiedDate { get; set; }

    [JsonPropertyName("tags")]
    public List<int> TagIds { get; set; } = new List<int>();

    [JsonPropertyName("document_type")]
    public int? IdDocumentType { get; set; }

    [JsonPropertyName("correspondent")]
    public int? CorrespondentId { get; set; }

    [JsonPropertyName("archive_serial_number")]
    public int? ArchiveSerialNumber { get; set; }

    // UI properties - NE SMIJU imati [JsonPropertyName] atribut!
    [JsonIgnore]
    public string DocumentTypeName { get; set; }

    // Slika prve stranice, UI svojstvo - NE SMIJE imati [JsonPropertyName]
    [JsonIgnore]
    public BitmapImage Thumbnail { get; set; }

    [JsonIgnore]
    public bool IsHighlighted { get; set; }

    [JsonIgnore]
    public List<Tag> TagObjects { get; set; } = new List<Tag>();

    [JsonIgnore]
    public string TagsDisplay
    {
        get => TagObjects != null && TagObjects.Count > 0
            ? string.Join(", ", TagObjects.Select(t => t.Name))
            : "Bez tagova";
    }

    [JsonIgnore]
    public string TypeDisplay
    {
        get => !string.IsNullOrEmpty(DocumentTypeName)
            ? DocumentTypeName
            : (IdDocumentType.HasValue ? $"Tip {IdDocumentType.Value}" : "Bez tipa");
    }
}