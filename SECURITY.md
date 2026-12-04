# Security policy

## Reporting a vulnerability

Please report security problems privately through GitHub's
[private vulnerability reporting](https://github.com/Quadleaf/quad-5250/security/advisories/new)
("Report a vulnerability" on the Security tab). Don't open a public issue.

Include what you found, how to reproduce it, and which frontend is affected (desktop
client, MCP server or web server). We'll acknowledge the report, keep you updated, and
credit you in the fix unless you'd rather stay anonymous.

## Scope

Of particular interest:

- The web server (`src/Quad5250.Server`) connecting to a host or port that isn't in
  `Quad5250:AllowedHosts`, or accepting a hub connection from an origin that isn't
  allowed
- The MCP server reaching a host outside `QUAD5250_HOSTS`, or exposing the sign-on
  password to the model, its output, screenshots or the audit log
- Passwords or typed field values reaching logs, screenshots or files
- A host data stream that crashes a client or makes it read or write out of bounds

Out of scope: the fact that TN5250 on port 23 is unencrypted telnet (see the README),
and vulnerabilities in third-party packages, which should go to their maintainers.

## Supported versions

Only the latest release and the latest commit on `main` are supported.
