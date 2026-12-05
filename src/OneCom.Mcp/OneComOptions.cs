namespace OneCom.Mcp;

/// <summary>Settings, all read from environment variables.</summary>
public sealed record OneComOptions
{
    public string FtpHost { get; init; } = "";
    /// <summary>0 = protocol default (22 for sftp, 21 for ftps).</summary>
    public int FtpPort { get; init; }
    /// <summary>"sftp" (default) or "ftps".</summary>
    public string Protocol { get; init; } = "sftp";
    /// <summary>Expected SSH host key SHA-256 fingerprint (base64, with or without "SHA256:" prefix). Required for SFTP.</summary>
    public string? SftpHostKeyFingerprint { get; init; }
    public string FtpUser { get; init; } = "";
    public string FtpPassword { get; init; } = "";
    /// <summary>"explicit" (FTPS on port 21, default) or "implicit" (FTPS on 990).</summary>
    public string FtpEncryption { get; init; } = "explicit";
    /// <summary>Remote directory all FTP operations are confined to. Default "/".</summary>
    public string FtpRoot { get; init; } = "/";
    /// <summary>Local directory uploads/downloads are confined to. Required for upload/download.</summary>
    public string? LocalRoot { get; init; }

    public string? BridgeUrl { get; init; }
    public string? BridgeToken { get; init; }

    /// <summary>When true (default) every write tool (upload, delete, mkdir, db_execute) is refused.</summary>
    public bool ReadOnly { get; init; } = true;

    public static OneComOptions FromEnvironment(Func<string, string?>? get = null)
    {
        get ??= Environment.GetEnvironmentVariable;
        string? V(string k) => string.IsNullOrWhiteSpace(get(k)) ? null : get(k)!.Trim();

        var port = 0;
        if (V("ONECOM_FTP_PORT") is { } p && !int.TryParse(p, out port))
            throw new InvalidOperationException("ONECOM_FTP_PORT must be a number.");

        var protocol = (V("ONECOM_PROTOCOL") ?? "sftp").ToLowerInvariant();
        if (protocol is not ("sftp" or "ftps"))
            throw new InvalidOperationException("ONECOM_PROTOCOL must be 'sftp' or 'ftps'.");

        var enc = (V("ONECOM_FTP_ENCRYPTION") ?? "explicit").ToLowerInvariant();
        if (enc is not ("explicit" or "implicit"))
            throw new InvalidOperationException("ONECOM_FTP_ENCRYPTION must be 'explicit' or 'implicit' (plain FTP is not supported).");

        var readOnly = true;
        if (V("ONECOM_READONLY") is { } ro)
            readOnly = !(ro.Equals("false", StringComparison.OrdinalIgnoreCase) || ro == "0");

        var bridgeUrl = V("ONECOM_BRIDGE_URL");
        if (bridgeUrl is not null && !bridgeUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("ONECOM_BRIDGE_URL must use https://.");

        return new OneComOptions
        {
            FtpHost = V("ONECOM_FTP_HOST") ?? "",
            FtpPort = port,
            Protocol = protocol,
            SftpHostKeyFingerprint = V("ONECOM_SFTP_HOST_KEY_SHA256"),
            FtpUser = V("ONECOM_FTP_USER") ?? "",
            FtpPassword = get("ONECOM_FTP_PASSWORD") ?? "",
            FtpEncryption = enc,
            FtpRoot = V("ONECOM_FTP_ROOT") ?? "/",
            LocalRoot = V("ONECOM_LOCAL_ROOT"),
            BridgeUrl = bridgeUrl,
            BridgeToken = V("ONECOM_BRIDGE_TOKEN"),
            ReadOnly = readOnly,
        };
    }
}
