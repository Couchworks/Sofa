namespace Sofa.Notices.Inbox;

public sealed class HeardWait
{
    public required Guid WaitId { get; init; }

    public required Guid WorkspaceId { get; init; }

    public DateTimeOffset? SettledAt { get; set; }
}
