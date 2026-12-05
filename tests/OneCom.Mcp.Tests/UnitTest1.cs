using System.Net;
using System.Text.Json.Nodes;
using OneCom.Mcp;
using OneCom.Mcp.Tools;

namespace OneCom.Mcp.Tests;

public class PathGuardTests
{
    [Theory]
    [InlineData("/", "a/b", "/a/b")]
    [InlineData("/www", "/index.html", "/www/index.html")]
    [InlineData("/www", "a/../b", "/www/b")]
    public void Resolves(string root, string p, string expected) => Assert.Equal(expected, PathGuard.ResolveRemote(root, p));

    [Theory]
    [InlineData("/www", "../etc")]
    [InlineData("/", "../../x")]
    public void RejectsEscape(string root, string p) => Assert.Throws<ArgumentException>(() => PathGuard.ResolveRemote(root, p));

    [Fact]
    public void LocalEscapeRejected()
    {
        var root = Path.GetTempPath();
        Assert.Throws<ArgumentException>(() => PathGuard.ResolveLocal(root, "../x"));
        Assert.StartsWith(Path.GetFullPath(root).TrimEnd('/', '\\'), PathGuard.ResolveLocal(root, "sub/f.txt"));
        Assert.Throws<InvalidOperationException>(() => PathGuard.ResolveLocal(null, "f"));
    }
}

public class OptionsTests
{
    private static OneComOptions From(Dictionary<string, string> d) => OneComOptions.FromEnvironment(k => d.GetValueOrDefault(k));

    [Fact] public void ReadOnlyByDefault() => Assert.True(From([]).ReadOnly);
    [Fact] public void CanEnableWrites() => Assert.False(From(new() { ["ONECOM_READONLY"] = "false" }).ReadOnly);
    [Fact] public void RejectsHttpBridge() => Assert.Throws<InvalidOperationException>(() => From(new() { ["ONECOM_BRIDGE_URL"] = "http://x/b.php" }));
    [Fact] public void SftpIsDefault() => Assert.Equal("sftp", From([]).Protocol);
    [Fact] public void RejectsUnknownProtocol() => Assert.Throws<InvalidOperationException>(() => From(new() { ["ONECOM_PROTOCOL"] = "ftp" }));
    [Fact] public void ReadsHostKey() => Assert.Equal("abc", From(new() { ["ONECOM_SFTP_HOST_KEY_SHA256"] = "abc" }).SftpHostKeyFingerprint);
    [Fact] public void FingerprintNormalization() => Assert.Equal("abc", SftpService.NormalizeFingerprint("SHA256:abc="));
    [Fact] public void RejectsPlainFtp() => Assert.Throws<InvalidOperationException>(() => From(new() { ["ONECOM_FTP_ENCRYPTION"] = "none" }));
}

public class ToolTests
{
    private sealed class FakeFtp : IFtpService
    {
        public List<string> Calls = [];
        public Task<IReadOnlyList<RemoteEntry>> ListAsync(string p, CancellationToken ct) { Calls.Add("list " + p); return Task.FromResult<IReadOnlyList<RemoteEntry>>([]); }
        public Task UploadAsync(string l, string r, bool o, CancellationToken ct) { Calls.Add("up " + r); return Task.CompletedTask; }
        public Task DownloadAsync(string r, string l, bool o, CancellationToken ct) => Task.CompletedTask;
        public Task DeleteFileAsync(string r, CancellationToken ct) { Calls.Add("del " + r); return Task.CompletedTask; }
        public Task DeleteDirectoryAsync(string r, CancellationToken ct) => Task.CompletedTask;
        public Task CreateDirectoryAsync(string r, CancellationToken ct) { Calls.Add("mk " + r); return Task.CompletedTask; }
    }

    [Fact]
    public async Task ReadOnlyBlocksWrites()
    {
        var ftp = new FakeFtp();
        var t = new FtpTools(ftp, new OneComOptions { ReadOnly = true });
        await Assert.ThrowsAsync<InvalidOperationException>(() => t.Delete("a.txt"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => t.MkDir("d"));
        Assert.Empty(ftp.Calls);
        await t.List("/");
        Assert.Single(ftp.Calls);
    }

    [Fact]
    public async Task WriteModeConfinesToRoot()
    {
        var ftp = new FakeFtp();
        var t = new FtpTools(ftp, new OneComOptions { ReadOnly = false, FtpRoot = "/www" });
        await t.Delete("x.txt");
        Assert.Equal("del /www/x.txt", ftp.Calls[0]);
        await Assert.ThrowsAsync<ArgumentException>(() => t.Delete("../x"));
        await Assert.ThrowsAsync<ArgumentException>(() => t.Delete("/", true));
    }

    private sealed class StubHandler(HttpStatusCode code, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Last;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c)
        { Last = r; return Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent(body) }); }
    }

    [Fact]
    public async Task BridgeSendsTokenAndParsesResult()
    {
        var h = new StubHandler(HttpStatusCode.OK, "{\"result\":{\"rows\":[]}}");
        var o = new OneComOptions { BridgeUrl = "https://x/bridge.php", BridgeToken = "tok" };
        var res = await new BridgeClient(new HttpClient(h), o).CallAsync("query", new JsonObject(), default);
        Assert.Equal("tok", h.Last!.Headers.GetValues("X-Bridge-Token").Single());
        Assert.NotNull(res["rows"]);
    }

    [Fact]
    public async Task BridgeSurfacesErrors()
    {
        var h = new StubHandler(HttpStatusCode.Unauthorized, "{\"error\":\"Unauthorized\"}");
        var o = new OneComOptions { BridgeUrl = "https://x/b.php", BridgeToken = "bad" };
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => new BridgeClient(new HttpClient(h), o).CallAsync("query", new JsonObject(), default));
        Assert.Contains("Unauthorized", ex.Message);
    }

    [Fact]
    public async Task DbExecuteBlockedInReadOnly()
    {
        var t = new DbTools(null!, new OneComOptions { ReadOnly = true });
        await Assert.ThrowsAsync<InvalidOperationException>(() => t.Execute("DELETE FROM x"));
    }
}
