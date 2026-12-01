namespace Wolverine;

public interface IMessageBus
{
    ValueTask PublishAsync<TMessage>(TMessage message);

    ValueTask SendAsync<TMessage>(TMessage message);
}
