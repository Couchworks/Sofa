namespace Sofa.AppGateway.Records;

public sealed record AttachmentFile(Stream Content, string ContentType, string? DownloadName, HttpResponseMessage Response);
