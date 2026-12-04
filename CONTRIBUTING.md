# Contributing to Quad 5250

Thanks for helping. Bug reports, protocol fixes, tests and documentation improvements
are all welcome.

## Getting started

```bash
git clone https://github.com/Quadleaf/quad-5250.git
cd quad-5250
dotnet test tests/Quad5250.Protocol.Tests
dotnet test tests/Quad5250.Server.Tests
cd src/web && npm ci && npm run lint && npm run build
```

You need the .NET 10 SDK (see `global.json`) and Node.js 22 (see `src/web/.nvmrc`).
The desktop client, the MCP server and their tests use WPF, so they build and run on
Windows only: `dotnet test Quad5250.slnx` there runs everything.

## Guidelines

- **Write protocol code from the specifications.** Cite RFC 1205, RFC 2877/4777 or the
  IBM 5494 Functions Reference (SC30-3533) for formats and values. Don't copy or
  translate code from other 5250 emulators: most are GPL or LGPL, and this project is
  MIT.
- **No real data in the repository.** Tests, screenshots and docs must use synthetic
  screens, names and hosts (`example.com`, `192.0.2.x`). Don't commit captures from a
  real system, host names, user profiles, library names or credentials.
- **Never log what the operator typed.** Outbound records carry passwords from
  non-display fields; log lengths, not contents.
- **The web server must not become an open relay.** Every new way to open a host
  connection goes through `HostAllowlist`.
- Add tests for data stream changes, ideally with the exact bytes a host sends.
- Keep pull requests focused, and describe what you tested (and against which kind of
  host, if you tried a live IBM i).

## Code of conduct

This project follows the [Code of Conduct](CODE_OF_CONDUCT.md).
