using System.Text.Json.Serialization;

namespace HCI_2025_Project_Template.Models;

public class Correspondent
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("document_count")]
    public int DocumentCount { get; set; }
}
