using System.IO;
using System.Net.Http;

namespace Labs626.UrPlug.Net;

/// <summary>Reads a response body with a hard size cap. Over the cap is a failure, never a truncation.</summary>
public static class BodyReader
{
    public static async Task<byte[]> ReadCappedAsync(HttpContent content, int cap, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (cap < 0) throw new ArgumentOutOfRangeException(nameof(cap));

        await using var stream = await content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        while (true)
        {
            var want = (int)Math.Min(chunk.Length, (long)cap + 1 - buffer.Length);
            if (want <= 0)
            {
                throw new UrPlugReadException("The answer was larger than allowed.");
            }
            var read = await stream.ReadAsync(chunk.AsMemory(0, want), ct).ConfigureAwait(false);
            if (read == 0) break;
            buffer.Write(chunk, 0, read);
            if (buffer.Length > cap)
            {
                throw new UrPlugReadException("The answer was larger than allowed.");
            }
        }
        return buffer.ToArray();
    }
}
