using Labs626.UrPlug.Net;

namespace Labs626.UrPlug.Catalog;

public sealed class CatalogException : UrPlugReadException
{
    public CatalogException(string reason, Exception? inner = null) : base(reason, inner) { }
}
