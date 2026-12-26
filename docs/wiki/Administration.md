# Administration

`NoglobeAdmin` does from a program what people do in the console: make buckets, users and access keys,
write policies, look after the cluster. An application that only stores files does not need it.

## The key

This class needs an access key of its own. Make it in the console:

1. Sign in with two-factor authentication, as somebody who has the rights that the key shall get.
2. Under **My access keys** press **Create access key** and choose the type **Service account**.
3. Write into **Session policy** exactly what the program may do. This policy is enough for the examples on this page:

```json
{
  "Version": "2012-10-17",
  "Statement": [
    {
      "Effect": "Allow",
      "Action": [
        "s3:CreateBucket", "s3:PutBucketVersioning", "s3:ListAllMyBuckets", "s3:ListBucket", "s3:DeleteObject",
        "s3:GetLifecycleConfiguration", "s3:PutLifecycleConfiguration", "s3:PutBucketCors",
        "iam:CreateUser", "iam:GetUser", "iam:ListUsers", "iam:AttachUserPolicy",
        "iam:CreatePolicy", "iam:SimulatePolicy",
        "iam:CreateServiceAccount", "iam:UpdateAccessKey",
        "admin:ServerInfo"
      ],
      "Resource": "*"
    }
  ]
}
```

Such a key works without a second factor, so keep it like the password of an administrator, let it end after some
time, and never give it to the application that stores files.

- Rights that begin with `iam:` and `admin:` must be named. A key that allows `*` administers nothing.
- The key can do only what its owner may do **and** its policy allows.
- It cannot change the user it belongs to, and cannot give others administrative rights that it lacks.

