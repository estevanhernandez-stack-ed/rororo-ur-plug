namespace Labs626.UrPlug.Net;

/// <summary>One exception type for every read failure, so the UI can show one short line.</summary>
public class UrPlugReadException : Exception
{
    public UrPlugReadException(string reason, Exception? inner = null) : base(reason, inner)
    {
        Reason = reason;
    }

    /// <summary>A short English reason, safe to show.</summary>
    public string Reason { get; }
}
