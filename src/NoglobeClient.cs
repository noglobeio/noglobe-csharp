using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Noglobe;

/// <summary>
/// Files and links, for applications. There is nothing to open or close: each request is signed with the access key.
/// One object is enough for an application and can be used by many threads at the same time.
/// </summary>
/// <remarks>
/// If the server refuses a request, the methods throw a <see cref="NoglobeException"/>; without a connection an
/// <see cref="HttpRequestException"/> or a <see cref="TimeoutException"/>. Broken connections and overloaded servers are
/// tried again, up to three times, if that does no harm.
/// </remarks>
public sealed class NoglobeClient
{
    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["pdf"] = "application/pdf",
        ["txt"] = "text/plain; charset=utf-8",
        ["csv"] = "text/csv; charset=utf-8",
        ["html"] = "text/html; charset=utf-8",
        ["json"] = "application/json",
        ["xml"] = "application/xml",
        ["zip"] = "application/zip",
        ["png"] = "image/png",
        ["jpg"] = "image/jpeg",
        ["jpeg"] = "image/jpeg",
        ["gif"] = "image/gif",
        ["webp"] = "image/webp",
        ["svg"] = "image/svg+xml",
        ["mp4"] = "video/mp4",
        ["mp3"] = "audio/mpeg",
        ["docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ["xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
    };

    private readonly Connection connection;
    private readonly Address publicAddress;

    /// <summary>Checks the options. It does not connect yet.</summary>
    /// <param name="options">The address and the access key</param>
    /// <param name="httpClient">
    /// An HttpClient of your own, for example from IHttpClientFactory. Its handler must not follow redirects, and its
    /// <see cref="HttpClient.Timeout"/> limits whole uploads: set it to <see cref="Timeout.InfiniteTimeSpan"/>.
    /// </param>
    /// <exception cref="ArgumentException">An address is wrong or a key is missing</exception>
    public NoglobeClient(NoglobeOptions options, HttpClient? httpClient = null)
    {
        connection = new Connection(options, httpClient);
        publicAddress = options.PublicEndpoint is null ? connection.Address : Address.Parse(options.PublicEndpoint, nameof(options.PublicEndpoint));
    }

    /// <summary>Stores bytes.</summary>
    /// <param name="bucket">The bucket</param>
    /// <param name="key">The name of the object</param>
    /// <param name="data">The content</param>
    /// <param name="options">The type, notes, when it ends, whether to overwrite</param>
    /// <param name="cancel">Ends the request</param>
    public Task<UploadResult> UploadAsync(string bucket, string key, byte[] data, UploadOptions? options = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        return UploadAsync(bucket, key, new MemoryStream(data, writable: false), options, cancel);
    }

    /// <summary>Stores text as UTF-8.</summary>
    /// <param name="bucket">The bucket</param>
    /// <param name="key">The name of the object</param>
    /// <param name="data">The content</param>
    /// <param name="options">The type, notes, when it ends, whether to overwrite</param>
    /// <param name="cancel">Ends the request</param>
    public Task<UploadResult> UploadAsync(string bucket, string key, string data, UploadOptions? options = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        return UploadAsync(bucket, key, Encoding.UTF8.GetBytes(data), options, cancel);
    }

    /// <summary>
    /// Stores a stream from its position to its end, and leaves it open. A stream that cannot seek needs
    /// <see cref="UploadOptions.Size"/> and is not sent again after a failure.
    /// </summary>
    /// <param name="bucket">The bucket</param>
    /// <param name="key">The name of the object</param>
    /// <param name="data">The content</param>
    /// <param name="options">The type, notes, when it ends, whether to overwrite</param>
    /// <param name="cancel">Ends the request</param>
    public async Task<UploadResult> UploadAsync(string bucket, string key, Stream data, UploadOptions? options = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        options ??= new UploadOptions();
        var path = ObjectPath(bucket, key);
        var headers = UploadHeaders(key, options);
        var body = new Body(data, options.Size);
        using var response = await connection.SendAsync(HttpMethod.Put, path, headers: headers, body: body, repeat: options.Overwrite, cancel: cancel).ConfigureAwait(false);
        return new UploadResult(response.Header("etag") ?? "", response.Header("x-amz-version-id"), ExpiresAt(response));
    }

