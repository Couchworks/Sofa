namespace Sofa.Connections.GitHub;

public sealed record HookDelivery(
    long Id,
    Guid Guid,
    DateTimeOffset DeliveredAt,
    bool Redelivery,
    int StatusCode,
    string Event,
    string? Action);
