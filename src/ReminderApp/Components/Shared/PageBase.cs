using Microsoft.AspNetCore.Components;
using ReminderApp.Services;

namespace ReminderApp.Components.Shared;

/// <summary>
/// Base class for pages. <see cref="RunAsync"/> wraps an action with error handling and user feedback:
/// validation problems show a warning toast, unexpected errors are logged and show a friendly error toast.
/// </summary>
public abstract class PageBase : ComponentBase
{
    [Inject] protected ToastService Toasts { get; set; } = default!;
    [Inject] protected ILogger<PageBase> Logger { get; set; } = default!;

    /// <returns>true if the action finished without an error.</returns>
    protected async Task<bool> RunAsync(Func<Task> action, string? successMessage = null)
    {
        try
        {
            await action();
            if (successMessage is not null) Toasts.Success(successMessage);
            return true;
        }
        catch (TaskValidationException ex)
        {
            Toasts.Warning(ex.Message);
            return false;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Unhandled error in {Page}", GetType().Name);
            Toasts.Error("Something went wrong. Please try again.");
            return false;
        }
    }
}
