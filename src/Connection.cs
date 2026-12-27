using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace Noglobe;

/// <summary>Signs and sends: what both classes have in common. How it behaves is written in clients/DESIGN.md.</summary>
internal sealed class Connection
{
    private const string EmptyDigest = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
    private const string NoDigest = "UNSIGNED-PAYLOAD";
    private const int Attempts = 3;

    private static readonly UTF8Encoding StrictUtf8 = new(false, throwOnInvalidBytes: true);

    // One for all: it keeps connections open for the next request and closes them by itself.
    private static readonly HttpClient DefaultHttp = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        ConnectTimeout = TimeSpan.FromSeconds(10),
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
    })
    {
        Timeout = Timeout.InfiniteTimeSpan,
    };

    private readonly HttpClient http;
    private readonly string accessKey;
    private readonly byte[] secret;
    private static readonly JsonSerializerOptions RelaxedJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private readonly string region;
    private readonly TimeProvider time;
    private readonly TimeSpan idleLimit;

    public Connection(NoglobeOptions options, HttpClient? httpClient)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.AccessKey, nameof(options.AccessKey));
        ArgumentException.ThrowIfNullOrWhiteSpace(options.SecretKey, nameof(options.SecretKey));
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Region, nameof(options.Region));
        Address = Address.Parse(options.Endpoint, nameof(options.Endpoint));
        http = httpClient ?? DefaultHttp;
        accessKey = options.AccessKey;
        secret = Encoding.UTF8.GetBytes("AWS4" + options.SecretKey);
        region = options.Region;
        time = options.Time;
        idleLimit = options.IdleLimit;
    }

    public Address Address { get; }

    public override string ToString() => $"{{ Endpoint = {Address.Origin}, Region = {region} }}";

    /// <summary>Percent-encodes everything but letters, digits and <c>-._~</c>.</summary>
    public static string Encode(string text)
    {
        // Half of a surrogate pair is an error here; EscapeDataString would replace it.
        _ = StrictUtf8.GetByteCount(text);
        return Uri.EscapeDataString(text);
    }

    /// <summary>The query as it is signed and sent. What is null is left out.</summary>
    public static string Query(IEnumerable<(string Name, object? Value)> fields) =>
        string.Join('&', fields
            .Where(f => f.Value is not null)
            .Select(f => (Name: Encode(f.Name), Value: Encode(QueryValue(f.Value!))))
            .OrderBy(f => f.Name, StringComparer.Ordinal)
            .Select(f => $"{f.Name}={f.Value}"));

    /// <summary>An address with the signature in it. This only computes.</summary>
    public string Link(Address address, HttpMethod method, string path, long seconds, params (string Name, object? Value)[] query)
    {
        var date = Now();
        var text = Query([
            .. query,
            ("X-Amz-Algorithm", "AWS4-HMAC-SHA256"),
            ("X-Amz-Credential", $"{accessKey}/{Scope(date)}"),
            ("X-Amz-Date", date),
            ("X-Amz-Expires", seconds),
            ("X-Amz-SignedHeaders", "host"),
        ]);
        var signature = Sign(date, $"{method}\n{path}\n{text}\nhost:{address.Host}\n\nhost\n{NoDigest}");
        return $"{address.Origin}{path}?{text}&X-Amz-Signature={signature}";
    }

    /// <summary>The signed fields of a browser POST upload form. This only computes.</summary>
    public Dictionary<string, string> UploadPolicy(string bucket, string keyPrefix, long? maxBytes, long seconds, string? contentType)
    {
        var at = time.GetUtcNow();
        var date = at.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        var expiration = at.AddSeconds(seconds).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        var conditions = new List<object>
        {
            new Dictionary<string, string> { ["bucket"] = bucket },
            new object[] { "starts-with", "$key", keyPrefix },
        };
        if (maxBytes is long max)
        {
            conditions.Add(new object[] { "content-length-range", 0, max });
        }
        if (contentType is not null)
        {
            conditions.Add(new Dictionary<string, string> { ["Content-Type"] = contentType });
        }
        var json = JsonSerializer.Serialize(
            new Dictionary<string, object> { ["expiration"] = expiration, ["conditions"] = conditions },
            RelaxedJson);
        var policy = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        var key = secret;
        foreach (var part in Scope(date).Split('/'))
        {
            key = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(part));
        }
        var signature = Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(policy))).ToLowerInvariant();
        var fields = new Dictionary<string, string>
        {
            ["key"] = keyPrefix + "${filename}",
            ["x-amz-algorithm"] = "AWS4-HMAC-SHA256",
            ["x-amz-credential"] = $"{accessKey}/{Scope(date)}",
            ["x-amz-date"] = date,
            ["policy"] = policy,
            ["x-amz-signature"] = signature,
        };
        if (contentType is not null)
        {
            fields["Content-Type"] = contentType;
        }
        return fields;
    }

    /// <summary>Sends a request, again if that does no harm and may help. The answer is a success; the caller disposes it.</summary>
    /// <param name="method">The HTTP method</param>
    /// <param name="path">Percent-encoded</param>
    /// <param name="query">From <see cref="Query"/></param>
    /// <param name="headers">Their names are in lower case</param>
    /// <param name="body">The content, if there is one</param>
    /// <param name="repeat">Whether the request may arrive twice</param>
    /// <param name="cancel">Ends the request</param>
    public async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        string query = "",
        IReadOnlyDictionary<string, string>? headers = null,
        Body? body = null,
        bool repeat = true,
        CancellationToken cancel = default)
    {
        var target = query.Length == 0 ? path : $"{path}?{query}";
        // Uri must not change what was signed.
        var uri = new Uri(Address.Origin + target, new UriCreationOptions { DangerousDisablePathAndQueryCanonicalization = true });
        var digest = body is null ? EmptyDigest : body.CanRepeat ? await body.DigestAsync(cancel).ConfigureAwait(false) : NoDigest;
        var attempts = repeat && body is null or { CanRepeat: true } ? Attempts : 1;
        for (var attempt = 1; ; attempt++)
        {
            var last = attempt == attempts;
            try
            {
                var response = await SendOnceAsync(method, uri, SignHeaders(method, path, query, headers, digest), body, cancel).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    return response;
                }
                using (response)
                {
                    if (last || !IsTemporary(response.StatusCode))
                    {
                        throw await FailureAsync(response, cancel).ConfigureAwait(false);
                    }
                }
            }
            catch (Exception e) when (!last && e is HttpRequestException or TimeoutException)
            {
                // No connection, or it broke.
            }
            var wait = 200 * Math.Pow(3, attempt - 1) * (0.5 + Random.Shared.NextDouble());
            await Task.Delay(TimeSpan.FromMilliseconds(wait), cancel).ConfigureAwait(false);
        }
    }

    /// <summary>The content of an answer, as it arrives. Disposing the stream disposes the answer.</summary>
    public async Task<Stream> OpenAsync(HttpResponseMessage response, CancellationToken cancel)
    {
        try
        {
            return new AnswerStream(response, await response.Content.ReadAsStreamAsync(cancel).ConfigureAwait(false), idleLimit);
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    /// <summary>The whole content of a short answer.</summary>
    public async Task<byte[]> ReadAsync(HttpResponseMessage response, CancellationToken cancel)
    {
        using var stream = await OpenAsync(response, cancel).ConfigureAwait(false);
        using var content = new MemoryStream();
        await stream.CopyToAsync(content, cancel).ConfigureAwait(false);
        return content.ToArray();
    }

    private static string QueryValue(object value) => value switch
    {
        bool b => b ? "true" : "false",
        _ => Convert.ToString(value, CultureInfo.InvariantCulture)!,
    };

    private static bool IsTemporary(HttpStatusCode status) => (int)status is 500 or 502 or 503 or 504;

    private string Now() => time.GetUtcNow().ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    private string Scope(string date) => $"{date[..8]}/{region}/s3/aws4_request";

    private string Sign(string date, string canonicalRequest)
    {
        var scope = Scope(date);
        var key = secret;
        foreach (var part in scope.Split('/'))
        {
            key = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(part));
        }
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalRequest))).ToLowerInvariant();
        var text = $"AWS4-HMAC-SHA256\n{date}\n{scope}\n{digest}";
        return Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    /// <summary>The headers to send, with the signature.</summary>
    private Dictionary<string, string> SignHeaders(HttpMethod method, string path, string query, IReadOnlyDictionary<string, string>? headers, string digest)
    {
        var date = Now();
        var send = new Dictionary<string, string>(headers ?? new Dictionary<string, string>())
        {
            ["x-amz-content-sha256"] = digest,
            ["x-amz-date"] = date,
        };
        var signed = send
            .Where(h => h.Key == "content-type" || h.Key.StartsWith("x-amz-", StringComparison.Ordinal) || h.Key.StartsWith("x-noglobe-", StringComparison.Ordinal))
            .Append(new("host", Address.Host))
            .OrderBy(h => h.Key, StringComparer.Ordinal)
            .ToArray();
        // Several spaces count as one in the signature.
        var lines = string.Concat(signed.Select(h => $"{h.Key}:{string.Join(' ', h.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))}\n"));
        var names = string.Join(';', signed.Select(h => h.Key));
        var signature = Sign(date, $"{method}\n{path}\n{query}\n{lines}\n{names}\n{digest}");
        send["authorization"] = $"AWS4-HMAC-SHA256 Credential={accessKey}/{Scope(date)}, SignedHeaders={names}, Signature={signature}";
        return send;
    }

    private async Task<HttpResponseMessage> SendOnceAsync(HttpMethod method, Uri uri, Dictionary<string, string> headers, Body? body, CancellationToken cancel)
    {
        using var idle = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        idle.CancelAfter(idleLimit);
        using var content = body is null ? null : new BodyContent(body, idle, idleLimit);
        using var request = new HttpRequestMessage(method, uri) { Content = content };
        foreach (var (name, value) in headers)
        {
            // Without validation: HttpClient would write some values in another way than they were signed.
            var added = name == "content-type"
                ? content!.Headers.TryAddWithoutValidation(name, value)
                : request.Headers.TryAddWithoutValidation(name, value);
            if (!added)
            {
                throw new ArgumentException($"the header {name} cannot be sent");
            }
        }
        // Ask before a longer upload. A server that refuses it closes the connection, and its answer would be lost while sending.
        request.Headers.ExpectContinue = body?.Size > BodyContent.PieceSize;
        try
        {
            var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, idle.Token).ConfigureAwait(false);
            if (ReferenceEquals(request.RequestUri, uri))
            {
                return response;
            }
            response.Dispose();
            throw new InvalidOperationException("the HttpClient followed a redirect; set AllowAutoRedirect = false in its handler");
        }
        catch (OperationCanceledException e)
        {
            cancel.ThrowIfCancellationRequested();
            throw new TimeoutException($"no connection to {Address.Origin}, or it was silent for too long", e);
        }
        catch (Exception) when (content?.SourceFailure is not null)
        {
            // The stream of the caller failed, not the connection.
            content.SourceFailure.Throw();
            throw;
        }
    }

    /// <summary>The S3 API explains errors in XML, the management API in JSON, and an answer to HEAD not at all.</summary>
    private async Task<NoglobeException> FailureAsync(HttpResponseMessage response, CancellationToken cancel)
    {
        var status = (int)response.StatusCode;
        var code = status switch { 403 => "AccessDenied", 404 => "NotFound", 412 => "PreconditionFailed", _ => "Unknown" };
        var message = string.IsNullOrEmpty(response.ReasonPhrase) ? $"status {status}" : response.ReasonPhrase;
        var requestId = response.Header("x-amz-request-id") ?? "";
        try
        {
            var text = await ReadAsync(response, cancel).ConfigureAwait(false);
            if (text.AsSpan().TrimStart(" \r\n\t"u8) is [(byte)'{', ..])
            {
                using var answer = JsonDocument.Parse(text);
                code = Text(answer.RootElement, "error") ?? code;
                message = Text(answer.RootElement, "message") ?? message;
            }
            else if (text.Length > 0)
            {
                var answer = Xml.Parse(text);
                code = Xml.Text(answer, "Code") ?? code;
                message = Xml.Text(answer, "Message") ?? message;
            }
        }
        catch (Exception e) when (e is JsonException or XmlException or IOException or HttpRequestException or TimeoutException)
        {
            // Not an answer of noglobe, perhaps that of a proxy, or it broke off. The status says enough.
        }
        return new NoglobeException(status, code, message, requestId);

        static string? Text(JsonElement answer, string name) =>
            answer.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }
}

