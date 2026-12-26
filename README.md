# noglobe client for C# and .NET

[noglobe](https://noglobe.io) is open-source object storage for your own servers, with an
S3-compatible API and a web console. This library is for its management API: buckets,
users, access keys, policies, sharing, replication, the cluster. It covers everything the
console can do.

## Install

.NET 8 or newer. No dependencies. The library is not on NuGet yet: clone this repository
and refer to the project,

```sh
git clone https://github.com/noglobeio/noglobe-csharp
dotnet add reference noglobe-csharp/src/Noglobe.csproj
```

or make a package for your own feed with `dotnet pack src`.

## Example

```csharp
using Amazon.S3;
using Noglobe;

using var c = new NoglobeClient("https://storage.example.com");
await c.LoginAsync("admin", password, totpSecret: totpSecret);

await c.CreateBucketAsync("photos", versioning: true);
await c.CreateUserAsync("website", policies: ["ReadOnly"]);
var key = await c.CreateKeyAsync("website", description: "web server");

var s = c.S3Settings(key);
var s3 = new AmazonS3Client(s.AccessKeyId, s.SecretAccessKey, new AmazonS3Config
{
    ServiceURL = s.Endpoint,
    AuthenticationRegion = s.Region,
    ForcePathStyle = true,
});

await c.LogoutAsync();
```

Applications that store objects should use the AWS SDK (`AWSSDK.S3`); `S3Settings()`
returns what it needs.

## Share a file

```csharp
// Works for a week, for whoever has the address, and saves the file.
var link = await c.CreateLinkAsync("photos", "holiday.jpg", seconds: 7 * 86400, download: true);
Console.WriteLine("https://storage.example.com" + link.Address);

// Readable for everybody until it is made private again.
await c.SetPublicAsync("photos", "logo.svg", @public: true);
```

## Good to know

- Every call of the console API has a method. What a call requires comes first, the rest is
  set by name. Every method takes a `CancellationToken`.
- A refusal is a `NoglobeException` with `Status` and a stable `Code` such as
  `AccessDenied`.
- `PutObjectAsync` takes a stream of known length, such as a file, and leaves it open.
  Dispose the stream that `GetObjectAsync` returns.
- There is no time limit for a call, because uploads can be long; use the
  `CancellationToken`. For another certificate authority or a proxy, pass a
  `SocketsHttpHandler` to the constructor.

Types and calls are generated in the noglobe repository (`node clients/generate.mjs`).
Tests against a fresh server: `NOGLOBE_TEST_ADDRESS=... NOGLOBE_TEST_PASSWORD=... dotnet run --project test`

## More

- [Using noglobe from applications](https://noglobe.io/docs/clients.html)
- [The management API](https://noglobe.io/docs/console-api.html) and
  [all of its calls](https://noglobe.io/docs/api-reference.html)
- [Start a server](https://noglobe.io/docs/quick-start.html) to try it

The version of the library follows its own count; it works with noglobe 0.4. The API may
still change until noglobe 1.0.

## Licence

[Apache-2.0](LICENSE). The code is written in the
[noglobe repository](https://github.com/noglobeio/noglobe/tree/main/clients); please open
issues and pull requests there.
