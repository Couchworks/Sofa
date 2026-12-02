using Sofa.Contracts.Records;

namespace Sofa.Records.Contributions;

public sealed class StoredAttachment
{
    public required Guid Id { get; init; }

    public required Guid RunId { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required int Position { get; init; }

    public required string Name { get; init; }

    public required string ContentType { get; init; }

    public required long Size { get; init; }

    public required string FileKey { get; init; }

    public AttachmentDetails Details => new(Id, Name, ContentType, Size);
}
