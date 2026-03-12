using System.Text.Json.Serialization;

namespace HCI_2025_Project_Template.Models;

public class Document
{
    [JsonPropertyName("title")]
    public string Name { get; set; }
    [JsonPropertyName("created")]
    public DateTime Date { get; set; }
    //public List<Tag> Tags { get; set; } 
    [JsonPropertyName("document_type")]
    public int? Type { get; set; }
}