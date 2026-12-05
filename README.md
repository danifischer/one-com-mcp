# one-com-mcp

An [MCP](https://modelcontextprotocol.io) server (C#/.NET 10) for a one.com web space: manage files over SFTP (or FTPS) and the MySQL database through a small PHP bridge. See [docs/design.md](docs/design.md).

The server runs **locally on your computer** (stdio). Only `bridge/bridge.php` is deployed to one.com.

## Setup

1. **Bridge**: copy `bridge/bridge.php`, `bridge/.htaccess` and a filled-in `bridge.config.php` (from `bridge.config.example.php`) to the web space, e.g. `/bridge-<random>/`. Generate a token and put its SHA-256 in the config (instructions inside the example file).
2. **Build** (needs the .NET 10 SDK): `dotnet build` (tests: `dotnet test`).
3. **Register** in your MCP client, e.g. Claude Desktop / Claude Code:

```json
{
  "mcpServers": {
    "onecom": {
      "command": "dotnet",
      "args": ["run", "--project", "/path/to/one-com-mcp/src/OneCom.Mcp"],
      "env": {
        "ONECOM_PROTOCOL": "sftp",
        "ONECOM_FTP_HOST": "ssh.yourdomain.com",
        "ONECOM_SFTP_HOST_KEY_SHA256": "...",
        "ONECOM_FTP_USER": "...",
        "ONECOM_FTP_PASSWORD": "...",
        "ONECOM_LOCAL_ROOT": "/path/to/local/site",
        "ONECOM_BRIDGE_URL": "https://yourdomain.com/bridge-xyz/bridge.php",
        "ONECOM_BRIDGE_TOKEN": "...",
        "ONECOM_READONLY": "true"
      }
    }
  }
}
```

On the first run without `ONECOM_SFTP_HOST_KEY_SHA256` the server refuses to connect and prints the host key fingerprint it saw; verify it and set it. Use `ONECOM_PROTOCOL=ftps` for FTPS.

Set `ONECOM_READONLY=false` only when you want upload/delete/mkdir/`db_execute` enabled. Never commit credentials.

## Security

- **Writes are off by default.** `ONECOM_READONLY` defaults to `true`; also keep `read_only => true` in the bridge config unless you need `db_execute`.
- **The bridge must be served over HTTPS** (it rejects plain HTTP, and the server refuses non-`https://` URLs). Use a strong random token (32 random bytes, see the example config), put the bridge in an unguessable directory, and use a dedicated MySQL user with minimal privileges.
- **Verify the SFTP host key** and set `ONECOM_SFTP_HOST_KEY_SHA256`; plain FTP is not supported.
- Credentials go in environment variables only. Never commit them or `bridge.config.php`.
- An MCP client with write access can modify or delete your site and data. Review what the model is about to do, and keep backups.

To report a vulnerability, see [SECURITY.md](SECURITY.md).

## License

[MIT](LICENSE)

## Status

Early stage: it builds and the unit tests pass, but it has not been run against a real one.com account yet.
