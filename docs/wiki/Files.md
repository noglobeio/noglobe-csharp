# Files

Every method of `NoglobeClient` for files. The examples use the bucket `statements`.
**Begin a program with these lines; each example on this page then runs behind them:**

<!-- start, key: store read list delete -->
```csharp
using System.Text;
using Noglobe;

var storage = new NoglobeClient(new NoglobeOptions
{
    Endpoint = "https://files.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
});
```

| Method | Does | Right of the key |
|---|---|---|
| [`UploadAsync`](#upload) | stores text, bytes or a stream | Store files |
| [`UploadFileAsync`](#upload-a-file) | stores a file | Store files |
| [`DownloadAsync`](#download) | gives the content as a stream | Read files |
| [`DownloadFileAsync`](#download-into-a-file) | stores the content in a file | Read files |
| [`GetInfoAsync`](#information-about-a-file) | size, type, times, notes | Read files |
| [`ExistsAsync`](#does-a-file-exist) | true or false | Read files, List all files |
| [`ListAsync`](#list-files) | every file, or those that begin with a prefix | List all files |
| [`DeleteAsync`](#delete) | deletes a file | Delete files |

The rights are the ones you choose under **Connect an application** in the console.

All methods take a `CancellationToken` as the last argument. All of them can throw a `NoglobeException` if the
server refuses the request, and an `HttpRequestException` or a `TimeoutException` if it cannot be
reached; see [Errors and retries](Errors-and-retries.md). Below are only the errors that are special for a method.

## Names

A *key* is the name of a file in a bucket: up to 1024 bytes of any characters, also spaces, `ü` or `?`.
Slashes are part of the name; the console shows them as folders. A key must not be empty and must not have
`.` or `..` between slashes. Such keys, and names that no bucket can have, are an `ArgumentException`.

Keys are visible in links and in logs. Do not put names of people or account numbers into them.

## Upload

```text
Task<UploadResult> UploadAsync(string bucket, string key, string data, UploadOptions? options = null, CancellationToken cancel = default)
Task<UploadResult> UploadAsync(string bucket, string key, byte[] data, UploadOptions? options = null, CancellationToken cancel = default)
Task<UploadResult> UploadAsync(string bucket, string key, Stream data, UploadOptions? options = null, CancellationToken cancel = default)
```

Text is stored as UTF-8. A file with the same key is replaced, unless you say [`Overwrite = false`](#do-not-overwrite).
Nobody ever sees half of a new file: until the upload is complete, the old one stays.

```csharp
await storage.UploadAsync("statements", "notes/today.txt", "Text");

byte[] pdf = Encoding.UTF8.GetBytes("%PDF-1.7 ...");
var stored = await storage.UploadAsync("statements", "2026/12/customer-1842.pdf", pdf);
Console.WriteLine(stored.ETag);
```

`UploadResult` has:

| Property | |
|---|---|
| `ETag` | the fingerprint of the content, in quotes. If it is the same later, the content is the same |
| `VersionId` | the version, if the bucket keeps versions, otherwise `null` |
| `ExpiresAt` | when the server deletes the file, or `null` |

The options are properties of `UploadOptions`; `new() { ... }` is enough:

| Option | |
|---|---|
| `ContentType` | [the type](#content-type), such as `application/pdf` |
| `ExpiresIn` | [the server deletes the file](#files-that-end-by-themselves) after this time |
| `Metadata` | [notes](#metadata) about the file |
| `Overwrite` | `false`: [keep a file that is there](#do-not-overwrite) |
| `Size` | the number of bytes, only for [a stream that cannot seek](#upload-a-stream) |

One upload is at most 5 GiB. For larger files use
[any S3 SDK](https://noglobe.io/docs/clients.html#any-s3-client), which sends them in parts.

### Upload a file

```csharp
await storage.UploadFileAsync("statements", "2026/12/customer-1842.pdf", "statement.pdf");
```

The options and the result are those of `UploadAsync`. The file is read twice, for the checksum and to
send it, and is never as a whole in memory. If there is no such file, it is a `FileNotFoundException`.

### Upload a stream

A stream is sent from its position to its end, and stays open. Most streams in memory or from a file
can *seek*, which means that they know their length:

```csharp
using var data = new MemoryStream(Encoding.UTF8.GetBytes("a;b\n1;2\n"));
await storage.UploadAsync("statements", "export.csv", data);
```

A stream from the network cannot. It needs `Size`. This copies a file from another address without
holding it in memory:

```csharp
using var http = new HttpClient();
var source = storage.CreateLink("statements", "2026/12/customer-1842.pdf", TimeSpan.FromMinutes(5));

using var answer = await http.GetAsync(source, HttpCompletionOption.ResponseHeadersRead);
answer.EnsureSuccessStatusCode();
using var content = await answer.Content.ReadAsStreamAsync();
await storage.UploadAsync("statements", "copy.pdf", content, new() { Size = answer.Content.Headers.ContentLength });
```

If the stream is longer or shorter than `Size`, it is an `ArgumentException`, and nothing is stored. A
stream that cannot seek is sent only once: after a broken connection the library cannot repeat it, so you
get the error and can start again.

### Content type

The type tells a browser what to do with a file. If you do not give it, it comes from the ending of the
key: `pdf`, `txt`, `csv`, `html`, `json`, `xml`, `zip`, `png`, `jpg`, `jpeg`, `gif`, `webp`, `svg`,
`mp4`, `mp3`, `docx` and `xlsx`. Everything else is `application/octet-stream`, which browsers save instead of showing it.

```csharp
await storage.UploadAsync("statements", "report", "<h1>Report</h1>", new() { ContentType = "text/html; charset=utf-8" });
```

### Metadata

Notes that are stored with the file and come back with [`GetInfoAsync`](#information-about-a-file):

```csharp
await storage.UploadAsync("statements", "2026/12/customer-1842.pdf", "%PDF-1.7 ...", new()
{
    Metadata = new Dictionary<string, string> { ["Department"] = "billing", ["Run"] = "2026-12-31" },
});
var info = await storage.GetInfoAsync("statements", "2026/12/customer-1842.pdf");
Console.WriteLine(info.Metadata["department"]);
```

```text
billing
```

Names are letters, digits and `-`; they come back in lower case and are found in any case. Values are
plain ASCII text. Anything else is an `ArgumentException`. All together may be 2 KiB, otherwise the
error is `MetadataTooLarge`. Whoever opens a link to the file can see the notes.

### Files that end by themselves

```csharp
var stored = await storage.UploadAsync("statements", "2026/12/customer-1842.pdf", "%PDF-1.7 ...",
    new() { ExpiresIn = TimeSpan.FromDays(90) });
Console.WriteLine(stored.ExpiresAt?.ToString("yyyy-MM-dd"));
```

```text
2027-03-26
```

After this time nobody can read the file, and the server deletes it. The time is 60 seconds to 3650
days; otherwise it is an `ArgumentOutOfRangeException`. A new upload with the same key has its own end, or none.
To delete everything under a prefix after some days, a
[lifecycle rule](Administration.md#delete-old-files-automatically) is simpler.

### Do not overwrite

```csharp
try
{
    await storage.UploadAsync("statements", "2026/12/customer-1842.pdf", "%PDF-1.7 ...", new() { Overwrite = false });
}
catch (NoglobeException e) when (e.Code == "PreconditionFailed")
{
    Console.WriteLine("There is a file already. It was not changed.");
}
```

```text
There is a file already. It was not changed.
```

The server decides this, so it also works if two programs upload at the same moment: one of them wins.
Such an upload is not repeated after a broken connection, because the library cannot know whether
the first one arrived. If you try again and get `PreconditionFailed`, it may be your own file.

## Download

```text
Task<Stream> DownloadAsync(string bucket, string key, CancellationToken cancel = default)
```

You get a stream and read the content while it arrives. Dispose it when you are done.

```csharp
using var stream = await storage.DownloadAsync("statements", "2026/12/customer-1842.pdf");
using var reader = new StreamReader(stream);
Console.WriteLine(await reader.ReadToEndAsync());
```

If there is no such file, the code is `NoSuchKey` (or `AccessDenied`, if the key may not list files). If
the connection breaks while you read, reading throws an `IOException`: the stream never just ends early.

### Download into a file

```csharp
await storage.DownloadFileAsync("statements", "2026/12/customer-1842.pdf", "copy.pdf");
Console.WriteLine(new FileInfo("copy.pdf").Length);
```

The file appears only when all of it has arrived. Until then the content is in a file next to it that
ends with `.part`; if something fails, that is deleted, and a file that was there before stays as it was.
The folder must exist.

## Information about a file

```csharp
var info = await storage.GetInfoAsync("statements", "2026/12/customer-1842.pdf");
Console.WriteLine($"{info.Size} bytes, {info.ContentType}, stored {info.LastModified:yyyy-MM-dd}");
```

```text
34 bytes, application/pdf, stored 2026-12-31
```

`ObjectInfo` has `Size`, `ContentType`, `ETag`, `LastModified`, `VersionId`, `ExpiresAt` and
`Metadata`. The content is not sent. If there is no such file, the status is 404 and the code `NotFound`.

## Does a file exist?

```csharp
Console.WriteLine(await storage.ExistsAsync("statements", "2026/12/customer-1842.pdf"));
Console.WriteLine(await storage.ExistsAsync("statements", "2026/12/customer-1.pdf"));
```

```text
True
False
```

`false` means that the server said "not found", also if the bucket does not exist. Every other failure is an
exception. **The key needs the right to list files.** Without it the server does not say whether a file
exists, and you get `AccessDenied` instead of `false`.

You rarely have to ask before you read or upload: do it, and handle `NoSuchKey` or use `Overwrite = false`.
Between a question and the next step another program can change the answer.

## List files

```text
IAsyncEnumerable<ListedObject> ListAsync(string bucket, string prefix = "", CancellationToken cancel = default)
```

```csharp
await foreach (var file in storage.ListAsync("statements", "2026/12/"))
{
    Console.WriteLine($"{file.Key} {file.Size}");
}
```

```text
2026/12/customer-1842.pdf 34
2026/12/customer-1843.pdf 34
```

The files come in the order of their keys. The library asks the server for 1000 at a time, when you need them, so a
bucket with a million files needs little memory. If you leave the loop with `break`, it asks no more.
`ListedObject` has `Key`, `Size`, `ETag` and `LastModified`; for more, ask `GetInfoAsync`.

A prefix is only the beginning of the key: `2026/1` also finds `2026/11/...` and `2026/12/...`.

## Delete

```csharp
await storage.DeleteAsync("statements", "2026/12/customer-1842.pdf");
```

This also succeeds if there is no such file. Links to the file stop working at once. In a bucket that keeps
versions the older versions stay. To delete everything under a prefix:

```csharp
await foreach (var file in storage.ListAsync("statements", "2026/11/"))
{
    await storage.DeleteAsync("statements", file.Key);
    Console.WriteLine($"{file.Key} deleted");
}
```

```text
2026/11/customer-1842.pdf deleted
```

For very many files, [`DeleteObjectsAsync`](Administration.md#delete-many-files) of `NoglobeAdmin` is faster.

## Cancel

```csharp
using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(2));
await storage.UploadFileAsync("statements", "2026/12/customer-1842.pdf", "statement.pdf", cancel: limit.Token);
```

When the token is cancelled, you get an `OperationCanceledException`. In ASP.NET Core pass on the
`CancellationToken` of the request: the work stops when the visitor leaves.
