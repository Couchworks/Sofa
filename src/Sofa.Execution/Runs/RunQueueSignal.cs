using System.Threading.Channels;

namespace Sofa.Execution.Runs;

public sealed class RunQueueSignal
{
    private readonly Channel<bool> _woken =
        Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    public void Wake() => _woken.Writer.TryWrite(true);

    public async Task WaitAsync(TimeSpan atMost, CancellationToken cancellation)
    {
        await Task.WhenAny(_woken.Reader.WaitToReadAsync(cancellation).AsTask(), Task.Delay(atMost, cancellation));
        _woken.Reader.TryRead(out _);
    }
}
