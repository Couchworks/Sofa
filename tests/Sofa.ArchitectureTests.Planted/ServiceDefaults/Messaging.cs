namespace Sofa.ServiceDefaults;

public static class Messaging
{
    public static void PublishEvent<TEvent>(this MessagingOptions options, string exchange) =>
        options.Events.Add((typeof(TEvent), exchange));
}
