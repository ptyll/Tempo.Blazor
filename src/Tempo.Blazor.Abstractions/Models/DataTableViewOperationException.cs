namespace Tempo.Blazor.Models;

/// <summary>
/// Thrown by an <c>IDataTableViewProvider</c> when a Delete, Save, or Set-default
/// operation fails with a message that may be shown to the user.
/// TmViewManager surfaces <see cref="UserMessage"/> verbatim; a blank
/// <see cref="UserMessage"/> and any other exception type keep the localized
/// generic error.
/// </summary>
public sealed class DataTableViewOperationException : Exception
{
    /// <summary>Text shown in the view-manager panel. Not localized by Tempo.</summary>
    public string UserMessage { get; }

    /// <summary>Creates the exception with the message the panel will show.</summary>
    public DataTableViewOperationException(string userMessage)
        : base(userMessage) => UserMessage = userMessage;
}
