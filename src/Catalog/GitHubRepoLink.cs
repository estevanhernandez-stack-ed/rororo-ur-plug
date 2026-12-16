namespace Labs626.UrPlug.Catalog;

/// <summary>
/// The one rule for reading a GitHub repo out of an install link shaped
/// <c>https://github.com/{owner}/{repo}/releases/...</c>. Owner and repo are validated segments (letters,
/// digits, '-', '_', '.'), never escaped text. IconProbe and the card's Source link both use it.
/// </summary>
public static class GitHubRepoLink
{
    public static bool TryParse(Uri installUrl, out string owner, out string repo)
    {
        owner = repo = "";
        if (!installUrl.IsAbsoluteUri
            || installUrl.Scheme != Uri.UriSchemeHttps
            || !string.Equals(installUrl.Host, "github.com", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var parts = installUrl.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3 || parts[2] != "releases") return false;
        if (!IsSafeSegment(parts[0]) || !IsSafeSegment(parts[1])) return false;

        owner = parts[0];
        repo = parts[1];
        return true;
    }

    /// <summary>
    /// <c>https://github.com/{owner}/{repo}</c> for a link <see cref="TryParse"/> accepts, else null. Stricter
    /// than the icon read: a link with a query string, a fragment, user info or a port is refused.
    /// </summary>
    public static Uri? RepoUrl(Uri installUrl)
    {
        if (!TryParse(installUrl, out var owner, out var repo)) return null;
        if (installUrl.Query.Length > 0
            || installUrl.Fragment.Length > 0
            || installUrl.UserInfo.Length > 0
            || !installUrl.IsDefaultPort)
        {
            return null;
        }

        return new Uri($"https://github.com/{owner}/{repo}");
    }

    /// <summary>
    /// True only for a repo page <see cref="RepoUrl"/> could have built: <c>https://github.com/{owner}/{repo}</c>
    /// with safe segments and nothing else. The system opener checks this before it hands anything to the shell.
    /// </summary>
    public static bool IsRepoPage(Uri url)
    {
        if (!url.IsAbsoluteUri
            || url.Scheme != Uri.UriSchemeHttps
            || !string.Equals(url.Host, "github.com", StringComparison.OrdinalIgnoreCase)
            || url.Query.Length > 0
            || url.Fragment.Length > 0
            || url.UserInfo.Length > 0
            || !url.IsDefaultPort)
        {
            return false;
        }

        var parts = url.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 2 && IsSafeSegment(parts[0]) && IsSafeSegment(parts[1]);
    }

    private static bool IsSafeSegment(string s)
    {
        if (s.Length == 0 || s is "." or "..") return false;
        foreach (var c in s)
        {
            var ok = c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '_' or '.';
            if (!ok) return false;
        }
        return true;
    }
}
