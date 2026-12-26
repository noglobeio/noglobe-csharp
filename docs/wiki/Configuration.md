# Configuration

## Options

Both classes take a `NoglobeOptions`:

| Option | Needed | |
|---|---|---|
| `Endpoint` | yes | the address of the server, such as `https://files.example.com` or `http://10.0.0.5:9000`, without a path. For `NoglobeClient` the address for files (S3), for `NoglobeAdmin` the one of the console. On a single server both are the same |
| `AccessKey` | yes | the access key |
| `SecretKey` | yes | its secret |
| `Region` | no | the region in the configuration of the server; `us-east-1` if nobody changed it |
| `PublicEndpoint` | no | [the address in links](Links.md#the-address-in-the-link), if it is another one. Only for `NoglobeClient` |

They are checked in the constructor: a wrong address or a missing key is an `ArgumentException` there, and not at the first
request. The constructor does not connect. Later changes of the options have no effect on a client that exists.

Keep the secret out of the code and out of files in Git: use environment variables, `dotnet user-secrets` while you
develop, or the secret store of your platform. `ToString()` of the options and of both classes never shows the keys.

## One client for the whole program

Make one `NoglobeClient` when the program starts, and use it everywhere. It can be used by many threads and tasks at the same
time. There is nothing to close or to dispose. In ASP.NET Core register it as a singleton, as in
[Send a file to a customer](Send-a-file-to-a-customer.md#the-program).

This stores many files, eight at a time:

<!-- program, key: store read list -->
```csharp
using Noglobe;

var storage = new NoglobeClient(new NoglobeOptions
{
    Endpoint = "https://files.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
});

await Parallel.ForEachAsync(Enumerable.Range(1, 100), new ParallelOptions { MaxDegreeOfParallelism = 8 }, async (number, cancel) =>
    await storage.UploadAsync("statements", $"many/{number}.txt", $"file {number}", cancel: cancel));

Console.WriteLine(await CountAsync("many/"));

async Task<int> CountAsync(string prefix)
{
    var count = 0;
    await foreach (var file in storage.ListAsync("statements", prefix))
    {
        count++;
    }
    return count;
}
```

```text
100
```

## Your own HttpClient

Both constructors take an `HttpClient` as the second argument. You need it for certificates, a proxy, logs or tests. Set two things:

- `AllowAutoRedirect = false` in the handler. A signature is valid for one address only. If the handler follows a
  redirect, the library throws an `InvalidOperationException`.
- `Timeout = Timeout.InfiniteTimeSpan` in the `HttpClient`. Otherwise it stops every upload that takes longer than 100
  seconds. The library itself [stops silent connections](Errors-and-retries.md#time-limits).

The library does not dispose your `HttpClient`.

### Certificates of your own authority

In a company network the server often has a certificate of an authority of the company. If the operating system trusts this
authority, there is nothing to do. Otherwise trust it only for this client:

<!-- program, key: store read list -->
```csharp
using System.Security.Cryptography.X509Certificates;
using Noglobe;

var trust = new X509ChainPolicy
{
    TrustMode = X509ChainTrustMode.CustomRootTrust,
    RevocationMode = X509RevocationMode.NoCheck,
};
trust.CustomTrustStore.ImportFromPemFile("company-ca.pem");

var handler = new SocketsHttpHandler { AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(10) };
handler.SslOptions.CertificateChainPolicy = trust;

var storage = new NoglobeClient(new NoglobeOptions
{
    Endpoint = "https://files.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
}, new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan });

Console.WriteLine(await storage.ExistsAsync("statements", "2026/12/customer-1842.pdf"));
```

```text
True
```

The file has the certificate of the authority, not the one of the server. This client then trusts no other authority. `NoCheck` means that
it does not ask whether a certificate was revoked; most own authorities have no address for that question.

Do not switch the check of certificates off. Anybody between you and the server could then read the files.

### Proxies

Without an `HttpClient` of your own the library does what .NET does: it uses the environment variables `HTTPS_PROXY`,
`HTTP_PROXY`, `ALL_PROXY` and `NO_PROXY`, and on Windows and macOS the proxy of the system. To set one yourself:

<!-- program, key: store read list, through the proxy -->
```csharp
using System.Net;
using Noglobe;

var handler = new SocketsHttpHandler
{
    Proxy = new WebProxy("http://proxy.example.com:3128"),
    AllowAutoRedirect = false,
    ConnectTimeout = TimeSpan.FromSeconds(10),
};
var storage = new NoglobeClient(new NoglobeOptions
{
    Endpoint = "https://files.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
}, new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan });

Console.WriteLine(await storage.ExistsAsync("statements", "2026/12/customer-1842.pdf"));
```

```text
True
```

This was tested with an HTTP proxy without a password.

### IHttpClientFactory

ASP.NET Core can make the `HttpClient`, for example to add handlers of your own or to use its logs:

<!-- web: factory, key: store read list -->
```csharp
using Noglobe;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(new NoglobeOptions
{
    Endpoint = "https://files.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
});
builder.Services.AddHttpClient<NoglobeClient>(http => http.Timeout = Timeout.InfiniteTimeSpan)
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        ConnectTimeout = TimeSpan.FromSeconds(10),
    });
var app = builder.Build();

app.MapGet("/statements/{year:int}/{month:int}/{name}", async (int year, int month, string name, NoglobeClient storage) =>
    await storage.GetInfoAsync("statements", $"{year}/{month:00}/{name}"));

app.Run();
```

Do not put a `NoglobeClient` that was made this way into a singleton of yours: the factory renews its connections only for new
clients. If you need no handlers or logs, the simple singleton above is enough; the library renews its own connections every 5 minutes.

## Testing your application

**Without a server.** Give the client an `HttpClient` that answers by itself. Links need no server at all.

<!-- program -->
```csharp
using System.Net;
using Noglobe;

var server = new FakeStorage();
var storage = new NoglobeClient(
    new NoglobeOptions { Endpoint = "https://files.example.com", AccessKey = "test", SecretKey = "test" },
    new HttpClient(server));

// Here you call your own code, which uses the client.
await storage.UploadAsync("statements", "2026/12/customer-1842.pdf", "%PDF-1.7 ...");

Console.WriteLine(server.Requests.Single());

public sealed class FakeStorage : HttpMessageHandler
{
    public List<string> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
        Requests.Add($"{request.Method} {request.RequestUri!.AbsolutePath}");
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
    }
}
```

```text
PUT /statements/2026/12/customer-1842.pdf
```

To test what your code does with an error, answer with `HttpStatusCode.PreconditionFailed` or another status. Your code can also
make a `NoglobeException` itself; its constructor is public.

**With a server.** This finds more, such as a missing right in the policy. Start a server for the tests, as in the
[quick start](https://noglobe.io/docs/quick-start.html), and give each run a bucket of its own.
