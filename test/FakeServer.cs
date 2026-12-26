using System.Net;
using System.Net.Sockets;
using System.Text;

/// <summary>Answers each request with the next text of a script and keeps what it received. Null: closes without an answer.</summary>
internal sealed class FakeServer : IDisposable
{
    private readonly TcpListener listener;
    private readonly Queue<string?> script;

    public FakeServer(IPAddress address, params string?[] answers)
    {
        script = new(answers);
        listener = new TcpListener(address, 0);
        listener.Start();
        Endpoint = $"http://{listener.LocalEndpoint}";
        _ = RunAsync();
    }

    public string Endpoint { get; }

    public List<string> Requests { get; } = [];

    /// <summary>Set: the connection stays open after the answer, silent.</summary>
    public bool Silent { get; init; }

    public static string Answer(string status, string body = "", string headers = "") =>
        $"HTTP/1.1 {status}\r\ncontent-length: {body.Length}\r\nconnection: close\r\n{headers}\r\n{body}";

    public void Dispose() => listener.Stop();

    private async Task RunAsync()
    {
        var open = new List<TcpClient>();
        try
        {
            while (true)
            {
                var client = await listener.AcceptTcpClientAsync();
                open.Add(client);
                var stream = client.GetStream();
                var buffer = new byte[1 << 16];
                var text = "";
                while (!Complete(text))
                {
                    var n = await stream.ReadAsync(buffer);
                    if (n == 0)
                    {
                        break;
                    }
                    text += Encoding.Latin1.GetString(buffer, 0, n);
                }
                lock (Requests)
                {
                    Requests.Add(text);
                }
                if (script.TryDequeue(out var answer) && answer is not null)
                {
                    await stream.WriteAsync(Encoding.Latin1.GetBytes(answer));
                }
                if (!Silent)
                {
                    client.Close();
                }
            }
        }
        catch (Exception e) when (e is SocketException or ObjectDisposedException or IOException or InvalidOperationException)
        {
            open.ForEach(c => c.Dispose());
        }
    }

    private static bool Complete(string text)
    {
        var end = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        if (end < 0)
        {
            return false;
        }
        var length = text[..end].Split("\r\n").FirstOrDefault(l => l.StartsWith("content-length:", StringComparison.OrdinalIgnoreCase));
        return text.Length - end - 4 >= (length is null ? 0 : int.Parse(length[15..]));
    }
}
