# noglobe for C# and .NET

[noglobe](https://noglobe.io) is open-source object storage for your own servers, with an
S3-compatible API and a web console. With this library an application stores files, gives
people links to them that end by themselves, and administers the storage.

.NET 8 or newer. No dependencies.

```sh
dotnet add package Noglobe.Client
```

## Send a file to a customer

Store a statement for 90 days and mail a link that works for 30:

```csharp
using Noglobe;

var storage = new NoglobeClient(new NoglobeOptions
{
    Endpoint = "https://files.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
});

await storage.UploadAsync("statements", "2026/12/customer-1842.pdf", pdf, new() { ExpiresIn = TimeSpan.FromDays(90) });

var link = storage.CreateLink("statements", "2026/12/customer-1842.pdf", TimeSpan.FromDays(30),
    downloadAs: "Statement December 2026.pdf");
// Put the link into the mail. It opens without an account or a password.
```

Files are private: only this link opens this one file, as often as the customer likes. After
30 days the link ends, after 90 days the server deletes the file. Whoever has the link can open
it, so send it only to the customer; to end it earlier, delete the file or disable the key.

Create the key in the console under **Access keys**, with a policy that allows only what the
application does:

```json
{ "Version": "2012-10-17",
  "Statement": [{ "Effect": "Allow", "Action": ["s3:PutObject", "s3:GetObject"], "Resource": "arn:aws:s3:::statements/*" }] }
```

## Files

```csharp
await storage.UploadFileAsync("photos", "cat.jpg", "/tmp/cat.jpg");
await storage.DownloadFileAsync("photos", "cat.jpg", "/tmp/copy.jpg");

using var reader = new StreamReader(await storage.DownloadAsync("notes", "todo.txt"));
var text = await reader.ReadToEndAsync();
var info = await storage.GetInfoAsync("notes", "todo.txt"); // info.Size, info.ExpiresAt, ...
if (await storage.ExistsAsync("notes", "old.txt")) await storage.DeleteAsync("notes", "old.txt");

await foreach (var file in storage.ListAsync("photos", "2026/")) Console.WriteLine($"{file.Key} {file.Size}");

// A browser can send a file directly: fetch(address, { method: "PUT", body: file })
var address = storage.CreateUploadLink("photos", "from-browser.jpg", TimeSpan.FromMinutes(10));
```

`UploadAsync` takes a string, bytes or a `Stream`, which stays open. A stream that cannot seek
needs its `Size`. Options: `ContentType`, `Metadata`, `ExpiresIn`, `Overwrite = false`, `Size`.
One upload is at most 5 GiB; for larger files use an S3 SDK with the same address and key.

## ASP.NET Core

One client is enough for the whole application:

```csharp
builder.Services.AddSingleton(new NoglobeClient(new NoglobeOptions
{
    Endpoint = builder.Configuration["Noglobe:Endpoint"]!,
    AccessKey = builder.Configuration["Noglobe:AccessKey"]!,
    SecretKey = builder.Configuration["Noglobe:SecretKey"]!,
}));

app.MapGet("/statements/{id:int}", (int id, NoglobeClient storage) =>
    Results.Redirect(storage.CreateLink("statements", $"{id}.pdf", TimeSpan.FromMinutes(5))));
```

Check in such a handler that the statement belongs to the person who asks.

To use `IHttpClientFactory` instead, for its logs or handlers of your own:

```csharp
builder.Services.AddSingleton(builder.Configuration.GetRequiredSection("Noglobe").Get<NoglobeOptions>()!);
builder.Services.AddHttpClient<NoglobeClient>(http => http.Timeout = Timeout.InfiniteTimeSpan)
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        ConnectTimeout = TimeSpan.FromSeconds(10),
    });
```

The `Timeout` of an `HttpClient` limits a whole upload, so it is switched off here. The library
itself stops when a connection is silent for 60 seconds.

## Administration

```csharp
var admin = new NoglobeAdmin(new NoglobeOptions { Endpoint = "https://console.example.com", AccessKey = accessKey, SecretKey = secretKey });

await admin.CreateBucketAsync("statements");
await admin.CreateUserAsync("billing", policies: ["ReadOnly"]);
var key = await admin.CreateAccessKeyAsync("billing", description: "billing job");
```

What a call needs comes first, the rest is set by name. For users, keys, policies and the
cluster the access key needs a policy of its own that allows the `iam:` or `admin:` actions.

## Good to know

- There is nothing to open or close: each request is signed with the access key. Keep the
  secret key on the server, never in an app or a web page.
- Failures throw a `NoglobeException` with `Status`, a stable `Code` such as `NoSuchKey` or
  `AccessDenied`, and a `RequestId` to find it in the server's log. Without a connection it is
  an `HttpRequestException` or a `TimeoutException`.
- Broken connections and overloaded servers are tried again, up to three times.
- Every method that asks the server takes a `CancellationToken`. Many threads can use one client.
- If people reach the storage under another address than the application, give it as
  `PublicEndpoint`: it is used in links.
- A certificate of your own authority works if the system trusts the authority. Or trust it
  only here, with an `HttpClient` of your own:

  ```csharp
  using System.Security.Cryptography.X509Certificates;

  var trust = new X509ChainPolicy { TrustMode = X509ChainTrustMode.CustomRootTrust, RevocationMode = X509RevocationMode.NoCheck };
  trust.CustomTrustStore.ImportFromPemFile("/etc/ssl/company-ca.pem");
  var handler = new SocketsHttpHandler { AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(10) };
  handler.SslOptions.CertificateChainPolicy = trust;
  var storage = new NoglobeClient(options, new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan });
  ```

## More

- [Using noglobe from applications](https://noglobe.io/docs/clients.html)
- [All calls of the management API](https://noglobe.io/docs/api-reference.html)
- [Start a server](https://noglobe.io/docs/quick-start.html) to try it

Version 0.5 of the library needs noglobe 0.5. The API may still change until noglobe 1.0.

## Licence

[Apache-2.0](https://github.com/noglobeio/noglobe-csharp/blob/main/LICENSE). The code is written in the
[noglobe repository](https://github.com/noglobeio/noglobe/tree/main/clients); please open
issues and pull requests there.
