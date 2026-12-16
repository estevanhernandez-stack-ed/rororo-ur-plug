using System.Diagnostics;

namespace Labs626.UrPlug.UI;

/// <summary>Opens an address in the person's own browser. Tests pass a fake and never start a process.</summary>
public interface ILinkOpener
{
    void Open(Uri url);
}

/// <summary>The production opener: hands the address to the shell, which picks the default browser.</summary>
public sealed class SystemLinkOpener : ILinkOpener
{
    public void Open(Uri url)
        => Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true });
}
