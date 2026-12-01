namespace Sofa.ServiceDefaults;

public sealed class MessagingOptions
{
    public List<(Type Event, string Exchange)> Events { get; } = [];
}
