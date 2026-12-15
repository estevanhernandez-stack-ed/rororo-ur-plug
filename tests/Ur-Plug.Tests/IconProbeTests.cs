using System.Net.Http;
using System.Net;
using Labs626.UrPlug.Catalog;
using Labs626.UrPlug.Net;

namespace Labs626.UrPlug.Tests;

public class IconProbeTests
{
    private static readonly Uri Base = new("https://example.test/p/");

    private static byte[] Png(int total)
    {
        var b = new byte[total];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(b, 0);
        return b;
    }

    [Fact]
    public async Task A_png_is_returned()
    {
        var stub = StubHandler.Bytes(Png(64));
        using var http = UrPlugHttp.CreateClient(stub);
        var icon = await IconProbe.FetchAsync(http, Base, CancellationToken.None);
        Assert.NotNull(icon);
        Assert.Equal(64, icon!.Length);
        Assert.Equal("https://example.test/p/icon.png", stub.Requests.Single().AbsoluteUri);
    }

    [Fact]
    public async Task Not_a_png_gives_null()
    {
        using var http = UrPlugHttp.CreateClient(StubHandler.Text("<html>no</html>"));
        Assert.Null(await IconProbe.FetchAsync(http, Base, CancellationToken.None));
    }

    [Fact]
    public async Task A_404_gives_null()
    {
        using var http = UrPlugHttp.CreateClient(StubHandler.Bytes(Png(64), HttpStatusCode.NotFound));
        Assert.Null(await IconProbe.FetchAsync(http, Base, CancellationToken.None));
    }

    [Fact]
    public async Task Over_the_cap_gives_null()
    {
        using var http = UrPlugHttp.CreateClient(StubHandler.Bytes(Png(UrPlugHttp.IconCap + 1)));
        Assert.Null(await IconProbe.FetchAsync(http, Base, CancellationToken.None));
    }

    [Fact]
    public async Task Exactly_the_cap_is_accepted()
    {
        using var http = UrPlugHttp.CreateClient(StubHandler.Bytes(Png(UrPlugHttp.IconCap)));
        Assert.NotNull(await IconProbe.FetchAsync(http, Base, CancellationToken.None));
    }

    [Fact]
    public async Task A_thrown_handler_error_gives_null()
    {
        using var http = UrPlugHttp.CreateClient(new StubHandler(_ => throw new HttpRequestException("boom")));
        Assert.Null(await IconProbe.FetchAsync(http, Base, CancellationToken.None));
    }

    [Fact]
    public async Task A_cancelled_token_still_throws()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        using var http = UrPlugHttp.CreateClient(StubHandler.Bytes(Png(64)));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => IconProbe.FetchAsync(http, Base, cts.Token));
    }

    [Fact]
    public void IsPng_checks_the_signature()
    {
        Assert.True(IconProbe.IsPng(Png(8)));
        Assert.False(IconProbe.IsPng(new byte[] { 0x89, 0x50 }));
        Assert.False(IconProbe.IsPng(new byte[8]));
    }
}
