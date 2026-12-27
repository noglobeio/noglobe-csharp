// node clients/test-server.mjs -- dotnet run --project clients/csharp/test
// Without NOGLOBE_ENDPOINT, NOGLOBE_ACCESS_KEY and NOGLOBE_SECRET_KEY only the part that needs no server runs.
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Noglobe;

await Offline.RunAsync();
if (Environment.GetEnvironmentVariable("NOGLOBE_ENDPOINT") is not { Length: > 0 } endpoint)
{
    Console.WriteLine("ok, without a server");
    return;
}
await Online.RunAsync(new NoglobeOptions
{
    Endpoint = endpoint,
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
});
Console.WriteLine("ok");

internal static class Check
{
    public static void That(bool ok, [CallerArgumentExpression(nameof(ok))] string what = "", [CallerLineNumber] int line = 0)
    {
        if (!ok)
        {
            throw new InvalidOperationException($"line {line}: {what}");
        }
    }

    public static void Equal<T>(T actual, T expected, [CallerArgumentExpression(nameof(actual))] string what = "", [CallerLineNumber] int line = 0) =>
        That(EqualityComparer<T>.Default.Equals(actual, expected), $"{what} is {actual}, not {expected}", line);

    public static async Task<T> FailsAsync<T>(Func<Task> call, [CallerArgumentExpression(nameof(call))] string what = "", [CallerLineNumber] int line = 0)
        where T : Exception
    {
        try
        {
            await call();
        }
        catch (T e)
        {
            return e;
        }
        catch (Exception e)
        {
            throw new InvalidOperationException($"line {line}: {what} failed in another way", e);
        }
        throw new InvalidOperationException($"line {line}: {what} did not fail");
    }

    public static Task<T> Fails<T>(Action call, [CallerArgumentExpression(nameof(call))] string what = "", [CallerLineNumber] int line = 0)
        where T : Exception => FailsAsync<T>(() => { call(); return Task.CompletedTask; }, what, line);

    public static async Task RefusedAsync(Func<Task> call, int status, string? code = null, [CallerArgumentExpression(nameof(call))] string what = "", [CallerLineNumber] int line = 0)
    {
        var e = await FailsAsync<NoglobeException>(call, what, line);
        Equal(e.Status, status, what, line);
        Equal(e.Code, code ?? e.Code, what, line);
    }
}

/// <summary>A stream that can be read only once, like one from the network.</summary>
internal sealed class OnceStream(byte[] data) : MemoryStream(data)
{
    public override bool CanSeek => false;
}

internal static class Offline
{
    private const string Vector = "https://files.example.com/statements/2026/m%C3%BC%C5%9Ft%C9%99ri%201.pdf?X-Amz-Algorithm=AWS4-HMAC-SHA256&X-Amz-Credential=AKIAIOSFODNN7EXAMPLE%2F20260102%2Fus-east-1%2Fs3%2Faws4_request&X-Amz-Date=20260102T030405Z&X-Amz-Expires=2592000&X-Amz-SignedHeaders=host&response-content-disposition=attachment%3B%20filename%3D%22__xar__.pdf%22%3B%20filename%2A%3DUTF-8%27%27%25C3%2587%25C4%25B1xar%25C4%25B1%25C5%259F.pdf&X-Amz-Signature=2a96a70f4aaf81b8a3c3b0c5d7ccce5a92e4a89adb530f809b3f569c6b3af828";

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static NoglobeOptions Options(string endpoint) =>
        new() { Endpoint = endpoint, AccessKey = "AKIAIOSFODNN7EXAMPLE", SecretKey = "wJalrXUtnFEMI/K7MDENG/bPxRfiCYEXAMPLEKEY" };

