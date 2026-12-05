using FluentFTP;

namespace OneCom.Mcp;

public sealed record RemoteEntry(string Name, string Type, long Size, DateTime? Modified);

public interface IFtpService
{
    Task<IReadOnlyList<RemoteEntry>> ListAsync(string path, CancellationToken ct);
    Task UploadAsync(string localPath, string remotePath, bool overwrite, CancellationToken ct);
    Task DownloadAsync(string remotePath, string localPath, bool overwrite, CancellationToken ct);
    Task DeleteFileAsync(string remotePath, CancellationToken ct);
    Task DeleteDirectoryAsync(string remotePath, CancellationToken ct);
    Task CreateDirectoryAsync(string remotePath, CancellationToken ct);
}

/// <summary>FTPS (explicit or implicit TLS) client; opens a short-lived connection per operation.</summary>
public sealed class FtpService(OneComOptions o) : IFtpService
{
    private async Task<AsyncFtpClient> ConnectAsync(CancellationToken ct)
    {
        if (o.FtpHost == "" || o.FtpUser == "")
            throw new InvalidOperationException("ONECOM_FTP_HOST and ONECOM_FTP_USER must be set.");
        var client = new AsyncFtpClient(o.FtpHost, o.FtpUser, o.FtpPassword, o.FtpPort == 0 ? 21 : o.FtpPort);
        client.Config.EncryptionMode = o.FtpEncryption == "implicit" ? FtpEncryptionMode.Implicit : FtpEncryptionMode.Explicit;
        client.Config.DataConnectionType = FtpDataConnectionType.AutoPassive;
        // TLS certificates are validated (no override).
        await client.Connect(ct);
        return client;
    }

    public async Task<IReadOnlyList<RemoteEntry>> ListAsync(string path, CancellationToken ct)
    {
        await using var c = await ConnectAsync(ct);
        var items = await c.GetListing(path, ct);
        return items.Select(i => new RemoteEntry(i.Name,
            i.Type == FtpObjectType.Directory ? "directory" : i.Type == FtpObjectType.Link ? "link" : "file",
            i.Size, i.Modified == default ? null : i.Modified)).ToList();
    }

    public async Task UploadAsync(string localPath, string remotePath, bool overwrite, CancellationToken ct)
    {
        await using var c = await ConnectAsync(ct);
        var r = await c.UploadFile(localPath, remotePath,
            overwrite ? FtpRemoteExists.Overwrite : FtpRemoteExists.Skip, createRemoteDir: true, token: ct);
        if (r == FtpStatus.Failed) throw new IOException("Upload failed.");
        if (r == FtpStatus.Skipped) throw new IOException("Remote file exists; pass overwrite=true to replace it.");
    }

    public async Task DownloadAsync(string remotePath, string localPath, bool overwrite, CancellationToken ct)
    {
        await using var c = await ConnectAsync(ct);
        Directory.CreateDirectory(Path.GetDirectoryName(localPath)!);
        var r = await c.DownloadFile(localPath, remotePath,
            overwrite ? FtpLocalExists.Overwrite : FtpLocalExists.Skip, token: ct);
        if (r == FtpStatus.Failed) throw new IOException("Download failed.");
        if (r == FtpStatus.Skipped) throw new IOException("Local file exists; pass overwrite=true to replace it.");
    }

    public async Task DeleteFileAsync(string remotePath, CancellationToken ct)
    {
        await using var c = await ConnectAsync(ct);
        await c.DeleteFile(remotePath, ct);
    }

    public async Task DeleteDirectoryAsync(string remotePath, CancellationToken ct)
    {
        await using var c = await ConnectAsync(ct);
        await c.DeleteDirectory(remotePath, ct);
    }

    public async Task CreateDirectoryAsync(string remotePath, CancellationToken ct)
    {
        await using var c = await ConnectAsync(ct);
        await c.CreateDirectory(remotePath, ct);
    }
}
