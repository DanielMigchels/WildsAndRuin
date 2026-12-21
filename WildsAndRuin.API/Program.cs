using System.Diagnostics;
using System.Net.WebSockets;
using System.Text.Json;
using System.Threading.Channels;
using WildsAndRuin;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<GameService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<GameService>());
var app = builder.Build();
var clientFiles = new StaticFileOptions
{
    OnPrepareResponse = file => file.Context.Response.Headers.CacheControl = "no-store"
};
app.UseDefaultFiles();
app.UseStaticFiles(clientFiles);
app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(15) });
app.MapGet("/health", () => Results.Ok());
app.Map("/play", async (HttpContext context, GameService games) =>
{
    if (!context.WebSockets.IsWebSocketRequest ||
        (context.Request.Headers.Origin.Count > 0 &&
         (!Uri.TryCreate(context.Request.Headers.Origin.ToString(), UriKind.Absolute, out var origin)
         || !string.Equals(origin.Authority, context.Request.Host.Value, StringComparison.OrdinalIgnoreCase))))
    {
        context.Response.StatusCode = 400;
        return;
    }
    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    await games.Connect(socket, context.RequestAborted);
});
app.MapFallbackToFile("index.html", clientFiles);
app.Run();

namespace WildsAndRuin
{
    public record Command(string? Op, string? Text = null, int Id = 0, int N = 0, int Seed = 0,
        float X = 0, float Y = 0, float Ax = 0, float Ay = 0, bool Attack = false, int[]? Skills = null,
        bool Sprint = false);

    sealed class Peer
    {
        public readonly Hero Hero = new();
        public readonly Channel<byte[]> Out = Channel.CreateBounded<byte[]>(32);
        public Match? Room;
        public int? Layer;
        public bool Surveying;
        public string? Error;
        public long NextChat;
    }

    sealed class GameService(ILogger<GameService> log) : BackgroundService
    {
        static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
        readonly Lock gate = new();
        readonly List<Peer> peers = [];
        readonly List<Match> rooms = [];
        int serial;

        public async Task Connect(WebSocket socket, CancellationToken aborted)
        {
            var peer = new Peer();
            lock (gate)
            {
                peer.Hero.Id = ++serial;
                peers.Add(peer);
            }
            using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(aborted);
            var sending = Send(socket, peer, lifetime);
            var buffer = new byte[2048];
            var window = Stopwatch.StartNew();
            int count = 0;
            try
            {
                while (!lifetime.IsCancellationRequested)
                {
                    int length = 0;
                    ValueWebSocketReceiveResult part;
                    do
                    {
                        part = await socket.ReceiveAsync(buffer.AsMemory(length), lifetime.Token);
                        if (part.MessageType != WebSocketMessageType.Text) return;
                        length += part.Count;
                        if (!part.EndOfMessage && length == buffer.Length) return;
                    } while (!part.EndOfMessage);
                    if (window.ElapsedMilliseconds >= 1000) { window.Restart(); count = 0; }
                    if (++count > 100) return;
                    var cmd = JsonSerializer.Deserialize<Command>(buffer.AsSpan(0, length), Json);
                    if (cmd == null || !float.IsFinite(cmd.X) || !float.IsFinite(cmd.Y)
                        || !float.IsFinite(cmd.Ax) || !float.IsFinite(cmd.Ay)) return;
                    lock (gate) Handle(peer, cmd);
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or WebSocketException or JsonException)
            {
                log.LogDebug(ex, "Player {Id} disconnected", peer.Hero.Id);
            }
            finally
            {
                lock (gate)
                {
                    Leave(peer);
                    peers.Remove(peer);
                }
                lifetime.Cancel();
                await sending;
            }
        }

        static async Task Send(WebSocket socket, Peer peer, CancellationTokenSource lifetime)
        {
            try
            {
                await foreach (var message in peer.Out.Reader.ReadAllAsync(lifetime.Token))
                    await socket.SendAsync(message.AsMemory(), WebSocketMessageType.Text, true, lifetime.Token);
            }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
            catch (WebSocketException) { lifetime.Cancel(); }
            finally { lifetime.Cancel(); }
        }

        void Leave(Peer peer)
        {
            if (peer.Room is not { } room) return;
            room.Remove(peer.Hero);
            if (!room.Players.Any(h => !h.Bot)) rooms.Remove(room);
            peer.Room = null;
            peer.Layer = null;
            peer.Surveying = false;
            peer.Hero.Reset();
        }

        void Handle(Peer peer, Command cmd)
        {
            var p = peer.Hero;
            if (cmd.Op == "leave") { Leave(peer); return; }
            var text = (cmd.Text ?? "").Trim();
            if (peer.Room is not { } room)
            {
                if (cmd.Op == "name" && text.Length is > 0 and <= 20) p.Name = text;
                if (cmd.Op is not ("create" or "join" or "tutorial")) return;
                if (p.Name == "") { peer.Error = "Choose a name first."; return; }
                if (cmd.Op == "join")
                {
                    var target = rooms.Find(m => m.Id == cmd.Id && m.Phase == "lobby");
                    if (target == null || target.Players.Count >= 12) { peer.Error = "Lobby no longer available."; return; }
                    target.Join(p);
                    peer.Room = target;
                }
                else
                {
                    var created = new Match(++serial, Random.Shared.Next(), cmd.Op == "tutorial" ? Math.Clamp(cmd.N, 1, 3) : 0);
                    rooms.Add(created);
                    created.Join(p);
                    peer.Room = created;
                    if (created.Tutorial > 0) created.Start();
                }
                return;
            }
            if (cmd.Op == "chat" && !p.Ghost && room.Phase != "end" &&
                text.Length is > 0 and <= 160 && Environment.TickCount64 >= peer.NextChat)
            {
                peer.NextChat = Environment.TickCount64 + 600;
                room.Say($"{p.Name}: {text}");
            }
            else if (room.Phase == "lobby") peer.Error = room.Configure(p, cmd) ?? peer.Error;
            else if (room.Phase is "play" or "hunt") room.Action(p, cmd);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(50));
            int tick = 0;
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                lock (gate)
                {
                    foreach (var room in rooms) room.Tick();
                    if (++tick % 2 != 0) continue;
                    foreach (var peer in peers)
                    {
                        var p = peer.Hero;
                        var m = peer.Room;
                        if (m == null && tick % 10 != 0 && peer.Error == null && peer.Layer == -9) continue;
                        object data;
                        if (m == null)
                        {
                            peer.Layer = -9;
                            data = new { phase = "menu", rooms = rooms.Where(r => r.Phase == "lobby")
                                .Select(r => new { r.Id, name = r.Host!.Name, count = r.Players.Count }) };
                        }
                        else
                        {
                            data = m.View(p, peer.Layer != p.Layer, !peer.Surveying);
                            peer.Surveying = p.Watching;
                            peer.Layer = m.Phase == "lobby" ? null : p.Layer;
                        }
                        var bytes = JsonSerializer.SerializeToUtf8Bytes(new { id = p.Id, error = peer.Error, data }, Json);
                        peer.Error = null;
                        if (!peer.Out.Writer.TryWrite(bytes)) peer.Out.Writer.TryComplete();
                    }
                }
            }
        }
    }
}
