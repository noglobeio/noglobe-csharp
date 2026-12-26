# Links

A link lets somebody open one file without an account. It carries a signature made with your access key and
works until the time you choose. The files themselves stay private.

**Begin a program with these lines; each short example on this page then runs behind them:**

<!-- start, key: store read delete -->
```csharp
using Noglobe;

var storage = new NoglobeClient(new NoglobeOptions
{
    Endpoint = "https://files.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
});
```

## A link to download

```text
string CreateLink(string bucket, string key, TimeSpan expiresIn, string? downloadAs = null)
```

```csharp
var link = storage.CreateLink("statements", "2026/12/customer-1842.pdf", TimeSpan.FromDays(30),
    downloadAs: "Statement December 2026.pdf");
Console.WriteLine(link);
```

```text
https://files.example.com/statements/2026/12/customer-1842.pdf?X-Amz-Algorithm=AWS4-HMAC-SHA256&…
```

- `expiresIn` is 1 second to 366 days; otherwise it is an `ArgumentOutOfRangeException`.
- The link works as often as somebody opens it, until it ends.
- The method is not asynchronous, because it asks nobody: the link is calculated. Thousands of
  them take no time. So you also get a link to a file that does not exist; opening it gives an error.
- It is made with the clock of your machine. If that is more than 15 minutes ahead, the link does not work yet.
- The access key needs the right to read the file (*Read files and create links to them*).
- Use the text as it is. Do not decode it, and do not add anything to it. In HTML write it as an
  attribute like any other text, so that `&` becomes `&amp;`; Razor does that by itself.

### Show or save

Without `downloadAs` a browser shows what it can show, such as a PDF or a picture, and saves the rest under the
last part of the key. With `downloadAs` it always saves the file, under this name. Any
characters work, also `Çıxarış.pdf`. The name is visible in the link.

### How long?

As short as the purpose allows: a few minutes if the person is on your web site now, days or weeks if
the link is in a mail. A link does not work longer than its file and its key:

- If the file [ends by itself](Files.md#files-that-end-by-themselves) or is deleted, the link stops working.
- If the access key ends, is disabled or deleted, all links made with it stop working.

Somebody who opens a link that has ended in a browser sees a page that says so.

## The address in the link

A link begins with the `Endpoint`, because that is where the server is. Sometimes your application
reaches the server under another address than people do, for example inside a data centre. Then give
both:

<!-- program, key: store read -->
```csharp
using Noglobe;

var storage = new NoglobeClient(new NoglobeOptions
{
    Endpoint = "http://10.0.0.5:9000",
    PublicEndpoint = "https://files.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
});
Console.WriteLine(storage.CreateLink("statements", "2026/12/customer-1842.pdf", TimeSpan.FromDays(30)));
```

```text
https://files.example.com/statements/2026/12/customer-1842.pdf?…
```

Requests go to `Endpoint`, links begin with `PublicEndpoint`. It must lead to the same server. The address is part
of the signature, so you cannot replace it in a finished link. A proxy between people and the server must
pass on the `Host` header as it came.

## A link to upload

```text
string CreateUploadLink(string bucket, string key, TimeSpan expiresIn)
```

With this link somebody can store one file under the key that you chose, by sending it with `PUT`. The
time is 1 second to 7 days.

```csharp
var link = storage.CreateUploadLink("statements", "incoming/letter.pdf", TimeSpan.FromMinutes(10));

// Another program, without this library and without a key:
using var http = new HttpClient();
using var answer = await http.PutAsync(link, new ByteArrayContent([1, 2, 3]));
Console.WriteLine((int)answer.StatusCode);
```

```text
200
```

Know its limits:

- Until it ends, the link can be used again and then replaces the file. Keep the time short.
- It does not limit the size or the kind of the content. Look at the file with `GetInfoAsync` before
  you use it.
- The type is what the sender gives as `Content-Type`.
- The link cannot make the file end by itself. Use a
  [lifecycle rule](Administration.md#delete-old-files-automatically) for the prefix, such as `incoming/`.

## Upload directly from a browser

A visitor of your web site can send a file straight to the storage, so that it does not go through your
application. It takes three steps.

**1. Allow it for the bucket.** A browser lets a web page send something to another address only if that
server agrees. This is a *CORS rule*. Set it once, on the **Settings** tab of the bucket in the console, or
with a [key for administration](Administration.md#the-key):

<!-- program, key: admin -->
```csharp
using Noglobe;

var admin = new NoglobeAdmin(new NoglobeOptions
{
    Endpoint = "https://console.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
});
await admin.SetBucketCorsAsync("statements",
[
    new() { Origins = ["https://app.example.com"], Methods = ["PUT"], Headers = ["content-type"] },
]);
```

The origin is the address of your web site without a path. The call replaces all CORS rules of the bucket.
The rule gives nobody access: a signed link is still necessary.

**2. The server hands out the link.** It chooses the key itself, so that a visitor cannot replace the
file of another one:

<!-- web: upload, key: store read list -->
```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Noglobe;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(new NoglobeClient(new NoglobeOptions
{
    Endpoint = "https://files.example.com",
    AccessKey = Environment.GetEnvironmentVariable("NOGLOBE_ACCESS_KEY")!,
    SecretKey = Environment.GetEnvironmentVariable("NOGLOBE_SECRET_KEY")!,
}));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie();
builder.Services.AddAuthorization();
var app = builder.Build();

app.MapPost("/upload-link", (ClaimsPrincipal user, NoglobeClient storage) =>
{
    var key = $"incoming/{user.FindFirstValue("customer")}/{Guid.NewGuid()}.pdf";
    return new { key, address = storage.CreateUploadLink("statements", key, TimeSpan.FromMinutes(10)) };
}).RequireAuthorization(policy => policy.RequireClaim("customer"));

// The page calls this when the upload is done.
app.MapPost("/done", async (Upload upload, ClaimsPrincipal user, NoglobeClient storage, CancellationToken cancel) =>
{
    if (!upload.Key.StartsWith($"incoming/{user.FindFirstValue("customer")}/"))
    {
        return Results.Forbid();
    }
    var info = await storage.GetInfoAsync("statements", upload.Key, cancel);
    return info.Size <= 10_000_000 ? Results.Ok(new { info.Size }) : Results.BadRequest("at most 10 MB");
}).RequireAuthorization(policy => policy.RequireClaim("customer"));

app.Run();

public sealed record Upload(string Key);
```

**3. The page sends the file**, for example the one of an `<input type="file">`:

```js
async function send(file) {
  const { key, address } = await (await fetch("/upload-link", { method: "POST" })).json();
  const answer = await fetch(address, { method: "PUT", body: file });
  if (!answer.ok) throw new Error(`The upload failed: ${answer.status}`);
  return key;
}
```

These examples were tested with the requests that a browser sends, not in each browser.

## Ending a link early

A single link cannot be ended, because the server keeps no list of them. What ends it:

- **Delete the file.** All links to it stop working. If the file is still needed, store it under another key first.

  ```csharp
  await storage.DeleteAsync("statements", "2026/12/customer-1842.pdf");
  ```

- **Disable the access key** in the console, or with
  [`SetAccessKeyStatusAsync`](Administration.md#a-key-for-an-application). This ends all links that were made with this key. So give
  each application its own key.

Uploading a new file under the same key does not end links: they open the new file.

There is another kind of link: those that a person makes in the console with **Share**. The server keeps a list of them,
so they can be ended one by one. A program makes them with `CreateShareLinkAsync` of
[`NoglobeAdmin`](Administration.md#sharing).
