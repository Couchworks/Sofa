using Sofa.Flow.Data;
using Wolverine;

namespace Sofa.Flow.Labels;

public static class LabelImportHandler
{
    public static Task Handle(ImportLabel import, FlowDb db, IMessageBus bus, CancellationToken cancellation) =>
        LabelEndpoints.Add(import.Name, db, bus, cancellation);
}
