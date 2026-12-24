using Microsoft.AspNetCore.Components;

namespace SmartFinances.Ui.Ai.Panel;

public interface IAiPanelContext
{
    bool IsActive(string id);
    void Show(string id, RenderFragment content, Action? onCleared = null);
    void Clear();
}
