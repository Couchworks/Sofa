using Sofa.Contracts;
using Sofa.Contracts.Code;
using Sofa.ServiceDefaults;

namespace Sofa.Code.Messaging;

public static class CodeMessaging
{
    public const string Queue = SofaServices.Code;

    public static IReadOnlyList<string> SubscribedTo { get; } = [SofaEvents.ProjectNamed];

    public static void Configure(MessagingOptions options) =>
        options.PublishEvent<BranchPushed>("branch-pushed");
}
