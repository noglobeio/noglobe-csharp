# Errors and retries

There are three kinds of failures:

| Exception | Means | What to do |
|---|---|---|
| `ArgumentException`, also `ArgumentOutOfRangeException` | the call cannot be right, such as an empty key; mostly found before anything is sent | correct the program |
| `NoglobeException` | the server was reached and said no | look at `Code`, see below |
| `HttpRequestException`, `TimeoutException`, `IOException` | no connection, or it broke | try again later |

`IOException` comes while the content of a download is read, and if a local file cannot be read or written.
If your `CancellationToken` ends the call, it is an `OperationCanceledException`.

<!-- program, key: store read list -->
```csharp
using Noglobe;

var storage = new NoglobeClient(new NoglobeOptions
{
    Endpoint = "https://files.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
});

try
{
    using var stream = await storage.DownloadAsync("statements", "2026/12/customer-1.pdf");
    using var reader = new StreamReader(stream);
    Console.WriteLine(await reader.ReadToEndAsync());
}
catch (NoglobeException e) when (e.Code == "NoSuchKey")
{
    Console.WriteLine("There is no such statement.");
}
catch (NoglobeException e)
{
    Console.WriteLine($"The storage refused it: {e.Status} {e.Code} {e.Message}, request {e.RequestId}");
}
catch (Exception e) when (e is HttpRequestException or TimeoutException or IOException)
{
    Console.WriteLine($"The storage cannot be reached: {e.Message}");
}
```

```text
There is no such statement.
```

## NoglobeException

| Property | |
|---|---|
| `Code` | what went wrong, in one word. It stays the same between versions: decide with it |
| `Status` | the HTTP status, such as 404 |
| `Message` | the same for people. It may change |
| `RequestId` | the number of the request in the log of the server. Empty for calls of `NoglobeAdmin` |

`ToString()` contains all of them, so a usual log entry with the exception is enough. It never contains the secret key.

## Codes

| Code | Status | Cause | Remedy |
|---|---|---|---|
| `AccessDenied` | 403 | the key may not do this; or it may not list files and the file does not exist | check the policy of the key, the bucket and the file name |
| `InvalidAccessKeyId` | 403 | there is no such access key | is it complete, and of this server? |
| `SignatureDoesNotMatch` | 403 | the secret key is wrong; or a proxy changed the request | compare the secret. A proxy must pass on the address and the `Host` header as they came |
| `RequestTimeTooSkewed` | 403 | the clocks differ by more than 15 minutes | set the clock |
| `ExpiredToken` | 400 | the access key has ended | make a new one |
| `AuthorizationHeaderMalformed` | 400 | mostly: the server has another region | set `Region` |
| `NoSuchBucket` | 404 | there is no such bucket | check the name |
| `NoSuchKey` | 404 | there is no such file; perhaps it has ended | |
| `NotFound` | 404 | the same from `GetInfoAsync`, for bucket or file | |
| `PreconditionFailed` | 412 | `Overwrite = false`, and the file exists | go on, or choose another key |
| `KeyTooLongError` | 400 | the key has more than 1024 bytes | |
| `MetadataTooLarge` | 400 | the metadata has more than 2 KiB | |
| `EntityTooLarge` | 400 | more than 5 GiB in one upload | use an S3 SDK, which sends parts |
| `SlowDown` | 503 | the server has too much to do | it was tried three times already; wait, or send fewer files at once |
| `InsufficientStorage` | 507 | the disks of the server are full | free space |
| `InternalError` | 500 | something failed in the server | its log has more under the `RequestId` |

`GetInfoAsync` and `ExistsAsync` ask only for the head of an answer, and that has no code in it. There the library knows
only the status: 403 is always `AccessDenied`, also if the secret is wrong. `DownloadAsync` tells more.

Codes of `NoglobeAdmin`:

| Code | Status | Cause |
|---|---|---|
| `AccessDenied` | 403 | the policy of the key does not name this action. The message says which one is missing |
| `BucketAlreadyOwnedByYou`, `EntityAlreadyExists` | 409 | the bucket, or the user, group or policy, exists already |
| `BucketNotEmpty` | 409 | only an empty bucket can be deleted |
| `NoSuchEntity` | 404 | no such user, group, policy or key |
| `BadRequest` | 400 | a value is wrong. The message says which one |
| `MalformedPolicy` | 400 | the policy has a mistake. The message says where |
| `WeakPassword` | 400 | the password is not good enough. The message says why |

A code `Unknown` means that the answer did not come from noglobe, but perhaps from a proxy before it. The status then tells the most.

## What is repeated

The library tries again by itself, up to three times in all, with a pause of about 0.2 and then 0.6 seconds. It does so when no
connection was made or it broke before the answer, and after the status 500, 502, 503 and 504. But only if it does no harm:

| Repeated | Not repeated |
|---|---|
| downloads, until the content begins to arrive | a download that breaks in the middle: start it again |
| `UploadAsync` with text, bytes or a stream that can seek; `UploadFileAsync` | streams that cannot seek, because their content is gone |
| | uploads with `Overwrite = false`, because the second one would find the first |
| `GetInfoAsync`, `ExistsAsync`, `ListAsync`, `DeleteAsync` | |
| calls of `NoglobeAdmin` that only read | calls of `NoglobeAdmin` that change something |

For jobs in the background this is not enough: a server can be away for minutes. Let the job run again later, and
[make that safe](Send-a-file-to-a-customer.md#safe-to-run-twice). Do not repeat after `AccessDenied` and
other codes with a status between 400 and 499: the answer will be the same.

## Time limits

- 10 seconds to make a connection.
- 60 seconds without any data in either direction. Then it is a `TimeoutException`. A large file may take as long as it needs, as long
  as something moves.
- There is no limit for a whole call. If you want one, use a [`CancellationToken`](Files.md#cancel).

With an [`HttpClient` of your own](Configuration.md#your-own-httpclient) the first limit is the one of its handler, and
its `Timeout` counts too.
