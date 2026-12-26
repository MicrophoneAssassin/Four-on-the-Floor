using System.Collections.Concurrent;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using FourOnTheFloor.Core;

namespace FourOnTheFloor.Desktop;

/// <summary>
/// Lets others on the same network play from a web page. It's a tiny web server of its own because
/// ASP.NET Core would be one more thing to install. Only an address with the right code in it works.
/// </summary>
public sealed class RemoteServer : IDisposable
{
    public const int UsualPort = 5124;

    private static readonly byte[] Page = ReadPage();

    private readonly Func<Remote> _join;
    private readonly ConcurrentDictionary<string, Remote> _joined = new();
    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _closing = new();
    private readonly string _path;
    private int _players;

    /// <summary>Starts straight away. Throws a SocketException if it can't.</summary>
    /// <param name="join">Makes the controls for one more player.</param>
    public RemoteServer(Func<Remote> join, IPAddress address, int port = UsualPort)
    {
        _join = join;
        // Without letters and numbers that look alike.
        var code = RandomNumberGenerator.GetString("abcdefghjkmnpqrstuvwxyz23456789", 4);
        _path = $"/{code}";
        _listener = new(address, port);
        _listener.Start();
        Url = $"http://{_listener.LocalEndpoint}{_path}";
        _ = Listen();
    }

    /// <summary>What to open in a browser.</summary>
    public string Url { get; }

    /// <summary>How many pages are connected now.</summary>
    public int Players => Volatile.Read(ref _players);

    /// <summary>This computer's address on the home network, or null if it isn't on one. Skips VPNs.</summary>
    public static IPAddress? FindAddress() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(network => network.OperationalStatus == OperationalStatus.Up
            && network.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211)
        .Select(network => network.GetIPProperties())
        .Where(network => network.GatewayAddresses.Any(gateway => gateway.Address.AddressFamily == AddressFamily.InterNetwork))
        .SelectMany(network => network.UnicastAddresses)
        .Select(found => found.Address)
        .FirstOrDefault(address => address.AddressFamily == AddressFamily.InterNetwork);

    public void Dispose()
    {
        _closing.Cancel();
        _listener.Dispose();
    }

    private async Task Listen()
    {
        while (!_closing.IsCancellationRequested)
        {
            try
            {
                _ = Serve(await _listener.AcceptTcpClientAsync(_closing.Token));
            }
            catch (SocketException)
            {
                // That visitor gave up. Wait for the next one.
            }
            catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException)
            {
                return;
            }
        }
    }

    private async Task Serve(TcpClient client)
    {
        using var _ = client;
        try
        {
            client.NoDelay = true; // Sends each hit at once instead of saving up.
            var stream = client.GetStream();
            var lines = (await ReadRequest(stream)).Split("\r\n");
            var path = lines[0].Split(' ') is ["GET", var asked, _] ? asked : "";

            if (path.Equals(_path, StringComparison.OrdinalIgnoreCase))
            {
                await Reply(stream, "200 OK", "text/html; charset=utf-8", Page);
            }
            else if (path.StartsWith($"{_path}/play/", StringComparison.OrdinalIgnoreCase) && Header(lines, "Sec-WebSocket-Key") is { } key)
            {
                // Each page makes up its own name, so a phone that locks and comes back still has what it copied.
                await Play(stream, key, _joined.GetOrAdd(path[$"{_path}/play/".Length..], _ => _join()));
            }
            else
            {
                await Reply(stream, "404 Not Found", "text/plain", "Check the address: it changes each time a player is invited."u8.ToArray());
            }
        }
        catch (Exception e) when (e is IOException or SocketException or WebSocketException or OperationCanceledException or ObjectDisposedException)
        {
            // They left, or the app is closing.
        }
    }

    /// <summary>Reads up to the blank line that ends a request. Gives up on one that is slow or huge.</summary>
    private async Task<string> ReadRequest(NetworkStream stream)
    {
        using var patience = CancellationTokenSource.CreateLinkedTokenSource(_closing.Token);
        patience.CancelAfter(TimeSpan.FromSeconds(10));
        var bytes = new byte[16 * 1024];
        var length = 0;
        while (length < bytes.Length)
        {
            var read = await stream.ReadAsync(bytes.AsMemory(length), patience.Token);
            if (read == 0) break;
            length += read;
            if (bytes.AsSpan(0, length).EndsWith("\r\n\r\n"u8)) return Encoding.ASCII.GetString(bytes, 0, length);
        }
        throw new IOException("Not a whole request.");
    }

    private static string? Header(string[] lines, string name) =>
        lines.FirstOrDefault(line => line.StartsWith($"{name}:", StringComparison.OrdinalIgnoreCase))?[(name.Length + 1)..].Trim();

    private async Task Reply(NetworkStream stream, string status, string type, byte[] body)
    {
        var head = $"HTTP/1.1 {status}\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head), _closing.Token);
        await stream.WriteAsync(body, _closing.Token);
    }

    private async Task Play(NetworkStream stream, string key, Remote remote)
    {
        // The fixed text and SHA-1 are how the WebSocket standard says to answer. It isn't for security.
        var answer = Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
        await stream.WriteAsync(Encoding.ASCII.GetBytes(
            $"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {answer}\r\n\r\n"), _closing.Token);

        using var socket = WebSocket.CreateFromStream(stream, new WebSocketCreationOptions
        {
            IsServer = true,
            // Notices a phone that dropped off the Wi-Fi.
            KeepAliveInterval = TimeSpan.FromSeconds(5),
            KeepAliveTimeout = TimeSpan.FromSeconds(10),
        });
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(_closing.Token);
        Interlocked.Increment(ref _players);
        var visit = remote.Arrive();
        try
        {
            var showing = Show(remote, socket, leaving.Token);
            var hearing = Hear(remote, visit, socket, leaving.Token);
            await Task.WhenAny(showing, hearing);
            leaving.Cancel();
            await Task.WhenAll(showing, hearing);
        }
        finally
        {
            // Or a phone that drops off the Wi-Fi in the middle of an effect would leave it on.
            remote.Leave(visit);
            Interlocked.Decrement(ref _players);
        }
    }

    /// <summary>Sends what the page shows whenever it changes, whoever changed it.</summary>
    private static async Task Show(Remote remote, WebSocket socket, CancellationToken leaving)
    {
        var shown = "";
        while (true)
        {
            var now = remote.Describe();
            if (now != shown) await socket.SendAsync(Encoding.UTF8.GetBytes(now), WebSocketMessageType.Text, true, leaving);
            shown = now;
            await Task.Delay(30, leaving);
        }
    }

    private static async Task Hear(Remote remote, int visit, WebSocket socket, CancellationToken leaving)
    {
        var bytes = new byte[64]; // Longer than anything the page sends.
        while (true)
        {
            var message = await socket.ReceiveAsync(bytes.AsMemory(), leaving);
            if (message.MessageType != WebSocketMessageType.Text || !message.EndOfMessage) return;
            remote.Handle(Encoding.UTF8.GetString(bytes, 0, message.Count), visit);
        }
    }

    private static byte[] ReadPage()
    {
        using var page = typeof(RemoteServer).Assembly.GetManifestResourceStream("Remote.html")!;
        using var text = new StreamReader(page);
        var sounds = Enum.GetValues<Track>().SelectMany(track => Sounds.For(track).Select(sound => $"[{(int)sound},{(int)track},\"{sound.Name()}\"]"));
        return Encoding.UTF8.GetBytes(text.ReadToEnd().Replace("/*SOUNDS*/", string.Join(",", sounds)));
    }
}
