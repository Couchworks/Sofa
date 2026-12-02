namespace Sofa.Connections.Data;

public sealed class ReceivedDelivery
{
    public required Guid DeliveryId { get; init; }

    public required DateTimeOffset ReceivedAt { get; init; }
}
