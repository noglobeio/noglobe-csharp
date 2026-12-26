namespace Noglobe;

/// <summary>How to store an object.</summary>
public sealed record UploadOptions
{
    /// <summary>The type of the content, for example <c>image/png</c>. If it is not given, it comes from the ending of the key.</summary>
    public string? ContentType { get; init; }

    /// <summary>Notes about the object: names of letters, digits and <c>-</c>, and values of plain ASCII text.</summary>
    public IReadOnlyDictionary<string, string>? Metadata { get; init; }

    /// <summary>The server deletes the object after this time: 60 seconds to 3650 days.</summary>
    public TimeSpan? ExpiresIn { get; init; }

    /// <summary>Whether to replace an object that is there. If not, the error has the code <c>PreconditionFailed</c>.</summary>
    public bool Overwrite { get; init; } = true;

    /// <summary>The number of bytes. Only a stream that cannot seek needs it.</summary>
    public long? Size { get; init; }
}

/// <summary>A stored object.</summary>
/// <param name="ETag">The fingerprint of the content, in quotes</param>
/// <param name="VersionId">The version, if the bucket keeps versions</param>
/// <param name="ExpiresAt">When the server deletes the object, if it does</param>
public sealed record UploadResult(string ETag, string? VersionId, DateTimeOffset? ExpiresAt);

/// <summary>What the server knows about an object.</summary>
/// <param name="Size">The number of bytes</param>
/// <param name="ContentType">The type of the content</param>
/// <param name="ETag">The fingerprint of the content, in quotes</param>
/// <param name="LastModified">When it was stored</param>
/// <param name="VersionId">The version, if the bucket keeps versions</param>
/// <param name="ExpiresAt">When the server deletes the object, if it does</param>
/// <param name="Metadata">The notes that were stored with it. Their names are in lower case and are found in any case</param>
public sealed record ObjectInfo(
    long Size,
    string ContentType,
    string ETag,
    DateTimeOffset LastModified,
    string? VersionId,
    DateTimeOffset? ExpiresAt,
    IReadOnlyDictionary<string, string> Metadata);

/// <summary>An object in a list.</summary>
/// <param name="Key">Its name in the bucket</param>
/// <param name="Size">The number of bytes</param>
/// <param name="ETag">The fingerprint of the content, in quotes</param>
/// <param name="LastModified">When it was stored</param>
public sealed record ListedObject(string Key, long Size, string ETag, DateTimeOffset LastModified);