More: [Users and policies](https://noglobe.io/docs/users-and-policies.html).

## The first lines

The address is the one of the console. On a single server it is the same as for files.
**Begin a program with these lines; each example on this page then runs behind them:**

<!-- start, key: admin -->
```csharp
using System.Text.Json;
using Noglobe;

var admin = new NoglobeAdmin(new NoglobeOptions
{
    Endpoint = "https://console.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
});
```

In every method the names of what you mean come first, then what is needed; the rest is optional and set by name, such as
`versioning: true`. The last argument is a `CancellationToken`. Times are Unix seconds:
`DateTimeOffset.FromUnixTimeSeconds(...)` makes a date of them.

## Common tasks

### Make a bucket

```csharp
await admin.CreateBucketAsync("statements-2027", versioning: true);

foreach (var bucket in (await admin.ListBucketsAsync()).Buckets)
{
    Console.WriteLine($"{bucket.Name}: {bucket.Objects} files, {bucket.Bytes} bytes");
}
```

With `versioning` the bucket keeps the old file when a new one gets the same key. If the bucket exists already, the code is
`BucketAlreadyOwnedByYou`. A program that may run twice can ignore that:

```csharp
try
{
    await admin.CreateBucketAsync("statements");
}
catch (NoglobeException e) when (e.Code == "BucketAlreadyOwnedByYou")
{
    Console.WriteLine("The bucket is there.");
}
```

```text
The bucket is there.
```

### Add a user

```csharp
await admin.CreateUserAsync("anna", password: "a long password for the start", policies: ["ReadOnly"]);

var anna = await admin.GetUserAsync("anna");
Console.WriteLine($"{anna.Name}: {string.Join(", ", anna.Policies)}, {anna.Status}");
```

```text
anna: ReadOnly, active
```

Without a password a user cannot sign in to the console, but can have access keys. That is right for
applications. The [policies that every server has](https://noglobe.io/docs/users-and-policies.html#built-in-policies)
are `ReadOnly`, `ReadWrite`, `WriteOnly` and some for administrators.

### A key for an application

Make a user for the application, and a key that can do less than the user:

```csharp
await admin.CreateUserAsync("statement-mailer", policies: ["ReadWrite"]);

var key = await admin.CreateAccessKeyAsync("statement-mailer", description: "statement mailer", expiresInDays: 365, policy: """
    {
      "Version": "2012-10-17",
      "Statement": [
        { "Effect": "Allow", "Action": ["s3:PutObject", "s3:GetObject"], "Resource": "arn:aws:s3:::statements/*" },
        { "Effect": "Allow", "Action": "s3:ListBucket", "Resource": "arn:aws:s3:::statements" }
      ]
    }
    """);
Console.WriteLine($"Access key {key.AccessKeyId}");
// key.SecretKey is given only now. Put it where the application finds it, not into a log.

await admin.SetAccessKeyStatusAsync(key.AccessKeyId, "inactive"); // and "active" again
```

```text
Access key …
```

Without `policy` the key may do what its user may do with files; to make such a key, the action is
`iam:CreateAccessKey` and not `iam:CreateServiceAccount`. A key that is inactive, deleted or has ended
stops working at once, and with it all links that were made with it.

### Write a policy

A policy with a name can be given to many users and groups:

```csharp
var document = """
    {
      "Version": "2012-10-17",
      "Statement": [{ "Effect": "Allow", "Action": "s3:GetObject", "Resource": "arn:aws:s3:::statements/*" }]
    }
    """;
var check = await admin.ValidatePolicyAsync(document);
if (!check.Valid)
{
    throw new InvalidOperationException($"{check.Path}: {check.Message}");
}

await admin.SetPolicyAsync("read-statements", document);
await admin.CreateUserAsync("reports");
await admin.AttachUserPolicyAsync("reports", "read-statements");

var answer = await admin.SimulatePolicyAsync("reports", "s3:GetObject", "arn:aws:s3:::statements/2026/12/customer-1842.pdf");
Console.WriteLine(answer.Allowed);
```

```text
True
```

`SetPolicyAsync` makes the policy or replaces it. `SimulatePolicyAsync` asks whether a user may do something, without doing it.

### Delete old files automatically

This deletes what is under `incoming/` after 7 days. The server does it; no program has to run.

```csharp
await admin.SetBucketLifecycleAsync("statements",
[
    new() { Id = "old-uploads", Enabled = true, Prefix = "incoming/", ExpireDays = 7 },
]);
```

The call replaces **all** rules of the bucket. To add one, read the others first:

```csharp
var rules = (await admin.GetBucketLifecycleAsync("statements")).Rules;
await admin.SetBucketLifecycleAsync("statements",
[
    .. rules.Where(r => r.Id != "reports"),
    new() { Id = "reports", Enabled = true, Prefix = "reports/", ExpireDays = 30 },
]);
```

If single files have an end of their own, give it at the upload: [`ExpiresIn`](Files.md#files-that-end-by-themselves).

### Delete many files

```csharp
DeleteObjectsResult result;
do
{
    result = await admin.DeleteObjectsAsync("statements", prefix: "2026/");
    Console.WriteLine($"{result.Deleted} deleted");
}
while (result.More);
```

```text
3 deleted
```

The prefix must end with `/`. One call deletes only a part of a large folder, so repeat it while `More`
is true. Instead of a prefix you can give up to 1000 `keys`.

### Sharing

`CreateShareLinkAsync` makes a link that the server remembers, as the button **Share** in the console does. So it can
be listed with `GetSharingAsync` and ended alone with `DeleteShareLinkAsync`. `SetPublicAccessAsync` makes a file or a
folder readable for everybody. For links in mails to many customers, use [`CreateLink`](Links.md) of `NoglobeClient`: it asks nobody.

### Look at the cluster

```csharp
var cluster = await admin.GetClusterAsync();
Console.WriteLine($"{cluster.Nodes.Count(n => n.Online)} of {cluster.Nodes.Count} servers online, {cluster.Disks.Count} disk");
```

```text
1 of 1 servers online, 1 disk
```

## Everything else

`RequestAsync` sends any call of the [management API](https://noglobe.io/docs/api-reference.html), also one that a newer
server has and this library does not know:

```csharp
JsonElement answer = await admin.RequestAsync(HttpMethod.Get, "/buckets");
Console.WriteLine(answer.GetProperty("buckets").GetArrayLength());

await admin.RequestAsync(HttpMethod.Post, "/buckets", new { name = "statements-2028" });
```

```text
1
```

- The path is the one of the API reference. Encode names in it with `Uri.EscapeDataString`.
- `body` becomes JSON. `query` is a dictionary; its values are encoded for you.
- If the answer is empty, its `ValueKind` is `Undefined`.

Some methods in the table also give a `JsonElement`: their answers have no type of their own yet.

## All calls

**Buckets**

| Method | Does |
|---|---|
| `ListBucketsAsync` | all buckets that the key may see, with their size |
| `CreateBucketAsync` | make a bucket, optionally with versioning, object lock or encryption |
| `GetBucketAsync` | details of a bucket |
| `DeleteBucketAsync` | delete an empty bucket |
| `GetBucketPolicyAsync`, `SetBucketPolicyAsync`, `DeleteBucketPolicyAsync` | the policy of a bucket |
| `SetBucketVersioningAsync` | keep old versions, or stop that |
| `SetBucketEncryptionAsync` | encrypt new files on the disks |
| `SetBucketObjectLockAsync` | protect files from being deleted for some time; cannot be turned off again |
| `GetBucketLifecycleAsync`, `SetBucketLifecycleAsync` | rules that delete old files |
| `SetBucketTagsAsync` | tags of a bucket |
| `SetBucketCorsAsync` | which web pages may use the bucket |

**Files and sharing**

| Method | Does |
|---|---|
| `DeleteObjectsAsync` | delete many files |
| `SetObjectTagsAsync` | tags of a file |
| `ListObjectVersionsAsync`, `ChangeObjectVersionAsync` | versions of a file; restore or delete one |
| `ListDeletedObjectsAsync`, `RestoreDeletedObjectAsync` | deleted files in a bucket with versions |
| `ListUnfinishedUploadsAsync`, `AbortUploadAsync` | uploads in parts that were never completed |
| `GetSharingAsync` | what is shared or public in a bucket |
| `CreateShareLinkAsync`, `DeleteShareLinkAsync` | links that the server remembers |
| `SetPublicAccessAsync` | make a file or folder public, or private again |

**Notifications and copies on other servers**

| Method | Does |
|---|---|
| `ListTargetsAsync`, `CreateTargetAsync`, `UpdateTargetAsync`, `DeleteTargetAsync` | other servers that noglobe sends something to |
| `TestTargetAsync` | whether one can be reached |
| `GetBucketNotificationsAsync`, `SetBucketNotificationsAsync` | tell a web hook about new or deleted files |
| `GetBucketReplicationAsync`, `SetBucketReplicationAsync` | copy files to another server |
| `SyncBucketReplicationAsync` | send now what the other server lacks |

**Users, groups and keys**

| Method | Does |
|---|---|
| `ListUsersAsync`, `GetUserAsync`, `CreateUserAsync`, `DeleteUserAsync` | users |
| `SetUserStatusAsync` | `active` or `disabled` |
| `SetUserPasswordAsync`, `ResetUserMfaAsync` | a new password; remove the second factor |
| `AttachUserPolicyAsync`, `DetachUserPolicyAsync` | policies of a user |
| `ListGroupsAsync`, `GetGroupAsync`, `CreateGroupAsync`, `DeleteGroupAsync` | groups |
| `AddGroupMemberAsync`, `RemoveGroupMemberAsync` | members of a group |
| `AttachGroupPolicyAsync`, `DetachGroupPolicyAsync` | policies of a group |
| `CreateAccessKeyAsync`, `DeleteAccessKeyAsync` | access keys |
| `SetAccessKeyStatusAsync` | `active` or `inactive` |
| `ListUserAccessKeysAsync`, `ListAccessKeysAsync` | keys of a user, keys of everybody |
| `ListUserSessionsAsync`, `ListSessionsAsync`, `DeleteSessionAsync` | who is signed in to the console |

**Policies and single sign-on**

| Method | Does |
|---|---|
| `ListPoliciesAsync`, `GetPolicyAsync`, `SetPolicyAsync`, `DeletePolicyAsync` | policies with a name |
| `ValidatePolicyAsync` | whether a policy is correct |
| `SimulatePolicyAsync` | whether a user may do something |
| `GetPolicyCatalogueAsync` | all actions and conditions |
| `ListIdentityProvidersAsync`, `GetIdentityProviderAsync`, `CreateIdentityProviderAsync`, `UpdateIdentityProviderAsync`, `DeleteIdentityProviderAsync` | servers for single sign-on |
| `TestIdentityProviderAsync` | whether one can be reached |

**Server and cluster**

| Method | Does |
|---|---|
| `GetSystemInfoAsync` | version and disks of the server that answers |
| `GetClusterAsync` | nodes, disks, repairs |
| `GetSecurityOverviewAsync` | what the security center of the console shows |
| `StartDiskCheckAsync` | check all stored data now |
| `SetRebalancingAsync` | start or stop moving data to new disks |
| `DeclareDiskLostAsync`, `RemoveNodeAsync` | give up a disk or a node that will not come back |
| `RequestAsync` | [any other call](#everything-else) |

The arguments, and the fields of the answers, are described in your editor and in the
[API reference](https://noglobe.io/docs/api-reference.html).
