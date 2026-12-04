namespace Quad5250.Server.Security;

/// <summary>
/// Decides whether a browser origin may use the hub. CORS alone isn't enough:
/// browsers don't apply CORS to WebSocket connections, so without this check
/// any web page the user visits could open the hub on localhost and drive a
/// session (cross-site WebSocket hijacking).
/// </summary>
public sealed class OriginPolicy
{
    private readonly HashSet<string> _allowed;

    public OriginPolicy(IEnumerable<string> allowedOrigins)
    {
        _allowed = new HashSet<string>(
            allowedOrigins.Where(o => !string.IsNullOrWhiteSpace(o)).Select(Normalize),
            StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyCollection<string> AllowedOrigins => _allowed;

    /// <param name="origin">The request's Origin header, if any.</param>
    /// <param name="requestScheme">The scheme the request arrived on.</param>
    /// <param name="requestHost">The request's Host header (host[:port]).</param>
    public bool IsAllowed(string? origin, string requestScheme, string requestHost)
    {
        // Browsers always send Origin on WebSocket upgrades and cross-origin
        // fetches. A request without one comes from a non-browser client,
        // which the host allowlist still constrains.
        if (string.IsNullOrEmpty(origin)) return true;
        if (origin == "null") return false;

        var normalized = Normalize(origin);
        if (_allowed.Contains(normalized)) return true;

        // Same origin: the page was served by this server.
        return string.Equals(normalized, Normalize($"{requestScheme}://{requestHost}"), StringComparison.OrdinalIgnoreCase);
    }

    private static string Normalize(string origin)
    {
        if (Uri.TryCreate(origin.Trim(), UriKind.Absolute, out var uri))
            return uri.IsDefaultPort
                ? $"{uri.Scheme}://{uri.Host}"
                : $"{uri.Scheme}://{uri.Host}:{uri.Port}";
        return origin.Trim().TrimEnd('/');
    }
}
