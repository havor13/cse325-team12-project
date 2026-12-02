namespace ReminderApp.Services;

public enum ToastLevel { Success, Info, Warning, Error }

public record ToastMessage(Guid Id, string Text, ToastLevel Level);

/// <summary>Small in-app notification queue. Scoped per user circuit; <c>ToastHost</c> renders it.</summary>
public class ToastService
{
    private readonly List<ToastMessage> items = new();
    private readonly object gate = new();

    /// <summary>Raised when toasts are added or removed. May fire on a background thread.</summary>
    public event Action? OnChange;

    public IReadOnlyList<ToastMessage> Items
    {
        get { lock (gate) { return items.ToList(); } }
    }

    public void Success(string text) => Show(text, ToastLevel.Success);
    public void Info(string text) => Show(text, ToastLevel.Info);
    public void Warning(string text) => Show(text, ToastLevel.Warning, 8);
    public void Error(string text) => Show(text, ToastLevel.Error, 8);

    public void Show(string text, ToastLevel level, int seconds = 5)
    {
        var toast = new ToastMessage(Guid.NewGuid(), text, level);
        lock (gate) { items.Add(toast); }
        OnChange?.Invoke();
        _ = DismissLaterAsync(toast.Id, seconds);
    }

    public void Dismiss(Guid id)
    {
        bool removed;
        lock (gate) { removed = items.RemoveAll(t => t.Id == id) > 0; }
        if (removed) OnChange?.Invoke();
    }

    private async Task DismissLaterAsync(Guid id, int seconds)
    {
        await Task.Delay(TimeSpan.FromSeconds(seconds));
        Dismiss(id);
    }
}