    public static async Task RunAsync()
    {
        // ---- links
        var options = Options("https://files.example.com");
        options.Time = new FixedTime(new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        var example = new NoglobeClient(options);
        Check.Equal(example.CreateLink("statements", "2026/müştəri 1.pdf", TimeSpan.FromDays(30), downloadAs: "Çıxarış.pdf"), Vector);
        Check.That(example.CreateLink("b1b", "k", TimeSpan.FromSeconds(1), "😀\"é.txt").Contains("filename%3D%22___.txt%22"));
        options.PublicEndpoint = "https://FILES.example.org:443/";
        Check.That(new NoglobeClient(options).CreateLink("b1b", "k", TimeSpan.FromDays(366)).StartsWith("https://files.example.org/b1b/k?"));
        options.PublicEndpoint = "https://bücher.example:8443";
        Check.That(new NoglobeClient(options).CreateUploadLink("b1b", "k", TimeSpan.FromDays(7)).StartsWith("https://xn--bcher-kva.example:8443/b1b/k?"));

        var form = example.CreateUploadForm("uploads", new() { KeyPrefix = "customer-42/", MaxBytes = 1_048_576, ExpiresIn = TimeSpan.FromDays(1), ContentType = "image/png" });
        Check.Equal(form.Url, "https://files.example.com/uploads");
        Check.Equal(form.Fields["key"], "customer-42/${filename}");
        Check.Equal(form.Fields["x-amz-signature"], "ea030c09f68528e65da521417c7b703e6a972bb0e9c274eccc199316632cb806");
        Check.That(!JsonSerializer.Serialize(form.Fields).Contains("EXAMPLEKEY"));

        // ---- nothing secret in a log
        foreach (var text in new[] { example.ToString(), options.ToString(), new NoglobeAdmin(options).ToString(), JsonSerializer.Serialize(example) })
        {
            Check.That(!text.Contains("EXAMPLEKEY") && !text.Contains("AKIA"), text);
        }
        var key = JsonSerializer.Deserialize<NewAccessKey>("""{"access_key_id":"A1","secret_key":"S1","owner":"o","status":"active","created_at":1,"service_account":false,"description":""}""")!;
        Check.Equal(key.ToString(), "NewAccessKey { AccessKeyId = A1 }");

        // ---- wrong arguments
        foreach (var endpoint in new[] { "files.example.com", "ftp://x", "https://x/path", "https://u:p@x", "https://x?a", "https://x#a", "/x", "" })
        {
            await Check.Fails<ArgumentException>(() => _ = new NoglobeClient(Options(endpoint)), endpoint);
        }
        await Check.Fails<ArgumentException>(() => _ = new NoglobeAdmin(new() { Endpoint = "https://x", AccessKey = "a", SecretKey = "" }));
        await Check.Fails<ArgumentOutOfRangeException>(() => example.CreateLink("b1b", "k", TimeSpan.FromDays(367)));
        await Check.Fails<ArgumentOutOfRangeException>(() => example.CreateLink("b1b", "k", TimeSpan.FromMilliseconds(999)));
        await Check.Fails<ArgumentOutOfRangeException>(() => example.CreateUploadLink("b1b", "k", TimeSpan.FromDays(8)));
        await Check.FailsAsync<ArgumentException>(() => example.GetInfoAsync("b1b", "a/../b"));
        await Check.FailsAsync<ArgumentException>(() => example.GetInfoAsync("b1b", "."));
        await Check.FailsAsync<ArgumentException>(() => example.GetInfoAsync("b1b", ""));
        await Check.FailsAsync<ArgumentException>(() => example.GetInfoAsync("b1b", "half \ud800"));
        await Check.FailsAsync<ArgumentException>(() => example.GetInfoAsync("b1b\n", "k"));
        await Check.Fails<ArgumentException>(() => example.ListAsync("a/b"));
        await Check.FailsAsync<ArgumentException>(() => example.UploadAsync("b1b", "k", "", new() { ContentType = "text/plain\r\nx: y" }));
        await Check.FailsAsync<ArgumentException>(() => example.UploadAsync("b1b", "k", "", new() { Metadata = new Dictionary<string, string> { ["a_b"] = "" } }));
        await Check.FailsAsync<ArgumentException>(() => example.UploadAsync("b1b", "k", "", new() { Metadata = new Dictionary<string, string> { ["a"] = "ü" } }));
        await Check.FailsAsync<ArgumentException>(() => example.UploadAsync("b1b", "k", "", new() { Metadata = new Dictionary<string, string> { ["a"] = "b\n" } }));
        await Check.FailsAsync<ArgumentException>(() => example.UploadAsync("b1b", "k", new OnceStream([1])));
        await Check.FailsAsync<ArgumentException>(() => example.UploadAsync("b1b", "k", new MemoryStream([1]), new() { Size = 2 }));
        await Check.FailsAsync<ArgumentException>(() => new NoglobeAdmin(options).RequestAsync(HttpMethod.Get, "/buckets?a=b"));

        await WireAsync();
    }

    /// <summary>What is sent, and what happens if the connection or the server fails.</summary>
    private static async Task WireAsync()
    {
        string ok = FakeServer.Answer("200 OK"), busy = FakeServer.Answer("503 Service Unavailable");
        async Task<List<string>> With(string?[] answers, Func<NoglobeClient, NoglobeAdmin, Task> run, IPAddress? address = null)
        {
            using var server = new FakeServer(address ?? IPAddress.Loopback, answers);
            await run(new(Options(server.Endpoint)), new(Options(server.Endpoint)));
            return server.Requests;
        }

        // The address and the type exactly as signed, also to an IPv6 address.
        var sent = await With([ok], (c, _) => c.UploadAsync("b1b", "/a//%2F'!*()~+é\\.txt/", "x", new() { ContentType = "text/plain;charset=utf-8" }), IPAddress.IPv6Loopback);
        Check.That(sent[0].StartsWith("PUT /b1b//a//%252F%27%21%2A%28%29~%2B%C3%A9%5C.txt/ HTTP/1.1\r\n"), sent[0]);
        Check.That(sent[0].Contains("\r\nContent-Type: text/plain;charset=utf-8\r\n") && sent[0].Contains("\r\nHost: [::1]:"), sent[0]);
        Check.That(sent[0].EndsWith("\r\n\r\nx") && sent[0].Contains("SignedHeaders=content-type;host;x-amz-content-sha256;x-amz-date,"), sent[0]);

        // Again after no answer and after 503, with the whole content; three times at most.
        var stream = new MemoryStream("-content"u8.ToArray()) { Position = 1 };
        sent = await With([null, busy, ok], (c, _) => c.UploadAsync("b1b", "k", stream));
        Check.That(sent.Count == 3 && sent.All(r => r.EndsWith("\r\n\r\ncontent")));
        Check.That(stream.CanRead);
        sent = await With([busy, busy, busy, ok], (c, _) => Check.RefusedAsync(() => c.ExistsAsync("b1b", "k"), 503, "Unknown"));
        Check.Equal(sent.Count, 3);
        var broken = "HTTP/1.1 2";
        sent = await With([broken, broken, broken, ok], (c, _) => Check.FailsAsync<HttpRequestException>(() => c.DeleteAsync("b1b", "k")));
        Check.Equal(sent.Count, 3);
        sent = await With([busy, ok], (_, a) => a.GetClusterAsync().ContinueWith(_ => { }));
        Check.Equal(sent.Count, 2);

        // Not again if it could do harm, or if it would not help.
        sent = await With([busy, ok], (c, _) => Check.RefusedAsync(() => c.UploadAsync("b1b", "k", "x", new() { Overwrite = false }), 503));
        Check.That(sent.Count == 1 && sent[0].Contains("\r\nIf-None-Match: *\r\n"), sent[0]);
        sent = await With([busy, ok], (c, _) => Check.RefusedAsync(() => c.UploadAsync("b1b", "k", new OnceStream([1]), new() { Size = 1 }), 503));
        Check.That(sent.Count == 1 && sent[0].Contains("UNSIGNED-PAYLOAD"));
        sent = await With([null, ok], (_, a) => Check.FailsAsync<HttpRequestException>(() => a.CreateGroupAsync("g")));
        Check.Equal(sent.Count, 1);
        sent = await With([null, ok], (_, a) => Check.FailsAsync<HttpRequestException>(() => a.StartDiskCheckAsync()));
        Check.Equal(sent.Count, 1);
        sent = await With([null, ok], (_, a) => Check.FailsAsync<HttpRequestException>(() => a.DeleteGroupAsync("g")));
        Check.Equal(sent.Count, 1);
        sent = await With([FakeServer.Answer("501 Not Implemented"), ok], (c, _) => Check.RefusedAsync(() => c.DeleteAsync("b1b", "k"), 501));
        Check.Equal(sent.Count, 1);

        // Redirects are not followed; an HttpClient that follows them is noticed.
        using (var other = new FakeServer(IPAddress.Loopback, ok, ok))
        {
            var moved = FakeServer.Answer("307 Temporary Redirect", headers: $"location: {other.Endpoint}/x\r\n");
            await With([moved], (c, _) => Check.RefusedAsync(() => c.DownloadAsync("b1b", "k"), 307));
            Check.Equal(other.Requests.Count, 0);
            using var server = new FakeServer(IPAddress.Loopback, moved);
            using var follows = new HttpClient();
            await Check.FailsAsync<InvalidOperationException>(() => new NoglobeClient(Options(server.Endpoint), follows).DownloadAsync("b1b", "k"));
        }

        // Errors of something before the server.
        await With([FakeServer.Answer("403 Forbidden", "<html><p>no</html>")], (c, _) => Check.RefusedAsync(() => c.DownloadAsync("b1b", "k"), 403, "AccessDenied"));
        await With([FakeServer.Answer("400 Bad Request", "{oops")], (_, a) => Check.RefusedAsync(() => a.ListUsersAsync(), 400, "Unknown"));

        // Half a download does not become a file, and the old file stays.
        var folder = Directory.CreateTempSubdirectory("noglobe-csharp-").FullName;
        var path = Path.Combine(folder, "file");
        await File.WriteAllTextAsync(path, "old");
        var half = "HTTP/1.1 200 OK\r\ncontent-length: 10\r\n\r\nhalf";
        await With([half], (c, _) => Check.FailsAsync<IOException>(() => c.DownloadFileAsync("b1b", "k", path)));
        using (var silent = new FakeServer(IPAddress.Loopback, half, null, null, null) { Silent = true })
        {
            var impatient = Options(silent.Endpoint);
            impatient.IdleLimit = TimeSpan.FromMilliseconds(300);
            var client = new NoglobeClient(impatient);
            await Check.FailsAsync<TimeoutException>(() => client.DownloadFileAsync("b1b", "k", path));
            await Check.FailsAsync<TimeoutException>(() => client.UploadAsync("b1b", "k", "x", new() { Overwrite = false }));
            using var cancel = new CancellationTokenSource(100);
            var e = await Check.FailsAsync<OperationCanceledException>(() => new NoglobeClient(Options(silent.Endpoint)).DownloadFileAsync("b1b", "k", path, cancel.Token));
            Check.Equal(e.CancellationToken, cancel.Token);
        }
        Check.Equal(await File.ReadAllTextAsync(path), "old");
        Check.Equal(Directory.GetFileSystemEntries(folder).Length, 1);
        Directory.Delete(folder, recursive: true);
    }
}

internal static class Online
{
    private const string Bucket = "csharp-test";
    private const string Odd = "a b/ü+?&%'()*!~.txt";
    private static readonly HttpClient Plain = new();

