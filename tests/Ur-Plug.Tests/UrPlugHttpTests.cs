using System.Net;
using System.Net.Http;
using Labs626.UrPlug.Net;

namespace Labs626.UrPlug.Tests;

public class UrPlugHttpTests
{
    private static readonly Uri Target = new("https://example.test/file");

    [Fact]
    public void The_handler_follows_the_network_rules()
    {
        using var handler = UrPlugHttp.CreateHandler();
        Assert.False(handler.UseCookies);
        Assert.True(handler.AllowAutoRedirect);
        Assert.Equal(5, handler.MaxAutomaticRedirections);
        Assert.Equal(TimeSpan.FromSeconds(10), handler.ConnectTimeout);
    }

    [Fact]
    public void The_client_has_a_timeout_and_a_user_agent()
    {
        using var http = UrPlugHttp.CreateClient(StubHandler.Text(""));
        Assert.Equal(TimeSpan.FromSeconds(20), http.Timeout);
        var v = typeof(UrPlugHttp).Assembly.GetName().Version!;
        Assert.Equal($"RoRoRo-UrPlug/{v.Major}.{v.Minor}.{v.Build}", http.DefaultRequestHeaders.UserAgent.ToString());
        Assert.Equal("RoRoRo-UrPlug/0.2.0", http.DefaultRequestHeaders.UserAgent.ToString());
    }

    [Fact]
    public async Task The_user_agent_is_sent()
    {
        string? seen = null;
        var stub = new StubHandler(r =>
        {
            seen = r.Headers.UserAgent.ToString();
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Array.Empty<byte>()) };
        });
        using var http = UrPlugHttp.CreateClient(stub);
        await UrPlugHttp.GetCappedAsync(http, Target, 10, CancellationToken.None);
        Assert.Equal("RoRoRo-UrPlug/0.2.0", seen);
    }

    [Fact]
    public async Task An_http_final_address_is_refused()
    {
        var stub = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(new byte[] { 1 }),
            RequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://example.test/file"),
        });
        using var http = UrPlugHttp.CreateClient(stub);
        await Assert.ThrowsAsync<UrPlugReadException>(() => UrPlugHttp.GetCappedAsync(http, Target, 10, CancellationToken.None));
    }

    [Fact]
    public async Task A_failure_status_is_refused()
    {
        using var http = UrPlugHttp.CreateClient(StubHandler.Bytes(new byte[1], HttpStatusCode.InternalServerError));
        await Assert.ThrowsAsync<UrPlugReadException>(() => UrPlugHttp.GetCappedAsync(http, Target, 10, CancellationToken.None));
    }

    [Fact]
    public async Task Exactly_the_cap_is_read()
    {
        using var http = UrPlugHttp.CreateClient(StubHandler.Bytes(new byte[20000]));
        var body = await UrPlugHttp.GetCappedAsync(http, Target, 20000, CancellationToken.None);
        Assert.Equal(20000, body.Length);
    }

    [Fact]
    public async Task One_byte_over_the_cap_fails()
    {
        using var http = UrPlugHttp.CreateClient(StubHandler.Bytes(new byte[20001]));
        await Assert.ThrowsAsync<UrPlugReadException>(() => UrPlugHttp.GetCappedAsync(http, Target, 20000, CancellationToken.None));
    }

    [Fact]
    public async Task A_network_error_becomes_a_read_exception()
    {
        using var http = UrPlugHttp.CreateClient(new StubHandler(_ => throw new HttpRequestException("boom")));
        await Assert.ThrowsAsync<UrPlugReadException>(() => UrPlugHttp.GetCappedAsync(http, Target, 10, CancellationToken.None));
    }

    [Fact]
    public void The_caps_are_the_specified_sizes()
    {
        Assert.Equal(262144, UrPlugHttp.CatalogCap);
        Assert.Equal(65536, UrPlugHttp.ManifestCap);
        Assert.Equal(524288, UrPlugHttp.IconCap);
    }
}
