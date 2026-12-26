// dotnet run --project test: needs a fresh test instance whose root user has
// no second factor yet, in NOGLOBE_TEST_ADDRESS and NOGLOBE_TEST_PASSWORD.
using System.Text;
using Noglobe;

static void Check(bool ok, string what) { if (!ok) { throw new Exception($"failed: {what}"); } }
static Stream Data(string s) => new MemoryStream(Encoding.UTF8.GetBytes(s));
static async Task<string> Text(Task<Stream> t) { using var r = new StreamReader(await t); return await r.ReadToEndAsync(); }
static async Task<NoglobeException> Fails(Func<Task> f)
{
    try { await f(); } catch (NoglobeException e) { return e; }
    throw new Exception("no error");
}

Check(NoglobeClient.Totp("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", DateTimeOffset.FromUnixTimeSeconds(59)) == "287082", "RFC 6238");
var address = Environment.GetEnvironmentVariable("NOGLOBE_TEST_ADDRESS")!;
var password = Environment.GetEnvironmentVariable("NOGLOBE_TEST_PASSWORD")!;
using var c = new NoglobeClient(address);
Check((await Fails(() => c.LoginAsync("root", "wrong password"))).Status == 401, "wrong password");
Check((await c.LoginAsync("root", password)).Status == "mfa_enrollment_required", "enrollment");
var e = await c.StartMfaEnrollmentAsync();
var done = await c.FinishMfaEnrollmentAsync(e.EnrollmentToken, NoglobeClient.Totp(e.Secret, DateTimeOffset.UtcNow));

const string B = "csharp-test", K = "a b/ü?.txt";
await c.CreateBucketAsync(B, versioning: true);
using (var data = Data("xone"))
{
    data.Position = 1;
    await c.PutObjectAsync(B, data, K);
    Check(data.CanRead, "the stream stays open");
}
Check(await Text(c.GetObjectAsync(B, K)) == "one", "from the position of the stream");
Check((await Fails(() => c.PutObjectAsync(B, Data("two"), K))).Code == "ObjectExists", "overwriting asks");
await c.PutObjectAsync(B, Data("two"), K, overwrite: true);
Check(await Text(c.GetObjectAsync(B, K)) == "two", "content");
var id = (await c.BeginUploadAsync(B, "large")).Id;
string[] pieces = [new('1', 5 << 20), new('2', 100)];
var parts = new List<CompleteUploadPart>();
foreach (var (p, n) in pieces.Select((p, i) => (p, i + 1)))
{
    parts.Add(new() { Part = n, Etag = (await c.UploadPartAsync(B, Data(p), "large", id, n)).Etag });
}
await c.CompleteUploadAsync(B, "large", id, parts);
Check(await Text(c.GetObjectAsync(B, "large")) == string.Concat(pieces), "upload in parts");
Check((await Fails(() => c.GetObjectAsync(B, "none"))).Status == 404, "missing object");
Check((await c.ListObjectVersionsAsync(B, K)).Versions.Count == 2, "versions");
var link = await c.CreateLinkAsync(B, K, 600, false);
using (var plain = new HttpClient()) { Check(await plain.GetStringAsync(address + link.Address) == "two", "link"); }
await c.SetPublicAsync(B, K, true);
Check((await c.GetSharingAsync(B)).Public.Count == 1, "public");
await c.PutObjectTagsAsync(B, K, new Dictionary<string, string> { ["a"] = "b" });
await c.PutBucketLifecycleAsync(B, [new() { Id = "r", Enabled = true, Prefix = "", ExpireDays = 3 }]);
Check((await c.GetBucketLifecycleAsync(B)).Rules[0].ExpireDays == 3, "lifecycle");
await c.CreateUserAsync("robot");
var key = await c.CreateKeyAsync("root", description: "c#");
Check(c.S3Settings(key).SecretAccessKey == key.SecretKey, "settings");
await c.DeleteKeyAsync(key.AccessKeyId);
await c.DeleteUserAsync("robot");
await c.LogoutAsync();
Check((await Fails(() => c.ListBucketsAsync())).Status == 401, "signed out");
await c.LoginAsync("root", password, recoveryCode: done.RecoveryCodes[0]);
Console.WriteLine("ok");