    private static async Task<byte[]> BytesAsync(Task<Stream> download)
    {
        using var stream = await download;
        using var content = new MemoryStream();
        await stream.CopyToAsync(content);
        return content.ToArray();
    }

    private static async Task<string> TextAsync(Task<Stream> download) => Encoding.UTF8.GetString(await BytesAsync(download));

    private static bool Near(DateTimeOffset? a, DateTimeOffset b) => a is not null && (a.Value - b).Duration() < TimeSpan.FromMinutes(1);

    private static NoglobeOptions With(NoglobeOptions options, string accessKey, string secretKey) =>
        new() { Endpoint = options.Endpoint, AccessKey = accessKey, SecretKey = secretKey };

    public static async Task RunAsync(NoglobeOptions options)
    {
        var admin = new NoglobeAdmin(options);
        var client = new NoglobeClient(options);
        await admin.CreateBucketAsync(Bucket);
        await FilesAsync(client);
        await LinksAsync(client, options);
        await ListAsync(client);
        await AdministrationAsync(admin, client, options);
    }

    private static async Task FilesAsync(NoglobeClient client)
    {
        var up = await client.UploadAsync(Bucket, Odd, "hello", new() { Metadata = new Dictionary<string, string> { ["Owner"] = "a b", ["Two"] = "a  b", ["None"] = "" } });
        Check.That(up.ETag.Length > 2 && up.ExpiresAt is null);
        Check.Equal(await TextAsync(client.DownloadAsync(Bucket, Odd)), "hello");
        using (var reader = new StreamReader(await client.DownloadAsync(Bucket, Odd)))
        {
            Check.Equal(reader.ReadToEnd(), "hello");
        }
        var info = await client.GetInfoAsync(Bucket, Odd);
        Check.Equal((info.Size, info.ContentType, info.ETag), (5, "text/plain; charset=utf-8", up.ETag));
        Check.Equal((info.Metadata["owner"], info.Metadata["two"], info.Metadata["none"]), ("a b", "a  b", ""));
        Check.That(Near(info.LastModified, DateTimeOffset.UtcNow));
        await Check.RefusedAsync(() => client.UploadAsync(Bucket, Odd, "again", new() { Overwrite = false }), 412, "PreconditionFailed");

        // Keys that a URL library likes to change.
        foreach (var key in new[] { "/a//b/", "a/.../b.", "%41%2F%2e%2e", "~!*'();:@&=+$,?#[]|\\^`{}<>\"", "\u0001\t\r\n\u007f", "e\u0301 é 😀", new string('ü', 500) })
        {
            await client.UploadAsync(Bucket, key, key);
            Check.Equal(await TextAsync(client.DownloadAsync(Bucket, key)), key);
            Check.Equal(await Plain.GetStringAsync(client.CreateLink(Bucket, key, TimeSpan.FromMinutes(1))), key);
            var listed = new List<string>();
            await foreach (var file in client.ListAsync(Bucket, key))
            {
                listed.Add(file.Key);
            }
            Check.Equal(string.Join('|', listed), key);
            await client.DeleteAsync(Bucket, key);
        }

        foreach (var (key, type) in new[] { ("a.b/c.PDF", "application/pdf"), ("pdf", "application/octet-stream"), ("a.pdf/b", "application/octet-stream"), ("a./pdf", "application/octet-stream") })
        {
            await client.UploadAsync(Bucket, key, "x");
            Check.Equal((await client.GetInfoAsync(Bucket, key)).ContentType, type);
        }
        await client.UploadAsync(Bucket, "type", "x", new() { ContentType = "text/plain;charset=\"utf-8\";  a=b" });
        Check.Equal((await client.GetInfoAsync(Bucket, "type")).ContentType, "text/plain;charset=\"utf-8\";  a=b");
        await client.UploadAsync(Bucket, "empty", Array.Empty<byte>());
        Check.Equal((await client.GetInfoAsync(Bucket, "empty")).Size, 0);
        Check.Equal((await BytesAsync(client.DownloadAsync(Bucket, "empty"))).Length, 0);

        var large = Enumerable.Range(0, 3 << 20).Select(i => (byte)(i * 7)).ToArray();
        await client.UploadAsync(Bucket, "stream", new OnceStream(large), new() { Size = large.Length });
        Check.That((await BytesAsync(client.DownloadAsync(Bucket, "stream"))).AsSpan().SequenceEqual(large));
        foreach (var size in new[] { 0, 1, 3, 200_000 })
        {
            var e = await Check.FailsAsync<ArgumentException>(() => client.UploadAsync(Bucket, "x", new OnceStream("xy"u8.ToArray()), new() { Size = size }));
            Check.That(e.Message.Contains(size < 2 ? "longer" : "shorter"));
        }
        Check.Equal(await client.ExistsAsync(Bucket, "x"), false);
        Check.Equal(await client.ExistsAsync(Bucket, Odd), true);
        await Check.RefusedAsync(() => client.DownloadAsync("no-such-bucket-1", "x"), 404, "NoSuchBucket");
        var none = await Check.FailsAsync<NoglobeException>(() => client.DownloadAsync(Bucket, "none"));
        Check.That(none is { Status: 404, Code: "NoSuchKey" } && none.RequestId != "" && none.ToString().Contains(none.RequestId));

        var folder = Directory.CreateTempSubdirectory("noglobe-csharp-").FullName;
        string input = Path.Combine(folder, "in.pdf"), output = Path.Combine(folder, "out.pdf");
        await File.WriteAllBytesAsync(input, large);
        await client.UploadFileAsync(Bucket, "in.pdf", input);
        Check.Equal((await client.GetInfoAsync(Bucket, "in.pdf")).ContentType, "application/pdf");
        await client.DownloadFileAsync(Bucket, "in.pdf", output);
        await client.DownloadFileAsync(Bucket, "in.pdf", output);
        Check.That((await File.ReadAllBytesAsync(output)).AsSpan().SequenceEqual(large));
        await Check.RefusedAsync(() => client.DownloadFileAsync(Bucket, "none", Path.Combine(folder, "none")), 404);
        Check.Equal(string.Join(' ', Directory.GetFiles(folder).Select(Path.GetFileName).Order()), "in.pdf out.pdf");
        Directory.Delete(folder, recursive: true);
    }

