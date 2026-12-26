using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Noglobe;

/// <summary>
/// Buckets, users, access keys, policies and the cluster. What administers people or the deployment needs an access key
/// with a policy of its own that allows the <c>iam:</c> or <c>admin:</c> actions. Many threads can use one object.
/// </summary>
/// <remarks>
/// If the server refuses a request, the methods throw a <see cref="NoglobeException"/>; without a connection an
/// <see cref="HttpRequestException"/> or a <see cref="TimeoutException"/>. Only calls that read are tried again.
/// </remarks>
public sealed partial class NoglobeAdmin
{
    private static readonly JsonSerializerOptions Json = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    private static readonly Dictionary<string, string> JsonHeaders = new() { ["content-type"] = "application/json" };

    private readonly Connection connection;

    /// <summary>Checks the options. It does not connect yet.</summary>
    /// <param name="options">The address of the console and the access key</param>
    /// <param name="httpClient">An HttpClient of your own, for example from IHttpClientFactory. Its handler must not follow redirects</param>
    /// <exception cref="ArgumentException">The address is wrong or a key is missing</exception>
    public NoglobeAdmin(NoglobeOptions options, HttpClient? httpClient = null)
    {
        connection = new Connection(options, httpClient);
    }

    /// <summary>Any call of the management API, for what has no method here.</summary>
    /// <param name="method">The HTTP method</param>
    /// <param name="path">For example <c>/buckets</c>. Names in it are encoded with <see cref="Uri.EscapeDataString(string)"/></param>
    /// <param name="body">Is sent as JSON</param>
    /// <param name="query">What comes after the <c>?</c>, not encoded</param>
    /// <param name="cancel">Ends the request</param>
    /// <returns>The answer; its kind is <see cref="JsonValueKind.Undefined"/> if it is empty</returns>
    public Task<JsonElement> RequestAsync(HttpMethod method, string path, object? body = null, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(path);
        if (!Regex.IsMatch(path, @"\A/([A-Za-z0-9._~/-]|%[0-9A-F]{2})*\z"))
        {
            throw new ArgumentException("the path must begin with / and be percent-encoded, without a query", nameof(path));
        }
        return SendAsync<JsonElement>(method, path, Connection.Query(query?.Select(q => (q.Key, (object?)q.Value)) ?? []), body, cancel);
    }

    /// <summary>The address and the region, without the keys.</summary>
    public override string ToString() => $"NoglobeAdmin {connection}";

    // ---- what Calls.cs uses

    private static Dictionary<string, object?> Body(params (string Name, object? Value)[] fields) =>
        fields.Where(f => f.Value is not null).ToDictionary(f => f.Name, f => f.Value);

    /// <summary>Puts the values into the places in braces, in their order.</summary>
    private static string Path(string template, params string[] values)
    {
        foreach (var value in values)
        {
            ArgumentException.ThrowIfNullOrEmpty(value);
            var (from, to) = (template.IndexOf('{'), template.IndexOf('}'));
            // Braces are encoded too, so that a value is never taken for a place.
            template = template[..from] + Connection.Encode(value) + template[(to + 1)..];
        }
        return template;
    }

    private static string Query(params (string Name, object? Value)[] fields) => "?" + Connection.Query(fields);

    private Task CallAsync(string method, string path, object? body, CancellationToken cancel) =>
        CallAsync<JsonElement>(method, path, body, cancel);

    private Task<T> CallAsync<T>(string method, string path, object? body, CancellationToken cancel)
    {
        var parts = path.Split('?', 2);
        return SendAsync<T>(new HttpMethod(method), parts[0], parts.ElementAtOrDefault(1) ?? "", body, cancel);
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string path, string query, object? body, CancellationToken cancel)
    {
        var content = body is not null ? new Body(JsonSerializer.SerializeToUtf8Bytes(body, Json))
            // HttpClient itself sends a request without content again if the connection breaks. That could do harm here.
            : method != HttpMethod.Get ? new Body([])
            : null;
        using var response = await connection.SendAsync(
            method,
            $"/_noglobe/v1{path}",
            query,
            body is null ? null : JsonHeaders,
            content,
            repeat: method == HttpMethod.Get,
            cancel).ConfigureAwait(false);
        var answer = await connection.ReadAsync(response, cancel).ConfigureAwait(false);
        return answer.Length == 0 ? default! : JsonSerializer.Deserialize<T>(answer, Json)!;
    }
}
