using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ShadcnBlazor.Components.Sonner.Services;

namespace SmartFinances.Web.Components.ErrorHandling;

// weirdo workaround
// .razor so we can define a renderfragment in html syntax
// so we put it outside, then call the redner method of the SonnerError class here

public partial class SonnerError : ComponentBase;

// why not a static class for extension methods?
// decided a 'context' aware sonner service would be particularly useful, showing errors based on env + user in prod

public class NoctuaSonnerService(IJSRuntime jsRuntime, SonnerComponentRegistry componentRegistry, IWebHostEnvironment environment)
    : SonnerService(jsRuntime, componentRegistry)
{
    public async Task ShowException(
        Exception exception,
        SonnerOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        options ??= new SonnerOptions();
        options = options with { CloseButton = true, Duration = 20_000 };
        await ShowCustomAsync(SonnerError.Render(exception, environment), options, cancellationToken);
    }

    public async Task InHousePromiseAsync<T>(Task<T> promise, string loadingMsg, string successMsg, SonnerOptions? options = null, CancellationToken cancellationToken = default)
    {
        string? promiseId = null;

        try
        {
            promiseId = await JsRuntime.InvokeAsync<string>("window.Sonner.createPromiseToast", cancellationToken, loadingMsg, successMsg, string.Empty);
            await promise;

            try
            {
                await JsRuntime.InvokeAsync<object>("window.Sonner.resolvePromiseToast", cancellationToken, promiseId, "Success");
            }
            catch (JSDisconnectedException) { }
            catch (OperationCanceledException) { }
        }
        catch (JSDisconnectedException) { }
        catch (OperationCanceledException)
        {
            if (promiseId != null)
            {
                try
                {
                    await JsRuntime.InvokeAsync<object>("window.Sonner.rejectPromiseToast", cancellationToken, promiseId, "Operation was cancelled");
                }
                catch (JSDisconnectedException) { }
                catch (OperationCanceledException) { }
            }
        }
        catch (Exception ex)
        {
            if (promiseId != null)
            {
                try
                {
                    await JsRuntime.InvokeAsync<object>("window.Sonner.rejectPromiseToast", cancellationToken, promiseId, ex.Message);
                }
                catch (JSDisconnectedException) { }
                catch (OperationCanceledException) { }
            }

            await ShowException(ex, options, cancellationToken);
        }
    }

    public async Task InHousePromiseAsync(Task promise, string loadingMsg, string successMsg, SonnerOptions? options = null, CancellationToken cancellationToken = default)
    {
        var wrappedTask = ToGenericTask(Task.Run(async () => await promise, cancellationToken), value: 0);
        await InHousePromiseAsync(wrappedTask, loadingMsg, successMsg, options, cancellationToken);
    }

    private Task<T> ToGenericTask<T>(Task task, T value = default!)
    {
        // If it's already done, don't even schedule a continuation
        if (task.IsCompleted)
        {
            if (task.IsFaulted) return Task.FromException<T>(task.Exception!.InnerException!);
            if (task.IsCanceled) return Task.FromCanceled<T>(new CancellationToken(true));
            return Task.FromResult(value);
        }

        return task.ContinueWith(t =>
        {
            // Ensure exceptions are propagated correctly
            t.GetAwaiter().GetResult();
            return value;
        }, TaskContinuationOptions.ExecuteSynchronously);
    }
}