    private static async Task LinksAsync(NoglobeClient client, NoglobeOptions options)
    {
        var statement = await client.UploadAsync(Bucket, "statement.pdf", "%PDF-1.7", new() { ExpiresIn = TimeSpan.FromDays(90) });
        Check.That(Near(statement.ExpiresAt, DateTimeOffset.UtcNow.AddDays(90)));
        Check.Equal((await client.GetInfoAsync(Bucket, "statement.pdf")).ExpiresAt, statement.ExpiresAt);
        await Check.FailsAsync<ArgumentOutOfRangeException>(() => client.UploadAsync(Bucket, "x", "x", new() { ExpiresIn = TimeSpan.FromSeconds(5) }));

        using var mail = await Plain.GetAsync(client.CreateLink(Bucket, "statement.pdf", TimeSpan.FromDays(60), downloadAs: "Çıxarış.pdf"));
        Check.Equal((mail.StatusCode, mail.Content.Headers.ContentType?.ToString(), await mail.Content.ReadAsStringAsync()), (HttpStatusCode.OK, "application/pdf", "%PDF-1.7"));
        Check.That(mail.Content.Headers.NonValidated["content-disposition"].ToString().StartsWith("attachment; filename=\"__xar__.pdf\"; filename*=UTF-8''%C3%87"));
        Check.Equal(await Plain.GetStringAsync(client.CreateLink(Bucket, Odd, TimeSpan.FromMinutes(1))), "hello");
        var address = client.CreateUploadLink(Bucket, "from-browser.txt", TimeSpan.FromMinutes(1));
        using var put = await Plain.PutAsync(address, new StringContent("first"));
        Check.Equal(put.StatusCode, HttpStatusCode.OK);
        // The link works until it ends, not only once.
        using var second = await Plain.PutAsync(address, new StringContent("sent"));
        Check.Equal(second.StatusCode, HttpStatusCode.OK);
        Check.Equal(await TextAsync(client.DownloadAsync(Bucket, "from-browser.txt")), "sent");

        var upForm = client.CreateUploadForm(Bucket, new() { KeyPrefix = "forms/", MaxBytes = 1 << 20, ContentType = "text/plain" });
        using var multipart = new MultipartFormDataContent();
        foreach (var (name, value) in upForm.Fields)
        {
            multipart.Add(new StringContent(value), name);
        }
        multipart.Add(new StringContent("csharp browser upload"), "file", "note.txt");
        using var posted = await Plain.PostAsync(upForm.Url, multipart);
        Check.Equal(posted.StatusCode, HttpStatusCode.NoContent);
        Check.Equal(await TextAsync(client.DownloadAsync(Bucket, "forms/note.txt")), "csharp browser upload");

        var wrong = new NoglobeClient(With(options, options.AccessKey, "wrong"));
        await Check.RefusedAsync(() => wrong.GetInfoAsync(Bucket, Odd), 403, "AccessDenied");
        await Check.RefusedAsync(() => wrong.ExistsAsync(Bucket, Odd), 403, "AccessDenied");
        await Check.RefusedAsync(() => wrong.DownloadAsync(Bucket, Odd), 403, "SignatureDoesNotMatch");
        await Check.RefusedAsync(() => wrong.UploadAsync(Bucket, "x", new byte[32 << 20]), 403, "SignatureDoesNotMatch");
        await Check.RefusedAsync(() => client.UploadAsync(Bucket, Odd, new byte[32 << 20], new() { Overwrite = false }), 412, "PreconditionFailed");
        using var refused = await Plain.GetAsync(wrong.CreateLink(Bucket, Odd, TimeSpan.FromMinutes(1)));
        Check.Equal(refused.StatusCode, HttpStatusCode.Forbidden);
    }

