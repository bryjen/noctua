namespace SmartFinances.Models;

/// <summary>
/// UI tree node for category selection. Not an EF entity, just a helper for component state.
/// </summary>
public class CategoryNode
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<CategoryNode> Children { get; set; } = [];
    public bool IsExpanded { get; set; } = false;
    public bool? IsChecked { get; set; } = false; // null = indeterminate
}
