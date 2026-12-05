# Security policy

## Reporting a vulnerability

Please report security issues privately, not in a public issue. Use GitHub's
"Report a vulnerability" button on the repository's **Security** tab
(private vulnerability reporting). Include what you found, how to reproduce it,
and the version or commit you tested.

This is a hobby project maintained on a best-effort basis. I aim to acknowledge
reports within a week.

## Supported versions

Only the latest commit on `main` is supported.

## Scope and hardening notes

- The MCP server runs locally; the only code deployed to the web space is `bridge/bridge.php`.
- Serve the bridge over HTTPS only and use a long random token (32+ random bytes, see `bridge/bridge.config.example.php`). Keep the bridge URL unguessable.
- Use a dedicated MySQL user with minimal privileges for the bridge.
- Write operations are disabled by default (`ONECOM_READONLY=true`, and `read_only` in the bridge config).
- Never commit credentials. If you committed one by accident, rotate it immediately; deleting it from history is not enough.
