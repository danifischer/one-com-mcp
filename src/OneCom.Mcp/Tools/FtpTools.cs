using System.ComponentModel;
using ModelContextProtocol.Server;

namespace OneCom.Mcp.Tools;

[McpServerToolType]
public sealed class FtpTools(IFtpService ftp, OneComOptions o)
{
    private string R(string p) => PathGuard.ResolveRemote(o.FtpRoot, p);
    private void RequireWrite()
    {
        if (o.ReadOnly) throw new InvalidOperationException("Server is in read-only mode (set ONECOM_READONLY=false to allow writes).");
    }

    [McpServerTool(Name = "ftp_list", ReadOnly = true), Description("List files and directories at a remote path on the one.com web space.")]
    public async Task<IReadOnlyList<RemoteEntry>> List([Description("Remote directory, relative to the configured FTP root")] string path = "/", CancellationToken ct = default)
        => await ftp.ListAsync(R(path), ct);

    [McpServerTool(Name = "ftp_download", ReadOnly = true), Description("Download a remote file into the local sandbox directory (ONECOM_LOCAL_ROOT).")]
    public async Task<string> Download(string remotePath, [Description("Path relative to ONECOM_LOCAL_ROOT")] string localPath, bool overwrite = false, CancellationToken ct = default)
    {
        var local = PathGuard.ResolveLocal(o.LocalRoot, localPath);
        await ftp.DownloadAsync(R(remotePath), local, overwrite, ct);
        return $"Downloaded {R(remotePath)} to {local}";
    }

    [McpServerTool(Name = "ftp_upload", Destructive = true), Description("Upload a file from the local sandbox directory (ONECOM_LOCAL_ROOT) to the web space. Disabled in read-only mode.")]
    public async Task<string> Upload([Description("Path relative to ONECOM_LOCAL_ROOT")] string localPath, string remotePath, bool overwrite = false, CancellationToken ct = default)
    {
        RequireWrite();
        var local = PathGuard.ResolveLocal(o.LocalRoot, localPath);
        await ftp.UploadAsync(local, R(remotePath), overwrite, ct);
        return $"Uploaded {local} to {R(remotePath)}";
    }

    [McpServerTool(Name = "ftp_mkdir", Idempotent = true), Description("Create a remote directory (including parents). Disabled in read-only mode.")]
    public async Task<string> MkDir(string remotePath, CancellationToken ct = default)
    {
        RequireWrite();
        await ftp.CreateDirectoryAsync(R(remotePath), ct);
        return $"Created {R(remotePath)}";
    }

    [McpServerTool(Name = "ftp_delete", Destructive = true), Description("Delete a remote file, or a directory (and everything in it) with isDirectory=true. Disabled in read-only mode.")]
    public async Task<string> Delete(string remotePath, bool isDirectory = false, CancellationToken ct = default)
    {
        RequireWrite();
        var p = R(remotePath);
        if (p == "/" || p == R("/")) throw new ArgumentException("Refusing to delete the FTP root.");
        if (isDirectory) await ftp.DeleteDirectoryAsync(p, ct); else await ftp.DeleteFileAsync(p, ct);
        return $"Deleted {p}";
    }
}
