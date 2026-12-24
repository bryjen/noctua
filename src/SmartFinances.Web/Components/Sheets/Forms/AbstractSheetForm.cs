using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.Dialog;
using ShadcnBlazor.Components.Drawer;

namespace SmartFinances.Web.Components.Sheets.Forms;

///
public abstract class AbstractSheetForm<T> : ComponentBase where T : class, new()
{
    protected DrawerRoot Drawer { get; set; } = null!;
    protected T Model = new();

    private TaskCompletionSource<T?> _tcs = new();

    /// Opens the form drawer. Modification is "side-effectful", if the form is submitted, the changes get made "in-object",
    /// whilst no changes get propagated if the form is dismissed.
    /// Returns true if modifications were made, allowing a signal to save the modified object.
    public async Task<bool> ShowEditorAsync(T og)
    {
        // don't forget to clear the state.
        // this can be done before the dialog is shown (here), or directly after it's closed
        Model = Clone(og);
        _tcs = new TaskCompletionSource<T?>();

        await Drawer.OpenAsync();

        var result = await _tcs.Task;

        if (result is null)
            return false;

        Map(ref og, result);
        return true;
    }

    protected async Task Cancel()
    {
        await Drawer.CloseAsync();
        _tcs.TrySetResult(null);
    }

    protected async Task Submit()
    {
        await Drawer.CloseAsync();
        _tcs.TrySetResult(Model);
    }

    protected Task OnAutoClose()
    {
        _tcs.TrySetResult(null);
        return Task.CompletedTask;
    }

    /// Clones the model, so that changes to the form doesn't bind to the actual object we're working with
    protected abstract T Clone(T ogModel);

    /// Propagates the changes into the original object passed into the dialog
    /// allows tracking, such as in EFCore, to remain unchagned
    protected abstract void Map(ref T og, T clone);
}