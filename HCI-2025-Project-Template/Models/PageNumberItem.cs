namespace HCI_2025_Project_Template.Models;

public class PageNumberItem
{
    public int Number { get; set; }
    public bool IsSelected { get; set; }
    public bool IsEllipsis { get; set; } // "..." bez broja stranice
    public string Label => IsEllipsis ? "..." : Number.ToString();
}
