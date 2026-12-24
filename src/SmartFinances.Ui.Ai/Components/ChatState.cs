namespace SmartFinances.Ui.Ai.Components;

/// <summary>
/// Manages UI state for the AI chat component view.
/// </summary>
public class ChatComponentState
{
    public event Action? OnStateChanged;

    private bool _rawView;
    public bool RawView
    {
        get => _rawView;
        set
        {
            if (_rawView != value)
            {
                _rawView = value;
                OnStateChanged?.Invoke();
            }
        }
    }

    private bool _showToolCalls;
    public bool ShowToolCalls
    {
        get => _showToolCalls;
        set
        {
            if (_showToolCalls != value)
            {
                _showToolCalls = value;
                OnStateChanged?.Invoke();
            }
        }
    }

    private bool _showMarkdownTestFeed;
    public bool ShowMarkdownTestFeed
    {
        get => _showMarkdownTestFeed;
        set
        {
            if (_showMarkdownTestFeed != value)
            {
                _showMarkdownTestFeed = value;
                OnStateChanged?.Invoke();
            }
        }
    }
}
