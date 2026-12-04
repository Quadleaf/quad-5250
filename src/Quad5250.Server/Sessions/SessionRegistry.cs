using System.Collections.Concurrent;
using Quad5250.Protocol.Session;
using Quad5250.Server.Security;

namespace Quad5250.Server.Sessions;

/// <summary>
/// Maps a SignalR connection id to its <see cref="Tn5250Session"/>.
/// One session per connection; cleaned up on disconnect. A connect first
/// reserves a slot so concurrent connects can't exceed the session limit.
/// </summary>
public sealed class SessionRegistry
{
    private readonly ConcurrentDictionary<string, Tn5250Session> _sessions = new();
    private readonly int _maxSessions;
    private int _slotsInUse;

    public SessionRegistry(ServerOptions options)
    {
        _maxSessions = options.MaxSessions;
    }

    /// <summary>Takes a slot for a session about to start. Call
    /// <see cref="Add"/> on success or <see cref="ReleaseSlot"/> on failure.</summary>
    public bool TryReserveSlot()
    {
        while (true)
        {
            var current = Volatile.Read(ref _slotsInUse);
            if (current >= _maxSessions) return false;
            if (Interlocked.CompareExchange(ref _slotsInUse, current + 1, current) == current) return true;
        }
    }

    public void ReleaseSlot() => Interlocked.Decrement(ref _slotsInUse);

    public bool TryGet(string connectionId, out Tn5250Session session)
        => _sessions.TryGetValue(connectionId, out session!);

    /// <summary>Registers a started session, which keeps the reserved slot
    /// until <see cref="RemoveAsync"/>.</summary>
    public async Task AddAsync(string connectionId, Tn5250Session session)
    {
        // If the connection already has a session (a second Connect raced the
        // first), replace it and free the old one's slot. The update factory
        // can run more than once under contention; the last run names the
        // session actually replaced.
        Tn5250Session? old = null;
        _sessions.AddOrUpdate(connectionId, session, (_, existing) =>
        {
            old = existing;
            return session;
        });
        if (old is not null)
        {
            ReleaseSlot();
            await old.DisposeAsync();
        }
    }

    public async Task RemoveAsync(string connectionId)
    {
        if (_sessions.TryRemove(connectionId, out var session))
        {
            ReleaseSlot();
            await session.DisposeAsync();
        }
    }
}
