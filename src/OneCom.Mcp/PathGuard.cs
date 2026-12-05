namespace OneCom.Mcp;

/// <summary>Keeps remote and local paths inside their configured roots.</summary>
public static class PathGuard
{
    /// <summary>Resolves a user-supplied remote path under <paramref name="root"/>; throws if it escapes.</summary>
    public static string ResolveRemote(string root, string path)
    {
        var rootParts = Split(root);
        var parts = new List<string>(rootParts);
        // Leading slashes are fine; everything is relative to the root.
        foreach (var seg in (path ?? "").Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (seg == ".") continue;
            if (seg == "..")
            {
                if (parts.Count <= rootParts.Length) throw new ArgumentException("Path escapes the configured FTP root.");
                parts.RemoveAt(parts.Count - 1);
                continue;
            }
            if (seg.Contains('\0')) throw new ArgumentException("Invalid character in path.");
            parts.Add(seg);
        }
        return "/" + string.Join('/', parts);
    }

    /// <summary>Resolves a local path inside <paramref name="localRoot"/>; throws if it escapes or no root is set.</summary>
    public static string ResolveLocal(string? localRoot, string path)
    {
        if (string.IsNullOrEmpty(localRoot))
            throw new InvalidOperationException("ONECOM_LOCAL_ROOT is not set; local file transfer is disabled.");
        var root = Path.GetFullPath(localRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var full = Path.GetFullPath(Path.Combine(root, path));
        var cmp = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, cmp) && !string.Equals(full, root, cmp))
            throw new ArgumentException("Local path escapes ONECOM_LOCAL_ROOT.");
        return full;
    }

    private static string[] Split(string p) =>
        p.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
}
