using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;
using SmartFinances.Web.Services.Diagnostics;

namespace SmartFinances.Web.Components;

public partial class DiagnosticLogsDialog : ComponentBase, IAsyncDisposable
{
    [Parameter]
    public bool IsOpen { get; set; }

    [Parameter]
    public string OperationId { get; set; } = string.Empty;

    [Parameter]
    public EventCallback OnClose { get; set; }

    [Inject]
    private NavigationManager NavigationManager { get; set; } = null!;

    private HubConnection? HubConnection;
    private List<LogEntry> LogEntries = new();
    private ElementReference LogsContainer;

    protected override async Task OnParametersSetAsync()
    {
        if (IsOpen && !string.IsNullOrEmpty(OperationId) && HubConnection == null)
        {
            await ConnectToHub();
        }
    }

    private async Task ConnectToHub()
    {
        try
        {
            HubConnection = new HubConnectionBuilder()
                .WithUrl(NavigationManager.ToAbsoluteUri("/hubs/diagnostics"))
                .WithAutomaticReconnect()
                .Build();

            HubConnection.On<LogEntry>("LogEntry", entry =>
            {
                LogEntries.Add(entry);
                StateHasChanged();
            });

            HubConnection.On<string>("LogError", error =>
            {
                LogEntries.Add(new LogEntry(OperationId, "Error", error, DateTime.UtcNow, null));
                StateHasChanged();
            });

            await HubConnection.StartAsync();
            await HubConnection.InvokeAsync("SubscribeToOperationAsync", OperationId);
        }
        catch (Exception ex)
        {
            LogEntries.Add(new LogEntry(OperationId, "Error", $"Failed to connect: {ex.Message}", DateTime.UtcNow, null));
            StateHasChanged();
        }
    }

    private string GetLogLevelClass(string level) => level.ToLower() switch
    {
        "error" => "text-red-400",
        "warning" => "text-yellow-400",
        "information" => "text-green-400",
        "debug" => "text-gray-500",
        _ => "text-white"
    };

    private async Task Close()
    {
        IsOpen = false;
        await OnClose.InvokeAsync();
        if (HubConnection is not null)
        {
            await HubConnection.DisposeAsync();
            HubConnection = null;
        }
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        if (HubConnection is not null)
        {
            await HubConnection.DisposeAsync();
            HubConnection = null;
        }
    }
}
