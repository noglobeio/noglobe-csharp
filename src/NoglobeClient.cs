using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Noglobe;

/// <summary>An answer that is not a success.</summary>
public sealed class NoglobeException(int status, string code, string message)
    : Exception($"{message} ({code}, HTTP {status})")
{
    /// <summary>The HTTP status.</summary>
    public int Status { get; } = status;

    /// <summary>Stable, for example AccessDenied.</summary>
    public string Code { get; } = code;
}

/// <summary>Settings for the AWS SDK.</summary>
public sealed record S3Settings(string Endpoint, string Region, string AccessKeyId, string SecretAccessKey);

/// <summary>
/// Client for the management API of noglobe. For objects, use the AWS SDK with the settings from
/// <see cref="S3Settings"/>. Safe for use by several threads after signing in.
/// </summary>
public sealed partial class NoglobeClient : IDisposable
{
    private static readonly JsonSerializerOptions Json = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    private readonly string origin;
    private readonly HttpClient http;
    private volatile string? cookie;
    private volatile string? csrf;

    /// <param name="address">For example https://storage.example.com</param>
    /// <param name="handler">HTTP settings of your own, for example another certificate authority</param>
    public NoglobeClient(string address, SocketsHttpHandler? handler = null)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https") || u.UserInfo != "")
        {
            throw new ArgumentException("the address must look like https://storage.example.com", nameof(address));
        }
        origin = u.GetLeftPart(UriPartial.Authority);
        handler ??= new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(10) };
        // The API never redirects; following one could give away the session.
        handler.AllowAutoRedirect = false;
        handler.UseCookies = false;
        // Uploads can be long; cancel them with a CancellationToken.
        http = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
    }

    /// <summary>Sign in. An account with a second factor needs one of the last three.</summary>
    public async Task<Session> LoginAsync(string user, string password, string? totpSecret = null, string? code = null, string? recoveryCode = null, CancellationToken cancel = default)
    {
        var s = await CallAsync<Session>("POST", "/auth/login", Body(("user", user), ("password", password)), cancel).ConfigureAwait(false);
        if (s.Status != "mfa_required")
        {
            return s;
        }
        code = totpSecret is null ? code : Totp(totpSecret, DateTimeOffset.UtcNow);
        if (code is null && recoveryCode is null)
        {
            throw new NoglobeException(401, "MfaRequired", "this account needs a second factor");
        }
        var factor = code is null ? Body(("recovery_code", recoveryCode)) : Body(("code", code));
        return await CallAsync<Session>("POST", "/auth/mfa", factor, cancel).ConfigureAwait(false);
    }

    /// <summary>End the session.</summary>
    public async Task LogoutAsync(CancellationToken cancel = default)
    {
        await CallAsync("POST", "/auth/logout", Body(), cancel).ConfigureAwait(false);
        cookie = csrf = null;
    }

    /// <summary>Settings for the AWS SDK with this access key.</summary>
    public S3Settings S3Settings(NewAccessKey key, string region = "us-east-1") => new(origin, region, key.AccessKeyId, key.SecretKey);

    /// <summary>The code of a TOTP secret in base32 at a time.</summary>
    public static string Totp(string secret, DateTimeOffset at)
    {
        var key = new List<byte>();
        int bits = 0, have = 0;
        foreach (var c in secret.ToUpperInvariant().Where(c => c is not (' ' or '-' or '=')))
        {
            var v = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567".IndexOf(c);
            if (v < 0)
            {
                throw new ArgumentException("the TOTP secret is not base32", nameof(secret));
            }
            bits = ((bits << 5) | v) & 0xfff;
            have += 5;
            if (have >= 8)
            {
                have -= 8;
                key.Add((byte)(bits >> have));
            }
        }
        var counter = new byte[8];
        System.Buffers.Binary.BinaryPrimitives.WriteInt64BigEndian(counter, at.ToUnixTimeSeconds() / 30);
        var h = HMACSHA1.HashData(key.ToArray(), counter);
        var n = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(h.AsSpan(h[19] & 15)) & 0x7fffffff;
        return (n % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    /// <summary>Close the connections.</summary>
    public void Dispose() => http.Dispose();

    private static Dictionary<string, object?> Body(params (string Name, object? Value)[] fields) =>
        fields.Where(f => f.Value is not null).ToDictionary(f => f.Name, f => f.Value);

    private static string Path(string template, params string[] values)
    {
        foreach (var v in values)
        {
            ArgumentException.ThrowIfNullOrEmpty(v);
            var (from, to) = (template.IndexOf('{'), template.IndexOf('}'));
            // Also escapes braces, so that a value is never taken for a place in the path.
            template = template[..from] + Uri.EscapeDataString(v) + template[(to + 1)..];
        }
        return template;
    }

    private static string Query(params (string Name, object? Value)[] fields)
    {
        static string Text(object v) => v is bool b ? (b ? "true" : "false") : Convert.ToString(v, CultureInfo.InvariantCulture)!;
        var given = fields.Where(f => f.Value is not null).Select(f => $"{f.Name}={Uri.EscapeDataString(Text(f.Value!))}").ToArray();
        return given.Length == 0 ? "" : "?" + string.Join('&', given);
    }

    private Task CallAsync(string method, string path, object? body, CancellationToken cancel) =>
        CallAsync<JsonElement?>(method, path, body, cancel);

    private async Task<T> CallAsync<T>(string method, string path, object? body, CancellationToken cancel)
    {
        HttpContent? content = null;
        if (body is not null)
        {
            content = new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(body, Json));
            content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        }
        using var r = await RequestAsync(method, path, content, cancel).ConfigureAwait(false);
        return await ReadAsync<T>(r, cancel).ConfigureAwait(false);
    }

    private async Task<T> SendAsync<T>(string method, string path, Stream data, CancellationToken cancel)
    {
        if (!data.CanSeek)
        {
            throw new ArgumentException("the server needs to know the length; use a stream that has one", nameof(data));
        }
        var content = new StreamContent(data);
        content.Headers.ContentLength = data.Length - data.Position;
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        using var r = await RequestAsync(method, path, content, cancel).ConfigureAwait(false);
        return await ReadAsync<T>(r, cancel).ConfigureAwait(false);
    }

    private async Task<Stream> OpenAsync(string method, string path, CancellationToken cancel)
    {
        // Closing the stream closes the answer.
        var r = await RequestAsync(method, path, null, cancel).ConfigureAwait(false);
        return await r.Content.ReadAsStreamAsync(cancel).ConfigureAwait(false);
    }

    private async Task<T> ReadAsync<T>(HttpResponseMessage r, CancellationToken cancel)
    {
        var bytes = await r.Content.ReadAsByteArrayAsync(cancel).ConfigureAwait(false);
        if (bytes.Length == 0)
        {
            return default!;
        }
        using var d = JsonDocument.Parse(bytes);
        if (d.RootElement.ValueKind == JsonValueKind.Object && d.RootElement.TryGetProperty("csrf_token", out var t))
        {
            csrf = t.GetString();
        }
        return d.RootElement.Deserialize<T>(Json)!;
    }

    private async Task<HttpResponseMessage> RequestAsync(string method, string path, HttpContent? content, CancellationToken cancel)
    {
        // Not disposed: that would close the stream of the caller.
        var q = new HttpRequestMessage(new HttpMethod(method), $"{origin}/_noglobe/v1{path}") { Content = content };
        q.Headers.Add("Origin", origin);
        if (cookie is not null)
        {
            q.Headers.Add("Cookie", cookie);
        }
        if (csrf is not null && method != "GET")
        {
            q.Headers.Add("X-CSRF-Token", csrf);
        }
        var r = await http.SendAsync(q, HttpCompletionOption.ResponseHeadersRead, cancel).ConfigureAwait(false);
        if (r.Headers.TryGetValues("Set-Cookie", out var set))
        {
            cookie = set.First().Split(';', 2)[0];
        }
        if (r.IsSuccessStatusCode)
        {
            return r;
        }
        using (r)
        {
            var text = await r.Content.ReadAsStringAsync(cancel).ConfigureAwait(false);
            string code = "Unknown", message = text[..Math.Min(text.Length, 200)];
            try
            {
                using var d = JsonDocument.Parse(text);
                code = d.RootElement.GetProperty("error").GetString() ?? code;
                message = d.RootElement.GetProperty("message").GetString() ?? message;
            }
            catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
            {
                // Not an answer of noglobe, perhaps that of a proxy.
            }
            throw new NoglobeException((int)r.StatusCode, code, message);
        }
    }
}
