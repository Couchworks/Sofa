namespace Wolverine;

public interface IMessageBus
{
    ValueTask PublishAsync<TMessage>(TMessage message);

    ValueTask SendAsync<TMessage>(TMessage message);

    Task InvokeAsync(object message);

    Task<TAnswer> InvokeAsync<TAnswer>(object message);
}
