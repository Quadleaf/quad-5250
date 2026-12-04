namespace Quad5250.Server.Security;

/// <summary>
/// Settings under the "Quad5250" configuration section.
/// </summary>
public sealed class ServerOptions
{
    public const string Section = "Quad5250";

    /// <summary>
    /// The IBM i hosts the hub may open telnet sessions to, as "host" (port 23)
    /// or "host:port". Matched exactly, ignoring case. Empty means no host can
    /// be reached: the hub never connects to an address the browser chose.
    /// </summary>
    public string[] AllowedHosts { get; set; } = [];

    /// <summary>
    /// Browser origins allowed to use the hub (CORS and the WebSocket Origin
    /// check), e.g. "http://localhost:5173". Same-origin requests are always
    /// allowed.
    /// </summary>
    public string[] AllowedOrigins { get; set; } = [];

    /// <summary>Most host sessions open at once, across all browsers.</summary>
    public int MaxSessions { get; set; } = 10;
}
