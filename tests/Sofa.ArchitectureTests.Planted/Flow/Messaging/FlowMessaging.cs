using Sofa.Contracts;
using Sofa.Contracts.Flow;
using Sofa.ServiceDefaults;

namespace Sofa.Flow.Messaging;

public static class FlowMessaging
{
    public const string Queue = SofaServices.Flow;

    public static void Configure(MessagingOptions options) =>
        options.PublishEvent<ProjectNamed>(SofaEvents.ProjectNamed);
}