    /// <summary>Stores a file.</summary>
    /// <param name="bucket">The bucket</param>
    /// <param name="key">The name of the object</param>
    /// <param name="path">The file</param>
    /// <param name="options">The type, notes, when it ends, whether to overwrite</param>
    /// <param name="cancel">Ends the request</param>
    public async Task<UploadResult> UploadFileAsync(string bucket, string key, string path, UploadOptions? options = null, CancellationToken cancel = default)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return await UploadAsync(bucket, key, file, options, cancel).ConfigureAwait(false);
    }

    /// <summary>The content of an object, as it arrives. Dispose the stream after reading it.</summary>
    /// <param name="bucket">The bucket</param>
    /// <param name="key">The name of the object</param>
    /// <param name="cancel">Ends the request, not the reading of the stream</param>
    public async Task<Stream> DownloadAsync(string bucket, string key, CancellationToken cancel = default)
    {
        var response = await connection.SendAsync(HttpMethod.Get, ObjectPath(bucket, key), cancel: cancel).ConfigureAwait(false);
        return await connection.OpenAsync(response, cancel).ConfigureAwait(false);
    }

    /// <summary>Stores an object in a file. The file appears, or is replaced, only when the download is complete.</summary>
    /// <param name="bucket">The bucket</param>
    /// <param name="key">The name of the object</param>
    /// <param name="path">The file</param>
    /// <param name="cancel">Ends the download</param>
    public async Task DownloadFileAsync(string bucket, string key, string path, CancellationToken cancel = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        using var content = await DownloadAsync(bucket, key, cancel).ConfigureAwait(false);
        var part = $"{path}.{Guid.NewGuid():N}.part";
        try
        {
            using (var file = new FileStream(part, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.Asynchronous))
            {
                // Fails if the connection ends before all has arrived.
                await content.CopyToAsync(file, cancel).ConfigureAwait(false);
                file.Flush(flushToDisk: true);
            }
            File.Move(part, path, overwrite: true);
        }
        catch
        {
            File.Delete(part);
            throw;
        }
    }

    /// <summary>The size, type, times and notes of an object, without its content.</summary>
    /// <param name="bucket">The bucket</param>
    /// <param name="key">The name of the object</param>
    /// <param name="cancel">Ends the request</param>
    public async Task<ObjectInfo> GetInfoAsync(string bucket, string key, CancellationToken cancel = default)
    {
        const string Prefix = "x-amz-meta-";
        using var response = await connection.SendAsync(HttpMethod.Head, ObjectPath(bucket, key), cancel: cancel).ConfigureAwait(false);
        var metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, values) in response.Headers.NonValidated)
        {
            if (name.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            {
                metadata[name[Prefix.Length..].ToLowerInvariant()] = values.ToString();
            }
        }
        return new ObjectInfo(
            response.Content.Headers.ContentLength ?? 0,
            response.Header("content-type") ?? "",
            response.Header("etag") ?? "",
            response.Content.Headers.LastModified ?? default,
            response.Header("x-amz-version-id"),
            ExpiresAt(response),
            metadata);
    }

    /// <summary>Whether there is an object. Every failure except "not found" is an exception, not <c>false</c>.</summary>
    /// <param name="bucket">The bucket</param>
    /// <param name="key">The name of the object</param>
    /// <param name="cancel">Ends the request</param>
    public async Task<bool> ExistsAsync(string bucket, string key, CancellationToken cancel = default)
    {
        try
        {
            using var response = await connection.SendAsync(HttpMethod.Head, ObjectPath(bucket, key), cancel: cancel).ConfigureAwait(false);
            return true;
        }
        catch (NoglobeException e) when (e.Status == 404)
        {
            return false;
        }
    }

    /// <summary>Deletes an object. This also succeeds if there is none.</summary>
    /// <param name="bucket">The bucket</param>
    /// <param name="key">The name of the object</param>
    /// <param name="cancel">Ends the request</param>
    public async Task DeleteAsync(string bucket, string key, CancellationToken cancel = default)
    {
        using var response = await connection.SendAsync(HttpMethod.Delete, ObjectPath(bucket, key), cancel: cancel).ConfigureAwait(false);
    }

    /// <summary>Every object whose key begins with a prefix. It asks the server for the next page when it is needed.</summary>
    /// <param name="bucket">The bucket</param>
    /// <param name="prefix">The beginning of the keys, for example <c>2026/</c>; empty for all</param>
    /// <param name="cancel">Ends the list</param>
    public IAsyncEnumerable<ListedObject> ListAsync(string bucket, string prefix = "", CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(prefix);
        return ListPagesAsync(BucketPath(bucket), prefix, cancel);
    }

    /// <summary>
    /// A link to an object that anybody who has it can open until it ends. It is computed without asking the server.
    /// Use the text as it is.
    /// </summary>
    /// <param name="bucket">The bucket</param>
    /// <param name="key">The name of the object</param>
    /// <param name="expiresIn">How long it works: 1 second to 366 days</param>
    /// <param name="downloadAs">The browser saves the file under this name instead of showing it</param>
    public string CreateLink(string bucket, string key, TimeSpan expiresIn, string? downloadAs = null)
    {
        var seconds = Seconds(expiresIn, TimeSpan.FromSeconds(1), TimeSpan.FromDays(366), nameof(expiresIn));
        return connection.Link(publicAddress, HttpMethod.Get, ObjectPath(bucket, key), seconds, ("response-content-disposition", Disposition(downloadAs)));
    }

    /// <summary>A link to store an object with a <c>PUT</c> request until it ends. It is computed without asking the server.</summary>
    /// <param name="bucket">The bucket</param>
    /// <param name="key">The name of the object</param>
    /// <param name="expiresIn">How long it works: 1 second to 7 days</param>
    public string CreateUploadLink(string bucket, string key, TimeSpan expiresIn)
    {
        var seconds = Seconds(expiresIn, TimeSpan.FromSeconds(1), TimeSpan.FromDays(7), nameof(expiresIn));
        return connection.Link(publicAddress, HttpMethod.Put, ObjectPath(bucket, key), seconds);
    }

    /// <summary>
    /// A signed HTML form for a browser to POST a file straight to a bucket, without the access key
    /// reaching the browser. Unlike <see cref="CreateUploadLink"/> it carries a POST policy that
    /// limits the key prefix, the size and the content type. It is computed without asking the server.
    /// </summary>
    /// <param name="bucket">The bucket</param>
    /// <param name="options">The key prefix, size limit, lifetime and content type; all optional</param>
    public UploadForm CreateUploadForm(string bucket, UploadFormOptions? options = null)
    {
        options ??= new UploadFormOptions();
        var path = BucketPath(bucket);
        var seconds = Seconds(options.ExpiresIn ?? TimeSpan.FromHours(1), TimeSpan.FromSeconds(1), TimeSpan.FromDays(7), nameof(options.ExpiresIn));
        var fields = connection.UploadPolicy(bucket, options.KeyPrefix, options.MaxBytes, seconds, options.ContentType);
        return new UploadForm($"{publicAddress.Origin}{path}", fields);
    }

    /// <summary>The address and the region, without the keys.</summary>
    public override string ToString() => $"NoglobeClient {connection}";

    private static string BucketPath(string bucket)
    {
        ArgumentNullException.ThrowIfNull(bucket);
        if (!Regex.IsMatch(bucket, @"\A[a-z0-9][a-z0-9.-]+\z"))
        {
            throw new ArgumentException("this is not the name of a bucket", nameof(bucket));
        }
        return $"/{bucket}";
    }

    private static string ObjectPath(string bucket, string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        var parts = key.Split('/');
        if (parts.Any(p => p is "." or ".."))
        {
            throw new ArgumentException("a key cannot have \".\" or \"..\" between slashes", nameof(key));
        }
        return $"{BucketPath(bucket)}/{string.Join('/', parts.Select(Connection.Encode))}";
    }

    private static Dictionary<string, string> UploadHeaders(string key, UploadOptions options)
    {
        var headers = new Dictionary<string, string> { ["content-type"] = options.ContentType ?? ContentTypeOf(key) };
        if (options.ContentType is not null && (options.ContentType.Length == 0 || !IsPlainText(options.ContentType)))
        {
            throw new ArgumentException("the content type is not plain ASCII text", nameof(options));
        }
        foreach (var (name, value) in options.Metadata ?? new Dictionary<string, string>())
        {
            if (!Regex.IsMatch(name, @"\A[A-Za-z0-9-]+\z"))
            {
                throw new ArgumentException($"metadata: \"{name}\" is not a name of letters, digits and -", nameof(options));
            }
            if (value is null || !IsPlainText(value))
            {
                throw new ArgumentException($"metadata: the value of \"{name}\" is not plain ASCII text", nameof(options));
            }
            headers[$"x-amz-meta-{name.ToLowerInvariant()}"] = value;
        }
        if (options.ExpiresIn is { } expiresIn)
        {
            var seconds = Seconds(expiresIn, TimeSpan.FromSeconds(60), TimeSpan.FromDays(3650), nameof(options.ExpiresIn));
            headers["x-noglobe-expires-in"] = seconds.ToString(CultureInfo.InvariantCulture);
        }
        if (!options.Overwrite)
        {
            headers["if-none-match"] = "*";
        }
        return headers;
    }

    private static string ContentTypeOf(string key)
    {
        var dot = key.LastIndexOf('.');
        return dot >= 0 && ContentTypes.TryGetValue(key[(dot + 1)..], out var type) ? type : "application/octet-stream";
    }

    /// <summary>Visible ASCII, with spaces only inside; or nothing.</summary>
    private static bool IsPlainText(string value) => Regex.IsMatch(value, @"\A([!-~]([ -~]*[!-~])?)?\z");

    /// <summary>Whole seconds; a fraction is dropped.</summary>
    private static long Seconds(TimeSpan value, TimeSpan least, TimeSpan most, string name)
    {
        if (value < least || value > most)
        {
            throw new ArgumentOutOfRangeException(name, value, $"it must be {least.TotalSeconds} seconds to {most.TotalDays} days");
        }
        return (long)value.TotalSeconds;
    }

    private static string? Disposition(string? fileName)
    {
        if (fileName is null)
        {
            return null;
        }
        var ascii = string.Concat(fileName.EnumerateRunes().Select(r =>
            r.IsAscii && (Rune.IsLetterOrDigit(r) || r.Value is ' ' or '.' or '_' or '-') ? r.ToString() : "_"));
        return $"attachment; filename=\"{ascii}\"; filename*=UTF-8''{Connection.Encode(fileName)}";
    }

    private static DateTimeOffset? ExpiresAt(HttpResponseMessage response) =>
        long.TryParse(response.Header("x-noglobe-expires-at"), NumberStyles.None, CultureInfo.InvariantCulture, out var unix) && unix > 0
            ? DateTimeOffset.FromUnixTimeSeconds(unix)
            : null;

    private async IAsyncEnumerable<ListedObject> ListPagesAsync(string path, string prefix, [EnumeratorCancellation] CancellationToken cancel)
    {
        string? next = null;
        do
        {
            var query = Connection.Query([
                ("encoding-type", "url"), ("list-type", 2), ("max-keys", 1000), ("prefix", prefix), ("continuation-token", next),
            ]);
            using var response = await connection.SendAsync(HttpMethod.Get, path, query, cancel: cancel).ConfigureAwait(false);
            var page = Xml.Parse(await connection.ReadAsync(response, cancel).ConfigureAwait(false));
            foreach (var entry in Xml.Children(page, "Contents"))
            {
                yield return new ListedObject(
                    Uri.UnescapeDataString(Xml.Text(entry, "Key")!.Replace('+', ' ')),
                    long.Parse(Xml.Text(entry, "Size")!, CultureInfo.InvariantCulture),
                    Xml.Text(entry, "ETag") ?? "",
                    DateTimeOffset.Parse(Xml.Text(entry, "LastModified")!, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal));
            }
            var more = Xml.Text(page, "IsTruncated") == "true";
            next = more ? Xml.Text(page, "NextContinuationToken") : null;
            if (more && string.IsNullOrEmpty(next))
                throw new HttpRequestException("the list is cut off: the server gave no token for the rest");
        }
        while (next is not null);
    }
}

/// <summary>Options for <see cref="NoglobeClient.CreateUploadForm"/>. Every property is optional.</summary>
public sealed record UploadFormOptions
{
    /// <summary>The allowed key prefix; the stored key is this followed by the uploaded file's name.</summary>
    public string KeyPrefix { get; init; } = "";

    /// <summary>The largest upload in bytes, if any.</summary>
    public long? MaxBytes { get; init; }

    /// <summary>How long the form is valid, 1 second to 7 days; one hour by default.</summary>
    public TimeSpan? ExpiresIn { get; init; }

    /// <summary>The required <c>Content-Type</c>, if any.</summary>
    public string? ContentType { get; init; }
}

/// <summary>A signed browser upload form; see <see cref="NoglobeClient.CreateUploadForm"/>.</summary>
/// <param name="Url">The form action, for a <c>&lt;form method=post enctype=multipart/form-data&gt;</c></param>
/// <param name="Fields">The hidden inputs; render <c>&lt;input type=file name=file&gt;</c> after them</param>
public sealed record UploadForm(string Url, IReadOnlyDictionary<string, string> Fields);
