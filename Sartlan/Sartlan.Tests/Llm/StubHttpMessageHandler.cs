using System.Net;
using System.Text;

namespace Sartlan.Tests.Llm;

// Answers like a model server would and records what the client sent.
internal class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<string, (HttpStatusCode StatusCode, string Body)> responder;

    public List<(string Url, string Body)> Requests { get; } = [];

    public StubHttpMessageHandler(string body)
        : this(_ => (HttpStatusCode.OK, body))
    {
    }

    public StubHttpMessageHandler(Func<string, (HttpStatusCode StatusCode, string Body)> responder)
    {
        this.responder = responder;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = request.Content == null
            ? string.Empty
            : await request.Content.ReadAsStringAsync(cancellationToken);

        var path = request.RequestUri!.AbsolutePath;

        Requests.Add((request.RequestUri!.ToString(), body));

        var (statusCode, responseBody) = responder(path);

        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
        };
    }
}
