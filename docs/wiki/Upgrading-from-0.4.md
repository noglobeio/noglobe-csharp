# Upgrading from 0.4

The library of version 0.5 is new. Version 0.4 signed in with a user name, a password and a second factor, and only did what the
console does; for files you needed the AWS SDK as well. Now a program has an access key, and the library stores files itself.

**Why there is no login any more.** A session belongs to a person. A program had to store the password and the secret of the
second factor, renew the session, and end it. An access key can do only what its policy says, can end by itself and can be
disabled without changing a password.

You need a server of version 0.5 or newer. The library 0.4 keeps working with it, so upgrade the server first and the programs
one after the other. The two versions of the library cannot be in one program.

## Step by step

1. Upgrade the server to 0.5.
2. Make an access key for each program:
   - for files: **Buckets**, the bucket, **Connect an application**, see [Getting started](Getting-started.md#1-a-bucket-and-a-key),
   - for administration: a key with a policy that names the actions, see [Administration](Administration.md#the-key).
3. Update the package: `dotnet add package Noglobe.Client`.
4. Replace the constructor, and delete `LoginAsync`, `LogoutAsync` and `Dispose` or `using`.
5. Replace the names with the tables below. The compiler finds every place.
6. Delete the password and the secret of the second factor from the settings of the program. If they belonged to a user only for
   this program, delete that user when nothing needs it any more.

Before:

```cs
using var c = new NoglobeClient("https://console.example.com");
await c.LoginAsync("admin", password, totpSecret: totpSecret);
await c.CreateBucketAsync("statements-2027", versioning: true);
await c.PutObjectAsync("statements", stream, "2026/12/customer-1842.pdf", overwrite: true);
var link = await c.CreateLinkAsync("statements", "2026/12/customer-1842.pdf", seconds: 7 * 86400, download: true);
await c.LogoutAsync();
```

After:

<!-- program, key: admin store read -->
```csharp
using Noglobe;

var options = new NoglobeOptions
{
    Endpoint = "https://files.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
};

// Administration
var admin = new NoglobeAdmin(options);
await admin.CreateBucketAsync("statements-2027", versioning: true);

// Files and links
var storage = new NoglobeClient(options);
await storage.UploadFileAsync("statements", "2026/12/customer-1842.pdf", "statement.pdf");
var link = storage.CreateLink("statements", "2026/12/customer-1842.pdf", TimeSpan.FromDays(7), downloadAs: "Statement.pdf");
```

In a real application these are two programs with two keys: the one that stores files should not be able to administer.

## What works in another way

- **Overwriting.** `PutObjectAsync` refused to replace a file unless you said `overwrite: true`. `UploadAsync` replaces it unless you say
  `Overwrite = false`. The code is now `PreconditionFailed` and not `ObjectExists`.
- **Order of the arguments.** The key comes before the content: `UploadAsync(bucket, key, data)`.
- **Links.** `CreateLink` is calculated and no longer kept on the server. It returns the whole address as text and can live up to
  366 days, but it cannot be listed or ended alone. The old kind is still there as `CreateShareLinkAsync` in `NoglobeAdmin`.
- **Uploads in parts** are gone. One upload is at most 5 GiB; for more use
  [an S3 SDK](https://noglobe.io/docs/clients.html#any-s3-client).
- **`DeleteObjectsAsync`** now returns how much it deleted, and whether you have to call it again.
- **Errors.** `NoglobeException` has a `RequestId` too, and its `Message` no longer contains the code and the status.
- **An own certificate authority or proxy.** The constructor takes an `HttpClient` and not a `SocketsHttpHandler`, see
  [Configuration](Configuration.md#your-own-httpclient).

## Old and new names

Gone, because there is no session: `LoginAsync`, `LogoutAsync`, `Totp`, `GetSessionAsync`, `ChangePasswordAsync`,
`StartMfaEnrollmentAsync`, `FinishMfaEnrollmentAsync`, `ListSignInProvidersAsync`.

**Files**, now in `NoglobeClient`

| 0.4 | 0.5 |
|---|---|
| `new NoglobeClient(address, handler)` | `new NoglobeClient(options, httpClient)` |
| `PutObjectAsync` | `UploadAsync`, `UploadFileAsync` |
| `GetObjectAsync` | `DownloadAsync`, `DownloadFileAsync`. Older versions of a file: with an S3 SDK |
| `GetObjectDetailsAsync` | `GetInfoAsync` |
| `ListObjectsAsync` | `ListAsync` |
| `CreateLinkAsync` | `CreateLink`, or `CreateShareLinkAsync` in `NoglobeAdmin` |
| `BeginUploadAsync`, `UploadPartAsync`, `CompleteUploadAsync` | `UploadAsync`, or an S3 SDK |
| `S3Settings` | no longer needed. For an S3 SDK: the same endpoint, region and key, with path-style addresses |

**Administration**, now in `NoglobeAdmin`

| 0.4 | 0.5 |
|---|---|
| `PutBucketPolicyAsync` | `SetBucketPolicyAsync` |
| `PutBucketLifecycleAsync` | `SetBucketLifecycleAsync` |
| `PutBucketTagsAsync` | `SetBucketTagsAsync` |
| `PutBucketCorsAsync` | `SetBucketCorsAsync` |
| `PutBucketNotificationsAsync` | `SetBucketNotificationsAsync` |
| `PutBucketReplicationAsync` | `SetBucketReplicationAsync` |
| `PutObjectTagsAsync` | `SetObjectTagsAsync` |
| `PutTargetAsync` | `UpdateTargetAsync` |
| `UndeleteObjectAsync` | `RestoreDeletedObjectAsync` |
| `SetPublicAsync` | `SetPublicAccessAsync` |
| `EndLinkAsync` | `DeleteShareLinkAsync` |
| `ListUploadsAsync` | `ListUnfinishedUploadsAsync` |
| `CreateKeyAsync` | `CreateAccessKeyAsync` |
| `SetKeyStatusAsync` | `SetAccessKeyStatusAsync` |
| `DeleteKeyAsync` | `DeleteAccessKeyAsync` |
| `ListUserKeysAsync` | `ListUserAccessKeysAsync` |
| `ListAllKeysAsync` | `ListAccessKeysAsync` |
| `ListAllSessionsAsync` | `ListSessionsAsync` |
| `EndSessionAsync` | `DeleteSessionAsync` |
| `PutPolicyAsync` | `SetPolicyAsync` |
| `CheckPolicyAsync` | `ValidatePolicyAsync` |
| `SimulateAsync` | `SimulatePolicyAsync` |
| `PutIdentityProviderAsync` | `UpdateIdentityProviderAsync` |
| `CheckDisksAsync` | `StartDiskCheckAsync` |
| `RebalanceAsync` | `SetRebalancingAsync` |

All other calls of 0.4 kept their names and are in `NoglobeAdmin`. The types of the answers follow the new names, for example
`ListAccessKeysResult` instead of `ListAllKeysResult`.
