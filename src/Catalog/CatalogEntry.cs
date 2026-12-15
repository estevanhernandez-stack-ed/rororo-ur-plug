namespace Labs626.UrPlug.Catalog;

/// <param name="InstallUrl">Absolute https URI with a trailing slash, for resolving files inside the folder.</param>
/// <param name="InstallUrlText">The row's own string, unchanged. This is what RequestInstall receives.</param>
public sealed record CatalogEntry(string Id, string Name, string Description, string Publisher,
    string LatestVersion, Uri InstallUrl, string InstallUrlText, string? MinHostVersion);

public sealed record CatalogRead(IReadOnlyList<CatalogEntry> Entries, int Skipped);
