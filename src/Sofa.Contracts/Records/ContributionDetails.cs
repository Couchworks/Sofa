using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Records;

public sealed record ContributionDetails(
    Guid RunId,
    Guid WorkItemId,
    PhaseName Phase,
    Guid AgentId,
    string Outcome,
    string Markdown,
    IReadOnlyList<AttachmentDetails> Attachments,
    DateTimeOffset MadeAt);
