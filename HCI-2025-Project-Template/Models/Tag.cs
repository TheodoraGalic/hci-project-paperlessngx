using System.Text.Json.Serialization;

namespace HCI_2025_Project_Template.Models;

public class Tag
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("color")]
    public string Color { get; set; }

    [JsonPropertyName("text_color")]
    public string TextColor { get; set; }

    [JsonPropertyName("matching_algorithm")]
    public int MatchingAlgorithmId { get; set; }

    [JsonIgnore]
    public string MatchingAlgorithm
    {
        get
        {
            return MatchingAlgorithmId switch
            {
                0 => "None",
                1 => "Any word",
                2 => "All words",
                3 => "Exact match",
                4 => "Regular expression",
                5 => "Fuzzy word",
                6 => "Automatic",
                _ => "Automatic"
            };
        }
        set
        {
            MatchingAlgorithmId = value?.ToLower() switch
            {
                "none" => 0,
                "any word" => 1,
                "all words" => 2,
                "exact match" => 3,
                "regular expression" => 4,
                "fuzzy word" => 5,
                "automatic" => 6,
                _ => 6
            };
        }
    }

    [JsonPropertyName("is_inbox_tag")]
    public bool IsInboxTag { get; set; }

    [JsonPropertyName("document_count")]
    public int DocumentCount { get; set; }
}

/*
 * {
      "id": 841,
      "slug": "abc",
      "name": "abc",
      "color": "#00A7FF",
      "text_color": "#000000",
      "match": "",
      "matching_algorithm": 1,
      "is_insensitive": true,
      "is_inbox_tag": true,
      "document_count": 17,
      "owner": 4,
      "user_can_change": true
    },
*/