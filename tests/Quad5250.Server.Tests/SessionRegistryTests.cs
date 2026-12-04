using Quad5250.Server.Security;
using Quad5250.Server.Sessions;

namespace Quad5250.Server.Tests;

public class SessionRegistryTests
{
    [Fact]
    public void Slots_StopAtTheLimit_AndComeBackWhenReleased()
    {
        var registry = new SessionRegistry(new ServerOptions { MaxSessions = 2 });

        Assert.True(registry.TryReserveSlot());
        Assert.True(registry.TryReserveSlot());
        Assert.False(registry.TryReserveSlot());

        registry.ReleaseSlot();
        Assert.True(registry.TryReserveSlot());
    }

    [Fact]
    public async Task ConcurrentReservations_NeverExceedTheLimit()
    {
        var registry = new SessionRegistry(new ServerOptions { MaxSessions = 5 });

        var results = await Task.WhenAll(Enumerable.Range(0, 200)
            .Select(_ => Task.Run(registry.TryReserveSlot)));

        Assert.Equal(5, results.Count(r => r));
    }
}
