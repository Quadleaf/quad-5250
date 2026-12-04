using Quad5250.Server.Security;

namespace Quad5250.Server.Tests;

public class HostAllowlistTests
{
    [Theory]
    [InlineData("ibmi.example.com", "ibmi.example.com", 23, true)]
    [InlineData("ibmi.example.com", "IBMI.Example.com", 23, true)]
    [InlineData("ibmi.example.com", "ibmi.example.com", 992, false)]
    [InlineData("ibmi.example.com:2323", "ibmi.example.com", 2323, true)]
    [InlineData("ibmi.example.com:2323", "ibmi.example.com", 23, false)]
    [InlineData("192.0.2.10", "192.0.2.10", 23, true)]
    [InlineData("[2001:db8::1]:23", "2001:db8::1", 23, true)]
    [InlineData("ibmi.example.com", "other.example.com", 23, false)]
    [InlineData("ibmi.example.com", "169.254.169.254", 80, false)]
    [InlineData("ibmi.example.com", "", 23, false)]
    [InlineData("ibmi.example.com", "ibmi.example.com", 0, false)]
    public void IsAllowed(string entry, string host, int port, bool expected)
    {
        Assert.Equal(expected, new HostAllowlist([entry]).IsAllowed(host, port));
    }

    [Fact]
    public void Empty_AllowsNothing()
    {
        var list = new HostAllowlist([]);

        Assert.True(list.IsEmpty);
        Assert.False(list.IsAllowed("localhost", 23));
    }

    [Theory]
    [InlineData("host:")]
    [InlineData(":23")]
    [InlineData("host:0")]
    [InlineData("host:70000")]
    [InlineData("host:+23")]
    [InlineData("2001:db8::1")]
    [InlineData("[2001:db8::1]x")]
    [InlineData("[]:23")]
    public void Parse_RejectsMalformedEntries(string entry)
    {
        Assert.Throws<FormatException>(() => new HostAllowlist([entry]));
    }
}

public class OriginPolicyTests
{
    private static readonly OriginPolicy Policy = new(["http://localhost:5173"]);

    [Theory]
    [InlineData(null, true)]                                // non-browser client
    [InlineData("http://localhost:5173", true)]             // listed
    [InlineData("http://LOCALHOST:5173/", true)]            // normalized
    [InlineData("http://localhost:5200", true)]             // same origin
    [InlineData("https://evil.example", false)]
    [InlineData("http://localhost:5174", false)]
    [InlineData("null", false)]                             // sandboxed iframe, file://
    public void IsAllowed(string? origin, bool expected)
    {
        Assert.Equal(expected, Policy.IsAllowed(origin, "http", "localhost:5200"));
    }

    [Fact]
    public void SameOrigin_UsesTheRequestScheme()
    {
        Assert.False(Policy.IsAllowed("https://localhost:5200", "http", "localhost:5200"));
    }
}
