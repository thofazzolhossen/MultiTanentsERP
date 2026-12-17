namespace MultiTERP.Web.Models;

/// <summary>Rendering flags for the shared Messenger inbox partial.</summary>
public sealed class FacebookMessengerAppModel
{
    public bool IsWidget { get; init; }
    public bool ShowConnections { get; init; }
    public bool CanCreate { get; init; }
    public bool CanUpdate { get; init; }
    public bool CanDelete { get; init; }
}
