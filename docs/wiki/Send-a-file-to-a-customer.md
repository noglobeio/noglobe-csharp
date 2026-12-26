# Send a file to a customer

A company sends each customer a statement every month. The mail does not contain the PDF but a link
to it. The link works for 30 days, and after 90 days the server deletes the file. On the web site of
the company a signed-in customer can open the statement too.

This page builds that with ASP.NET Core:

1. a job in the background that makes the PDF, stores it and mails the link,
2. an address on the web site that gives a signed-in customer a link for five minutes.

## The key

Make the bucket `statements` and a key as in [Getting started](Getting-started.md#1-a-bucket-and-a-key), and
choose a third right for this key: **List all files**. Only with it does the server say "there is no
such file". Without it the answer is `AccessDenied`, so that nobody can find out names by trying.

## The project

```sh
dotnet new web -n Statements
cd Statements
dotnet add package Noglobe.Client
```

The address of the server is not a secret and goes into `appsettings.json`:

```json
{
  "Noglobe": { "Endpoint": "https://files.example.com" }
}
```

The key comes from the environment variables `NOGLOBE_ACCESS_KEY` and `NOGLOBE_SECRET_KEY`.

## The program

This is the whole `Program.cs`. Three parts of it stand for things that your application has already:
`ExampleList` for the database, `ExamplePdf` for the library that makes your PDFs, and `FolderMailer`,
which writes the mails into the folder `mails` instead of sending them.

<!-- web: statements, key: store read list -->
```csharp
using System.Net.Mail;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;
using Noglobe;

var builder = WebApplication.CreateBuilder(args);

// One client for the whole application.
builder.Services.AddOptions<NoglobeOptions>().Configure<IConfiguration>((options, configuration) =>
{
    options.Endpoint = configuration["Noglobe:Endpoint"]!;
    options.AccessKey = configuration["NOGLOBE_ACCESS_KEY"]!;
    options.SecretKey = configuration["NOGLOBE_SECRET_KEY"]!;
});
builder.Services.AddSingleton(services => new NoglobeClient(services.GetRequiredService<IOptions<NoglobeOptions>>().Value));
builder.Services.AddSingleton<StatementStorage>();

builder.Services.AddSingleton<IStatementList, ExampleList>();
builder.Services.AddSingleton<IMailer, FolderMailer>();
builder.Services.AddHostedService<StatementJob>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie();
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

// The customer number comes from the sign-in, never from the address: nobody can ask for another customer.
app.MapGet("/statements/{year:int}/{month:int}", async (int year, int month, ClaimsPrincipal user, StatementStorage storage, CancellationToken cancel) =>
{
    var link = await storage.OpenAsync(user.FindFirstValue("customer")!, year, month, cancel);
    return link is null ? Results.NotFound() : Results.Redirect(link);
}).RequireAuthorization(policy => policy.RequireClaim("customer"));

app.Run();

/// <summary>A statement that a customer has to get.</summary>
public sealed record Statement(string Customer, string Mail, int Year, int Month);

/// <summary>Everything about the storage is in this class.</summary>
public sealed class StatementStorage(NoglobeClient storage)
{
    private const string Bucket = "statements";

    private static string Key(string customer, int year, int month) => $"{year}/{month:00}/customer-{customer}.pdf";

    private static string FileName(int year, int month) => $"Statement {year}-{month:00}.pdf";

    /// <summary>Stores the PDF for 90 days and returns a link for 30.</summary>
    public async Task<string> StoreAsync(Statement statement, byte[] pdf, CancellationToken cancel)
    {
        var key = Key(statement.Customer, statement.Year, statement.Month);
        try
        {
            await storage.UploadAsync(Bucket, key, pdf, new() { ExpiresIn = TimeSpan.FromDays(90), Overwrite = false }, cancel);
        }
        catch (NoglobeException e) when (e.Code == "PreconditionFailed")
        {
            // It is there already, from a run that was interrupted. The customer gets a link to that file.
        }
        return storage.CreateLink(Bucket, key, TimeSpan.FromDays(30), downloadAs: FileName(statement.Year, statement.Month));
    }

    /// <summary>A link for somebody who is signed in, or null if there is no such statement.</summary>
    public async Task<string?> OpenAsync(string customer, int year, int month, CancellationToken cancel)
    {
        var key = Key(customer, year, month);
        return await storage.ExistsAsync(Bucket, key, cancel)
            ? storage.CreateLink(Bucket, key, TimeSpan.FromMinutes(5), downloadAs: FileName(year, month))
            : null;
    }
}

/// <summary>Sends every hour what has to be sent.</summary>
public sealed class StatementJob(IStatementList list, StatementStorage storage, IMailer mailer, ILogger<StatementJob> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        using var hourly = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            foreach (var statement in await list.GetUnsentAsync(stop))
            {
                await SendAsync(statement, stop);
            }
        }
        while (await hourly.WaitForNextTickAsync(stop));
    }

    private async Task SendAsync(Statement statement, CancellationToken stop)
    {
        try
        {
            var link = await storage.StoreAsync(statement, ExamplePdf.Create(statement), stop);
            await mailer.SendAsync(statement, link, stop);
            // Last: if the program stops before this line, the next run does this statement again.
            await list.MarkAsSentAsync(statement, stop);
        }
        catch (NoglobeException e)
        {
            // The server refused it. The request id finds the reason in its log.
            log.LogError("Customer {Customer}: storage says {Status} {Code}, request {RequestId}", statement.Customer, e.Status, e.Code, e.RequestId);
        }
        catch (Exception e) when (e is HttpRequestException or TimeoutException or SmtpException)
        {
            // Not reached. The next run tries again; the other customers get their mail now.
            log.LogWarning(e, "Customer {Customer}: will be tried again", statement.Customer);
        }
    }
}

public interface IMailer
{
    Task SendAsync(Statement statement, string link, CancellationToken cancel);
}

/// <summary>Writes mails into a folder. Replace it by what sends your mails.</summary>
public sealed class FolderMailer : IMailer
{
    public async Task SendAsync(Statement statement, string link, CancellationToken cancel)
    {
        using var mail = new MailMessage("statements@example.com", statement.Mail)
        {
            Subject = "Your statement",
            Body = $"Your statement is ready. The link works for 30 days:\n\n{link}\n\nPlease do not forward this mail: whoever has the link can open the statement.",
        };
        var folder = Directory.CreateDirectory("mails").FullName;
        using var smtp = new SmtpClient { DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory, PickupDirectoryLocation = folder };
        await smtp.SendMailAsync(mail, cancel);
    }
}

public interface IStatementList
{
    Task<IReadOnlyList<Statement>> GetUnsentAsync(CancellationToken cancel);

    Task MarkAsSentAsync(Statement statement, CancellationToken cancel);
}

/// <summary>Two customers in memory. Replace it by your database.</summary>
public sealed class ExampleList : IStatementList
{
    private readonly List<Statement> unsent = [new("1842", "anna@example.com", 2026, 12), new("1843", "murad@example.com", 2026, 12)];

    public Task<IReadOnlyList<Statement>> GetUnsentAsync(CancellationToken cancel) => Task.FromResult<IReadOnlyList<Statement>>([.. unsent]);

    public Task MarkAsSentAsync(Statement statement, CancellationToken cancel)
    {
        unsent.Remove(statement);
        return Task.CompletedTask;
    }
}

/// <summary>Not a real PDF. Replace it by your PDF library.</summary>
public static class ExamplePdf
{
    public static byte[] Create(Statement statement) => Encoding.UTF8.GetBytes($"%PDF-1.7 statement of customer {statement.Customer}");
}
```

Start it with `dotnet run`. The folder `mails` then has two mails; open one and try its link.

The program has no page to sign in, because your application has its own. The endpoint needs a claim
with the name `customer`; your sign-in adds it to the user.

## Safe to run twice

A job can be interrupted anywhere: after the upload, or after the mail. So it must do no harm to run it again.

- **The key of a file comes from what it is**, customer and month, and not from the time or from
  chance. A second run finds the same file instead of making another one.
- **`Overwrite = false`** keeps the file that is there. The server checks this itself, so it is also
  safe if two machines run the job at the same time. The error has the code `PreconditionFailed`,
  and the program goes on.
- **"Sent" is written down last.** If the program stops between the mail and this line, the customer
  gets the mail twice. The other way round, the customer might never get it.

To correct a statement that was stored already, upload it with `Overwrite = true`, which is the default. Links that
customers have then open the new file. The 90 days begin again.

## If another program makes the PDF

This endpoint takes the PDF from a request and passes it on while it arrives, without holding it in memory:

<!-- web: receive, key: store read -->
```csharp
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

app.MapPut("/statements/{year:int}/{month:int}/{name}", async (int year, int month, string name, HttpRequest request, NoglobeClient storage, CancellationToken cancel) =>
{
    // A stream from the network cannot be measured, so the size must be known.
    if (request.ContentLength is not { } size)
    {
        return Results.StatusCode(StatusCodes.Status411LengthRequired);
    }
    try
    {
        await storage.UploadAsync("statements", $"{year}/{month:00}/{name}", request.Body,
            new() { Size = size, ContentType = "application/pdf", ExpiresIn = TimeSpan.FromDays(90), Overwrite = false }, cancel);
        return Results.StatusCode(StatusCodes.Status201Created);
    }
    catch (NoglobeException e) when (e.Code == "PreconditionFailed")
    {
        return Results.Conflict("this statement is stored already");
    }
}).RequireAuthorization();

app.Run();
```

`RequireAuthorization` lets in everybody who is signed in. Use a policy of your application that lets
in only the program that makes the statements. ASP.NET Core itself takes at most 30 MB in one request
unless you raise that limit.

## What a link protects, and what not

- **It opens one file, for reading.** Whoever changes anything in it, such as the name of the file,
  gets an error.
- **It is the only thing needed.** Whoever has the link can open the file, also when the mail was
  forwarded. The server does not know who it is.
- **It cannot be ended alone.** Delete the file, or disable the access key; that ends all links made
  with this key. See [Ending a link early](Links.md#ending-a-link-early).
- **The key of the file can be read in it.** `customer-1842` is visible to everybody who sees the link.
  Do not put names, account numbers or other personal data into keys. The name for saving,
  `downloadAs`, is visible in the link as well.
- **Do not log it.** A log with links gives everybody who reads it the files.

If a statement is too sensitive for a mail, mail only the address of your web site. There the customer
signs in and gets a link for five minutes, as in the program above.
