// node clients/test-server.mjs -- node clients/csharp/test/docs.mjs [PAGE ...]
// Checks README.md and docs/wiki: compiles and runs every C# example as it stands on the page, and
// looks for each link. Only the invented addresses are replaced by the one of the test server.
//
// A comment before an example says how it runs. Without one it is put after the example of the
// page that is marked "start".
//   start           the first lines of a program, for the other examples of the page
//   program         a complete program
//   web: NAME       a complete ASP.NET Core program; what is asked of it is in "web" below
//   key: RIGHTS     the rights of the access key: store read list delete admin
// A ```text after an example, or after a line that ends with "prints:", is what it prints; "…" stands for anything, and any date will do.
import { execFileSync, spawn } from "node:child_process";
import { existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from "node:fs";
import { createServer as createHttpServer, request } from "node:http";
import { createServer } from "node:net";
import { homedir, tmpdir } from "node:os";
import { basename, dirname, join } from "node:path";

const top = new URL("..", import.meta.url).pathname;
const { NOGLOBE_ENDPOINT: endpoint, NOGLOBE_ACCESS_KEY, NOGLOBE_SECRET_KEY } = process.env;
if (!endpoint) throw new Error("start it with clients/test-server.mjs");
const dir = mkdtempSync(join(tmpdir(), "noglobe-docs-"));
const wiki = readdirSync(`${top}docs/wiki`).filter((f) => f.endsWith(".md")).map((f) => `docs/wiki/${f}`);
const only = process.argv.slice(2);
const problems = [];
const problem = (where, text) => { problems.push(where); console.error(`✗ ${where}: ${text}`); };
const assert = (ok, text) => { if (!ok) throw new Error(text); };

// ---------------------------------------------------------------- the compiler
execFileSync("dotnet", ["build", `${top}src`, "-m:2", "-v:q", "-nologo"], { stdio: "inherit" });
const library = `${top}src/bin/Debug/net8.0/Noglobe.Client.dll`;
const sdk = execFileSync("dotnet", ["--list-sdks"], { encoding: "utf8" }).trim().split("\n").pop().match(/^(\S+) \[(.+)\]/);
const compiler = join(sdk[2], sdk[1], "Roslyn/bincore/csc.dll");
const references = ["microsoft.netcore.app.ref", "microsoft.aspnetcore.app.ref"].flatMap((pack) => {
  const at = join(process.env.NUGET_PACKAGES ?? join(homedir(), ".nuget/packages"), pack);
  if (!existsSync(at)) throw new Error(`${pack} 8 is missing: dotnet restore a project with <FrameworkReference Include="Microsoft.AspNetCore.App" /> for net8.0`);
  const refs = join(at, readdirSync(at).filter((v) => v.startsWith("8.")).sort().pop(), "ref/net8.0");
  return readdirSync(refs).filter((f) => f.endsWith(".dll")).map((f) => `-r:${join(refs, f)}`);
});
const runtime = execFileSync("dotnet", ["--list-runtimes"], { encoding: "utf8" }).match(/Microsoft\.AspNetCore\.App (\S+)/g).pop().split(" ")[1];
// What "dotnet new console" and "dotnet new web" import by themselves.
const usings = ["System", "System.IO", "System.Linq", "System.Net.Http", "System.Threading", "System.Threading.Tasks", "System.Collections.Generic"];
const webUsings = ["System.Net.Http.Json", "Microsoft.AspNetCore.Builder", "Microsoft.AspNetCore.Hosting", "Microsoft.AspNetCore.Http", "Microsoft.AspNetCore.Routing", "Microsoft.Extensions.Configuration", "Microsoft.Extensions.DependencyInjection", "Microsoft.Extensions.Hosting", "Microsoft.Extensions.Logging"];
let count = 0;
function compile(code, extra) {
  const at = join(dir, `example${++count}`);
  mkdirSync(at);
  writeFileSync(join(at, "Program.cs"), code);
  writeFileSync(join(at, "More.cs"), [...usings, ...(extra ? webUsings : [])].map((u) => `global using global::${u};\n`).join("") + (extra ?? ""));
  try {
    execFileSync("dotnet", [compiler, "-shared", "-nologo", "-langversion:12", "-nullable:enable", "-warnaserror", "-target:exe", `-out:${join(at, "Example.dll")}`, ...references, `-r:${library}`, join(at, "Program.cs"), join(at, "More.cs")], { encoding: "utf8" });
  } catch (e) { throw new Error(`does not compile\n${e.stdout}`); }
  writeFileSync(join(at, "Example.runtimeconfig.json"), JSON.stringify({ runtimeOptions: { framework: { name: "Microsoft.AspNetCore.App", version: runtime } } }));
  writeFileSync(join(at, "Noglobe.Client.dll"), readFileSync(library));
  return join(at, "Example.dll");
}

// ------------------------------------------------- what the examples find there
const prepare = compile(`
using Noglobe;
var options = new NoglobeOptions { Endpoint = args[0], AccessKey = args[1], SecretKey = args[2] };
var admin = new NoglobeAdmin(options);
var storage = new NoglobeClient(options);
if (args[3] == "begin")
{
    await admin.CreateBucketAsync("statements");
    await admin.CreateUserAsync("examples", policies: ["ConsoleAdmin"]);
}
else if (args[3] == "key")
{
    var key = await admin.CreateAccessKeyAsync("examples", policy: args[4]);
    Console.WriteLine(key.AccessKeyId + " " + key.SecretKey);
}
else
{
    await foreach (var file in storage.ListAsync("statements")) await storage.DeleteAsync("statements", file.Key);
    if (args[3] == "reset") foreach (var key in new[] { "2026/11/customer-1842.pdf", "2026/12/customer-1842.pdf", "2026/12/customer-1843.pdf" }) await storage.UploadAsync("statements", key, "%PDF-1.7 " + key);
    foreach (var bucket in (await admin.ListBucketsAsync()).Buckets.Where(b => b.Name != "statements")) await admin.DeleteBucketAsync(bucket.Name);
    foreach (var user in (await admin.ListUsersAsync()).Users.Where(u => u.Name is not ("root" or "examples"))) await admin.DeleteUserAsync(user.Name);
    foreach (var name in new[] { "read-statements" }) try { await admin.DeletePolicyAsync(name); } catch (NoglobeException e) when (e.Status == 404) { }
}`);
const admin = (...args) => execFileSync("dotnet", [prepare, endpoint, NOGLOBE_ACCESS_KEY, NOGLOBE_SECRET_KEY, ...args], { encoding: "utf8" }).trim();
const RIGHTS = { store: "s3:PutObject", read: "s3:GetObject", delete: "s3:DeleteObject" };
const keys = {};
/** The access key that Buckets > Connect an application makes, or the policy of the page Administration. */
function access(rights) {
  if (!keys[rights]) {
    const list = rights.split(" ");
    const actions = list.filter((r) => RIGHTS[r]).map((r) => RIGHTS[r]);
    const policy = JSON.stringify({ Version: "2012-10-17", Statement: [
      ...(actions.length ? [{ Effect: "Allow", Action: actions, Resource: "arn:aws:s3:::statements/*" }] : []),
      ...(list.includes("list") ? [{ Effect: "Allow", Action: "s3:ListBucket", Resource: "arn:aws:s3:::statements" }] : []),
      ...(list.includes("admin") ? JSON.parse(/```json\n(\{[^`]*iam:[^`]*)```/.exec(readFileSync(`${top}docs/wiki/Administration.md`, "utf8"))[1]).Statement : []),
    ] });
    keys[rights] = admin("key", policy).split(" ");
  }
  return { NOGLOBE_ACCESS_KEY: keys[rights][0], NOGLOBE_SECRET_KEY: keys[rights][1] };
}
const authority = execFileSync("openssl", ["req", "-x509", "-newkey", "rsa:2048", "-nodes", "-subj", "/CN=Example", "-keyout", join(dir, "ca.key")], { encoding: "utf8", stdio: ["ignore", "pipe", "ignore"] });
/** An empty folder with the files that the examples read. */
function folder() {
  const at = join(dir, `folder${count}`);
  mkdirSync(at, { recursive: true });
  writeFileSync(join(at, "statement.pdf"), "%PDF-1.7 a statement");
  writeFileSync(join(at, "company-ca.pem"), authority);
  return at;
}

// ------------------------------------------------------------ the web programs
// Signs in whoever the header names, so that the programs need no back door for tests.
const signIn = `
[assembly: HostingStartup(typeof(SignIn))]
internal sealed class SignIn : IHostingStartup, IStartupFilter
{
    public void Configure(IWebHostBuilder builder) => builder.ConfigureServices(s => s.AddSingleton<IStartupFilter>(this));
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, go) =>
        {
            if (context.Request.Headers["x-customer"] is [{ } customer])
                context.User = new(new System.Security.Claims.ClaimsIdentity([new("customer", customer)], "test"));
            return go(context);
        });
        next(app);
    };
}`;
const port = () => new Promise((done) => { const s = createServer().listen(0, "127.0.0.1", () => { const p = s.address().port; s.close(() => done(p)); }); });
async function serve(program, env, at, use) {
  const base = `http://127.0.0.1:${await port()}`;
  const p = spawn("dotnet", [program], { cwd: at, env: { ...env, ASPNETCORE_URLS: base, Noglobe__Endpoint: endpoint } });
  const closed = new Promise((r) => p.on("close", r));
  let log = "";
  for (const s of [p.stdout, p.stderr]) s.on("data", (d) => (log += d));
  try {
    for (let i = 0; ; i++) {
      try { await fetch(base); break; } catch { assert(i < 100 && p.exitCode === null, "the program did not start"); await new Promise((r) => setTimeout(r, 100)); }
    }
    await use((path, options = {}) => fetch(base + path, { redirect: "manual", ...options }), at);
  } catch (e) { throw new Error(`${e.message}\n${log.slice(-2000)}`); } finally { p.kill(); await closed; }
}
const customer = (id) => ({ headers: { "x-customer": id } });
async function opens(link, content, name) {
  const r = await fetch(link), text = await r.text();
  assert(r.status === 200 && text.startsWith(content), `the link gives ${r.status} ${text}`);
  if (name) assert(r.headers.get("content-disposition")?.includes(`filename="${name}"`), `the name is ${r.headers.get("content-disposition")}`);
}
const until = async (what, test) => { for (let i = 0; i < 100; i++) { const x = test(); if (x) return x; await new Promise((r) => setTimeout(r, 100)); } throw new Error(`no ${what}`); };
const web = {
  // The whole case, twice in the same folder: the second run finds the file of the first.
  async statements(program, env, at) {
    admin("empty");
    for (const run of [1, 2]) {
      await serve(program, env, at, async (get) => {
        const mails = () => (existsSync(join(at, "mails")) ? readdirSync(join(at, "mails")).filter((f) => f.endsWith(".eml")) : []);
        await until("mail", () => mails().length === 2 * run);
        for (const f of mails()) {
          const [head, ...rest] = readFileSync(join(at, "mails", f), "latin1").split(/\r?\n\r?\n/);
          let body = rest.join("\n\n");
          if (/quoted-printable/i.test(head)) body = body.replace(/=\r?\n/g, "").replace(/=([0-9A-F]{2})/g, (_, h) => String.fromCharCode(parseInt(h, 16)));
          if (/base64/i.test(head)) body = Buffer.from(body, "base64").toString();
          await opens(/https?:\S+/.exec(body)[0], "%PDF-1.7", "Statement 2026-12.pdf");
        }
        assert((await get("/statements/2026/12")).status === 302 && !(await get("/statements/2026/12")).headers.get("location").includes("X-Amz"), "open without signing in");
        const r = await get("/statements/2026/12", customer("1842"));
        assert(r.status === 302 && r.headers.get("location").includes("X-Amz-Expires=300&"), `signed in: ${r.status}`);
        await opens(r.headers.get("location"), "%PDF-1.7", "Statement 2026-12.pdf");
        assert((await get("/statements/2026/12", customer("9999"))).status === 404, "a statement of nobody");
        assert((await get("/statements/2026/11", customer("1842"))).status === 404, "a month without a statement");
      });
    }
  },
  receive: (program, env, at) => serve(program, env, at, async (get) => {
    const send = (options) => get("/statements/2026/12/customer-1900.pdf", { method: "PUT", ...options, headers: { ...customer("1").headers } });
    let r = await send({ body: "%PDF-1.7 received" });
    assert(r.status === 201, `received: ${r.status}`);
    assert((await send({ body: "other" })).status === 409, "a second time");
    assert((await get("/statements/2026/12/customer-1900.pdf", { method: "PUT", body: "x" })).status === 302, "without signing in");
    r = await send({ body: new Blob(["x"]).stream(), duplex: "half" });
    assert(r.status === 411, `without a length: ${r.status}`);
  }),
  // The script of the page, with the requests that a browser sends before and with it.
  upload: (program, env, at) => serve(program, env, at, async (get) => {
    const script = /```js\n([\s\S]*?)```/.exec(readFileSync(`${top}docs/wiki/Links.md`, "utf8"))[1];
    const origin = "https://app.example.com";
    const browser = async (url, options = {}) => {
      if (url.startsWith("/")) return get(url, { ...options, ...customer("1842") });
      const before = await fetch(url, { method: "OPTIONS", headers: { origin, "access-control-request-method": options.method, "access-control-request-headers": "content-type" } });
      assert(before.ok && before.headers.get("access-control-allow-origin") === origin, `the browser may not send: ${before.status}`);
      return fetch(url, { ...options, headers: { origin } });
    };
    const send = new Function("fetch", `${script}\nreturn send;`)(browser);
    const key = await send(new Blob(["%PDF-1.7 from a browser"], { type: "application/pdf" }));
    const again = await get("/done", { method: "POST", ...customer("1842"), headers: { ...customer("1842").headers, "content-type": "application/json" }, body: JSON.stringify({ key }) });
    assert(again.status === 200 && (await again.json()).size === 23, `done: ${again.status}`);
    assert((await get("/upload-link", { method: "POST" })).status !== 200, "without signing in");
  }),
  factory: (program, env, at) => serve(program, env, at, async (get) => {
    const r = await get("/statements/2026/12/customer-1842.pdf");
    assert(r.status === 200 && (await r.json()).size > 0, `factory: ${r.status}`);
  }),
};

/** A console program: what it prints. */
const run = (program, env, at) => new Promise((done, failed) => {
  const p = spawn("dotnet", [program], { cwd: at, env, stdio: ["ignore", "pipe", "pipe"], timeout: 60_000 });
  let out = "", errors = "";
  p.stdout.on("data", (d) => (out += d));
  p.stderr.on("data", (d) => (errors += d));
  p.on("close", (code) => (code === 0 ? done(out.trim()) : failed(new Error(`failed\n${out}${errors}`))));
});
let proxied = 0;
const proxy = createHttpServer((q, r) => {
  proxied++;
  q.pipe(request(q.url, { method: q.method, headers: q.headers }, (a) => { r.writeHead(a.statusCode, a.rawHeaders); a.pipe(r); }));
});
await new Promise((done) => proxy.listen(0, "127.0.0.1", done));

// ------------------------------------------------------------------- the pages
const local = (code) => code
  .replace(/https:\/\/(files|console)\.example\.com/g, endpoint)
  .replace("http://10.0.0.5:9000", endpoint)
  .replace("http://proxy.example.com:3128", `http://127.0.0.1:${proxy.address().port}`);
const pattern = (text) => new RegExp(`^${local(text).trim().replace(/[.*+?^${}()|[\]\\]/g, "\\$&").replaceAll("…", ".*").replace(/\d{4}-\d\d-\d\d/g, "\\d{4}-\\d\\d-\\d\\d")}$`);
let ran = 0, compared = 0;
async function examples(page) {
  const text = readFileSync(top + page, "utf8");
  let start, startKey;
  for (const m of text.matchAll(/(?:<!-- (.+?) -->\n)?^( *)```csharp\n([\s\S]*?)^ *```\n(?:\s*(?:[^\n]+prints:\n)?\s*```text\n([\s\S]*?)```)?/gm)) {
    const mark = m[1] ?? "", code = local(m[3]), where = `${page}:${text.slice(0, m.index).split("\n").length + (m[1] ? 1 : 0)}`;
    const rights = /key: ([a-z ]+)/.exec(mark)?.[1] ?? startKey ?? "store read list delete";
    try {
      const name = /web: (\w+)/.exec(mark)?.[1];
      const kind = name ? "web" : /start|program/.exec(mark)?.[0];
      if (kind === "start") [start, startKey] = [code, rights];
      if (!kind) assert(start, "no example is marked start before it");
      const program = compile(kind ? code : `${start}\n${code}`, name && signIn);
      const env = { ...process.env, ...access(rights) }, at = folder();
      admin("reset");
      if (name) await web[name](program, env, at);
      else {
        const before = proxied, out = await run(program, env, at);
        if (m[4]) { compared++; assert(pattern(m[4]).test(out), `prints\n${out}\nand not\n${m[4]}`); }
        assert(mark.includes("through the proxy") === proxied > before, "the proxy");
      }
      ran++;
    } catch (e) { problem(where, e.message); }
  }
}

const anchors = (text) => [...text.replace(/^```[\s\S]*?^```/gm, "").matchAll(/^#+ (.+)$/gm)].map((m) => m[1].toLowerCase().replace(/[^\p{L}\p{N} _-]/gu, "").trim().replace(/ /g, "-"));
function links(page) {
  const text = readFileSync(top + page, "utf8");
  for (const [, to] of text.replace(/^ *```[\s\S]*?^ *```/gm, "").matchAll(/\]\(([^)\s]+)\)/g)) {
    const own = /^https:\/\/github\.com\/noglobeio\/noglobe-csharp\/blob\/main\/(.+)$/.exec(to);
    if (/^https?:/.test(to) && !own) continue;
    if (page === "README.md" && !own && !to.startsWith("#")) problem(page, `${to} must be absolute, the README is also shown elsewhere`);
    const [file, anchor] = (own ? own[1] : to.startsWith("#") ? page + to : join(dirname(page), to)).split("#");
    if (!existsSync(top + file)) problem(page, `no file for ${to}`);
    else if (anchor && !anchors(readFileSync(top + file, "utf8")).includes(anchor)) problem(page, `no anchor for ${to}`);
  }
}

try {
  admin("begin");
  // Every call is in the table, and every method on the pages exists.
  const api = ["Calls", "NoglobeAdmin", "NoglobeClient"].map((f) => readFileSync(`${top}src/${f}.cs`, "utf8"));
  const methods = new Set(api.join("").match(/(?<=public [^=;{}()]*?)\w+(?=\()/g));
  const table = readFileSync(`${top}docs/wiki/Administration.md`, "utf8");
  for (const [, m] of api[0].matchAll(/public Task\S* (\w+)\(/g)) if (!table.includes(`\`${m}\``)) problem("docs/wiki/Administration.md", `${m} is missing`);
  for (const page of ["README.md", ...wiki]) {
    if (only.length && !only.includes(basename(page, ".md"))) continue;
    links(page);
    if (!page.includes("Upgrading"))
      for (const [, m] of readFileSync(top + page, "utf8").matchAll(/`(?:storage\.|admin\.)?(\w+Async)\b/g)) if (!methods.has(m)) problem(page, `${m} does not exist`);
    await examples(page);
  }
  console.log(`${ran} examples ran, the output of ${compared} was compared, ${problems.length} problems`);
} finally { rmSync(dir, { recursive: true, force: true }); }
process.exit(problems.length ? 1 : 0);
