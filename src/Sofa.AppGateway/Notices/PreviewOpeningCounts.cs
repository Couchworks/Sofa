using Sofa.Contracts.Notices;
using Wolverine;

namespace Sofa.AppGateway.Notices;

public sealed class PreviewOpeningCounts(IMessageBus bus)
{
    public ValueTask CountAsync(CountPreviewOpened opened) => bus.SendAsync(opened);
}
