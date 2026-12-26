namespace Noglobe;

/// <summary>The server refused a request.</summary>
/// <param name="status">The HTTP status</param>
/// <param name="code">What went wrong, in one word</param>
/// <param name="message">What went wrong, for people</param>
/// <param name="requestId">The number of the request</param>
public sealed class NoglobeException(int status, string code, string message, string requestId = "") : Exception(message)
{
    /// <summary>The HTTP status, for example 404.</summary>
    public int Status { get; } = status;

    /// <summary>What went wrong. It is stable, for example <c>NoSuchKey</c> or <c>AccessDenied</c>.</summary>
    public string Code { get; } = code;

    /// <summary>Finds the request in the log of the server. Empty if the answer had none.</summary>
    public string RequestId { get; } = requestId;

    /// <summary>The usual text of an exception, with the status, the code and the request.</summary>
    public override string ToString() => $"{base.ToString()}{Environment.NewLine}Status: {Status}, Code: {Code}, RequestId: {RequestId}";
}
