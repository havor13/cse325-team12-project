using ReminderApp.Services;
using Xunit;

namespace ReminderApp.Tests;

public class ToastServiceTests
{
    [Fact]
    public void Show_AddsToast_AndRaisesOnChange()
    {
        var toasts = new ToastService();
        var raised = 0;
        toasts.OnChange += () => raised++;

        toasts.Success("Saved");

        var item = Assert.Single(toasts.Items);
        Assert.Equal("Saved", item.Text);
        Assert.Equal(ToastLevel.Success, item.Level);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void Dismiss_RemovesOnlyThatToast()
    {
        var toasts = new ToastService();
        toasts.Info("one");
        toasts.Error("two");

        toasts.Dismiss(toasts.Items[0].Id);

        var remaining = Assert.Single(toasts.Items);
        Assert.Equal("two", remaining.Text);
    }
}