    /// <summary>More than one page.</summary>
    private static async Task ListAsync(NoglobeClient client)
    {
        await Parallel.ForAsync(0, 1001, new ParallelOptions { MaxDegreeOfParallelism = 32 }, async (i, cancel) =>
            await client.UploadAsync(Bucket, $"many/ü {i}", "", cancel: cancel));
        var keys = new HashSet<string>();
        var count = 0;
        await foreach (var file in client.ListAsync(Bucket, "many/"))
        {
            Check.That(file.Size == 0 && file.ETag.Length > 2 && Near(file.LastModified, DateTimeOffset.UtcNow));
            keys.Add(file.Key);
            count++;
        }
        Check.Equal((count, keys.Count, keys.Contains("many/ü 1000")), (1001, 1001, true));
        await client.DeleteAsync(Bucket, Odd);
        await client.DeleteAsync(Bucket, Odd);
        Check.Equal(await client.ExistsAsync(Bucket, Odd), false);
    }

    private static async Task AdministrationAsync(NoglobeAdmin admin, NoglobeClient client, NoglobeOptions options)
    {
        await admin.SetPolicyAsync("read-csharp", $$"""
            { "Version": "2012-10-17", "Statement": [{ "Effect": "Allow", "Action": "s3:GetObject", "Resource": "arn:aws:s3:::{{Bucket}}/*" }] }
            """);
        await admin.CreateUserAsync("robot", policies: ["read-csharp"]);
        await admin.CreateGroupAsync("team");
        await admin.AddGroupMemberAsync("team", "robot");
        Check.Equal(string.Join(' ', (await admin.GetGroupAsync("team")).Members), "robot");
        Check.That((await admin.SimulatePolicyAsync("robot", "s3:GetObject", $"arn:aws:s3:::{Bucket}/x")).Allowed);

        var key = await admin.CreateAccessKeyAsync("robot", description: "c#");
        Check.That(!key.ToString().Contains(key.SecretKey));
        var robot = With(options, key.AccessKeyId, key.SecretKey);
        Check.Equal(await TextAsync(new NoglobeClient(robot).DownloadAsync(Bucket, "from-browser.txt")), "sent");
        await Check.RefusedAsync(() => new NoglobeClient(robot).UploadAsync(Bucket, "x", "x"), 403, "AccessDenied");
        await Check.RefusedAsync(() => new NoglobeAdmin(robot).ListUsersAsync(), 403, "AccessDenied");
        await admin.SetAccessKeyStatusAsync(key.AccessKeyId, "inactive");
        await Check.RefusedAsync(() => new NoglobeClient(robot).DownloadAsync(Bucket, "from-browser.txt"), 403);
        await admin.DeleteAccessKeyAsync(key.AccessKeyId);
        await admin.RemoveGroupMemberAsync("team", "robot");
        await admin.DeleteGroupAsync("team");
        await admin.DeleteUserAsync("robot");
        await admin.DeletePolicyAsync("read-csharp");

        await admin.SetBucketLifecycleAsync(Bucket, [new() { Id = "r", Enabled = false, Prefix = "", ExpireDays = 1 }]);
        Check.Equal((await admin.GetBucketLifecycleAsync(Bucket)).Rules[0].ExpireDays, 1);
        await admin.SetBucketTagsAsync(Bucket, new Dictionary<string, string> { ["team"] = "media" });
        Check.Equal((await admin.GetBucketAsync(Bucket)).GetProperty("tags").GetProperty("team").GetString(), "media");
        await admin.SetObjectTagsAsync(Bucket, "in.pdf", new Dictionary<string, string> { ["a"] = "b" });
        Check.Equal((await admin.ListObjectVersionsAsync(Bucket, "in.pdf")).Versions.Count, 1);
        Check.Equal((await admin.GetClusterAsync()).Scrub.Days, 30);
        Check.Equal((await admin.RequestAsync(HttpMethod.Get, "/buckets")).GetProperty("buckets").GetArrayLength(), 1);
        await admin.RequestAsync(HttpMethod.Post, "/buckets", new { name = "csharp-lock", object_lock = true });
        await admin.SetBucketObjectLockAsync("csharp-lock", null);
        await admin.RequestAsync(HttpMethod.Delete, "/buckets/csharp-lock");
        var versions = await admin.RequestAsync(HttpMethod.Get, $"/buckets/{Bucket}/versions", query: new Dictionary<string, string> { ["key"] = "in.pdf" });
        Check.Equal(versions.GetProperty("versions").GetArrayLength(), 1);

        await Check.RefusedAsync(() => admin.DeleteBucketAsync(Bucket), 409);
        while ((await admin.DeleteObjectsAsync(Bucket, prefix: "many/")).More)
        {
        }
        await foreach (var file in client.ListAsync(Bucket))
        {
            await client.DeleteAsync(Bucket, file.Key);
        }
        await admin.DeleteBucketAsync(Bucket);
        await Check.RefusedAsync(() => admin.GetBucketAsync(Bucket), 404);
    }
}
