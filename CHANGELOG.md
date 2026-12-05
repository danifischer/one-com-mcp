# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.0.1] - 2026-12-05

Initial release. Early stage: builds and passes the unit tests, but has not yet been run against a real one.com account.

### Added

- MCP server (C#/.NET 10, stdio) for a one.com web space.
- File tools over SFTP (default) or FTPS: `ftp_list`, `ftp_download`, `ftp_upload`, `ftp_mkdir`, `ftp_delete`.
- Database tools through a PHP bridge: `db_list_tables`, `db_describe_table`, `db_query`, `db_execute`.
- `bridge/bridge.php`: HTTPS-only, token-authenticated MySQL bridge with prepared statements and read-only transactions.
- Safety defaults: writes disabled unless `ONECOM_READONLY=false`, remote and local paths confined to configured roots, SFTP host key verification, no plain FTP.
- Unit tests, CI workflow (build and test on .NET 10, PHP lint), Dependabot configuration.
- MIT license, security policy, design notes.

[0.0.1]: https://github.com/danifischer/one-com-mcp/releases/tag/v0.0.1
