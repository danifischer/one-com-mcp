using Renci.SshNet;
using Renci.SshNet.Sftp;

namespace OneCom.Mcp;

/// <summary>SFTP client (SSH.NET). The server's host key must match ONECOM_SFTP_HOST_KEY_SHA256.</summary>
public sealed class SftpService(OneComOptions o) : IFtpService
{
    public static string NormalizeFingerprint(string f) =>
        (f.StartsWith("SHA256:", StringComparison.OrdinalIgnoreCase) ? f[7..] : f).Trim().TrimEnd('=');

    private SftpClient Connect()
    {
        if (o.FtpHost == "" || o.FtpUser == "")
            throw new InvalidOperationException("ONECOM_FTP_HOST and ONECOM_FTP_USER must be set.");
        var client = new SftpClient(o.FtpHost, o.FtpPort == 0 ? 22 : o.FtpPort, o.FtpUser, o.FtpPassword);
        string? seen = null;
        client.HostKeyReceived += (_, e) =>
        {
            seen = e.FingerPrintSHA256;
            e.CanTrust = o.SftpHostKeyFingerprint is { } exp
                && string.Equals(NormalizeFingerprint(exp), NormalizeFingerprint(e.FingerPrintSHA256), StringComparison.Ordinal);
        };
        try { client.Connect(); }
        catch (Exception ex) when (seen is not null && o.SftpHostKeyFingerprint is null)
        {
            client.Dispose();
            throw new InvalidOperationException(
                $"ONECOM_SFTP_HOST_KEY_SHA256 is not set. The server presented host key SHA256:{NormalizeFingerprint(seen)}. " +
                "Verify it against what one.com shows (or your known_hosts) and set it to trust this server.", ex);
        }
        return client;
    }

    private static Task Run(Action a, CancellationToken ct) => Task.Run(a, ct);

    public Task<IReadOnlyList<RemoteEntry>> ListAsync(string path, CancellationToken ct) => Task.Run<IReadOnlyList<RemoteEntry>>(() =>
    {
        using var c = Connect();
        return c.ListDirectory(path)
            .Where(f => f.Name is not ("." or ".."))
            .Select(f => new RemoteEntry(f.Name, f.IsDirectory ? "directory" : f.IsSymbolicLink ? "link" : "file", f.Length, f.LastWriteTime))
            .ToList();
    }, ct);

    public Task UploadAsync(string localPath, string remotePath, bool overwrite, CancellationToken ct) => Run(() =>
    {
        using var c = Connect();
        if (!overwrite && c.Exists(remotePath)) throw new IOException("Remote file exists; pass overwrite=true to replace it.");
        EnsureDir(c, remotePath[..Math.Max(remotePath.LastIndexOf('/'), 0)]);
        using var fs = File.OpenRead(localPath);
        c.UploadFile(fs, remotePath, overwrite);
    }, ct);

    public Task DownloadAsync(string remotePath, string localPath, bool overwrite, CancellationToken ct) => Run(() =>
    {
        if (!overwrite && File.Exists(localPath)) throw new IOException("Local file exists; pass overwrite=true to replace it.");
        using var c = Connect();
        Directory.CreateDirectory(Path.GetDirectoryName(localPath)!);
        using var fs = File.Create(localPath);
        c.DownloadFile(remotePath, fs);
    }, ct);

    public Task DeleteFileAsync(string remotePath, CancellationToken ct) => Run(() =>
    {
        using var c = Connect();
        c.DeleteFile(remotePath);
    }, ct);

    public Task DeleteDirectoryAsync(string remotePath, CancellationToken ct) => Run(() =>
    {
        using var c = Connect();
        DeleteRecursive(c, remotePath);
    }, ct);

    public Task CreateDirectoryAsync(string remotePath, CancellationToken ct) => Run(() =>
    {
        using var c = Connect();
        EnsureDir(c, remotePath);
    }, ct);

    private static void EnsureDir(SftpClient c, string path)
    {
        var cur = "";
        foreach (var seg in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            cur += "/" + seg;
            if (!c.Exists(cur)) c.CreateDirectory(cur);
        }
    }

    private static void DeleteRecursive(SftpClient c, string dir)
    {
        foreach (var f in c.ListDirectory(dir))
        {
            if (f.Name is "." or "..") continue;
            if (f.IsDirectory) DeleteRecursive(c, f.FullName); else c.DeleteFile(f.FullName);
        }
        c.DeleteDirectory(dir);
    }
}
