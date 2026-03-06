namespace SmartFinances.Web.Components.Temp.CategoryTree;

using Microsoft.AspNetCore.Components;
using SmartFinances.Web.Models;

public partial class CategoryTree : ComponentBase
{
    [Parameter]
    public List<CategoryNode> Nodes { get; set; } = [];

    [Parameter]
    public EventCallback<List<string>> OnSelectionChanged { get; set; }

    /// <summary>
    /// Toggle a node's checked state and sync the entire tree.
    /// </summary>
    public void ToggleNode(CategoryNode node)
    {
        // null or false → true; true → false
        var newValue = node.IsChecked != true;
        SetDescendants(node, newValue);

        // Recalculate all parents
        foreach (var root in Nodes)
        {
            RecalcParent(root);
        }

        // Notify parent
        _ = OnSelectionChanged.InvokeAsync(GetCheckedKeys());
        StateHasChanged();
    }

    /// <summary>
    /// Toggle a node's expanded state.
    /// </summary>
    public void ToggleExpand(CategoryNode node)
    {
        node.IsExpanded = !node.IsExpanded;
        StateHasChanged();
    }

    /// <summary>
    /// Downward sync: set all descendants to the given value.
    /// </summary>
    private static void SetDescendants(CategoryNode node, bool value)
    {
        node.IsChecked = value;
        foreach (var child in node.Children)
        {
            SetDescendants(child, value);
        }
    }

    /// <summary>
    /// Upward sync: recalculate parent state from children.
    /// Returns true if this node is checked.
    /// </summary>
    private static bool RecalcParent(CategoryNode node)
    {
        if (node.Children.Count == 0)
        {
            return node.IsChecked == true;
        }

        var childResults = node.Children.Select(RecalcParent).ToList();

        // If all children are checked, parent is checked
        // If none are checked, parent is unchecked
        // If some are checked, parent is indeterminate (null)
        node.IsChecked = childResults.All(x => x) ? true
                       : childResults.Any(x => x) ? null
                       : false;

        return node.IsChecked == true;
    }

    /// <summary>
    /// Get all checked leaf nodes as a list of keys.
    /// </summary>
    private List<string> GetCheckedKeys()
    {
        var keys = new List<string>();
        CollectCheckedLeaves(Nodes, keys);
        return keys;
    }

    /// <summary>
    /// Recursively collect all checked leaf node keys.
    /// </summary>
    private static void CollectCheckedLeaves(IEnumerable<CategoryNode> nodes, List<string> keys)
    {
        foreach (var n in nodes)
        {
            if (n.Children.Count == 0 && n.IsChecked == true)
            {
                keys.Add(n.Key);
            }
            else
            {
                CollectCheckedLeaves(n.Children, keys);
            }
        }
    }
}
