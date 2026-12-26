# noglobe for C# and .NET

[![NuGet](https://img.shields.io/nuget/v/Noglobe.Client)](https://www.nuget.org/packages/Noglobe.Client)
[![Licence](https://img.shields.io/badge/licence-Apache--2.0-blue)](https://github.com/noglobeio/noglobe-csharp/blob/main/LICENSE)

[noglobe](https://noglobe.io) is open-source object storage for your own servers, with an
S3-compatible API and a web console. With this library an application stores files, gives
people links to them that end by themselves, and administers the storage.

```sh
dotnet add package Noglobe.Client
```

.NET 8 or newer, no dependencies, and a noglobe server of version 0.5 or newer
([start one](https://noglobe.io/docs/quick-start.html)).

## Send a file to a customer

This program stores a statement for 90 days and prints a link that works for 30:

<!-- start, key: store read list delete -->
```csharp
using Noglobe;

var storage = new NoglobeClient(new NoglobeOptions
{
    Endpoint = "https://files.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
});

await storage.UploadFileAsync("statements", "2026/12/customer-1842.pdf", "statement.pdf",
    new() { ExpiresIn = TimeSpan.FromDays(90) });

var link = storage.CreateLink("statements", "2026/12/customer-1842.pdf", TimeSpan.FromDays(30),
    downloadAs: "Statement December 2026.pdf");
Console.WriteLine(link); // Put it into the mail. It opens without an account or a password.
```

`statements` is the bucket, a container for files. `2026/12/customer-1842.pdf` is the key, the name of
the file in it. Files are private: the link opens only this one file, as often as the customer
likes. Whoever has the link can open it, and can read the key of the file in it. So send it only to
the customer, and put no personal data into keys.

The whole case with ASP.NET Core, a background job and mails:
[Send a file to a customer](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Send-a-file-to-a-customer.md).

## The access key

In the console open **Buckets**, make the bucket `statements` and choose **Connect an application**. This
makes a key that works only for this bucket. Its policy is:

```json
{ "Version": "2012-10-17",
  "Statement": [{ "Effect": "Allow", "Action": ["s3:PutObject", "s3:AbortMultipartUpload", "s3:GetObject"], "Resource": "arn:aws:s3:::statements/*" }] }
```

Choose *List all files* and *Delete files* too if the application does that. Give the key to the program in
the environment variables `NOGLOBE_ACCESS_KEY` and `NOGLOBE_SECRET_KEY`. Step by step:
[Getting started](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Getting-started.md).

## Files

Write these lines behind the program above to try them:

```csharp
// Store text, bytes or a stream; keep a file that is there
await storage.UploadAsync("statements", "notes/today.txt", "Hello", new() { Overwrite = false });

// Read
using var reader = new StreamReader(await storage.DownloadAsync("statements", "notes/today.txt"));
Console.WriteLine(await reader.ReadToEndAsync());
await storage.DownloadFileAsync("statements", "2026/12/customer-1842.pdf", "copy.pdf");

// Ask
var info = await storage.GetInfoAsync("statements", "2026/12/customer-1842.pdf");
Console.WriteLine($"{info.Size} bytes, deleted on {info.ExpiresAt:yyyy-MM-dd}");

await foreach (var file in storage.ListAsync("statements", "2026/12/"))
{
    Console.WriteLine(file.Key);
}

// Delete
if (await storage.ExistsAsync("statements", "notes/today.txt"))
{
    await storage.DeleteAsync("statements", "notes/today.txt");
}
```

All methods of `NoglobeClient`:

| Method | Does |
|---|---|
| `UploadAsync(bucket, key, data, options)` | stores a string, bytes or a `Stream` |
| `UploadFileAsync(bucket, key, path, options)` | stores a file |
| `DownloadAsync(bucket, key)` | the content as a `Stream` |
| `DownloadFileAsync(bucket, key, path)` | into a file, which appears only when it is complete |
| `GetInfoAsync(bucket, key)` | size, type, times, metadata |
| `ExistsAsync(bucket, key)` | true or false |
| `ListAsync(bucket, prefix)` | every file whose key begins with the prefix, as `IAsyncEnumerable` |
| `DeleteAsync(bucket, key)` | also succeeds if there is nothing |
| `CreateLink(bucket, key, expiresIn, downloadAs)` | a link to open the file, up to 366 days |
| `CreateUploadLink(bucket, key, expiresIn)` | a link to store the file with `PUT`, up to 7 days |

The options of an upload are `ContentType`, `Metadata`, `ExpiresIn`, `Overwrite` and `Size`. Methods that end with
`Async` take a `CancellationToken`. One upload is at most 5 GiB. Everything about them: [Files](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Files.md).

## Links

```csharp
// The browser shows the file, for five minutes
Console.WriteLine(storage.CreateLink("statements", "2026/12/customer-1842.pdf", TimeSpan.FromMinutes(5)));

// Somebody else stores a file: with PUT, for ten minutes
var address = storage.CreateUploadLink("statements", "incoming/letter.pdf", TimeSpan.FromMinutes(10));
using var http = new HttpClient();
using var answer = await http.PutAsync(address, new ByteArrayContent([1, 2, 3]));
answer.EnsureSuccessStatusCode();
```

Links are calculated without asking the server. They stop working at their end, when the file is deleted, or when the
access key is disabled. If people reach the server under another address than the program, set `PublicEndpoint`.
Uploads directly from a browser: [Links](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Links.md).

## Administration

`NoglobeAdmin` makes buckets, users, keys and policies. It needs a key of its own whose policy names what it may do:

<!-- program, key: admin -->
```csharp
using Noglobe;

var admin = new NoglobeAdmin(new NoglobeOptions
{
    Endpoint = "https://console.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
});

await admin.CreateBucketAsync("statements-2027");
await admin.CreateUserAsync("statement-mailer", policies: ["ReadWrite"]);
var key = await admin.CreateAccessKeyAsync("statement-mailer", description: "statement mailer", expiresInDays: 365, policy: """
    { "Version": "2012-10-17",
      "Statement": [{ "Effect": "Allow", "Action": ["s3:PutObject", "s3:GetObject"], "Resource": "arn:aws:s3:::statements-2027/*" }] }
    """);
Console.WriteLine(key.AccessKeyId); // key.SecretKey is given only now
```

The policy for such a key, common tasks, and a table of all calls: [Administration](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Administration.md).

## Errors

| Exception | Means |
|---|---|
| `NoglobeException` | the server refused it. `Code` says why, such as `NoSuchKey`, `AccessDenied` or `PreconditionFailed`; also `Status`, `Message`, and `RequestId` for the log of the server |
| `HttpRequestException`, `TimeoutException`, `IOException` | no connection, or it broke |
| `ArgumentException` | the call cannot be right |

Broken connections and overloaded servers are tried again, up to three times, if that does no harm.
All codes and what to do: [Errors and retries](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Errors-and-retries.md).

## Configuration

- **One object for the whole program.** Many threads can use it, and there is nothing to close. In ASP.NET Core
  register it as a singleton.
- **`Region`** is `us-east-1` unless the server has another one.
- **Certificates of your own authority** work if the system trusts it, or with an `HttpClient` of your own.
- **A proxy, `IHttpClientFactory`, tests without a server:** also with an `HttpClient` of your own.

Examples for all of this: [Configuration](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Configuration.md).

## Versions

Version 0.5 of the library needs noglobe 0.5. It is built for .NET 8; its tests and the examples in the documentation ran with
.NET 11 on macOS against noglobe 0.5.0. The API may still change until noglobe 1.0.

## Documentation

- [Overview](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Home.md)
- [Getting started](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Getting-started.md)
- [Send a file to a customer](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Send-a-file-to-a-customer.md)
- [Files](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Files.md)
- [Links](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Links.md)
- [Administration](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Administration.md)
- [Errors and retries](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Errors-and-retries.md)
- [Configuration](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Configuration.md)
- [Upgrading from 0.4](https://github.com/noglobeio/noglobe-csharp/blob/main/docs/wiki/Upgrading-from-0.4.md)
- [Documentation of the server](https://noglobe.io/docs/)

## Contributing

The code is written in the [noglobe repository](https://github.com/noglobeio/noglobe), folder `clients/csharp`.
Please open issues and pull requests there. The tests start a server of their own:

```sh
node clients/test-server.mjs -- dotnet run --project clients/csharp/test
node clients/test-server.mjs -- node clients/csharp/test/docs.mjs   # the examples in the documentation
```

## Licence

[Apache-2.0](https://github.com/noglobeio/noglobe-csharp/blob/main/LICENSE)