/// <summary>The scheme, host and port of a server.</summary>
/// <param name="Origin">For example <c>https://files.example.com:9000</c></param>
/// <param name="Host">As in the Host header: with the port unless it is the usual one</param>
internal sealed record Address(string Origin, string Host)
{
    public static Address Parse(string? text, string name)
    {
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https")
            || uri.Host.Length == 0
            || uri.UserInfo.Length > 0
            || uri.AbsolutePath != "/"
            || uri.Query.Length > 0
            || uri.Fragment.Length > 0)
        {
            throw new ArgumentException($"{name} must be like https://files.example.com", name);
        }
        var host = uri.HostNameType == UriHostNameType.IPv6 ? $"[{uri.IdnHost}]" : uri.IdnHost;
        if (!uri.IsDefaultPort)
        {
            host += $":{uri.Port}";
        }
        return new Address($"{uri.Scheme}://{host}", host);
    }
}

internal static class Answers
{
    /// <summary>A header of an answer exactly as it came, or null.</summary>
    public static string? Header(this HttpResponseMessage response, string name) =>
        response.Headers.NonValidated.TryGetValues(name, out var values) || response.Content.Headers.NonValidated.TryGetValues(name, out values)
            ? values.ToString()
            : null;
}

internal static class Xml
{
    public static XElement Parse(byte[] text) => XElement.Load(new MemoryStream(text));

    public static IEnumerable<XElement> Children(XElement parent, string name) => parent.Elements().Where(e => e.Name.LocalName == name);

    public static string? Text(XElement parent, string name) => Children(parent, name).FirstOrDefault()?.Value;
}
