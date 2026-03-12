namespace HCI_2025_Project_Template.Models;

public class PagedResponse<T>
{
    //[JsonProperty("count")]
    public int Count { get; set; }

    public string Next { get; set; }

    public string Previous { get; set; }

    public List<T> Results { get; set; }
}