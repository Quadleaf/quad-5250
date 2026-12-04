namespace Quad5250.Server.Security;

/// <summary>
/// The hosts the hub may connect to. Without it the hub would open a TCP
/// connection to any host and port a browser names, which makes the server an
/// open relay into whatever network it runs on.
/// </summary>
public sealed class HostAllowlist
{
    private readonly HashSet<(string Host, int Port)> _entries = new(EntryComparer.Instance);

    public HostAllowlist(IEnumerable<string> entries)
    {
        foreach (var raw in entries)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            _entries.Add(Parse(raw.Trim()));
        }
    }

    public bool IsEmpty => _entries.Count == 0;

    public bool IsAllowed(string? host, int port)
    {
        if (string.IsNullOrWhiteSpace(host) || port is < 1 or > 65535) return false;
        return _entries.Contains((host.Trim(), port));
    }

    /// <summary>Parses "host" (port 23) or "host:port". IPv6 literals go in
    /// brackets: "[::1]:23".</summary>
    public static (string Host, int Port) Parse(string entry)
    {
        string host = entry;
        int port = 23;

        if (entry.StartsWith('['))
        {
            var close = entry.IndexOf(']');
            if (close < 2) throw Invalid(entry);
            host = entry[1..close];
            var rest = entry[(close + 1)..];
            if (rest.Length > 0)
            {
                if (rest[0] != ':' || !TryPort(rest[1..], out port)) throw Invalid(entry);
            }
        }
        else
        {
            var colon = entry.LastIndexOf(':');
            if (colon >= 0)
            {
                if (entry.IndexOf(':') != colon) throw Invalid(entry); // bare IPv6 needs brackets
                if (colon == 0 || !TryPort(entry[(colon + 1)..], out port)) throw Invalid(entry);
                host = entry[..colon];
            }
        }

        if (string.IsNullOrWhiteSpace(host)) throw Invalid(entry);
        return (host, port);
    }

    private static bool TryPort(string s, out int port) =>
        int.TryParse(s, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out port)
        && port is >= 1 and <= 65535;

    private static FormatException Invalid(string entry) =>
        new($"Quad5250:AllowedHosts entry '{entry}' must look like host, host:port or [ipv6]:port.");

    private sealed class EntryComparer : IEqualityComparer<(string Host, int Port)>
    {
        public static readonly EntryComparer Instance = new();

        public bool Equals((string Host, int Port) x, (string Host, int Port) y) =>
            x.Port == y.Port && string.Equals(x.Host, y.Host, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((string Host, int Port) obj) =>
            HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Host), obj.Port);
    }
}
