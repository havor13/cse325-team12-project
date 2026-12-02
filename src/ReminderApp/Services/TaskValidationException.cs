namespace ReminderApp.Services;

/// <summary>Thrown when user input breaks a rule (bad title, due date, no steps). The message is safe to show to the user.</summary>
public class TaskValidationException(string message) : Exception(message);
