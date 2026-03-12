namespace HCI_2025_Project_Template.Models;

public class PageResult<T>
{
    public List<T> Items { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public int CurrentPage { get; set; }
}