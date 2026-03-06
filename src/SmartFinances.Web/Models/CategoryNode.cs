namespace SmartFinances.Web.Models;

public class CategoryNode
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<CategoryNode> Children { get; set; } = [];
    public bool IsExpanded { get; set; } = false;
    public bool? IsChecked { get; set; } = false; // null = indeterminate
}
