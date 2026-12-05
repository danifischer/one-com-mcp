# one-com-mcp

An [MCP](https://modelcontextprotocol.io) server (C#/.NET 10) for a one.com web space: manage files over SFTP (or FTPS) and the MySQL database through a small PHP bridge. See [docs/design.md](docs/design.md).

**This is an unofficial, community project. It is not affiliated with, endorsed by or published by one.com.**

The server runs **locally on your computer** (stdio). Only `bridge/bridge.php` is deployed to one.com.

## Install

Needs the [.NET 10 SDK or runtime](https://dotnet.microsoft.com/download). Install the server as a .NET tool, no build required:

```sh
dotnet tool install --global Danifischer.OneComMcp
```

This puts an `onecom-mcp` command on your PATH. Update with `dotnet tool update --global Danifischer.OneComMcp`.

Until the package is on NuGet, download the `.nupkg` from the [latest GitHub release](https://github.com/danifischer/one-com-mcp/releases/latest) and install it from the download folder:

```sh
dotnet tool install --global Danifischer.OneComMcp --add-source ./path/to/download --version <version>
```

## Setup

1. **Bridge** (only for the database tools): copy `bridge/bridge.php`, `bridge/.htaccess` and a filled-in `bridge.config.php` (from `bridge.config.example.php`) to the web space, e.g. `/bridge-<random>/`. Generate a token and put its SHA-256 in the config (instructions inside the example file).
2. **Register** the server in your MCP client.

Claude Code:

```sh
claude mcp add onecom \
  -e ONECOM_PROTOCOL=sftp \
  -e ONECOM_FTP_HOST=ssh.yourdomain.com \
  -e ONECOM_SFTP_HOST_KEY_SHA256=... \
  -e ONECOM_FTP_USER=... \
  -e ONECOM_FTP_PASSWORD=... \
  -e ONECOM_LOCAL_ROOT=/path/to/local/site \
  -e ONECOM_BRIDGE_URL=https://yourdomain.com/bridge-xyz/bridge.php \
  -e ONECOM_BRIDGE_TOKEN=... \
  -e ONECOM_READONLY=true \
  -- onecom-mcp
```

Claude Desktop (`claude_desktop_config.json`) and other clients that use a JSON config:

```json
{
  "mcpServers": {
    "onecom": {
      "command": "onecom-mcp",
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

If the client cannot find `onecom-mcp`, use its full path (`~/.dotnet/tools/onecom-mcp`, on Windows `%USERPROFILE%\.dotnet\tools\onecom-mcp.exe`).

## Build from source

`dotnet build` (tests: `dotnet test`, package: `dotnet pack src/OneCom.Mcp -c Release`). To run from a checkout, use `"command": "dotnet", "args": ["run", "--project", "/path/to/one-com-mcp/src/OneCom.Mcp"]` in the client config.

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
