# Getting started

At the end of this page a program stores a PDF and prints a link that opens it in a browser.

## 1. A bucket and a key

You need a noglobe server. If you have none, [start one](https://noglobe.io/docs/quick-start.html);
it takes a few minutes.

1. Open the console, the web page of the server, and sign in.
2. Under **Buckets**, create the bucket `statements`. It is private: nobody can read it without a key
   or a link.
3. Open the bucket and choose **Connect an application**. Give the application a name, such as
   `statement mailer`, and leave the two rights that are chosen: *Store files* and *Read files and
   create links to them*.
4. Press **Create key**. The console shows the endpoint (the address of the server), the access key
   and the secret key. The secret is shown only this once, so store it now.

This key works for this one bucket and can do nothing else.

## 2. A project

```sh
dotnet new console -n Statements
cd Statements
dotnet add package Noglobe.Client
```

Give the key to the program through the environment, not in the code. In a shell of Linux or macOS:

```sh
export NOGLOBE_ACCESS_KEY="the access key"
export NOGLOBE_SECRET_KEY="the secret key"
```

In PowerShell it is `$env:NOGLOBE_ACCESS_KEY = "the access key"`, and the same for the secret.

## 3. The program

Put any PDF into the folder of the project and call it `statement.pdf`. Replace the content of
`Program.cs`, and `https://files.example.com` by the endpoint that the console showed:

<!-- program, key: store read -->
```csharp
using Noglobe;

// 1. Who we are. This does not connect yet.
var storage = new NoglobeClient(new NoglobeOptions
{
    Endpoint = "https://files.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
});

// 2. Store the file. The server deletes it after 90 days.
var stored = await storage.UploadFileAsync("statements", "2026/12/customer-1842.pdf", "statement.pdf",
    new() { ExpiresIn = TimeSpan.FromDays(90) });
Console.WriteLine($"Stored until {stored.ExpiresAt:yyyy-MM-dd}");

// 3. Make a link to it that works for 30 days.
var link = storage.CreateLink("statements", "2026/12/customer-1842.pdf", TimeSpan.FromDays(30),
    downloadAs: "Statement December 2026.pdf");
Console.WriteLine(link);
```

Run it with `dotnet run`. It prints:

```text
Stored until 2027-03-26
https://files.example.com/statements/2026/12/customer-1842.pdf?X-Amz-Algorithm=AWS4-HMAC-SHA256&X-Amz-Credential=…
```

Open the whole link in a browser. The browser saves the PDF as `Statement December 2026.pdf`, without
asking for an account.

## What happened

1. `new NoglobeClient` only remembers the address and the key, and checks that they can be right.
   There is no session: the library signs each request with the secret key. The secret itself is never sent.
2. `UploadFileAsync` sent the file. The first argument is the bucket, the second the key of the file.
   An existing file with this key would have been replaced.
3. `CreateLink` calculated the link without asking the server. The signature in the link proves that
   somebody with your key allowed this one file for this time.

## If it does not work

| What you see | What to check |
|---|---|
| `ArgumentException`: "Endpoint must be like https://files.example.com" | The endpoint is only `https://` or `http://`, the name and perhaps a port, without a path |
| `ArgumentNullException` or `ArgumentException` for `AccessKey` or `SecretKey` | The environment variable is not set in the shell, or the IDE, that starts the program |
| `HttpRequestException` | Does the endpoint open in a browser on the same machine? Is the port right? If it is about SSL: [certificates of your own authority](Configuration.md#certificates-of-your-own-authority) |
| `NoglobeException` with `InvalidAccessKeyId` | The access key is not complete, was deleted, or belongs to another server |
| `NoglobeException` with `SignatureDoesNotMatch` | The secret key is not complete, or it is not the one of this access key. Look for a space or a line break at its end |
| `NoglobeException` with `AccessDenied` | The key belongs to another bucket or lacks a right |
| `NoglobeException` with `NoSuchBucket` | The bucket has another name |
| `NoglobeException` with `RequestTimeTooSkewed` | The clock of your machine is wrong by more than 15 minutes |
| The link does not open for somebody else | They must reach the address in the link. If they use another one than your program, set [`PublicEndpoint`](Links.md#the-address-in-the-link) |

More codes: [Errors and retries](Errors-and-retries.md).

## Next

- [Send a file to a customer](Send-a-file-to-a-customer.md): the same as a part of a web application
- [Files](Files.md) and [Links](Links.md): everything the two methods can do
