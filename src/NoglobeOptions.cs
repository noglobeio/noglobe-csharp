namespace Noglobe;

/// <summary>
/// The address and the access key of a server, for <see cref="NoglobeClient"/> and <see cref="NoglobeAdmin"/>.
/// They read it once, when they are made.
/// </summary>
public sealed class NoglobeOptions
{
    /// <summary>
    /// The address of the server, for example <c>https://files.example.com</c>: the S3 address for
    /// <see cref="NoglobeClient"/>, the console address for <see cref="NoglobeAdmin"/>. On a single server both are the same.
    /// </summary>
    public required string Endpoint { get; set; }

    /// <summary>The id of the access key.</summary>
    public required string AccessKey { get; set; }

    /// <summary>The secret of the access key. Keep it on the server.</summary>
    public required string SecretKey { get; set; }

    /// <summary>The region of the server.</summary>
    public string Region { get; set; } = "us-east-1";

    /// <summary>The address in links, if people reach the server under another one than this application.</summary>
    public string? PublicEndpoint { get; set; }

    /// <summary>The clock. The tests set it.</summary>
    internal TimeProvider Time { get; set; } = TimeProvider.System;

    /// <summary>How long a connection may be silent. The tests make it short.</summary>
    internal TimeSpan IdleLimit { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>The address and the region, without the keys.</summary>
    public override string ToString() => $"NoglobeOptions {{ Endpoint = {Endpoint}, Region = {Region} }}";
}
