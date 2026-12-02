namespace Sofa.Execution.Runs;

public abstract record CopiedOut
{
    public sealed record Copied(AttachmentCopied Attachment) : CopiedOut;

    public sealed record Refused(string Why) : CopiedOut;
}
