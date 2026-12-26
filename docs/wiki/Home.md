# noglobe for C# and .NET

[noglobe](https://noglobe.io) stores files on your own servers. An application puts a file in, and
later gets it back or gives somebody a link to it. The files are in *buckets*: a bucket is a
container with a name and with its own rules. In a bucket each file has a *key*, which is its name
and may contain slashes, such as `2026/12/customer-1842.pdf`.

This library is for .NET programs. It has two classes:

| Class | For |
|---|---|
| `NoglobeClient` | files: store, read, list, delete, and links that end by themselves |
| `NoglobeAdmin` | administration: buckets, users, access keys, policies, the cluster |

Most applications need only `NoglobeClient`.

## What it needs

- .NET 8 or newer. The library has no dependencies.
- A noglobe server of version 0.5 or newer. [Start one](https://noglobe.io/docs/quick-start.html) to try it.
- An *access key*: a name and a secret for one application. There is no login with a password.

## The shortest useful program

It stores a text for an hour and prints a link that works for ten minutes:

<!-- program, key: store read -->
```csharp
using Noglobe;

var storage = new NoglobeClient(new NoglobeOptions
{
    Endpoint = "https://files.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
});

await storage.UploadAsync("statements", "hello.txt", "Hello!", new() { ExpiresIn = TimeSpan.FromHours(1) });
Console.WriteLine(storage.CreateLink("statements", "hello.txt", TimeSpan.FromMinutes(10)));
```

[Getting started](Getting-started.md) shows where the key comes from and what to do if it does not work.

## Pages

- [Getting started](Getting-started.md): install the library, make a key, run the first program
- [Send a file to a customer](Send-a-file-to-a-customer.md): the whole case with ASP.NET Core
- [Files](Files.md): every method for files, with its options and errors
- [Links](Links.md): links to download and to upload, also directly from a browser
- [Administration](Administration.md): buckets, users, keys, policies, and a table of all calls
- [Errors and retries](Errors-and-retries.md): what can go wrong and what to do about it
- [Configuration](Configuration.md): options, certificates, proxies, threads, tests of your application
- [Upgrading from 0.4](Upgrading-from-0.4.md): the new names

About the server: [documentation of noglobe](https://noglobe.io/docs/).
