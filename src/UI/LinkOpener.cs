using System.Diagnostics;
using Labs626.UrPlug.Catalog;

namespace Labs626.UrPlug.UI;

/// <summary>Opens an address in the person's own browser. Tests pass a fake and never start a process.</summary>
public interface ILinkOpener
{
    void Open(Uri url);
}

/// <summary>
/// The production opener: hands the address to the shell, which picks the default browser. It opens only a
/// GitHub repo page (<see cref="GitHubRepoLink.IsRepoPage"/>) and drops anything else, so this one
/// <c>Process.Start</c> can never run a file or an installer.
/// </summary>
public sealed class SystemLinkOpener : ILinkOpener
{
    public void Open(Uri url)
    {
        if (!GitHubRepoLink.IsRepoPage(url)) return;
        Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true });
    }
}
