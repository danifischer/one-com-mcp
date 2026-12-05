# one.com MCP server: design

## Where things run

```
Claude (MCP client)
   │ stdio
   ▼
onecom-mcp  (C#/.NET 10, runs on YOUR computer)
   ├── SFTP (default) or FTPS ► one.com web space (files)
   └── HTTPS + token ──────► bridge.php (the ONLY code on one.com, PHP)
                                  └── localhost ─► MySQL
```

one.com web hosting runs PHP only, so nothing in C# is deployed there. The MCP server is a
local process started by the MCP client (config: command `dotnet run` or the published
`onecom-mcp` binary, credentials passed as environment variables).
Reason for the bridge: one.com does not allow remote MySQL connections.

## Tools

| Tool | Notes |
|---|---|
| `ftp_list` | read-only |
| `ftp_download` | read-only on remote; writes into `ONECOM_LOCAL_ROOT` only |
| `ftp_upload` | write; reads from `ONECOM_LOCAL_ROOT` only |
| `ftp_mkdir`, `ftp_delete` | write; delete refuses the FTP root |
| `db_list_tables`, `db_describe_table`, `db_query` | read-only (single SELECT/SHOW/DESCRIBE/EXPLAIN) |
| `db_execute` | write; parameterized INSERT/UPDATE/DELETE/DDL |

## Configuration (environment variables only; nothing committed)

`ONECOM_PROTOCOL` (`sftp` default | `ftps`), `ONECOM_FTP_HOST`, `ONECOM_FTP_PORT` (default 22 for sftp, 21 for ftps), `ONECOM_FTP_USER`, `ONECOM_FTP_PASSWORD` (the `FTP` names apply to both protocols),
`ONECOM_SFTP_HOST_KEY_SHA256` (required for sftp), `ONECOM_FTP_ENCRYPTION` (ftps only: `explicit`|`implicit`), `ONECOM_FTP_ROOT` (default `/`),
`ONECOM_LOCAL_ROOT` (required for upload/download), `ONECOM_BRIDGE_URL` (https only),
`ONECOM_BRIDGE_TOKEN`, `ONECOM_READONLY` (default **true**).

## Safety defaults

- Read-only unless `ONECOM_READONLY=false`; enforced in the server and again in the bridge (`read_only` in its config).
- Remote paths are confined to `ONECOM_FTP_ROOT`; local paths to `ONECOM_LOCAL_ROOT` (`..` rejected).
- Plain FTP is not supported. SFTP verifies the SSH host key against `ONECOM_SFTP_HOST_KEY_SHA256`; if unset, the connection is refused and the error shows the presented fingerprint so you can verify and set it. FTPS validates TLS certificates.
- Logs go to stderr (stdout is the protocol channel); secrets are never logged.

## PHP bridge security

- HTTPS required (rejects otherwise); POST only; 64 KB body limit.
- Token in `X-Bridge-Token`; the server stores only its SHA-256 and compares with `hash_equals`; failed auth is delayed.
- Real prepared statements (`EMULATE_PREPARES=false`), which also prevents multi-statement injection; values are only passed as parameters.
- `query` runs inside `START TRANSACTION READ ONLY`, restricted to read statements, capped at `max_rows`.
- `execute` only when `read_only=false`.
- DB credentials live in `bridge.config.php` on the server (denied by `.htaccess`, gitignored); DB errors are logged server-side, only a generic message is returned.
- Recommended extras: use a dedicated MySQL user with minimal privileges; keep the bridge URL unguessable.

## Open points / guesses

- **SFTP** uses SSH.NET (password auth only; key auth is a possible follow-up). Each operation opens a short-lived connection.
- Directory deletion is recursive in both protocols.
- **FTPS cert**: one.com's certificate may not match the FTP hostname; if the connection fails on validation we'd add a pinned-thumbprint option rather than disable validation.
- **MySQL host** on one.com is usually not `localhost`; check the control panel.
- No rate limiting beyond the failed-auth delay.
