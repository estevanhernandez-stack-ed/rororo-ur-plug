using System.Net;
using System.Net.Http;

namespace Labs626.UrPlug.Tests;

/// <summary>A handler that answers from a function. No network.</summary>
internal sealed class StubHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _answer;
    public List<Uri> Requests { get; } = new();

    public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> answer) => _answer = answer;

    public static StubHandler Bytes(byte[] body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(_ => new HttpResponseMessage(status) { Content = new ByteArrayContent(body) });

    public static StubHandler Text(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        Bytes(System.Text.Encoding.UTF8.GetBytes(body), status);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        var response = _answer(request);
        response.RequestMessage ??= request;
        return Task.FromResult(response);
    }
}
