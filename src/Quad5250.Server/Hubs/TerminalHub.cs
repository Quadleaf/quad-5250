using Microsoft.AspNetCore.SignalR;
using Quad5250.Protocol.DataStream;
using Quad5250.Protocol.Ebcdic;
using Quad5250.Protocol.Session;
using Quad5250.Server.Security;
using Quad5250.Server.Sessions;
using Quad5250.Server.Wire;

namespace Quad5250.Server.Hubs;

public sealed class TerminalHub : Hub
{

    private readonly SessionRegistry _registry;
    private readonly HostAllowlist _allowlist;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<TerminalHub> _log;

    public TerminalHub(SessionRegistry registry, HostAllowlist allowlist, ILoggerFactory loggerFactory)
    {
        _registry = registry;
        _allowlist = allowlist;
        _loggerFactory = loggerFactory;
        _log = loggerFactory.CreateLogger<TerminalHub>();
    }

    public async Task Connect(ConnectRequest request)
    {
        var host = request.Host?.Trim() ?? "";
        if (!_allowlist.IsAllowed(host, request.Port))
        {
            _log.LogWarning("Refused connect from {ConnId} to a host that isn't in Quad5250:AllowedHosts", Context.ConnectionId);
            throw new HubException($"{host}:{request.Port} isn't in this server's allowed hosts (Quad5250:AllowedHosts).");
        }
        if (!IsSupportedCcsid(request.Ccsid))
            throw new HubException($"CCSID {request.Ccsid} isn't a single-byte code page this server can load.");

        _log.LogInformation("Connect from {ConnId} to {Host}:{Port} ccsid={Ccsid}",
            Context.ConnectionId, host, request.Port, request.Ccsid);

        await _registry.RemoveAsync(Context.ConnectionId);
        if (!_registry.TryReserveSlot())
            throw new HubException("This server has reached its session limit. Try again later.");

        var session = new Tn5250Session(host, request.Port, request.Ccsid, _loggerFactory);
        var caller = Clients.Caller;
        session.ScreenChanged += () => _ = PushScreenAsync(caller, session);
        session.Disconnected += () => _ = caller.SendAsync("HostDisconnected");

        try
        {
            await session.StartAsync(Context.ConnectionAborted);
        }
        catch (Exception ex)
        {
            _registry.ReleaseSlot();
            _log.LogError(ex, "Connect failed for {ConnId}", Context.ConnectionId);
            await session.DisposeAsync();
            throw new HubException($"Could not connect to {host}:{request.Port}.");
        }

        await _registry.AddAsync(Context.ConnectionId, session);

        // The browser may have gone away while the session started, after
        // OnDisconnectedAsync already ran: don't leave an orphan holding a slot.
        if (Context.ConnectionAborted.IsCancellationRequested)
            await _registry.RemoveAsync(Context.ConnectionId);
    }

    public async Task SendKey(KeyInput input)
    {
        if (!_registry.TryGet(Context.ConnectionId, out var session))
            throw new HubException("No active session. Click Connect.");
        if (!session.IsConnected)
            throw new HubException("Host has closed the connection. Reconnect to continue.");

        try
        {
            if (input.AidKey is { } aidName && Enum.TryParse<Aid>(aidName, ignoreCase: true, out var aid))
            {
                var fields = (input.ModifiedFields ?? Array.Empty<ModifiedFieldDto>())
                    .Select(f => new ModifiedField(f.Row, f.Col, f.Text))
                    .ToArray();
                await session.SendKeyAsync(aid, fields, input.CursorRow, input.CursorCol, Context.ConnectionAborted);
            }
            else if (!string.IsNullOrEmpty(input.Text))
            {
                await session.SendTextAsync(input.Text, Context.ConnectionAborted);
            }
        }
        catch (IOException ex)
        {
            _log.LogWarning(ex, "Write to host failed (connection lost)");
            throw new HubException("Connection to host lost. Reconnect to continue.");
        }
    }

    private static bool IsSupportedCcsid(int ccsid)
    {
        try
        {
            return ccsid > 0 && new EbcdicTranslator(ccsid).IsSingleByte;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await _registry.RemoveAsync(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    private static async Task PushScreenAsync(IClientProxy client, Tn5250Session session)
    {
        var snap = session.Screen.Snapshot();
        var cells = new WireCell[snap.Length];
        for (int i = 0; i < snap.Length; i++)
        {
            cells[i] = new WireCell(snap[i].Char.ToString(), snap[i].Attribute);
        }

        var fieldsList = session.Screen.Fields;
        var fields = new WireField[fieldsList.Count];
        for (int i = 0; i < fieldsList.Count; i++)
        {
            var f = fieldsList[i];
            fields[i] = new WireField(f.Row, f.Col, f.Length, f.IsInput, f.IsNonDisplay, f.IsBypass, f.IsNumeric);
        }

        var update = new ScreenUpdate(
            session.Screen.Rows,
            session.Screen.Cols,
            session.Screen.CursorRow,
            session.Screen.CursorCol,
            cells,
            fields);

        await client.SendAsync("ScreenUpdate", update);
    }
}
